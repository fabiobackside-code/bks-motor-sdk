# FEAT-guardas-de-arquitetura

**Bounded Context:** Qualidade do componente — guardas de arquitetura executáveis
**Status:** Concluída em 2026-10-28 — TASKs 001 a 028; `0 Aviso(s)`, `total: 112 · falhou: 0 · ignorados: 0`, um `.nupkg`
**Projeto:** bks-motor-sdk
**Fase do PRD:** marco `F1`, primeira das seis FEATs do release 1.0.0: guardas → composição e sessão →
esquema SQL → transação → telemetria → publicação e documentação
**Baseado em:** `docs/canonical/PRD-bks-motor-sdk.md` (v10), `docs/canonical/CONTEXT.md` (v14)
**Padrão de implementação:** [ALT-4] UtilityScript — a FEAT entrega teste e esqueleto, sem fluxo de negócio
**Criado:** 2026-10-07
**Histórico:** aprovada em 2026-10-12 — funde a comum e a derivada .NET da v1, ajustada pelo ADR-035; volta a rascunho no mesmo dia pelo ADR-036 (papel do adaptador de cache, `Internal/Pipeline/` e `Internal/Idempotency/`, pacote de cache na baseline) e é reaprovada em seguida; recebe o alcance das guardas do ADR-037 e o prefixo `IBks` de interface do ADR-038; em 2026-10-28, sai o papel do adaptador de cache (idempotência pelo tipo do executor), `Internal/` passa ao layout de uma pergunta por pasta e entram as três guardas do release, aprovadas pelo autor: são dez

---

## Objetivo

Antes de existir código do motor, o componente ganha a solution .NET 10, **um único projeto
publicável** e o projeto de teste, e as **dez guardas de arquitetura**, lendo **dois documentos
normativos** que nascem nesta FEAT. A regra passa a viver onde o trabalho é conferido: toda FEAT
seguinte é escrita com as guardas já ativas, e uma violação quebra o teste desde o primeiro tipo
público.

Cobre do PRD v10 `NF1`, `NF2`, `NF3`, `NF5`, `NF12`, `NF16` a `NF21`, `NF34` e `NF36`, mais `RN41` e
`RN45`, e prepara o terreno para os requisitos funcionais sem implementar nenhum deles.

## Regras de negócio

O motor não tem regra de negócio própria. As regras abaixo são do **contrato de qualidade** do
componente.

### Esqueleto

1. **Layout** [RN1, RN3, ADR-033, ADR-035]:

   ```
   app/dotnet/
     Bks.Engine.slnx
     Directory.Build.props
     README.md
     ARCHITECTURE.md
     src/
       Bks.Engine/                 Hosting/ Diagnostics/ Sessions/ Sessions/Results/
                                   Sessions/Transactions/ Extensibility/
                                   Internal/Session/  Internal/Pipeline/  Internal/Contract/
                                   Internal/Ports/    Internal/Domain/
                                   Internal/Database/PostgreSql/
     tests/
       Bks.Engine.Tests/
         Architecture/
         PublicApi/                Bks.Engine.publicapi.txt
   ```

2. **Um projeto publicável, um assembly, um pacote: `Bks.Engine`** [ADR-033]. O projeto de teste
   declara `IsPackable` falso e referencia `Bks.Engine`.
3. **`net10.0` nos dois projetos, sem multi-targeting; solution `.slnx`** [RN1].
4. **`Directory.Build.props`** fixa `Nullable` habilitado, `ImplicitUsings` desabilitado e
   `TreatWarningsAsErrors`. "Build limpo, sem warning" (PRD §10, forma .NET) vira regra de compilação, e
   não de revisão. `ImplicitUsings` desligado deixa toda dependência visível no `using`, que é o que as
   guardas de pureza leem.
5. **A pasta é o namespace**, e a raiz de `src/Bks.Engine/` não tem arquivo `.cs` [RN3, NF5].
   `Internal/` responde uma pergunta por pasta: como a sessão abre (`Session`), o que roda em cada
   etapa (`Pipeline`), o que o catálogo confere (`Contract`), o que a suíte dubla (`Ports`), o que é
   puro (`Domain`), e todo SQL e todo driver (`Database/{Banco}`). A árvore de `tests/` espelha a de
   `src/`.
6. **As áreas públicas são as seis do ADR-018**: `Hosting`, `Diagnostics`, `Sessions`,
   `Sessions.Results`, `Sessions.Transactions` e `Extensibility`. Tudo o que não é público fica em
   `Internal/`, inclusive o adaptador de banco [ADR-035]. O banco não aparece na superfície, salvo na
   chave de configuração, que nasce com a FEAT de composição.

### Os papéis do código

7. **Cada pasta de `Bks.Engine` tem um papel, e o papel diz o que ela pode referenciar** [NF2,
   ADR-022, ADR-033, ADR-035]. A lista de cada papel vive em `PACOTES.md`:

   | Papel | Pastas | Referencia |
   |---|---|---|
   | código que executa transação | todas, exceto `Hosting/**` e `Internal/Database/**` | `System.*` (com a API de `System.Diagnostics`), `JsonSchema.Net` e `Bks.Engine.*`, menos `Bks.Engine.Internal.Database.*` |
   | composição | `Hosting/**` | o do papel acima, mais `OpenTelemetry.*`, `Microsoft.Extensions.*` e `Bks.Engine.Internal.Database.*` [ADR-031] |
   | adaptador PostgreSQL | `Internal/Database/PostgreSql/**` | o do primeiro papel, mais `Npgsql`, `Dapper` e `System.Data.*` |

   Banco novo ganha papel próprio, com o driver dele, confinado à sua pasta. Não há papel de cache: o
   motor fala com o cache só pela porta pública, e o adaptador é do consumidor.

### As dez guardas

8. **As dez guardas vivem em `Architecture/` do projeto de teste** [NF17, ADR-018]. As guardas de código
   inspecionam só `src/Bks.Engine/`; a baseline de pacotes inspeciona todo `.csproj` [RN41, ADR-037]:

   | Guarda | Inspeciona | Recusa |
   |---|---|---|
   | pureza de domínio | diretivas `using` dos `.cs` de cada pasta de `Bks.Engine` | `using` fora da lista do papel da pasta (regra 7) [NF1, NF2, ADR-022] |
   | fronteira de transporte | diretivas `using` de todo `Bks.Engine/**` | `System.Net.Http` e `Microsoft.AspNetCore.*` em qualquer pasta; driver de banco (`Npgsql`, `Dapper`, `System.Data.*`) fora da pasta do papel que o permite; `Bks.Engine.Internal.Database.*` fora de `Internal/Database/**` e `Hosting/**`. `OpenTelemetry.Exporter.*` é aceito só em `Hosting/**`, a exceção nomeada [NF1, ADR-020, ADR-033, ADR-035] |
   | pureza de porta | interfaces públicas de `Bks.Engine.Extensibility`, por reflexão | método que não devolve `Task`, `Task<T>`, `ValueTask` ou `ValueTask<T>`; parâmetro ou retorno de namespace de transporte ou de driver |
   | superfície pública | tipos exportados de `Bks.Engine`, por reflexão | namespace fora das seis áreas públicas; namespace `Bks.Engine.Internal.*`; tipo sem prefixo `Bks`, ou interface sem prefixo `IBks` [NF3, ADR-038]; membro público que expõe `byte[]`, `System.Security.Cryptography.*` ou tipo de transporte ou de driver [NF5] |
   | baseline de pacotes | `PackageReference` de cada `.csproj` | pacote fora da lista do projeto em `PACOTES.md` [NF21] |
   | orçamento de comentário | linhas `//` e `///` dos `.cs` de `src/` | bloco acima de 5 linhas; marca de severidade; ponteiro para documento ("Ver ARCHITECTURE.md", "Ver README", "See ARCHITECTURE"); código de spec (`[ADR-xxx]`, `CA-xx`, `TASK-xxx`, nome de fase) [NF20, ADR-021] |
   | vocabulário | tipos exportados por reflexão, contra `VOCABULARIO.md` | as quatro recusas da regra 13; a aridade genérica é normalizada (`` BksResult`1 `` = `BksResult<T>`) [NF16, NF19] |
   | superfície aprovada | membros públicos de `Bks.Engine`, por reflexão, contra `PublicApi/Bks.Engine.publicapi.txt`, e o XML de documentação do assembly | as três recusas da regra 19 (`NF34`, `RN45`) |
   | tipo interno no lugar | tipos de topo não públicos de `Bks.Engine`, por reflexão | tipo `internal` de topo fora de `Bks.Engine.Internal.*`; tipo gerado pelo compilador não conta (`NF36`) |
   | espelho da suíte | pastas de `tests/Bks.Engine.Tests/Internal/` contra as de `src/Bks.Engine/Internal/` | pasta de teste sem a pasta par em `src/` (`NF36`) |

9. **Cada guarda é um detector mais três testes** [NF18]. O detector é uma função estática que recebe
   o que inspecionar e devolve a lista de violações:
   - **nenhuma violação existe** no código real do componente;
   - **detecta a violação plantada**: uma amostra que viola a regra é recusada;
   - **aceita o legítimo**: uma amostra parecida, mas permitida, passa.

   As amostras são texto C# em string no próprio teste, para as guardas de fonte, e tipos no namespace
   `Bks.Engine.Tests.Architecture.Samples`, para as de reflexão; o teste "nenhuma violação" exclui esse
   namespace. Uma guarda sem o segundo teste passa verde para sempre, mesmo quebrada. Uma sem o
   terceiro vira ruído e acaba desligada.

10. **A guarda sobre código vazio é verde, não pulada.** Nesta FEAT o motor ainda não tem tipos: o teste
    "nenhuma violação existe" roda e passa sobre o esqueleto. A lista aprovada nasce vazia, e
    `tests/Bks.Engine.Tests/Internal/` ainda não existe.
11. **Bloco de comentário** é a sequência de linhas consecutivas iniciadas por `//` ou `///`, depois de
    espaço. Linha em branco ou de código fecha o bloco. Texto dentro de string literal não é
    comentário. **Marcas de severidade recusadas:** 🔴 ⚠️ 🟡 ✅ 📌 ❌. Essa lista e os padrões de
    ponteiro e de código de spec moram no detector: são regra fixa do perfil e não variam por projeto.
    São as únicas listas de regra fora dos documentos.

### Os documentos normativos

12. **A fonte da verdade é o documento, não o teste** [NF19]. O vocabulário, os pacotes por projeto, as
    referências por papel e a exceção nomeada são lidos do documento; o teste não carrega cópia deles.
    Os documentos são achados subindo do diretório do assembly de teste até `docs/canonical/`.
    Documento ausente reprova a guarda; não a pula.
13. **`docs/canonical/VOCABULARIO.md` — o dicionário.** Uma linha por tipo público, com as colunas
    `Papel`, `Tipo`, `Namespace` e `Estado` [NF16]. Nasce com o léxico que o CONTEXT v12 e o PRD v9
    já fixaram, todas as linhas `planejado`. A guarda confere:

    | Situação | Resultado |
    |---|---|
    | tipo público no código, ausente do dicionário | recusa |
    | linha `entregue`, sem o tipo no código | recusa |
    | linha `planejado`, com o tipo já no código | recusa — a FEAT que entrega o tipo vira a linha para `entregue` |
    | tipo público no namespace errado | recusa |

    Membro de tipo não entra no dicionário.

14. **`docs/canonical/PACOTES.md` — a baseline.** Lista, para `Bks.Engine` e `Bks.Engine.Tests`
    [NF21]:
    - os pacotes aprovados, com versão onde já foi decidida;
    - as referências permitidas por papel (regra 7);
    - a exceção nomeada do exportador OTLP [ADR-020].

    Nasce com a lista aprovada completa da F1, mesmo sem uso ainda:
    - `Bks.Engine`: os três do OpenTelemetry `1.19.1` [RN25], `JsonSchema.Net` [RN19],
      `Microsoft.Extensions.DependencyInjection.Abstractions` e `Microsoft.Extensions.Options`
      [ADR-031], `Dapper` e `Npgsql` [RN18, ADR-033]. Nenhum pacote de SQL Server na F1 [ADR-035];
      nenhum pacote de cache, nem `Microsoft.Extensions.Caching.Abstractions` nem driver de Redis, que
      ficam na seção de proibidos;
    - `Bks.Engine.Tests`: `xunit.v3`, `xunit.runner.visualstudio`, `Microsoft.NET.Test.Sdk` e
      `Testcontainers.PostgreSql` [RN29, RN30].

    Versão ainda não decidida fica como "a fixar na FEAT que o usa", e o pacote só entra no `.csproj`
    com a versão escrita no documento. Pacote novo entra no documento **antes** de entrar no projeto,
    com aprovação do autor.

15. **Os documentos acompanham o código.** Toda FEAT seguinte que cria tipo público ou pacote atualiza
    `VOCABULARIO.md` ou `PACOTES.md` na mesma entrega; a guarda reprova se não atualizar.

### Pacotes desta FEAT

16. **Só o projeto de teste ganha `PackageReference` nesta FEAT**: `xunit.v3`,
    `xunit.runner.visualstudio` e `Microsoft.NET.Test.Sdk` [RN29]. As versões são fixadas na TASK, com
    aprovação, e entram em `PACOTES.md` junto. **FluentAssertions é proibido** [RN29].

### Entrega

17. **`app/dotnet/README.md` e `app/dotnet/ARCHITECTURE.md` existem** [NF12]. O README descreve a
    estrutura e o papel de cada área, sem citar ADR, spec nem código SDD; o ARCHITECTURE registra as
    dez guardas, os papéis e o porquê de cada um, citando ADR.
18. **Nenhum código de produção do motor nesta FEAT.** Nada de sessão, pipeline, erro ou porta: só o
    esqueleto, as guardas e os documentos.

### A superfície aprovada

19. **A lista aprovada é um arquivo de texto**, `tests/Bks.Engine.Tests/PublicApi/Bks.Engine.publicapi.txt`,
    uma linha por membro público, ordenada, na forma que o detector gera por reflexão: namespace, tipo e
    assinatura do membro. A guarda recusa:
    - membro público no assembly, ausente da lista;
    - linha da lista sem membro no assembly;
    - membro público sem documentação no XML do assembly.

    A lista é mudada à mão, na mesma entrega que muda a superfície: a diferença aparece na revisão. O
    detector não regrava o arquivo. `Bks.Engine` gera o XML de documentação, ligado no `.csproj`.

### Códigos de erro

Esta FEAT não produz erro em tempo de execução: guarda reprova teste, não devolve código ao
consumidor. Nenhum código é fixado aqui.

## Entidades e Value Objects

Nenhuma entidade de domínio. Os artefatos desta FEAT são:

| Artefato | Forma |
|---|---|
| dicionário de vocabulário | `docs/canonical/VOCABULARIO.md`, regra 13 |
| baseline de pacotes | `docs/canonical/PACOTES.md`, regra 14 |
| detector | classe estática `internal` por guarda em `Architecture/`, com um método que devolve `IReadOnlyList<string>` de violações |
| leitor de documento | classe que lê a tabela de `VOCABULARIO.md` ou de `PACOTES.md` e devolve `record`s |
| amostra | tipo ou string plantada no teste, nunca no `src/` |
| lista aprovada da superfície | `tests/Bks.Engine.Tests/PublicApi/Bks.Engine.publicapi.txt`, regra 19 |

## Operações (use cases) e Pipeline (Minimal/Standard/Full)

Não há operação de runtime nem pipeline: a FEAT entrega teste.

| Operação | Comando | Resultado |
|---|---|---|
| compilar | `dotnet build app/dotnet/Bks.Engine.slnx` | 0 avisos, 0 erros |
| conferir | `dotnet test app/dotnet/Bks.Engine.slnx` | as dez guardas verdes, sem teste pulado |
| empacotar | `dotnet pack app/dotnet/Bks.Engine.slnx` | um único `.nupkg`, o `Bks.Engine` |
| acrescentar tipo público | FEAT seguinte | a guarda de vocabulário exige a linha `entregue` |
| acrescentar pacote | FEAT seguinte | a guarda de baseline exige a linha em `PACOTES.md` |
| acrescentar membro público | FEAT seguinte | a superfície aprovada exige a linha na lista e a documentação XML |

## Integrações (TCP frames / filas / SEDA estágios)

Nenhuma. As guardas leem arquivo do repositório e inspecionam o componente; não há banco, rede nem
fila.

## Fora de escopo

- **Código do motor**: sessão, configuração, pipeline, erros, portas — FEATs seguintes da F1.
- **Qualquer `PackageReference` em `Bks.Engine`**: entra com a FEAT que o usa.
- **Scripts SQL**: o orçamento de comentário e o vocabulário sobre `app/sql/` entram com a FEAT do
  esquema SQL.
- **SQL Server**: fase própria depois da F1 — valor no enum, adaptador em
  `Internal/Database/SqlServer/`, pacotes e scripts [ADR-035].
- **Adaptador da API-ACL**: entra quando existir, dentro do mesmo assembly [ADR-033].
- **A chave `BksDatabase`**: nasce na FEAT de composição e sessão. Não há modo de idempotência
  configurável: a idempotência vem do tipo do executor.
- **A API de exemplo** (`app/dotnet/samples/Bks.Engine.Sample.Api`): nasce na FEAT de composição e
  sessão, com a linha dela em `PACOTES.md` [RN40, ADR-037].
- **Publicação do pacote no registro**: FEAT de publicação. Esta FEAT só confere que o `pack` gera um
  pacote.
- **Guarda de idioma** (identificador em português): não é uma das dez; o NF4 é conferido por
  revisão.

## Critérios de aceite (verificáveis — viram goals do LOOP-4)

- [x] `dotnet build app/dotnet/Bks.Engine.slnx` termina com `0 Aviso(s)` e `0 Erro(s)`.
- [x] `dotnet test app/dotnet/Bks.Engine.slnx` termina verde, com pelo menos 30 testes em
      `Architecture/` e nenhum pulado; o inventário confere dez guardas, cada uma com os três testes.
- [x] `dotnet pack app/dotnet/Bks.Engine.slnx` gera exatamente um `.nupkg`, `Bks.Engine`, e ele contém
      um único assembly.
- [x] A solution é `.slnx`, com dois projetos, ambos com `<TargetFramework>net10.0</TargetFramework>`.
- [x] `Directory.Build.props` fixa `Nullable`, `ImplicitUsings` desligado e `TreatWarningsAsErrors`.
- [x] Nenhum `.cs` na raiz de `src/Bks.Engine/`.
- [x] Para cada guarda, a amostra plantada que viola a regra é recusada, e a amostra legítima passa.
- [x] Um `using OpenTelemetry.Trace;` plantado em `Internal/` ou em `Sessions/` é recusado pela pureza
      de domínio; o mesmo em `Hosting/` passa.
- [x] Um `using Npgsql;` plantado em `Sessions/` ou em `Hosting/` é recusado pela fronteira de
      transporte; o mesmo em `Internal/Database/PostgreSql/` passa.
- [x] Um `using Microsoft.Extensions.Caching.Distributed;` plantado em `Sessions/`, em `Internal/` ou
      em `Internal/Database/PostgreSql/` é recusado pela pureza de domínio: nenhum papel o permite.
- [x] `src/Bks.Engine/Internal/` tem `Session/`, `Pipeline/`, `Contract/`, `Ports/`, `Domain/` e
      `Database/PostgreSql/`, e não tem `Idempotency/`.
- [x] Um `using Bks.Engine.Internal.Database.PostgreSql;` plantado em `Sessions/` é recusado pela
      fronteira de transporte; o mesmo em `Hosting/` passa.
- [x] Nenhum tipo exportado de `Bks.Engine` está em namespace com `PostgreSql` ou `Database`.
- [x] Um `using OpenTelemetry.Exporter;` em `Hosting/` passa pela fronteira de transporte; em
      `Sessions/` é recusado.
- [x] Um tipo de amostra público em `Bks.Engine.Internal.Sample` é recusado pela guarda de superfície;
      o mesmo em `Bks.Engine.Sessions` passa.
- [x] Uma interface de amostra com método `void` é recusada pela pureza de porta; com `Task` passa.
- [x] Um `.csproj` de amostra com `FluentAssertions` é recusado pela baseline; nenhum `.csproj` real o
      referencia.
- [x] Um pacote acrescentado a um projeto sem linha em `PACOTES.md` faz a guarda de baseline falhar.
- [x] Um comentário de 6 linhas, um com marca de severidade, um com "Ver ARCHITECTURE.md" e um com
      `[ADR-001]` são recusados; um bloco de 5 linhas sem nada disso passa; o mesmo texto fora de
      comentário passa.
- [x] `docs/canonical/VOCABULARIO.md` existe, com as colunas `Papel`, `Tipo`, `Namespace` e `Estado`,
      todo o léxico do CONTEXT v12 e do PRD v9, todas as linhas `planejado`.
- [x] A guarda de vocabulário recusa: tipo público ausente; linha `entregue` sem tipo no código; linha
      `planejado` com tipo no código; tipo no namespace errado.
- [x] `docs/canonical/PACOTES.md` existe, para `Bks.Engine` e `Bks.Engine.Tests`, com os três papéis e
      a exceção nomeada do OTLP.
- [x] A superfície aprovada recusa: membro público de amostra ausente da lista; linha da lista sem
      membro; membro público de amostra sem documentação XML. Com a lista e a documentação em dia, passa.
- [x] Um tipo `internal` de topo de amostra em `Bks.Engine.Sessions` é recusado pela guarda de tipo
      interno; o mesmo em `Bks.Engine.Internal.Session` passa.
- [x] Uma pasta de teste `Internal/Sample/` sem par em `src/Bks.Engine/Internal/` é recusada pelo
      espelho da suíte; `Internal/Session/`, que tem par, passa.
- [x] Nenhuma lista de regra duplicada no código de teste: vocabulário, pacotes e referências por papel
      vêm só dos documentos normativos.
- [x] `app/dotnet/README.md` e `app/dotnet/ARCHITECTURE.md` presentes; o README sem ADR nem código de
      spec.

## Tasks desta Feature

| ID | Descrição | Método semântico | Tipo | Dependência |
|----|-----------|------------------|------|-------------|
| TASK-001 | Fixar a baseline de pacotes | n/a | Setup | nenhuma |
| TASK-002 | Criar o vocabulário normativo | n/a | Setup | nenhuma |
| TASK-003 | Criar o esqueleto da solution | n/a | Setup | TASK-001 |
| TASK-004 | Testar o leitor de documentos | n/a | Teste | TASK-002, TASK-003 |
| TASK-005 | Implementar o leitor de documentos | n/a | Implementação | TASK-004 |
| TASK-022 | Ajustar o esqueleto ao layout de `Internal/` e criar a lista aprovada vazia | n/a | Setup | TASK-005 |
| TASK-006 | Testar a guarda de pureza de domínio | n/a | Teste | TASK-022 |
| TASK-007 | Implementar a guarda de pureza de domínio | n/a | Implementação | TASK-006 |
| TASK-008 | Testar a guarda de fronteira de transporte | n/a | Teste | TASK-005 |
| TASK-009 | Implementar a guarda de fronteira de transporte | n/a | Implementação | TASK-008 |
| TASK-010 | Testar a guarda de pureza de porta | n/a | Teste | TASK-005 |
| TASK-011 | Implementar a guarda de pureza de porta | n/a | Implementação | TASK-010 |
| TASK-012 | Testar a guarda de superfície pública | n/a | Teste | TASK-005 |
| TASK-013 | Implementar a guarda de superfície pública | n/a | Implementação | TASK-012 |
| TASK-014 | Testar a guarda de baseline de pacotes | n/a | Teste | TASK-005 |
| TASK-015 | Implementar a guarda de baseline de pacotes | n/a | Implementação | TASK-014 |
| TASK-016 | Testar a guarda de orçamento de comentário | n/a | Teste | TASK-005 |
| TASK-017 | Implementar a guarda de orçamento de comentário | n/a | Implementação | TASK-016 |
| TASK-018 | Testar a guarda de vocabulário | n/a | Teste | TASK-005 |
| TASK-019 | Implementar a guarda de vocabulário | n/a | Implementação | TASK-018 |
| TASK-023 | Testar a guarda de superfície aprovada | n/a | Teste | TASK-022 |
| TASK-024 | Implementar a guarda de superfície aprovada | n/a | Implementação | TASK-023 |
| TASK-025 | Testar a guarda de tipo interno no lugar | n/a | Teste | TASK-022 |
| TASK-026 | Implementar a guarda de tipo interno no lugar | n/a | Implementação | TASK-025 |
| TASK-027 | Testar a guarda de espelho da suíte | n/a | Teste | TASK-022 |
| TASK-028 | Implementar a guarda de espelho da suíte | n/a | Implementação | TASK-027 |
| TASK-020 | Testar o inventário das guardas | n/a | Teste | TASK-007, TASK-009, TASK-011, TASK-013, TASK-015, TASK-017, TASK-019, TASK-024, TASK-026, TASK-028 |
| TASK-021 | Documentar README e ARCHITECTURE | n/a | Documentação | TASK-020 |
