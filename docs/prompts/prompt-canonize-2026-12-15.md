# Critério do canonize de 2026-12-15 — CONTEXT v30

**Origem:** `/bks:canonize` pedido pelo autor em 2026-12-15, depois da tag `v1.0.0`; interrompido pela
publicação e retomado depois do envio do pacote ao GitHub Packages, com o canônico ainda na v29.

**O que foi lido:** o CONTEXT v29, arquivado em `docs/history/CONTEXT-v29-2026-12-15.md`. A emenda da regra 16
da `FEAT-pendente-decisao.md`. O resultado da T-17 em `outputs/run/revisao-1.0.0.md`, com os desvios. O
resultado das T-18 a T-22 no plano de fechamento. O `decisions/ADR-065.md`. A decisão do caminho mínimo e o
estado da publicação no `STATUS.md`. A avaliação final de 2026-12-14. O commit `143f788`. O material de
`docs/input/` e `docs/design/` não mudou desde a v22 e não foi relido. Para as divergências, o `git log` da
`bks-dotnet-solutions` no `prj-bks-kit` desde 2026-12-01, sem commit novo.

**Critério:**
- consolidação incremental: mudam o frontmatter, a abertura, "O que mudou" e a tabela da decisão repetida.
  Mudam também a exceção sem envelope, a abertura da sessão, a segurança, a entrega 1.0.0, as perguntas, os
  artefatos pendentes e a hierarquia. O resto da v29 fica como está;
- a emenda da regra 16 e o ADR-065 são decisão fechada e vencem a v29, com as duas fontes na tabela;
- as correções da T-17 entram como comportamento real, citadas pela revisão aprovada pelo autor;
- a regra 65 da especificação de feature da transação contradiz o código e a correção aprovada, mas a especificação não foi
  emendada: vira pergunta em aberto, sem decidir pelo autor;
- os cinco comportamentos do guia de debug e o backlog de manutenibilidade não entram como decisão: o autor
  só os adiou para uma 1.0.x.

**Perguntas em aberto:** uma, a emenda da regra 65.
