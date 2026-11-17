# FEAT-guardas-de-arquitetura-go

**Bounded Context:** Qualidade do componente — guardas de arquitetura executáveis
**Status:** Rascunho
**Projeto:** bks-motor-sdk
**Documento:** derivado Go de `FEAT-guardas-de-arquitetura.md`. Aqui está a **forma**; o comportamento
e os critérios comuns estão lá e valem inteiros [ADR-012]
**Baseado em:** `docs/canonical/PRD-bks-motor-sdk-go.md` (v4), `docs/canonical/PRD-bks-motor-sdk.md` (v6)
**Ordem:** segunda fatia da F1 — parte da FEAT comum, não do código C#, depois que a fatia .NET fechar
verde [ADR-008]
**Criado:** 2026-10-07

---

## Objetivo

Criar os módulos Go da F1 em `app/go/`, com as sete guardas em `architecture_test.go`, lendo os
mesmos `VOCABULARIO.md` e `PACOTES.md` da fatia .NET.

## Regras de negócio

### Repositório e módulos

1. **O código Go é trabalhado em `app/go/` deste repositório e publicado num repositório só Go**, por
   `git subtree split --prefix=app/go`. O consumidor Go não baixa .NET, specs nem docs. Decisão do autor
   em 2026-10-07; o mecanismo é o do ADR-055 NQ. A publicação é da F5.
2. **Caminho provisório do módulo: `gitlab.com/backside/bksengine`**, até a F5 fechar a Q1 e a QG1.
   Trocar antes de publicar é busca e troca.
3. **Layout** [RG1, RG2]:

   ```
   app/go/                        raiz do repositório publicado
     go.mod                       module gitlab.com/backside/bksengine · go 1.26
     README.md
     ARCHITECTURE.md
     doc.go                       package bksengine
     architecture_test.go
     telemetry/                   package telemetry, no mesmo módulo
     internal/
     pgsql/
       go.mod                     module gitlab.com/backside/bksengine/pgsql · go 1.26
   ```

   O submódulo `pgsql` tem versão própria; a tag dele é `pgsql/vX.Y.Z`. `authhttp` entra quando a
   API-ACL existir.

4. **`go 1.26` nos dois `go.mod`** [RG5].

5. **A raiz do módulo é o pacote `bksengine`.** A regra "raiz sem código" do .NET [RN3] não tem par
   aqui: em Go o pacote raiz **é** a área pública, e o `doc.go` é o único arquivo dela nesta FEAT. É
   ajuste de forma, sem efeito no comportamento [NF5].

### As guardas — forma Go

6. **Cada guarda é um detector mais três testes** [RG27, RG30]. O detector é função não exportada de
   `architecture_test.go` (ou de arquivo `_test.go` irmão) que recebe o que inspecionar e devolve as
   violações. As amostras plantadas são código Go em string, analisado por `go/parser`; nenhuma vai
   para fora de arquivo `_test.go`.

7. **Só biblioteca padrão nas guardas** [RG26]: `testing`, `go/parser`, `go/ast` e `go/token`. O
   `go.mod` é lido por análise de linha das diretivas `require`, e não por `golang.org/x/mod/modfile`,
   para não acrescentar dependência. Fecha a QG3: o mecanismo da guarda de vocabulário é AST.

8. **Como cada guarda inspeciona:**

   | Guarda | Inspeciona | Recusa |
   |---|---|---|
   | pureza de domínio | `import` de cada arquivo de `bksengine` e `internal/` | import fora da lista "código que executa transação" de `PACOTES.md`: biblioteca padrão, `go.opentelemetry.io/otel`, `/otel/trace`, `/otel/metric` e `github.com/santhosh-tekuri/jsonschema/v6`. `go.opentelemetry.io/otel/sdk/...` e o exportador OTLP só em `telemetry/` [RG4, ADR-022] |
   | fronteira de transporte | `import` de `bksengine`, `internal/` e `telemetry/` | os imports de transporte e driver listados em `PACOTES.md`: `net/http`, `database/sql`, `github.com/jackc/pgx/...`. O exportador OTLP é aceito só em `telemetry/`, a exceção nomeada [NF1, ADR-020] |
   | pureza de porta | interfaces exportadas de `bksengine` que o dicionário marca com papel "porta" | método cujo primeiro parâmetro não é `context.Context` [RG24]; parâmetro ou retorno de pacote proibido pela fronteira de transporte |
   | superfície pública | declarações exportadas dos pacotes do componente | tipo exportado fora de `bksengine`, `telemetry` e `pgsql`; `[]byte` ou `crypto/...` em assinatura exportada; identificador exportado que repete o prefixo (`bksengine.BksX`) [RG3] |
   | baseline de pacotes | diretivas `require` de cada `go.mod` | módulo fora da lista do módulo em `PACOTES.md` [NF21] |
   | orçamento de comentário | grupos de comentário (`ast.CommentGroup`) dos `.go` que não são `_test.go` | as quatro recusas da FEAT comum [RG29] |
   | vocabulário | tipos exportados por AST, contra a coluna `Go` de `VOCABULARIO.md` | as quatro recusas da regra 6 comum [RG28] |

9. **Bloco de comentário** é o `ast.CommentGroup`: linhas `//` consecutivas, ou um `/* */`. O teto de 5
   linhas vale também para o comentário de pacote. As marcas de severidade e os padrões de ponteiro e
   de código de spec são os mesmos da fatia .NET, fixos no detector.

10. **Os documentos são achados subindo a partir do diretório do teste** até `docs/canonical/`.
    Documento ausente reprova a guarda; nenhuma guarda se pula. No repositório publicado por subtree,
    a F5 copia `VOCABULARIO.md` e `PACOTES.md` para dentro de `app/go/`, e a busca os acha ali.
    Decisão do autor em 2026-10-09.

### Pacotes desta FEAT

11. **Nenhum `require` nesta FEAT.** As guardas usam só a biblioteca padrão. `PACOTES.md` nasce com a
    lista aprovada da F1 Go, sem uso ainda:
    - `gitlab.com/backside/bksengine`: `go.opentelemetry.io/otel`, `otel/trace`, `otel/metric`,
      `github.com/santhosh-tekuri/jsonschema/v6`; em `telemetry/`, o SDK do OpenTelemetry e o
      exportador OTLP, a fixar na FEAT da telemetria [RG4, RG22];
    - `gitlab.com/backside/bksengine/pgsql`: `github.com/jackc/pgx/v5`.

    O pacote de teste de integração fica para a QG2.

## Entidades e Value Objects

| Artefato | Forma |
|---|---|
| detector | `func detectX(...) []string`, não exportada, em arquivo `_test.go` |
| leitor de documento | função de teste que lê a tabela de `VOCABULARIO.md` ou de `PACOTES.md` e devolve slice de struct |
| amostra | código Go em string literal, analisado por `go/parser.ParseFile` |

## Operações (use cases) e Pipeline (Minimal/Standard/Full)

| Operação | Comando, em `app/go/` | Resultado |
|---|---|---|
| compilar | `go build ./...` e, em `pgsql/`, `go build ./...` | limpo |
| analisar | `go vet ./...` | sem apontamento |
| conferir | `go test ./...` | as sete guardas verdes, sem `t.Skip` |

## Integrações (TCP frames / filas / SEDA estágios)

Nenhuma.

## Fora de escopo

- Os da FEAT comum.
- Qualquer `require` nos `go.mod`: entra com a FEAT que o usa.
- O módulo `authhttp` e a infraestrutura de teste de integração (QG2).
- O caminho definitivo do módulo e o repositório publicado: F5.
- A cópia de `VOCABULARIO.md` e `PACOTES.md` para dentro de `app/go/` na publicação: F5.

## Critérios de aceite (verificáveis — viram goals do LOOP-4)

Acrescentam aos da FEAT comum, não os substituem.

- [ ] `go build ./...`, `go vet ./...` e `go test ./...` limpos em `app/go/` e em `app/go/pgsql/`.
- [ ] `go test ./...` em `app/go/` roda pelo menos 21 testes de guarda, sem `t.Skip`.
- [ ] Os dois `go.mod` declaram `go 1.26` e os caminhos `gitlab.com/backside/bksengine` e
      `gitlab.com/backside/bksengine/pgsql`; nenhum tem `require`.
- [ ] Um import de `go.opentelemetry.io/otel/sdk/trace` plantado num arquivo de `bksengine` é recusado
      pela pureza de domínio; o mesmo em `telemetry/` passa.
- [ ] Um import de `github.com/jackc/pgx/v5` plantado em `bksengine` é recusado pela fronteira de
      transporte.
- [ ] Uma porta de amostra com método sem `context.Context` é recusada; com `ctx context.Context` como
      primeiro parâmetro passa.
- [ ] Um tipo exportado `BksSession` de amostra em `bksengine` é recusado pela superfície (gagueira);
      `Session` passa.
- [ ] Um `go.mod` de amostra com `require github.com/stretchr/testify` é recusado pela baseline.
- [ ] Um comentário de pacote de 6 linhas é recusado pelo orçamento de comentário.
- [ ] `app/go/README.md` e `app/go/ARCHITECTURE.md` presentes; a coluna `Go` de `VOCABULARIO.md`
      preenchida para todo o léxico, com `Divergência` onde o nome difere do .NET.
