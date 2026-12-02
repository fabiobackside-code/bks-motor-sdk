---
relacionada: [ADR-040, ADR-048, ADR-054]
---
# Task — TASK-106: Testar a superfície do cache e os códigos novos

**Feature:** reenvio e cache, `specs/features/FEAT-idempotencia-replay-cache.md`
**Test Spec:** `specs/tests/TEST-idempotencia-replay-cache.md`
**Índice:** `specs/tasks/INDEX-idempotencia-replay-cache.md`
**Projeto:** bks-motor-sdk
**Tipo:** Teste
**Padrão:** `[TXC]`, o contexto da transação
**Método semântico alvo:** Assert — forma dos tipos
**Agente:** implementador
**Dependências:** nenhuma
**Status:** Pendente

---

## Contexto

O motor ganha a porta do cache, os dois tipos que ela usa, o registro e dois códigos. Antes de criá-los, os testes fixam a forma. Regras 16 a 20, 30, 33 da especificação de feature.

## Instrução

- **Cenário 18:** a interface `IBksIdempotencyCache` tem um membro só, `FindAsync`.
- **Cenário 19:** registrar o cache duas vezes falha com `BksCompositionException`.
- **Cenário 25:** `BksIdempotencyEntry` é `sealed record`, só com `Succeeded` e `Failed`; `Failed` exige erro, `Succeeded` exige dados brutos não vazios; `BksIdempotencyLookup` sem construtor público.
- **Cenários 24 e 27:** a lista aprovada em `PublicApi/` com os tipos novos; `BksErrorCodes.ExecutionInProgress` vale `40010`, `CriticalIdempotencyCacheFailed` vale `50301`; os nomes de telemetria em `BksDiagnostics`.
- Os testes novos ficam em arquivos próprios, para o vermelho de compilação não esconder o resto da suíte.

## Arquivos a criar ou modificar

- app/dotnet/tests/Bks.Engine.Tests/Extensibility/IdempotencyCacheShapeTests.cs — criar
- app/dotnet/tests/Bks.Engine.Tests/Hosting/IdempotencyCacheRegistrationTests.cs — criar
- app/dotnet/tests/Bks.Engine.Tests/PublicApi/Bks.Engine.publicapi.txt — modificar

## Critério de aceite

Os testes novos falham porque os tipos e as constantes não existem; o vermelho previsto é o de compilação desses arquivos.

## Definição de pronto

- [ ] Código criado/modificado conforme instrução
- [ ] Critério de aceite verificado
- [ ] Cenários da especificação de teste correspondentes: 18, 19, 24, 25, 27
- [ ] Os testes que já existiam seguem verdes, exceto o vermelho previsto
- [ ] Nenhum pacote NuGet novo
- [ ] Comentários seguem a convenção: contrato e guarda no código; decisão no `ARCHITECTURE.md`
- [ ] Task marcada como Concluída neste arquivo, com build e testes
