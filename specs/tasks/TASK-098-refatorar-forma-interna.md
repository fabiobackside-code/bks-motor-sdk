---
relacionada: [ADR-039, ADR-053]
---
# Task — TASK-098: Refatorar a forma interna

**Feature:** emenda da 4a — correções antes da 4b
**Test Spec:** `specs/tests/TEST-transacao-executor.md`
**Índice:** `specs/tasks/INDEX-correcoes-4a.md`
**Projeto:** bks-motor-sdk
**Tipo:** Implementação
**Padrão:** `[TXC]`, o contexto da transação
**Método semântico alvo:** n/a
**Agente:** implementador
**Dependências:** TASK-097
**Status:** Concluída em 2026-12-02, na primeira tentativa do LOOP-4, com a suíte verde antes e depois.
A `CatalogEntry` foi para `Internal/Domain/CatalogEntry.cs`, e o `ICatalogReader` a devolve.
`ActionMask.Compose(action, row)` e `SptReply.Translate<T>(action, row, outcome)` recebem a linha.
`ActionGateway.CompensateAsync` recebe o executor, o envelope, a falha e o token, e chama o `CancelAsync`
pela entrada `internal` `CancelThroughAsync` da base, porque ele é protegido. Os nomes passaram a
`ValidateAndRuleAsync`, `ConfirmOrKeepAsync`, `TranslateReplyAsync`, `AuthorizeAndReadCatalogAsync`,
`AddReportable` e `Report`. As opções de JSON são uma só, `EngineJson.Web`, em `Internal/Contract/`, com o
`DefaultJsonTypeInfoResolver` explícito, porque o batimento chama `GetTypeInfo`. O `ActionMaskTests` e o
`BksErrorCodesTests` passaram a montar a `CatalogEntry`, sem mudar asserção. O `ARCHITECTURE.md` ganhou a
`CatalogEntry` no domínio, a compensação sem função, a instância única de JSON e os nomes novos. Build com
`0 Aviso(s) · 0 Erro(s)`; testes com `total: 589 · falhou: 0 · ignorados: 0`, com o Docker no ar.

---

## Contexto

Regras 96 a 100 da especificação de feature (FEAT). Refatoração sob a suíte verde: começa com ela verde e termina com ela verde, sem mudar asserção dos testes que já existiam.

## Instrução

- Mover `CatalogEntry` de `Internal/Ports/` para `Internal/Domain/` e fazer `ICatalogReader` devolver o tipo de domínio.
- Trocar os `bool` de `ActionMask.Compose` e `SptReply.Translate` pela `CatalogEntry`.
- Reescrever `ActionGateway.CompensateAsync` em sequência, sem parâmetro `Func`, chamando o `CancelAsync` do executor sem closure.
- Renomear `RuledAsync`, `ConfirmedAsync`, `Replied`, `AuthorizedRowAsync`, `WithReportable` e `Reported` para nomes de verbo; os cinco primeiros pelos nomes da regra 98.
- Criar uma instância `internal static` de `JsonSerializerOptions` com `JsonSerializerDefaults.Web` e usá-la na mensagem, no tradutor e no batimento.
- Ajustar o caminho salto a salto do `ARCHITECTURE.md` se algum nome de método nele mudar.

## Arquivos a criar ou modificar

- app/dotnet/src/Bks.Engine/Internal/Ports/ICatalogReader.cs e Internal/Domain/ — modificar
- app/dotnet/src/Bks.Engine/Internal/Domain/ActionMask.cs, Internal/Pipeline/SptReply.cs, ActionGateway.cs, CompleteExecution.cs — modificar
- app/dotnet/src/Bks.Engine/Sessions/Transactions/BksTransactionalExecutor.cs e BksActionMessage.cs, Internal/Contract/ContractMatcher.cs — modificar

## Critério de aceite

Os cenários 81 a 85 passam, e os testes que já existiam seguem verdes sem mudança de asserção.

## Definição de pronto

- [x] Código criado/modificado conforme instrução
- [x] Critério de aceite verificado (manualmente ou por teste)
- [x] Cenários do `TEST-transacao-executor.md` correspondentes: 81, 82, 83, 84 e 85
- [x] Os testes que já existiam seguem verdes
- [x] Nenhum pacote NuGet novo
- [x] Comentários seguem a convenção: contrato e guarda no código; decisão no `ARCHITECTURE.md`
- [x] Task marcada como Concluída neste arquivo, com build e testes
