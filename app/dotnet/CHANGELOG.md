# Histórico do Bks.Engine

## 2.0.0 — 2026-12-30

A transação é do banco. A procedure de negócio abre o log, faz o efeito, fecha o log e roda o `COMMIT`, numa
`CALL` só enviada pelo motor. Quebra o contrato da `2.0.0-rc.5`; o guia está em "Migrar de uma prévia do 2.0", no
`MIGRATION.md`.

O banco da rc.4 não precisa ser recriado. Os scripts instalam por cima dele e mantêm as rotinas que a rc.4 chama,
para as duas versões usarem o mesmo banco durante a virada.

### O que muda

- A procedure de gravação tem seis parâmetros: `pHeader`, `pPayload`, `pRequest` e os três de saída `pState`,
  `pOutput` e `pError`. O corpo chama `bks.spxTransactionOpen` e `bks.spxTransactionClose`.
- `PrepareAsync` prepara a transação de duas fases. `ExecuteAsync` na linha `TwoPhase` roda o fluxo inteiro.
- `ValidateAsync` roda só a validação, sem chave e sem log, com a nova fase `BksPhase.Validate`.
- O cabeçalho leva `actions`, `fromStatus` e `toStatus`.
- A confirmação e o desfazimento são uma `CALL`, que trava a linha do log no `Open`.
- O registro no catálogo recusa a linha sem procedure, a de outro contrato e a procedure fora do template.
  `bks.fcnCatalogDefects()` lista as procedures do catálogo fora do template.
- A consulta passa por `bks.spxQueryRun`, que roda só leitura.
- `Open` põe o `lock_timeout` no tempo limite da linha; o comando da gravação espera esse tempo mais 5 segundos.
- Erros novos: `40413` `PROCEDURE.STATEMISSING` e `50103` `DATABASE.OUTCOMEUNKNOWN`, para a queda e o tempo esgotado
  depois do envio. A espera por trava além do limite é `50102` `DATABASE.TIMEOUT`.

### O que sai

- `BksProcessingStep` e `BksProcessingContext`: o efeito de negócio fica na procedure.
- `BksTransactionContract`, os tipos dele e `.Contract<T>()`.
- `40411` `STEP.TRANSACTIONENDED` e o evento `bks.transaction.ended`.

## 2.0.0-rc.5 — 2026-12-29

Fecha a revisão da `2.0.0-rc.4`. Muda o código de um caso da chamada tipada. O esquema SQL não muda em relação à
rc.4.

### O que muda

- A transação gravada cuja saída não converte para o tipo da chamada tipada passa a ser `40412`
  `CATALOG.RESPONSEUNREADABLE`, com o número de autorização em `BksError.AuthorizationCode`. O `40410` fica só para
  quando nada foi gravado.
- `BksError` ganha a propriedade opcional `AuthorizationCode`.
- `BksReply`, `BksLogEntry` e `BksPreparedEntry` ganham construtor público sem parâmetros.

### Correções

- A queda da conexão durante uma etapa em código deixa de voltar como `STEP.TRANSACTIONENDED`: é erro de
  Infraestrutura, sem o evento `bks.transaction.ended`.
- O `STEP.TRANSACTIONENDED` nascido de exceção traz o stack trace dela, e o span fica com status de erro.

## 2.0.0-rc.4 — 2026-12-29

Fecha a revisão da `2.0.0-rc.3`. Quebra o contrato da rc.3 em cinco tipos públicos e na decisão repetida.

**O banco criado por uma prévia anterior precisa ser recriado.** O log ganha a coluna `decisionSensitiveDigest` e
não há migração de dados.

### O que muda

- A decisão repetida só é reenvio com a mesma entrada, o mesmo valor nos campos sensíveis e o mesmo usuário. Fora
  disso, é `40505` `TWOPHASE.CONFLICT`.
- A decisão de linha com campo sensível pede a chave de HMAC (Hash-based Message Authentication Code) do tenant.
- `BksReply`, `BksLogEntry` e `BksPreparedEntry` têm propriedades `init` e nenhum construtor público.
- `BksIdentity` e `BksTenant` passam a ser criados com inicializador de objeto, com propriedades `required init`.
- Erros novos: `40203` `KEY.TOOLONG`, para a chave acima de 200 caracteres, e `40411` `STEP.TRANSACTIONENDED`, para a
  etapa que encerra a transação do motor, com o evento `bks.transaction.ended` no span.

### Correções

- A etapa que engole o erro do `COMMIT`, ou faz `ROLLBACK`, deixa de passar como falha comum do banco.
- O JSON com chave repetida volta como `INPUT.NOTJSON`, sem exceção.
- O nome do campo desconhecido deixa de ir à telemetria.
- A trava e a conclusão da decisão usam o tempo limite da linha do catálogo.
- A procedure sem `pOutput` ou `pError` na resposta volta como `CATALOG.OUTPUTINVALID`, sem exceção.
- A saída que não converte para o tipo da chamada tipada volta como `CATALOG.OUTPUTINVALID`, sem exceção.
- O contêiner pode ser descartado de forma síncrona.
- A API de exemplo recusa depósito e pagamento com valor menor ou igual a zero.

## 2.0.0-rc.3 — 2026-12-29

O código da transação passa a ser numérico, e três defeitos são corrigidos. Quebra o contrato da `2.0.0-rc.2`.

**O banco criado por uma prévia anterior precisa ser recriado.** O tipo das colunas do código mudou e não há
migração de dados. Os scripts SQL derrubam as assinaturas antigas das rotinas, mas não convertem tabelas.

### O que muda

- O código é um inteiro maior que zero; o texto vira a tag, obrigatória, só de descrição.
- `bks.transactionCatalog` ganha `tag`, e `code` e `reverses` passam a `integer`. `bks.transactionLog` passa a
  `transactionCode integer` e ganha `transactionTag`.
- `bks.spxCatalogRegister(pCode integer, pTag text, ...)`, com `pReverses integer`, e
  `bks.spxCatalogActivate(pCode integer, pVersion)`.
- `ExecuteAsync`, `QueryAsync`, `ReverseAsync`, `BksCodeAttribute`, `BksEngineBuilder.Transaction` e
  `IBksAuthorizer.AuthorizeAsync` recebem `int`.
- `BksTransactionContext`, `BksLogEntry` e `BksPreparedEntry` levam o código inteiro e `TransactionTag`. O
  cabeçalho `pHeader` leva `transactionCode` número e `transactionTag`; a telemetria, `bks.transaction.code`
  número e `bks.transaction.tag`.
- Erro novo `40410` `CATALOG.OUTPUTINVALID`.

### Correções

- O `COMMIT` feito por etapa em código na confirmação ou no desfazimento passa a ser barrado; a preparada continua
  preparada.
- O corpo que não é objeto JSON na decisão volta como `INPUT.NOTJSON`, sem exceção.
- A saída que não é objeto JSON volta como `CATALOG.OUTPUTINVALID`, sem exceção, e tudo é desfeito.

## 2.0.0-rc.2 — 2026-12-29

Corrige três pontos de segurança da `2.0.0-rc.1`. Não muda contrato público.

- A origem do erro do banco deixa de levar o texto da mensagem, que a procedure pode compor com valor de campo.
  Ficam o nome da procedure, o SQLSTATE e a tabela, a coluna e a restrição.
- O HMAC (Hash-based Message Authentication Code) do campo sensível passa a incluir o tenant, o canal, a chave
  de idempotência, o usuário e o código. O mesmo valor sensível em transações diferentes deixa de dar o mesmo
  resumo. As linhas gravadas pela rc.1 não batem mais no reenvio com campo sensível.
- A API de exemplo tira a origem e o stack trace do erro também na consulta ao log, fora de `Development`.

## 2.0.0-rc.1 — 2026-12-29

Fecha as escolhas da construção que estavam abertas e troca o modelo de erro. Quebra o contrato do
`2.0.0-alpha.3` no erro, no `pError` da procedure e no `BksTenant`.

### O que muda

- O erro tem código numérico, tag em texto estável, tipo e descrição, mais campo, origem e stack trace quando
  houver: `BksError(int Code, string Tag, BksErrorKind Kind, string Description, ...)`.
- Três tipos: `Business` de 60000 a 69999, `System` de 40000 a 49999 e `Infrastructure` de 50000 a 59999. A
  entrada fora do layout, o acesso e o conflito passam a ser `System`.
- `BksErrorCodes` traz o número e a tag de cada erro do motor, como `KeyConflict` e `KeyConflictTag`.
- A procedure recusa com `pError` `{"code": 61000–69999, "tag", "description", "field"}`. Fora disso, a recusa é
  `40407` `CATALOG.REFUSALINVALID`, e tudo é desfeito.
- O erro do banco que não é de disponibilidade passa a ser `System`: `40408` `PROCEDURE.FAILURE` na procedure e
  `40409` `DATABASE.ERROR` nos comandos do motor. A origem leva o nome da procedure, o SQLSTATE e a mensagem.
- O reenvio confere o campo sensível pelo HMAC-SHA256, com a chave do tenant em `BksTenant.SensitiveKey`. O
  outro valor no campo sensível dá `KEY.CONFLICT`. O log ganha a coluna `sensitiveDigest`.
- A API de exemplo escolhe o status HTTP pelo código e devolve o erro inteiro.

### Confirmadas sem mudança

- Os nomes das colunas do catálogo e do log, `bks.spxCatalogActivate`, a chave única por tenant e canal, uma
  etapa de cada tipo por código com `requiresCode`, e o pós-processamento sem garantia de entrega.

## 2.0.0-alpha.3 — 2026-12-28

Reescrita do motor. Quebra o contrato do 1.0.0 inteiro, na API pública, no esquema SQL e na assinatura da
procedure. O caminho está em `MIGRATION.md`.

### O que entra

- Sessão por tenant: tenant, banco e identidade são resolvidos na abertura, e um motor atende vários tenants.
- Transação em fase única com 4 idas ao banco e 1 commit, contra 6 idas e 3 commits do 1.0.0.
- Catálogo `bks.transactionCatalog` por código e versão. A transação nasce no banco; o C# registra só a que
  tem etapa em código.
- Conferência do JSON pelo layout do catálogo, com um erro por campo. O campo sensível não vai ao log.
- Procedure de quatro parâmetros em JSON: cabeçalho, entrada, saída e recusa.
- Contrato do cliente, para procedures que já existem com outra assinatura.
- Cinco etapas fixas, as quatro em código opcionais, que rodam em toda fase.
- Contexto da transação: um conjunto fixo do motor e um espaço do cliente.
- Número de autorização (NSU) em toda transação gravada. Ele e a chave de idempotência localizam a transação.
- Duas fases para a saga do cliente: preparar, e depois confirmar ou desfazer com entrada nova. O campo
  preenchido na preparação fica fixo.
- Estorno como código próprio do catálogo, um por original.
- Consulta das preparadas abertas.
- API de exemplo em `samples/Bks.Engine.Sample.Api`, para teste manual.
- Solution com o motor e os testes em `src/`, `src/Bks.Engine` e `src/Bks.Engine.Tests`, e a API de exemplo em
  `samples/`. Os serviços internos ficam em `Domain/Services`.

### O que sai

- `BksEngineOptions` com tenant fixo, `IBksSessionFactory` e `BksRequestHeader`.
- Envelope, executor e as mensagens por ação.
- `ExecutePendingAsync`, `EvaluateAsync`, `RecoverAsync`, `RecoverByKeyAsync` e `CloseUnknownAsync`.
- A compensação automática dentro do motor: a perna externa é da saga do cliente.
- Os códigos de erro numéricos, no lugar de códigos em texto como `INPUT.REQUIRED`.
- O cache de idempotência do consumidor, o provedor de segredo e o de data de referência.
- `AddBksEngineTelemetry`: o motor emite spans e medidas na fonte `Bks.Engine`, e o exportador é da aplicação.
