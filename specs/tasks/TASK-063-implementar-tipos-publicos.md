---
relacionada: [ADR-039, ADR-041, ADR-053, ADR-054]
---
# Task — TASK-063: Implementar os tipos públicos da execução

**Feature:** marco `F1` — executor, caminho feliz e compensação (4a)
**Test Spec:** `specs/tests/TEST-transacao-executor.md`
**Projeto:** bks-motor-sdk
**Tipo:** Implementação
**Padrão:** `[TXC]`, o contexto da transação
**Método semântico alvo:** Hydrate — o contexto da transação e o envelope
**Agente:** implementador
**Dependências:** TASK-062
**Status:** Concluída em 2026-11-23, na primeira tentativa do LOOP-4: `0 Aviso(s)`, `total: 328 · falhou: 0 ·
ignorados: 0`. A guarda de superfície passou a deixar de fora o método implementado pelo runtime, para o
`BksSptCall<T>` entrar só pela linha do tipo, com teste próprio

---

## Contexto

As guardas e os testes da TASK-062 estão vermelhos. Entram os dez tipos e o membro
`BksResult<T>.TransactionId`, com a forma das regras 7, 10, 11, 12, 28, 29, 47 e 48 da
FEAT (especificação de feature). O fluxo que os usa vem nas tasks seguintes: aqui só a forma pública.

## Instrução

Em `Bks.Engine.Sessions.Transactions`:

- `BksAction`, `[Flags] enum` com `Validate = 1`, `Execute = 2`, `Confirm = 4`, `Cancel = 8`;
- `BksExecutionMode`, `enum` com `Complete = 0`;
- `BksTransactionContext`, `sealed record`, campos da regra 10, todos `init`;
- `BksEnvelopeSeed`, `readonly record struct` com o contexto e o código; o que for do motor fica
  `internal`;
- `BksTransactionEnvelope<TOut>`, abstrato, com construtor a partir da semente, `ToInputMessage`
  abstrato, `ToConfirmMessage(output)` e `ToCancelMessage(cause)` virtuais, com os padrões das regras 39
  e 47;
- `BksActionMessage`, selado, criado só por `From(body)`, que recusa `string` e o envelope com
  `ArgumentException`; serializa com `JsonSerializerDefaults.Web`;
- `BksSptCall<T>`, `delegate Task<BksResult<T>> BksSptCall<T>(CancellationToken ct)`;
- `BksExecutor<TEnvelope, TOut>`, abstrato, construtor `private protected`;
- `BksTransactionalExecutor<TEnvelope, TValidation, TOut>`, a única base derivável, com construtor
  `protected`, as ações `protected virtual` da regra 29 e o corpo padrão que chama o `BksSptCall<T>`. Só
  `ApplyRuleAsync` é `abstract`. Não há executor direto.

Em `Bks.Engine.Extensibility`, `IBksAuthorizer.AuthorizeAsync(BksIdentity identity, string
transactionCode, BksAction action, CancellationToken ct)`, devolvendo `Task<BksResult<bool>>`. Em
`BksResult<T>`, o membro `long? TransactionId`.

Todo membro público com documentação XML em português. O código desta pasta referencia só `System.*` e
`Bks.Engine.*`.

## Arquivos a criar ou modificar

- `app/dotnet/src/Bks.Engine/Sessions/Transactions/` — criar: um arquivo por tipo
- `app/dotnet/src/Bks.Engine/Extensibility/IBksAuthorizer.cs` — criar
- `app/dotnet/src/Bks.Engine/Sessions/Results/BksResult.cs` — modificar
- `app/dotnet/README.md` — modificar: o envelope, o executor e a mensagem da ação
- `app/dotnet/ARCHITECTURE.md` — modificar: inventário de tipos, a base única e o porquê do contexto
  imutável

## Critério de aceite

Os testes e as guardas da TASK-062 passam. A suíte inteira segue verde, com `ignorados: 0`.

## Definição de pronto

- [x] Código criado/modificado conforme instrução
- [x] Critério de aceite verificado (manualmente ou por teste)
- [x] Cenários do `TEST-transacao-executor.md` correspondentes passando: 3, 8, 13 e 36
- [x] Estado de cada fase verificado no valor que ela devolve; o contexto não tem campo mutável
- [x] Sem regressões nos testes existentes
- [x] `VOCABULARIO.md` e `PublicApi/Bks.Engine.publicapi.txt` batem com o código
- [x] README.md e ARCHITECTURE.md atualizados com o que esta task produziu
- [x] Comentários seguem a convenção: contrato e guarda no código; decisão no `ARCHITECTURE.md`
- [x] `writing_guard` sem achado no `README.md` e no `ARCHITECTURE.md`
- [x] Task marcada como Concluída neste arquivo
