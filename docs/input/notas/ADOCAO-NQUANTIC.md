# Adoção de conceitos do NQuantic (`nq-sdk` e `nq-sec-sdk`)

> Material bruto para o `/bks:canonize`. Nada aqui é decisão fechada até entrar em
> `docs/canonical/CONTEXT.md` e virar ADR.

## Estado em 2026-09-29

### Por que esta nota existe

`[AUTOR]` O motor do NQuantic (`X:/2brains/repos/w3/nquantic`) traz uma arquitetura de motor
transacional **já validada**, com uma série de características definidas. Os conceitos do `nq-sdk`
(motor) e do `nq-sec-sdk` (segurança) devem ser aplicados ao `bks-motor-sdk`, com ressalvas:

- o NQuantic é específico de transacionamento **financeiro e bancário**, apoiado em conceitos do
  BANPARÁ; o `bks-motor-sdk` é **amplo e genérico** — as ideias do autor para transformar qualquer
  solução de software num sistema apoiado em transações;
- a **essência** do NQuantic é aceita: estruturação de código, pipelines de execução, integração
  com banco de dados, sistema apoiado em stored procedures transacionais e auxiliares;
- o **layout de parâmetros fixos** precisa ser adaptado;
- **não há a restrição do NQuantic** sobre regra de negócio: parte pode ficar na camada de stored
  procedures, e ela convive com validações e regras na aplicação;
- a segurança fica **concentrada no próprio `bks-motor-sdk`**, não em dois componentes.

`[PESQUISA]` Diferença de estado desde a primeira referência: em 2026-09-07 o `nq-sdk` só tinha
`Core/Domain` e `Core/Enums`. De lá até 2026-09-28 o NQuantic fechou os ADR-016 a ADR-048 — sessão,
pipeline, modos de execução, contratos, erros e superfície pública. Esta nota é a colheita dessa
diferença, mais o `nq-sec-sdk`, que não tinha sido considerado.

### Contradições declaradas com o que já está fechado

Regra 3 da pasta: estas colidem com decisões em `docs/canonical/` e **precisam** ser resolvidas
explicitamente no próximo `/bks:canonize`, não absorvidas em silêncio.

| Fechado hoje | O que esta nota propõe | Argumento |
|---|---|---|
| ADR-004 e CONTEXT: pacotes `Bks.Engine.SqlServer` e `Bks.Engine.PostgreSql` em pé de igualdade; `OUTPUT` (SQL Server) e `INOUT` (PostgreSQL) | **PostgreSQL é o dialeto primário**, com Supabase como alvo; SQL Server fica para depois | `[AUTOR]` o motor é preparado para qualquer banco SQL, preferencialmente PostgreSQL |
| ADR-002: procedure-only, sem outro meio | porta de **runner trocável**; a única implementação entregue é a `spt` | `[AUTOR]` o runner do NQuantic (ADR-027 NQ) é ideia aceita; a premissa procedure-only continua valendo para o que o motor entrega |
| ADR-011: o cliente encadeia as actions; o motor não orquestra | **executor-template** (máquina herdada) como **ajudante opcional**; o encadeamento manual continua valendo | `[AUTOR]` de acordo com a proposta |
| ADR-003: `[20]` Idempotency obrigatória | chave genérica `(tenant, channel, key)` com **retenção** no lugar da purga por virada de dia contábil | `[AUTOR]` "ok" para a proposta — ver incerteza abaixo |
| CONTEXT "Fora": qualquer coisa de HTTP | portas de auth no núcleo; adaptador da ACL por HTTP em **pacote separado** | `[AUTOR]` de acordo; o núcleo segue sem HTTP |
| ADR-001: sem cofre, configuração vem do host | **porta de segredo** no núcleo, com a configuração do host como fonte padrão | compatível: um cofre futuro seria só mais um adaptador, não uma dependência |

> [!uncertain] **`[20]` continua obrigatória ou vira opt-in?** A proposta aprovada fala da chave e da
> retenção. No NQuantic a etapa é opt-in (ADR-022 NQ); no bks o ADR-003 a declara obrigatória. A
> aprovação do autor não decide explicitamente entre os dois.

### Banco de dados: PostgreSQL primeiro

`[AUTOR]` O `bks-motor-sdk` é preparado para integrar com qualquer banco SQL, **preferencialmente
PostgreSQL**; SQL Server pode vir no futuro. Foco em **PostgreSQL ou Supabase**. Adotar o
**dialeto PostgreSQL**.

`[AUTOR]` Prefixos de objeto: só **`spt`**, **`spx`** e **`fcn`**. `spi` (integração) e `spc`
(carga) do NQuantic (ADR-034 NQ) **não** entram.

`[AUTOR]` Os bancos core e cross do NQuantic são muito focados na autorização bancária, mas o
**core tem tabelas e rotinas do fluxo transacional** que o bks-motor espera — pode adotar o que for
necessário.

`[PESQUISA]` Objetos do QuanticCore (`app/sql/quanticcore/`) que são do fluxo transacional, e não da
autorização bancária — candidatos a adaptar:

| Objeto NQ | Papel | O que muda no bks |
|---|---|---|
| `LogTransacao` (+ `spxLogTransacao`, `spxRecuperarLogTransacao`, `spxEstornarLogTransacao`) | log de negócio, fonte única de estado; gera o id da transação | sai `DataContabil` e agência; entra `tenant`; conversa com o ADR-010 do bks |
| `spxRegistrarInfoExecutar` | o motor grava `{input, output}` depois do `Execute` (ADR-043 NQ) | genérico |
| `Idempotencia` + `ControleIdempotencia` + `spxPersistirIdempotencia`, `spxControleIdempotencia`, `fcnIdempotencia` | idempotência em três pernas, replay com retorno original e trilha por tentativa | a chave perde `DataContabil`; entra a retenção |
| `CorrelationId` | correlação entre transações | genérico |
| `ConfiguracaoSnapshot` | snapshot de configuração | `[INFERIDO]` avaliar se tem papel fora do bancário |
| `Transacao` (catálogo, via seed `900-TransacaoDemo.sql`) | código, `spt`, contrato de entrada e resposta, versão, ativo | genérico |
| `spt` de demonstração 900/901/902 | modelo de anatomia da `spt` | só a anatomia; o conteúdo é bancário |

**Fora:** `fcnTotal*`, `fcnSaldo*`, `spxRegistrarLancamento*`, `spxControleTitularidade`,
`spxBloqueioSaldoCargaSalario`, `Dominios`, `preparar-dia-contabil.sql` — todos de conta, saldo,
lançamento ou dia contábil.

> [!uncertain] **Os scripts do QuanticCore são T-SQL.** A adoção é de **modelo e mecânica**, reescrita
> em PL/pgSQL, não cópia. O levantamento coluna a coluna de `LogTransacao` e `CorrelationId` não foi
> feito: os arquivos de `tabelas/` alteram tabelas que já existem no banco legado.

> [!uncertain] **`PROCEDURE` ou `FUNCTION` no PostgreSQL/Supabase.** `[INFERIDO]` A anatomia da
> `spt` depende de `BEGIN`/`COMMIT`/`ROLLBACK` por bloco. No PostgreSQL só `PROCEDURE` (chamada por
> `CALL`, fora de bloco transacional aberto) controla transação; `FUNCTION` roda inteira na transação
> de quem chama. O Supabase expõe por RPC (PostgREST) apenas `FUNCTION`. Se o motor fala com o banco
> por conexão direta (Npgsql, pgx), `PROCEDURE` com `INOUT` funciona; por PostgREST, não. Isso decide
> o template da `spt` e responde parte da Q10 (a guarda de transação aninhada).

### Contratos e schema

`[AUTOR]` Aprovada a adoção do **módulo Go necessário** para os conceitos do contrato permanente
(ADR-029 NQ) e da conferência da mensagem, não do envelope (ADR-031 NQ) — validação por JSON Schema.

> [!uncertain] **Contrapartida .NET.** No NQuantic a conferência usa `JsonSchema.Net`. A aprovação
> citou o módulo Go; o pacote NuGet equivalente ainda precisa de aprovação explícita. O nome do
> módulo Go também não foi escolhido.

### Motor: o que se adota

`[AUTOR]` Aceito o catálogo abaixo, com as ressalvas desta nota. `[PESQUISA]` Fonte: ADRs do
NQuantic e `docs/canonical/CONTEXT-MOTOR.md` de lá.

| Conceito | ADR NQ | Situação no bks |
|---|---|---|
| Registro por código: `AddTransaction<TIn,TEnvelope,TOut>(code, …)`; quem chama só vê `ExecuteAsync(code, input)` | 019 | novo |
| Catálogo de transações (código, `spt`, contratos, versão, ativo), lido por transação, sem cache | 021/027 | novo |
| Contrato permanente: contrato novo exige código novo; a versão só memoiza a conferência | 029/031 | novo |
| Ações no envelope (`Validate`, `Execute`, `Confirm`, `Cancel`) e runner trocável (`IActionRunner`, padrão `spt`) | 027 | novo |
| Executor-template (máquina herdada), como ajudante opcional | 019 | novo, opcional |
| Modo **Evaluate**: simula sem persistir nem consumir chave, ao lado de Complete e Pending | 028 | novo |
| TXC viaja por parâmetro, sem `AsyncLocal`; as portas recebem o TXC inteiro | 020 | torna normativo o que era implícito |
| Composição sem I/O: o processo sobe com o banco fora do ar | 016 | estende a regra da abertura de sessão |
| Critério configuração × execução: o que não muda entre requisições é configuração | 016/017 | adota o critério; os campos bancários saem |
| Step base com `Order`, `AllowedActions` e span automático; restrição de ação por etapa como guarda | 019/023 | fecha a Q11 (e parte da Q7) |
| Origem do erro (`Source`), preenchida pelo compilador ou runtime, só em telemetria | 036 | novo |
| Telemetria emitida, não exportada; `ActivitySource` como contrato; sem PII; sem `ILogger` no motor | 032 | formaliza |
| Namespaces pelo papel do consumidor, raiz vazia, sessão como guarda-chuva, `Internal/` | 046/047/048 | novo |
| Guardas executáveis de pureza, fronteira de transporte, portas e vocabulário | 015+ | amplia o que já existe |
| Recover não é action: lê o log, não consome bit | 019 | já é assim |

**Descartado:** leitura de conta (033), instituição, agência e posto autorizadores (017/037), data
contábil na chave, NSU de grupo, licença (F5 NQ) e todo o bloco QuanticCore de 038 a 045.

`[PESQUISA]` **Insumo para a Q9:** o NQuantic expressa o desfecho como **par** — `Status` 1
(Authorized), 2 (Confirmed) ou 3 (Waiting), mais `SituacaoEstorno = 'E'` — com `Waiting` como estado
próprio (ADR-028/042/044 NQ).

### Layout fixo da `spt`: adaptado

`[AUTOR]` O layout de parâmetros fixos do NQuantic precisa ser adaptado.

`[INFERIDO]` Proposta — núcleo fixo genérico mais uma bolsa de contexto:

- **Núcleo de entrada:** `TenantId`, `UserId`, `ApproverId?`, `Channel?`, `DeviceId`,
  `TransactionCode`, `IdempotencyKey`, `Action` (bitmask), `ExpectedStatus`, `TargetStatus`,
  `TransactionId` (gerado pela `spt`), `ReferenceDate?`, `CorrelationId`, `TraceId`, `SpanId`,
  `Payload`.
- **`Context` (JSON):** atributos de domínio do consumidor — onde um banco poria agência e posto.
  Sem ela, cada domínio pressiona para mudar a assinatura fixa.
- **Saída:** `PayloadOut`, `Status`, `Error` (JSON no formato de erro do NQ, adaptado: tipo, código,
  mensagem, origem).
- **Binding por nome** no adapter, não por posição.

> [!uncertain] A proposta muda a contagem fixada no ADR-002/ADR-004 (15 entrada + payload + 4 saída).
> O `Context` e o binding por nome precisam do aval do autor antes do canônico.

### Regra de negócio: na aplicação e na procedure

`[AUTOR]` A implementação de regras de negócio pode ser em parte aplicada na camada de stored
procedures, e também conviver com validações e regras na aplicação. Não há a restrição descrita no
NQuantic, onde a regra é **proibida** na procedure (Q-ACT-01 NQ).

`[INFERIDO]` Formalizar as duas camadas:

- regra de aplicação nos steps `[10]`, `[30]` e `[40]`, ou no `ApplyRule` do executor-template;
- regra na `spt` permitida, **recomendada** quando a guarda precisa de lock. O ADR-045 NQ é o
  exemplo: o estorno repete a regra sob lock como guarda de integridade;
- o erro de negócio da `spt` volta pelo JSON de erro com tipo Business, e o motor repassa sem julgar.

Isso já é compatível com o "ausência de proibição" do CONTEXT; muda o tom de tolerado para
**previsto**.

### Segurança dentro do motor

`[AUTOR]` Sem integração com o cofre Conjur e sem identity específico (Keycloak, CyberArk). No
futuro haverá uma **API nativa**, construída à parte, que fará o papel de **ACL**, para que o motor
seja agnóstico. Esse passo é futuro, mas o motor precisa **permitir a injeção de auth** como o
`nq-sec-sdk` faz — concentrado no `bks-motor-sdk`, não em dois componentes.

`[PESQUISA]` No NQuantic o motor **não tem** porta de auth: a API valida o bearer e passa só valores
já resolvidos (ADR-013 NQ). A proposta abaixo diverge disso deliberadamente, porque o autor quer o
ponto de injeção no motor.

`[INFERIDO]` Proposta:

- **`IIdentityResolver`** — credencial opaca mais cabeçalhos devolvem `BksIdentity` (subject,
  tenant, roles, scopes, claims). Roda na **abertura da sessão** e preenche `UserId`, `Channel` e
  `ApproverId`.
- **`IAuthorizer`** — decide se a identidade pode executar o código X, no canal Y, com a action Z.
  Roda **por transação, antes do `[10]`**, como pré-condição do pipeline, não como step do
  consumidor.
- **Adaptador padrão "host confiável"** — aceita a identidade já resolvida pelo host. É o
  comportamento de hoje, até a ACL existir.
- **Adaptador da ACL em pacote separado** (`Bks.Engine.Auth.Http` / `bksengine/authhttp`) — o
  núcleo continua sem HTTP.

`[PESQUISA]` Lições do `nq-sec-sdk` que a proposta já incorpora:

- `BksIdentity` precisa de construtor **público**. No NQ, `NqValidatedToken.Create` é `internal`, o
  que impede um adaptador externo de construí-lo.
- Nenhum registro faz I/O. O `EnsureProviderIsReachable` do NQ faz I/O síncrono no registro e
  viola a composição sem I/O.

`[INFERIDO]` O que se aproveita do `nq-sec-sdk`:

| Capacidade | Como fica no bks |
|---|---|
| `NqResult`/`NqError` | unificado com o resultado do motor (coleção de erros), com faixa própria para segurança; o NQ hoje traduz um no outro |
| Guarda de composição (`EnsureValid` + exceção de composição) | adotada |
| Porta de segredo (`GetSecretAsync`, `GetConnectionStringAsync`) | adotada, com a configuração do host como fonte padrão |
| Política de connection string | adotada, reescrita para PostgreSQL (`sslmode`) |
| Portas de auditoria que não aceitam valor sensível | adotadas |
| Porta de cifra com AES-SIV (RFC 5297) sobre a BCL | opcional, fase posterior; `institution` vira `tenant`. Motivação: payload retido no journal (Q4) |
| Testes de arquitetura: `CommentBudget`, `PublicSurface`, `AsyncPurity`, `DomainPurity`, `PackageBaseline` | adotados |

**Descartado:** Conjur e `CONFIG_FALLBACK`, `NqIdentityProvider` e `NqClaimMap` (Keycloak,
CyberArk), validador JWT próprio, HSM, licença, SQLCLR e o assembly `netstandard2.0` de cifra.

### Paridade .NET e Go

`[INFERIDO]`

| Conceito | .NET | Go |
|---|---|---|
| Executor-template | classe base abstrata | interface mais função orquestradora |
| TXC | `record` por parâmetro | `ctx` mais `*Txc` explícito |
| Registro por código | `AddTransaction<…>` no DI | `engine.Register(code, handler)` montado no `main` |
| Origem do erro | `CallerMemberName` / `CallerFilePath` | `runtime.Caller` |
| Portas de auth e segredo | interfaces em `Extensibility` | interfaces declaradas no pacote consumidor |
| Resultado | coleção de erros | `(T, error)` com `errors.Join` (já decidido) |
| Driver PostgreSQL | `Npgsql` | `pgx` |

> [!uncertain] `Npgsql` e `pgx` são dependências de adapter e ainda não foram aprovadas
> explicitamente.

### Respostas do autor às incertezas acima

Mesma data, segunda rodada. Resolvem as incertezas marcadas nas seções anteriores; o texto delas
fica como estava, para rastro.

| Incerteza | Resposta |
|---|---|
| `[20]` obrigatória ou opt-in | `[AUTOR]` **obrigatória**. Diverge do NQuantic (ADR-022 NQ) e confirma o ADR-003 do bks |
| `PROCEDURE` ou `FUNCTION` | `[AUTOR]` **`PROCEDURE`**. Consequência `[INFERIDO]`: o motor fala com o banco por conexão direta (Npgsql, pgx), chamando por `CALL`; o RPC do Supabase via PostgREST fica fora do caminho do motor |
| Layout fixo | `[AUTOR]` **ok** para núcleo fixo mais `Context` JSON, e a passagem do contexto para a `spt` **semelhante ao NQuantic**: cada campo do TXC vira **parâmetro explícito** da `spt`, ligado **por nome** no adapter (não posicional) |
| Pacotes | `[AUTOR]` **aprovados**: `JsonSchema.Net`, `Npgsql`, `pgx` e o módulo Go de JSON Schema |
| Módulo Go de JSON Schema | `[AUTOR]` critério: o mais garantido de ser mantido, sem cobrança e o mais usado. `[PESQUISA]` recomendação abaixo |

`[PESQUISA]` Módulos Go de JSON Schema, consultados na API do GitHub em 2026-09-29:

| Módulo | Licença | Estrelas | Último push | Última release | Situação |
|---|---|---|---|---|---|
| `github.com/santhosh-tekuri/jsonschema/v6` | Apache-2.0 | 1.276 | 2026-09-21 | v6.0.3 · 2026-08-06 | ativo, major estável; drafts 4 a 2020-12 |
| `github.com/google/jsonschema-go` | MIT | 480 | 2026-05-22 | v0.4.3 · 2026-04-27 | ativo, mas **pré-1.0** — API ainda pode quebrar |
| `github.com/xeipuuv/gojsonschema` | Apache-2.0 | 2.737 | 2024-06-28 | — | o mais estrelado, **parado há dois anos**, 144 issues abertas, só até draft-07 |

`[INFERIDO]` Pelo critério do autor, **`santhosh-tekuri/jsonschema/v6`**: licença livre, versão
estável, manutenção ativa, e é o mais usado entre os mantidos. Tem paridade de draft (2020-12) com o
`JsonSchema.Net` do lado .NET. O `gojsonschema` é mais estrelado, mas está abandonado.

> [!uncertain] Recomendação pelo critério declarado; falta só o aval explícito do autor ao nome.

### `LogTransacao` e `CorrelationId` no QuanticCore

`[PESQUISA]` O script `tabelas/350-LogTransacao.sql` só **ajusta** a tabela, que nasce no esquema base
do legado. As colunas abaixo vêm do `INSERT`/`UPDATE` da `spxLogTransacao`, do `SELECT` da
`spxRecuperarLogTransacao`, do ajuste 350 e do `CONTEXT-MOTOR.md` do NQuantic.

| Coluna NQ | Tipo NQ | Papel | No bks |
|---|---|---|---|
| `InstituicaoId` | `SMALLINT` | tenant, parte da chave | `tenant_id` |
| `Agencia` | `SMALLINT` | parte da chave | **sai** (bancário; vai para o `Context` de quem precisar) |
| `DataContabil` | `DATE` | parte da chave | **sai** da chave; `reference_date` opcional (porta do ADR-001) |
| `Nsu` | `BIGINT` | id da transação, gerado dentro da `spt`; parte da chave | `transaction_id` |
| `NsuGrupo` | `BIGINT` | lote | **sai** |
| `Canal` | `SMALLINT` | canal de origem | `channel` |
| `ChaveIdempotencia` | `VARCHAR(100)` | liga o log à idempotência | `idempotency_key` |
| `CodigoTransacao` | `INT` | código no catálogo | `transaction_code` |
| `Status` | `TINYINT` | 1 Authorized · 2 Confirmed · 3 Waiting | `status` — insumo da Q9 |
| `SituacaoEstorno` | `CHAR` | `'E'` quando estornada | `reversal_flag` |
| `NsuEstorno` | `BIGINT` | referência cruzada à transação de estorno | `reversal_transaction_id` |
| `DataCriacao`, `DataConclusao` | `DATETIME2` | tempos | `created_at`, `completed_at` |
| `InfoValidar`, `InfoExecutar`, `InfoConfirmar`, `InfoCancelar` | `VARCHAR(8000)` | envelope por action (`{input, output}`); a recuperação remonta Confirm/Cancel a partir daqui | uma coluna por action, em `jsonb` |
| `Detalhes` | `VARCHAR(8000)` | texto livre | `details` |
| `Sincronizado` | `BIT` | sincronização com o legado | **sai** |
| `ProdutoId`, `AgenciaConta`, `NumeroConta`, `ValorDinheiro`, `ValorCheque` | vários | conta e valor | **saem** (domínio bancário) |

`[PESQUISA]` Chave no NQ: `(InstituicaoId, Agencia, DataContabil, Nsu)`. `[INFERIDO]` No bks:
`(tenant_id, transaction_id)`.

`[PESQUISA]` **`CorrelationId` não é tabela.** É a coluna `VARCHAR(64) NOT NULL`, indexada, das nove
tabelas de lançamento do QuanticCore (`Lancamento*`), e guarda a chave de idempotência do canal.
Como objeto, é bancário e **não entra**. Fica o conceito: correlação com até 64 caracteres, que no
bks já viaja no TXC e no núcleo da `spt` como `CorrelationId`.

> [!uncertain] **Teto do payload.** O NQ limita envelope e payload a `VARCHAR(8000)`, um teto de SQL
> Server (ADR-018/034 NQ). No PostgreSQL o natural é `jsonb`, sem teto prático. Falta decidir se o bks
> impõe um teto próprio.

> [!uncertain] O `Status` do NQ (1/2/3 mais a marca de estorno) precisa ser reconciliado com a máquina
> de estados do bks (`Pending`, `Executing`, `Executed`, `Confirmed`, `Cancelled`, `Reversed`,
> `ExecutionUnknown`, `CompensationFailed`). É a Q9.

### Terceira rodada: teto, módulo Go e Q9

`[AUTOR]` **Sem teto de payload.** O motor não impõe limite; envelope e payload em `jsonb`.

`[AUTOR]` **Módulo Go de JSON Schema: `github.com/santhosh-tekuri/jsonschema/v6`.** Fecha a incerteza
do nome.

`[AUTOR]` Q9: reconciliar, e pode sugerir. O que segue é a sugestão.

#### Q9 — reconciliação sugerida

`[INFERIDO]` Três modelos em jogo:

| Modelo | Onde | Valores |
|---|---|---|
| Máquina de estados do motor | journal (`bks_transaction`) | `Pending`, `Executing`, `Executed`, `ExecutionUnknown`, `Confirmed`, `Cancelled`, `Reversed`, `CompensationFailed` |
| Log de negócio do bks | tabela de log (ADR-010) | par (status `P`/`C`, estorno) |
| Log do NQuantic | `LogTransacao` | `Status` 1 Authorized · 2 Confirmed · 3 Waiting, mais `SituacaoEstorno = 'E'` |

**Proposta:**

1. **As duas camadas continuam separadas e com papéis distintos.** O journal guarda o que o motor
   **sabe sobre a operação**. O log guarda o **fato de negócio**. Os estados operacionais —
   `Pending`, `Executing`, `ExecutionUnknown`, `CompensationFailed` — não são fatos de negócio e não
   têm lugar no log.
2. **`Cancelled` e `Reversed` continuam existindo como nomes no motor.** São a projeção do par do log
   para quem consome a API do motor, que não deve ter de ler dois campos para saber o desfecho.
   Responde a pergunta da Q9: o motor não expressa o desfecho como par; o log, sim.
3. **O par do ADR-010 fica como está.** O `Waiting` do NQuantic **não entra** como terceiro status.
   No NQ ele separa a transação estacionada de propósito (modo Pending) da que ficou `Authorized`
   no meio de um fluxo Complete. No bks o cliente sempre encadeia as actions (ADR-011), então todo
   `P` já é "à espera de decisão"; a distinção entre em curso e órfã é operacional e fica no
   journal (`Executed` × `ExecutionUnknown`).
4. **Para o desfecho de negócio, o log é a fonte de verdade.** É a lição do ADR-028 NQ. O log é
   escrito no mesmo `BEGIN TRAN` da `spt` (ADR-005), então ele commita ou some junto com o negócio.
   O journal pode ficar para trás numa queda; o log não.
5. **`ExecutionUnknown` se resolve lendo o log.** Linha `(P, null)` presente: o `Execute` commitou, e
   o estado apurado é `Executed`. Linha ausente: não commitou, e a transação pode ir a `Cancelled`
   sem compensação. A recuperação deixa de depender só do timeout e passa a ter evidência — o motor
   continua sem decidir por conta própria, só apura.

**Correspondência:**

| Estado do motor | Log (status, estorno) | Observação |
|---|---|---|
| `Pending` | sem linha | o log nasce no `Execute` |
| `Executing` | sem linha commitada | a `spt` está dentro do `BEGIN TRAN` |
| `Executed` | (`P`, null) | |
| `ExecutionUnknown` | (`P`, null) **ou** sem linha | a presença da linha resolve (item 5) |
| `Confirmed` | (`C`, null) | |
| `Cancelled` | (`P`, marcado) | cancelamento da própria transação; sem transação de estorno |
| `Reversed` | (`C`, marcado) | com `reversal_transaction_id` apontando a transação de estorno |
| `CompensationFailed` | último par commitado | só no journal; intervenção humana |
| modo Evaluate | sem linha | não persiste nem consome chave |

**Forma da marca de estorno.** O campo "estorno" do ADR-010 vira duas colunas: `reversed_at`
(`timestamptz`, nula por padrão; preenchida é a marca) e `reversal_transaction_id` (nulo no
`Cancelled`, preenchido no `Reversed`). Assim o `Cancelled` tem marca sem transação de estorno, e a
referência cruzada do estorno (CONTEXT, "Recuperação e estorno") fica no dado.

> [!uncertain] O item 4 (log como fonte de verdade do desfecho) muda o peso relativo entre journal e
> log, que o CONTEXT hoje trata como camadas paralelas. Precisa do aval do autor no canonize.

### Quarta rodada: fechamentos para o canonize

`[AUTOR]` **Auth: fecha como proposto.** `IIdentityResolver` na abertura da sessão, `IAuthorizer` por
transação antes do `[10]` como pré-condição fixa, adaptador padrão "host confiável", adaptador HTTP
da ACL em pacote separado.

`[AUTOR]` **Q9, item 4: aprovado.** O log de negócio é a fonte de verdade do desfecho, e
`ExecutionUnknown` se resolve lendo o log.

`[AUTOR]` **Cifra: a porta entra agora, a implementação depois.** `ICipher` faz parte do contrato
desde a primeira versão; o AES-SIV fica para uma fase posterior.

### Quinta rodada: as perguntas em aberto do CONTEXT v4

Uma por vez, a partir da lista de perguntas em aberto da v4.

| # v4 | Pergunta | Decisão `[AUTOR]` |
|---|---|---|
| 7 | O log de negócio é entregue pelo motor ou só especificado? | **O motor entrega** `bks_business_log`: colunas fixas mais `context jsonb`; o consumidor só cria índices. Mesma posse do NQ, onde o consumidor nunca toca na `LogTransacao`; muda que o motor cria a tabela e troca as colunas bancárias pelo `context` |
| 10 | `ConnectionString` nas options ou na porta de segredo? | **Só a porta.** Sai das options, e o motor pede a connection string por sessão, como no NQ. O que for setado nas options é registrado num **secret**: o adaptador padrão é um repositório em memória preenchido na composição, sem I/O. O segredo não revela o valor no `ToString` |
| 9 | Faixa e `Type` do erro de segurança | **`Type` `Security`, faixa 70000–79999**: identidade recusada e autorização negada. Segredo e cifra continuam em `Infrastructure` 52xxx. Um código por capacidade; o motivo real vai só para a auditoria |
| 11 | Actions permitidas por etapa | **Igual ao NQuantic:** `[10]` `Validate`; `[20]` a consulta de idempotência, classificada como `Validate`; `[30]` `Validate`, que é só leitura; `[40]` todas; `[50]` `Confirm` e `Cancel`. `[10]` deixa de ser "sem banco" (ajusta o ADR-003) |
| 8 | Auxiliares em volta das duas `spx` | **Uma `spx` por responsabilidade:** `spxLogTransaction` (escrita, pela `spt`), `spxRecoverTransaction` (leitura, pelo motor), `spxReverseTransaction` (marca de estorno), `spxIdempotency` (estado e trilha) e `fcnIdempotency` (consulta da `[20]`). O `info_*` é gravado pela `spxLogTransaction` dentro do `BEGIN TRAN` da action; não há equivalente ao `spxRegistrarInfoExecutar`. Ajusta a contagem do ADR-010, não o princípio |
| 5 (parte) | Grafia no PostgreSQL | **`snake_case` em tudo, sem aspas:** `spt_create_user`, `spx_log_transaction`, `fcn_idempotency`, `p_tenant_id`. Motivo: o PostgreSQL passa para minúsculo o identificador sem aspas, e com o camelCase a ligação por nome ficaria dependente de aspas. Ajusta o ADR-002. O SQL Server futuro usa a grafia dele, e o adapter de cada dialeto traduz |
| 4 | Retenção de idempotência e de `bks_transaction_step` | **Um serviço à parte, ainda a projetar, faz a limpeza conforme o contexto do negócio.** O motor não purga nem entrega procedure de purga. O README registra a regra que esse serviço precisa respeitar: não apagar a chave de transação ainda não terminal |
| 12 (parte) | Módulo Go (QG1) | **Um módulo por pacote publicável:** núcleo `bksengine`, `bksengine/pgsql` e `bksengine/authhttp`, cada um com `go.mod` e versão próprios. Espelha os pacotes .NET e mantém o núcleo sem driver nem HTTP no grafo. O caminho (`<org>`, host) depende da lacuna 1 |
| 12 (parte) | Nomes da superfície | **.NET, seis namespaces:** `Bks.Engine.Hosting`, `.Diagnostics`, `.Sessions`, `.Sessions.Results`, `.Sessions.Transactions`, `.Extensibility`, mais `Internal/`. **Go, pacote único** `bksengine` mais `internal/`, porque a paridade é de papel, não de árvore. Step base: `BksStep<TSubject>` / `bksengine.Step` |
| 13 (parte) | Scripts SQL | **`app/sql/{dialeto}/{tipo}/` com prefixo numérico**, como no NQ: `tables/`, `functions/`, `procedures/`, `templates/` (normativo), `samples/`, `verify/`; `sqlserver/` vazio até o dialeto entrar |
| 13 (parte) | Guardas de arquitetura | **Pasta `Architecture/` no projeto de teste de cada plataforma**, como no NQ (Go: `architecture_test.go`). **As sete guardas entram na F1**, incluindo a de vocabulário, porque o léxico já está no canônico v4. Cada guarda tem caso positivo e negativo |
| 13 (parte) | Documento de conhecimento de Go | **`brain/engineering/go/`, um arquivo por assunto**, mais um `README.md` como índice. Cada entrada traz decisão, porquê, o equivalente no .NET e a fonte. A lição que servir fora do motor vai anonimizada para `knowledge/wiki/go/` do vault |
| 1, 2, 3 | Registro, distribuição dos scripts e migração | **Adiadas para a fase final**, por decisão do autor. Ficou registrada a recomendação: NuGet no GitLab Package Registry; Go por tag git com `GOPRIVATE`; scripts embutidos (`EmbeddedResource` / `embed.FS`); `migrations/` só adicionadas, com `bks_schema_version`, aplicadas pelo consumidor |

**Ficam como artefato, não como decisão:** o template da `spt` em PL/pgSQL (lacuna 5) e o DDL do
journal em PostgreSQL (lacuna 6). Fecham quando forem escritos na F1, seguindo as decisões acima.

### O que fica para o `/bks:canonize`

1. Resolver a tabela de contradições desta nota contra ADR-001, 002, 003, 004 e 011. A de ADR-003
   (`[20]`) virou confirmação.
2. Consolidar as respostas: `[20]` obrigatória, `PROCEDURE` com `CALL`, núcleo + `Context` com
   parâmetros explícitos ligados por nome, pacotes aprovados.
3. Registrar o módulo Go `santhosh-tekuri/jsonschema/v6` e o payload `jsonb` sem teto.
4. Q9: levar a reconciliação sugerida acima e colher o aval, sobretudo do item 4.
5. Q10 com a resposta `PROCEDURE`.

---

## Estado em 2026-10-01

### A terceira colheita

`[PESQUISA]` Desde a colheita de 2026-09-29, o NQuantic fechou os **ADR-049 a 053** (29 e
30/09). O `nq-sec-sdk` não mudou. O motor do NQ está em `2.0.1`, na branch `dev-2.0.0`, e a 2.0.0
não foi liberada. ADR-050 a 053 foram testados em banco descartável e pelo `DebugNqSdkAPI`, não no
QuanticCore.

### Contradições declaradas com o que já está fechado

Regra 3 da pasta: o próximo `/bks:canonize` precisa resolvê-las explicitamente.

| Fechado hoje | O que esta seção propõe | Argumento |
|---|---|---|
| ADR-014 e CONTEXT v5 § Superfície pública: "telemetria emitida, não exportada; a exportação é do host" (ADR-032 NQ) | **o motor compõe a telemetria a pedido do cliente e emite métricas** (ADR-051 NQ) | `[AUTOR]` enriquece a capacidade do motor e é transparente para o cliente, mas configurável: sem a chamada, nada é coletado |
| CONTEXT v5 § Guardas: baseline de pacotes; o núcleo sem SDK OpenTelemetry | **três pacotes OpenTelemetry no núcleo** | `[AUTOR]` escolheu a opção do NQ, e não um pacote separado |
| CONTEXT v5 § Ciclo de vida: `Cancelled` e `Reversed` são terminais, e o cliente "nada" pode | **`Cancel` sobre `Cancelled` repete o desfecho** | `[AUTOR]` a decisão repetida é replay, como no ADR-053 NQ |
| CONTEXT v5 § DDL: `bks_idempotency` só com `Success bit` | **`status` e `completed_at` na chave** | `[AUTOR]` concluir é concluir, confirmando ou cancelando (ADR-052 NQ) |
| ADR-003: a varredura de transação órfã é do host | **quem decide a pendente é quem a executou** (ADR-050 NQ) | `[AUTOR]` "como está no NQ, uma vez que validamos" — ver incerteza abaixo |

### O que entra, ADR por ADR

**ADR-049 NQ — comentário sem ponteiro, README sem artefato SDD.** `[INFERIDO]` Entra sem conflito,
porque já é a regra 14 do perfil global. A guarda "orçamento de comentário" do CONTEXT ganha uma
terceira verificação: reprova ponteiro para documento ("Ver ARCHITECTURE.md", "Ver README") e
código de spec (`[ADR-xxx]`, `CA-xx`, `TASK-xxx`, nome de fase). O `README.md` do componente não
cita ADR nem spec; o `ARCHITECTURE.md` segue citando ADR.

**ADR-050 NQ — o cabeçalho da decisão é o da execução.** `[AUTOR]` Adotado como no NQ. `Confirm`
e `Cancel` de uma transação `Executed` exigem o mesmo cabeçalho do `Execute`: `UserId`, `DeviceId`,
`Channel` e chave de idempotência. O `ApproverId` é conferido só quando a execução gravou um. A
divergência recusa com erro de negócio, nomeando o primeiro campo diferente; a conferência vem antes
da matriz de aceitação. O log passa a guardar o cabeçalho inteiro da execução, e a recuperação o
devolve.

`[PESQUISA]` No NQ, o bug que motivou a regra foi a chave da decisão diferente da chave da execução:
o `UPDATE` da idempotência não achava linha, e a chave da execução ficava "aguardando" para sempre.

> [!uncertain] **A varredura de órfã do host decide com outra identidade.** O ADR-003 dá ao host a
> varredura de transação órfã, e um worker de varredura tem outro `UserId` e, provavelmente, outro
> `Channel`. Com a conferência do NQ, a decisão dele seria recusada. Caminhos possíveis: a varredura
> se apresenta com o cabeçalho gravado, que a recuperação devolve; ou a conferência ganha exceção
> explícita para uma identidade de sistema. A decisão é do autor.

**ADR-051 NQ — a telemetria se compõe pelo motor.** `[AUTOR]` Adotado como no NQ, no próprio
pacote do motor. `AddBksEngineTelemetry`, encadeado no `AddBksEngine`, liga o OpenTelemetry, a fonte
e o medidor do motor, o que o cliente acrescenta em `Tracing`/`Metrics`, o log e a exportação OTLP.
Sem a chamada, nada é coletado. O `AddBksEngine` só declara a fonte e o medidor, sem criar provider.

`[INFERIDO]` As quatro métricas, com nome genérico e atributos de conjunto fechado (identificador,
chave e usuário ficam no span):

| Instrumento | Tipo | Atributos |
|---|---|---|
| `bks.transaction.duration` | histograma, segundos | código, canal, modo, desfecho, tipo do erro |
| `bks.session.open.duration` | histograma, segundos | canal, desfecho, tipo do erro |
| `bks.spt.duration` | histograma, segundos | procedure, action, status |
| `bks.idempotency.outcomes` | contador | desfecho |

`[INFERIDO]` Pacotes no núcleo .NET, versão do NQ: `OpenTelemetry.Api.ProviderBuilderExtensions`,
`OpenTelemetry.Extensions.Hosting` e `OpenTelemetry.Exporter.OpenTelemetryProtocol`, `1.19.1`. A
guarda de baseline de pacotes passa a listá-los.

> [!uncertain] **O par Go.** No Go a paridade é de papel (ADR-012). O núcleo `bksengine` passaria a
> depender do SDK e do exportador OTLP do OpenTelemetry, além da API que já usa. Falta confirmar se
> o Go segue o mesmo arranjo ou se a composição vai para um módulo próprio, que o ADR-012 permitiria
> como divergência de forma.

**ADR-052 NQ — canal e autorizador no log; o cancelamento conclui a chave.** O que é bancário não
entra: agência e posto do canal e do autorizador, PK pelo autorizador, recriação da tabela. O
`context jsonb` e a PK `(tenant_id, transaction_id)` já cobrem o caso genérico.

`[AUTOR]` A parte genérica entra: a `bks_idempotency` ganha `status` (aguardando · concluída · erro)
e `completed_at`. O `Confirm` conclui a chave. O `Cancel`, quando cancela de fato, grava o erro (o
que a aplicação informou, ou um padrão "a transação não foi executada") e conclui a chave, na mesma
transação SQL da `spt`. Reenviar a chave de uma transação cancelada devolve esse erro.

`[INFERIDO]` O serviço de retenção passa a ler o estado da própria chave, e a regra dele vira "não
apagar chave em `aguardando`".

**ADR-053 NQ — cancelar a cancelada devolve o desfecho.** `[AUTOR]` Adotado com a distinção que o
bks tem e o NQ não:

| Decisão | Estado | Resposta |
|---|---|---|
| `Cancel` | `Cancelled` | a saída do primeiro cancelamento, sem chamar a `spt`; sem saída gravada, o erro "não executada" |
| `Confirm` | `Confirmed` | o desfecho da confirmação, sem chamar a `spt` |
| `Confirm` | `Cancelled` | recusa |
| `Cancel` | `Reversed` | recusa, informando o `reversal_transaction_id` |

### Referências do NQ para a F1

`[PESQUISA]`
- `TEMPLATE-SPT.md` do NQ (ainda sem commit lá): base para o template da `spt` em PL/pgSQL.
- `docs/input/notas/arquitetura/telemetria-intrinseca-ao-motor.md` do NQ: a estimativa de custo da
  telemetria, calculada e não medida.
- `CommentBudgetGuard.InspectDocumentReferences`: referência da guarda nova.
- A lacuna do NQ que dá para evitar desde o começo: "um tipo por arquivo" sem guarda executável.

### O que fica para o `/bks:canonize`

1. Resolver as cinco contradições acima e registrar o ADR de cada uma: ADR-014 revisado pela
   telemetria, ADR-003 e ADR-016 pela chave e pela decisão repetida, e o que sair da varredura.
2. ~~Fechar as duas incertezas~~ — fechadas em 2026-10-01; consolidar como decisão.
3. Trocar as citações desta nota pelos ADR-014 a 018, pendência da v5.

### As duas incertezas, fechadas em 2026-10-01

**A varredura de órfã contra o ADR-050 NQ.** `[AUTOR]` Fica como no NQ: o cancelamento de uma
transação pendente traz os dados originais da chamada que a executou, mais a identificação da
transação a cancelar (no NQ, o NSU; no bks, o `transaction_id`). A varredura do host (ADR-003) não
ganha exceção no motor: ela abre a sessão com o cabeçalho gravado, que a recuperação devolve, e
aciona o `Cancel`. Fecha a `[!uncertain]` da varredura acima.

`[INFERIDO]` Consequência: o log registra como autor da decisão o cabeçalho original, não a
identidade de quem disparou o cancelamento.

**A telemetria no Go.** `[AUTOR]` A composição fica no subpacote `bksengine/telemetry`, dentro do
módulo do núcleo: mesmo componente e mesma versão, sem módulo novo. O pacote `bksengine` importa só a
API do OpenTelemetry; o SDK e o exportador OTLP entram no binário só de quem importa o subpacote. É
divergência de forma em relação ao .NET, admitida pelo ADR-012, porque a paridade é de papel. Fecha
a `[!uncertain]` do par Go acima.

**A exceção da guarda de transporte.** `[AUTOR]` Surgiu no `/bks:canonize` da v6. O exportador OTLP
fala HTTP/gRPC e passa a morar no núcleo. A guarda de fronteira de transporte continua barrando HTTP e
driver escritos no núcleo e chamados pelo código do motor, e o exportador entra como **exceção
nomeada** na baseline de pacotes, porque o transporte é do SDK de telemetria. O "Fora: HTTP no núcleo"
passa a ler "sem HTTP de negócio no núcleo".

## Estado em 2026-10-07

### A quarta colheita

`[PESQUISA]` Desde a colheita de 2026-10-01, o NQuantic fechou os **ADR-054 a 067** (01 e 02/10). O
motor teve três commits na `dev-2.0.0`: `b525fe9` (ADR-059 a 062), `939652f` (abertura da sessão,
spans das `spx` e `60999` em toda saída pública) e `1dd0865` (`60301` cita o NSU). O `nq-sec-sdk` foi
para a `1.1.0` (ADR-063 a 065). Os commits de 03 e 05/10 são de banco do QuanticCore e do
QuanticCross, sem efeito no motor.

O autor decidiu oito pontos, um a um. Seis entram, um é descartado e um confirma o que o bks já tem.

### Contradições declaradas com o que já está fechado

Regra 3 da pasta. Nenhum dos itens que entram revoga decisão fechada; eles preenchem lacunas do
CONTEXT v6. A exceção possível é o item 6, sinalizado abaixo como incerteza.

| Fechado hoje | O que esta seção acrescenta | Natureza |
|---|---|---|
| CONTEXT v6 § O par técnico + reportável: vale "para o que o motor produz", sem dizer em que saídas | o par vale em **toda saída pública** | alcance que faltava |
| CONTEXT v6 § Telemetria: só o span `step.{Order}` | spans nas operações internas do motor | acréscimo |
| CONTEXT v6 § Steps: a `[50]` "roda também em falha", sem dizer o que acontece quando ela falha | exceção vira falha tipada; `[50]` crítica ou não crítica | acréscimo |
| CONTEXT v6 § Ciclo de vida: `Reversed` é terminal | possível volta de `Reversed` a `Confirmed` ao cancelar o estorno | descartada: a marca entra no `Confirm` do estorno (item 6) |

### O que entra, item por item

**1. O erro reportável em toda saída pública.** `[AUTOR]` Sim, como no NQ. O par técnico + reportável
("Transação não concluída", o `60999` do NQ) é acrescentado em **toda** falha que sai do motor: a
abertura da sessão, o `Execute`, a avaliação, o `Confirm` e o `Cancel` da pendente e a decisão
repetida. Não é acrescentado quando a falha já traz um erro de tipo `Business`: o cliente já tem o que
mostrar ao usuário.

`[PESQUISA]` No NQ é o `NqPipelineErrors.Complete`, chamado em cada saída pública; ele também registra
os erros no span.

**2. Spans nas operações internas do motor.** `[AUTOR]` Sim. Além do `step.{Order}`, o motor abre span,
marcado em falha, em:

| Span | Onde |
|---|---|
| `bks.session.open` | a abertura da sessão inteira, com o canal como atributo |
| `bks.session.secret` | a ida à fonte do segredo de conexão |
| `bks.catalog.resolve` | a leitura do catálogo de transação |
| `bks.idempotency.check` | a consulta da chave |
| `bks.spt.exec` | cada chamada de `spt`, com procedure e action |
| `bks.execution.record` | a gravação no log |
| `bks.pending.recover` | a recuperação de pendente |

`[INFERIDO]` Os nomes seguem o prefixo `bks.` das métricas. O `nq.account.resolve` do NQ não entra: a
resolução de conta é bancária, e o `[30]` do bks já tem o span do step. Sem `AddBksEngineTelemetry`,
nenhum provider escuta, e o custo é desprezível.

**3. Gravação condicional na `spt` (ADR-058 NQ).** `[AUTOR]` Descartado. A técnica (`UPDATE … WHERE
<estado lido>`, e erro técnico quando nenhuma linha muda) é regra de quem escreve a `spt`, não do
motor. O motor não ganha código técnico para "estado alterado entre a validação e a execução", e o
template da `spt` não a prescreve.

**4. Falha na decisão e a `[50]` crítica.** `[AUTOR]` Sim, como no NQ: "a ideia do NQ é ideal".

- **4a. Exceção nunca chega crua ao cliente.** Se o mapeador, o decisor ou a `[50]` lançam exceção
  durante o `Confirm` ou o `Cancel`, o motor a captura e devolve falha tipada, com o par do item 1.
  O cancelamento (`OperationCanceledException` / `context.Canceled`) continua propagando.
- **4b. A `[50]` é registrada como crítica ou não crítica**, não crítica por padrão:

| `[50]` | Quando devolve falha |
|---|---|
| não crítica | o cliente recebe o desfecho do `[40]`; a falha fica no span |
| crítica | o cliente recebe o erro da `[50]` mais um erro de infraestrutura: "o pós-processamento crítico falhou e a transação não foi reportada como concluída" |

- Em nenhum caso o motor compensa: o que o `[40]` gravou continua gravado.
- Sucesso da `[50]` não apaga falha do `[40]`.
- A restrição de action da `[50]` (`Confirm`, `Cancel`) continua valendo.

`[PESQUISA]` No NQ, a opção é `postProcessingIsCritical` no registro, e o código é `51403`
(`NqPostProcessingErrors.PostProcessingFailed`, tipo `Infrastructure`).

`[INFERIDO]` No bks, a opção entra no registro da transação, e o código fica para a tabela de erros
da F1.

**5. Os erros de estorno, um código por motivo (ADR-066 NQ).** `[AUTOR]` Sim. A recusa de estorno
ganha família própria, com um código para cada motivo:

| Motivo |
|---|
| a transação original não existe |
| a original já é um estorno |
| a original não está confirmada |
| a original já foi estornada |
| estorno confirmado não se cancela |

`[INFERIDO]` Entra no artefato da F1 "códigos de erro das recusas de decisão"; a faixa numérica é
decidida lá. O código de cabeçalho divergente (`60305` no NQ) é do motor e fica fora desta família.

**6. Estorno desfeito fica marcado, sem deleção (ADR-067 NQ).** `[AUTOR]` Sim, sem deleção. Nenhuma
linha de estorno é apagada. A unicidade "um estorno por original" vale só para o estorno **ativo**.
Assim a original pode ser estornada de novo depois de um estorno cancelado, e o desfeito fica como
histórico.

`[INFERIDO]` No bks não existe tabela de estorno à parte. O estorno é transação própria, com
`ReversalOf` apontando a original, e o log nunca apaga linha. Por isso a regra vira um índice único
parcial no PostgreSQL, sobre o vínculo com a original, filtrando o estorno cancelado. O DDL é da F1.

> [!uncertain] **O que acontece com a marca na original quando o estorno é cancelado.** O CONTEXT v6
> não diz em que action da transação de estorno a `spx_reverse_transaction` marca a original
> (`reversed_at`, `reversal_transaction_id`).
> - **Se marca no `Confirm` do estorno:** cancelar um estorno pendente não toca a original. Como
>   "estorno confirmado não se cancela" (item 5), `Reversed` segue terminal e nada contradiz o ciclo
>   de vida.
> - **Se marca no `Execute` do estorno:** o `Cancel` do estorno precisa limpar a marca. A original
>   voltaria de `Reversed` a `Confirmed`, transição que o ciclo de vida não tem.
>
> A primeira leitura preserva o ciclo de vida. A decisão é do autor, no `/bks:canonize`.

`[AUTOR]` **Fechada em 2026-10-07: a marca entra no `Confirm` do estorno.** Cancelar um estorno
pendente não toca a original, e `Reversed` segue terminal. O autor observou que a regra do estorno é
de quem escreve a `spt` de estorno. `[INFERIDO]` O motor fixa só o contrato da rotina dele, a
`spx_reverse_transaction`, porque a projeção de `Reversed`, a recuperação e a recusa de "cancelar a
estornada" leem essa marca.

**7. A `[20]` obrigatória para toda transação.** `[AUTOR]` Mantém o bks (R30). O NQ dispensa a `[20]`
para executor que não grava e recusa a composição de quem grava sem ela (ADR-057 e 060 NQ). O bks não
segue: o motor é para transação que grava, e a consulta pura não paga uma exceção no contrato. Nada
muda.

**8. A recusa de decisão cita o `transaction_id`.** `[AUTOR]` Sim. Quando o `Confirm` ou o `Cancel`
não acha a pendente, a mensagem nomeia a transação ("não há transação {transaction_id} pendente a
decidir"), como o `60301` do NQ passou a nomear o NSU. Só muda o texto; código e tipo não mudam.

### O que fica de fora

`[AUTOR]`
- **Banco e domínio do NQ:** ADR-054, ADR-056, a tesouraria do ADR-058, ADR-061 e os itens B-01 e
  B-03 do ADR-062.
- **Segurança e distribuição do NQ:** ADR-063 a 065 (Conjur, JWKS e licença ficaram fora pelo
  ADR-017) e ADR-059 (o bks não tem allowlist de idioma).
- **ADR-055 NQ (repositório próprio por SDK, por `git subtree split`).** Não é decisão do motor.
  `[INFERIDO]` Fica como referência para a pergunta 1 da fase final, o registro de publicação.

### O que fica para o `/bks:canonize`

1. Consolidar os itens 1, 2, 4, 5, 6 e 8 no CONTEXT v7, com o ADR de cada um.
2. ~~Fechar a incerteza do item 6~~ — fechada em 2026-10-07: a marca entra no `Confirm` do
   estorno; consolidar no contrato da `spx_reverse_transaction`.
3. Trocar as citações desta nota pelos ADR-019 a 022, pendência das v5 e v6.

## Estado em 2026-10-08

### A quinta colheita

`[PESQUISA]` Desde o `1dd0865`, o NQuantic fechou o **ADR-069** e o **ADR-070** (07 e 08/10). Nenhum
arquivo da biblioteca (`src/NQuantic.SDK`) mudou. Os commits `977df9f` e `79a71bf` mexem só na
demonstração (`DebugNqSdkAPI`), nos testes e na documentação. Eles mostram como o consumidor liga ao
executor uma porta da própria aplicação (antifraude, registro de incidente) que roda dentro da
transação do motor.

`[AUTOR]` O motor não mudou, mas a demonstração expõe duas lacunas de contrato do bks. Elas entram
aqui para o `/bks:canonize`.

### Contradições declaradas com o que já está fechado

Regra 3 da pasta. Nenhum item revoga decisão fechada; os dois preenchem lacunas.

| Fechado hoje | O que esta seção acrescenta | Natureza |
|---|---|---|
| RN16 do PRD .NET: `AddTransaction<TIn, TEnvelope, TOut>(code, …)`, sem dizer o que é o `…` | como o mapeador, o executor e os steps recebem as dependências da aplicação | lacuna de contrato público |
| ADR-023 item 2: exceção de mapeador, decisor ou step vira falha tipada `Infrastructure` | o que acontece quando a extensão do `Confirm` ou do `Cancel` lança **depois** de a ação do motor ter rodado | lacuna |

### O que entra, item por item

**1. O executor e os steps recebem as dependências da aplicação.** `[PESQUISA]` No NQ, o
`AddNqTransaction` recebe **instâncias** prontas. Como a transação é registrada antes de o provider
existir, a demonstração passa ao executor fábricas que fecham sobre um `provider!` ainda nulo, o
mesmo remendo do `NqIdempotencyStep.Deferred`:

```csharp
new DebitExecutor(
    () => provider!.GetRequiredService<IAntifraudClient>(),
    () => provider!.GetRequiredService<IIncidentRegistry>())
```

`[INFERIDO]` O bks não deve herdar o remendo. Recomendação: o `AddTransaction` resolve o mapeador, o
executor e os steps **pelo contêiner**, por tipo (`AddTransaction<…, TMapper, TExecutor>`) ou por
fábrica `Func<IServiceProvider, T>`. A porta da aplicação entra pelo construtor e o tempo de vida
segue o do contêiner. No Go não há lacuna: a montagem é manual no `main`, e a dependência entra
direto no construtor do handler. A paridade é de comportamento, não de forma.

> [!uncertain]
> Tempo de vida: o executor resolvido por requisição (`Scoped`) permite porta com estado de
> requisição, mas o registro por código hoje supõe um handler por código. Decidir se o motor resolve
> a cada execução ou uma vez na subida.

Como mexe na assinatura pública do registro, precisa de ADR antes da F1 .NET.

**2. Extensão do `Confirm` e do `Cancel` no executor-template.** `[PESQUISA]` O ADR-070 NQ mostra o
consumidor acrescentando efeito **depois** de `envelope.CancelAsync`, por uma porta que não lança, de
modo que o efeito não altera a compensação. O NQ resolve isso por disciplina da porta, não por
contrato do motor.

`[INFERIDO]` No bks, o ADR-023 transforma a exceção em falha `Infrastructure`. Se a extensão lança
depois de o `Confirm` ter confirmado, o cliente recebe falha de uma transação que ficou confirmada.
Se lança depois do `Cancel`, recebe falha de uma compensação que ocorreu. Opções:

- **a)** o template separa a ação do motor do efeito acrescentado (`OnConfirmedAsync`,
  `OnCancelledAsync`). O motor captura a exceção do efeito, registra no span e devolve o resultado da
  ação, não a falha;
- **b)** fica como hoje (falha tipada) e o guia do consumidor exige porta que não lança, como no NQ.

> [!uncertain]
> Recomendação inicial: **a)**, porque o resultado público deve refletir o estado da transação. Falta
> confirmar com o autor.

### O que já está coberto

`[INFERIDO]` Sem ação no contrato:

- **As três validações** — contrato no motor, entrada na `[10]`, negócio na regra — cabem na tabela
  de etapas do CONTEXT, que ainda admite regra na `[30]` e na `spt`. Vale um parágrafo no guia do
  consumidor.
- **Integração sem resposta vira recusa de negócio** (`60701` NQ). É escolha do consumidor; o motor
  não sabe que a integração existe.
- **Dado pessoal vindo do `Validate` fica fora do envelope e do log.** Isso já é coerente com o ADR-020
  (o motor não escreve log). Remover o campo da resposta do Evaluate é tarefa do consumidor.

### O que fica de fora

`[AUTOR]`
- **ADR-069 NQ** (saldo de autorização no produto 1): domínio bancário.
- **Os códigos `60700-60899` do NQ**: famílias da demonstração, não do motor.

### O que fica para o `/bks:canonize`

1. Fechar os itens 1 e 2 com o autor e registrar o ADR de cada um.
2. Consolidar no CONTEXT (v9), junto com a citação do ADR-027 que já estava pendente.
3. Próxima colheita por diferença a partir do ADR-070 NQ e do commit `940b5a5`.
