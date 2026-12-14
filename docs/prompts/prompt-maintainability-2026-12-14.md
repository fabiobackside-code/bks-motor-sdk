# Critério do maintainability de 2026-12-14

## Pedido

`/bks:maintainability` como T-21 do plano `planos/PLAN-fechamento-1-0-0-e-serie-txc-2026-12-01.md`:
avaliação final sobre o HEAD, com o repertório BKS 1.0.0, comparada aos pareceres de 2026-12-01 (T-04).
Sem corrigir código. Versão avaliada: commit `8e8931a`, branch `dev-1.0.0`.

## Avaliador

Avaliador automatizado: modelo `claude-opus-5-5`, numa sessão do Claude Code. Os três pareceres e a
fundamentação foram escritos por agentes em invocações separadas, um por aplicação e um para a
fundamentação. O nome do modelo fica só neste registro de auditoria, porque o projeto proíbe nomear a IA em
entregável.

## Régua

- Repertório BKS **1.0.0**, do kit 1.4.0 (`prj-bks-kit`, commit `a180c60`, 2026-12-09). Do kit 1.2.0 para
  o 1.4.0 entraram só o mapa por script e o backlog validado; rubrica, pesos, repertório, critérios por
  stack e persona são os mesmos de 2026-12-01.
- Persona calibrada pelo vault `X:/2brains`, pelo `workbench/profile.md`.
- Limiar do A4 repetido de 2026-12-01: cada prática `DEVE APLICAR` ausente, ou construção `SÊNIOR` sem o
  porquê, conta uma falta, num eixo só. De 1 a 2 faltas a nota é 4; de 3 a 5, é 3.

## Aplicações

O `app_map.py inventory` enxerga duas aplicações: `bks-engine` (raiz `app/dotnet`) e `sql` (raiz `app/sql`).
A execução usou esses nomes no `run start` e no `map`. Os pareceres mantiveram a divisão em três das
execuções anteriores, para a comparação valer, e o mapa `bks-engine` serviu ao componente e à API de exemplo.

| Aplicação | Stack | Tipo | Raiz | Árvore | Mapa |
|---|---|---|---|---|---|
| `bks-engine` | .NET | Componente | `app/dotnet/src/Bks.Engine/` | `0239f59` (era `8cb3453`) | `map/bks-engine.json`, `8e8931a` |
| `bks-engine-sample-api` | .NET e SQL | API | `app/dotnet/samples/Bks.Engine.Sample.Api/`, com o `sql/` dela | `50c4a5e` (era `f1431c3`) | `map/bks-engine.json`, `8e8931a` |
| `bks-sql` | SQL | Scripts SQL | `app/sql/` | `b61e68e` (era `76d5e25`) | `map/sql.json`, `8e8931a` |

Nenhuma aplicação foi pulada e nenhuma pergunta foi feita ao autor. As três árvores mudaram desde
`23d1ffc`. Build e testes não rodaram de novo nesta execução: a evidência é a de `7c65fb2`, com código igual
ao HEAD, build `0 Aviso(s) 0 Erro(s)` e suíte `total: 1093 · falhou: 0`.

O mapa `sql.json` lê `CREATE TABLE IF NOT EXISTS` como uma tabela chamada `if`; o parecer do SQL usou dele
só os totais de arquivos e linhas. É defeito do script do kit, a reportar a quem o mantém.

A lente pessoal da `bks-daiwl` não rodou: não há `.daiwl/config.md` no repositório, `~/.daiwl/config.md`
nem `DAIWL_VAULT`.

## Estimativa mostrada

`app_map.py estimate . --app bks-engine --app sql`: `bks-engine` ~337951 tokens de entrada e ~24000 de saída,
US$ 2,29; `sql` ~40841 e ~12000, US$ 0,50; total US$ 2,79, sem cache.

## Resultado

| Aplicação | 2026-12-01 | 2026-12-14 | Delta | Régua | Código | Faixa | Confiança | Backlog (P2/P3) |
|---|---|---|---|---|---|---|---|---|
| `bks-engine` | 58,5 | 82,0 | +23,5 | 0 | +23,5 | Bom | Média, 7 de 12 | 4 / 11 |
| `bks-engine-sample-api` | 65,0 | 74,5 | +9,5 | 0 | +9,5 | Bom | Alta, 9 de 11 | 4 / 10 |
| `bks-sql` | 64,5 | 77,0 | +12,5 | 0 | +12,5 | Bom | Alta, 7 de 11 | 5 / 6 |

Nenhuma premissa violada. P07 e PU05 voltaram a ser atendidas no componente, PU03 na API de exemplo e PU04
no SQL. Nenhum item P0 ou P1. A meta da T-21, três notas em 85 ou mais, não foi atingida.

## Fundamentação

Saiu a v3: `outputs/references/bks-motor-sdk_fundamentacao_v3_2026-12-14.html`, e o catálogo foi reescrito.
Entraram 8 conceitos e 8 decisões (D26 a D33; a D33 não tem ADR). D21, D24 e D25 passaram de declaradas a
aplicadas; D16 e D27 ficam aplicadas em parte. Totais: 78 conceitos, 33 decisões, 3 de estudo prioritário.
As 4 referências marcadas na v2 foram conferidas na fonte; nenhuma segue marcada.
