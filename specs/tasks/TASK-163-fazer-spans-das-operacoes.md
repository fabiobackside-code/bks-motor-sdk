---
relacionada: [ADR-020, ADR-022, ADR-039, ADR-048]
---
# Task — TASK-163: Fazer os spans das operações, da leitura do log, das etapas e do estorno automático

**Feature:** telemetria, `specs/features/FEAT-telemetria.md`
**Test Spec:** `specs/tests/TEST-telemetria.md`
**Índice:** `specs/tasks/INDEX-telemetria.md`
**Projeto:** bks-motor-sdk
**Tipo:** Implementação
**Padrão:** `[TXC]`, o contexto da transação
**Método semântico alvo:** Build — telemetria
**Agente:** desenvolvedor
**Dependências:** TASK-162
**Status:** Concluída em 2026-12-14

---

## Contexto

Regras 8, 9 e 11 a 16.

## Instrução

- `BksDiagnostics`: os oito nomes de span de operação, `bks.transaction.read`, `Step10SpanName`, `Step50SpanName`, `bks.transaction.id`, `bks.postprocessing.critical` e o evento `bks.reversal.automatic`.
- `TransactionTelemetry.StartOperation(nome, código, canal)` no lugar do `StartExecute`; cada núcleo de execução passa o nome da sua operação.
- O span da leitura do log no ponto em que a recuperação chama a porta interna de leitura.
- `InputValidation` e `PostProcessing` usam as constantes públicas; o `step.50` leva a criticidade.
- O desfazer do estorno automático acrescenta o evento ao span da operação, com o desfecho.
- Lista aprovada em `PublicApi/` atualizada.

## Arquivos a criar ou modificar

- app/dotnet/src/Bks.Engine/Diagnostics/BksDiagnostics.cs — modificar
- app/dotnet/src/Bks.Engine/Internal/Pipeline/TransactionTelemetry.cs — modificar
- app/dotnet/src/Bks.Engine/Internal/Pipeline/CompleteExecution.cs, DecisionExecution.cs, RecoveryExecution.cs, ReversalCheck.cs, InputValidation.cs, PostProcessing.cs — modificar
- app/dotnet/tests/Bks.Engine.Tests/PublicApi/ — modificar a lista aprovada

## Critério de aceite

Os testes da TASK-162 passam; os demais seguem verdes.

## Definição de pronto

- [x] Código criado/modificado conforme instrução
- [x] Critério de aceite verificado
- [x] Cenários da especificação de teste correspondentes: 6, 8, 9 e 10, e as bordas `B2` e `B4`
- [x] Os testes que já existiam seguem verdes, exceto o vermelho previsto e os reescritos pela regra 27
- [x] Nenhum pacote NuGet além dos dois aprovados para a TASK-161
- [x] Comentários seguem a convenção: contrato e guarda no código; decisão no `ARCHITECTURE.md`
- [x] Task marcada como Concluída neste arquivo, com build e testes

## Resultado

- `BksDiagnostics`: os sete nomes de span de operação que faltavam, `bks.transaction.read`, `Step10SpanName`, `Step50SpanName`, `bks.transaction.id`, `bks.postprocessing.critical` e `bks.reversal.automatic`.
- `TransactionTelemetry.StartOperation` no lugar do `StartExecute`; o nome sai do modo, e a recuperação passa `recover` ou `close`. O `Report` marca o número sequencial único (NSU) quando o resultado o tem.
- `TracedLogReader` envolve a porta de leitura do log nos três pontos de montagem da sessão.
- `step.50` com a criticidade; o desfazer do pós crítico acrescenta o evento com `Success` ou `Failure`.
- Build: 0 avisos, 0 erros. Suíte: 1026 testes, 0 falhas.
