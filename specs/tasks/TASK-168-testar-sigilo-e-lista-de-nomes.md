---
relacionada: [ADR-020, ADR-022, ADR-039, ADR-048]
---
# Task — TASK-168: Testar o sigilo dos spans e a lista de nomes

**Feature:** telemetria, `specs/features/FEAT-telemetria.md`
**Test Spec:** `specs/tests/TEST-telemetria.md`
**Índice:** `specs/tasks/INDEX-telemetria.md`
**Projeto:** bks-motor-sdk
**Tipo:** Teste
**Padrão:** `[TXC]`, o contexto da transação
**Método semântico alvo:** Verify — guarda
**Agente:** testador
**Dependências:** TASK-167
**Status:** Concluída em 2026-12-14

---

## Contexto

Nada sensível além da chave entra em span, e a lista de nomes é conferida por teste. Regras 23 a 26.

## Instrução

- Cenário 11: os marcadores no payload, na saída, na mensagem da `spt`, na exceção e na senha do exemplo não aparecem em nenhum atributo nem evento; a chave aparece crua no span da chave.
- Cenário 18: um detector lê a seção de telemetria do `app/dotnet/ARCHITECTURE.md` e a compara com as constantes públicas de `BksDiagnostics` nos dois sentidos. Outro recusa literal de nome de telemetria fora de `BksDiagnostics`, com o prefixo `CALL ` como exceção nomeada.
- O inventário de guardas ganha as duas guardas novas.

## Arquivos a criar ou modificar

- app/dotnet/tests/Bks.Engine.Tests/Diagnostics/SpanSecrecyTests.cs — criar
- app/dotnet/tests/Bks.Engine.Tests/Architecture/TelemetryNamesDetector.cs e TelemetryNamesTests.cs — criar
- app/dotnet/tests/Bks.Engine.Tests/Architecture/GuardInventoryTests.cs — modificar

## Critério de aceite

O teste da lista falha porque a seção de telemetria do ARCHITECTURE ainda não existe; o de sigilo passa ou acusa o vazamento; os demais seguem verdes.

## Definição de pronto

- [x] Código criado/modificado conforme instrução
- [x] Critério de aceite verificado
- [x] Cenários da especificação de teste correspondentes: 11 e 18
- [x] Os testes que já existiam seguem verdes, exceto o vermelho previsto e os reescritos pela regra 27
- [x] Nenhum pacote NuGet além dos dois aprovados para a TASK-161
- [x] Comentários seguem a convenção: contrato e guarda no código; decisão no `ARCHITECTURE.md`
- [x] Task marcada como Concluída neste arquivo, com build e testes

## Resultado

- `Diagnostics/SpanSecrecyTests.cs` criado: a nota roda o sucesso com saída marcada, a recusa com mensagem marcada e a exceção com mensagem marcada, com a entrada marcada. Nenhum marcador aparece em atributo, evento, nome ou status de span, nem em atributo de métrica, e a chave aparece crua no `bks.idempotency.check` (cenário 11). Passou já na primeira rodada: não houve vazamento a corrigir na fonte.
- A senha do exemplo segue coberta pelo `SampleApiSqlTests`, que já recusa a senha em todo span.
- `Architecture/TelemetryNamesDetector.cs` e `TelemetryNamesTests.cs` criados: a lista do ARCHITECTURE contra as constantes públicas de `BksDiagnostics` nos dois sentidos, e o texto solto igual a nome da lista recusado no motor fora de `BksDiagnostics`, com o prefixo `CALL ` como exceção (cenário 18).
- `GuardInventoryTests`: o inventário passa a treze detectores.
- Vermelho pelo motivo certo: o ARCHITECTURE ainda não tem a seção da lista.
