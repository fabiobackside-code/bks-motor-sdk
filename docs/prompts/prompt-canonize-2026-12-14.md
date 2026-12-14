# Critério do canonize de 2026-12-14 — CONTEXT v29

**Origem:** `/bks:canonize` pedido pelo autor depois do fechamento da telemetria, em 2026-12-14, com o
canônico ainda na v28.

**O que foi lido:** o CONTEXT v28, arquivado em `docs/history/CONTEXT-v28-2026-12-14.md`. A especificação de
feature (FEAT) da telemetria inteira, com as regras 1 a 28, as decisões do autor de 2026-12-13 e o fora de
escopo; o Status do TEST e do INDEX; o Resultado das TASKs 160 a 171. A seção 9 do `app/dotnet/ARCHITECTURE.md`,
com a lista de nomes e o valor `unregistered`, que entrou depois da TASK-171 por uma revisão de segurança. O
`Bks.Engine.csproj`, para conferir os pacotes. O material de `docs/input/` e `docs/design/` não mudou desde
a v22 e não foi relido. Para a divergência com skill, o `SKILL.md` e o `references/ports-catalog.md` da
`bks-dotnet-solutions` no `prj-bks-kit`, procurando observabilidade e o modo `motor`.

**Critério:**
- consolidação incremental: mudam a abertura, a seção de telemetria inteira, os artefatos pendentes, as
  divergências e a hierarquia; o resto da v28 fica como está;
- "O que mudou desde v28" substitui "O que mudou desde v27"; a abertura ganha a linha da v28 no histórico;
- a FEAT aprovada tem precedência sobre a v28; onde contradiz, a decisão fechada venceu, e a linha da
  tabela de mudanças traz as duas fontes. Assim saem o `bks.spt.exec`, o `bks.procedure`, o
  `bks.execution.record`, o `bks.pending.recover` e o `bks.spt.duration`;
- a lista completa de nomes não é copiada para o canônico: ela mora no `ARCHITECTURE.md` e é conferida
  por guarda; o canônico aponta a seção e resume as regras;
- o `unregistered` entra como comportamento real, citado pelo `ARCHITECTURE.md`, e a tabela de mudanças diz
  que ainda não tem commit;
- o canal na métrica fica como a FEAT o fixou, regra 17: a revisão de segurança o apontou junto do código,
  mas o canal vem do resolvedor de identidade, não do chamador;
- as citações entre colchetes seguem como nas versões anteriores: o canônico é fonte auditável, e a guarda
  de escrita, que recusa ADR fora da nota de decisão, vale para a documentação viva, não para ele;
- divergência com skill: a `bks-dotnet-solutions` manda o consumidor ter `ObservabilityAdapter` e os
  pacotes do OpenTelemetry. Com o motor, a composição é dele, e compor por fora conflita. Entra como
  aprendizado, sem ADR, porque é a skill que ficou para trás.

**Perguntas em aberto:** nenhuma nova. Segue a decisão do autor, que não é pergunta do canônico, de medir ou
não o caminho do desfazer.
