# Test Spec — Recuperar, encerrar e estornar

- **Feature:** marco `F3`, segunda metade — a recuperação, o encerramento da chave presa e o estorno,
  parte 4c-2 da especificação de feature (FEAT) de transação do release 1.0.0
- **Arquivo de feature:** `specs/features/FEAT-recuperacao-estorno.md` (aprovada em 2026-12-04)
- **Projeto:** bks-motor-sdk
- **Status:** Concluído em 2026-12-07: os cenários 1 a 24 verdes na suíte ou conferidos por inspeção, o 25 pela validação da TASK-143, com build sem cache com `0 Aviso(s) · 0 Erro(s)` e `total: 897 · falhou: 0 · concluído com êxito: 897 · ignorados: 0`. Aprovado em 2026-12-04
- **Criado:** 2026-12-04

---

## 1. Objetivo

Provar que a recuperação apura o estado de qualquer transação, pelo NSU (número sequencial único, o
`TransactionSeqLogId`) e pela chave, sem gravar nada. Provar que o encerramento só fecha a execução
desconhecida de quem abriu a chave, e que a `spt` atrasada não grava depois dele. Provar que o estorno
confere a original antes da `spt`, entrega o NSU dela pelo contexto, marca e desfaz a marca como o
esquema SQL já garante. Os cenários cobrem os critérios de aceite `CA-01` a `CA-26` da FEAT.

**Convenção dos cenários.** Vale a convenção do `TEST-pendente-decisao.md`, § 1: a base roda em
contêiner, o tenant é `acme`, e a sessão tem canal `wallet`, usuário `u-1` e dispositivo `d-1`. "A nota",
"a nota sem chave", "a pendente", "a mesma sessão", "confirmar" e "cancelar" seguem como lá, com
`BksTransactionKey` no lugar de `BksPendingKey`. Acrescenta:

- "O estorno da nota" é `SAMPLE.NOTE.REVERSAL`, sobre a `spt_sample_note_reversal`, registrado com
  `.Reverses("SAMPLE.NOTE")`, com log e chave.
- "Estornar `id`" é chamar o `ReverseAsync` com o código de estorno, a original
  `BksTransactionKey(id, "SAMPLE.NOTE")`, a entrada e a chave dada.
- "Recuperar `id`" é `RecoverAsync(BksTransactionKey(id, "SAMPLE.NOTE"))`; "recuperar pela chave `k`" é
  `RecoverByKeyAsync("SAMPLE.NOTE", k)`.
- "A chave órfã `k`" é uma chave posta em andamento pela `bks.spx_idempotency` com o usuário `u-1` e o
  dispositivo `d-1`, sem linha no log. "Envelhecer `k`" recua o `created_at` dela além do tempo limite do
  código no catálogo.
- "O retrato do banco" é o conjunto das linhas de log, chave e trilha do tenant, comparado antes e depois.
- Os códigos de teste ficam na faixa `629xx`, como na suíte atual.

---

## 2. Cenários Principais

### Cenário 1 — Recuperação de uma pendente — integração

```gherkin
Given a pendente com a chave "r-01"
When  recuperar id
Then  o resultado é sucesso, com TransactionSeqLogId id, código SAMPLE.NOTE e BksStatus Executed
And   o cabeçalho traz u-1, d-1, o canal wallet e a chave "r-01"
And   Recorded.ReadInput<T>() e Recorded.ReadOutput<T>() devolvem a entrada e a saída do Execute
And   os passos são os da trilha da chave "r-01", em ordem, sem payload
And   as actions permitidas são Confirm e Cancel
```

**Critério de aceite coberto:** `CA-01`.

### Cenário 2 — Os estados com linha no log — integração

```gherkin
Given uma nota no estado da tabela
When  recuperar o id dela
Then  o BksStatus, o ReversalTransactionId e as actions permitidas são os da tabela
```

| Estado preparado | `BksStatus` | `ReversalTransactionId` | Actions |
|---|---|---|---|
| executada por `ExecuteAsync` | `Confirmed` | nulo | `Reverse` |
| pendente cancelada | `Cancelled` | nulo | nenhuma |
| confirmada e estornada pelo estorno da nota | `Reversed` | o NSU do estorno | nenhuma |
| confirmada com `reversed_at` posto à mão, sem estorno | `Reversed` | nulo | nenhuma |

**Critério de aceite coberto:** `CA-02`.

### Cenário 3 — Compensação que falhou — integração

```gherkin
Given a nota cuja spt recusa o Cancel, executada por ExecuteAsync com uma falha depois do Execute
Then  a trilha ganhou o passo Cancel com o código 50204, e o estado da chave não mudou
When  recuperar o id dela
Then  o BksStatus é CompensationFailed e não há actions permitidas
```

**Critério de aceite coberto:** `CA-03`.

### Cenário 4 — Os estados sem linha no log — integração

```gherkin
Given a chave órfã "r-04" no estado da tabela
When  recuperar pela chave "r-04"
Then  o resultado tem TransactionSeqLogId nulo, Recorded nulo e o BksStatus e as actions da tabela
And   o cabeçalho traz u-1, d-1, o canal wallet, a chave "r-04" e o aprovador nulo
```

| Chave | Tempo limite | `BksStatus` | Actions |
|---|---|---|---|
| em andamento, nova | 30 | `Executing` | nenhuma |
| em andamento, envelhecida | 30 | `ExecutionUnknown` | `Close` |
| em andamento, envelhecida | 0 | `Executing` | nenhuma |
| concluída com erro | 30 | `Cancelled` | nenhuma |

Caso b: a recuperação pela chave de uma pendente, que tem linha no log, devolve o mesmo estado da
recuperação pelo NSU.

**Critério de aceite coberto:** `CA-04`.

### Cenário 5 — Linha de log sem chave — integração

```gherkin
Given a nota sem chave executada por ExecutePendingAsync, com o id devolvido
When  recuperar o id dela com o código SAMPLE.NOTE.NOKEY
Then  o BksStatus é Executed, os passos são uma lista vazia e o cabeçalho tem a chave nula
```

**Critério de aceite coberto:** `CA-05`.

### Cenário 6 — Transação que não se acha — integração

```gherkin
Given o caso da tabela
When  a recuperação é chamada
Then  o resultado é a falha 60706, Business, com a mesma mensagem nos três casos pelo NSU
And   na busca pela chave, a mensagem não contém o valor da chave
```

| Caso |
|---|
| o NSU que não existe |
| o NSU de uma nota, com o código `SAMPLE.NOTE.OTHER` |
| o NSU de uma nota do tenant `acme`, recuperado por uma sessão do tenant `beta` |
| a chave "r-06-inexistente", pela chave |

**Critério de aceite coberto:** `CA-06`.

### Cenário 7 — Autorização e código sem log — integração

```gherkin
Given uma sessão sem autorização no código SAMPLE.NOTE
When  recuperar o id de uma nota
Then  o resultado é a mesma recusa de autorização que o ExecuteAsync daria
When  recuperar com o código SAMPLE.NOTE.NOLOG
Then  o resultado é a falha 40011
```

**Critério de aceite coberto:** `CA-07`.

### Cenário 8 — A recuperação só lê — integração

```gherkin
Given a pendente, a confirmada e a chave órfã envelhecida
When  cada uma é recuperada
Then  o retrato do banco é igual ao de antes
And   nenhum span bks.spt.exec foi aberto
And   nenhum atributo ou evento de span contém a entrada ou a saída gravadas
```

**Critério de aceite coberto:** `CA-08`.

### Cenário 9 — A chave grava quem a abriu — integração

```gherkin
Given a nota
When  ela é executada por ExecuteAsync com a chave "r-09"
Then  a linha da chave "r-09" tem user_id u-1 e device_id d-1
```

**Critério de aceite coberto:** `CA-09`.

### Cenário 10 — Encerramento da execução desconhecida — integração

```gherkin
Given a chave órfã "r-10" envelhecida
When  a mesma sessão chama CloseUnknownAsync("SAMPLE.NOTE", "r-10")
Then  o resultado é sucesso com BksStatus Cancelled
And   a chave "r-10" está concluída com erro, com o código 60708
And   a trilha da chave "r-10" ganhou um passo
And   o log não tem linha nova e nenhum span bks.spt.exec foi aberto
When  a nota é executada de novo por ExecuteAsync com a chave "r-10"
Then  o resultado é a falha 60708, sem executar
```

**Critério de aceite coberto:** `CA-10`.

### Cenário 11 — Encerramento com outro cabeçalho — integração

```gherkin
Given a chave órfã "r-11" envelhecida
When  uma sessão com o campo da tabela diferente chama CloseUnknownAsync("SAMPLE.NOTE", "r-11")
Then  o resultado é a falha 60700, que nomeia o campo e não mostra os valores
And   a chave "r-11" continua em andamento
```

| Campo diferente |
|---|
| usuário `u-2` |
| dispositivo `d-2` |
| canal `kiosk` |

No caso do canal, a chave não é achada naquele canal, e a recusa é `60706`.

**Critério de aceite coberto:** `CA-11`.

### Cenário 12 — Encerramento fora da execução desconhecida — integração

```gherkin
Given o caso da tabela
When  a mesma sessão chama CloseUnknownAsync
Then  o resultado é a falha 60707, que nomeia o estado apurado
And   o retrato do banco é igual ao de antes
```

| Caso | Estado nomeado |
|---|---|
| a chave órfã nova, dentro do tempo limite | `Executing` |
| a chave de uma pendente | `Executed` |
| a chave já encerrada pelo cenário 10 | `Cancelled` |

**Critério de aceite coberto:** `CA-12`.

### Cenário 13 — A `spt` atrasada depois do encerramento — integração

```gherkin
Given a chave "r-13" em andamento, envelhecida e encerrada
When  a spt gerada pelo spt_template.sql é chamada direto com a action Execute, o bit de registro e a chave "r-13"
Then  a etapa 1 do Execute devolve p_rows 0
And   a spt devolve p_status 60708 e p_error com type Business e code 60708
And   o log não tem linha da chave "r-13"
```

Caso b: com a chave em andamento e não encerrada, a mesma chamada insere a linha, como hoje.

**Critério de aceite coberto:** `CA-13`.

### Cenário 14 — Estorno de uma confirmada — integração

```gherkin
Given uma nota executada por ExecuteAsync, com o id devolvido
When  estornar id com a chave "r-14"
Then  o resultado é sucesso, com a saída do estorno e o TransactionSeqLogId rid do estorno
And   a linha rid está em C, com reversal_of id
And   a linha id tem reversed_at preenchido e reversal_transaction_id rid
And   o p_context recebido pela spt de estorno tem reversal_of id
And   BksTransactionContext.ReversalOf é id na semente do envelope e o modo é Reverse
```

**Critério de aceite coberto:** `CA-14`.

### Cenário 15 — Original recusada antes da `spt` — integração

```gherkin
Given a original da tabela
When  estornar a original
Then  o resultado é a falha da tabela, Business, com origem Engine
And   nenhum span bks.spt.exec foi aberto e a chave do estorno não foi gravada
```

| Original | Código |
|---|---|
| NSU que não existe | `60600` |
| NSU de uma nota de outro tenant | `60600` |
| NSU de um `SAMPLE.NOTE.OTHER`, informado com o código `SAMPLE.NOTE` | `60600` |
| a linha de um estorno, informada com o código `SAMPLE.NOTE` | `60601` |
| a pendente | `60602` |
| a já estornada | `60603` |

**Critério de aceite coberto:** `CA-15`.

### Cenário 16 — Rota e ligação do estorno — integração

```gherkin
Given o caso da tabela
When  a chamada é feita
Then  o resultado é a falha da tabela, Contract, sem chamar a spt
```

| Chamada | Código |
|---|---|
| `ExecuteAsync("SAMPLE.NOTE.REVERSAL", ...)` | `40013` |
| `ExecutePendingAsync("SAMPLE.NOTE.REVERSAL", ...)` | `40013` |
| `ReverseAsync("SAMPLE.NOTE", ...)` | `40013` |
| `ReverseAsync("SAMPLE.NOTE.REVERSAL", BksTransactionKey(id, "SAMPLE.NOTE.OTHER"), ...)` | `40012` |

**Critério de aceite coberto:** `CA-16`.

### Cenário 17 — Ligação recusada na composição — unitário

```gherkin
Given a composição com o registro da tabela
When  o AddBksEngine monta o motor
Then  a composição é recusada, nomeando o código de estorno
```

| Registro |
|---|
| `.Reverses("SAMPLE.MISSING")`, código não registrado |
| `.Reverses("SAMPLE.NOTE.REVERSAL")` em outro código de estorno |
| `SAMPLE.NOTE.REVERSAL` com `.Reverses("SAMPLE.NOTE.REVERSAL")` |

Caso b: dois códigos de estorno ligados a `SAMPLE.NOTE` compõem sem erro.

**Critério de aceite coberto:** `CA-17`.

### Cenário 18 — Estorno compensado e novo estorno — integração

```gherkin
Given uma nota confirmada id
And   o executor do estorno da nota programado para falhar depois do Execute
When  estornar id com a chave "r-18a"
Then  o resultado é a falha programada, e a linha do estorno fica no log com a marca
And   a linha id está em C sem reversed_at nem reversal_transaction_id
When  o executor volta ao normal e estornar id com a chave "r-18b"
Then  o resultado é sucesso, e a linha id aponta o estorno de "r-18b"
When  estornar id com a chave "r-18c"
Then  o resultado é a falha 60603
```

**Critério de aceite coberto:** `CA-18`.

### Cenário 19 — Estorno de uma linha sem chave — integração

```gherkin
Given a nota sem chave executada por ExecuteAsync, com o id devolvido
And   um código de estorno ligado a SAMPLE.NOTE.NOKEY
When  ela é estornada pelo NSU
Then  o resultado é sucesso, e a linha id tem a marca e o reversal_transaction_id
```

**Critério de aceite coberto:** `CA-19`.

### Cenário 20 — Original estornada entre a conferência e a `spt` — integração

```gherkin
Given uma nota confirmada id
And   um gatilho de teste que marca id como estornada depois da leitura da original e antes da spt
When  estornar id
Then  o resultado é a falha 60603, com origem Spt
And   o estorno não grava linha no log
```

**Critério de aceite coberto:** `CA-20`.

### Cenário 21 — Instalação e rotinas SQL — integração

```gherkin
Given um banco vazio
When  os scripts de app/sql/postgresql/ são instalados na ordem
Then  a instalação termina sem erro, e o verify.sql passa
And   bks.idempotency tem as colunas user_id e device_id
And   bks.spx_recover_transaction acha pela chave sem linha no log e devolve o estado, o usuário, o dispositivo e a idade da chave
And   a spt_sample_note_reversal lê o NSU da original do p_context
```

**Critério de aceite coberto:** `CA-21`.

### Cenário 22 — Saltos das rotas novas — arquitetura

```gherkin
Given o teste de saltos
Then  o caminho de RecoverAsync, RecoverByKeyAsync, CloseUnknownAsync e ReverseAsync tem sete saltos ou menos
And   a recuperação e o encerramento são um tipo interno próprio em Internal/Pipeline/
```

**Critério de aceite coberto:** `CA-22`.

### Cenário 23 — Superfície pública — arquitetura

```gherkin
Given a lista aprovada em PublicApi/
Then  ela tem as quatro rotas, BksTransactionState, BksExecutionHeader, BksTransactionStep, BksStatus,
      BksAllowedAction, o modo Reverse, BksTransactionContext.ReversalOf, BksTransactionBuilder.Reverses
      e as cinco constantes, e nada além delas
And   BksTransactionKey e OperationRequiresLog estão no lugar de BksPendingKey e PendingModeRequiresLog
And   nenhum tipo público se chama BksPendingKey e nenhuma constante se chama PendingModeRequiresLog
```

**Critério de aceite coberto:** `CA-23`.

### Cenário 24 — Recuperação e estorno na API de exemplo — integração e inspeção

```gherkin
Given a API de exemplo contra o banco do exemplo
When  um pagamento é executado pendente e recuperado
Then  a resposta traz Executed com as actions Confirm e Cancel
When  o pagamento é confirmado e estornado
Then  o saldo volta ao valor anterior ao pagamento
When  o mesmo pagamento é estornado de novo
Then  a resposta é 60603
When  o pagamento é recuperado
Then  a resposta traz Reversed com o NSU do estorno
```

Inspeção: o `.http` e o README do exemplo cobrem o mesmo fluxo.

**Critério de aceite coberto:** `CA-24`.

### Cenário 25 — Build, suíte e documentação — integração e inspeção

```gherkin
Given a solução
When  dotnet build --no-incremental e dotnet test rodam
Then  o build tem 0 Aviso(s) e 0 Erro(s)
And   a suíte é verde, com os 786 testes anteriores passando, menos os reescritos pela regra 43 da FEAT
      e os ajustados pelos nomes da regra 45
```

Inspeção: o `README.md` e o `ARCHITECTURE.md` do motor, o README do SQL e o do exemplo descrevem a
recuperação, o encerramento, o estorno, a limitação da linha sem chave e os cinco códigos. A guarda de
escrita não acha nada.

**Critérios de aceite cobertos:** `CA-25`, `CA-26`.

---

## 3. Cenários de Borda

| # | Situação | Resultado esperado |
|---|---|---|
| `E1` | recuperar uma órfã do modo completo, em `P` com a chave em andamento | `Executed` com `Confirm` e `Cancel`; a decisão da 4c-1 a decide |
| `E2` | recuperar o próprio estorno pelo NSU dele, com o código de estorno | `Confirmed`, com `ReversalOf` igual à original e `Reverse` nas actions; estorná-lo recusa com `40013` |
| `E3` | encerrar com a chave nula ou vazia | `40007`, como no código com idempotência |
| `E4` | duas chamadas simultâneas de `CloseUnknownAsync` na mesma chave | uma encerra; a outra recebe `60707` com `Cancelled` |
| `E5` | estornar com a chave de idempotência já usada por um estorno concluído | reenvio da primeira resposta, sem conferir a original de novo |
| `E6` | o executor de estorno lança exceção depois do `Execute` | compensa com o `Cancel`, desfaz a marca e devolve `50002` |

---

## 4. Cenários Fora de Escopo

- O estorno no modo pendente.
- A varredura das órfãs e o prazo de pendência, que são do host.
- O estorno parcial, que é regra da `spt` de estorno.
- `EvaluateAsync` e as etapas `[10]` e `[50]` nas rotas novas: 4d.
- Atributos de telemetria próprios das rotas novas: FEAT de telemetria.

---

## 5. Pré-condições de Ambiente

As do `TEST-pendente-decisao.md`, § 5: Docker em execução, a imagem `postgres:18-alpine`, as `spt` de
teste em `bks_test` e as linhas `SAMPLE.NOTE.OTHER` e `SAMPLE.NOTE.NOLOG`. Acrescenta, no kit de teste:

- a linha `SAMPLE.NOTE.REVERSAL` no catálogo, sobre a `spt_sample_note_reversal`, com log e chave;
- um código de estorno ligado a `SAMPLE.NOTE.NOKEY`;
- uma nota cuja `spt` recusa o `Cancel`, para a compensação que falhou;
- um meio de envelhecer a chave e de marcar a original entre a leitura e a `spt`, só no teste;
- o banco do exemplo com o estorno do pagamento.

Nenhum pacote novo.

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
