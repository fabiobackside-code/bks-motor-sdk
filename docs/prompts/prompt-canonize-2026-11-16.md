# Critério do canonize de 2026-11-16 — CONTEXT v16 → v17

## Pedido

`/bks:canonize` em seguida ao `/bks:save` que registrou a quarta colheita do NQuantic e o ADR-050, com
o canônico defasado pela `FEAT-esquema-sql`, pelo `TEST` dela e pelos ADR-002, 016, 026, 045, 049 e 050.

## Fontes lidas

- `docs/canonical/CONTEXT.md` v16, arquivada em `docs/history/CONTEXT-v16-2026-11-16.md`.
- O material mais novo que a v16: `decisions/ADR-049.md`, `ADR-050.md` e as linhas de status dos
  ADR-002, 016, 026 e 045, ajustados pelo 049; `specs/features/FEAT-esquema-sql.md` e
  `specs/tests/TEST-esquema-sql.md`; `docs/input/notas/ADOCAO-NQUANTIC-V3-2.md`.
- O restante de `docs/input/`, `specs/` e `decisions/` não mudou desde a v16 e não foi relido.
- Skill `nqsdk`, `SKILL.md`, para confrontar com a colheita do 3.2.0.

## Critério

1. **Consolidação incremental.** Mudam só os trechos tocados pelos ADR-049, 050 e 051 e pela FEAT de
   esquema; o resto da v16 fica como estava.
2. **A decisão fechada vence o texto anterior.** O journal sai de todas as seções; o que ele fazia passa
   ao log, à chave e à trilha, com a fonte. A seção "Registro em duas camadas" vira "Registro: log,
   chave e trilha", e a "DDL do journal" vira "A chave de idempotência e a trilha".
3. **O estorno por transação tem `spt` própria.** O ADR-003 o fazia reusar o `Cancel` da `spt`
   original; o ADR-049 e as regras 16 e 23 da FEAT põem a marca no `Execute` de uma `spt` de estorno.
   A decisão mais nova vence, e o `Cancel` com `Confirmed` fica para o estorno automático do ADR-030.
4. **Uma lacuna levada ao autor:** com o journal fora, de onde vêm os passos do estado recuperado. O
   autor decidiu: da trilha da chave. Virou o ADR-051, e a FEAT e o `TEST` do esquema ganharam a
   `bks.fcn_idempotency_attempt`.
5. **A lista de `samples/` da FEAT** não tinha a `930-spt_sample_note_read.sql`, entregue pelo ADR-050;
   corrigida antes da consolidação.
6. **Artefatos pendentes:** saem os valores do estado da chave, os códigos das recusas de estorno e o
   índice do estorno ativo, fixados pelo ADR-049. O template e a DDL passam a ser governados pela FEAT.
7. **Divergência com skill:** a `nqsdk` diz `version: 3.2.0` no frontmatter, mas o corpo descreve a 2.x.
   Continua aprendizado, com o que falta descrito na entrada.
8. O `writing_guard` acusa citação de ADR e sigla, o mesmo padrão da v16 (402 achados na v16, 477 na
   v17); nenhuma correção feita por isso.

## Saída

- `docs/canonical/CONTEXT.md` v17, rascunho, sem pergunta em aberto
- `docs/history/CONTEXT-v16-2026-11-16.md`
- `decisions/ADR-051.md`
