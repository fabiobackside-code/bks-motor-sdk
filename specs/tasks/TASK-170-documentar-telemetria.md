---
relacionada: [ADR-020, ADR-022, ADR-039, ADR-048]
---
# Task — TASK-170: Documentar a telemetria

**Feature:** telemetria, `specs/features/FEAT-telemetria.md`
**Test Spec:** `specs/tests/TEST-telemetria.md`
**Índice:** `specs/tasks/INDEX-telemetria.md`
**Projeto:** bks-motor-sdk
**Tipo:** Documentação
**Padrão:** `[TXC]`, o contexto da transação
**Método semântico alvo:** Document — telemetria
**Agente:** documentador
**Dependências:** TASK-169
**Status:** Concluída em 2026-12-14

---

## Contexto

README, ARCHITECTURE, vocabulário e pacotes descrevem a telemetria entregue. Regra 24 e `CA-20`.

## Instrução

- README do motor: a composição com `AddBksEngineTelemetry`, as variáveis `OTEL_*`, o que o motor mede e o conselho de não compor por fora. Traz também o aviso: a chave vai crua ao trace, e o acesso ao backend de traces é controle de segurança.
- ARCHITECTURE: a tabela de spans por operação, a convenção de banco, as seis métricas e a fronteira entre API e SDK.
- `VOCABULARIO.md` e `PACOTES.md` conferidos contra o código.
- Guarda de escrita sem achado nos arquivos tocados.

## Arquivos a criar ou modificar

- app/dotnet/README.md — modificar
- app/dotnet/ARCHITECTURE.md — modificar
- docs/canonical/VOCABULARIO.md, PACOTES.md — conferir

## Critério de aceite

A inspeção do cenário 20 passa, e a guarda de escrita não acha nada; a suíte segue verde.

## Definição de pronto

- [x] Código criado/modificado conforme instrução
- [x] Critério de aceite verificado
- [x] Cenários da especificação de teste correspondentes: 20, na inspeção
- [x] Os testes que já existiam seguem verdes, exceto o vermelho previsto e os reescritos pela regra 27
- [x] Nenhum pacote NuGet além dos dois aprovados para a TASK-161
- [x] Comentários seguem a convenção: contrato e guarda no código; decisão no `ARCHITECTURE.md`
- [x] Task marcada como Concluída neste arquivo, com build e testes

## Resultado

- `app/dotnet/README.md`: "O que o motor emite" reescrita, com a tabela das oito operações, o span `CALL {spt}` e os seis instrumentos. Traz também o que fica fora e o aviso de que a chave vai crua ao trace e de que o acesso ao backend de traces é controle de segurança. A composição com `AddBksEngineTelemetry` e as variáveis `OTEL_*` já estava na TASK-161. A lista das guardas passou a treze.
- `app/dotnet/ARCHITECTURE.md`: a seção 3 ganhou a guarda da lista de nomes e passou a treze guardas; a seção 9 já trazia os spans, a convenção de banco, as métricas e a fronteira de composição desde a TASK-169.
- `docs/canonical/VOCABULARIO.md`: a linha de `BksDiagnostics` nomeia também eventos e instrumentos. `PACOTES.md` conferido: os dois pacotes na 1.19.1, o exportador confinado a `Hosting/`.
- Guarda de escrita: 0 achados no README e no ARCHITECTURE.
- Build: 0 avisos, 0 erros. Suíte: 1062 testes, 0 falhas.
