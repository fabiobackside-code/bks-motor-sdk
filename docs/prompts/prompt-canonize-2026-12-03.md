# Critério do canonize de 2026-12-03 — CONTEXT v25

**Origem:** `/bks:canonize` depois da TASK-117, com a 4b de reenvio e cache concluída.

**O que foi lido:** o CONTEXT v24; a `FEAT-idempotencia-replay-cache.md` e o `TEST-idempotencia-replay-cache.md`
concluídos; o `INDEX-idempotencia-replay-cache.md`; o Status das TASKs 106 a 117. O material de
`docs/input/` e `docs/design/` não mudou desde a v22 e não foi relido, e nenhum ADR é mais novo que a v24.
Para a divergência com skill, o modo `motor` do `SKILL.md` da `bks-dotnet-solutions`, no `prj-bks-kit`.

**Critério:**
- consolidação incremental: mudam só as frases que tratavam o reenvio e o cache como futuros, e os
  artefatos que a 4b entregou saem da lista de pendentes; o resto da v24 fica como está;
- o Status de cada TASK, com build e testes, é a fonte de que a regra foi entregue;
- as decisões do autor registradas na FEAT, as de 2026-12-02 e a emenda da regra 17 de 2026-12-03,
  entram com a regra como fonte;
- as emendas de 2026-12-03 feitas na execução, a da regra 35 e a da regra 37, entram com a regra e o
  Status da TASK como fonte;
- a skill foi confrontada com o que a 4b entregou: a omissão do reenvio, da chave e do cache no modo
  `motor` foi classificada como aprendizado, sem editar a skill.

**Resultado:** CONTEXT v25, rascunho; nenhuma pergunta em aberto; duas divergências com skill: a exceção
do `IOptions<T>` e um aprendizado da `bks-dotnet-solutions` sobre o reenvio.
