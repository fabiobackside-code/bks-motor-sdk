# Critério do canonize de 2026-12-08 — CONTEXT v27

**Origem:** `/bks:canonize` pedido pelo autor depois do fechamento da 4c-2, em 2026-12-07, com o
`STATUS.md` apontando o canônico defasado pela 4c-1 e pela 4c-2.

**O que foi lido:** o CONTEXT v26, arquivado em `docs/history/CONTEXT-v26-2026-12-03.md`. Do fechamento da
4c-1, o Status e o Resultado das TASKs 125 a 128 e o Status final da `FEAT-pendente-decisao.md`, do
`TEST-pendente-decisao.md` e do `INDEX-pendente-decisao.md`. A 4c-2 inteira: a
`FEAT-recuperacao-estorno.md`, com as regras 1 a 46 e os critérios `CA-01` a `CA-26`, o
`TEST-recuperacao-estorno.md`, o `INDEX-recuperacao-estorno.md`, o Status, o Resultado e os desvios das
TASKs 129 a 143 e o ADR-062, itens 1 a 5. A correção do commit `5515fb5`, pelo `git show --stat` e pelo
item "Correção posterior" da TASK-138. O `STATUS.md`, seção "Desvios da 4c-2 que o canônico precisa
levar" e as decisões de 2026-12-07. Para conferir números e formas que as specs não fixam, o código: o
`BksErrorCodes.cs`, os enums `BksStatus`, `BksAllowedAction` e `BksExecutionMode`, o `ActionMask.cs`, a
`bks.spx_log_transaction`, a `bks.spx_idempotency`, o uso de `ExecutionTimeout` e a seção da recuperação
do `app/dotnet/ARCHITECTURE.md`. O material de `docs/input/` e `docs/design/` não mudou desde a v22 e não
foi relido. Para a divergência com skill, o `SKILL.md` da `bks-dotnet-solutions` 3.1 no kit `bks` 1.3.0,
a versão mais alta instalada, procurando o modo `motor`.

**Critério:**
- consolidação incremental: mudam as seções do modo, do TXC, do catálogo, do registro, do ciclo de vida,
  do log, da chave, do NSU, dos códigos, da sessão, das portas, da segurança, da recuperação e do
  estorno, do que o motor não garante, da API de exemplo, do escopo, dos namespaces, das perguntas, dos
  artefatos pendentes, das divergências, do glossário e da hierarquia; o resto da v26 fica como está;
- "O que mudou desde v26" substitui "O que mudou desde v25", como a v26 fez com a seção da v24; o histórico
  anterior fica nos arquivos de `docs/history/`, e a abertura ganha a linha da v26;
- spec aprovada e ADR fechado têm precedência sobre a v26; onde contradizem, a decisão fechada venceu e a
  linha da tabela de mudanças traz as duas fontes, sem marcar incerteza;
- os desvios das TASKs são o comportamento real: o canal no encerramento recusa com `60706`, estornar o
  próprio estorno recusa com `40012`, o passo do encerramento fica com a action `Execute`, o reenvio do
  estorno concluído passa pela leitura da chave no `ReversalCheck`, e o exemplo ganhou a recusa `62105`;
- a origem da recusa da `spt` na corrida do estorno é `SqlBusiness`, pelo Resultado da TASK-143, e não a
  "origem `Spt`" que a FEAT e o TEST escrevem, porque o enum não tem esse valor;
- a contagem de constantes vem do código: 49; a v26 dizia 42, e a soma certa até a 4c-1 era 44;
- os renomes `BksPendingKey` para `BksTransactionKey` e `PendingModeRequiresLog` para `OperationRequiresLog`
  valem em todo o documento, e o nome antigo aparece só para dizer que mudou;
- a decisão reconfirmada pelo autor em 2026-12-07, o estorno sem conferência de quem fez a original, entra
  em § Segurança e em § Recuperação e estorno, com o ADR-062 item 3 e o `STATUS.md` como fonte;
- duas incoerências sem decisão fechada viram pergunta, sem escolha do canonize: o `ExecutionTimeout` das
  options sem uso na apuração, e o estorno automático da `[50]` crítica diante da etapa 1 do `Cancel` que
  só marca a linha em `P`;
- a seção da recuperação do `app/dotnet/ARCHITECTURE.md` entra como fonte de um detalhe só, a chave
  concluída ou aguardando sem linha no log que recusa com `60706`, porque a FEAT não o cobre e a TASK-142
  conferiu o documento.

**Resultado:** CONTEXT v27, rascunho, 2674 linhas; duas perguntas em aberto; quatro divergências com
skill: a exceção do `IOptions<T>` e três aprendizados da `bks-dotnet-solutions`, o do reenvio, o da 4c-1,
atualizado com as decisões entregues, e o novo da 4c-2.

**Respostas do autor na mesma sessão (2026-12-08):** a option `BksEngineOptions.ExecutionTimeout` sai antes
do 1.0.0 e passou a artefato pendente do release; a pergunta do estorno automático sobre a etapa 1 do
`Cancel` fica aberta para a entrevista da 4d. Ficou uma pergunta em aberto.
