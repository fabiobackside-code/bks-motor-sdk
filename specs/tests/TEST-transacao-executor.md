# Test Spec — Executor, caminho feliz e compensação

- **Feature:** marco `F1`, com a compensação do `F3` — parte 4a da quarta FEAT do release 1.0.0
- **Arquivo de feature:** `specs/features/FEAT-transacao-executor.md` (reaprovada em 2026-11-22;
  aprovada antes em 2026-11-17, ajustada no mesmo dia por este TEST (especificação de teste) e revista
  em 2026-11-21)
- **Projeto:** bks-motor-sdk
- **Status:** Concluído em 2026-12-02: os cenários 67 a 96 e as bordas `E21` a `E27` da emenda, aprovados
  em 2026-12-01, têm teste verde ou inspeção registrada nas TASKs 088 a 105;
  `total: 644 · falhou: 0 · ignorados: 0`. A parte original: Reaprovado em 2026-11-22, com o executor único (ADR-054). Aprovado antes em 2026-11-17 e
  revisto em 2026-11-21. Em 2026-11-24, o cenário 19 passou a violar valores, e não tipos, por escolha do
  autor
- **Criado:** 2026-11-17

---

## 1. Objetivo

Provar que o consumidor registra um código, executa com uma chamada e recebe a transação confirmada, ou
compensada quando algo falha depois do `Execute`. Provar também que a linha do catálogo decide o log, a
idempotência e onde mora a regra. Os cenários cobrem os critérios de aceite `CA-01` a `CA-82` da FEAT, e
as bordas vêm das regras dela.

**Convenção dos cenários.**

- "A base" é um PostgreSQL `postgres:18-alpine` em contêiner do `Testcontainers.PostgreSql`, com a
  instalação do esquema e a demonstração em `bks_sample` aplicadas. "Com as `spt` de teste" acrescenta
  as procedures de teste do § 5, no schema `bks_test`.
- "O motor" é o contêiner de serviços com `AddBksEngine`, tenant `acme`, e a string de conexão da base
  nos `Secrets`.
- "A sessão" é aberta com o host confiável, `UserId = "u-1"`, `DeviceId = "dev-1"` e `Channel =
  "wallet"`.
- "A nota" é o código `SAMPLE.NOTE`, registrado com um executor que só implementa `ApplyRuleAsync`,
  aprovando. O catálogo aponta `bks_sample.spt_sample_note`, com `input_schema` que exige `text` do tipo
  `string`, no draft-07, e `output_schema` sem restrição. A linha tem `writes_log` e `uses_idempotency`
  verdadeiros e `rule_in_spt` falso.
- "A leitura da nota" é o código `SAMPLE.NOTE.READ`, sobre `bks_sample.spt_sample_note_read`, com um
  executor cujo `ApplyRuleAsync` só devolve a validação. A linha tem as três colunas falsas.
- "A nota sem chave" é o código `SAMPLE.NOTE.NOKEY`, igual à nota, com `writes_log` verdadeiro e
  `uses_idempotency` falso.
- Toda linha de catálogo dos cenários declara as três colunas. Quando o cenário não diz, valem as da
  nota.
- "O contexto da regra" é o `p_context` que o motor monta: `{"bks": {"rule_in_spt": <valor>}}`.
- "A chave" é `idempotency_key = "k-1"`. Cada cenário usa chave própria quando roda na mesma base.
- "Os dublês" são as portas internas do runner, do catálogo e da chave, trocadas no contêiner do teste.
  Completam de forma síncrona e registram cada chamada. O catálogo dublado devolve a linha com as três
  colunas que o cenário declara.

Cada cenário diz o tipo do teste: **unitário** (com os dublês, sem banco), **arquitetura** (reflexão ou
leitura do código-fonte), **integração** (a base) ou **inspeção** (documento lido, ou chamada manual do
`.http`).

## 2. Cenários Principais

### Cenário 1 — Build e suíte — integração

```gherkin
Given a solution com a FEAT entregue e o Docker disponível
When  dotnet build e dotnet test são executados
Then  o build termina com "0 Aviso(s)" e "0 Erro(s)"
And   todos os testes passam, guardas e integração incluídas, sem teste pulado
```

**Critério de aceite coberto:** `CA-01`.

### Cenário 2 — Um pacote só — arquitetura

```gherkin
Given a solution com a FEAT entregue
When  dotnet pack é executado na solution
Then  sai um único pacote, Bks.Engine, com um único assembly
And   o .csproj da API de exemplo tem IsPackable falso e nenhum PackageReference
And   nenhum InternalsVisibleTo do Bks.Engine nomeia a API de exemplo
```

**Critério de aceite coberto:** `CA-02`.

### Cenário 3 — Documentos normativos e superfície — arquitetura

```gherkin
Given o VOCABULARIO.md, o PACOTES.md e a lista aprovada em PublicApi/ atualizados pela FEAT
When  as guardas de vocabulário, de baseline e de superfície aprovada rodam
Then  as três passam
And   os onze tipos da tabela de tipos públicos estão no VOCABULARIO.md como entregue
And   BksDirectExecutor<TEnvelope, TOut> não está no VOCABULARIO.md
And   IBksCipher está como planejado
And   Dapper 2.1.89 e NJsonSchema 11.6.1 estão no PACOTES.md
And   todo membro público novo tem documentação XML
```

**Critérios de aceite cobertos:** `CA-03`, `CA-04`, `CA-05`.

### Cenário 4 — `NJsonSchema` confinado — arquitetura

```gherkin
Given o código-fonte de src/Bks.Engine/
When  os using de cada arquivo são lidos
Then  NJsonSchema e Newtonsoft.Json aparecem só em arquivos de Internal/Contract/
```

**Critério de aceite coberto:** `CA-06`.

### Cenário 5 — Composição sem I/O — unitário

```gherkin
Given um IServiceCollection com AddBksEngine e AddBksTransaction da nota
And   a string de conexão aponta uma porta onde nada escuta
When  o contêiner é construído e IBksSessionFactory é resolvida
Then  nenhuma exceção é lançada
And   nenhuma conexão foi aberta
```

**Critério de aceite coberto:** `CA-07`.

### Cenário 6 — Composição errada — unitário

```gherkin
Given um IServiceCollection com AddBksEngine
When  AddBksTransaction é chamado com <registro>
Then  BksCompositionException é lançada, e a mensagem contém "SAMPLE.NOTE"
```

| registro |
|---|
| o builder sem `.Envelope` |
| o builder sem `.Executor<T>()` |
| o código `SAMPLE.NOTE` pela segunda vez |

**Critério de aceite coberto:** `CA-08`.

### Cenário 7 — Executor por sessão — unitário

```gherkin
Given um executor que recebe pelo construtor uma dependência Scoped
And   duas sessões abertas
When  cada sessão executa a nota duas vezes
Then  as duas execuções da mesma sessão veem a mesma instância da dependência
And   as duas sessões veem instâncias diferentes
```

**Critério de aceite coberto:** `CA-09`.

### Cenário 8 — Forma da hierarquia — arquitetura

```gherkin
Given o assembly Bks.Engine
When  os tipos dos executores e BksAction são lidos por reflexão
Then  BksExecutor<TEnvelope, TOut> não tem construtor public nem protected
And   BksTransactionalExecutor<TEnvelope, TValidation, TOut> é o único tipo público que deriva dela
And   em BksTransactionalExecutor<TEnvelope, TValidation, TOut> o único membro abstract é ApplyRuleAsync
And   o assembly não tem o tipo BksDirectExecutor<TEnvelope, TOut>
And   BksAction não tem o valor 16
```

**Critério de aceite coberto:** `CA-10`.

### Cenário 9 — Banco pela chave — unitário e arquitetura

```gherkin
Given as options sem a propriedade Database
When  o contêiner é construído
Then  as portas internas do runner, do catálogo e da chave resolvem as implementações PostgreSQL
And   nenhum tipo público fora de Bks.Engine.Hosting tem membro que nomeie banco
```

**Critério de aceite coberto:** `CA-11`.

### Cenário 10 — Host confiável — integração

```gherkin
Given a base, o motor e a sessão, com o autorizador padrão
When  a nota é executada com o texto "olá" e a chave
Then  o resultado é sucesso
```

**Critério de aceite coberto:** `CA-12`.

### Cenário 11 — Autorização recusada — unitário

```gherkin
Given um autorizador que recusa com o motivo <motivo>
When  a nota é executada
Then  o resultado tem Security 70002 e o Business padrão das options, nessa ordem
And   a porta do catálogo não foi chamada
And   o runner e a porta da chave não foram chamados
And   o span bks.transaction.execute tem o motivo como atributo, sem valor sensível
```

| motivo |
|---|
| `canal não permitido` |
| `código não permitido` |

**Critério de aceite coberto:** `CA-13`.

### Cenário 12 — O que o autorizador recebe — unitário

```gherkin
Given um autorizador que registra a chamada
When  a nota é executada pela sessão
Then  a chamada registrada traz a identidade com Subject "u-1" e Channel "wallet"
And   traz o código "SAMPLE.NOTE"
And   traz a máscara 7
```

**Critério de aceite coberto:** `CA-14`.

### Cenário 13 — Contexto imutável — arquitetura

```gherkin
Given o tipo BksTransactionContext
When  as propriedades e os campos são lidos por reflexão
Then  nenhuma propriedade tem set que não seja init
And   nenhum campo deixa de ser readonly
And   nenhum membro tem nome de status, saída ou erro da spt
```

**Critério de aceite coberto:** `CA-15`.

### Cenário 14 — Chave obrigatória no código com idempotência, depois do catálogo — unitário

```gherkin
Given os dublês, a sessão e um autorizador que registra a chamada
And   a nota, com uses_idempotency verdadeiro
When  a nota é executada com a chave <chave>
Then  o resultado tem Contract 40007 e o Business padrão
And   o autorizador foi chamado, e a porta do catálogo também
And   a fábrica do envelope, a porta da chave e o runner não foram chamados
```

| chave |
|---|
| nula |
| `""` |

**Critério de aceite coberto:** `CA-16`.

### Cenário 15 — Uso concorrente da sessão — unitário

```gherkin
Given um runner dublê que segura a chamada do Execute até ser liberado
And   uma primeira execução da nota em curso, parada nesse ponto
When  a mesma sessão executa a nota uma segunda vez
Then  a segunda devolve Contract 40009 e o Business padrão
And   o segundo pedido não chamou o catálogo, a chave nem o runner
And   a primeira, liberada, termina com sucesso
```

**Critério de aceite coberto:** `CA-17`.

### Cenário 16 — `TransactionId` no resultado — integração

```gherkin
Given a base, o motor e a sessão
When  a nota é executada com o texto "olá"
Then  o resultado tem TransactionId igual ao transaction_id da linha do log
```

```gherkin
Given uma nota executada e confirmada
When  a leitura da nota, sem log, é executada para ela
Then  o resultado tem TransactionId nulo
```

**Critério de aceite coberto:** `CA-18`.

### Cenário 17 — Leitura do catálogo — integração

```gherkin
Given a base com a linha do código SAMPLE.NOTE <estado> no catálogo
When  a nota é executada
Then  o resultado é <resultado>
```

| estado | resultado |
|---|---|
| ativa | sucesso |
| inativa | `Infrastructure` `50101` e o `Business` padrão; nenhuma `spt` chamada |
| ausente | `Infrastructure` `50101` e o `Business` padrão; nenhuma `spt` chamada |

```gherkin
Given a linha ativa de SAMPLE.NOTE.NOKEY, com writes_log verdadeiro, uses_idempotency falso e rule_in_spt falso
When  a leitura do catálogo do PostgreSQL é chamada para o código
Then  a linha lida traz os três valores como gravados
And   a leitura fez um comando só no banco
```

**Critério de aceite coberto:** `CA-19`.

### Cenário 18 — `spt_name` fora do formato — integração

```gherkin
Given o catálogo da nota com spt_name <nome>
When  a nota é executada
Then  o resultado tem Infrastructure 50102
And   o log e a nota não têm linha nova
```

| nome |
|---|
| `spt_sample_note`, sem schema |
| `bks_sample.spt_sample_note; DROP TABLE x` |
| `Bks_Sample.SptSampleNote` |

**Critério de aceite coberto:** `CA-20`.

### Cenário 19 — Payload fora do contrato — integração

```gherkin
Given o input_schema da nota, draft-07, exigindo text string com minLength 1 e count inteiro com minimum 0
And   o corpo da mensagem com text string e count int, que passa no batimento
When  a nota é executada com o payload {"text": "", "count": -1}
Then  o resultado tem dois erros Contract 40005, um por violação, e o Business padrão
And   o log, a chave e a nota não têm linha nova
```

As duas violações são de valor, e não de tipo. Um `count` `"x"` não chega ao schema: o batimento da
regra 17 recusa antes, com `40004`, qualquer tipo C# que o carregue.

**Critério de aceite coberto:** `CA-21`.

### Cenário 20 — Batimento — unitário

```gherkin
Given o input_schema da nota com a propriedade text
When  a nota é executada com um corpo de mensagem <corpo>
Then  o resultado é <resultado>
```

| corpo | resultado |
|---|---|
| `{ Text, Extra }` | `Contract` `40004` |
| `{ Count }`, sem `text` | `Contract` `40004` |
| `{ Body }` com `[JsonPropertyName("text")]` | o batimento passa |

```gherkin
Given o ponto de troca interno do batimento, definido pela TASK (especificação de tarefa), com um contador
When  a nota é executada duas vezes, mesmo código, versão e tipo
Then  o contador registra uma rodada
```

**Critérios de aceite cobertos:** `CA-22`, `CA-23`.

### Cenário 21 — Schema ilegível — integração

```gherkin
Given o input_schema da nota com o texto "{ não é json"
When  a nota é executada
Then  o resultado tem Infrastructure 50102
```

**Critério de aceite coberto:** `CA-24`.

### Cenário 22 — Saída fora do `output_schema` — integração

```gherkin
Given a base com as spt de teste e o output_schema exigindo <campo>
When  a transação de <spt> é executada
Then  o resultado tem Infrastructure 50107 e TransactionId preenchido
And   o log fica <log>
```

| spt | campo | log |
|---|---|---|
| `bks_sample.spt_sample_note`, cuja saída do `Execute` não traz `receipt` | `receipt` no `Execute` | `(P, marcado)`: houve `Cancel` |
| `bks_test.spt_test_confirm_output`, cuja saída do `Confirm` não traz `receipt` | `receipt` no `Confirm` | `(C, null)`: não houve `Cancel` |

**Critérios de aceite cobertos:** `CA-25`, `CA-26`.

### Cenário 23 — Chave pendente antes do `Execute` — integração

```gherkin
Given a base com as spt de teste
And   bks_test.spt_test_reads_key, que devolve no Execute o status da própria chave
When  a transação dela é executada com a chave "k-23"
Then  a saída do Execute traz status 1
```

**Critério de aceite coberto:** `CA-27`.

### Cenário 24 — Chave já registrada — integração

```gherkin
Given uma nota executada e confirmada com a chave "k-24"
When  a nota é executada de novo com a chave "k-24"
Then  o resultado tem Contract 40008 e o Business padrão
And   a nota, o log e a chave ficam como estavam
```

**Critério de aceite coberto:** `CA-28`.

### Cenário 25 — Caminho feliz — integração

```gherkin
Given a base, o motor e a sessão
When  a nota é executada com o texto "olá" e a chave "k-25"
Then  o resultado é sucesso
And   o log fica (C, null), com info_execute e info_confirm preenchidos
And   a linha do log tem idempotency_key "k-25"
And   a chave fica em 2
And   a trilha da chave tem as linhas de status 1 e 2, nessa ordem
```

**Critério de aceite coberto:** `CA-30`.

### Cenário 26 — Máscaras e estados por ação — unitário

```gherkin
Given um runner dublê que devolve sucesso e transaction_id 41 no Execute
When  a nota é executada
Then  o runner registrou três chamadas, nesta ordem:
      | ação     | p_action | p_transaction_id | p_expected_status | p_target_status |
      | Validate | 1        | 0                | nulo              | nulo            |
      | Execute  | 18       | 0                | nulo              | Executed        |
      | Confirm  | 20       | 41               | Executed          | Confirmed       |
And   as três levaram o p_context {"bks": {"rule_in_spt": false}}
```

**Critérios de aceite cobertos:** `CA-31`, `CA-32`.

### Cenário 27 — Falha antes do commit do `Execute` — integração

```gherkin
Given a base com as spt de teste
When  a transação é executada com <situação>
Then  o resultado tem <erro>, <reportável>
And   o log não tem linha nova
And   a chave fica em 3 com o erro <erro>
And   o runner não registrou a máscara 24
```

| situação | erro | reportável |
|---|---|---|
| `ApplyRuleAsync` devolvendo `Business` `62201` | `62201` | sem o `Business` padrão |
| a nota com o texto `""` | `Business` `60100` do `Validate` | sem o `Business` padrão |
| `bks_test.spt_test_execute_fails`, que recusa no `Execute` com `Business` `62202` | `62202` | sem o `Business` padrão |

**Critérios de aceite cobertos:** `CA-33`, `CA-34`, `CA-40`.

### Cenário 28 — Herança da saída — unitário

```gherkin
Given um runner dublê com Execute devolvendo {"transaction_id": 41} e Confirm devolvendo <saída do Confirm>
When  a nota é executada
Then  o resultado traz <saída>
```

| saída do Confirm | saída |
|---|---|
| vazia | `{"transaction_id": 41}` |
| `{"receipt": "r-1"}` | `{"receipt": "r-1"}` |

**Critério de aceite coberto:** `CA-35`.

### Cenário 29 — Compensação pela ação do `Execute` — integração

```gherkin
Given um executor da nota cujo ExecuteAsync chama a spt e depois devolve Business 62203
When  a nota é executada com o texto "olá" e a chave "k-29"
Then  a spt foi chamada com a máscara 24 depois do Execute
And   o log fica (P, marcado), e a nota não existe mais
And   a chave fica em 3 com o erro 62203, não com o 60999
And   o resultado tem Business 62203, sem o Business padrão, e TransactionId preenchido
```

A ausência de `try` e `catch` no executor do teste é conferida por inspeção.

**Critérios de aceite cobertos:** `CA-36`, `CA-37`.

### Cenário 30 — Compensação pela recusa do `Confirm` — integração

```gherkin
Given a base com as spt de teste
And   bks_test.spt_test_confirm_refuses, que recusa no Confirm com Business 62204
When  a transação dela é executada
Then  a spt foi chamada com a máscara 24
And   a chave fica em 3 com o erro 62204
And   o resultado tem Business 62204
```

**Critério de aceite coberto:** `CA-38`.

### Cenário 31 — Compensação que falha — integração

```gherkin
Given a base com as spt de teste
And   bks_test.spt_test_cancel_fails, que recusa no Confirm com Business 62204 e falha no Cancel
When  a transação dela é executada
Then  o resultado tem Business 62204 seguido de Infrastructure 50204
And   o log fica (P, null) e a chave em 1
```

**Critério de aceite coberto:** `CA-39`.

### Cenário 32 — Cancelamento entre `Execute` e `Confirm` — unitário

```gherkin
Given um runner dublê que, ao responder o Execute, cancela o token da chamada
When  a nota é executada com esse token
Then  o runner registrou a máscara 24 depois do Execute
And   o token recebido pela chamada do Cancel não está cancelado
And   OperationCanceledException propaga para o chamador
```

**Critério de aceite coberto:** `CA-41`.

### Cenário 33 — Ação que não chama a `spt` — integração

```gherkin
Given <transação>, com um executor cujo ExecuteAsync devolve sucesso sem chamar a spt
When  a transação é executada
Then  o resultado tem Infrastructure 50201 e o Business padrão
And   o log não tem linha nova
```

| transação |
|---|
| a nota, sobre `bks_sample.spt_sample_note` |
| a leitura da nota, sobre `bks_sample.spt_sample_note_read` |

**Critério de aceite coberto:** `CA-43`.

### Cenário 34 — Segunda chamada na mesma ação — unitário

```gherkin
Given <transação>, com um executor cuja ação <ação> chama o BksSptCall<T> duas vezes
When  a transação é executada
Then  o resultado tem Infrastructure 50202
And   o runner registrou uma chamada só para essa ação
```

| transação | ação |
|---|---|
| a nota | `ExecuteAsync` |
| a nota | `ValidateAsync` |
| a leitura da nota | `ExecuteAsync` |

**Critério de aceite coberto:** `CA-44`.

### Cenário 35 — Exceção do consumidor — unitário

```gherkin
Given <origem> que lança <exceção>, antes do Execute
When  a nota é executada
Then  <resultado>
```

| origem | exceção | resultado |
|---|---|---|
| a fábrica do envelope | `InvalidOperationException` | `Infrastructure` `50002` e o `Business` padrão |
| `ApplyRuleAsync` | `InvalidOperationException` | `Infrastructure` `50002` e o `Business` padrão |
| a fábrica do envelope | `OperationCanceledException` | a exceção propaga |
| `ApplyRuleAsync` | `OperationCanceledException` | a exceção propaga |

**Critério de aceite coberto:** `CA-45`.

### Cenário 36 — `BksActionMessage.From` — unitário

```gherkin
Given um envelope da nota
When  BksActionMessage.From é chamado com <corpo>
Then  ArgumentException é lançada
```

| corpo |
|---|
| a `string` `"olá"` |
| o próprio envelope |

**Critério de aceite coberto:** `CA-46`.

### Cenário 37 — A consulta como transação completa — integração

```gherkin
Given uma nota executada e confirmada, e a contagem das linhas do log e da chave
When  a leitura da nota é executada para ela
Then  o resultado traz o texto da nota, com TransactionId nulo
And   a spt foi chamada com as máscaras 1, 2 e 4, nessa ordem
And   a porta da chave não foi chamada
And   o log e a chave têm a mesma contagem de antes
```

```gherkin
Given o código SAMPLE.NOTE.NOLOG sobre bks_sample.spt_sample_note, com writes_log e uses_idempotency falsos
When  a transação dele é executada com o texto "olá"
Then  o resultado tem Infrastructure 50600 e o Business padrão
And   a spt não foi chamada com a máscara 8
And   a nota, o log e a chave não têm linha nova
```

**Critérios de aceite cobertos:** `CA-47`, `CA-48`.

### Cenário 38 — Procedure inexistente — integração

```gherkin
Given o catálogo da nota apontando bks_sample.spt_missing
When  a nota é executada
Then  o resultado tem Infrastructure 50103, e a mensagem contém "bks_sample.spt_missing"
And   a nota e o log não têm linha nova
```

**Critério de aceite coberto:** `CA-49`.

### Cenário 39 — Tempo limite no `Execute` — integração

```gherkin
Given bks_test.spt_test_sleep, que dorme dois segundos no Execute, e timeout_seconds <limite>
When  a transação dela é executada
Then  o resultado é <resultado>
```

| limite | resultado |
|---|---|
| `1` | `Infrastructure` `50104` e o `Business` padrão; a máscara `24` não foi chamada; a chave fica em 1 |
| `0` | sucesso |

**Critério de aceite coberto:** `CA-50`.

### Cenário 40 — Classificação e origem do erro — integração

```gherkin
Given a base com as spt de teste
When  a transação de <situação> é executada
Then  o primeiro erro tem <tipo>, <código> e <origem>
And   a coleção <reportável>
```

| situação | tipo | código | origem | reportável |
|---|---|---|---|---|
| `bks_test.spt_test_business_59000`, que declara `Business` `59000` | `Business` | `59000` | `SqlBusiness` | não tem o `Business` padrão |
| `bks_test.spt_test_raise`, que cai no `EXCEPTION` | `Infrastructure` | `50500` | `SqlTransaction` | tem o `Business` padrão, e nenhuma mensagem do banco |
| a nota com a string de conexão numa porta fechada | `Infrastructure` | `50105` | `Network` | tem o `Business` padrão |

**Critérios de aceite cobertos:** `CA-51`, `CA-52`, `CA-53`.

### Cenário 41 — Action sem bloco — integração

```gherkin
Given bks_test.spt_test_no_confirm_block, igual à nota sem o negócio do bloco Confirm
When  a transação dela é executada
Then  o resultado é sucesso, e o log fica (C, null)
```

**Critério de aceite coberto:** `CA-54`.

### Cenário 42 — Máscara inválida — unitário

```gherkin
Given o ponto interno que monta a máscara
When  ele monta a máscara Execute | Confirm
Then  devolve Contract 40006
And   o runner dublê não foi chamado
```

**Critério de aceite coberto:** `CA-55`.

### Cenário 43 — O runner devolve o estado — integração

```gherkin
Given um contexto da transação montado para a nota
When  o runner PostgreSQL chama a spt da nota com Execute | Register
Then  o resultado traz status 0, a saída, o erro nulo e transaction_id maior que zero
And   o contexto passado tem os mesmos valores de antes da chamada
```

**Critério de aceite coberto:** `CA-56`.

### Cenário 44 — Descarte devolve a conexão ao pool — integração

```gherkin
Given uma sessão que já executou a nota
When  DisposeAsync é chamado
Then  a conexão da sessão está no estado Closed
And   a conexão física segue aberta e ociosa no pg_stat_activity, devolvida ao pool
```

**Critério de aceite coberto:** `CA-57`.

### Cenário 45 — `raw_data` herdado — integração

```gherkin
Given uma transação P no log com info_execute.output = {"transaction_id": 7}, e a chave em 1
When  spx_log_transaction roda a etapa 2 do Confirm com p_output <saída>
Then  o raw_data da chave é <raw_data>
```

| saída | raw_data |
|---|---|
| nulo | `{"transaction_id": 7}` |
| `{"receipt": "r-1"}` | `{"receipt": "r-1"}` |

**Critério de aceite coberto:** `CA-58`.

### Cenário 46 — Erro da causa na chave pela `spt` — integração

```gherkin
Given uma nota executada, com a chave em 1
When  spt_sample_note roda com Cancel | Register e o p_payload <payload>
Then  a chave fica em 3 com o erro <erro>
```

| payload | erro |
|---|---|
| `{"compensation": true, "error": {"type": "Business", "code": 62205, "message": "m", "source": "s"}}` | `62205` |
| `{"compensation": true}` | `60999` |

```gherkin
Given app/sql/postgresql/templates/spt_template.sql
When  o bloco Cancel e a etapa 2 do registro são lidos
Then  a etapa 2 recebe p_payload->'error' como p_error, quando presente
```

**Critério de aceite coberto:** `CA-59`.

### Cenário 47 — Os testes do esquema — integração

```gherkin
Given as mudanças do esquema aplicadas
When  os testes de tests/Bks.Engine.Tests/Sql/ rodam
Then  todos passam
```

**Critério de aceite coberto:** `CA-61`.

### Cenário 48 — Sete saltos — arquitetura

```gherkin
Given os dublês completando de forma síncrona e um runner dublê que captura a pilha
When  a nota é executada
Then  a pilha tem no máximo seis métodos do Bks.Engine entre ExecuteAsync e o runner
And   o método do runner PostgreSQL que faz o CALL chama o driver diretamente
And   a sequência dos métodos é a do caminho salto a salto do ARCHITECTURE.md
```

**Critério de aceite coberto:** `CA-62`.

### Cenário 49 — Teto de 30 linhas — arquitetura

```gherkin
Given o código-fonte do runner e do batimento
When  o teste mede as linhas de cada método
Then  nenhum passa de 30
```

```gherkin
Given um método plantado com 31 linhas no código lido pelo teste
When  o teste mede as linhas
Then  o teste recusa o método plantado, nomeando-o
```

**Critério de aceite coberto:** `CA-63`.

### Cenário 50 — Spans — unitário

```gherkin
Given um ActivityListener sobre a fonte Bks.Engine
When  a <transação> é executada
Then  os spans emitidos são <spans>
And   cada bks.spt.exec tem bks.procedure e bks.transaction.action
```

| transação | spans |
|---|---|
| nota, com idempotência | `bks.transaction.execute`, `bks.catalog.resolve`, `step.20`, `bks.idempotency.check`, `step.40` e três `bks.spt.exec` |
| leitura da nota, sem idempotência | `bks.transaction.execute`, `bks.catalog.resolve`, `step.40` e três `bks.spt.exec` |

```gherkin
Given um ActivityListener, e a nota com o texto "sentinela-123"
And   um runner dublê que recusa o Execute com Business 62206
When  a nota é executada
Then  o span bks.transaction.execute tem um evento bks.error por erro da coleção
And   nenhum atributo nem evento de span contém "sentinela-123"
```

```gherkin
Given nenhum ActivityListener
When  a nota é executada
Then  nenhuma Activity da fonte Bks.Engine foi criada
```

**Critérios de aceite cobertos:** `CA-64`, `CA-65`.

### Cenário 51 — API de exemplo e o SQL dela — integração

```gherkin
Given a base, só com a instalação do esquema
When  os scripts de samples/Bks.Engine.Sample.Api/sql/ são aplicados na ordem
Then  nenhum script falha
And   o catálogo tem as seis linhas ativas da API de exemplo
And   cada linha tem writes_log, uses_idempotency e rule_in_spt como na tabela da regra 73
And   a linha de WALLET.PASSWORD.VALIDATE tem writes_log e uses_idempotency falsos
And   a API de exemplo compila na solution
```

**Critério de aceite coberto:** `CA-66`.

### Cenário 52 — `.http` e senha — inspeção

```gherkin
Given a API de exemplo no ar, sobre um PostgreSQL local com o sql/ dela aplicado
When  cada chamada do .http é executada
Then  cada uma das seis transações tem uma chamada de sucesso e uma de recusa com 422
And   a validação de senha tem uma senha válida e uma inválida
And   depois delas, bks.business_log e bks.idempotency não têm linha de WALLET.PASSWORD.VALIDATE
```

**Critérios de aceite cobertos:** `CA-67`, `CA-68`.

### Cenário 53 — Documentação — inspeção

```gherkin
Given a FEAT entregue
When  os dois README.md, o ARCHITECTURE.md e o README.md de app/sql/ são lidos
Then  o README de app/dotnet/ mostra registro, um executor que grava, uma consulta, as três colunas do catálogo, ExecuteAsync e a compensação
And   o README de app/dotnet/ não cita ADR nem código de spec
And   o ARCHITECTURE traz o caminho salto a salto, a tabela de códigos e a razão do TXC imutável, da configuração pelo catálogo e da compensação
And   o README da API de exemplo diz o que cada rota e cada chamada exercita e como aplicar o sql/
And   o README de app/sql/ registra as mudanças do esquema
And   o writing_guard passa nos quatro
```

**Critérios de aceite cobertos:** `CA-69`, `CA-70`, `CA-71`, `CA-72`.

### Cenário 54 — `p_rows` da chave — integração

```gherkin
Given a chave "k-54" ausente
When  spx_idempotency pede o estado 1
Then  p_rows é 1, a chave fica em 1, e a trilha tem uma linha
```

```gherkin
Given a chave "k-54" em 1, com uma linha de trilha
When  spx_idempotency pede o estado 1 de novo
Then  p_rows é 0
And   a chave e a trilha ficam como estavam
```

```gherkin
Given a chave "k-54" em 1
When  spx_idempotency pede o estado 2 com raw_data = {"note": 1}
Then  p_rows é 1, e a chave fica em 2
```

**Critério de aceite coberto:** `CA-60`.

### Cenário 55 — Corrida na mesma chave — integração

```gherkin
Given duas sessões e a porta da chave envolvida por um dublê que segura as duas depois da consulta da [20]
And   as duas consultas acharam a chave "k-55" ausente
When  as duas são liberadas juntas
Then  uma termina com sucesso
And   a outra devolve Contract 40008 e o Business padrão
And   o log tem uma linha só com a chave "k-55"
And   a chave fica em 2, concluída pela execução que terminou com sucesso
```

**Critério de aceite coberto:** `CA-29`.

### Cenário 56 — Tempo limite no `Confirm` — integração

```gherkin
Given bks_test.spt_test_sleep_confirm, que dorme dois segundos no Confirm, e timeout_seconds 1
When  a transação dela é executada
Then  o resultado tem Infrastructure 50104 e o Business padrão, com TransactionId preenchido
And   o log não tem a marca de estorno: o Cancel não foi chamado
And   a chave fica em 1
```

**Critério de aceite coberto:** `CA-42`.

### Cenário 57 — As colunas do catálogo e a restrição — integração

```gherkin
Given a base, só com a instalação do esquema
When  as colunas writes_log, uses_idempotency e rule_in_spt são lidas em information_schema.columns
Then  as três são boolean, NOT NULL e sem valor padrão
```

```gherkin
Given a base, só com a instalação do esquema
When  uma linha do catálogo é gravada <linha>
Then  o banco <resultado>
```

| linha | resultado |
|---|---|
| sem `writes_log` | recusa com `SQLSTATE` `23502` |
| sem `uses_idempotency` | recusa com `SQLSTATE` `23502` |
| sem `rule_in_spt` | recusa com `SQLSTATE` `23502` |
| `writes_log` falso e `uses_idempotency` verdadeiro | recusa com `SQLSTATE` `23514`, nomeando `ck_transaction_catalog_idempotency_requires_log` |
| `writes_log` verdadeiro e `uses_idempotency` verdadeiro | grava |
| `writes_log` verdadeiro e `uses_idempotency` falso | grava |
| `writes_log` falso e `uses_idempotency` falso | grava |

**Critério de aceite coberto:** `CA-73`.

### Cenário 58 — `writes_log` e o bit — unitário

```gherkin
Given um runner dublê que devolve sucesso e transaction_id 41 no Execute
And   a nota com writes_log <log> e uses_idempotency falso
When  a nota é executada
Then  o runner registrou as máscaras <máscaras>, nessa ordem
```

| log | máscaras |
|---|---|
| verdadeiro | `1`, `18`, `20` |
| falso | `1`, `2`, `4` |

```gherkin
Given o mesmo runner dublê e um executor cujo ExecuteAsync chama a spt e depois devolve Business 62203
And   a nota com writes_log <log> e uses_idempotency falso
When  a nota é executada
Then  o runner registrou a máscara <cancel> depois do Execute
And   nenhuma chamada de Validate levou o bit 16
```

| log | cancel |
|---|---|
| verdadeiro | `24` |
| falso | `8` |

**Critério de aceite coberto:** `CA-74`.

### Cenário 59 — `uses_idempotency` e a `[20]` — unitário

```gherkin
Given os dublês e a nota com writes_log verdadeiro e uses_idempotency <idempotência>
When  a nota é executada duas vezes com a mesma entrada e a chave "k-59"
Then  <resultado>
```

| idempotência | resultado |
|---|---|
| verdadeiro | a porta da chave consultou e registrou `k-59` antes do `Validate` da primeira execução |
| falso | a porta da chave não foi chamada, e as duas execuções terminam com sucesso |

**Critério de aceite coberto:** `CA-75`.

### Cenário 60 — Chave no código sem idempotência — unitário

```gherkin
Given os dublês e a leitura da nota, sem uses_idempotency
When  a leitura da nota é executada com a chave <chave>
Then  o resultado é sucesso
And   o contexto entregue à fábrica do envelope tem IdempotencyKey nulo
And   cada chamada do runner levou p_idempotency_key nulo
And   a porta da chave não foi chamada
```

| chave |
|---|
| nula |
| `""` |
| `"k-60"` |

**Critério de aceite coberto:** `CA-76`.

### Cenário 61 — Regra na `spt` pula o `ApplyRuleAsync` — unitário

```gherkin
Given um runner dublê que devolve sucesso em toda chamada
And   um executor da nota cujo ApplyRuleAsync conta as chamadas
And   a nota com rule_in_spt <regra>
When  a nota é executada
Then  o ApplyRuleAsync foi chamado <vezes>
And   o runner registrou as máscaras 1, 18 e 20, nessa ordem
And   as três chamadas levaram o p_context {"bks": {"rule_in_spt": <regra>}}
```

| regra | vezes |
|---|---|
| `true` | nenhuma vez |
| `false` | uma vez, entre o `Validate` e o `Execute` |

**Critério de aceite coberto:** `CA-77`.

### Cenário 62 — Compensação na consulta — integração

```gherkin
Given uma nota executada e confirmada, e a contagem das linhas do log e da chave
And   um executor da leitura da nota cujo ExecuteAsync chama a spt e depois devolve Business 62203
When  a leitura da nota é executada para ela
Then  a spt foi chamada com a máscara 8 depois do Execute
And   o resultado tem Business 62203, sem o Business padrão, e TransactionId nulo
And   o log e a chave têm a mesma contagem de antes
```

**Critério de aceite coberto:** `CA-78`.

### Cenário 63 — Paridade dos dois modos — integração

```gherkin
Given a base com as spt de teste
And   o código SAMPLE.PARITY.APP, sobre bks_test.spt_test_rule_parity, com rule_in_spt falso e a regra no ApplyRuleAsync
And   o código SAMPLE.PARITY.SPT, sobre a mesma spt, com rule_in_spt verdadeiro
When  cada código é executado com o texto <texto> e uma chave própria
Then  os dois resultados são <desfecho>
And   o log e a chave dos dois ficam no mesmo estado
```

| texto | desfecho |
|---|---|
| `"olá"` | sucesso; log `(C, null)`; chave em 2 |
| `"recusar"` | `Business` `62207`, sem o `Business` padrão; sem linha no log; chave em 3 com `62207` |
| `"recusar-no-execute"` | `Business` `62208`, sem o `Business` padrão; sem linha no log; chave em 3 com `62208`; sem `Cancel` |

O executor de `SAMPLE.PARITY.APP` recusa no `ApplyRuleAsync` os mesmos textos, com os mesmos códigos. O
de `SAMPLE.PARITY.SPT` tem um `ApplyRuleAsync` que falha o teste se for chamado.

**Critério de aceite coberto:** `CA-79`.

### Cenário 64 — Log sem chave — integração

```gherkin
Given a base, só com a instalação do esquema
When  spx_log_transaction roda as duas etapas do Execute e do Confirm com p_idempotency_key nulo
Then  a linha do log fica (C, null), com idempotency_key nulo
And   bks.idempotency e bks.idempotency_attempt não têm linha nova
```

```gherkin
Given uma linha do log com chave nula e status P
When  spx_log_transaction roda as duas etapas do Cancel com p_idempotency_key nulo
Then  a linha fica marcada
And   bks.idempotency e bks.idempotency_attempt não têm linha nova
```

```gherkin
Given uma linha do log com chave nula no tenant "acme" e no canal "wallet"
When  outra linha é gravada com chave nula no mesmo tenant e no mesmo canal
Then  as duas linhas convivem
```

**Critério de aceite coberto:** `CA-80`.

### Cenário 65 — Pontos de regra do template, lidos do contexto — integração

```gherkin
Given app/sql/postgresql/templates/spt_template.sql
When  os blocos Validate e Execute são lidos
Then  cada um tem o ponto de regra
And   o ponto é condicionado a p_context->'bks'->>'rule_in_spt'
And   o template não lê bks.transaction_catalog
```

```gherkin
Given a base com as spt de teste
When  bks_test.spt_test_rule_parity é chamada com Validate, o texto "recusar" e o p_context <contexto>
Then  p_status é <status>
```

| contexto | status |
|---|---|
| `{"bks": {"rule_in_spt": true}}` | `62207` |
| `{"bks": {"rule_in_spt": false}}` | `0` |
| `{}` | `0` |
| nulo | `0` |

**Critério de aceite coberto:** `CA-81`.

### Cenário 66 — Corrida no cadastro de médico — integração

```gherkin
Given a base com o sql/ da API de exemplo aplicado
And   CLINIC.DOCTOR.CREATE registrado no projeto de teste, com executor derivado da base única
And   o runner real envolvido por um dublê que segura as duas sessões depois do Validate
When  as duas sessões executam o cadastro do mesmo médico, com chaves diferentes, e são liberadas juntas
Then  uma termina com sucesso
And   a outra devolve Business 62301, do Execute, sem o Business padrão
And   a recusada não chamou o Cancel e não deixou linha no log
And   a chave da recusada fica em 3 com o 62301
And   a tabela de médicos tem uma linha só desse médico
```

**Critério de aceite coberto:** `CA-82`.

### Emenda de 2026-12-01

Os cenários 67 a 96 cobrem os critérios `CA-83` a `CA-118` da emenda. Valem as mesmas convenções. "O
kit" é o de execução ponta a ponta da suíte, e "o detector" é o da guarda de arquitetura do cenário.

### Cenário 67 — Exceção depois do `Execute` compensa — integração

```gherkin
Given a nota, com um executor cuja ação <ação> lança InvalidOperationException <momento>
And   a chave "k-67-<caso>"
When  a nota é executada
Then  o runner registrou a máscara 24 depois do Execute
And   o resultado tem Infrastructure 50002, origem Engine, e o Business padrão
And   o resultado leva o TransactionId do Execute
And   bks.idempotency de "k-67-<caso>" tem status 3 e error.code 50002
And   a linha do log está (P, marcado)
```

| caso | ação | momento |
|---|---|---|
| a | `ExecuteAsync` | depois da chamada à `spt` |
| b | `ConfirmAsync` | antes da chamada à `spt` |

**Critérios de aceite cobertos:** `CA-83` e `CA-84`.

### Cenário 68 — Exceção depois do `Confirm` commitado não compensa — unitário

```gherkin
Given a nota, com um executor cuja ação ConfirmAsync lança InvalidOperationException depois da spt
When  a nota é executada
Then  o runner não registrou chamada com a máscara 24 nem 8
```

**Critério de aceite coberto:** `CA-84`, o limite da regra 85.

### Cenário 69 — Cancelamento da chamada com `50203` — integração

```gherkin
Given o motor com DefaultFailureCode 60777
And   um gancho do kit que cancela o token da chamada depois do Execute da nota
When  a nota é executada com a chave "k-69"
Then  OperationCanceledException propaga para o chamador
And   a mensagem do Cancel tem error.type "Infrastructure" e error.code 50203
And   bks.idempotency de "k-69" tem status 3 e error.code 50203
And   info_cancel -> 'input' -> 'error' ->> 'code' do log é "50203"
And   nenhuma linha grava 60777 nem 60999
```

**Critério de aceite coberto:** `CA-85`.

### Cenário 70 — Origem `Application` — unitário e inspeção

```gherkin
Given o enum BksErrorOrigin
Then  Application vale 5
And   os valores 0 a 4 seguem os de hoje
Given o código-fonte dos dublês de consumidor da suíte e dos executores da API de exemplo
Then  nenhum cria BksError com BksErrorOrigin.Engine
```

**Critério de aceite coberto:** `CA-86`.

### Cenário 71 — Fonte declarada pela `spt` — integração

```gherkin
Given uma spt de teste que recusa no Execute com p_error de source <source>
When  a transação é executada com um ActivityListener
Then  o BksError tem Source <fonte>
And   o atributo bks.error.source do evento de erro no span é <fonte>
```

| source | fonte |
|---|---|
| `"bks_test.spt_test_source"` | `"bks_test.spt_test_source"` |
| ausente | a do tradutor, `SptReply.ErrorOf` |
| `""` | a do tradutor, `SptReply.ErrorOf` |

**Critério de aceite coberto:** `CA-87`.

### Cenário 72 — Construtor público de `BksError` intacto — arquitetura

```gherkin
Given o tipo BksError por reflexão
Then  ele tem um construtor público só
And   a assinatura é (BksErrorType, BksErrorOrigin, int, string, string, string), com os dois últimos opcionais
And   a fábrica da fonte declarada não é pública
```

**Critério de aceite coberto:** `CA-87`.

### Cenário 73 — `From<T>` — unitário e arquitetura

```gherkin
Given um envelope da nota
When  BksActionMessage.From<T> é chamado com <corpo>
Then  <resultado>
```

| corpo | resultado |
|---|---|
| a `string` `"olá"` | `ArgumentException` |
| o próprio envelope | `ArgumentException` |
| um `record` com `text` | a mensagem guarda o corpo |

```gherkin
Given BksActionMessage por reflexão
Then  nenhum membro público recebe parâmetro do tipo object
And   From é genérico, com a restrição notnull
Given um envelope de teste com TOut sem restrição que não sobrescreve ToConfirmMessage
Then  a suíte compila com TreatWarningsAsErrors
And   o ToConfirmMessage padrão devolve a saída como corpo
```

**Critério de aceite coberto:** `CA-88`.

### Cenário 74 — `BksErrorCodes` — arquitetura

```gherkin
Given o tipo BksErrorCodes por reflexão
Then  é public static, no namespace Bks.Engine.Sessions.Results
And   tem exatamente as 35 constantes int da regra 90, com nome e valor da tabela
```

**Critério de aceite coberto:** `CA-89`.

### Cenário 75 — Constante e código produzido — unitário e integração

```gherkin
Given <origem> que produz o erro
When  o erro é produzido
Then  o código é BksErrorCodes.<constante>
```

| origem | constante |
|---|---|
| cada fábrica interna de erro do C#, um caso por método | a constante do código dela |
| a `spx_log_transaction` no `Cancel` sem erro | `TransactionNotCompleted` |
| a `spx_reverse_transaction`, uma recusa por código | `ReversalOriginalNotFound` a `ReversalAlreadyConfirmed` |
| o template com exceção inesperada | `SptUnexpectedFailure` |
| o template chamado sem o bit de log | `SptCalledWithoutLog` |

```gherkin
Given BksEngineOptions sem configuração
Then  DefaultFailureCode é BksErrorCodes.TransactionNotCompleted
```

**Critério de aceite coberto:** `CA-90`.

### Cenário 76 — Sem número solto de código — arquitetura

```gherkin
Given o detector de literal de código
Then  nenhum literal inteiro de 40000 a 79999 existe em src/Bks.Engine/ fora de BksErrorCodes
And   o detector acusa o literal 50105 plantado numa amostra
And   o detector aceita BksErrorCodes.DatabaseFailure na mesma amostra
```

**Critério de aceite coberto:** `CA-91`.

### Cenário 77 — `PostgreSqlConnection.Of` — unitário e inspeção

```gherkin
Given uma IDatabaseConnection de outro tipo
When  PostgreSqlConnection.Of é chamado
Then  InvalidOperationException é lançada
Given o código-fonte de Internal/Database/PostgreSql/
Then  nenhum cast direto para PostgreSqlConnection existe fora de Of
```

**Critério de aceite coberto:** `CA-92`.

### Cenário 78 — Schema lido sem bloqueio — unitário e arquitetura

```gherkin
Given o código-fonte de src/Bks.Engine/
Then  nenhum GetAwaiter().GetResult(), .Result nem .Wait() sobre tarefa existe
Given um catálogo com input_schema ilegível
When  a nota é executada com um ActivityListener
Then  o resultado tem Infrastructure 50102
And   o span tem bks.exception.type com o tipo da exceção do leitor
Given um token cancelado durante a leitura do schema
Then  OperationCanceledException propaga
```

**Critério de aceite coberto:** `CA-93`.

### Cenário 79 — Guarda de `ConfigureAwait(false)` — arquitetura

```gherkin
Given o detector de ConfigureAwait
Then  nenhuma violação existe em src/Bks.Engine/
And   o detector acusa <plantado>
And   o detector aceita <legítimo>
```

| plantado | legítimo |
|---|---|
| `await Task.Delay(1);` | `await Task.Delay(1).ConfigureAwait(false);` |
| `await using var c = Open();` | `await using var c = Open().ConfigureAwait(false);` |

**Critério de aceite coberto:** `CA-94`.

### Cenário 80 — Sem variância no registro — arquitetura

```gherkin
Given ITransactionBinding<TIn, TOut> por reflexão
Then  nenhum dos dois parâmetros genéricos declara variância
```

**Critério de aceite coberto:** `CA-95`.

### Cenário 81 — Máscara e tradução pela linha do catálogo — unitário e arquitetura

```gherkin
Given ActionMask.Compose e SptReply.Translate por reflexão
Then  nenhum parâmetro é bool
And   ambos recebem CatalogEntry
And   CatalogEntry está no namespace de Internal/Domain/
And   nenhum tipo de Internal/Domain/ referencia Bks.Engine.Internal.Ports
And   os casos de ActionMaskTests seguem com o mesmo resultado
```

**Critério de aceite coberto:** `CA-96`.

### Cenário 82 — Compensação sem função de ordem superior — arquitetura

```gherkin
Given ActionGateway.CompensateAsync por reflexão
Then  nenhum parâmetro é Func, Action nem outro delegate
And   os cenários 29, 30, 31, 62 e 67 seguem verdes
```

**Critério de aceite coberto:** `CA-97`.

### Cenário 83 — Métodos com nome de verbo — arquitetura

```gherkin
Given BksTransactionalExecutor, ActionGateway e CompleteExecution por reflexão
Then  nenhum método privado se chama RuledAsync, ConfirmedAsync, Replied, AuthorizedRowAsync, WithReportable nem Reported
```

**Critério de aceite coberto:** `CA-98`.

### Cenário 84 — Uma instância de `JsonSerializerOptions` — arquitetura

```gherkin
Given o código-fonte de src/Bks.Engine/
Then  existe uma só criação de JsonSerializerOptions
And   a mensagem, o tradutor e o batimento usam essa instância
And   o cenário 20, o batimento contra o serializador do motor, segue verde
```

**Critério de aceite coberto:** `CA-99`.

### Cenário 85 — Teto de 30 linhas na árvore — arquitetura

```gherkin
Given o MethodLengthTests
Then  ele mede todo método de src/Bks.Engine/
And   nenhum passa de 30 linhas
And   a lista nominal de exceções está vazia
And   o teste acusa um método de 31 linhas plantado numa amostra
```

**Critério de aceite coberto:** `CA-100`.

### Cenário 86 — Comentários da suíte em português — inspeção

```gherkin
Given os comentários de tests/Bks.Engine.Tests/
Then  nenhum está em inglês
And   os nomes de teste e as mensagens dos detectores não mudaram
```

**Critério de aceite coberto:** `CA-101`.

### Cenário 87 — Documentação do motor e do SQL — inspeção

```gherkin
Given o ARCHITECTURE.md e o README.md do motor e o ARCHITECTURE.md e o README.md de app/sql/
Then  o texto e a tabela do caminho de ExecuteAsync dizem o mesmo número de saltos, conferido no código
And   a causa do Cancel no cancelamento é o 50203
And   a tabela de códigos tem o 50203 e a constante de cada código
And   a compensação da exceção depois do Execute está descrita
And   o README do motor não tem o aviso de estado, lista NJsonSchema e Dapper com as versões do .csproj e trata um código pela constante
And   o SQL explica a ausência de chave estrangeira, a limpeza conjunta da chave e da trilha, os dois porquês da TASK-053 e o jsonb_build_object
And   a documentação XML de TransactionTelemetry está sobre o membro que descreve, e TagRefusal tem a sua
And   o writing_guard passa nos quatro arquivos
```

O `ARCHITECTURE.md` do SQL é a § 10 do `app/dotnet/ARCHITECTURE.md`, onde a arquitetura do esquema já
mora; `app/sql/` não tem `ARCHITECTURE.md` próprio.

**Critérios de aceite cobertos:** `CA-102`, `CA-103` e `CA-104`.

### Cenário 88 — Superfície e vocabulário depois da emenda — arquitetura

```gherkin
Given a lista aprovada em PublicApi/ e o VOCABULARIO.md
Then  BksErrorCodes, cada constante, BksErrorOrigin.Application e From<T> estão na lista aprovada
And   From(System.Object) não está
And   BksErrorCodes está no VOCABULARIO.md como entregue, em Bks.Engine.Sessions.Results
And   a guarda de superfície aprovada e a de vocabulário passam
Given as decisões da fonte da spt e do 50203
Then  cada uma tem a nota de redação da regra 105
```

**Critério de aceite coberto:** `CA-105`.

### Cenário 89 — Recusas da API de exemplo — integração e unitário

```gherkin
Given a API de exemplo sobre o sql/ dela, com o provedor de data de referência em <data>
When  <transação> é executada com <entrada>
Then  o resultado tem <código>, com origem <origem>
```

| transação | entrada | data | código | origem |
|---|---|---|---|---|
| `WALLET.PASSWORD.VALIDATE` | senha errada | — | `62101` | `SqlBusiness` |
| `WALLET.PASSWORD.VALIDATE` | conta inexistente | — | `62101` | `SqlBusiness` |
| `WALLET.BALANCE.GET` | conta inexistente | — | `62102` | `SqlBusiness` |
| `GYM.STUDENT.CREATE` | nascimento a 13 anos e 364 dias da data | `2026-12-01` | `62201` | `Application` |
| `GYM.WORKOUT.GET` | dia sem treino | — | `62202` | `SqlBusiness` |
| `GYM.STUDENT.CREATE` | aluno sem nome | — | `62203` | `SqlBusiness` |
| `CLINIC.DOCTOR.CREATE` | médico já cadastrado | — | `62301` | `SqlBusiness` |
| `CLINIC.SCHEDULE.GET` | médico inexistente | — | `62302` | `SqlBusiness` |

O caso `62201` roda sem host, com o executor e o provedor de data dublê. Os outros rodam sobre a base.

**Critérios de aceite cobertos:** `CA-106` e `CA-110`.

### Cenário 90 — Senha fora do `ToString` — unitário

```gherkin
Given um PasswordInput com a senha "s3nh@-90"
When  ToString é chamado
Then  o texto não contém "s3nh@-90"
And   PasswordInput é sealed class, e não record
```

**Critério de aceite coberto:** `CA-107`.

### Cenário 91 — `crypt` nos dois caminhos — integração

```gherkin
Given o corpo de wallet.spt_password_validate em pg_proc
Then  o caminho da conta inexistente chama crypt contra um hash bf fixo
And   o caminho da conta existente chama crypt contra o hash da conta
And   as duas recusas têm o código 62101 e a mesma mensagem
```

**Critério de aceite coberto:** `CA-108`.

### Cenário 92 — `confirmed` sem padrão — integração

```gherkin
Given o sql/ da API de exemplo aplicado
Then  nenhuma coluna confirmed tem DEFAULT em information_schema.columns
When  um INSERT em <tabela> omite confirmed
Then  o banco recusa com NOT NULL
When  um INSERT em <tabela> grava a linha que o CHECK proíbe
Then  o banco recusa com check_violation
```

| tabela |
|---|
| a do aluno |
| a do médico |

O `CHECK` vale só para o médico: `confirmed OR transaction_id IS NOT NULL`. No aluno o
`transaction_id` já é `NOT NULL` e não há linha a proibir, então a tabela do aluno passa só pela
falta de `DEFAULT` e pelo `NOT NULL`.

**Critério de aceite coberto:** `CA-109`.

### Cenário 93 — `spt` e chamadas do exemplo conformes — integração e inspeção

```gherkin
Given <spt> do exemplo
Then  os blocos aparecem na ordem do template
And   o Cancel passa o p_payload -> 'error' à etapa 2
And   a linha do template sobre a recusa de negócio está no handler
And   a recusa no Execute de uma consulta usa RAISE, e não RETURN
```

| spt |
|---|
| as seis do exemplo, em `[Theory]` |

```gherkin
Given cada corpo do Bks.Engine.Sample.Api.http
Then  ele passa no input_schema do código que a rota chama, no catálogo do exemplo
Given GYM.STUDENT.CREATE e CLINIC.DOCTOR.CREATE
Then  TValidation é diferente de TOut
Given o código-fonte de TransactionEndpoints.KeyOf
Then  ele chama RequestHeaders.Optional, e a regra do cabeçalho opcional não se repete
```

**Critérios de aceite cobertos:** `CA-111`, `CA-112`, `CA-113` e `CA-114`.

### Cenário 94 — Códigos de teste fora da faixa do exemplo — inspeção

```gherkin
Given o bks_test.sql e tests/Bks.Engine.Tests/
Then  nenhum código 62200 a 62299 aparece
And   os códigos de teste estão em 629xx
```

Os arquivos `SampleApi*` da suíte ficam fora da inspeção: eles testam a API de exemplo e conferem os
códigos `622xx` dela, como pedem os cenários 89 e 93.

**Critério de aceite coberto:** `CA-115`.

### Cenário 95 — SQL do motor — integração

```gherkin
Given <spt> da demonstração com a chave "k-95-<n>"
When  o Cancel é chamado <com ou sem> error no p_payload
Then  a chave conclui em 3 com <código>
```

| n | spt | com ou sem | código |
|---|---|---|---|
| 1 | `spt_sample_note_reversal`, 920 | com `62905` | `62905` |
| 2 | `spt_sample_note_reversal`, 920 | sem | `60999` |
| 3 | `spt_sample_note_read`, 930 | com `62905` | `62905` |
| 4 | `spt_sample_note_read`, 930 | sem | `60999` |

```gherkin
Given o corpo de bks.spx_idempotency e de bks.spx_log_transaction
Then  nenhuma comparação de estado da chave nem de ação usa literal
And   bks.spx_idempotency não tem subconsulta sobre bks.idempotency
And   bks.spx_log_transaction tem um bloco marcado por transição e nenhuma variável escrita e nunca lida
And   LogRoutineTests e IdempotencyRoutineTests seguem verdes, sem mudança de asserção
```

**Critérios de aceite cobertos:** `CA-116` e `CA-117`.

### Cenário 96 — `50500` com a rotina e guarda de comentário no SQL — integração e arquitetura

```gherkin
Given uma spt da demonstração que chama uma spx que falha com 22023
When  a spt é chamada
Then  p_error tem code 50500, routine com o nome e a linha da spx, e nenhum texto da mensagem do banco
Given as spt 910, 920 e 930
Then  o teste de conformidade com os blocos do template passa em cada uma
Given o detector de orçamento de comentário
Then  nenhuma violação existe em app/sql/postgresql/
And   o detector acusa um bloco de seis linhas com -- plantado numa amostra SQL
And   o detector aceita um bloco de cinco linhas
```

**Critério de aceite coberto:** `CA-118`.

## 3. Cenários de Borda

| # | Situação | Entrada / Condição | Resultado esperado | Tipo |
|---|----------|-------------------|-------------------|------|
| `E1` | Chave só com espaços (regra 13) | chave `"   "` na nota, com idempotência | `Contract` `40007`, depois da leitura do catálogo | Limite |
| `E2` | Chave no código sem idempotência (regra 13) | leitura da nota sem chave, e com chave | as duas executam; a porta da chave não é chamada; a `spt` recebe `p_idempotency_key` nulo | Validação |
| `E3` | Canal ausente (regra 10) | sessão sem `Channel` | log e chave gravados com canal `''` | Limite |
| `E4` | Duas sessões, mesma chave, ao mesmo tempo (regra 26) | duas sessões executam a nota com `"k-e4"`, sem sincronização forçada, cem vezes | em toda rodada, uma confirma e a outra recusa com `40008`; a chave fica concluída com 2 pela primeira | Concorrência |
| `E5` | Uso concorrente da sessão, depois de liberada (regra 24) | uma segunda chamada depois de a primeira terminar | executa normalmente: a marca de chamada em curso foi limpa | Concorrência |
| `E6` | Uso concorrente na falha (regra 24) | a primeira chamada termina com exceção | a próxima chamada da sessão executa | Concorrência |
| `E7` | Banco cai no meio (regra 57) | a conexão é derrubada depois do `Execute` e antes do `Confirm` | a compensação também falha: causa `50105` seguida de `50204` | Resiliência |
| `E8` | Banco fora do ar na leitura do catálogo (regra 57) | porta fechada | `Infrastructure` `50105`, origem `Network`; nenhuma `spt` chamada | Resiliência |
| `E9` | Reenvio depois do tempo esgotado no `Confirm` (regras 25 e 43) | a transação de `spt_test_sleep_confirm` reenviada com a mesma chave | `Contract` `40008`; a chave segue em 1 para a apuração da 4c | Resiliência |
| `E10` | Token já cancelado na entrada (regra 65) | `ExecuteAsync` com token cancelado | `OperationCanceledException`; nenhuma porta chamada | Resiliência |
| `E11` | Autorizador que lança (regra 65) | `InvalidOperationException` no autorizador | `Infrastructure` `50002` e o `Business` padrão; catálogo não lido | Resiliência |
| `E12` | Payload grande (regra 50) | texto de um megabyte | gravado e devolvido inteiro | Limite |
| `E13` | Código sem registro (regra 63) | `ExecuteAsync("NAO.EXISTE", …)` | `Contract` `40002`; autorizador não chamado | Validação |
| `E14` | Tipos diferentes do registro (regra 63) | a nota pedida com `TOut` de outro tipo | `Contract` `40003` | Validação |
| `E15` | Recusa de negócio da `spt` não ganha o padrão (regra 66) | a nota com texto `""` | a coleção tem só o `60100` | Validação |
| `E16` | Sem Docker | o contêiner não sobe | os testes de integração falham com a mensagem do Testcontainers; nenhum é pulado | Resiliência |
| `E17` | Senha fora do span (regra 74) | `WALLET.PASSWORD.VALIDATE` com `ActivityListener` | nenhum atributo nem evento contém a senha | Segurança |
| `E18` | Motivo da recusa sem valor sensível (regra 9) | autorizador recusa com motivo que cita o `UserId` | o atributo do span não contém o `UserId` | Segurança |
| `E19` | Reenvio no código sem idempotência (regra 13) | a leitura da nota duas vezes com a chave `"k-e19"` | as duas executam; nenhuma recusa `40008`; `bks.idempotency` sem linha de `k-e19` | Validação |
| `E20` | Log sem idempotência, ponta a ponta (regra 83) | a nota sem chave executada duas vezes com a mesma entrada | as duas confirmam, com `TransactionId` diferentes; duas linhas `(C, null)` no log com chave nula; nenhuma linha nova em `bks.idempotency` | Limite |
| `E21` | Exceção depois do `Execute` na consulta (regra 85) | a leitura da nota com `ExecuteAsync` que lança depois da `spt` | `Cancel` com a máscara `8`; resposta `50002` e o padrão; nenhuma chave nem log | Resiliência |
| `E22` | `Cancel` que falha depois da exceção (regras 42 e 85) | `ConfirmAsync` lança antes da `spt` em `spt_test_cancel_fails` | `50002` seguido de `50204` | Resiliência |
| `E23` | Cancelamento sem idempotência (regra 86) | a nota sem chave, cancelada entre `Execute` e `Confirm` | `Cancel` com `50203`; o log fica `(P, marcado)` com o `50203` em `info_cancel`; nenhuma chave | Limite |
| `E24` | `source` só com espaços (regra 88) | `p_error` com `source` `"   "` | a fonte é a do tradutor | Validação |
| `E25` | `From<T>` com tipo de valor (regra 89) | `BksActionMessage.From(42)` | a mensagem guarda o `42`; o batimento recusa com `40004` contra um schema de objeto | Validação |
| `E26` | Código do consumidor igual ao do motor (regra 90) | executor que devolve `Application` `50002` | o motor repassa o código e a origem do consumidor, sem reclassificar | Validação |
| `E27` | Schema lido uma vez em paralelo (regra 93) | cem execuções simultâneas do mesmo código, com o cache vazio | o leitor do schema roda uma vez por texto; todas executam | Concorrência |

## 4. Cenários Fora de Escopo

| Caso | Motivo para não testar aqui |
|------|-----------------------------|
| replay dos desfechos 1 a 4 da `[20]` e o cache | 4b |
| recuperação, apuração de `CompensationFailed` e do tempo esgotado, pendente, decisão e estorno | 4c |
| a recusa do modo pendente no código sem `writes_log` | 4c, que cria o código da recusa |
| recuperação e estorno de transação com log e sem chave | 4c |
| `[10]`, `[50]`, `Evaluate` e o efeito depois da `spt` sem mudar o resultado | 4d |
| guarda contra a consulta de dado sensível com `writes_log` ligado | o motor não tem essa guarda; a API de exemplo confere a linha dela no cenário 51 |
| atributos do consumidor no `p_context` | fora desta FEAT; o objeto `bks` é do motor |
| métricas e `AddBksEngineTelemetry` | FEAT de telemetria |
| `IBksCipher` | fora da 4a |
| teste automatizado das rotas da API de exemplo | a API de exemplo é só de teste manual; o SQL dela e a corrida do cadastro de médico rodam na suíte |
| SQL Server | fase própria |
| extração da `[20]` do `CompleteExecution` e a `IInFlightMark` | 4b, pelo backlog aprovado |
| `ARCHITECTURE.md` e README do exemplo, `CHANGELOG.md`, deploy do SQL | fechamento do release, pelo backlog aprovado |

## 5. Pré-condições de Ambiente

- SDK do .NET 10; Docker disponível para o Testcontainers.
- As FEATs de composição e sessão e de esquema SQL concluídas.
- `Dapper` 2.1.89 e `NJsonSchema` 11.6.1 no `PACOTES.md` antes do `.csproj`.
- As `spt` de teste, no schema `bks_test`, aplicadas pela suíte e fora do artefato de scripts. Todas
  seguem o template, com `c_persists := true`. Cada uma tem a linha de catálogo que o kit da suíte
  grava, com as três colunas da nota, salvo `spt_test_rule_parity`, que tem duas:

  | `spt` | O que faz |
  |---|---|
  | `spt_test_reads_key` | devolve no `Execute` o status da própria chave |
  | `spt_test_execute_fails` | recusa no `Execute` com `Business` `62202` |
  | `spt_test_confirm_refuses` | recusa no `Confirm` com `Business` `62204` |
  | `spt_test_cancel_fails` | recusa no `Confirm` com `62204` e falha no `Cancel` |
  | `spt_test_confirm_output` | devolve saída no `Confirm` |
  | `spt_test_no_confirm_block` | a nota sem o negócio do bloco `Confirm` |
  | `spt_test_sleep` | dorme dois segundos no `Execute` |
  | `spt_test_sleep_confirm` | dorme dois segundos no `Confirm` |
  | `spt_test_business_59000` | recusa com `type` `Business` e código `59000` |
  | `spt_test_raise` | lança uma exceção sem preencher `p_status` |
  | `spt_test_rule_parity` | a nota com os pontos de regra preenchidos: com `rule_in_spt` verdadeiro no contexto, recusa `"recusar"` no `Validate` com `62207` e `"recusar-no-execute"` no `Execute` com `62208` |

- Os códigos `62201` a `62208` dos cenários são valores de teste, dentro da faixa de negócio. O `62301` é
  o código da clínica na API de exemplo.
- **Pela emenda**, regra 115 da FEAT, os códigos de teste passam de `622xx` para `629xx`, no `bks_test` e
  na suíte; os cenários 1 a 66 os citam pelo número antigo, e a correspondência é a mesma unidade e
  dezena. A emenda acrescenta ao `bks_test` a `spt_test_source`, que recusa no `Execute` com o `source`
  recebido no payload, para o cenário 71, e o gancho do kit que cancela o token depois do `Execute`,
  para o cenário 69.

## 6. Rastreabilidade

- **Feature:** `specs/features/FEAT-transacao-executor.md` — `CA-01` a `CA-82`, origem dos cenários 1 a
  66; regras 1 a 84, origem das bordas `E1` a `E20`. São 82 critérios, 66 cenários e 20 bordas.
- **PRD (documento de requisitos do produto):** `docs/canonical/PRD-bks-motor-sdk.md` (v11).
  - Requisitos de sessão, segurança e contrato: `R6`, `R7`, `R9`, `R10`, `R17` a `R21`, `R24` a `R28`,
    `R30`, `R32`, `R36`, `R38` a `R41`, `R45`.
  - Requisitos de chave, erro e executor: `R62`, `R65`, `R69` a `R79`, `R85`, `R95`, `R101`, `R103`,
    `R104`, `R107` a `R111`, `R114`, `R116`.
  - Critérios de construção `NF26` a `NF33`, e os cenários 1, 2, 15, 19, 20 e 21 do PRD.
- **Contexto:** `docs/canonical/CONTEXT.md` (v18) — § Registro, catálogo e contrato, § O executor,
  § Escopo transacional e quem compensa, § Acesso a dados, § Erros, § Telemetria e § A API de exemplo.
  O draft-07, a conclusão da chave no `Cancel`, o executor único, as três colunas do catálogo, a regra
  configurável e o modo da regra no `p_context` divergem do CONTEXT v18 e entram no próximo canonize.
- **Emenda de 2026-12-01:** `CA-83` a `CA-118`, origem dos cenários 67 a 96; regras 85 a 120, origem
  das bordas `E21` a `E27`. PRD v14: `R63`, `R70`, `R77`, `R85`, `R133`, `RN9`, `RN22`, `RN43`, `RN48`,
  `RN50`, `NF27`, `NF30`, `NF32` e `NF38`. CONTEXT v22. Backlog `outputs/maintainability/backlog-1.0.0.md`,
  coluna "antes da 4b". Ao todo, 118 critérios, 96 cenários e 27 bordas.
