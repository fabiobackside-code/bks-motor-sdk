---
relacionada: [ADR-039, ADR-041, ADR-053, ADR-054]
---
# Task — TASK-062: Testar os tipos públicos da execução

**Feature:** marco `F1` — executor, caminho feliz e compensação (4a)
**Test Spec:** `specs/tests/TEST-transacao-executor.md`
**Projeto:** bks-motor-sdk
**Tipo:** Teste
**Padrão:** `[TXC]`, o contexto da transação
**Método semântico alvo:** Hydrate — o contexto da transação e o envelope
**Agente:** implementador
**Dependências:** nenhuma
**Status:** Pendente

---

## Contexto

A FEAT (especificação de feature) da 4a entrega onze tipos públicos, na tabela de § Entidades e tipos.
Esta task e a TASK-063 tratam dez deles e o membro `BksResult<T>.TransactionId`. O
`BksTransactionBuilder<TIn, TEnvelope, TOut>` fica com a composição, nas TASKs 064 e 065.

Os dez: `BksAction`, `BksExecutionMode`, `BksTransactionContext`, `BksEnvelopeSeed`,
`BksTransactionEnvelope<TOut>`, `BksActionMessage`, `BksSptCall<T>`, `BksExecutor<TEnvelope, TOut>`,
`BksTransactionalExecutor<TEnvelope, TValidation, TOut>` e `IBksAuthorizer`. As formas e as assinaturas
estão nas regras 7, 10, 11, 12, 28, 29, 47 e 48 da FEAT.

Há uma base de executor só para o consumidor derivar, a `BksTransactionalExecutor<TEnvelope, TValidation,
TOut>`, para gravação e para consulta. `BksExecutor<TEnvelope, TOut>` é a base comum, que ele não
deriva. `BksDirectExecutor<TEnvelope, TOut>` sai do vocabulário.

A fonte da verdade das guardas é o documento normativo. Por isso o vermelho do cenário 3 vem dos
documentos: eles passam a declarar o que o código ainda não tem.

## Instrução

- **Cenário 3:** marcar os dez tipos como `entregue` no `docs/canonical/VOCABULARIO.md`, acrescentando
  as linhas de `BksTransactionContext`, `BksTransactionEnvelope<TOut>` e `BksEnvelopeSeed`. Tirar a linha
  de `BksDirectExecutor<TEnvelope, TOut>`. `IBksCipher` segue `planejado`. Acrescentar à lista aprovada
  os membros públicos dos dez tipos e o `TransactionId` de `BksResult<T>`. As guardas de vocabulário e
  de superfície aprovada passam a falhar.
- **Cenário 8**, por reflexão: `BksExecutor<TEnvelope, TOut>` sem construtor `public` nem `protected`;
  o transacional como único tipo público que deriva dela, com `ApplyRuleAsync` como único membro
  `abstract`; nenhum tipo `BksDirectExecutor` no assembly; `BksAction` sem o valor 16.
- **Cenário 13**, por reflexão: nenhuma propriedade de `BksTransactionContext` com `set` fora de `init`,
  nenhum campo não `readonly`, nenhum membro de status, saída ou erro da `spt`.
- **Cenário 36:** `BksActionMessage.From` lança `ArgumentException` com uma `string` e com o próprio
  envelope.

Os testes vão na pasta que espelha `src/`. O vermelho dos cenários 8, 13 e 36 é a compilação dos arquivos
novos, até a TASK-063.

## Arquivos a criar ou modificar

- `docs/canonical/VOCABULARIO.md` — modificar
- `app/dotnet/tests/Bks.Engine.Tests/PublicApi/Bks.Engine.publicapi.txt` — modificar
- `app/dotnet/tests/Bks.Engine.Tests/Sessions/Transactions/ExecutorShapeTests.cs` — criar
- `app/dotnet/tests/Bks.Engine.Tests/Sessions/Transactions/TransactionContextTests.cs` — criar
- `app/dotnet/tests/Bks.Engine.Tests/Sessions/Transactions/ActionMessageTests.cs` — criar

## Critério de aceite

As guardas de vocabulário e de superfície aprovada falham nomeando os tipos e membros ausentes. Os três
arquivos de teste novos não compilam por falta dos tipos.

## Definição de pronto

- [ ] Código criado/modificado conforme instrução
- [ ] Critério de aceite verificado (manualmente ou por teste)
- [ ] Cenários do `TEST-transacao-executor.md` correspondentes escritos como teste, em vermelho: 3, 8, 13
      e 36
- [ ] Os documentos normativos não duplicam regra no código de teste
- [ ] Comentários seguem a convenção: contrato e guarda no código; decisão no `ARCHITECTURE.md`
- [ ] Task marcada como Concluída neste arquivo
