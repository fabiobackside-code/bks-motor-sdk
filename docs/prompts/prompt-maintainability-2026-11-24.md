# Critério do maintainability de 2026-11-24

## Pedido

`/bks:maintainability` sem argumento, depois do fecho da 4a e do CONTEXT v20. Versão avaliada: commit
`df61e50`, branch `master`. Primeira execução: não havia parecer anterior nem fundamentação.

## Avaliador

Avaliador automatizado: modelo `claude-opus-5-5`, numa sessão do Claude Code. Os três pareceres e a
fundamentação foram escritos por agentes em invocações separadas, um por aplicação, com o mesmo brief de
regras. O nome do modelo fica só neste registro de auditoria, porque o projeto proíbe nomear a IA em
entregável.

## Persona

Calibrada pelo vault `X:/2brains`, pelo `workbench/profile.md`, como manda a `persona-e-premissas.md` da
skill `bks-maintainability-review`.

## Aplicações

| Aplicação | Stack | Tipo | Raiz | Avaliada |
|---|---|---|---|---|
| `bks-engine` | .NET | Componente | `app/dotnet/src/Bks.Engine/`, na `Bks.Engine.slnx` | sim |
| `bks-engine-sample-api` | .NET e SQL | API | `app/dotnet/samples/Bks.Engine.Sample.Api/`, com o `sql/` dela | sim |
| `bks-sql` | SQL | Scripts SQL | `app/sql/` | sim |

Nenhuma aplicação foi pulada. A suíte `app/dotnet/tests/Bks.Engine.Tests/` entrou como evidência do
componente, sem parecer próprio. O `bks_test.sql` da suíte ficou fora do `bks-sql`.

## Perguntas e respostas

- **Os 12 scripts em `app/dotnet/samples/Bks.Engine.Sample.Api/sql/` entram onde?** Resposta do autor:
  com a API de exemplo, como a camada SQL da fatia vertical dela; o `bks-sql` avalia só o artefato do
  motor, em `app/sql/`.

A lente pessoal da `bks-daiwl` não rodou: não há `.daiwl/config.md` no repositório, `~/.daiwl/config.md`
nem `DAIWL_VAULT`.

## Medição

Os scripts ficam em `docs/prompts/maintainability-tools/`:

| Script | Aplicação | Comando |
|---|---|---|
| `measure_methods.py` | `bks-engine` | `python docs/prompts/maintainability-tools/measure_methods.py app/dotnet/src/Bks.Engine --top 15` |
| `measure_surface.py` | `bks-engine` | `python docs/prompts/maintainability-tools/measure_surface.py app/dotnet/src/Bks.Engine app/dotnet/tests/Bks.Engine.Tests/PublicApi/Bks.Engine.publicapi.txt` |
| `measure_references.py` | `bks-engine` | `python docs/prompts/maintainability-tools/measure_references.py app/dotnet <símbolos>` e `--hotspots --top 12` |
| `sample-api-csharp-metrics.py` | `bks-engine-sample-api` | `python -I docs/prompts/maintainability-tools/sample-api-csharp-metrics.py app/dotnet/samples/Bks.Engine.Sample.Api` |
| `sample-api-sql-metrics.py` | `bks-engine-sample-api` | `python -I docs/prompts/maintainability-tools/sample-api-sql-metrics.py app/dotnet/samples/Bks.Engine.Sample.Api/sql app/sql/postgresql/templates/spt_template.sql` |
| `sql-metrics.py` | `bks-sql` | `python -I docs/prompts/maintainability-tools/sql-metrics.py app/sql/postgresql` |
| `sql-deploy-check.sh` | `bks-sql` | `bash docs/prompts/maintainability-tools/sql-deploy-check.sh "$(pwd)" 55440`, contra um `postgres:18-alpine` local, removido no fim |

Testes rodados só contra recurso local, com Testcontainers: a suíte inteira, `total: 458 · falhou: 0 ·
ignorados: 0`, no componente, e os 4 testes do SQL da API de exemplo. A árvore `app/dotnet/src/Bks.Engine`
tem o hash `8cb3453`, para reaproveitar as medições na próxima execução.

## Resultado

| Aplicação | Nota | Faixa | Confiança | Conta | Parecer |
|---|---|---|---|---|---|
| `bks-engine` | 61,0 | Atenção | Média, 6 de 12 eixos medidos | base 71,0; P07 e PU05, −10 | `outputs/maintainability/bks-engine_componente_2026-11-24.html` |
| `bks-engine-sample-api` | 69,5 | Atenção | Alta, 8 de 11 eixos medidos | base 74,5; PU03, −5 | `outputs/maintainability/bks-engine-sample-api_api_2026-11-24.html` |
| `bks-sql` | 64,5 | Atenção | Alta, 7 de 11 eixos medidos | base 69,5; PU04, −5 | `outputs/maintainability/bks-sql_sql_2026-11-24.html` |

Nenhuma premissa crítica foi violada nas três. Os quatro defeitos que o `STATUS.md` registrava no
componente foram conferidos no código e viraram os achados M01 a M04 do parecer dele.

## Fundamentação

Primeira versão, `v1`: `outputs/references/bks-motor-sdk_fundamentacao_v1_2026-11-24.html`, com o
catálogo `outputs/references/bks-motor-sdk_fundamentacao.catalogo.json`. São 69 conceitos e 23 decisões. Na
matriz conceito × aplicação, das 120 células, 97 são aplicadas, 12 parciais e 11 declaradas e não aplicadas.
Por nível, 41 são base, 23 intermediário e 5 avançado, os de estudo prioritário: controle transacional
dentro da procedure, compensação por ação inversa, log de negócio como fonte de verdade, concorrência
resolvida no banco e restrição de banco que carrega a regra.

Ficaram marcadas para verificação quatro referências: o Internet-Draft do cabeçalho `Idempotency-Key`, a
fonte primária do nome Try-Confirm-Cancel, o tópico de configuração externa em *The Pragmatic Programmer* e o
guia multilocatário do Azure Architecture Center. Seis decisões, D11, D14, D18, D19, D21 e D22, foram
resumidas só pela seção de decisão do ADR, e a D23, pelo título do ADR-021. O HTML foi gerado por um script
que não ficou no repositório, porque não é script de medição.

O parecer do `bks-sql` citava o arquivo de instruções da raiz pelo nome; a menção foi trocada por "as
instruções da raiz do projeto", como no do componente.
