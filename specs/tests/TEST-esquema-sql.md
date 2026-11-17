# Test Spec — Esquema SQL

- **Feature:** marco `F1` — esquema SQL, terceira FEAT (especificação de feature) das seis do release
  1.0.0
- **Arquivo de feature:** `specs/features/FEAT-esquema-sql.md` (Aprovada em 2026-10-28; ajustada em
  2026-11-16 e em 2026-11-17)
- **Projeto:** bks-motor-sdk
- **Status:** Aprovado em 2026-11-17; asserções dos cenários 2, 16, 18 e 21 e da borda `E3` fixadas no
  mesmo dia, sem cenário novo
- **Criado:** 2026-10-28

---

## 1. Objetivo

Provar que uma base PostgreSQL nova recebe os scripts do motor e fica com o schema `bks` completo, e que
cada tabela, rotina e a `spt` de demonstração fazem o que a especificação diz. Os cenários seguem os critérios de
aceite `CA-01` a `CA-25`, e as bordas vêm das regras dela.

**Convenção dos cenários.** "A base" é um PostgreSQL em contêiner do `Testcontainers.PostgreSql`, com a
instalação aplicada: `tables/`, `functions/`, `procedures/` e `version/`, na ordem. "Com a
demonstração" acrescenta `samples/`. Cada cenário roda numa base limpa ou em dados próprios, com tenant
distinto. "A chave" é `tenant = "acme"`, `channel = "wallet"` e `idempotency_key = "k-1"`. "O cabeçalho"
é `user_id = "u-1"` e `device_id = "dev-1"`. As rotinas são chamadas por `Npgsql`, com os parâmetros
ligados por nome.

## 2. Cenários Principais

### Cenário 1 — Build, pacote e suíte

```gherkin
Given a solution com a FEAT entregue e o Docker disponível
When  dotnet build e dotnet test são executados
Then  o build termina com "0 Aviso(s)" e "0 Erro(s)"
And   todos os testes passam, guardas e integração incluídas, sem teste pulado
And   Testcontainers.PostgreSql está no PACOTES.md com versão, e a guarda de baseline passa
```

**Critérios de aceite cobertos:** `CA-01`, `CA-02`.

### Cenário 2 — Instalação numa base nova

```gherkin
Given um PostgreSQL vazio
When  a instalação é aplicada
Then  existe o schema bks
And   existem as tabelas schema_version, transaction_catalog, business_log, idempotency e idempotency_attempt
And   existem a sequência transaction_id_seq, as funções fcn_idempotency e fcn_idempotency_attempt e as procedures spx_idempotency,
      spx_log_transaction, spx_recover_transaction e spx_reverse_transaction
And   bks.schema_version tem a linha 1.0.0
And   nenhuma rotina chamada spt_template, o objeto que o template declara, existe em nenhum schema
```

**Critérios de aceite cobertos:** `CA-03`, `CA-22` (o template não é aplicado).

### Cenário 3 — Instalação repetida

```gherkin
Given a base instalada
When  a instalação é aplicada de novo
Then  nenhum script falha
And   bks.schema_version continua com uma linha
```

**Critério de aceite coberto:** `CA-04`.

### Cenário 4 — Verificação

```gherkin
Given a base instalada
When  verify.sql roda
Then  termina sem erro
```

```gherkin
Given a base instalada, sem bks.spx_reverse_transaction
When  verify.sql roda
Then  lança exceção cuja mensagem contém "spx_reverse_transaction"
```

**Critério de aceite coberto:** `CA-05`.

### Cenário 5 — Comentários

```gherkin
Given a base instalada
When  o catálogo do PostgreSQL é lido para o schema bks
Then  toda tabela, toda coluna e toda rotina tem comentário não vazio
```

**Critério de aceite coberto:** `CA-06`.

### Cenário 6 — Restrições das tabelas

```gherkin
Given a base instalada
When  <inserção> é executada
Then  o PostgreSQL recusa com <recusa>
```

| inserção | recusa |
|---|---|
| `business_log` com `status = 'E'` | violação de `CHECK` |
| segunda linha de `business_log` com a mesma `(tenant_id, channel, idempotency_key)` | violação de unicidade |
| segunda linha ativa de `transaction_catalog` para o mesmo código | violação de unicidade |
| `transaction_catalog` com `timeout_seconds = -1` | violação de `CHECK` |
| `idempotency` com `status = 5` | violação de `CHECK` |

**Critérios de aceite cobertos:** `CA-07`, `CA-09`, `CA-10`.

### Cenário 7 — Um estorno ativo por original

```gherkin
Given uma transação confirmada no log e um estorno pendente dela, com reversal_of preenchido
When  uma segunda linha de estorno ativa da mesma original é inserida
Then  o índice único parcial recusa
```

```gherkin
Given o primeiro estorno cancelado, com reversed_at preenchido
When  um novo estorno da mesma original é inserido
Then  a inserção é aceita, e o cancelado continua na tabela
```

**Critério de aceite coberto:** `CA-08`.

### Cenário 8 — Consulta da chave

```gherkin
Given a chave com status <status>, ou ausente
When  fcn_idempotency é chamada para ela
Then  devolve uma linha com outcome <outcome>
```

| status | outcome |
|---|---|
| ausente | `0` |
| `1` | `3` |
| `2` | `1` |
| `3` | `2` |
| `4` | `4` |

**Critério de aceite coberto:** `CA-11`.

### Cenário 9 — Estado e trilha da chave

```gherkin
Given a chave ausente
When  spx_idempotency grava 1, depois 4, depois 2 com raw_data = {"note": 1}
Then  idempotency tem status 2, completed_at preenchido e raw_data igual ao gravado
And   idempotency_attempt tem três linhas, com sequence 1, 2 e 3
```

```gherkin
Given a chave concluída com 2
When  spx_idempotency grava 3
Then  lança exceção com ERRCODE 22023
And   nada muda na chave nem na trilha
```

```gherkin
Given a chave ausente
When  spx_idempotency grava 2
Then  lança exceção com ERRCODE 22023
```

**Critério de aceite coberto:** `CA-12`.

### Cenário 10 — Registro do Execute

```gherkin
Given a base instalada
When  spx_log_transaction roda a etapa 1 do Execute duas vezes, com chaves diferentes
Then  as duas linhas existem com status P e transaction_id crescente
And   info_execute tem o input recebido
When  a etapa 2 roda para a primeira, com output = {"note_id": 7}
Then  info_execute.output é {"note_id": 7}
```

**Critério de aceite coberto:** `CA-13`.

### Cenário 11 — Registro do Confirm

```gherkin
Given uma transação P no log e a chave com status 1
When  spx_log_transaction roda a etapa 1 do Confirm
Then  o status passa a C e p_rows é 1
When  a etapa 1 do Confirm roda de novo
Then  p_rows é 0 e nada muda
When  a etapa 2 do Confirm roda
Then  completed_at está preenchido
And   a chave fica com status 2 e raw_data igual ao p_output da etapa 2
```

**Critério de aceite coberto:** `CA-14`.

### Cenário 12 — Registro do Cancel

```gherkin
Given uma transação P no log e a chave com status 1
When  spx_log_transaction roda as etapas 1 e 2 do Cancel, sem p_error
Then  reversed_at está preenchido e o status continua P
And   reversal_transaction_id é nulo
And   a chave fica com status 3 e error = {"type": "Business", "code": 60999, "message": "A transação não foi executada", "source": "bks.spx_log_transaction"}
```

```gherkin
Given a mesma situação, com p_error = {"type": "Business", "code": 60150, "message": "Nota recusada"}
When  as duas etapas do Cancel rodam
Then  a chave fica com o erro informado
```

**Critério de aceite coberto:** `CA-15`.

### Cenário 13 — Recuperação

```gherkin
Given uma transação P no log, com o cabeçalho e o info_execute gravados
When  spx_recover_transaction é chamada pelo id
Then  p_found é true, e devolve o cabeçalho, o info_execute, o status P e o estado da chave
When  é chamada pela chave, sem o id
Then  devolve a mesma linha
When  é chamada com um id inexistente
Then  p_found é false
```

```gherkin
Given uma chave que passou por 1, 4 e 2, com três linhas na trilha
When  fcn_idempotency_attempt é chamada para ela
Then  devolve as três linhas em ordem de sequence, com action, status, transaction_id, code, message e created_at
When  é chamada para uma chave sem trilha
Then  devolve zero linhas
```

**Critério de aceite coberto:** `CA-16`.

### Cenário 14 — Recusas do estorno

```gherkin
Given <situação>
When  spx_reverse_transaction é chamada para marcar, ou desfazer
Then  p_error tem type Business e code <código>
And   nada muda no log
```

| situação | código |
|---|---|
| a original não existe | `60600` |
| a original é ela mesma um estorno | `60601` |
| a original está `P` | `60602` |
| a original já está marcada | `60603` |
| desfazer com o estorno já `C` | `60604` |

```gherkin
Given uma original C e não marcada, e um estorno P dela
When  spx_reverse_transaction marca
Then  a original tem reversed_at e reversal_transaction_id do estorno, e o status continua C
When  desfaz, pelo mesmo estorno
Then  reversed_at e reversal_transaction_id voltam a nulos
```

**Critério de aceite coberto:** `CA-17`.

### Cenário 15 — Parâmetro fora do domínio

```gherkin
Given <rotina> chamada com <parâmetro>
Then  lança exceção com ERRCODE 22023 e a mensagem contém o nome da rotina
```

| rotina | parâmetro |
|---|---|
| `spx_idempotency` | `p_status = 7` |
| `spx_log_transaction` | `p_stage = 3` |
| `spx_log_transaction` | `p_action = 6`, duas transicionadoras |
| `spx_log_transaction` | `p_action = 16`, nenhuma transicionadora |

**Critério de aceite coberto:** `CA-18`.

### Cenário 16 — A spt de demonstração, ponta a ponta

```gherkin
Given a base com a demonstração e a chave registrada com status 1 pelo teste
When  spt_sample_note roda com Validate | Execute | Register e texto "olá"
Then  p_status é 0 e p_transaction_id volta preenchido
And   a nota existe com confirmed = false, e o log tem a linha P
When  roda com Confirm | Register e o mesmo p_transaction_id
Then  a nota fica confirmed = true, o log C e a chave com status 2
```

```gherkin
Given uma nota executada e não confirmada
When  spt_sample_note roda com Cancel | Register
Then  a nota some, o log fica (P, marcado) e a chave com status 3
```

```gherkin
Given a base com a demonstração
When  spt_sample_note roda com Execute | Register, sem Validate, e um p_payload sem o campo text
Then  a restrição de não nulo da nota falha dentro do bloco com EXCEPTION, e p_status é diferente de 0
And   nem a nota, nem a linha do log, nem mudança na chave ficam gravadas
```

**Critério de aceite coberto:** `CA-19`.

### Cenário 17 — Validate sozinho

```gherkin
Given a base com a demonstração
When  spt_sample_note roda só com Validate e texto ""
Then  p_status é 60100 e p_error tem code 60100
And   nada é gravado
```

**Critério de aceite coberto:** `CA-20`.

### Cenário 18 — Estorno de demonstração

```gherkin
Given uma nota confirmada
When  spt_sample_note_reversal roda com Execute | Register, com a original no campo original_transaction_id do p_payload
Then  o estorno tem a linha P com reversal_of da original
And   a original fica (C, marcada) com reversal_transaction_id do estorno
When  o estorno roda com Cancel | Register
Then  a marca da original é desfeita, e o estorno fica (P, marcado)
```

**Critério de aceite coberto:** `CA-21`.

### Cenário 19 — O template

```gherkin
Given app/sql/postgresql/templates/spt_template.sql
When  o arquivo é lido
Then  declara todos os parâmetros da regra 19, com os tipos e as direções dela
And   traz as constantes 1, 2, 4, 8 e 16 e c_persists, e os blocos Validate, guarda do registro, registro, Execute, Confirm, Cancel, registro e COMMIT, nessa ordem
```

**Critério de aceite coberto:** `CA-22`.

### Cenário 20 — Documentação

```gherkin
Given a FEAT entregue
When  app/sql/README.md e app/dotnet/ARCHITECTURE.md são lidos
Then  o README de app/sql/ traz a ordem de instalação, a versão, a posse das tabelas, a regra da retenção e o roteiro de uma spt nova
And   o ARCHITECTURE traz as tabelas, a tradução do estado da chave, as duas etapas do log e a marca de estorno
And   o writing_guard passa nos dois
```

**Critérios de aceite cobertos:** `CA-23`, `CA-24`.

### Cenário 21 — O registro segue o tipo do executor

```gherkin
Given a base com a demonstração e a chave registrada com status 1 pelo teste
When  spt_sample_note roda com Execute, sem o bit 16, e texto "olá"
Then  p_status é 50600 e p_error tem type Infrastructure e code 50600
And   nem a nota, nem a linha do log, nem mudança na chave ficam gravadas
```

```gherkin
Given uma nota confirmada
When  spt_sample_note_read roda com Execute, sem o bit 16, com a nota no campo transaction_id do p_payload
Then  p_status é 0 e p_payload_out traz o texto da nota
And   o log, a chave e a trilha ficam como estavam
```

**Critério de aceite coberto:** `CA-25`.

## 3. Cenários de Borda

| # | Situação | Entrada / Condição | Resultado esperado | Tipo |
|---|----------|-------------------|-------------------|------|
| `E1` | Canal ausente (regras 9 e 10) | `p_channel` nulo no log e na chave | gravado como `''`; a unicidade e a consulta funcionam | Limite |
| `E2` | `Validate` com `Execute` (regra 20) | `Validate | Execute | Register` com texto válido | a validação roda antes, e a transação grava | Validação |
| `E3` | Action sem bloco (regra 20) | `spt_sample_note` com a action `0` e, num segundo caso, com o bit `16` sozinho | no-op nos dois: `p_status` 0, nada gravado | Limite |
| `E4` | `Confirm` de transação já cancelada (regra 14) | linha `(P, marcada)` | etapa 1 com `p_rows = 0` | Validação |
| `E5` | `Cancel` de transação já marcada (regra 14) | segunda chamada ao `Cancel` | etapa 1 com `p_rows = 0`; a chave não muda | Resiliência |
| `E6` | Estorno automático (regra 14) | `Cancel` sobre linha `C` | fica `(C, marcada)` com `reversal_transaction_id` nulo | Validação |
| `E7` | Desfazer de outro estorno (regra 16) | desfazer com um estorno que não marcou a original | nada muda | Segurança |
| `E8` | Dois tenants, mesma chave (regra 10) | mesma `(channel, idempotency_key)` em `acme` e `beta` | as duas chaves coexistem | Validação |
| `E9` | `timeout_seconds = 0` (regra 8) | catálogo com `0` | aceito | Limite |
| `E10` | Payload grande (regra 9) | `input` de um megabyte | gravado e lido inteiro | Limite |
| `E11` | Data de referência ausente (regra 9) | `p_reference_date` nulo | gravado nulo | Limite |
| `E12` | Sem Docker (regra 25) | o contêiner não sobe | o teste falha com a mensagem do Testcontainers; nunca pula | Resiliência |
| `E13` | `Validate` sozinho na `spt` que persiste (regra 21) | `spt_sample_note` só com `Validate`, sem o bit 16, e texto válido | passa: `p_status` 0, nada gravado | Limite |
| `E14` | `Confirm` e `Cancel` sem o bit (regra 21) | nota executada; `Confirm` e depois `Cancel`, cada um sem o bit 16 | os dois recusam com `50600`; a nota, o log e a chave não mudam | Segurança |

## 4. Cenários Fora de Escopo

| Caso | Motivo para não testar aqui |
|------|-----------------------------|
| o motor chamando a `spt` e as rotinas | FEAT de transação |
| a apuração de `ExecutionUnknown` e `CompensationFailed` | FEAT de transação |
| concorrência real entre duas conexões | FEAT de transação, com o runner |
| aplicação de `migrations/` | não há migração no 1.0.0 |
| SQL Server | fase própria |

## 5. Pré-condições de Ambiente

- SDK do .NET 10; Docker disponível para o Testcontainers.
- A FEAT de composição e sessão concluída.
- A versão do `Testcontainers.PostgreSql` aprovada e escrita no `PACOTES.md` **antes** de entrar no
  `.csproj`.

## 6. Rastreabilidade

- **Feature:** `specs/features/FEAT-esquema-sql.md` — `CA-01` a `CA-25`, origem dos cenários 1 a 21;
  regras 1 a 25, origem das bordas `E1` a `E14`.
- **PRD (documento de requisitos do produto):** `docs/canonical/PRD-bks-motor-sdk.md` (v11) — `R25` a
  `R29`, `R51` a `R63`, `R66`, `R69`, `R92`, `R93`, `R121`, `R122`, `R123`; o `R50` foi revogado.
- **Contexto:** `docs/canonical/CONTEXT.md` (v17) — § O banco, § O papel da `spt`, § Acesso a dados,
  § Registro em duas camadas, § Recuperação e estorno; a forma nova vem da decisão de alinhamento ao
  motor NQuantic 3.x.
