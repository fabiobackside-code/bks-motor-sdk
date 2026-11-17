# Task — TASK-003: Criar o esqueleto da solution

**Feature:** F1.1 — guardas de arquitetura
**Test Spec:** `specs/tests/TEST-guardas-de-arquitetura.md`
**Projeto:** bks-motor-sdk
**Tipo:** Setup
**Padrão:** [ALT-4] UtilityScript
**Método semântico alvo:** n/a
**Agente:** implementador
**Dependências:** TASK-001
**Status:** Concluída

---

## Contexto

Não existe código em `app/dotnet/`. A FEAT fixa um projeto publicável, `Bks.Engine`, e um de teste, `Bks.Engine.Tests`, em `net10.0`, com solution `.slnx` e `Directory.Build.props`. As pastas de `src/Bks.Engine/` existem vazias; a raiz do projeto não tem `.cs`.

## Instrução

Criar a solution `Bks.Engine.slnx` com os dois projetos, o `Directory.Build.props` e a árvore de pastas da regra 1 da FEAT.

## Arquivos a criar ou modificar

- `app/dotnet/Bks.Engine.slnx` — criar
- `app/dotnet/Directory.Build.props` — criar: `Nullable` enable, `ImplicitUsings` disable, `TreatWarningsAsErrors` true
- `app/dotnet/src/Bks.Engine/Bks.Engine.csproj` — criar, sem `PackageReference`
- `app/dotnet/tests/Bks.Engine.Tests/Bks.Engine.Tests.csproj` — criar: `IsPackable` false, referência a `Bks.Engine`, os três pacotes de teste nas versões de `PACOTES.md`
- pastas de `src/Bks.Engine/` da regra 1 — criar vazias, com `.gitkeep`

## Critério de aceite

Fazer `dotnet build` terminar com `0 Aviso(s)` e `0 Erro(s)` e `dotnet pack` gerar um único `.nupkg`, `Bks.Engine`, com um único assembly.

## Definição de pronto

- [x] Código criado/modificado conforme instrução
- [x] Critério de aceite verificado (manualmente ou por teste)
- [x] Cenários do `TEST-guardas-de-arquitetura.md` correspondentes passando: Cenários 1, 4, 5, 6 e 7 — conferidos à mão
- [x] Sem regressões nos testes existentes — não há testes ainda
- [x] `README.md` e `ARCHITECTURE.md` de `app/dotnet/` atualizados com o que esta task produziu
- [x] Comentários seguem a convenção: contrato e guarda no código; decisão no `ARCHITECTURE.md`
- [x] Task marcada como Concluída neste arquivo

## Registro

- 2026-10-12, SDK `10.0.401`.
- `dotnet build Bks.Engine.slnx`: `Compilação com êxito. 0 Aviso(s) 0 Erro(s)`.
- `dotnet pack Bks.Engine.slnx`: um pacote, `Bks.Engine.1.0.0.nupkg`, com um assembly, `lib/net10.0/Bks.Engine.dll`; nenhum pacote do projeto de teste. O `pack` informa a falta de readme no pacote; é aviso de boas práticas, não warning de compilação, e fica para a F5.
- Nenhum `.cs` em `src/Bks.Engine/`. A versão `1.0.0` é o padrão do SDK; versionamento é F5.
- O projeto de teste declara `OutputType` `Exe`, exigido pelo xUnit v3.
- `README.md` e `ARCHITECTURE.md` criados em `app/dotnet/` com o esqueleto; a TASK-021 os completa.
