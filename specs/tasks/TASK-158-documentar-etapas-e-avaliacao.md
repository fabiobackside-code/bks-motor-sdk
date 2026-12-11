---
relacionada: [ADR-030, ADR-044]
---
# Task — TASK-158: Documentar as etapas, o estorno automático e a avaliação

**Feature:** validar, pós-processar e avaliar, `specs/features/FEAT-validacao-posprocessamento-avaliacao.md`
**Test Spec:** `specs/tests/TEST-validacao-posprocessamento-avaliacao.md`
**Índice:** `specs/tasks/INDEX-validacao-posprocessamento-avaliacao.md`
**Projeto:** bks-motor-sdk
**Tipo:** Documentação
**Padrão:** `[TXC]`, o contexto da transação
**Método semântico alvo:** Document — README e ARCHITECTURE
**Agente:** documentador
**Dependências:** TASK-157
**Status:** Concluída em 2026-12-11

---

## Contexto

`README.md` e `ARCHITECTURE.md` são item de pronto. Regras 14, 27, 43 e 47.

## Instrução

- README do motor: as duas etapas, o registro, a criticidade e quem a revisa, a decisão da pendente pelo pós, a avaliação, a falha depois da confirmação e a falta de garantia de término do não crítico.
- ARCHITECTURE do motor: a ordem das etapas por rota, o estorno automático pelo `Cancel` com o estado esperado, a reconclusão da chave, os códigos `40014` e `50205` e a tabela de saltos.
- README do SQL: os dois ramos do `Cancel` no template e a reconclusão explícita.
- A guarda de escrita e o orçamento de comentário com 0 achado.

## Arquivos a criar ou modificar

- app/dotnet/README.md — modificar
- app/dotnet/ARCHITECTURE.md — modificar
- app/sql/README.md — modificar

## Critério de aceite

Os documentos cobrem o que o cenário 31 pede; a guarda de escrita e o orçamento de comentário passam.

## Definição de pronto

- [x] Código criado/modificado conforme instrução
- [x] Critério de aceite verificado
- [x] Cenários da especificação de teste correspondentes: 31, na inspeção
- [x] Os testes que já existiam seguem verdes
- [x] Nenhum pacote NuGet novo
- [x] Comentários seguem a convenção: contrato e guarda no código; decisão no `ARCHITECTURE.md`
- [x] Task marcada como Concluída neste arquivo, com build e testes

## Resultado

Concluída na primeira tentativa. Build sem cache com `0 Aviso(s) · 0 Erro(s)`; suíte em
`total: 986 · falhou: 0 · concluído com êxito: 986 · ignorados: 0`. Guarda de escrita: `0 achado(s) em 4 arquivo(s)`,
no README e no ARCHITECTURE do motor, no README do SQL e no README do exemplo. O orçamento de comentário passa na
suíte.

- `app/dotnet/README.md`: a falha depois da confirmação; as duas etapas, o registro, a tabela por rota, a criticidade
  sem padrão e o consumidor como quem a revisa; o não crítico em escopo próprio e sem garantia de término; o crítico e
  o que a falha dele faz em cada rota; o estorno automático com `50205` e a chave reconcluída; a decisão da pendente
  pelo pós com `40014`; a avaliação; os spans `step.10` e `step.50`. A bala da compensação pelo `ConfirmAsync`
  passou a dizer "antes de chamar a `spt`".
- `app/dotnet/ARCHITECTURE.md`: os três tipos públicos novos e o `BksExecutionMode` completo no dicionário; `40014` e
  `50205` na tabela de códigos; a linha da falha depois da confirmação na tabela da compensação; os spans `step.10` e
  `step.50`; a ordem das etapas por rota; o estorno automático pelo `Cancel` com o estado esperado, pelo mesmo trecho
  da compensação, e a reconclusão explícita da chave; os dois ramos do `Cancel` no template.
- `app/sql/README.md`: seção com os dois ramos do `Cancel` numa tabela e a reconclusão pelo `p_fail_completed`; uma
  frase longa da TASK-148 foi partida.
- O README do exemplo já cobria o fluxo desde a TASK-157.

Desvios:

- O caminho do desfazer não entrou nas rotas medidas. O ARCHITECTURE o registra lido no código, com doze métodos do
  motor entre a sessão e o runner, e fora do teto de sete, como a compensação. Medir ou não esse caminho fica com o
  autor.
- Os códigos `40014` e `50205` não estão no `docs/canonical/VOCABULARIO.md`, que a regra 43 cita e esta TASK não
  lista. Vão com o `/bks:canonize`.
