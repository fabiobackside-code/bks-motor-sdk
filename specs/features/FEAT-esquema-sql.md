---
relacionada: [ADR-002, ADR-003, ADR-005, ADR-007, ADR-010, ADR-015, ADR-016, ADR-019, ADR-026, ADR-030, ADR-035, ADR-039, ADR-040, ADR-042, ADR-045, ADR-049, ADR-050, ADR-051, ADR-052, ADR-054]
---
# FEAT-esquema-sql

- **Bounded Context:** Esquema SQL do motor — o que o PostgreSQL precisa ter para o motor rodar
- **Status:** Concluída em 2026-11-17 (TASKs 043 a 058); `0 Aviso(s)`, `total: 283 · falhou: 0 · ignorados: 0`. Aprovada em 2026-10-28; ajustada em 2026-11-16: o registro segue o tipo do executor, e os passos da recuperação vêm da trilha; ajustada em 2026-11-17: o contrato das rotinas e da `spt` fechado para as TASKs; ajustada em 2026-11-21: o registro segue o catálogo, e as mudanças do esquema entram pelas TASKs 059 e 060
- **Projeto:** bks-motor-sdk
- **Marco do PRD (documento de requisitos do produto):** `F1`, terceira FEAT (especificação de
  feature) do recorte: guardas → composição e sessão → **esquema SQL** → transação → telemetria →
  publicação
- **Baseado em:** `docs/canonical/PRD-bks-motor-sdk.md` (v11), `docs/canonical/CONTEXT.md` (v17) e a
  decisão desta especificação, que alinha o esquema ao motor NQuantic 3.x
- **Padrão de implementação:** scripts SQL versionados, sem código C# no motor; testes de integração no
  `Bks.Engine.Tests`
- **Depende de:** a FEAT de composição e sessão concluída
- **Criado:** 2026-10-28

---

## Objetivo

Entregar os scripts PostgreSQL que o motor precisa: as tabelas do log, da chave de idempotência, da
trilha e do catálogo; as rotinas auxiliares; o template normativo da `spt`; uma `spt` de demonstração e
a verificação. Uma base nova recebe os scripts na ordem e fica pronta para o motor.

O motor ainda não chama nada disso: o runner e os adaptadores entram na FEAT de transação. Esta FEAT
prova o esquema sozinho, com testes de integração sobre um PostgreSQL em contêiner.

Cobre do PRD: `R25` a `R29`, `R51` a `R63`, `R66`, `R69`, `R92`, `R93`, `R121`, `R122` e `R123`. O
`R50`, o journal de três tabelas, foi revogado.

## Regras de negócio

O motor não tem regra de negócio própria. As regras abaixo são do contrato do esquema.

### Layout e instalação

1. **Os scripts ficam em `app/sql/postgresql/`**, uma pasta por tipo, com prefixo numérico que dá a
   ordem de execução:

   | Pasta | Arquivos |
   |---|---|
   | `tables/` | `000-schema.sql` · `010-schema_version.sql` · `020-transaction_catalog.sql` · `030-business_log.sql` · `040-idempotency.sql` · `050-idempotency_attempt.sql` |
   | `functions/` | `100-fcn_idempotency.sql` · `110-fcn_idempotency_attempt.sql` |
   | `procedures/` | `200-spx_idempotency.sql` · `210-spx_log_transaction.sql` · `220-spx_recover_transaction.sql` · `230-spx_reverse_transaction.sql` |
   | `version/` | `990-schema_version_1_0_0.sql` |
   | `templates/` | `spt_template.sql` — normativo, não executa |
   | `samples/` | `900-sample_schema.sql` · `910-spt_sample_note.sql` · `920-spt_sample_note_reversal.sql` · `930-spt_sample_note_read.sql` |
   | `verify/` | `verify.sql` |
   | `migrations/` | vazia no 1.0.0 |

   A sequência `bks.transaction_id_seq` nasce em `030-business_log.sql`, antes da tabela que a usa.
   `app/sql/sqlserver/` não existe até a fase do SQL Server.
2. **A instalação nova roda `tables/`, `functions/`, `procedures/` e `version/`, nessa ordem.** O último
   script grava a versão `1.0.0` em `bks.schema_version`. Os exemplos e a verificação rodam à parte.
3. **Rodar a instalação duas vezes não falha.** Tabela e índice usam `IF NOT EXISTS`; rotina usa
   `CREATE OR REPLACE`; a versão usa `ON CONFLICT DO NOTHING`.
4. **`migrations/` recebe só o que vier depois do 1.0.0**, só acrescentado, com número na sequência e a
   linha da versão nova em `bks.schema_version`. O motor não migra nem confere o schema.
5. **Os objetos do motor vivem no schema `bks`**, em `snake_case` sem aspas. Tabela não tem prefixo;
   rotina tem `spx_` ou `fcn_`. As `spt` do consumidor ficam no schema dele e chamam `bks.spx_*`.
6. **Toda tabela, coluna e rotina tem `COMMENT ON` em português.** O comentário diz o que é, não por que
   é: o porquê vai para o `README.md` de `app/sql/`.

### Tabelas

7. **`bks.schema_version`**: uma linha por versão aplicada.

   | Coluna | Tipo | Regra |
   |---|---|---|
   | `version` | `text` | chave primária |
   | `description` | `text` | não nulo |
   | `applied_at` | `timestamptz` | não nulo, padrão `now()` |

8. **`bks.transaction_catalog`**: o código de cada tipo de transação e o que o motor precisa para
   chamá-lo.

   | Coluna | Tipo | Regra |
   |---|---|---|
   | `transaction_code` | `text` | parte da chave |
   | `version` | `integer` | parte da chave; maior que zero |
   | `spt_name` | `text` | não nulo; nome qualificado pelo schema |
   | `input_schema`, `output_schema` | `jsonb` | não nulos; JSON Schema da entrada e da resposta |
   | `active` | `boolean` | não nulo, padrão `true` |
   | `timeout_seconds` | `integer` | não nulo, padrão `30`; `0` é sem limite; nunca negativo |
   | `created_at` | `timestamptz` | não nulo, padrão `now()` |

   Chave primária `(transaction_code, version)`. Um índice único parcial garante **uma linha ativa por
   código**. O consumidor preenche o catálogo; o motor o lê por `SELECT`, sem rotina.

9. **`bks.business_log`**: o log de negócio, fonte de verdade do desfecho.

   | Coluna | Tipo | Regra |
   |---|---|---|
   | `tenant_id` | `text` | parte da chave |
   | `transaction_id` | `bigint` | parte da chave; da sequência `bks.transaction_id_seq` |
   | `channel` | `text` | não nulo, padrão `''` |
   | `idempotency_key` | `text` | não nulo |
   | `user_id`, `device_id` | `text` | não nulos |
   | `approver_id` | `text` | nulo quando não houve aprovador |
   | `transaction_code` | `text` | não nulo |
   | `status` | `char(1)` | `P` ou `C`; não existe terceiro valor |
   | `reversed_at` | `timestamptz` | nulo; preenchido, é a marca de estorno |
   | `reversal_transaction_id` | `bigint` | o estorno que desfez esta transação; nulo no cancelamento e no estorno automático |
   | `reversal_of` | `bigint` | nesta linha de estorno, a transação original; nulo fora do estorno |
   | `reference_date` | `date` | nulo |
   | `info_execute`, `info_confirm`, `info_cancel` | `jsonb` | envelope `{ "input": ..., "output": ... }` de cada action |
   | `details` | `text` | nulo |
   | `context` | `jsonb` | atributos do consumidor; o motor não abre |
   | `created_at` | `timestamptz` | não nulo |
   | `completed_at` | `timestamptz` | nulo até concluir |

   Chave primária `(tenant_id, transaction_id)`. Índice único `(tenant_id, channel, idempotency_key)`:
   uma chave, uma transação. Índice único parcial `(tenant_id, reversal_of)` onde `reversal_of` não é nulo
   e `reversed_at` é nulo: **um estorno ativo por original**, e o estorno cancelado fica como histórico.
   Índice `(tenant_id, created_at)` onde `status = 'P'` e `reversed_at` é nulo, para a varredura de
   pendentes. O consumidor não altera colunas; pode criar índice, inclusive sobre o `context`.
10. **`bks.idempotency`**: o estado da chave.

    | Coluna | Tipo | Regra |
    |---|---|---|
    | `tenant_id`, `channel`, `idempotency_key` | `text` | a chave primária; `channel` padrão `''` |
    | `transaction_code` | `text` | não nulo |
    | `status` | `smallint` | 1 pendente, 2 concluída, 3 erro, 4 aguardando decisão |
    | `transaction_id` | `bigint` | nulo até o `Execute` |
    | `raw_data` | `jsonb` | os dados brutos do sucesso, nunca a resposta pronta |
    | `error` | `jsonb` | o erro gravado na conclusão com erro |
    | `created_at` | `timestamptz` | não nulo |
    | `completed_at` | `timestamptz` | preenchido ao concluir, com 2 ou 3 |

11. **`bks.idempotency_attempt`**: a trilha da chave, uma linha por chamada que mudou o estado.

    | Coluna | Tipo | Regra |
    |---|---|---|
    | `tenant_id`, `channel`, `idempotency_key` | `text` | a chave |
    | `sequence` | `integer` | 1, 2, 3… por chave; com a chave, é a chave primária |
    | `action` | `smallint` | a action da chamada |
    | `status` | `smallint` | o estado gravado |
    | `transaction_id` | `bigint` | nulo antes do `Execute` |
    | `code` | `integer` | nulo no sucesso |
    | `message` | `text` | nulo no sucesso |
    | `created_at` | `timestamptz` | não nulo |

    A trilha é o que resta de um `Cancel` que falhou: com ela e com o log, o motor apura
    `CompensationFailed` sem tabela própria.

### Rotinas

12. **`bks.fcn_idempotency(p_tenant_id, p_channel, p_idempotency_key)`** devolve uma linha só, com
    `outcome`, `transaction_id`, `raw_data` e `error`. O `outcome` traduz o estado: chave ausente é `0`,
    segue; `2` concluída é `1`, sucesso; `3` erro é `2`, erro; `1` pendente é `3`, em andamento; `4` é
    `4`, aguardando. Só lê.

    **`bks.fcn_idempotency_attempt(p_tenant_id, p_channel, p_idempotency_key)`** devolve a trilha da chave,
    uma linha por chamada, em ordem de `sequence`: `sequence`, `action`, `status`, `transaction_id`,
    `code`, `message` e `created_at`. Chave sem trilha devolve zero linhas. Só lê. São os passos que a
    recuperação devolve, só metadados, sem payload [ADR-051].
13. **`bks.spx_idempotency(...)`** grava o estado da chave e acrescenta a linha da trilha:
    - chave ausente: insere com o estado recebido, que só pode ser 1 ou 4;
    - chave com estado 1 ou 4: atualiza para o estado recebido;
    - estado 2 ou 3: preenche `completed_at`; 2 grava `raw_data`, 3 grava `error`;
    - chave já concluída, com 2 ou 3, ou estado 2 ou 3 numa chave ausente: lança `22023`. É erro de
      programação do motor, não recusa de regra, e nada muda na chave nem na trilha [ADR-052].

    Parâmetros: `p_tenant_id`, `p_channel`, `p_idempotency_key`, `p_transaction_code`, `p_action`,
    `p_status`, `p_transaction_id`, `p_raw_data`, `p_error`. Não abre transação: roda na de quem chama.
14. **`bks.spx_log_transaction(...)`** escreve o log no `BEGIN` da `spt`, em duas etapas por action:

    | `p_stage` | `Execute` | `Confirm` | `Cancel` |
    |---|---|---|---|
    | `1`, antes do negócio | gera `transaction_id` da sequência e insere a linha `P` com o `input` e o vínculo `reversal_of` | passa de `P` a `C`, com guarda no `UPDATE`, e grava o `input` | marca `reversed_at`, com guarda de não marcada, e grava o `input` |
    | `2`, depois do negócio | grava o `output` em `info_execute` | grava o `output`, preenche `completed_at` e conclui a chave com 2, com o `p_output` no `raw_data` | grava o `output`, preenche `completed_at` e conclui a chave com 3 e o erro |

    A guarda que não encontra a linha devolve `p_rows = 0` e não muda nada: quem decide o erro é a `spt`.
    No `Cancel`, sem erro informado, o erro gravado na chave é `Business` `60999`, "A transação não foi
    executada", com `source` `bks.spx_log_transaction`. `Validate` sozinho não chama a rotina.

    `p_action` recebe a máscara inteira da `spt`. A rotina ignora os bits `1` e `16` e exige exatamente
    um bit de transição entre `2`, `4` e `8`; zero ou dois lançam `22023` [ADR-052].

    Parâmetros: `p_stage`, `p_action`, `p_tenant_id`, `p_channel`, `p_idempotency_key`, `p_user_id`,
    `p_device_id`, `p_approver_id`, `p_transaction_code`, `p_reference_date`, `p_context`, `p_input`,
    `p_output`, `p_error`, `p_reversal_of`, e os de entrada e saída `p_transaction_id` e `p_rows`.
15. **`bks.spx_recover_transaction(...)`** lê o log para a recuperação e a decisão: por
    `(p_tenant_id, p_transaction_id)` ou, sem o id, por `(p_tenant_id, p_channel, p_idempotency_key)`.
    Devolve em parâmetros de saída: `p_found`, o cabeçalho da execução, `p_transaction_code`, `p_status`,
    `p_reversed_at`, `p_reversal_transaction_id`, `p_reversal_of`, `p_info_execute`, `p_created_at`,
    `p_completed_at` e o estado da chave, `p_key_status`. Só lê.
16. **`bks.spx_reverse_transaction(...)`** marca a original no `Execute` do estorno e desfaz a marca no
    `Cancel` dele, com `p_undo`:

    | Situação | Recusa com `Business` |
    |---|---|
    | a original não existe | `60600` |
    | a original é um estorno | `60601` |
    | a original não está confirmada | `60602` |
    | a original já foi estornada | `60603` |
    | o estorno já confirmado, no desfazer | `60604` |

    A marca grava `reversed_at` e `reversal_transaction_id` na original, sem tocar no `status`. O desfazer
    só pega a original marcada por aquele estorno; com outro estorno, devolve `p_rows = 0`, sem `p_error`,
    e nada muda. A recusa sai em `p_error`, `jsonb` com `type`, `code`, `message` e `source`
    `bks.spx_reverse_transaction`, e nada muda. `p_rows` é saída e conta as linhas marcadas ou
    desmarcadas [ADR-052].
17. **Parâmetro fora do domínio é erro de programação**: a rotina lança exceção com `ERRCODE` `22023` e
    uma mensagem que nomeia a rotina e o parâmetro. Recusa de regra, como a do estorno, nunca é exceção.

### Template da `spt`

18. **`templates/spt_template.sql` é normativo e não executa.** Declara a `PROCEDURE` `spt_template`,
    com a assinatura única, os blocos por bitmask e os pontos onde quem escreve a `spt` põe o negócio.
    Nenhuma rotina com esse nome existe na base instalada.
19. **A assinatura**, ligada por nome:

    | Grupo | Parâmetros | Tipo |
    |---|---|---|
    | identidade e origem | `p_tenant_id`, `p_user_id`, `p_approver_id`, `p_channel`, `p_device_id` | `text` |
    | transação | `p_transaction_code`, `p_idempotency_key` | `text` |
    | | `p_action` | `smallint`, bitmask |
    | | `p_expected_status`, `p_target_status` | `text`, nome do estado: `Executed`, `Confirmed` |
    | | `p_reference_date` | `date` |
    | identidade da transação | `p_transaction_id` | `bigint`, `INOUT` |
    | rastreio | `p_correlation_id` | `uuid` |
    | | `p_trace_id`, `p_span_id` | `text` |
    | domínio e mensagem | `p_context`, `p_payload` | `jsonb` |
    | retorno | `p_payload_out`, `p_error` | `jsonb`, `INOUT` |
    | | `p_status` | `integer`, `INOUT`: `0` no sucesso, o código do erro na falha |

20. **Os blocos**, na ordem: constantes `1 · 2 · 4 · 8 · 16` e `c_persists`; `Validate`, só consulta, com
    saída antecipada quando a action é só `Validate`; a guarda do registro; o registro, etapa 1, quando o
    bit `16` e um bit de transição estão ligados; `Execute`, `Confirm` e `Cancel`, cada um no seu `IF`; o
    registro, etapa 2; o `COMMIT`. Cada bloco que falha deixa `p_status` e `p_error` e sai sem gravar
    nada. Action sem bloco é no-op, não erro: a action `0` e o bit `16` sozinho devolvem `p_status` 0 e
    não gravam nada [ADR-052].
21. **A guarda do registro.** A `spt` que grava declara `c_persists := true`; a de consulta, `false`.
    Com `c_persists` verdadeiro, `Execute`, `Confirm` ou `Cancel` sem o bit `16` recusam com
    `Infrastructure` `50600`, "A transação persiste, mas a chamada não traz o registro.", e nada é
    gravado. O motor liga o bit conforme a coluna `writes_log` do catálogo; o código sem log chama com
    a action sozinha, sem o bit [ADR-054].
22. **O tratamento de erro do PostgreSQL**: a etapa 1 do registro, o negócio e a etapa 2 rodam num
    bloco só com `EXCEPTION`, que desfaz até o começo do bloco; falha em qualquer ponto não deixa log nem
    mudança na chave [ADR-052]. O `COMMIT` fica fora dele, porque o PostgreSQL não aceita `COMMIT` dentro de bloco
    com `EXCEPTION`. A `spt` é `PROCEDURE`, chamada por `CALL` fora de transação aberta. A recusa de
    negócio preenche `p_status` e `p_error` e lança a exceção que desfaz o bloco. A falha que chega ao
    `EXCEPTION` sem `p_status` preenchido volta como `Infrastructure` `50500`, com o `SQLSTATE` e sem a
    mensagem do banco [ADR-052].

### Demonstração e verificação

23. **A `spt` de demonstração trabalha sobre uma nota**: `bks_sample.note`, com `tenant_id`,
    `transaction_id`, `text` não nulo e `confirmed`. `bks_sample.spt_sample_note` segue o template, com
    `c_persists := true`:
    - `Validate` recusa texto vazio com `Business` `60100`;
    - `Execute` grava a nota;
    - `Confirm` a marca confirmada;
    - `Cancel` a apaga.

    O texto vem no campo `text` do `p_payload`; sem ele, o `Execute` falha no `NOT NULL` e nada é gravado.
    `bks_sample.spt_sample_note_reversal` estorna uma nota confirmada pela `spx_reverse_transaction`, com a
    original no campo `original_transaction_id` do `p_payload`. `bks_sample.spt_sample_note_read` é a
    consulta, com `c_persists := false`: no `Execute` devolve a nota apontada pelo campo `transaction_id`
    do `p_payload` em `p_payload_out` e não grava nada.
24. **`verify/verify.sql` confere a instalação**: cada tabela, índice, sequência e rotina esperados, e a
    versão `1.0.0`. Falta de um objeto lança exceção que o nomeia.

### Prova

25. **O esquema é provado por teste de integração no `dotnet test`**, com `Testcontainers.PostgreSql`:
    um contêiner `postgres:18-alpine` por execução da suíte, a instalação aplicada na ordem, e os testes chamando as rotinas e
    a `spt` de demonstração por `Npgsql`. Sem Docker, o teste falha com a mensagem que diz o que falta;
    nunca passa em silêncio.

## Entidades e Value Objects

| Objeto | Tipo | Papel |
|---|---|---|
| `bks.schema_version` | tabela | versões aplicadas |
| `bks.transaction_catalog` | tabela | código, `spt`, contratos, versão, ativo, tempo limite |
| `bks.business_log` | tabela | o log de negócio, fonte do desfecho |
| `bks.idempotency` | tabela | o estado da chave |
| `bks.idempotency_attempt` | tabela | a trilha da chave |
| `bks.transaction_id_seq` | sequência | a identidade da transação |
| `bks.fcn_idempotency` | função | consulta da chave |
| `bks.fcn_idempotency_attempt` | função | os passos da chave, lidos da trilha |
| `bks.spx_idempotency` | procedure | estado e trilha da chave |
| `bks.spx_log_transaction` | procedure | escrita do log, em duas etapas |
| `bks.spx_recover_transaction` | procedure | leitura do log para a recuperação |
| `bks.spx_reverse_transaction` | procedure | marca e desfazer do estorno, com as recusas |
| `bks_sample.note`, `bks_sample.spt_sample_note`, `bks_sample.spt_sample_note_reversal`, `bks_sample.spt_sample_note_read` | demonstração | o template em uso, na gravação e na consulta |

Nenhum tipo C# público entra nesta FEAT. **Mudança no `PACOTES.md`**, com aprovação do autor antes do
`.csproj`: `Testcontainers.PostgreSql` 4.16.0 e `Npgsql` 10.0.3, os dois no `Bks.Engine.Tests`,
aprovados pelo autor em 2026-11-17.

## Operações (use cases) e Pipeline

| Operação | Quem chama | Entrada | Saída |
|---|---|---|---|
| instalar | o consumidor, no deploy | base nova | schema `bks` na versão `1.0.0` |
| consultar a chave | o motor, na etapa `[20]` | tenant, canal, chave | `outcome` e os dados |
| gravar o estado da chave | o motor e a `spx` de log | a chave e o estado | estado e trilha |
| registrar a action | a `spt`, etapas 1 e 2 | o cabeçalho, a action, o `input`, o `output` | `transaction_id`, `p_rows` |
| recuperar | o motor | tenant e id, ou a chave | a linha do log e o estado da chave |
| ler os passos | o motor, na recuperação | tenant, canal, chave | a trilha, em ordem |
| marcar ou desfazer o estorno | a `spt` de estorno | original e estorno | a marca, ou a recusa |
| verificar | o consumidor | base instalada | nada, ou a exceção que nomeia o que falta |

Não há pipeline `[10]` a `[50]` nesta FEAT: é esquema, não transação.

## Integrações

O PostgreSQL, por conexão direta. Nos testes, um contêiner PostgreSQL por execução da suíte. Nenhuma
fila, nenhum TCP (protocolo de controle de transmissão) próprio.

## Fora de escopo

| O que | Onde entra |
|---|---|
| o runner da `spt`, a leitura do catálogo e os adaptadores no motor | FEAT de transação |
| o motor ligando o bit `16` pelo tipo do executor | FEAT de transação |
| quando o motor grava cada estado da chave e como apura os estados operacionais | FEAT de transação |
| as `spt` e as tabelas dos três domínios da API de exemplo | FEAT de transação, em `samples/Bks.Engine.Sample.Api/sql/` |
| o arquivo compactado dos scripts na release e a pipeline | FEAT de publicação |
| serviço de retenção | fora do motor; o `README.md` de `app/sql/` registra a regra que ele respeita |
| SQL Server | fase própria, depois do 1.0.0 |

## Critérios de aceite (verificáveis — viram goals do LOOP-4)

Cada critério tem um teste de integração em `tests/Bks.Engine.Tests/Sql/`, salvo os de documentação.

**Build, pacote e instalação**

- [x] CA-01 — `dotnet build` limpo, sem warning; `dotnet test` verde, com as guardas e os testes de
      integração.
- [x] CA-02 — `Testcontainers.PostgreSql` e `Npgsql` estão no `PACOTES.md` com versão, e a guarda de
      baseline passa.
- [x] CA-03 — A instalação numa base nova cria o schema `bks`, as cinco tabelas, a sequência, as duas funções
      e as quatro procedures, e grava a versão `1.0.0`.
- [x] CA-04 — A instalação rodada duas vezes não falha e deixa uma linha de versão.
- [x] CA-05 — `verify.sql` passa na base instalada e, sem uma das procedures, lança exceção que a nomeia.
- [x] CA-06 — Toda tabela, coluna e rotina do schema `bks` tem `COMMENT ON` não vazio.

**Tabelas**

- [x] CA-07 — `business_log` recusa `status` fora de `P` e `C`; recusa uma segunda linha com a mesma
      `(tenant_id, channel, idempotency_key)`.
- [x] CA-08 — Um segundo estorno ativo da mesma original é recusado pelo índice único parcial; depois de
      cancelado o primeiro, um novo estorno é aceito.
- [x] CA-09 — `transaction_catalog` recusa duas linhas ativas do mesmo código e `timeout_seconds`
      negativo.
- [x] CA-10 — `idempotency` recusa `status` fora de 1 a 4.

**Rotinas**

- [x] CA-11 — `fcn_idempotency` devolve `0` para chave ausente e traduz 1, 2, 3 e 4 em 3, 1, 2 e 4.
- [x] CA-12 — `spx_idempotency` insere com 1 ou 4, atualiza de 1 ou 4 para o estado recebido, preenche
      `completed_at` em 2 e 3, recusa a chave concluída com `22023` e acrescenta uma linha de trilha por
      chamada, com `sequence` crescente.
- [x] CA-13 — `spx_log_transaction`, no `Execute`, gera `transaction_id` crescente, grava `P` com o
      `input` na etapa 1 e o `output` na etapa 2.
- [x] CA-14 — No `Confirm`, a etapa 1 passa `P` a `C` e devolve `p_rows = 1`; a segunda vez devolve
      `p_rows = 0` e não muda nada; a etapa 2 conclui a chave com 2 e o `p_output` no `raw_data`.
- [x] CA-15 — No `Cancel`, a etapa 1 marca `reversed_at` sem tocar no `status`; a etapa 2 conclui a
      chave com 3 e, sem erro informado, com `60999` e "A transação não foi executada".
- [x] CA-16 — `spx_recover_transaction` acha a linha pelo id e pela chave, devolve o cabeçalho, o
      `info_execute` e o estado da chave, e `p_found = false` sem linha; `fcn_idempotency_attempt` devolve
      a trilha da chave em ordem de `sequence`, e zero linhas para chave sem trilha.
- [x] CA-17 — `spx_reverse_transaction` recusa cada um dos cinco motivos com o código dele e sem mudar
      nada; marca a original confirmada; desfaz só a marca daquele estorno.
- [x] CA-18 — Rotina chamada com parâmetro fora do domínio lança `22023` com o nome dela na mensagem.

**Template e demonstração**

- [x] CA-19 — `spt_sample_note` com `Validate | Execute`, `Confirm` e `Cancel` deixa a nota, o log e a
      chave nos estados esperados, sempre na mesma transação: uma falha no negócio não deixa log nem
      chave escritos.
- [x] CA-20 — `Validate` sozinho com texto vazio devolve `p_status = 60100` e não grava nada.
- [x] CA-21 — `spt_sample_note_reversal` estorna a nota confirmada: a original fica `(C, marcada)` com o
      id do estorno; cancelar o estorno pendente desfaz a marca.
- [x] CA-22 — `spt_template.sql` traz a assinatura completa da regra 19, os blocos da regra 20 e a guarda
      da regra 21, e não é aplicado pela instalação.
- [x] CA-25 — `spt_sample_note` com `Execute`, `Confirm` ou `Cancel` sem o bit `16` devolve `p_status =
      50600` e não grava nada; `spt_sample_note_read` com `Execute` sem o bit devolve a nota e não grava
      log nem chave.

**Documentação**

- [x] CA-23 — `app/sql/README.md` traz a ordem de instalação, a versão, a posse das tabelas, a regra do
      serviço de retenção e o roteiro de uma `spt` nova a partir do template.
- [x] CA-24 — O `ARCHITECTURE.md` de `app/dotnet/` ganha a seção do esquema: as tabelas, a tradução do
      estado da chave, as duas etapas do log e a marca de estorno; o `writing_guard` passa.
