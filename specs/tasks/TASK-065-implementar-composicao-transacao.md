---
relacionada: [ADR-039, ADR-047, ADR-053]
---
# Task — TASK-065: Implementar a composição da transação

**Feature:** marco `F1` — executor, caminho feliz e compensação (4a)
**Test Spec:** `specs/tests/TEST-transacao-executor.md`
**Projeto:** bks-motor-sdk
**Tipo:** Implementação
**Padrão:** [ALT-4] UtilityScript
**Método semântico alvo:** n/a
**Agente:** implementador
**Dependências:** TASK-064
**Status:** Pendente

---

## Contexto

Os testes da TASK-064 estão vermelhos. Entram o builder, o registro por código, a troca da porta de
autorização e as portas internas do runner, do catálogo e da chave, por enquanto sem implementação de
banco. As regras são as 1 a 6 e 8 da FEAT (especificação de feature).

## Instrução

- `BksTransactionBuilder<TIn, TEnvelope, TOut>`, em `Bks.Engine.Hosting`, com `.Envelope(create)` e
  `.Executor<T>()`, este restrito a executores de `TEnvelope` e `TOut`.
- `AddBksTransaction` guarda o registro do código num registro interno, consultado por código, e registra
  o tipo do executor como `Scoped`. Recusa com `BksCompositionException`: sem envelope, sem executor,
  código repetido.
- `AddBksAuthorizer<T>(lifetime)`, como as trocas de porta existentes. `AddBksEngine` registra o host
  confiável, que autoriza tudo.
- As portas internas em `Internal/Ports/`: o runner da `spt`, a leitura do catálogo e o armazenamento da
  chave. A implementação PostgreSQL entra na TASK-074.

Nada disso abre conexão nem lê o banco.

## Arquivos a criar ou modificar

- `app/dotnet/src/Bks.Engine/Hosting/BksTransactionBuilder.cs` — criar
- `app/dotnet/src/Bks.Engine/Hosting/BksEngineServiceCollectionExtensions.cs` — modificar
- `app/dotnet/src/Bks.Engine/Internal/Contract/` — criar: o registro dos códigos
- `app/dotnet/src/Bks.Engine/Internal/Ports/` — criar: as três portas
- `app/dotnet/src/Bks.Engine/Internal/Session/TrustedHostAuthorizer.cs` — criar
- `app/dotnet/README.md` — modificar: registro por código e troca do autorizador
- `app/dotnet/ARCHITECTURE.md` — modificar: a composição da transação e as portas internas

## Critério de aceite

Os testes da TASK-064 passam, guardas incluídas. A suíte inteira segue verde, com `ignorados: 0`.

## Definição de pronto

- [ ] Código criado/modificado conforme instrução
- [ ] Critério de aceite verificado (manualmente ou por teste)
- [ ] Cenários do `TEST-transacao-executor.md` correspondentes passando: 5 e 6
- [ ] Sem regressões nos testes existentes
- [ ] `VOCABULARIO.md` e `PublicApi/Bks.Engine.publicapi.txt` batem com o código
- [ ] README.md e ARCHITECTURE.md atualizados com o que esta task produziu
- [ ] Comentários seguem a convenção: contrato e guarda no código; decisão no `ARCHITECTURE.md`
- [ ] `writing_guard` sem achado no `README.md` e no `ARCHITECTURE.md`
- [ ] Task marcada como Concluída neste arquivo
