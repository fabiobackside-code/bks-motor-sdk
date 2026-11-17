# Test Spec — Guardas de arquitetura

**Feature:** F1.1 — guardas de arquitetura, primeira das quatro FEATs da F1
**Arquivo de feature:** `specs/features/FEAT-guardas-de-arquitetura.md` (Aprovada)
**Projeto:** bks-motor-sdk
**Status:** Aprovada
**Criado:** 2026-10-12
**Atualizado:** 2026-10-12 — E22, pelo ADR-037; E23, pelo ADR-038

---

## 1. Objetivo

Provar que as sete guardas funcionam antes de existir código do motor: cada uma recusa a violação
plantada, aceita o legítimo parecido e passa verde sobre o esqueleto. Também conferir que o esqueleto
compila limpo e gera um único pacote. Os cenários seguem os critérios de aceite da FEAT um a um. As
bordas vêm das regras 7 a 13 da FEAT, que são onde um detector erraria em silêncio.

**Convenção dos cenários.** "Plantado em `X/`" quer dizer que o detector recebe um arquivo C#
de amostra, em string no teste, com o caminho relativo `src/Bks.Engine/X/Sample.cs`. Nenhuma amostra
fica em `src/`.

## 2. Cenários Principais

### Cenário 1 — Build limpo

```gherkin
Given a solution app/dotnet/Bks.Engine.slnx com o esqueleto da FEAT
When  dotnet build app/dotnet/Bks.Engine.slnx é executado
Then  a saída termina com "0 Aviso(s)" e "0 Erro(s)"
```

**Critério de aceite coberto:** build com 0 avisos e 0 erros.

### Cenário 2 — Suíte verde, sem teste pulado

```gherkin
Given o esqueleto e as sete guardas em tests/Bks.Engine.Tests/Architecture/
When  dotnet test app/dotnet/Bks.Engine.slnx é executado
Then  todos os testes passam
And   nenhum teste é reportado como pulado
And   há pelo menos 21 testes em Architecture/
```

**Critério de aceite coberto:** `dotnet test` verde, 21 testes no mínimo, nenhum pulado.

### Cenário 3 — Inventário das sete guardas

```gherkin
Given o assembly de teste carregado
When  o teste de inventário lista os detectores de Architecture/ e os testes de cada um
Then  existem exatamente sete detectores
And   cada detector tem os três testes: "nenhuma violação", "detecta plantada" e "aceita legítimo"
```

**Critério de aceite coberto:** inventário de sete guardas com os três testes cada.

### Cenário 4 — Um único pacote com um único assembly

```gherkin
Given a solution compilada
When  dotnet pack app/dotnet/Bks.Engine.slnx é executado
Then  exatamente um .nupkg é gerado, com id Bks.Engine
And   o pacote contém um único assembly, Bks.Engine.dll
And   nenhum pacote é gerado para Bks.Engine.Tests
```

**Critério de aceite coberto:** `dotnet pack` gera exatamente um `.nupkg` com um único assembly.

### Cenário 5 — Solution e alvo

```gherkin
Given o repositório com app/dotnet/
When  a solution e os .csproj são lidos
Then  a solution é Bks.Engine.slnx, com dois projetos, Bks.Engine e Bks.Engine.Tests
And   os dois declaram <TargetFramework>net10.0</TargetFramework>, sem <TargetFrameworks>
```

**Critério de aceite coberto:** `.slnx` com dois projetos `net10.0`.

### Cenário 6 — Directory.Build.props

```gherkin
Given app/dotnet/Directory.Build.props
When  o arquivo é lido
Then  Nullable é "enable", ImplicitUsings é "disable" e TreatWarningsAsErrors é "true"
```

**Critério de aceite coberto:** `Directory.Build.props` com as três propriedades.

### Cenário 7 — Raiz do projeto vazia

```gherkin
Given src/Bks.Engine/
When  os arquivos .cs diretamente na raiz são listados
Then  a lista é vazia
```

**Critério de aceite coberto:** nenhum `.cs` na raiz de `src/Bks.Engine/`.

### Cenário 8 — Cada guarda recusa o plantado e aceita o legítimo

```gherkin
Given para cada uma das sete guardas, uma amostra que viola a regra e uma amostra parecida permitida
When  o detector da guarda é chamado com cada amostra
Then  a amostra que viola produz ao menos uma violação
And   a amostra permitida produz lista vazia
```

**Critério de aceite coberto:** para cada guarda, plantada recusada e legítima aceita.

### Cenário 9 — SDK do OpenTelemetry fora da composição

```gherkin
Given um arquivo com "using OpenTelemetry.Trace;" plantado em Sessions/
When  o detector de pureza de domínio inspeciona o arquivo
Then  a violação é reportada, nomeando o arquivo e o using
```

```gherkin
Given um arquivo com "using OpenTelemetry.Trace;" plantado em Internal/
When  o detector de pureza de domínio inspeciona o arquivo
Then  a violação é reportada
```

```gherkin
Given um arquivo com "using OpenTelemetry.Trace;" plantado em Hosting/
When  o detector de pureza de domínio inspeciona o arquivo
Then  nenhuma violação é reportada
```

**Critério de aceite coberto:** `using OpenTelemetry.Trace;` recusado em `Internal/` e `Sessions/`,
aceito em `Hosting/`.

### Cenário 10 — Driver de banco fora do adaptador

```gherkin
Given um arquivo com "using Npgsql;" plantado em Sessions/
When  o detector de fronteira de transporte inspeciona o arquivo
Then  a violação é reportada
```

```gherkin
Given um arquivo com "using Npgsql;" plantado em Hosting/
When  o detector de fronteira de transporte inspeciona o arquivo
Then  a violação é reportada
```

```gherkin
Given um arquivo com "using Npgsql;" plantado em Internal/Database/PostgreSql/
When  o detector de fronteira de transporte inspeciona o arquivo
Then  nenhuma violação é reportada
```

**Critério de aceite coberto:** `using Npgsql;` recusado em `Sessions/` e `Hosting/`, aceito em
`Internal/Database/PostgreSql/`.

### Cenário 11 — Abstração de cache fora do adaptador de cache

```gherkin
Given um arquivo com "using Microsoft.Extensions.Caching.Distributed;" plantado em Sessions/
When  o detector de pureza de domínio inspeciona o arquivo
Then  a violação é reportada
```

```gherkin
Given um arquivo com "using Microsoft.Extensions.Caching.Distributed;" plantado em Internal/Idempotency/Cache/
When  o detector de pureza de domínio inspeciona o arquivo
Then  nenhuma violação é reportada
```

**Critério de aceite coberto:** abstração de cache recusada em `Sessions/`, aceita em
`Internal/Idempotency/Cache/`.

### Cenário 12 — Adaptador de banco referenciado pelo núcleo

```gherkin
Given um arquivo com "using Bks.Engine.Internal.Database.PostgreSql;" plantado em Sessions/
When  o detector de fronteira de transporte inspeciona o arquivo
Then  a violação é reportada
```

```gherkin
Given um arquivo com "using Bks.Engine.Internal.Database.PostgreSql;" plantado em Hosting/
When  o detector de fronteira de transporte inspeciona o arquivo
Then  nenhuma violação é reportada
```

**Critério de aceite coberto:** referência ao adaptador recusada em `Sessions/`, aceita em
`Hosting/`.

### Cenário 13 — Nenhum banco na superfície

```gherkin
Given o assembly Bks.Engine compilado
When  os tipos exportados são listados por reflexão
Then  nenhum tem namespace contendo "PostgreSql" ou "Database"
```

**Critério de aceite coberto:** nenhum tipo exportado em namespace com `PostgreSql` ou `Database`.

### Cenário 14 — Exceção nomeada do exportador OTLP

```gherkin
Given um arquivo com "using OpenTelemetry.Exporter;" plantado em Hosting/
When  o detector de fronteira de transporte inspeciona o arquivo
Then  nenhuma violação é reportada
```

```gherkin
Given um arquivo com "using OpenTelemetry.Exporter;" plantado em Sessions/
When  o detector de fronteira de transporte inspeciona o arquivo
Then  a violação é reportada
```

**Critério de aceite coberto:** exportador aceito em `Hosting/`, recusado em `Sessions/`.

### Cenário 15 — Tipo público em área interna

```gherkin
Given o tipo de amostra público BksSample declarado no namespace Bks.Engine.Internal.Sample
When  o detector de superfície pública inspeciona o tipo
Then  a violação é reportada
```

```gherkin
Given o tipo de amostra público BksSample declarado no namespace Bks.Engine.Sessions
When  o detector de superfície pública inspeciona o tipo
Then  nenhuma violação é reportada
```

**Critério de aceite coberto:** público em `Internal.Sample` recusado; em `Sessions` aceito.

### Cenário 16 — Porta síncrona

```gherkin
Given uma interface de amostra em Extensibility com um método que devolve void
When  o detector de pureza de porta inspeciona a interface
Then  a violação é reportada, nomeando o método
```

```gherkin
Given a mesma interface com o método devolvendo Task
When  o detector de pureza de porta inspeciona a interface
Then  nenhuma violação é reportada
```

**Critério de aceite coberto:** método `void` recusado, `Task` aceito.

### Cenário 17 — FluentAssertions

```gherkin
Given um .csproj de amostra, em string, com PackageReference FluentAssertions
When  o detector de baseline de pacotes inspeciona o .csproj contra PACOTES.md
Then  a violação é reportada
```

```gherkin
Given os .csproj reais de app/dotnet/
When  o detector de baseline os inspeciona
Then  nenhum referencia FluentAssertions
```

**Critério de aceite coberto:** `FluentAssertions` recusado na amostra e ausente nos reais.

### Cenário 18 — Pacote sem linha na baseline

```gherkin
Given um .csproj de amostra de Bks.Engine com um PackageReference que não consta da lista de Bks.Engine em PACOTES.md
When  o detector de baseline inspeciona o .csproj
Then  a violação é reportada, nomeando o pacote e o projeto
```

**Critério de aceite coberto:** pacote sem linha em `PACOTES.md` reprova a baseline.

### Cenário 19 — Orçamento de comentário

```gherkin
Given um arquivo de amostra com um bloco de 6 linhas de "//"
When  o detector de orçamento de comentário inspeciona o arquivo
Then  a violação é reportada
```

```gherkin
Given um arquivo de amostra com o comentário "// 🔴 cuidado"
When  o detector de orçamento de comentário inspeciona o arquivo
Then  a violação é reportada
```

```gherkin
Given um arquivo de amostra com o comentário "// Ver ARCHITECTURE.md"
When  o detector de orçamento de comentário inspeciona o arquivo
Then  a violação é reportada
```

```gherkin
Given um arquivo de amostra com o comentário "// [ADR-001] decide isto"
When  o detector de orçamento de comentário inspeciona o arquivo
Then  a violação é reportada
```

```gherkin
Given um arquivo de amostra com um bloco de 5 linhas de "//" sem marca, ponteiro nem código de spec
When  o detector de orçamento de comentário inspeciona o arquivo
Then  nenhuma violação é reportada
```

```gherkin
Given um arquivo de amostra com os mesmos quatro textos recusados dentro de string literal, fora de comentário
When  o detector de orçamento de comentário inspeciona o arquivo
Then  nenhuma violação é reportada
```

**Critério de aceite coberto:** as quatro recusas de comentário, o bloco de 5 linhas aceito e o texto
fora de comentário aceito.

### Cenário 20 — VOCABULARIO.md nasce completo

```gherkin
Given o repositório depois da entrega
When  docs/canonical/VOCABULARIO.md é lido
Then  a tabela tem as colunas Papel, Tipo, Namespace e Estado
And   toda linha tem Estado "planejado"
And   todo tipo público nomeado no CONTEXT v12 e no PRD v9 tem uma linha
```

**Critério de aceite coberto:** `VOCABULARIO.md` com as quatro colunas, léxico completo, tudo
`planejado`.

### Cenário 21 — As quatro recusas do vocabulário

```gherkin
Given o tipo de amostra BksSampleAbsent exportado e um dicionário de amostra sem linha para ele
When  o detector de vocabulário confronta tipos e dicionário
Then  a violação "ausente do dicionário" é reportada
```

```gherkin
Given um dicionário de amostra com a linha "BksGhost" em estado "entregue" e nenhum tipo BksGhost exportado
When  o detector de vocabulário confronta tipos e dicionário
Then  a violação "entregue sem tipo" é reportada
```

```gherkin
Given o tipo de amostra BksEarly exportado e um dicionário de amostra com BksEarly em estado "planejado"
When  o detector de vocabulário confronta tipos e dicionário
Then  a violação "planejado já no código" é reportada
```

```gherkin
Given o tipo de amostra BksMoved exportado em Bks.Engine.Sessions e o dicionário de amostra com BksMoved em Bks.Engine.Hosting
When  o detector de vocabulário confronta tipos e dicionário
Then  a violação "namespace errado" é reportada
```

```gherkin
Given o tipo de amostra BksMatch exportado em Bks.Engine.Sessions e o dicionário de amostra com BksMatch "entregue" em Bks.Engine.Sessions
When  o detector de vocabulário confronta tipos e dicionário
Then  nenhuma violação é reportada
```

**Critério de aceite coberto:** as quatro recusas da guarda de vocabulário.

### Cenário 22 — PACOTES.md nasce completo

```gherkin
Given o repositório depois da entrega
When  docs/canonical/PACOTES.md é lido
Then  há uma lista para Bks.Engine e outra para Bks.Engine.Tests, com os pacotes da regra 14 da FEAT
And   há os quatro papéis de pasta, cada um com as pastas e as referências permitidas
And   há a exceção nomeada do exportador OTLP, restrita a Hosting/
And   nenhum pacote de SQL Server nem driver de Redis consta da lista
```

**Critério de aceite coberto:** `PACOTES.md` por projeto, com os quatro papéis e a exceção do OTLP.

### Cenário 23 — Nenhuma lista de regra no código de teste

```gherkin
Given os .cs de tests/Bks.Engine.Tests/Architecture/
When  o código é procurado pelos nomes de pacote e de namespace que PACOTES.md lista
Then  nenhum nome de pacote aprovado nem referência permitida por papel aparece como literal fora das amostras
And   as listas usadas pelos detectores vêm do leitor de documento
```

**Critério de aceite coberto:** vocabulário, pacotes e papéis só vêm dos documentos normativos.

### Cenário 24 — README e ARCHITECTURE

```gherkin
Given o repositório depois da entrega
When  app/dotnet/README.md e app/dotnet/ARCHITECTURE.md são lidos
Then  os dois existem
And   o README não contém "ADR-", "FEAT-", "TEST-", "TASK-" nem "CA-"
And   o ARCHITECTURE descreve as sete guardas e os quatro papéis de pasta
```

**Critério de aceite coberto:** README e ARCHITECTURE presentes; README sem ADR nem código de spec.

## 3. Cenários de Borda

A FEAT não tem tabela de borda própria. As bordas abaixo saem das regras 7 a 13 e da regra 16 da
FEAT, que fixam como cada detector decide.

| # | Situação | Entrada / Condição | Resultado esperado | Tipo |
|---|----------|-------------------|-------------------|------|
| E1 | Guarda sobre código vazio (regra 10) | `src/Bks.Engine/` só com pastas, sem `.cs`; nenhum tipo exportado | o teste "nenhuma violação" de cada guarda roda e passa; nenhum é pulado | Limite |
| E2 | Documento normativo ausente (regra 12) | o leitor não encontra `docs/canonical/PACOTES.md` ou `VOCABULARIO.md` ao subir a partir do assembly de teste | a guarda reprova com mensagem que nomeia o arquivo; não é pulada | Resiliência |
| E3 | Amostras fora do teste real (regra 9) | tipos em `Bks.Engine.Tests.Architecture.Samples` que violam as regras | o teste "nenhuma violação" das guardas de reflexão os ignora e passa | Validação |
| E4 | Bloco fechado por linha em branco (regra 11) | dois blocos de 3 linhas de `//` separados por uma linha em branco | nenhuma violação: são dois blocos de 3, não um de 6 | Limite |
| E5 | Bloco fechado por linha de código (regra 11) | 3 linhas de `//`, uma linha de código, 3 linhas de `//` | nenhuma violação | Limite |
| E6 | `///` conta como comentário (regra 11) | bloco de 6 linhas alternando `//` e `///` | violação de bloco acima de 5 linhas | Validação |
| E7 | Comentário indentado (regra 11) | bloco de 6 linhas de `//` precedidas de espaços | violação: o bloco é reconhecido depois do espaço | Validação |
| E8 | Marca de severidade, uma por uma (regra 11) | seis amostras, cada uma com uma das marcas 🔴 ⚠️ 🟡 ✅ 📌 ❌ | as seis são recusadas | Validação |
| E9 | Aridade genérica (regra 8) | tipo genérico de amostra `BksSampleResult<T>` exportado; dicionário com `BksSampleResult<T>` em estado `entregue` | nenhuma violação: `` BksSampleResult`1 `` normalizado bate com a linha | Validação |
| E10 | Membro público com material de chave (regra 8) | tipo de amostra público em `Bks.Engine.Sessions` com propriedade `byte[]` | a guarda de superfície recusa | Segurança |
| E11 | Membro público com tipo de criptografia (regra 8) | tipo de amostra público com parâmetro `System.Security.Cryptography.Aes` | a guarda de superfície recusa | Segurança |
| E12 | Tipo público sem prefixo `Bks` (regra 8) | tipo de amostra público `SampleWithoutPrefix` em `Bks.Engine.Sessions` | a guarda de superfície recusa | Validação |
| E23 | Interface pública sem prefixo `IBks` (regra 8, ADR-038) | interfaces de amostra públicas `ISamplePort` e `IBksSamplePort` em `Bks.Engine.Extensibility` | a guarda de superfície recusa `ISamplePort` e aceita `IBksSamplePort` | Validação |
| E13 | Porta com `ValueTask` (regra 8) | interface de amostra com método `ValueTask<int>` | a pureza de porta aceita | Validação |
| E14 | Porta com tipo de driver na assinatura (regra 8) | interface de amostra com parâmetro `Npgsql.NpgsqlConnection` e retorno `Task` | a pureza de porta recusa | Validação |
| E15 | HTTP em qualquer pasta (regra 8) | `using System.Net.Http;` plantado em `Hosting/` e em `Internal/Database/PostgreSql/` | a fronteira recusa nos dois | Validação |
| E16 | `System.Data.*` fora do adaptador (regra 7) | `using System.Data.Common;` plantado em `Internal/Pipeline/` | a fronteira recusa | Validação |
| E17 | Driver de cache não aprovado (regra 14) | `.csproj` de amostra de `Bks.Engine` com `StackExchange.Redis` | a baseline recusa | Validação |
| E18 | Versão fora do documento (regra 14) | `.csproj` de amostra com `JsonSchema.Net` em versão diferente da escrita em `PACOTES.md` | a baseline recusa e nomeia as duas versões | Validação |
| E19 | Papel mais longo vence (regra 7) | `using Npgsql;` em `Internal/Database/PostgreSql/Sub/Sample.cs` | aceito: o arquivo pertence ao papel do adaptador, não ao de `Internal/` | Limite |
| E20 | `using static` e alias (regra 8) | `using static Npgsql.NpgsqlConnection;` e `using Pg = Npgsql;` plantados em `Sessions/` | a fronteira recusa os dois | Segurança |
| E21 | Texto de spec dentro de string (regra 11) | `var s = "[ADR-001] Ver ARCHITECTURE.md";` | nenhuma violação de comentário | Validação |
| E22 | Arquivo fora de `src/Bks.Engine/` (regra 8, ADR-037) | `using Microsoft.AspNetCore.Builder;` e `using Npgsql;` num arquivo com caminho `app/dotnet/samples/Bks.Engine.Sample.Api/Program.cs` | pureza de domínio e fronteira de transporte não o inspecionam: nenhuma violação | Limite |

## 4. Cenários Fora de Escopo

| Caso | Motivo para não testar aqui |
|------|-----------------------------|
| Orçamento de comentário e vocabulário sobre `app/sql/` | entram com a FEAT do esquema SQL |
| Comportamento de runtime: sessão, pipeline, erros, portas, idempotência | não há código do motor nesta FEAT; FEATs seguintes da F1 e a F2 |
| A chave `BksDatabase` e a `BksIdempotencyMode` existirem no código | nascem na FEAT de composição e sessão |
| Integração com PostgreSQL por Testcontainers | não há acesso a banco nesta FEAT; o pacote só entra no `.csproj` com a FEAT que o usa |
| Publicação do pacote no registro | F5; aqui só se confere o `pack` |
| Identificador em português | não é uma das sete guardas; o NF4 é conferido por revisão |
| SQL Server e o papel do adaptador dele | F6 |

## 5. Pré-condições de Ambiente

- SDK do .NET 10 instalado; `dotnet --version` começa com `10.`.
- Execução a partir da raiz do repositório, para que o leitor ache `docs/canonical/` subindo a partir
  do assembly de teste.
- Versões de `xunit.v3`, `xunit.runner.visualstudio` e `Microsoft.NET.Test.Sdk` aprovadas pelo autor e
  escritas em `PACOTES.md` **antes** de entrar no `.csproj` — passo da primeira TASK.
- Sem banco, sem rede, sem contêiner.

## 6. Rastreabilidade

- **Feature:** `specs/features/FEAT-guardas-de-arquitetura.md` — critérios de aceite, origem dos
  cenários 1 a 24.
- **Feature:** `specs/features/FEAT-guardas-de-arquitetura.md` — regras 7 a 16, origem das bordas
  E1 a E23.
- **PRD:** `docs/canonical/PRD-bks-motor-sdk.md` (v9) — NF1, NF2, NF3, NF5, NF12, NF16 a NF21, NF25;
  RN1 a RN5, RN29 a RN34, RN39, RN41; §9, F1.
- **Contexto:** `docs/canonical/CONTEXT.md` (v12) — § A plataforma, § Vocabulário normativo e guardas.
