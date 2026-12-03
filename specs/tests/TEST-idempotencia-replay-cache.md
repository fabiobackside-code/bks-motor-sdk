# Test Spec — Idempotência, reenvio e cache

- **Feature:** marco `F2` — o reenvio e o cache, parte 4b da especificação de feature (FEAT) de transação do release 1.0.0
- **Arquivo de feature:** `specs/features/FEAT-idempotencia-replay-cache.md` (aprovada em 2026-12-02)
- **Projeto:** bks-motor-sdk
- **Status:** Concluído em 2026-12-03: os cenários 1 a 27 verdes na suíte, o 28 pela validação da TASK-117, e as inspeções dos cenários 26 e 28 registradas nas TASKs 115 e 116. Aprovado em 2026-12-02
- **Criado:** 2026-12-02

---

## 1. Objetivo

Provar que o reenvio de uma chave concluída devolve a resposta da primeira chamada, igual e sem
executar nada, e que o reenvio de uma chave em andamento recebe `40010`. Provar que o cache só é lido,
que a falha dele segue pelo banco ou recusa com `50301` conforme o registro, e que o que já existia
continua igual. Os cenários cobrem os critérios de aceite `CA-01` a `CA-31` da FEAT.

**Convenção dos cenários.** Vale a convenção do `TEST-transacao-executor.md`, § 1: a base em contêiner,
o motor com tenant `acme`, a sessão com canal `wallet`, "a nota" (`SAMPLE.NOTE`, com log e chave), "a
leitura da nota" e "a nota sem chave". Acrescenta:

- "O cache de teste" é um `IBksIdempotencyCache` da suíte, com quatro modos: vazio, aquecido com
  entradas dadas, fora do ar, devolvendo falha, e lançando exceção. Ele conta as consultas que recebeu.
- "A nota com cache" é o motor com o cache de teste registrado, não crítico; "com cache crítico", com
  `critical: true`.
- "O retrato" de uma chave é a contagem e o conteúdo das linhas de `bks.business_log`,
  `bks.idempotency` e `bks.idempotency_attempt` daquela chave, e da tabela da nota.
- Os códigos de teste ficam na faixa `629xx`, como na suíte atual.

---

## 2. Cenários Principais

### Cenário 1 — Reenvio do sucesso — integração

```gherkin
Given a nota executada e confirmada com a chave "k-01"
And   o retrato da chave "k-01"
When  a nota é executada de novo com a chave "k-01" e a mesma entrada
Then  o resultado é sucesso, com o mesmo TOut e o mesmo TransactionId da primeira chamada
And   o retrato da chave "k-01" é igual ao de antes
And   nenhum span bks.spt.exec foi aberto no reenvio
```

**Critérios de aceite cobertos:** `CA-01`, `CA-08`.

### Cenário 2 — Reenvio da recusa da `spt` — integração

```gherkin
Given a nota recusada pela spt no Execute com Business 62901, chave "k-02"
When  a nota é executada de novo com a chave "k-02"
Then  o resultado tem o mesmo erro: natureza, código, mensagem, fonte e origem
And   não tem o par reportável, porque o erro é Business
And   o retrato da chave "k-02" é igual ao de antes
```

Caso b: a primeira recusa é `Infrastructure` sem envelope (`50105`), e o reenvio traz o mesmo erro e
o reportável padrão.

**Critérios de aceite cobertos:** `CA-02`, `CA-08`.

### Cenário 3 — Reenvio da transação compensada — integração

```gherkin
Given a nota cujo executor lança depois do Execute commitado, com a chave "k-03"
And   a base compensou pelo Cancel com a causa 50002
When  a nota é executada de novo com a chave "k-03"
Then  o resultado tem o erro 50002 gravado no cancelamento, com a origem gravada, e o reportável
And   o TransactionId do resultado é o da transação cancelada
```

**Critério de aceite coberto:** `CA-03`.

### Cenário 4 — Reenvio com a chave em andamento — integração

```gherkin
Given a nota com tempo limite esgotado no Confirm, chave "k-04", que fica em 1
When  a nota é executada de novo com a chave "k-04"
Then  o resultado tem Contract 40010 e o reportável
And   a chave "k-04" segue em 1
```

Reescreve `UncertainOutcomeTests.ResendAfterTheConfirmTimeout_Returns40008_AndTheKeyStaysAt1`.

**Critério de aceite coberto:** `CA-04`.

### Cenário 5 — Reenvio com a chave aguardando decisão — integração

```gherkin
Given a chave "k-05" da nota gravada à mão em 4, com um TransactionId
When  a nota é executada com a chave "k-05"
Then  o resultado tem Contract 40010 e o reportável
And   o retrato da chave "k-05" é igual ao de antes
```

**Critério de aceite coberto:** `CA-05`.

### Cenário 6 — A corrida segue com `40008` — integração

Das duas sessões que leem a chave ausente, uma confirma e a outra recebe `40008`: é o teste com as duas
leituras sincronizadas. O teste das cem rodadas dispara as duas chamadas sem sincronia, e a segunda pode ler
a chave já em andamento, com `40010` pela regra 9, ou já concluída, com o reenvio. Ele confere o que vale nos
três casos: uma execução só por chave, uma linha no log e a chave em 2. *(TASK-113, 2026-12-03)*

**Critério de aceite coberto:** `CA-06`.

### Cenário 7 — Dados brutos fora do `TOut` — integração

```gherkin
Given a chave "k-07" da nota gravada à mão em 2, com raw_data que não desserializa no TOut
When  a nota é executada com a chave "k-07"
Then  o resultado tem Infrastructure 50106 e o reportável
```

**Critério de aceite coberto:** `CA-07`.

### Cenário 8 — Erro gravado sem origem — integração

```gherkin
Given a chave "k-08" gravada à mão em 3, com error sem o campo origin
When  a nota é executada com a chave "k-08"
Then  o erro do resultado tem a origem Engine e os demais campos gravados
```

**Critério de aceite coberto:** `CA-09`.

### Cenário 9 — A origem gravada — integração

```gherkin
Given uma recusa antes do commit do Execute, chave "k-09a"
And   uma compensação pelo Cancel, chave "k-09b"
Then  o error da chave "k-09a" tem origin
And   o erro do info_cancel e da chave "k-09b" tem origin
```

**Critério de aceite coberto:** `CA-10`.

### Cenário 10 — Chave de outro código de transação — integração

```gherkin
Given a nota executada e confirmada com a chave "k-10"
When  o outro código, SAMPLE.NOTE.OTHER, é executado com a chave "k-10"
Then  o resultado tem Contract 40008 e o reportável
And   o retrato da chave "k-10" é igual ao de antes, e nenhuma spt foi chamada
```

Caso b: a chave "k-10b" fica em andamento pela nota, e o outro código também recebe `40008`, não
`40010`. "O outro código" é uma segunda linha de catálogo sobre a mesma `spt` da nota, com log e
chave.

**Critério de aceite coberto:** `CA-30`.

### Cenário 11 — A função devolve o código — integração

```gherkin
Given a chave "k-11" concluída pela nota
When  bks.fcn_idempotency é consultada para "k-11" e para uma chave ausente
Then  a primeira linha traz transaction_code SAMPLE.NOTE
And   a segunda traz outcome 0 e transaction_code nulo
```

**Critério de aceite coberto:** `CA-31`.

### Cenário 12 — Reenvio pelo cache — integração

```gherkin
Given a nota com cache executada e confirmada com a chave "k-12"
And   o cache de teste aquecido com Succeeded(TransactionId, raw_data) lidos da chave "k-12"
When  a nota é executada de novo com a chave "k-12"
Then  o resultado é igual ao do cenário 1
And   o cache recebeu uma consulta, e a consulta ao banco da chave não rodou
And   o span bks.idempotency.check tem cache.outcome hit e replay true
```

Caso b: o cache aquecido com `Failed(...)` devolve o erro como no cenário 2.

**Critérios de aceite cobertos:** `CA-11`, `CA-21`, `CA-22`.

### Cenário 13 — Cache sem a chave — integração

```gherkin
Given a nota com cache vazio executada e confirmada com a chave "k-13"
When  a nota é executada de novo com a chave "k-13"
Then  o resultado vem do banco, igual ao do cenário 1
And   o span tem cache.outcome miss e replay true
```

Na primeira chamada, o span tem `cache.outcome = miss` e não tem `replay`.

**Critérios de aceite cobertos:** `CA-12`, `CA-21`, `CA-22`.

### Cenário 14 — Cache não crítico fora do ar — integração

```gherkin
Given a nota com cache fora do ar, executada e confirmada com a chave "k-14"
When  a nota é executada de novo com a chave "k-14"
Then  o resultado vem do banco, igual ao do cenário 1
And   o span tem cache.outcome failed e um evento com o código do erro do cache, sem a mensagem
```

Caso b: o cache lança exceção com uma mensagem marcada; o resultado é o mesmo, e nenhum span ou evento
contém a mensagem marcada, só o tipo da exceção.

**Critérios de aceite cobertos:** `CA-13`, `CA-15`, `CA-22`, `CA-23`.

### Cenário 15 — Cache crítico fora do ar — integração

```gherkin
Given a nota com cache crítico fora do ar
When  a nota é executada com a chave "k-15", ainda não usada
Then  o resultado tem Infrastructure 50301, origem Engine, e o reportável
And   não há linha de chave, de trilha nem de log para "k-15", e nenhuma spt foi chamada
```

Caso b: o cache crítico lança exceção, e o resultado é o mesmo.

**Critérios de aceite cobertos:** `CA-14`, `CA-15`.

### Cenário 16 — Cancelamento da chamada dentro do cache — unitário

```gherkin
Given o cache de teste que espera o token e um token cancelado durante a consulta
When  a nota com cache é executada
Then  a chamada lança OperationCanceledException, e não devolve 50301 nem segue pelo banco
```

**Critério de aceite coberto:** `CA-15`.

### Cenário 17 — Chave em andamento vai ao banco — integração

```gherkin
Given a nota com cache vazio e a chave "k-17" em 1, por tempo limite
When  a nota é executada com a chave "k-17"
Then  o resultado tem 40010
And   o cache recebeu a consulta, e a resposta veio do banco
```

O tipo `BksIdempotencyEntry` não tem fábrica para "em andamento": o cenário 25 confere a superfície.

**Critério de aceite coberto:** `CA-16`.

### Cenário 18 — O motor não grava no cache — arquitetura

```gherkin
Given a interface IBksIdempotencyCache
Then  ela tem um membro só, FindAsync
And   nenhum tipo do motor chama outro membro do cache de teste além de FindAsync
```

**Critério de aceite coberto:** `CA-17`.

### Cenário 19 — Registro do cache — unitário

```gherkin
When  AddBksIdempotencyCache é chamado duas vezes na mesma composição
Then  a composição falha com BksCompositionException
And   sem chamada, a nota roda sem consultar cache algum
```

**Critério de aceite coberto:** `CA-18`.

### Cenário 20 — Código sem idempotência não consulta o cache — integração

```gherkin
Given a nota sem chave e a leitura da nota, com cache registrado
When  as duas são executadas
Then  o cache não recebeu consulta, e o span bks.idempotency.check não foi aberto
```

**Critério de aceite coberto:** `CA-19`.

### Cenário 21 — Conformidade — unitário

A classe `IdempotencyCacheConformance` roda contra o cache em memória de teste, com os casos da regra 25:
chave ausente, sucesso aquecido, erro aquecido, consulta com tenant, canal, chave ou código diferentes,
e cache derrubado devolvendo falha sem lançar.

**Critério de aceite coberto:** `CA-20`.

### Cenário 22 — A etapa da chave é tipo próprio — arquitetura

```gherkin
Given a etapa da chave extraída do CompleteExecution
Then  o CompleteExecution não referencia IIdempotencyStore nem IBksIdempotencyCache
And   o teste de saltos confere a tabela do ARCHITECTURE.md, com sete saltos ou menos
```

**Critério de aceite coberto:** `CA-24`.

### Cenário 23 — Sem `IInFlightMark` — arquitetura e unitário

```gherkin
Then  o assembly do motor não tem o tipo IInFlightMark
And   duas chamadas simultâneas na mesma sessão seguem recusadas com 40009
```

O segundo passo é o cenário 15 do `TEST-transacao-executor.md`, que roda sem mudança.

**Critério de aceite coberto:** `CA-25`.

### Cenário 24 — Superfície pública — arquitetura

A lista aprovada em `PublicApi/` ganha `IBksIdempotencyCache`, `BksIdempotencyLookup`,
`BksIdempotencyEntry`, `AddBksIdempotencyCache`, as duas constantes de `BksErrorCodes` e os nomes de
`BksDiagnostics`, e nada além disso. O teste da lista passa com o arquivo atualizado.

**Critério de aceite coberto:** `CA-26`.

### Cenário 25 — Forma dos tipos do cache — unitário

```gherkin
Then  BksIdempotencyEntry é sealed record, só com as fábricas Succeeded e Failed
And   Failed exige erro não nulo, e Succeeded exige rawData não vazio
And   BksIdempotencyLookup tem um construtor público, com os quatro campos, que recusa argumento nulo
```

**Critérios de aceite cobertos:** `CA-16`, `CA-26`.

### Cenário 26 — Cache da API de exemplo — integração e inspeção

```gherkin
Given a API de exemplo composta sem configuração de cache
Then  nenhum IBksIdempotencyCache está registrado
Given a configuração Sample:IdempotencyCache:Enabled verdadeira
When  cadastrar aluno roda duas vezes com a mesma chave
Then  o segundo resultado é igual ao primeiro e o cache em memória respondeu
```

Inspeção: o `.http` tem o reenvio de cadastrar aluno e de cadastrar médico, e o README do exemplo
explica como ligar o cache.

**Critério de aceite coberto:** `CA-27`.

### Cenário 27 — Códigos novos como constante — arquitetura

A guarda de número solto continua verde, e `40010` e `50301` aparecem só em `BksErrorCodes`, na tabela
de códigos do `ARCHITECTURE.md` e no `VOCABULARIO.md`.

**Critério de aceite coberto:** `CA-26`.

### Cenário 28 — Build, suíte e documentação — integração e inspeção

```gherkin
When  dotnet build e dotnet test rodam na solução
Then  o build tem 0 Aviso(s) · 0 Erro(s)
And   a suíte não tem falha nem ignorado
And   os testes anteriores passam, com só os dois reescritos pela regra 37 alterados
```

Inspeção: `README.md` e `ARCHITECTURE.md` do motor descrevem o reenvio, o cache, os códigos `40010` e
`50301` e os atributos de telemetria; o README do exemplo, o cache em memória.

**Critérios de aceite cobertos:** `CA-28`, `CA-29`.

---

## 3. Cenários de Borda

| # | Situação | Resultado esperado |
|---|---|---|
| `E1` | reenvio com entrada diferente da primeira, mesma chave e mesmo código | devolve a resposta da primeira chamada: a chave manda, não a entrada |
| `E2` | reenvio do sucesso numa sessão nova, de outro usuário do mesmo canal | devolve a mesma resposta; a autorização roda antes e decide, e a chave é responsabilidade de quem a gera (regra 42 da FEAT) |
| `E3` | mesma chave em canal diferente | chave ausente: executa como chamada nova |
| `E4` | cache aquecido com entrada de outro `TransactionId` que o do banco | o motor devolve o que o cache disse; a suíte de conformidade é quem prova o contrato, não o motor |
| `E5` | cache devolve sucesso com `null` para chave concluída no banco | vai ao banco e devolve o reenvio |
| `E6` | reenvio do sucesso da leitura da nota | não existe: a leitura não usa chave e executa a cada chamada |

---

## 4. Cenários Fora de Escopo

- Devolver o número da transação na chave aguardando decisão: entra com a parte de executar agora e
  decidir depois.
- Recuperação, decisão repetida e estorno.
- Um cache distribuído real: a conformidade é provada com o cache em memória.

---

## 5. Pré-condições de Ambiente

As do `TEST-transacao-executor.md`, § 5: Docker em execução, a imagem `postgres:18-alpine` e as `spt`
de teste em `bks_test`. Acrescenta a linha de catálogo `SAMPLE.NOTE.OTHER`, criada pelo kit de teste
sobre a mesma `spt` da nota. Nenhum pacote novo.

---

## 6. Rastreabilidade

| Critério | Cenários |
|---|---|
| `CA-01` | 1 |
| `CA-02` | 2 |
| `CA-03` | 3 |
| `CA-04` | 4 |
| `CA-05` | 5 |
| `CA-06` | 6 |
| `CA-07` | 7 |
| `CA-08` | 1, 2 |
| `CA-09` | 8 |
| `CA-10` | 9 |
| `CA-11` | 12 |
| `CA-12` | 13 |
| `CA-13` | 14 |
| `CA-14` | 15 |
| `CA-15` | 14, 15, 16 |
| `CA-16` | 17, 25 |
| `CA-17` | 18 |
| `CA-18` | 19 |
| `CA-19` | 20 |
| `CA-20` | 21 |
| `CA-21` | 12, 13 |
| `CA-22` | 12, 13, 14 |
| `CA-23` | 14 |
| `CA-24` | 22 |
| `CA-25` | 23 |
| `CA-26` | 24, 25, 27 |
| `CA-27` | 26 |
| `CA-28` | 28 |
| `CA-29` | 28 |
| `CA-30` | 10 |
| `CA-31` | 11 |
