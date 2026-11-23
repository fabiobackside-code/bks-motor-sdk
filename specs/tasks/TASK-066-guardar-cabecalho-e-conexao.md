---
relacionada: [ADR-047, ADR-048, ADR-053]
---
# Task — TASK-066: Guardar o cabeçalho e a conexão na sessão

**Feature:** marco `F1` — executor, caminho feliz e compensação (4a)
**Test Spec:** `specs/tests/TEST-transacao-executor.md`
**Projeto:** bks-motor-sdk
**Tipo:** Implementação
**Padrão:** `[TXC]`, o contexto da transação
**Método semântico alvo:** Hydrate — a origem do contexto da transação
**Agente:** implementador
**Dependências:** nenhuma
**Status:** Concluída em 2026-11-23, na segunda tentativa do LOOP-4: `0 Aviso(s)`, `total: 336 · falhou: 0 ·
ignorados: 0`. A conexão vem da porta interna `IDatabaseConnector`, que devolve um `IDatabaseConnection`
opaco, sem tipo de driver fora do adaptador. O `Bks.Engine.csproj` ganhou `InternalsVisibleTo` para
`Bks.Engine.Tests`

---

## Contexto

O contexto da transação leva o `DeviceId` do cabeçalho, e hoje a sessão não o guarda.
A FEAT (especificação de feature) pede também uma conexão por sessão, aberta na primeira `spt` e
devolvida ao pool no descarte, e uma marca de chamada em curso para recusar o uso concorrente. São as
regras 10, 24 e 52 e o item de trabalho interno da seção "Trabalho fora do motor".

## Instrução

Em `Internal/Session/`:

- a sessão guarda o `BksRequestHeader` com que foi aberta;
- a sessão tem um portador de conexão: abre na primeira vez que alguém a pede, e o `DisposeAsync` a fecha
  antes de descartar o escopo. A string de conexão continua vindo da porta de segredo, já guardada na
  abertura;
- a sessão tem uma marca de chamada em curso, tomada e solta de forma atômica, que o pipeline usa na
  TASK-068.

A abertura continua sem I/O, e a cascata da abertura não muda. Nada aqui é público.

## Arquivos a criar ou modificar

- `app/dotnet/src/Bks.Engine/Internal/Session/BksSession.cs` — modificar
- `app/dotnet/src/Bks.Engine/Internal/Session/SessionOpening.cs` — modificar, se o cabeçalho vier dela
- `app/dotnet/tests/Bks.Engine.Tests/Sessions/SessionStateTests.cs` — criar: o cabeçalho guardado, a
  conexão que só abre quando pedida e a marca que não se toma duas vezes
- `app/dotnet/ARCHITECTURE.md` — modificar: o que a sessão guarda e por quê

## Critério de aceite

Os testes novos passam. A sessão aberta sem nenhuma `spt` não abre conexão. Os testes de abertura e de
escopo da FEAT de composição e sessão seguem verdes.

## Definição de pronto

- [x] Código criado/modificado conforme instrução
- [x] Critério de aceite verificado (manualmente ou por teste)
- [x] Sem regressões nos testes existentes
- [x] ARCHITECTURE.md atualizado com o que esta task produziu
- [x] Comentários seguem a convenção: contrato e guarda no código; decisão no `ARCHITECTURE.md`
- [x] `writing_guard` sem achado no `ARCHITECTURE.md`
- [x] Task marcada como Concluída neste arquivo
