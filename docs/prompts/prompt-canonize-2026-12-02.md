# Critério do canonize de 2026-12-02 — CONTEXT v24

**Origem:** `/bks:canonize` depois da TASK-105, com a emenda da 4a concluída.

**O que foi lido:** o CONTEXT v23; o Status das TASKs 088 a 105; a `FEAT-transacao-executor.md` e o
`TEST-transacao-executor.md` concluídos; o `INDEX-correcoes-4a.md`; as notas de redação dos ADR-056, 057 e
058. O material de `docs/input/` e `docs/design/` não mudou desde a v22 e não foi relido.

**Critério:**
- consolidação incremental: só as frases que tratavam a emenda como futura mudam, e os artefatos que ela
  entregou saem da lista de pendentes; o resto da v23 fica como está;
- o Status de cada TASK, com build e testes, é a fonte de que a regra foi entregue;
- as decisões que o autor tomou durante as TASKs, sem ADR, entram com o Status da TASK como fonte: a
  suíte referenciando o projeto do exemplo, a isenção `SampleApi*`, o `CHECK` só no médico e o porquê do
  SQL na § 10 do `ARCHITECTURE.md` do motor;
- a v23 prometia uma nota de redação no ADR-058 que a FEAT não pedia; o autor decidiu aplicá-la nesta
  sessão, e ela foi aplicada antes da v24;
- as divergências com skills foram reconferidas: as regras 21 e 23 da `bks-dotnet-solutions` passaram a
  valer no motor, e segue só a exceção do `IOptions<T>`.

**Resultado:** CONTEXT v24, rascunho; nenhuma pergunta em aberto; uma divergência com skill, exceção.
