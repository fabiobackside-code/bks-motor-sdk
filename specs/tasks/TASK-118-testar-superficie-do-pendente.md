---
relacionada: [ADR-039, ADR-042, ADR-053]
---
# Task — TASK-118: Testar a superfície do pendente e os códigos novos

**Feature:** executar agora, decidir depois, `specs/features/FEAT-pendente-decisao.md`
**Test Spec:** `specs/tests/TEST-pendente-decisao.md`
**Índice:** `specs/tasks/INDEX-pendente-decisao.md`
**Projeto:** bks-motor-sdk
**Tipo:** Teste
**Padrão:** `[TXC]`, o contexto da transação
**Método semântico alvo:** Verify — superfície
**Agente:** testador
**Dependências:** nenhuma
**Status:** Concluída em 2026-12-03, na primeira tentativa do LOOP-4. `PendingSurfaceTests` lê os tipos
novos por reflexão, e a suíte compila sem eles; `BksErrorCodesTests` ganhou as sete constantes; a lista
aprovada ganhou as 18 linhas da superfície nova. Build com `0 Aviso(s) · 0 Erro(s)`; testes com
`total: 726 · falhou: 17 · concluído com êxito: 709 · ignorados: 0`, todos os 17 previstos:
- 8 de `PendingSurfaceTests`: os tipos, os modos e a sobrecarga não existem;
- 8 de `BksErrorCodesTests`: as sete constantes e a lista exata;
- 1 de `ApprovedSurfaceTests.NoViolation_InRealCode`: a lista tem linhas sem membro.

---

## Contexto

A superfície pública da 4c-1 vem antes do comportamento, porque os testes seguintes a referenciam. Regras 11, 19, 23 e 35 da especificação de feature.

## Instrução

- `BksPendingKey`: `readonly record struct` com `TransactionId` e `TransactionCode`; código nulo, vazio ou em branco lança `ArgumentException`.
- `BksExecutionMode` com `Pending`, `ConfirmPending` e `CancelPending`; `Complete` segue zero.
- `BksRecordedExecution`: `sealed class`, sem construtor público, com `ReadInput<T>()` e `ReadOutput<T>()`.
- `BksTransactionBuilder.Envelope(create, rehydrate)`; os dois argumentos nulos lançam `ArgumentNullException`.
- As sete constantes em `BksErrorCodes`, com os números da tabela de erros, e a guarda de número solto.
- A lista aprovada em `PublicApi/` com os itens acima, sem as rotas, que entram nas TASKs 123 e 125.
- O vermelho previsto é o de compilação, isolado num arquivo novo de testes.

## Arquivos a criar ou modificar

- app/dotnet/tests/Bks.Engine.Tests/PublicApi/PendingSurfaceTests.cs — criar
- app/dotnet/tests/Bks.Engine.Tests/PublicApi/Bks.Engine.publicapi.txt — modificar

## Critério de aceite

Os testes novos falham só por compilação; o resto da suíte segue verde.

## Definição de pronto

- [x] Código criado/modificado conforme instrução
- [x] Critério de aceite verificado
- [x] Cenários da especificação de teste correspondentes: 23, na parte dos tipos
- [x] Os testes que já existiam seguem verdes, exceto o vermelho previsto
- [x] Nenhum pacote NuGet novo
- [x] Comentários seguem a convenção: contrato e guarda no código; decisão no `ARCHITECTURE.md`
- [x] Task marcada como Concluída neste arquivo, com build e testes
