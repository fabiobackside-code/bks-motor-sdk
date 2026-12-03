# Test Spec — Executar agora, decidir depois

- **Feature:** marco `F3`, primeira metade — o modo pendente e as duas decisões, parte 4c-1 da especificação de feature (FEAT) de transação do release 1.0.0
- **Arquivo de feature:** `specs/features/FEAT-pendente-decisao.md` (aprovada em 2026-12-03)
- **Projeto:** bks-motor-sdk
- **Status:** Concluído em 2026-12-03: os cenários 1 a 24 verdes na suíte, o 25 pela validação da TASK-128 e a inspeção dele registrada na TASK-127. Aprovado em 2026-12-03
- **Criado:** 2026-12-03

---

## 1. Objetivo

Provar que o `ExecutePendingAsync` executa e para antes do `Confirm`, que a chave fica "aguardando
decisão" com a saída e que o reenvio a devolve. Provar que a decisão só aceita o cabeçalho da execução,
segue a tabela de aceitação, devolve a decisão repetida sem chamar a `spt`, reidrata o envelope e, se
falhar, deixa a transação pendente. Os cenários cobrem os critérios de aceite `CA-01` a `CA-26` da FEAT.

**Convenção dos cenários.** Vale a convenção do `TEST-transacao-executor.md`, § 1, e a do
`TEST-idempotencia-replay-cache.md`, § 1. A base roda em contêiner, o motor usa o tenant `acme`, e a
sessão tem canal `wallet`, usuário `u-1` e dispositivo `d-1`. "A nota" é `SAMPLE.NOTE`, com log e chave;
"a nota sem chave" é `SAMPLE.NOTE.NOKEY`, com log e sem idempotência; "a leitura da nota" não grava log.
"O retrato" de uma chave e o cache de teste seguem como lá. Acrescenta:

- "A pendente" é a nota executada por `ExecutePendingAsync` com a chave dada, e `id` é o `TransactionSeqLogId`
  que ela devolveu.
- "A mesma sessão" é uma sessão nova com o mesmo usuário, dispositivo, canal e aprovador da execução.
- "Confirmar" e "cancelar" são `ConfirmPendingAsync` e `CancelPendingAsync` com
  `BksPendingKey(id, "SAMPLE.NOTE")` e a chave dada.
- "A nota com rehydrate" é a nota registrada com `.Envelope(create, rehydrate)`, num `rehydrate` de
  teste que registra a semente e o gravado que recebeu e pode ser programado para devolver nulo ou lançar.
- Os códigos de teste ficam na faixa `629xx`, como na suíte atual.

---

## 2. Cenários Principais

### Cenário 1 — Execução pendente — integração

```gherkin
Given a nota
When  ela é executada por ExecutePendingAsync com a chave "p-01"
Then  o resultado é sucesso, com a saída do Execute e o TransactionSeqLogId id
And   a linha id do log está em P, sem reversed_at e sem info_confirm
And   nenhum span da action Confirm foi aberto
```

**Critério de aceite coberto:** `CA-01`.

### Cenário 2 — A chave aguardando decisão e o reenvio — integração

```gherkin
Given a pendente com a chave "p-02"
Then  a chave "p-02" está em 4, com o transaction_id id e a saída do Execute em raw_data
When  a nota é executada de novo por ExecutePendingAsync com a chave "p-02"
Then  o resultado é sucesso, com a mesma saída e o mesmo TransactionSeqLogId id
And   o retrato da chave "p-02" é igual ao de antes do reenvio
And   nenhum span bks.spt.exec foi aberto no reenvio
```

Caso b: o reenvio da chave "p-02" por `ExecuteAsync` devolve o mesmo resultado, sem executar.

**Critério de aceite coberto:** `CA-02`.

### Cenário 3 — Pendente sem idempotência — integração

```gherkin
Given a nota sem chave
When  ela é executada por ExecutePendingAsync sem chave, duas vezes
Then  os dois resultados são sucesso, com TransactionSeqLogId diferentes
And   as duas linhas do log estão em P, com idempotency_key nula
And   bks.idempotency não tem linha nova
```

**Critério de aceite coberto:** `CA-03`.

### Cenário 4 — Pendente e decisão sem log — integração

```gherkin
Given a leitura da nota, sem writes_log
When  ela é chamada por <rota>
Then  o resultado tem Contract 40011
And   nenhum span bks.spt.exec foi aberto
```

| rota |
|---|
| `ExecutePendingAsync` |
| `ConfirmPendingAsync`, com `BksPendingKey(1, "SAMPLE.NOTE.READ")` |
| `CancelPendingAsync`, com `BksPendingKey(1, "SAMPLE.NOTE.READ")` |

**Critério de aceite coberto:** `CA-04`.

### Cenário 5 — Falha depois do Execute no pendente — integração

```gherkin
Given a nota com um executor que lança exceção depois de a spt do Execute devolver sucesso
When  ela é executada por ExecutePendingAsync com a chave "p-05"
Then  o resultado tem Infrastructure 50002
And   a linha do log tem reversed_at e info_cancel
And   a chave "p-05" está em 3
```

**Critério de aceite coberto:** `CA-05`.

### Cenário 6 — Falha ao gravar a chave em 4 — unitário

```gherkin
Given a nota com um repositório de chave de teste que falha na gravação do estado 4
When  ela é executada por ExecutePendingAsync com a chave "p-06"
Then  o resultado é sucesso, com a saída do Execute e o TransactionSeqLogId
And   o span bks.idempotency.check tem o evento bks.error com o tipo da exceção e sem a mensagem
```

Caso b, integração: com a gravação do estado 4 desviada no teste, a chave "p-06b" fica em 1, e a
confirmação pela mesma sessão é aceita.

**Critério de aceite coberto:** `CA-06`.

### Cenário 7 — O cache não guarda a pendente — integração

```gherkin
Given a nota com cache, vazio
And   a pendente com a chave "p-07"
When  a nota é executada de novo por ExecutePendingAsync com a chave "p-07"
Then  o cache de teste recebeu a consulta e devolveu miss
And   o resultado é o reenvio pelo banco, com o TransactionSeqLogId id
And   o cache de teste registra zero escritas
```

**Critério de aceite coberto:** `CA-07`.

### Cenário 8 — Confirmar a pendente — integração

```gherkin
Given a pendente com a chave "p-08"
When  a mesma sessão confirma com a chave "p-08"
Then  o resultado é sucesso, com a saída do Confirm, ou a do Execute se a do Confirm for vazia, e o TransactionSeqLogId id
And   a linha id do log está em C, com info_confirm e completed_at
And   a chave "p-08" está em 2, com os dados brutos da confirmação
```

**Critério de aceite coberto:** `CA-08`.

### Cenário 9 — Cancelar a pendente — integração

```gherkin
Given a pendente com a chave "p-09"
When  a mesma sessão cancela com a chave "p-09"
Then  o resultado é sucesso, com a saída do Cancel, ou a do Execute se a do Cancel for vazia, e o TransactionSeqLogId id
And   a linha id do log tem reversed_at e info_cancel com o erro Business 60705
And   a chave "p-09" está em 3, com o erro 60705
When  a nota é executada de novo por ExecutePendingAsync com a chave "p-09"
Then  o resultado tem Business 60705, sem executar
```

**Critério de aceite coberto:** `CA-09`.

### Cenário 10 — Cabeçalho diferente — integração

```gherkin
Given a pendente com a chave "p-10", executada com o aprovador "a-1"
When  uma sessão com <campo> diferente decide <decisão> com a chave <chave>
Then  o resultado tem Business 60700, com a mensagem nomeando <campo> e sem os dois valores
And   nenhum span bks.spt.exec foi aberto
And   o retrato da chave "p-10" é igual ao de antes
```

| campo | chave | decisão |
|---|---|---|
| usuário `u-2` | "p-10" | confirmar |
| dispositivo `d-2` | "p-10" | cancelar |
| canal `web` | "p-10" | confirmar |
| — | "p-10-outra" | confirmar |
| aprovador `a-2` | "p-10" | cancelar |

Caso b: a pendente executada sem aprovador, decidida por uma sessão com o aprovador `a-9` e o resto
igual, é confirmada: o aprovador não é comparado.

Caso c: a mesma sessão confirma a pendente; depois, a sessão do usuário `u-2` confirma de novo e
recebe `60700`, e não o desfecho.

**Critério de aceite coberto:** `CA-10`.

### Cenário 11 — Não há pendente — integração

```gherkin
Given a pendente com a chave "p-11"
When  a mesma sessão confirma <pedido>
Then  o resultado tem Business 60701, com a mensagem "não há transação <número> pendente a decidir"
And   nenhum span bks.spt.exec foi aberto
```

| pedido | número |
|---|---|
| `BksPendingKey(999999, "SAMPLE.NOTE")` | 999999 |
| `BksPendingKey(id, "SAMPLE.NOTE.OTHER")` | id |
| `BksPendingKey(id, "SAMPLE.NOTE")` numa sessão do tenant `other` | id |

**Critério de aceite coberto:** `CA-11`.

### Cenário 12 — Decisão repetida — integração

```gherkin
Given a pendente com a chave "p-12" <decidida>
And   o retrato da chave "p-12"
When  a mesma sessão <repete>
Then  o resultado é igual ao da primeira decisão
And   nenhum span bks.spt.exec foi aberto
And   o retrato da chave "p-12" é igual ao de antes
```

| decidida | repete |
|---|---|
| confirmada | confirmar |
| cancelada | cancelar |

Caso b: a nota executada por `ExecuteAsync` e compensada pelo `Cancel`, cancelada pela mesma sessão,
devolve a saída gravada do cancelamento ou, sem nenhuma saída gravada, `60999`.

**Critério de aceite coberto:** `CA-12`.

### Cenário 13 — A tabela de aceitação — integração

```gherkin
Given a nota no estado <estado>, gravado pelo motor ou à mão no log
When  a mesma sessão <decide>
Then  o resultado tem Business <código>
And   nenhum span bks.spt.exec foi aberto
```

| estado | decide | código |
|---|---|---|
| cancelada | confirmar | `60702` |
| confirmada | cancelar | `60701` |
| estornada, com `reversal_transaction_id` 77 | confirmar | `60701` |
| estornada, com `reversal_transaction_id` 77 | cancelar | `60703`, com 77 na mensagem |

**Critério de aceite coberto:** `CA-13`.

### Cenário 14 — A spt recusa a decisão — integração

```gherkin
Given a pendente com a chave "p-14", numa nota cuja spt recusa o Confirm com Business 62914
When  a mesma sessão confirma com a chave "p-14"
Then  o resultado tem Business 62914
And   a linha id do log está em P, sem reversed_at
And   a chave "p-14" está em 4
When  a mesma sessão cancela com a chave "p-14"
Then  o resultado é sucesso, e a chave "p-14" está em 3
```

**Critério de aceite coberto:** `CA-14`.

### Cenário 15 — Exceção e cancelamento na decisão — unitário

```gherkin
Given a pendente, com um executor cujo ConfirmAsync lança InvalidOperationException
When  a mesma sessão confirma
Then  o resultado tem Infrastructure 50002
And   o runner não registrou chamada ao Cancel
```

Caso b: o token da chamada é cancelado dentro do `ConfirmAsync`; a decisão relança
`OperationCanceledException`, e o runner não registrou chamada ao `Cancel`.

**Critério de aceite coberto:** `CA-15`.

### Cenário 16 — Decisões simultâneas — integração

```gherkin
Given a pendente com a chave "p-16"
When  duas sessões iguais confirmam e cancelam ao mesmo tempo, sincronizadas antes da etapa 1 do log
Then  uma recebe sucesso
And   a outra recebe Business 60701, ou o reenvio do desfecho da primeira
And   a linha id do log tem uma decisão só: info_confirm ou info_cancel, não os dois
```

Caso b, cem rodadas sem sincronia: cada pendente termina com uma decisão só.

**Critério de aceite coberto:** `CA-16`.

### Cenário 17 — Reidratação sem rehydrate — unitário

```gherkin
Given a pendente da nota, registrada só com create
When  a mesma sessão confirma
Then  create recebeu a semente com o TransactionSeqLogId id e o modo ConfirmPending
And   create recebeu o TIn desserializado da entrada gravada no Execute
```

**Critério de aceite coberto:** `CA-17`.

### Cenário 18 — Reidratação com rehydrate — unitário e integração

```gherkin
Given a pendente da nota com rehydrate
When  a mesma sessão confirma
Then  rehydrate recebeu a semente com o TransactionSeqLogId id
And   ReadInput<T>() devolve a entrada gravada no Execute
And   ReadOutput<T>() devolve a saída gravada no Execute
And   create não foi chamado
```

**Critério de aceite coberto:** `CA-18`.

### Cenário 19 — Reidratação recusada — unitário

```gherkin
Given a pendente da nota <caso>
When  a mesma sessão confirma
Then  o resultado tem <código>
And   o runner não registrou chamada à spt
```

| caso | código |
|---|---|
| com `rehydrate` que devolve nulo | Business `60704` |
| com `rehydrate` que lança exceção | Infrastructure `50002` |
| sem `rehydrate`, com a entrada gravada fora do `TIn` | Infrastructure `50002` |
| com a saída do `Execute` gravada fora do `TOut` | Infrastructure `50106` |

**Critério de aceite coberto:** `CA-19`.

### Cenário 20 — Rotinas SQL — integração

```gherkin
Given a instalação limpa dos scripts
Then  bks.spx_idempotency com o estado 4 grava transaction_id e raw_data
And   a passagem de 4 para 2 troca raw_data pelos dados da confirmação
And   bks.spx_recover_transaction devolve a entrada do Execute e as saídas do Confirm e do Cancel
And   bks.spx_recover_transaction não grava nada
```

**Critério de aceite coberto:** `CA-20`.

### Cenário 21 — A etapa 1 que não acha a linha — integração

```gherkin
Given <spt>, chamada com Confirm ou Cancel para um transaction_id já decidido
Then  p_status é 60701 e p_error traz type Business e code 60701
And   o log não muda
```

| spt |
|---|
| a gerada pelo `spt_template.sql` |
| `bks_sample.spt_sample_note` |
| `bks_sample.spt_sample_note_reversal` |

**Critério de aceite coberto:** `CA-21`.

### Cenário 22 — Saltos das rotas novas — arquitetura

```gherkin
Given o teste de saltos
Then  o caminho de ExecutePendingAsync, ConfirmPendingAsync e CancelPendingAsync até o gateway tem sete saltos ou menos
And   a decisão é um tipo interno próprio em Internal/Pipeline/
```

**Critério de aceite coberto:** `CA-22`.

### Cenário 23 — Superfície pública — arquitetura

```gherkin
Given a lista aprovada em PublicApi/
Then  ela tem as três rotas, BksPendingKey, os três modos novos, BksRecordedExecution,
      a sobrecarga Envelope(create, rehydrate) e as sete constantes, e nada além delas
And   BksPendingKey com código vazio ou nulo lança ArgumentException
```

**Critério de aceite coberto:** `CA-23`.

### Cenário 24 — Pagamento pendente na API de exemplo — integração e inspeção

```gherkin
Given a API de exemplo contra o banco do exemplo
When  o pagamento é executado pendente com a chave "pag-001"
Then  o saldo tem o valor reservado
When  o mesmo pagamento é reenviado
Then  a resposta é a mesma, com o mesmo TransactionSeqLogId
When  outro usuário tenta confirmar
Then  a resposta é 60700
When  o mesmo usuário confirma, e confirma de novo
Then  as duas respostas são iguais, e o saldo foi debitado uma vez
```

Caso b: outro pagamento pendente, cancelado, libera a reserva. Inspeção: o `.http` e o README do
exemplo cobrem o mesmo fluxo, e o endpoint pendente não aquece o cache.

**Critério de aceite coberto:** `CA-24`.

### Cenário 25 — Build, suíte e documentação — integração e inspeção

```gherkin
Given a solução
When  dotnet build --no-incremental e dotnet test rodam
Then  o build tem 0 Aviso(s) e 0 Erro(s)
And   a suíte é verde, com os 711 testes anteriores passando, menos os reescritos pela regra 39 da FEAT
```

Inspeção: o `README.md` e o `ARCHITECTURE.md` do motor, o README do SQL e o do exemplo descrevem o modo
pendente, as decisões, a reidratação e os sete códigos, e a guarda de escrita não acha nada.

**Critérios de aceite cobertos:** `CA-25`, `CA-26`.

---

## 3. Cenários de Borda

| # | Situação | Resultado esperado |
|---|---|---|
| `E1` | decisão sobre uma transação executada por `ExecuteAsync` que ficou órfã em `P` | segue a tabela como pendente: a decisão aceita, e a chave sai de 1 para 2 ou 3 |
| `E2` | decisão com a chave nula numa pendente sem idempotência | o cabeçalho compara nulo com nulo e aceita |
| `E3` | decisão com a chave nula numa pendente que tem chave | `60700`, nomeando a chave |
| `E4` | reenvio por `ExecuteAsync` da chave de uma pendente confirmada | devolve o desfecho da confirmação, como reenvio da 4b |
| `E5` | confirmar a pendente com outro `TOut` que o registrado | `40003`, como no `ExecuteAsync` |
| `E6` | decisão depois de horas, sem prazo | aceita: "aguardando" não vence por tempo |

---

## 4. Cenários Fora de Escopo

- A recuperação pública, com o estado e as actions permitidas, e o worker de órfã: 4c-2.
- O estorno e as recusas `60600` a `60604` vistas pelo motor: 4c-2.
- Recuperação e estorno da linha de log sem chave: 4c-2.
- `EvaluateAsync` e as etapas `[10]` e `[50]` nas rotas novas: 4d.

---

## 5. Pré-condições de Ambiente

As do `TEST-idempotencia-replay-cache.md`, § 5: Docker em execução, a imagem `postgres:18-alpine`, as
`spt` de teste em `bks_test` e a linha `SAMPLE.NOTE.OTHER`. Acrescenta, no kit de teste, uma nota cuja
`spt` recusa o `Confirm` com `62914`, e o banco do exemplo com o esquema da carteira atualizado pelo
pagamento. Nenhum pacote novo.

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
| `CA-08` | 8 |
| `CA-09` | 9 |
| `CA-10` | 10 |
| `CA-11` | 11 |
| `CA-12` | 12 |
| `CA-13` | 13 |
| `CA-14` | 14 |
| `CA-15` | 15 |
| `CA-16` | 16 |
| `CA-17` | 17 |
| `CA-18` | 18 |
| `CA-19` | 19 |
| `CA-20` | 20 |
| `CA-21` | 21 |
| `CA-22` | 22 |
| `CA-23` | 23 |
| `CA-24` | 24 |
| `CA-25` | 25 |
| `CA-26` | 25 |
