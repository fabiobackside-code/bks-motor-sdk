# Critério do canonize de 2026-11-17 — CONTEXT v17 → v18

## Pedido

`/bks:canonize` depois da conclusão da `FEAT-esquema-sql` e do commit `47f51cf`, com o canônico
defasado pelo ADR-052, pela errata do ADR-050, pela FEAT ajustada e concluída, pelo `TEST` aprovado e
pelas TASKs 043 a 058.

## Fontes lidas

- `docs/canonical/CONTEXT.md` v17, arquivada em `docs/history/CONTEXT-v17-2026-11-17.md`.
- O material mais novo que a v17, pela lista de `find specs decisions -newer docs/canonical/CONTEXT.md`:
  `decisions/ADR-052.md`, a errata de `decisions/ADR-050.md`, `specs/features/FEAT-esquema-sql.md`,
  `specs/tests/TEST-esquema-sql.md`, `specs/tasks/TASK-043` a `TASK-058` e `INDEX-esquema-sql.md`.
- `STATUS.md` de 2026-11-17, para a colheita do NQ 3.3.0, conferida no `CHANGELOG.md` do NQ na tag
  `v3.3.0`.
- Skill `nqsdk`, `SKILL.md`: o frontmatter segue em `version: 3.2.0`, sem menção à 3.3.0.
- O restante de `docs/input/`, `specs/` e `decisions/` não mudou desde a v17 e não foi relido.

## Critério

1. **Consolidação incremental.** Mudam só os trechos tocados pelo ADR-052 e pela conclusão da FEAT de
   esquema: a estrutura dos blocos da `spt`, as regras das `spx`, o layout da `spt`, a tabela das etapas
   do log, a `spx_idempotency`, as faixas de código, os artefatos pendentes e a divergência com a `nqsdk`.
2. **O ADR-052 vence a redação anterior da FEAT.** A v17 dizia que o bloco com `EXCEPTION` envolvia o
   negócio; o ADR-052 o estende ao registro, e a v18 segue o ADR. Também a "chave já concluída recusa"
   da v17 vira exceção `22023`.
3. **O `50500` entra como código fixado.** Foi acrescentado ao ADR-052 como item 8, com o aval do autor
   em 2026-11-17, ao escrever o template.
4. **A guarda da etapa 1 sem linha** encerra a `spt` sem erro. A fonte é a TASK-053, que fixou a forma do
   template; não há ADR próprio, porque é consequência da regra 14 da FEAT, "quem decide o erro é a `spt`".
5. **Artefatos pendentes:** saem o template da `spt` e o DDL, entregues em `app/sql/postgresql/`.
6. **NQ 3.3.0:** nada entra no motor. A descrição do tipo de conta é bancária, e a recusa do estorno
   confirmado já existe como `60604`. A diferença vai para a divergência com a `nqsdk`, que continua
   aprendizado.
7. **Nenhuma lacuna nova.** Todas as que a quebra em TASKs expôs foram fechadas pelo autor no ADR-052
   antes desta consolidação.
8. O `writing_guard` acusa citação de ADR e sigla, o padrão do canônico: 477 achados na v17, 486 na v18,
   os nove a mais das citações novas. Nenhuma correção feita por isso.

## Saída

- `docs/canonical/CONTEXT.md` v18, rascunho.
- Perguntas em aberto: nenhuma.
- Divergências com skills: 2 — 1 aprendizado (`nqsdk`), 1 exceção (`bks-dotnet-solutions`, ADR-047).
