# Critério do canonize de 2026-12-01 — CONTEXT v20 → v21

## Pedido

`/bks:canonize` como T-02 do plano `planos/PLAN-fechamento-1-0-0-e-serie-txc-2026-12-01.md`. Os ADRs 056,
057 e 058, gravados na T-01, respondem a pergunta em aberto da v20 e fecham dois pontos que ela listava como
artefato pendente.

## Fontes lidas

- `docs/canonical/CONTEXT.md` v20, arquivada em `docs/history/CONTEXT-v20-2026-12-01.md`.
- `decisions/ADR-055.md` a `decisions/ADR-058.md`, e as marcas de ajuste no cabeçalho do `ADR-009`.
- `specs/features/FEAT-transacao-executor.md`: a regra 67 e o Status.
- Nenhum arquivo de `docs/input/`, `docs/design/` ou `specs/` mudou desde a v20, e eles não foram relidos.
- Skills: a `nqsdk` não mudou desde a v20. A `bks-dotnet-solutions` mudou no commit `018e817` do
  `prj-bks-kit`, de 2026-11-27, só em `references/stored-procedures.md`: sem `Activity` aberta à mão no
  repositório. Confrontada com `app/dotnet/src/`: o span da `spt` abre no `ActionGateway`, e
  `Internal/Database/` não usa `Activity`. Não há divergência nova.

## Critério

1. **Consolidação incremental.** Mudam o frontmatter, a abertura, § O que mudou, § Faixas de código,
   § Origem no código e resultado único, § Escopo transacional e quem compensa, § Ações no envelope,
   § TXC e composição, § Perguntas em aberto, § Artefatos pendentes do release, § Divergências com skills
   e § Hierarquia de fontes. As outras seções ficam como na v20.
2. **ADR fechado é fonte canônica.** As três decisões entram como estão nos ADRs, sem reinterpretação.
3. **Decisão ainda sem código vira artefato pendente**, não afirmação de entrega: o construtor `internal`
   do `BksError`, o `50203` e o `From<T>` entram na emenda da 4a e constam de § Artefatos pendentes.
4. **Nada foi levado ao autor nesta consolidação**: nenhuma lacuna nova apareceu.

## Saída

- `docs/canonical/CONTEXT.md` v21, rascunho.
- Perguntas em aberto: nenhuma.
- Divergências com skills: 3, as mesmas da v20, sendo 2 aprendizados e 1 exceção.
