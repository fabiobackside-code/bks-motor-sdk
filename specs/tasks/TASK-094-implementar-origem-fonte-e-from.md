---
relacionada: [ADR-038, ADR-055, ADR-056, ADR-058]
---
# Task — TASK-094: Implementar a origem, a fonte da `spt` e o `From<T>`

**Feature:** emenda da 4a — correções antes da 4b
**Test Spec:** `specs/tests/TEST-transacao-executor.md`
**Índice:** `specs/tasks/INDEX-correcoes-4a.md`
**Projeto:** bks-motor-sdk
**Tipo:** Implementação
**Padrão:** `[TXC]`, o contexto da transação
**Método semântico alvo:** Apply — `BksError` e `BksActionMessage`
**Agente:** implementador
**Dependências:** TASK-093 e TASK-092
**Status:** Concluída em 2026-12-01, na primeira tentativa do LOOP-4. `BksErrorOrigin.Application = 5`; a
fábrica `internal` `BksError.Declared` recebe a fonte da `spt`, e o `Source` ganhou `private init` para ela.
`From<T>` com `notnull` substitui o `From(object)`, e o `ToConfirmMessage` padrão usa o `internal` `Of`. Os
dublês de consumidor e o `StudentExecutor` passaram a `Application`. As chamadas de `samples/` e `tests/`
compilam sem mudança, pela inferência do `T`. README, ARCHITECTURE e `VOCABULARIO.md` atualizados. Build
com `0 Aviso(s) · 0 Erro(s)`; testes com `total: 565 · falhou: 0 · ignorados: 0`.

---

## Contexto

Regras 87 a 89 e 105 da especificação de feature (FEAT). A fábrica da fonte, e não uma sobrecarga do construtor, é a forma aprovada. O padrão de `ToConfirmMessage` usa uma fábrica `internal` não genérica para não quebrar o build com o `CS8714`.

## Instrução

- Acrescentar `Application = 5` ao `BksErrorOrigin`, com documentação XML.
- Acrescentar `Source` ao `DeclaredError` do `SptReply` e criar a fábrica `internal` nomeada do `BksError` que recebe a fonte pronta; sem `source`, nulo, vazio ou só espaços, a fonte é a do tradutor.
- Trocar `From(object)` por `From<T>(T body) where T : notnull`, com as mesmas recusas, e criar a fábrica `internal` não genérica que o `ToConfirmMessage` padrão usa. Ajustar as chamadas de `src/`, `samples/` e `tests/`.
- Passar a `Application` os dublês de consumidor da suíte: `EndToEndTestKit`, `CatalogSwitchTests`, o autorizador do `PipelineTestKit` e `TestAdapters`.
- Atualizar a lista aprovada (`Application`, `From<T>` no lugar de `From(System.Object)`) e o `VOCABULARIO.md`.

## Arquivos a criar ou modificar

- app/dotnet/src/Bks.Engine/Sessions/Results/BksErrorOrigin.cs e BksError.cs — modificar
- app/dotnet/src/Bks.Engine/Internal/Pipeline/SptReply.cs — modificar
- app/dotnet/src/Bks.Engine/Sessions/Transactions/BksActionMessage.cs e BksTransactionEnvelope.cs — modificar
- as chamadas a `BksActionMessage.From` em src, samples e tests — modificar
- app/dotnet/tests/Bks.Engine.Tests/PublicApi/Bks.Engine.publicapi.txt e docs/canonical/VOCABULARIO.md — modificar

## Critério de aceite

Os cenários 70 (sem o exemplo, que é da TASK-102), 71, 72, 73 e a parte de superfície do 88 passam, com as bordas `E24` a `E26`. O build segue sem aviso. A suíte segue verde.

## Definição de pronto

- [x] Código criado/modificado conforme instrução
- [x] Critério de aceite verificado (manualmente ou por teste)
- [x] Cenários do `TEST-transacao-executor.md` correspondentes: 70 (na suíte), 71, 72, 73 e a parte de superfície do 88; bordas `E24`, `E25` e `E26`
- [x] Os testes que já existiam seguem verdes
- [x] Nenhum pacote NuGet novo
- [x] Comentários seguem a convenção: contrato e guarda no código; decisão no `ARCHITECTURE.md`
- [x] Task marcada como Concluída neste arquivo, com build e testes
