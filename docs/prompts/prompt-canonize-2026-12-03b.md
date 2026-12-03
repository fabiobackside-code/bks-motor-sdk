# Critério do canonize de 2026-12-03 — CONTEXT v26

**Origem:** `/bks:canonize` pedido pelo autor depois da TASK-124 e da TASK-129, com a 4c-1 em implementação.

**O que foi lido:** o CONTEXT v25; a `FEAT-pendente-decisao.md` e o `TEST-pendente-decisao.md` aprovados; o
`INDEX-pendente-decisao.md`; o Status e o Resultado das TASKs 118 a 124 e 129; o ADR-061. O material de
`docs/input/` e `docs/design/` não mudou desde a v22 e não foi relido. Para a divergência com skill, o
`SKILL.md` da `bks-dotnet-solutions` no kit `bks` 1.1.1 instalado, procurando o modo pendente e a decisão.

**Critério:**
- consolidação incremental: mudam as seções do modo, da decisão, do reenvio, do NSU, dos códigos, dos
  artefatos pendentes, das divergências e do glossário; o resto da v25 fica como está;
- a regra de FEAT aprovada entra como decisão fixada mesmo sem a entrega; o Status das TASKs diz o que já
  roda, e o texto marca o estado da entrega das decisões, que dependem da TASK-125;
- a v25 previa que a 4c-1 só entraria depois de entregue; o pedido do autor de rodar agora prevaleceu;
- as decisões do autor de 2026-12-03 registradas na FEAT e o ADR-061 entram com a regra ou o item como
  fonte;
- o defeito conhecido da corrida confirmar e cancelar, anotado na TASK-125, não é decisão e não entra.

**Resultado:** CONTEXT v26, rascunho; nenhuma pergunta em aberto; três divergências com skill: a exceção do
`IOptions<T>` e dois aprendizados da `bks-dotnet-solutions`, o do reenvio e o do modo pendente.
