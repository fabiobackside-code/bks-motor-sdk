# docs/input/notas — material bruto do autor

## O que e esta pasta

Entrada crua do autor, insumo para o `/canonize`. Diferente de `docs/input/research/`, que
guarda material de terceiros.

Nada aqui e decisao fechada. A parte definitiva mora em `docs/canonical/` e em
`decisions/ADR-NNN.md`.

## Excecao a imutabilidade de docs/input/

O restante de `docs/input/` e material imutavel de entrada. `notas/` e a excecao: material vivo,
editado e ampliado ao longo das sessoes. Agentes podem e devem edita-la.

## Regras desta pasta

1. Uma nota por assunto, nome `SCREAMING-KEBAB.md`, sem data no nome. A cronologia fica em
   secoes `## Estado em YYYY-MM-DD` dentro do arquivo.
2. Incerteza se marca com `> [!uncertain]`, nunca como afirmacao.
3. Nao reabrir em silencio o que ja esta fechado em `docs/canonical/`. Nota que contradiz decisao
   fixada declara o conflito com o argumento.
4. Documentacao em PT-BR; identificador de codigo em ingles.

## Marcacao de procedencia

| Marca | Significado |
|---|---|
| `[AUTOR]` | decisao ou observacao do autor — autoridade sobre produto e arquitetura |
| `[PESQUISA]` | resultado de rodada de pesquisa tecnica |
| `[INFERIDO]` | leitura nossa, precisa de validacao |
| `[EM ABERTO]` | lacuna reconhecida |

## Hierarquia de fontes

> [!uncertain] `[EM ABERTO]` — proposta apresentada ao autor em 2026-09-07, ainda sem confirmacao:
>
> 1. o autor — decisao de produto e arquitetura
> 2. `decisions/ADR-NNN.md` deste repositorio — o que ja fechou aqui
> 3. desenho do `nq-sdk` (`X:/2brains/repos/w3/nquantic`) — referencia consultavel, nunca lei;
>    divergir dele e escolha, nao erro
> 4. pesquisa tecnica — insumo

## Indice

| Nota | Assunto |
|---|---|
| `ARQUITETURA.md` | o que o motor herda do `nq-sdk` e o que muda: sessao, vocabulario, modelos de dados |
| `ENTREGAVEL-SCRIPTS-SQL.md` | o que sai no pacote de scripts SQL junto do SDK |
| `REGISTRO-IMPLICITO-NA-ACTION.md` | `Register` deixa de ser composto pelo cliente; pipeline de steps, actions bitmask e a estrutura de blocos da `spt` herdada do SPA |
| `PAPEL-DA-SPT-E-ERROS.md` | a `spt` so faz ACID e nao decide regra; vocabulario mantido (NSU, status, data contabil) e como o erro vira `BksError` |
| `COLECAO-DE-ERROS.md` | colecao de erros e dois eixos de classificacao herdados do SPA2; acumulo na aplicacao, nao na `spt` |
| `STEPS-E-ACTIONS.md` | os dois eixos do motor: steps como padronizacao do fluxo na aplicacao, actions como o fluxo entendido pelo banco; compensacao, estorno e log |
| `VOCABULARIO-E-GUARDAS.md` | vocabulario normativo e guardas de arquitetura executaveis — o mecanismo vem do NQuantic, o lexico e proprio |
| `MOTOR-EM-DUAS-PLATAFORMAS.md` | o motor em .NET e Go: essencia neutra separada da plataforma, paridade de nomes, dicionario e layout |
| `ADOCAO-NQUANTIC.md` | o que se adota do `nq-sdk` e do `nq-sec-sdk` (ADR-016 a 067 do NQuantic; ADR-049 a 053 em 2026-10-01: telemetria pelo motor, cabeçalho da decisão, chave concluída no cancelamento, decisão repetida; ADR-054 a 067 em 2026-10-07: erro reportável em toda saída, spans internos, `[50]` crítica, erros e unicidade do estorno; ADR-069 e 070 em 2026-10-08: dependência da aplicação no registro e extensão do `Confirm`/`Cancel`), PostgreSQL como dialeto primário, auth injetável para a futura ACL e as contradições com os ADRs 001–004 e 011 |

## Fluxo

```
docs/input/notas/  +  docs/input/research/  +  docs/design/
        │
        ▼  /canonize
docs/canonical/CONTEXT.md
        │
        ▼  /prd
docs/canonical/PRD-bks-motor-sdk.md
        │
        ▼  /spec
specs/features/ · specs/tasks/ · specs/tests/
```
