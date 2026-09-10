# Registro de consolidacao — `/canonize` de 2026-09-08

Registro de auditoria: o criterio usado para produzir `docs/canonical/CONTEXT.md` v1. Existe para
permitir regerar ou contestar a consolidacao depois.

## Material lido

| Fonte | Papel |
|---|---|
| `docs/input/notas/ARQUITETURA.md` | fonte primaria — 773 linhas, questionario de 22 itens todo respondido |
| `docs/input/notas/LEIA-ME.md` | regras da pasta, marcacao de procedencia, hierarquia de fontes |
| `decisions/ADR-001.md` a `ADR-004.md` | decisoes fechadas derivadas da nota |
| `CLAUDE.md` do projeto | perfil `component`, natureza de biblioteca, regras de entrega |

`docs/input/scope/`, `interviews/`, `research/`, `assets/` e `docs/design/` estao vazias (so
`.gitkeep`). Nao havia `CONTEXT.md` anterior — esta e a v1, sem arquivamento em `docs/history/`.

`brain/` e `app/` nao foram lidos, conforme o comando.

## Criterio

**Consolidar, nao decidir.** O documento nao introduz nenhuma afirmacao que nao esteja na nota ou
nos ADRs. Onde a fonte e omissa, o ponto foi para **Lacunas** com `> [!uncertain]`, nunca preenchido
por inferencia.

**Fonte citada por afirmacao.** Cada decisao fixada cita o ADR ou o arquivo de origem. Onde a nota e
o ADR dizem a mesma coisa, citei o ADR, que e a fonte mais alta na hierarquia.

**Estrutura orientada a quem vai escrever o PRD**, nao a cronologia da descoberta. A nota registra a
conversa na ordem em que aconteceu; o `CONTEXT.md` reagrupa por eixo — arquitetura, sessao, acesso a
dados, pipeline, ciclo de vida, dados, erros, portas.

**Uma secao propria para o que o motor nao garante.** Commit irreversivel, compensacao que pode
falhar, compensacao que nao restaura estado concorrente — sao decisoes registradas, nao limitacoes a
corrigir, e precisam sobreviver a consolidacao sem virar nota de rodape.

**As alternativas recusadas ficaram nos ADRs, nao no `CONTEXT.md`.** O canonico diz o que e; o
argumento de por que nao foi outra coisa vive no ADR.

## Correcoes feitas na nota durante a consolidacao

Duas inconsistencias encontradas e corrigidas em `docs/input/notas/ARQUITETURA.md`:

1. **`@pNsu` faltava nas tabelas de parametros.** O texto afirmava 15 entrada + 4 saida, mas a
   tabela de entrada listava 14 e a de saida 3. `@pNsu` foi acrescentado nas duas — entrada
   (`bigint`, `0` no `Execute`) e saida (OUTPUT).
2. **Marcador `> [!uncertain]` obsoleto** sobre o que ocuparia o lugar do `Channel` no NQ. A duvida
   foi resolvida por A6 (abertura sem I/O) e B1 (hierarquia sai inteira); o bloco virou afirmacao
   `[AUTOR]`: nada ocupa esse lugar.

## Lacunas registradas — 8

Nenhuma foi preenchida por inferencia. Uma merece destaque por ser de natureza diferente das
outras:

**A questao A8 esta marcada como respondida na tabela do questionario (`TenantId` e `Environment`
nas options, sem `ProductCode`), mas o autor nao a confirmou explicitamente** — a resposta foi
inferida do que emergiu ao longo da sessao de 2026-09-08 e apontada como tal ao autor. Registrada
como incerteza no `CONTEXT.md` ate confirmacao.

As outras sete sao lacunas de detalhe que a spec resolve: registro de publicacao, DDL do journal,
mecanismo de transacao autonoma por banco, forma do `BksTransactionState`, verificacao de `Cancel`
no catalogo, o arquivo do template de `spt`, e o comportamento de `@pResult` na combinacao
`Validate | Execute`.

---

## Adendo — mesma data, apos revisao das lacunas com o autor

O `CONTEXT.md` v1 saiu com 8 lacunas. Na mesma sessao o autor respondeu quatro delas e as fontes
mudaram, o que alterou o documento e produziu um ADR novo.

**Fechadas:** A8 (`BksEngineOptions` com cinco campos), DDL do journal (com `ExecutePayload` e
`ReversalOf`), `BksTransactionState` (com `AllowedActions` preenchido pelo motor), e a verificacao
de `Cancel` no startup — que deixou de existir: action nao implementada e no-op.

**Corrigidas por ADR-005:** duas afirmacoes do ADR-003 que eram premissa introduzida na conversa, nao
decisao do autor — auditoria em transacao autonoma e compensacao em pilha orquestrada pelo motor.
Ambas marcadas superseded no ADR-003, nao apagadas.

**Fontes novas:** `docs/input/research/spa_bloqueiosaldo.sql` e `spa_lancccor.sql` chegaram depois da
consolidacao. Lidas como material comparativo, a pedido do autor — confirmam auditoria dentro do
`BEGIN TRANSACTION` e action por bitmask em bloco independente, sem erro quando o bloco nao existe.

**Restam 4 lacunas**, entre elas a retencao de `bks_transaction_step`, adiada deliberadamente, e a
heranca de resultado entre actions (L7), discutida sem fechamento.
