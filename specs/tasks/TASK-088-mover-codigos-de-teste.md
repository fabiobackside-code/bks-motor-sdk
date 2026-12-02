---
relacionada: [ADR-054]
---
# Task — TASK-088: Mover os códigos de teste para `629xx`

**Feature:** emenda da 4a — correções antes da 4b
**Test Spec:** `specs/tests/TEST-transacao-executor.md`
**Índice:** `specs/tasks/INDEX-correcoes-4a.md`
**Projeto:** bks-motor-sdk
**Tipo:** Setup
**Padrão:** `[TXC]`, o contexto da transação
**Método semântico alvo:** n/a
**Agente:** implementador
**Dependências:** nenhuma
**Status:** Concluída em 2026-12-01, na primeira tentativa do LOOP-4. Os códigos `622xx` de teste
passaram a `629xx` em nove arquivos: `bks_test.sql` e oito da suíte; nenhum era código da API de exemplo.
O `TestCodeRangeTests` cobre o cenário 94. Build com `0 Aviso(s) · 0 Erro(s)`; testes com
`total: 459 · falhou: 0 · ignorados: 0`.
Na TASK-101, a guarda passou a isentar os arquivos `SampleApi*`, que testam a API de exemplo e usam os
códigos `622xx` dela.

---

## Contexto

Os códigos de recusa das `spt` de teste usam a faixa `622xx`, a mesma da academia na API de exemplo: `62201`, `62202` e `62203` colidem. Os testes da emenda e da 4b à 4d usam o `bks_test`, e o conflito cresceria. Regra 115 da especificação de feature (FEAT).

## Instrução

- Trocar `622xx` por `629xx` em `bks_test.sql`, mantendo unidade e dezena: `62201` passa a `62901`, e assim por diante.
- Trocar os mesmos códigos na suíte: `EndToEndTestKit`, `CompensationTests`, `HappyPathTests`, `RuleParityTests`, `CatalogSwitchTests`, `TestProcedureSmokeTests`, `ExecutionTelemetryTests`, `SampleNoteTests` e os demais que a busca achar.
- Escrever o cenário 94 como teste de inspeção: nenhum código de 62200 a 62299 em `bks_test.sql` nem em `tests/Bks.Engine.Tests/`, fora das referências à API de exemplo.

## Arquivos a criar ou modificar

- app/dotnet/tests/Bks.Engine.Tests/Sql/Scripts/bks_test.sql — modificar
- os arquivos da suíte que citam `622xx` como código de teste — modificar
- app/dotnet/tests/Bks.Engine.Tests/Sql/TestCodeRangeTests.cs — criar

## Critério de aceite

O cenário 94 passa, e a suíte inteira segue verde: a troca não muda comportamento.

## Definição de pronto

- [x] Código criado/modificado conforme instrução
- [x] Critério de aceite verificado (manualmente ou por teste)
- [x] Cenários do `TEST-transacao-executor.md` correspondentes: 94
- [x] Os testes que já existiam seguem verdes
- [x] Nenhum pacote NuGet novo
- [x] Comentários seguem a convenção: contrato e guarda no código; decisão no `ARCHITECTURE.md`
- [x] Task marcada como Concluída neste arquivo, com build e testes
