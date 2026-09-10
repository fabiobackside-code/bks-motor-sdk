# Registro de consolidacao — `/canonize` de 2026-09-09

Registro de auditoria: o criterio usado para produzir `docs/canonical/CONTEXT.md` v2. Existe para
permitir regerar ou contestar a consolidacao depois. A v1 esta em
`docs/history/CONTEXT-v1-2026-09-08.md`.

## Material lido

| Fonte | Papel |
|---|---|
| `docs/input/notas/ARQUITETURA.md` | fonte primaria, ja consolidada na v1 |
| `docs/input/notas/LEIA-ME.md` | regras da pasta, marcacao de procedencia |
| `docs/input/notas/ENTREGAVEL-SCRIPTS-SQL.md` | **fonte nova** — entregavel de scripts SQL |
| `decisions/ADR-001.md` a `ADR-006.md` | decisoes fechadas; **ADR-006 e novo** |
| `docs/input/research/spa_bloqueiosaldo.sql`, `spa_lancccor.sql` | material comparativo, ja lido na v1 |

`docs/input/scope/`, `interviews/`, `assets/` e `docs/design/` seguem vazias (so `.gitkeep`).
`brain/` e `app/` nao foram lidos, conforme o comando.

## Criterio

**Consolidacao incremental, nao reescrita.** A v1 ja tinha sido revisada lacuna a lacuna com o
autor. Esta passagem incorpora apenas o delta desde entao — ADR-006 e a nota do entregavel de
scripts — e preserva o restante do documento intacto. Reprocessar o material ja consolidado so
introduziria variacao de redacao sem ganho.

**O que ja estava no documento nao foi duplicado.** A nota `ENTREGAVEL-SCRIPTS-SQL.md` reforca uma
decisao que o ADR-002 ja fixara e que o Escopo ja registrava ("combo de biblioteca mais scripts").
O delta real da nota sao tres coisas, e so elas entraram: o detalhamento do que os scripts cobrem, o
fato de haver um conjunto por dialeto, e as duas incertezas que nenhuma fonte anterior registrava.

**As duas incertezas novas nao foram resolvidas por inferencia.** Distribuicao dos scripts e
migracao de schema entre versoes sao decisoes de empacotamento que o autor nao tomou. Ambas foram
para as lacunas com `> [!uncertain]` e fonte citada, no lugar de um palpite plausivel.

**ADR-006 ja havia sido incorporado ao documento na sessao que o produziu.** Esta consolidacao
confirmou a incorporacao e a registrou em "O que mudou desde v1"; nao reescreveu a secao.

## Delta em relacao a v1

**Fechada:** L7 — heranca de resultado entre actions. Virou [ADR-006]. O ponto que a destravou foi o
esclarecimento do two-phase: `Execute` e `Confirm` correm na mesma requisicao, dentro do
`[40] Processing`, o que dissolveu a pergunta sobre qual tabela do journal alimentaria a heranca.

**Abertas:** distribuicao dos scripts SQL e migracao de schema entre versoes do motor.

**Detalhada:** a secao de acesso a dados ganhou o que o entregavel de scripts cobre e a existencia
de um conjunto por dialeto.

## Lacunas registradas — 4

| Lacuna | Natureza |
|---|---|
| registro interno de publicacao | infra, decisao do autor |
| arquivo do template de `spt` | artefato de spec, decidido normativo |
| distribuicao dos scripts SQL | empacotamento, sem decisao |
| migracao de schema entre versoes | operacao, sem decisao |

Mais a retencao de `bks_transaction_step`, adiada deliberadamente e registrada na secao do journal,
nao nas lacunas.

Nenhuma bloqueia o `/prd`: as quatro sao de empacotamento, infra ou artefato — nao de escopo nem de
contrato publico.
