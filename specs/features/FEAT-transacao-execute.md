# FEAT-transacao-execute

**Bounded Context:** Motor transacional — núcleo de execução
**Status:** Rascunho
**Projeto:** bks-motor-sdk
**Fase do PRD:** F1 (recorte vertical mínimo)
**Baseado em:** `docs/canonical/PRD-bks-motor-sdk.md` (v1), `docs/canonical/CONTEXT.md` (v2)
**Criado:** 2026-09-09

---

## Objetivo

Entregar a menor fatia vertical que executa uma transação real de ponta a ponta: o consumidor abre
uma sessão, monta a transação e chama a `spt` com `Execute | Register`; a procedure abre
`BEGIN TRAN`, persiste, grava journal e log de negócio, gera o NSU e commita; o motor devolve
`BksResult<T>` com o envelope preenchido.

Fecha a questão Q2 do PRD — o template de `spt` normativo passa a existir como arquivo.

Cobre os requisitos R1, R2, R3, R4, R7, R8, R9, R12, R14 (parcial), R18 (parcial), R21, R22, R23,
R24, R25, R29, R30, R31, R32 (parcial), R37 e R40 (parcial) do PRD.

## Regras de negócio

O motor não tem regra de negócio própria — ele padroniza o fluxo de quem tem. As regras abaixo são
do **contrato do motor**, não de um domínio.

1. `BksEngineOptions` tem exatamente cinco campos: `ConnectionString`, `TenantId`, `SessionScope`, `ExecutionTimeout` (default 5 min), `UserId?`. Nenhum campo a mais. [PRD R1]
2. `SessionScope = Singleton` exige `UserId` vindo de `IConfiguration`. A recusa acontece no
   startup, nunca em runtime. [PRD R3]
3. Abrir a sessão não dispara I/O próprio. [PRD R4]
4. Toda transação carrega `IdempotencyKey` obrigatória; ausente, o motor gera um `Guid` como
   fallback. A chave vive na transação, não na sessão. [PRD R6]
5. A chamada à `spt` obedece à assinatura única: 15 parâmetros de entrada, `@pPayload` e 4 de saída.
   Nesta FEAT, só a forma SQL Server (`OUTPUT`). [PRD R8]
6. O payload de negócio trafega como JSON único em `@pPayload`. Sem parâmetro próprio por negócio.
   [PRD R9]
7. `Execute` é transicionadora e vai **sempre** acompanhada de `Register`. `Execute` sozinho é
   combinação inválida e é recusado com erro da faixa `Contract`. [PRD R13]
8. Dentro da `spt`, `Register` roda **antes** do `Execute`. O NSU é gerado dentro da transação,
   dentro de `spxLogTransaction`, e só quando a action é `Execute`. [PRD R22]
9. Cada action é testada por bitmask em bloco independente
   (`IF @pAction & @cExecute = @cExecute BEGIN ... END`). A ausência de um bloco não produz erro —
   action ausente é no-op. [PRD R23]
10. A auditoria entra no mesmo `BEGIN TRAN` do negócio. Se a `spt` sai por `ROLLBACK`, a auditoria
    vai junto — nada commitou, e isso está correto. [PRD R24]
11. `@pNsu` vai `0` na entrada do `Execute` e volta preenchido. Só o motor o escreve, e só no
    retorno do `Execute`. [PRD R29]
12. O escopo transacional é todo da `spt`: ela abre `BEGIN TRAN`, persiste, grava log e auditoria, e
    sai por `COMMIT` ou `ROLLBACK`. O motor não controla transação de banco. [PRD R37]
13. Erro de negócio não vira exceção: o motor devolve `BksResult<T>` com `BksError` tipado. [PRD R31]

## Entidades e Value Objects

Nenhuma entidade de domínio de negócio — o motor não tem `Account`, `Ledger` nem `Entry`.
[PRD §4 Fora]

**Tipos públicos do Core** (todos com prefixo `Bks`, `record` quando imutáveis):

| Tipo | Forma | Papel |
|---|---|---|
| `BksEngineOptions` | `sealed record` | configuração estática, 5 campos |
| `BksSession` | `sealed record` | identidade por requisição: `UserId`, `DeviceId`, `ApproverId?`, `Channel?`, `CorrelationId` |
| `BksSessionScope` | `enum` | `Scoped` (default), `Singleton` |
| `BksTransaction` | `sealed record` | a transação corrente: `CorrelationId`, `TenantId`, `IdempotencyKey`, `TransactionCode`, `Payload` |
| `BksAction` | `[Flags] enum` | `Validate=1`, `Execute=2`, `Confirm=4`, `Cancel=8`, `Register=16` |
| `BksStatus` | `enum` | `Pending`, `Executing`, `Executed`, `Confirmed`, `Reversed`, `Cancelled`, `ExecutionUnknown`, `CompensationFailed` |
| `BksResult<T>` | `sealed record` | Result Pattern: sucesso, `BksError?`, `IsReplay` |
| `BksError` | `record (BksErrorType, int, string, string)` | `Type`, `Code`, `Message`, `Source` |
| `BksErrorType` | `enum` | `Contract`, `Infrastructure`, `Business` |

**Objetos de banco desta FEAT:**

| Objeto | Papel |
|---|---|
| `bks_transaction` | linha da transação: `CorrelationId` PK, índice único `(TenantId, IdempotencyKey)` |
| `spxLogTransaction` | grava o log de negócio, gera o NSU no `Execute`, alimenta a idempotência |
| template de `spt` | arquivo normativo com a assinatura única e a estrutura de blocos por bitmask |

## Operações (use cases) e Pipeline

**Pipeline: Minimal** — só a etapa obrigatória `[40] Processing`. As etapas `[10]`, `[20]`, `[30]` e
`[50]` ficam para FEATs seguintes. [PRD §9 F1, F2, F4]

```
Adapter do consumidor
  | abre BksSession, monta BksTransaction com IdempotencyKey e TenantId
  v
IBksEngine.ExecuteAsync(transaction, BksAction.Execute | BksAction.Register)
  v
[40] Processing
  |-- valida a combinação de action        (erro Contract se inválida)
  |-- serializa os 15 parâmetros + @pPayload
  +-- IBksProcedureExecutor.ExecuteAsync   (adapter SQL Server, Dapper)
        v
      spt do negócio
        BEGIN TRAN
          [Register] spxLogTransaction  -> gera NSU
          [Execute]  persiste + auditoria
        COMMIT  (ou ROLLBACK, e devolve erro)
  v
BksResult<T> com envelope { success, nsu, data } ou { success:false, error }
```

**Operação única desta FEAT:** `ExecuteAsync(BksTransaction, BksAction)` para a combinação
`Execute | Register`.

## Integrações

Sem TCP, sem fila, sem SEDA. A única integração é o **banco relacional por stored procedure**.

| Integração | Forma | Porta |
|---|---|---|
| SQL Server | Dapper, procedure-only, assinatura de 15+1+4 | `IBksProcedureExecutor` |

O Core declara a porta e não referencia Dapper nem driver. O adapter `Bks.Engine.SqlServer` a
implementa. [PRD R7, NF2]

## Fora de escopo

| O que | Onde entra |
|---|---|
| Etapa `[20]` Idempotency, `bks_idempotency`, `IsReplay` | PRD F2 |
| Actions `Confirm` e `Cancel`; two-phase completo | PRD F3 |
| `bks_transaction_step`, `ExecutePayload`, herança de `data` entre actions | PRD F2, F3 |
| `GetStateAsync`, `RecoverAsync`, `BksTransactionState`, `AllowedActions` | PRD F3 |
| Estorno, `ReversalOf`, `@pExpectedStatus`, `ExecutionUnknown` por timeout | PRD F3 |
| Etapas `[10]`, `[30]`, `[50]`; `ActivitySource` e spans | PRD F4 |
| `Bks.Engine.PostgreSql`, forma `INOUT`, scripts do dialeto | PRD F5 |
| `IBksReferenceDateProvider` e resolução de `ReferenceDate` | FEAT própria |
| Empacotamento NuGet, distribuição dos scripts, registro de publicação | PRD F6 (Q1, Q3, Q4) |

**Limite de verificação assumido nesta FEAT.** Os critérios de aceite abaixo são **unitários**, com
fake de `IBksProcedureExecutor`. Consequência aceita deliberadamente:

- que a `spt` **grave de fato** no banco, que o `COMMIT` aconteça e que o `ROLLBACK` desfaça a
  auditoria junto — **não é verificado aqui**
- que `spxLogTransaction` gere NSU sequencial **dentro** da transação — **não é verificado aqui**
- o template de `spt` é entregue como artefato, mas **nenhum teste o executa**

A verificação integrada (Testcontainers com SQL Server real) fica para uma FEAT própria. Até lá, os
requisitos R21, R22, R24 e R37 do PRD estão **implementados e revisados, não testados**.

## Critérios de aceite (verificáveis — viram goals do LOOP-4)

**Contrato e configuração**

- [x] `BksEngineOptions` expõe exatamente cinco propriedades públicas; um teste que conte os membros
      falha se um sexto for adicionado
- [x] `BksEngineOptions.ExecutionTimeout` tem default de 30 segundos
- [x] `BksEngineOptions.SessionScope` tem default `Scoped`
- [x] Registrar o motor com `SessionScope = Singleton` e `UserId` nulo lança no startup, com mensagem
      que nomeia `UserId`
- [x] Registrar com `SessionScope = Singleton` e `UserId` preenchido sobe sem erro
- [x] Abrir uma `BksSession` não invoca `IBksProcedureExecutor` — o fake registra zero chamadas

**Actions**

- [ ] `BksAction` tem os valores `Validate=1`, `Execute=2`, `Confirm=4`, `Cancel=8`, `Register=16`
- [ ] `Execute | Register` é aceita
- [ ] `Execute` sozinho é recusado com `BksError.Type = Contract` e código na faixa 40000-49999
- [ ] `Execute | Confirm` (duas transicionadoras) é recusado com `BksError.Type = Contract`
- [ ] A recusa acontece **antes** de qualquer chamada ao executor — o fake registra zero chamadas

**Chamada à procedure**

- [ ] Uma execução de `Execute | Register` chama `IBksProcedureExecutor` exatamente uma vez
- [ ] O fake recebe 15 parâmetros de entrada nomeados, mais `@pPayload`, mais 4 de saída — a
      contagem e os nomes são asseridos um a um
- [ ] `@pNsu` chega ao executor com valor `0` numa chamada de `Execute`
- [ ] O payload de negócio chega em `@pPayload` como JSON único; nenhum campo de negócio vira
      parâmetro próprio
- [ ] `CorrelationId`, `TenantId` e `IdempotencyKey` da transação aparecem nos parâmetros enviados

**Idempotência (só a chave, não a guarda)**

- [ ] Uma transação montada sem `IdempotencyKey` recebe um `Guid` gerado
- [ ] Uma transação montada com `IdempotencyKey` preserva o valor informado
- [ ] A chave está em `BksTransaction`, não em `BksSession` — verificado pela ausência da propriedade
      no tipo de sessão

**Resultado**

- [ ] Fake devolvendo `{ "success": true, "nsu": 1048576, "data": {...} }` produz `BksResult` com
      sucesso e `Nsu = 1048576`
- [ ] Fake devolvendo `{ "success": false, "error": {...} }` com código 60012 produz `BksResult` de
      falha com `BksError.Type = Business` e `Source` preenchido
- [ ] Erro de negócio **não** lança exceção — o teste falha se qualquer exceção escapar
- [ ] Um código na faixa 50000-59999 devolvido pelo fake vira `BksError.Type = Infrastructure`

**Arquitetura**

- [ ] Teste de arquitetura recusa qualquer referência a Dapper, driver de banco ou
      `Microsoft.AspNetCore.*` dentro de `Bks.Engine`
- [ ] Todo tipo público dos pacotes começa com `Bks`
- [ ] Os `.csproj` têm `<TargetFramework>net10.0</TargetFramework>`; a solution é `.slnx`
- [ ] O projeto de teste não referencia FluentAssertions

**Artefatos SQL**

- [ ] `bks_transaction` existe como script, com PK em `CorrelationId` e índice único em
      `(TenantId, IdempotencyKey)`, conforme o DDL do CONTEXT §Registro em duas camadas
- [ ] `spxLogTransaction` existe como script e gera NSU apenas no bloco de `Execute`
- [ ] O template de `spt` existe como arquivo, declara os 15 parâmetros de entrada + `@pPayload` +
      4 de saída, e organiza as actions em blocos independentes testados por bitmask
- [ ] O template documenta, em comentário de cabeçalho, o contrato de uso do `try`/`catch` com
      `Cancel` pela aplicação

**Documentação (DoD)**

- [ ] `README.md` atualizado com o que a FEAT produziu, incluindo o contrato de uso do `try`/`catch`
      com `Cancel`
- [ ] `ARCHITECTURE.md` atualizado com o dicionário dos tipos públicos criados
- [ ] Comentários seguem a convenção: contrato de 1 linha em membro público, guarda de até 2 linhas;
      decisão vive no `ARCHITECTURE.md`. Sem marca de severidade, sem bloco acima de 5 linhas

## Rastreabilidade

| Artefato | Referência |
|---|---|
| PRD | `docs/canonical/PRD-bks-motor-sdk.md` (v1) — R1-R9, R12-R14, R18, R21-R25, R29-R32, R37, R40 |
| CONTEXT | `docs/canonical/CONTEXT.md` (v2) — §Sessão e configuração, §Acesso a dados, §Pipeline, §Actions e ciclo de vida, §Registro em duas camadas, §Erros, §Escopo transacional |
| ADRs | ADR-001 (sessão), ADR-002 (procedure-only, contrato de spt), ADR-003 (pipeline, actions), ADR-004 (pacotes, envelope, erros), ADR-005 (escopo transacional) |
| Questão fechada | Q2 do PRD — o template de `spt` passa a existir |
