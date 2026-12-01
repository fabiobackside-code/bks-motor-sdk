---
relacionada: [ADR-053]
---
# Task — TASK-095: Testar o recurso assíncrono

**Feature:** emenda da 4a — correções antes da 4b
**Test Spec:** `specs/tests/TEST-transacao-executor.md`
**Índice:** `specs/tasks/INDEX-correcoes-4a.md`
**Projeto:** bks-motor-sdk
**Tipo:** Teste
**Padrão:** `[TXC]`, o contexto da transação
**Método semântico alvo:** Apply — leitura do schema
**Agente:** implementador
**Dependências:** TASK-094
**Status:** Pendente

---

## Contexto

O `SchemaReader` bloqueia com `GetAwaiter().GetResult()` dentro do cache e engole o tipo da exceção. Nenhum `await` do motor usa `ConfigureAwait(false)`. `ITransactionBinding` declara `in` sem uso. Regras 93 a 95 da especificação de feature (FEAT); `NF38` do documento de requisitos do produto (PRD).

## Instrução

- **Cenário 78:** a inspeção de bloqueio síncrono em `src/Bks.Engine/`; o schema ilegível com o `bks.exception.type` no span; o token cancelado durante a leitura.
- **Cenário 79:** um detector de `ConfigureAwait` em `Architecture/`, com os três testes de `NF18` e os dois pares da tabela, e o registro no `GuardInventoryTests` se a guarda entrar no inventário.
- **Cenário 80:** reflexão sobre a variância de `ITransactionBinding`.
- **Borda `E27`:** cem execuções simultâneas com o cache vazio, contando as leituras do schema.

## Arquivos a criar ou modificar

- app/dotnet/tests/Bks.Engine.Tests/Internal/Contract/SchemaReaderTests.cs — criar
- app/dotnet/tests/Bks.Engine.Tests/Architecture/ConfigureAwaitDetector.cs e ConfigureAwaitTests.cs — criar
- app/dotnet/tests/Bks.Engine.Tests/Internal/Contract/TransactionRegistrationTests.cs — criar ou modificar

## Critério de aceite

Os testes novos falham pelos motivos do contexto. A `E27` pode já passar; o Status registra.

## Definição de pronto

- [ ] Código criado/modificado conforme instrução
- [ ] Critério de aceite verificado (manualmente ou por teste)
- [ ] Cenários do `TEST-transacao-executor.md` correspondentes: 78, 79 e 80; borda `E27`
- [ ] Os testes que já existiam seguem verdes; os novos falham pelo motivo previsto
- [ ] Nenhum pacote NuGet novo
- [ ] Comentários seguem a convenção: contrato e guarda no código; decisão no `ARCHITECTURE.md`
- [ ] Task marcada como Concluída neste arquivo, com build e testes
