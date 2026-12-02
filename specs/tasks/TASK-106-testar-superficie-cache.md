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
**Status:** Concluída em 2026-12-02, na primeira tentativa do LOOP-4. Os testes leem os tipos novos por
reflexão, e a suíte compila sem eles; o registro usa um `DispatchProxy` como adaptador. A lista aprovada
ganhou as 22 linhas da superfície nova. Build com `0 Aviso(s) · 0 Erro(s)`; testes com
`total: 663 · falhou: 21 · concluído com êxito: 642 · ignorados: 0`, todos os 21 previstos:
- 17 de `IdempotencyCacheShapeTests` e `IdempotencyCacheRegistrationTests`: os tipos, o registro e os nomes
  de telemetria não existem;
- 3 de `BksErrorCodesTests`: as duas constantes novas e a lista exata de constantes;
- 1 de `ApprovedSurfaceTests.NoViolation_InRealCode`: a lista tem linhas sem membro.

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

- [x] Código criado/modificado conforme instrução
- [x] Critério de aceite verificado
- [x] Cenários da especificação de teste correspondentes: 18, 19, 24, 25, 27
- [x] Os testes que já existiam seguem verdes, exceto o vermelho previsto
- [x] Nenhum pacote NuGet novo
- [x] Comentários seguem a convenção: contrato e guarda no código; decisão no `ARCHITECTURE.md`
- [x] Task marcada como Concluída neste arquivo, com build e testes
