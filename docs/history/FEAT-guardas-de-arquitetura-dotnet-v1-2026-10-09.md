# FEAT-guardas-de-arquitetura-dotnet

**Bounded Context:** Qualidade do componente — guardas de arquitetura executáveis
**Status:** Rascunho
**Projeto:** bks-motor-sdk
**Documento:** derivado .NET de `FEAT-guardas-de-arquitetura.md`. Aqui está a **forma**; o
comportamento e os critérios comuns estão lá e valem inteiros [ADR-012]
**Baseado em:** `docs/canonical/PRD-bks-motor-sdk-dotnet.md` (v4), `docs/canonical/PRD-bks-motor-sdk.md` (v6)
**Ordem:** primeira fatia da F1 — a Go parte da FEAT comum depois desta fechar verde [ADR-008]
**Criado:** 2026-10-07

---

## Objetivo

Criar a solution .NET 10 do componente, com os dois projetos publicáveis da F1 e o projeto de teste, e as sete guardas na pasta `Architecture/` do projeto de teste, lendo `VOCABULARIO.md` e `PACOTES.md`.

## Regras de negócio

### Esqueleto

1. **Layout** [RN1, RN2, RN3, CONTEXT §Layout do repositório]:

   ```
   app/dotnet/
     Bks.Engine.slnx
     Directory.Build.props
     README.md
     ARCHITECTURE.md
     src/
       Bks.Engine/                 Hosting/ Diagnostics/ Sessions/ Sessions/Results/
                                   Sessions/Transactions/ Extensibility/ Internal/
       Bks.Engine.PostgreSql/
     tests/
       Bks.Engine.Tests/
         Architecture/
   ```

2. **`net10.0` em todos os projetos, sem multi-targeting; solution `.slnx`** [RN1].
3. **`Directory.Build.props`** fixa `Nullable` habilitado, `ImplicitUsings` desabilitado e
   `TreatWarningsAsErrors`. É proposta desta FEAT: "build limpo, sem warning novo" (critério do PRD
   .NET §6) vira regra de compilação, e não de revisão. `ImplicitUsings` desligado deixa toda
   dependência visível no `using`, que é o que as guardas de pureza leem.
4. **A pasta é o namespace**, e a raiz de `Bks.Engine` e de `Bks.Engine.PostgreSql` não tem arquivo
   `.cs` [RN3, NF5].
5. **`Bks.Engine.PostgreSql` referencia `Bks.Engine`; `Bks.Engine` não referencia nada do
   componente.** O projeto de teste referencia os dois.

### As guardas — forma .NET

6. **Cada guarda é um detector mais três testes** [RN31, RN34]. O detector é uma função estática que
   recebe o que inspecionar e devolve a lista de violações. Os testes "detecta" e "aceita" chamam o
   detector com amostra plantada:
   - para as guardas de fonte, texto C# em string no próprio teste;
   - para as guardas de reflexão, tipos de amostra no namespace
     `Bks.Engine.Tests.Architecture.Samples`, que o teste "nenhuma violação" exclui.

7. **Como cada guarda inspeciona:**

   | Guarda | Inspeciona | Recusa |
   |---|---|---|
   | pureza de domínio | diretivas `using` dos `.cs` de `Bks.Engine/**`, exceto `Hosting/**` | `using` fora da lista "código que executa transação" de `PACOTES.md`: só `System.*` (com a API de `System.Diagnostics`), `JsonSchema.Net` e o próprio `Bks.Engine.*`. `OpenTelemetry.*` e `Microsoft.Extensions.*` só em `Bks.Engine/Hosting/**` [RN5, ADR-022] |
   | fronteira de transporte | diretivas `using` de todo `Bks.Engine/**` | os namespaces de transporte e driver listados em `PACOTES.md`: `System.Net.Http`, `Microsoft.AspNetCore.*`, `Npgsql`, `Dapper`, `System.Data.*`. `OpenTelemetry.Exporter.*` é aceito só em `Bks.Engine/Hosting/**`, a exceção nomeada [NF1, ADR-020] |
   | pureza de porta | interfaces públicas de `Bks.Engine.Extensibility`, por reflexão | método que não devolve `Task`, `Task<T>`, `ValueTask` ou `ValueTask<T>`; parâmetro ou retorno de namespace proibido pela fronteira de transporte |
   | superfície pública | tipos exportados de `Bks.Engine` e `Bks.Engine.PostgreSql`, por reflexão | namespace fora dos seis públicos de `Bks.Engine` e do `Bks.Engine.PostgreSql`; namespace `Bks.Engine.Internal.*`; tipo sem prefixo `Bks` [NF3]; membro público que expõe `byte[]`, `System.Security.Cryptography.*` ou tipo proibido pela fronteira de transporte |
   | baseline de pacotes | `PackageReference` de cada `.csproj` | pacote fora da lista do projeto em `PACOTES.md` [NF21] |
   | orçamento de comentário | linhas `//` e `///` dos `.cs` de `src/` | as quatro recusas da FEAT comum [RN33] |
   | vocabulário | tipos exportados por reflexão, contra a coluna `.NET` de `VOCABULARIO.md` | as quatro recusas da regra 6 comum; a aridade genérica é normalizada (`` BksResult`1 `` = `BksResult<T>`) [RN32] |

8. **Bloco de comentário** é a sequência de linhas consecutivas iniciadas por `//` ou `///`, depois de
   espaço. Linha em branco ou de código fecha o bloco. Texto dentro de string literal não é
   comentário.
9. **Marcas de severidade recusadas:** 🔴 ⚠️ 🟡 ✅ 📌 ❌. Essa lista e os padrões de ponteiro e de
   código de spec moram no detector, e não num documento normativo: são regra fixa do perfil e não
   variam por projeto. São as únicas listas de regra fora dos documentos.
10. **Os documentos são achados pela raiz do repositório**, subindo a partir do diretório do assembly de
    teste até achar `docs/canonical/`. Documento ausente reprova a guarda; não a pula.

### Pacotes desta FEAT

11. **Só o projeto de teste ganha pacote nesta FEAT**, e só os de teste [RN29]:

    | Pacote | Papel |
    |---|---|
    | `xunit.v3` | framework de teste, com `Assert` nativo |
    | `xunit.runner.visualstudio` | execução pelo `dotnet test` |
    | `Microsoft.NET.Test.Sdk` | host de teste |

    As versões são fixadas na TASK, com aprovação, e entram em `PACOTES.md` junto. **FluentAssertions
    é proibido** [RN29].

12. **`PACOTES.md` nasce com a lista aprovada completa da F1**, mesmo sem uso ainda:
    - `Bks.Engine`: os três do OpenTelemetry `1.19.1` [RN25], `JsonSchema.Net` [RN19],
      `Microsoft.Extensions.DependencyInjection.Abstractions` e `Microsoft.Extensions.Options` —
      referência direta, decidida pelo autor em 2026-10-07, fechando a QN1;
    - `Bks.Engine.PostgreSql`: `Dapper` e `Npgsql` [RN18];
    - `Bks.Engine.Tests`: os três acima, mais `Testcontainers.PostgreSql` [RN30].

    Versão ainda não decidida fica como "a fixar na FEAT que o usa", e o pacote só entra no `.csproj`
    com a versão escrita no documento.

## Entidades e Value Objects

| Artefato | Forma |
|---|---|
| detector | classe estática `internal` por guarda em `Architecture/`, com um método que devolve `IReadOnlyList<string>` de violações |
| leitor de documento | classe que lê a tabela de `VOCABULARIO.md` ou de `PACOTES.md` e devolve `record`s |
| amostra | tipo ou string plantada no teste, nunca no `src/` |

## Operações (use cases) e Pipeline (Minimal/Standard/Full)

| Operação | Comando | Resultado |
|---|---|---|
| compilar | `dotnet build app/dotnet/Bks.Engine.slnx` | 0 avisos, 0 erros |
| conferir | `dotnet test app/dotnet/Bks.Engine.slnx` | as sete guardas verdes, sem teste pulado |

## Integrações (TCP frames / filas / SEDA estágios)

Nenhuma.

## Fora de escopo

- Os da FEAT comum.
- Qualquer `PackageReference` em `Bks.Engine` ou `Bks.Engine.PostgreSql`: entram com as FEATs que os
  usam.
- `Bks.Engine.Auth.Http` e `Bks.Engine.SqlServer` [RN2].

## Critérios de aceite (verificáveis — viram goals do LOOP-4)

Acrescentam aos da FEAT comum, não os substituem.

- [ ] `dotnet build app/dotnet/Bks.Engine.slnx` termina com `0 Aviso(s)` e `0 Erro(s)`.
- [ ] `dotnet test app/dotnet/Bks.Engine.slnx` termina verde, com pelo menos 21 testes em
      `Architecture/` e nenhum pulado.
- [ ] Os três projetos têm `<TargetFramework>net10.0</TargetFramework>`; a solution é `.slnx`.
- [ ] `Directory.Build.props` fixa `Nullable`, `ImplicitUsings` desligado e `TreatWarningsAsErrors`.
- [ ] Nenhum `.cs` na raiz de `src/Bks.Engine/` nem de `src/Bks.Engine.PostgreSql/`.
- [ ] Um tipo de amostra público em `Bks.Engine.Internal.Sample` é recusado pela guarda de superfície;
      o mesmo em `Bks.Engine.Sessions` passa.
- [ ] Um `using OpenTelemetry.Trace;` plantado num arquivo de `Internal/` ou de `Sessions/` é recusado
      pela pureza de domínio; o mesmo em `Hosting/` passa.
- [ ] Um `using Npgsql;` plantado em `Bks.Engine` é recusado pela fronteira de transporte; um
      `using OpenTelemetry.Exporter;` em `Hosting/` passa.
- [ ] Uma interface de amostra com método `void` é recusada pela pureza de porta; com `Task` passa.
- [ ] Um `.csproj` de amostra com `FluentAssertions` é recusado pela baseline.
- [ ] Nenhum `.csproj` referencia `FluentAssertions`.
- [ ] `app/dotnet/README.md` e `app/dotnet/ARCHITECTURE.md` presentes.
