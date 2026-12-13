# Critério do canonize de 2026-12-13 — CONTEXT v28

**Origem:** `/bks:canonize` pedido pelo autor depois do fechamento da 4d, em 2026-12-11, e da correção do
commit `f01428e`, em 2026-12-13, com o canônico ainda na v27.

**O que foi lido:** o CONTEXT v27, arquivado em `docs/history/CONTEXT-v27-2026-12-13.md`. A 4d inteira: a
`FEAT-validacao-posprocessamento-avaliacao.md`, com as regras 1 a 53, a tabela de erros, as entidades, o
pipeline, as integrações e o fora de escopo; o Status do TEST e do INDEX; o Resultado e os desvios das
TASKs 144 a 159; o ADR-063 e o ADR-064. A correção do commit `f01428e`, pela mensagem e pelo diff do
`PostProcessing.cs`. Para conferir números e formas que as specs não fixam, o código: o `BksErrorCodes.cs`,
com 51 constantes. O `docs/canonical/VOCABULARIO.md`, para conferir a regra 43 da FEAT e os nomes do
envelope, da semente e do contexto. O material de `docs/input/` e `docs/design/` não mudou desde a v22 e
não foi relido. Para a divergência com skill, o `SKILL.md` e o `references/txc-base.md` da
`bks-dotnet-solutions` 3.1 no `prj-bks-kit`, procurando o modo `motor`.

**Critério:**
- consolidação incremental: mudam a abertura, as seções de steps, do catálogo, dos modos, do ciclo de
  vida, dos códigos, das options, do estorno, do escopo transacional, do que o motor não garante, dos
  spans, da API de exemplo, das perguntas, dos artefatos pendentes, das divergências, do glossário e da
  hierarquia; o resto da v27 fica como está;
- "O que mudou desde v27" substitui "O que mudou desde v26"; o histórico anterior fica em
  `docs/history/`, e a abertura ganha a linha da v27;
- spec aprovada e ADR fechado têm precedência sobre a v27; onde contradizem, a decisão fechada venceu e a
  linha da tabela de mudanças traz as duas fontes, sem marcar incerteza. Assim entram a `[50]` sem
  padrão de criticidade, no lugar do "padrão é não crítica", e o booleano obrigatório, no lugar da falha
  de composição;
- a pergunta da v27 sobre a etapa 1 do `Cancel` sai das perguntas e da marca `[!uncertain]`, respondida
  pelo ADR-063;
- os desvios das TASKs são o comportamento real. A `bks.spx_reverse_transaction` e a recuperação mudaram
  fora da lista das TASKs 148 e 156. O motor acrescenta o `60999` às falhas sem erro de negócio. O nome do
  `step.10` é constante interna, e o `exclusiveMinimum` saiu do `input_schema` do pagamento;
- a correção do commit `f01428e` entra como regra da falha da `[50]`, com o commit como fonte;
- a regra 43 da FEAT manda os códigos ao `VOCABULARIO.md`, que só lista tipos e exclui membros; sem
  decisão fechada, vira pergunta, sem escolha do canonize;
- o caminho do desfazer sem medição fica registrado como decisão do autor pendente, fora das perguntas do
  canônico;
- os nomes do envelope, da semente e do contexto saem dos artefatos pendentes, porque o `VOCABULARIO.md`
  já os traz como `entregue`.

**Resultado:** CONTEXT v28, rascunho, 2779 linhas; uma pergunta em aberto; cinco divergências com skill: a
exceção do `IOptions<T>` e quatro aprendizados da `bks-dotnet-solutions`, o do reenvio, o da 4c-1, o da
4c-2 e o novo da 4d. A guarda de escrita não acusa frase longa nova em relação à v27.
