---
relacionada: [ADR-040, ADR-042, ADR-054]
---
# Task — TASK-122: Testar o modo pendente e reescrever o teste da chave aguardando

**Feature:** executar agora, decidir depois, `specs/features/FEAT-pendente-decisao.md`
**Test Spec:** `specs/tests/TEST-pendente-decisao.md`
**Índice:** `specs/tasks/INDEX-pendente-decisao.md`
**Projeto:** bks-motor-sdk
**Tipo:** Teste
**Padrão:** `[TXC]`, o contexto da transação
**Método semântico alvo:** Verify — pendente
**Agente:** testador
**Dependências:** TASK-121
**Status:** Concluída em 2026-12-03

---

## Contexto

A rota `ExecutePendingAsync`, a chave em 4 e o reenvio dela. Regras 1 a 10 e 39.

## Instrução

- Cenários 1 a 7 e a borda `E4`.
- `ReplayTests.AwaitingDecision_Returns40010_AndChangesNothing` passa a provar o reenvio da saída gravada, com o nome novo.
- O repositório de chave de teste ganha a falha programada na gravação do estado 4, para o cenário 6.

## Arquivos a criar ou modificar

- app/dotnet/tests/Bks.Engine.Tests/Internal/Pipeline/PendingModeTests.cs — criar
- app/dotnet/tests/Bks.Engine.Tests/Internal/Pipeline/ReplayTests.cs — modificar

## Critério de aceite

Os testes novos falham pela ausência da rota; os demais seguem verdes.

## Definição de pronto

- [x] Código criado/modificado conforme instrução
- [x] Critério de aceite verificado
- [x] Cenários da especificação de teste correspondentes: 1 a 7; `E4`
- [x] Os testes que já existiam seguem verdes, exceto o vermelho previsto, e os reescritos pela regra 39
- [x] Nenhum pacote NuGet novo
- [x] Comentários seguem a convenção: contrato e guarda no código; decisão no `ARCHITECTURE.md`
- [x] Task marcada como Concluída neste arquivo, com build e testes

## Resultado

Sete testes em `PendingModeTests` e o `ReplayTests.AwaitingDecision_ReplaysTheRecordedOutput_AndChangesNothing`
reescrito. A rota ainda não está em `IBksSession`, então os testes a chamam por reflexão, pelo
`PendingModeTests.PendingAsync`. O build fica limpo, e o vermelho diz "IBksSession.ExecutePendingAsync
ausente". A TASK-123 pode trocar a reflexão pela chamada direta.

Três ajustes em relação à instrução:

- **A falha programada na gravação do estado 4** é um gatilho no banco do teste, e não um repositório de
  chave de teste. O método da porta que grava o estado 4 só existe na TASK-123. O teste confere o
  sucesso, a chave em 1, o evento `bks.error` no span da chave e a ausência da mensagem.
- **As linhas `ConfirmPendingAsync` e `CancelPendingAsync` do cenário 4, o caso b do cenário 6 e a borda
  `E4`** dependem das rotas de decisão e foram para a TASK-124. Assim a TASK-123 pode fechar verde.
- **"Nenhum span" nos cenários 1, 2 e 4** é conferido pelas chamadas à `spt` que o gravador do kit
  registra. Cada chamada abre exatamente um span `bks.spt.exec`.

- build: `0 Aviso(s) · 0 Erro(s)`
- testes: `total: 741 · falhou: 8`, os vermelhos previstos: sete por "rota ausente" e o reescrito, que
  ainda recebe `40010`
