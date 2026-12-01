# Critério do maintainability de 2026-12-01

## Pedido

`/bks:maintainability` como T-04 do plano `planos/PLAN-fechamento-1-0-0-e-serie-txc-2026-12-01.md`: parecer
de base com o repertório BKS 1.0.0 sobre o HEAD, sem corrigir código e sem sobrescrever os pareceres de
24/11. Versão avaliada: commit `23d1ffc`, branch `master`.

## Avaliador

Avaliador automatizado: modelo `claude-opus-5-5`, numa sessão do Claude Code. Os três pareceres e a
fundamentação foram escritos por agentes em invocações separadas, um por aplicação e um para a
fundamentação. O nome do modelo fica só neste registro de auditoria, porque o projeto proíbe nomear a IA em
entregável.

## Régua

- Repertório BKS **1.0.0**, do kit 1.2.0 (`prj-bks-kit`, commit `018e817`, 2026-11-27). Em 24/11 a régua
  era o kit 1.1.1, sem repertório.
- Mudaram também a rubrica — o A4 pontua pelo nível de cada prática, com âncoras novas no A10 e no A11 — e
  a persona, que passou a ler o repertório.
- Persona calibrada pelo vault `X:/2brains`, pelo `workbench/profile.md`.
- Limiar do A4, fixado pelos avaliadores e registrado no cabeçalho de cada parecer: cada prática
  `DEVE APLICAR` ausente, ou construção `SÊNIOR` sem o porquê, conta uma falta, num eixo só. De 1 a 2 faltas
  a nota é 4; de 3 a 5, é 3. A próxima execução deve repetir esse limiar.

## Aplicações

| Aplicação | Stack | Tipo | Raiz | Árvore | Avaliada |
|---|---|---|---|---|---|
| `bks-engine` | .NET | Componente | `app/dotnet/src/Bks.Engine/`, na `Bks.Engine.slnx` | `8cb3453`, igual a 24/11 | sim |
| `bks-engine-sample-api` | .NET e SQL | API | `app/dotnet/samples/Bks.Engine.Sample.Api/`, com o `sql/` dela | `f1431c3`, igual a 24/11 | sim |
| `bks-sql` | SQL | Scripts SQL | `app/sql/` | `76d5e25`, igual a 24/11 | sim |

Nenhuma aplicação foi pulada. A suíte (`efda7a6`) entrou como evidência do componente. O critério de 24/11
sobre o `sql/` da API de exemplo vale de novo, e nenhuma pergunta foi feita ao autor.

Código inalterado: as medições de 24/11 foram reaproveitadas como "medido (árvore `<hash>`)". Build e testes
não rodaram de novo; a referência é a suíte de 24/11, com `total: 458 · falhou: 0 · ignorados: 0`. Achado
novo nessas árvores leva a marca "novo em código inalterado".

A lente pessoal da `bks-daiwl` não rodou: não há `.daiwl/config.md` no repositório, `~/.daiwl/config.md`
nem `DAIWL_VAULT`.

## Medição

Os scripts de 24/11 seguem em `docs/prompts/maintainability-tools/`, com os comandos do registro daquela
data. Entraram três:

| Script | Aplicação | Comando |
|---|---|---|
| `measure_repertoire.py` | `bks-engine` | `python docs/prompts/maintainability-tools/measure_repertoire.py app/dotnet/src/Bks.Engine app/dotnet/tests/Bks.Engine.Tests app/dotnet/README.md app/dotnet/ARCHITECTURE.md --top 10` |
| `sample-api-repertorio-signals.py` | `bks-engine-sample-api` | `python -I docs/prompts/maintainability-tools/sample-api-repertorio-signals.py app/dotnet/samples/Bks.Engine.Sample.Api` |
| `sql-comment-budget.py` | `bks-sql` | `python -I docs/prompts/maintainability-tools/sql-comment-budget.py app/sql/postgresql` |

## Resultado

| Aplicação | 24/11 | 2026-12-01 | Delta | Régua | Código | Faixa | Confiança | Parecer |
|---|---|---|---|---|---|---|---|---|
| `bks-engine` | 61,0 | 58,5 | −2,5 | −2,5 (A4 de 4 para 3) | 0 | Atenção | Média, 7 de 12 eixos medidos | `outputs/maintainability/bks-engine_componente_2026-12-01.html` |
| `bks-engine-sample-api` | 69,5 | 65,0 | −4,5 | −4,5 (A4 de 4 para 3, A10 de 5 para 4) | 0 | Atenção | Alta, 9 de 11 | `outputs/maintainability/bks-engine-sample-api_api_2026-12-01.html` |
| `bks-sql` | 64,5 | 64,5 | 0 | 0 | 0 | Atenção | Alta, 7 de 11 | `outputs/maintainability/bks-sql_sql_2026-12-01.html` |

Nenhuma premissa crítica foi violada. Seguem violadas a P07 e a PU05 no componente e a PU03 na API de
exemplo. No `bks-sql` entrou a PU05, pelo ADR-056, e ela é atendida.

Achados novos, todos em código inalterado:
- **Componente:** M22 a M24.
- **API de exemplo:** M15 a M21.
- **SQL:** M15 e M16.

Nenhum achado foi fechado.

## Fundamentação

Saiu a v2: `outputs/references/bks-motor-sdk_fundamentacao_v2_2026-12-01.html`, e o catálogo foi reescrito.
- **Decisões:** entraram a D24 (ADR-056) e a D25 (ADR-058), ambas declaradas e não aplicadas. A D21 foi
  completada pelo ADR-057.
- **Conceitos:** entrou o conceito `tipagem-forte`, e 16 conceitos mudaram de nível pelo repertório. Os de
  estudo prioritário caíram de 5 para 2.
- **Referências:** seguem marcadas para verificação as quatro referências da v1.
