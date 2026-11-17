# Task — TASK-029: Fixar os pacotes da composição e sessão

**Feature:** marco `F1` — composição e sessão
**Test Spec:** `specs/tests/TEST-composicao-e-sessao.md`
**Projeto:** bks-motor-sdk
**Tipo:** Configuração
**Padrão:** [ALT-4] UtilityScript
**Método semântico alvo:** n/a
**Agente:** implementador
**Dependências:** nenhuma: a FEAT das guardas está concluída
**Status:** Concluída em 2026-10-28, na primeira tentativa do LOOP-4 — `0 Aviso(s)`, `0 Erro(s)`; `total: 112 · falhou: 0 · ignorados: 0`; um `.nupkg`, `Bks.Engine.1.0.0.nupkg`

---

## Contexto

A FEAT aprovou quatro pacotes e o autor aprovou as versões em 2026-10-28: no `Bks.Engine`, `Microsoft.Extensions.DependencyInjection.Abstractions` 10.0.14, `OpenTelemetry.Api.ProviderBuilderExtensions` 1.19.1 e `Npgsql` 10.0.3; no `Bks.Engine.Tests`, `Microsoft.Extensions.DependencyInjection` 10.0.14. A guarda de baseline recusa pacote no `.csproj` que não esteja no `PACOTES.md` com versão.

## Instrução

Escrever as versões no `PACOTES.md`, acrescentar `Microsoft.Extensions.DependencyInjection` à tabela do `Bks.Engine.Tests` e pôr as quatro referências nos dois `.csproj`. Nenhum código novo.

## Arquivos a criar ou modificar

- `docs/canonical/PACOTES.md` — modificar
- `app/dotnet/src/Bks.Engine/Bks.Engine.csproj` — modificar
- `app/dotnet/tests/Bks.Engine.Tests/Bks.Engine.Tests.csproj` — modificar

## Critério de aceite

Build sem aviso, a suíte inteira verde e a guarda de baseline aceitando as quatro referências.

## Definição de pronto

- [x] Código criado/modificado conforme instrução
- [x] Critério de aceite verificado (manualmente ou por teste)
- [x] Cenários do `TEST-composicao-e-sessao.md` correspondentes passando: Cenário 2, na parte dos pacotes
- [x] Sem regressões nos testes existentes
- [x] Comentários seguem a convenção: contrato e guarda no código; decisão no `ARCHITECTURE.md`
- [x] Task marcada como Concluída neste arquivo
