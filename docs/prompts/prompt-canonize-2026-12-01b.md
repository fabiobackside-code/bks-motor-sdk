# Critério do canonize de 2026-12-01, segunda rodada — CONTEXT v21 → v22

## Pedido

`/bks:canonize` depois do `/bks:save` que acusou o canônico defasado pelos `ADR-059` e `ADR-060` e pelas
marcas que eles gravaram nos `ADR-009` e `ADR-016`. O autor pediu também que a § Divergências com skills
registrasse o que o kit 1.3.0 resolveu.

## Fontes lidas

- `docs/canonical/CONTEXT.md` v21, arquivada em `docs/history/CONTEXT-v21-2026-12-01.md`.
- `decisions/ADR-059.md`, `decisions/ADR-060.md` e os cabeçalhos dos `ADR-009` e `ADR-016`.
- `outputs/run/divergencias-kit.md`, para o estado das divergências.
- A `bks-dotnet-solutions` 3.1 do `prj-bks-kit` (commit `077b427`), modo `motor`, regras 42 a 49, confrontada
  com o projeto; a `nqsdk` 4.0.0, só para registrar que foi reescrita.
- Nenhum arquivo de `docs/input/`, `docs/design/` ou `specs/` mudou desde a v21.

## Critério

1. **Consolidação incremental.** Mudam o frontmatter, a abertura, § O que mudou, § Faixas de código, § A
   chave de idempotência e a trilha, § Artefatos pendentes do release, § Divergências com skills e
   § Hierarquia de fontes.
2. **Decisão ainda sem código vira artefato pendente**: o tipo das constantes e o porquê da ausência de
   chave estrangeira.
3. **Divergência aplicada sai da tabela** e fica registrada em texto, com a fonte. As regras 21 e 23 que o
   motor ainda fere são defeitos com ação no backlog, e não aprendizado nem exceção.
4. Nada foi levado ao autor nesta consolidação.

## Saída

- `docs/canonical/CONTEXT.md` v22, rascunho.
- Perguntas em aberto: nenhuma.
- Divergências com skills: 1, a exceção do `IOptions<T>`.
