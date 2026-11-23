# Critério do canonize de 2026-11-22 — CONTEXT v18 → v19

## Pedido

`/bks:canonize` depois da reaprovação da `FEAT-transacao-executor`, a 4a, e do commit `89716b9`. O
canônico estava desatualizado por 38 arquivos de `specs/` e `decisions/`: os ADR-053 e 054, as emendas
dos ADR-014, 050 e 052, a FEAT e o `TEST` da 4a, as TASKs 059 a 087 com o índice e o ajuste da
`FEAT-esquema-sql`.

## Fontes lidas

- `docs/canonical/CONTEXT.md` v18, arquivada em `docs/history/CONTEXT-v18-2026-11-22.md`.
- `decisions/ADR-053.md` e `decisions/ADR-054.md`, por inteiro.
- As emendas, pelo diff entre `e786639` e `89716b9`: `ADR-014`, `ADR-050`, `ADR-052`,
  `FEAT-esquema-sql` e `docs/canonical/PACOTES.md`.
- `specs/features/FEAT-transacao-executor.md`: as regras 25, 59 a 63, 68, 73, 74 e 81 a 84, a tabela das
  colunas do catálogo, os tipos públicos e o pipeline. O `TEST` e as TASKs foram usados como fonte de
  cobertura, sem regra própria a consolidar.
- Skill `nqsdk`, `SKILL.md`: frontmatter em `version: 3.2.0`, sem o 4.0.0.
- Skill `bks-dotnet-solutions`, `SKILL.md`, regras 14 a 19 do modo TXC.
- O restante de `docs/input/`, `specs/` e `decisions/` não mudou desde a v18 e não foi relido. Nenhum
  arquivo de `docs/input/` ou `docs/design/` é mais novo que a v18.

## Critério

1. **Consolidação incremental.** Mudam só os trechos tocados pelos ADR-053 e 054 e pela 4a: a
   idempotência, a API de exemplo, o escopo, as etapas, a autorização, as actions, o registro por código,
   o executor, o catálogo, o contrato, os modos e o contexto da transação, o papel da `spt`, o log, a
   chave, o replay, os erros, a sessão, as portas, o fluxo de referência, a telemetria, os papéis de
   pasta, os artefatos pendentes, as divergências com skills, o glossário e a hierarquia de fontes.
2. **Decisão fechada vence a redação anterior.** O ADR-054 vence a v18 no executor direto, no bit
   `Register` pelo tipo, na `[20]` sem opção e na chave obrigatória. O ADR-053 vence no pacote de JSON
   Schema, no draft, na assinatura do autorizador e em quem grava o erro da compensação. Nada disso foi
   marcado como incerto.
3. **O ADR-054 vence o item 7 do ADR-053**, que fazia a chave obrigatória no executor transacional.
4. **A FEAT 4a aprovada é fonte canônica** dos códigos de erro, dos spans, da ordem do `ExecuteAsync`, do
   `p_context` e das seis transações da API de exemplo, ainda que a implementação esteja na TASK-059.
5. **Três perguntas ao autor, respondidas em 2026-11-22:**
   - remissões: anotar nos ADR-039 e 053 a marca de parcialmente superseded pelo ADR-054, e no ADR-007 a
     de ajustado por ele. As marcas foram gravadas nos cabeçalhos;
   - ADR-040: parcialmente superseded pelo ADR-054, só na `[20]` vinda do tipo do executor. A marca foi
     gravada no cabeçalho;
   - `bks-dotnet-solutions`, regras 14, 16 e 17: aprendizado.
6. **Artefatos pendentes:** saem a procedure inexistente, `50103`, e a ação sem chamada e a segunda
   chamada à `spt`, `50201` e `50202`. Entram a recusa do modo pendente sem `writes_log` e a recuperação
   e o estorno da linha de log sem chave, ambos da 4c. O `rehydrate` nulo fica, movido para a 4c.
7. **NQ 4.0.0:** entra pelo ADR-054. A diferença vai para a divergência com a `nqsdk`, que continua
   aprendizado.
8. O `writing_guard` não rodou nesta consolidação.

## Saída

- `docs/canonical/CONTEXT.md` v19, rascunho.
- Perguntas em aberto: nenhuma.
- Divergências com skills: 3, sendo 2 aprendizados (`nqsdk`, `bks-dotnet-solutions` nas regras 14, 16
  e 17) e 1 exceção (`bks-dotnet-solutions`, `IOptions<T>`, ADR-047).
