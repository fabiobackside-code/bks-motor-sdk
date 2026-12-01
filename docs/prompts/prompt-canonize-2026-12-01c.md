# Critério do canonize de 2026-12-01, terceira rodada — CONTEXT v23

**Origem:** `/bks:canonize` depois da T-08, com a emenda da 4a aprovada.

**O que foi lido:** o CONTEXT v22; a `FEAT-transacao-executor.md`, § Emenda de 2026-12-01, regras 85 a 120;
o `TEST-transacao-executor.md`, cenários 67 a 96; o `INDEX-correcoes-4a.md`; o backlog aprovado. O
material de `docs/input/` e `docs/design/` não mudou desde a v22 e não foi relido.

**Critério:**
- consolidação incremental: só as seções que a emenda toca mudam; o resto da v22 fica como está;
- a FEAT aprovada é fonte canônica e precede a redação da v22 onde as duas diferem na forma; nenhuma
  diferença revoga decisão, e por isso nenhuma vira pergunta em aberto;
- as duas frases da v22 que a emenda tornou mais precisas, sobre o construtor do ADR-056 e as chamadas
  do ADR-058, ficam marcadas para nota de redação, sem editar o ADR daqui;
- os artefatos pendentes ganham a task que os entrega;
- as divergências com skills foram reconferidas: segue só a exceção do `IOptions<T>`, e as regras 21 e
  23 da `bks-dotnet-solutions` ganham as TASKs 095 e 096.

**Resultado:** CONTEXT v23, rascunho; nenhuma pergunta em aberto; uma divergência com skill, exceção.
