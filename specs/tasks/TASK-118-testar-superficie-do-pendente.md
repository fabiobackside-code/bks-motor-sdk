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
**Status:** Pendente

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

- [ ] Código criado/modificado conforme instrução
- [ ] Critério de aceite verificado
- [ ] Cenários da especificação de teste correspondentes: 23, na parte dos tipos
- [ ] Os testes que já existiam seguem verdes, exceto o vermelho previsto
- [ ] Nenhum pacote NuGet novo
- [ ] Comentários seguem a convenção: contrato e guarda no código; decisão no `ARCHITECTURE.md`
- [ ] Task marcada como Concluída neste arquivo, com build e testes
