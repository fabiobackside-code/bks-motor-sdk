# Critério do canonize de 2026-11-24 — CONTEXT v19 → v20

## Pedido

`/bks:canonize` depois do commit `df61e50`, que fechou a `FEAT-transacao-executor`, a 4a. O canônico estava
desatualizado por 31 arquivos de `specs/`: as TASKs 060 a 087, a FEAT da 4a, o `TEST` dela e a
`FEAT-composicao-e-sessao`.

## Fontes lidas

- `docs/canonical/CONTEXT.md` v19, arquivada em `docs/history/CONTEXT-v19-2026-11-24.md`.
- `specs/features/FEAT-transacao-executor.md`: o Status e as regras 63, 67 e 73 a 78 e 84.
- `specs/tests/TEST-transacao-executor.md`: o cenário 19.
- `specs/features/FEAT-composicao-e-sessao.md`: a regra 5.
- O Status das TASKs 078, 083, 084 e 087, como fonte do que a implementação fixou sem regra da FEAT.
- `decisions/ADR-009.md`, o eixo de origem, e `decisions/ADR-054.md`, o item 3.
- O restante de `docs/input/`, `specs/` e `decisions/` não mudou desde a v19 e não foi relido. Nenhum
  arquivo de `docs/input/` ou `docs/design/` é mais novo que a v19.
- As skills `nqsdk` e `bks-dotnet-solutions` não mudaram de lado nenhum desde a v19; o confronto segue o
  da v19.

## Critério

1. **Consolidação incremental.** Mudam o estado da 4a, a API de exemplo, os dois eixos do erro, a
   compensação, os artefatos pendentes, as perguntas em aberto e a hierarquia de fontes.
2. **O que a implementação fixou sem regra da FEAT não é promovido sozinho.** Quatro pontos foram ao
   autor:
   - a causa do `Cancel` no cancelamento da chamada, entregue como o `Business` padrão: o autor decidiu
     por um erro `Infrastructure`, de código a fixar;
   - a exceção do executor depois do `Execute` commitado, entregue sem compensar: o autor respondeu que
     deve compensar, o que o ADR-054 item 3 já dizia. É defeito da 4a, e não decisão nova;
   - a origem do erro da aplicação, entregue como `Engine`: o autor decidiu pelo valor novo
     `Application`, confirmado numa segunda pergunta;
   - os códigos, as regras e a carga da API de exemplo: o autor mandou que entrassem no CONTEXT.
3. **As duas decisões novas viraram o ADR-055**, que ajusta o ADR-009. A marca foi gravada no cabeçalho
   do ADR-009, como manda a hierarquia de fontes do CONTEXT.
4. **A origem declarada pela `spt` fica como pergunta em aberto.** A regra 67 da FEAT manda o erro levar
   a `source` da `spt`, e o `BksError` não tem como recebê-la; o `STATUS.md` já a registrava no que
   trava.
5. As decisões de implementação registradas no `STATUS.md` sem efeito sobre o contrato, como os nomes
   internos e a forma do `PipelineStep`, não entram no CONTEXT: estão no `ARCHITECTURE.md`.

## Saída

- `docs/canonical/CONTEXT.md` v20, rascunho.
- `decisions/ADR-055.md`, aceita, e a marca de ajustado no `decisions/ADR-009.md`.
- Perguntas em aberto: uma, a origem declarada pela `spt`.
- Divergências com skills: 3, as mesmas da v19, sendo 2 aprendizados e 1 exceção.
