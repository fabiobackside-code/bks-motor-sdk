# Guia de debug — Bks.Engine

Este guia é para quem opera ou mantém um serviço que usa o `Bks.Engine` e precisa explicar uma transação
que falhou, travou ou terminou de um jeito inesperado. Ele parte do que você tem na mão.

- **Você tem um código de erro.** Vá à [tabela de códigos](#2-os-códigos-de-erro), que diz a causa e onde
  olhar primeiro, e siga para a consulta ou o caso indicado.
- **Você tem um trace.** Comece por [ler o trace](#1-ler-o-trace-de-uma-transação): o span da operação
  traz os códigos, o número da transação e a chave, que levam às consultas.
- **Você tem uma chave ou um número de transação.** Vá direto às [consultas](#3-consultas-prontas).

Três termos aparecem em todo o guia. O NSU (número sequencial único) é o `transaction_id` da linha do log,
que o motor devolve em `TransactionSeqLogId`. A chave é a linha de `bks.idempotency`. A trilha é a
sequência de linhas de `bks.idempotency_attempt` da mesma chave.

O motor fala com o banco só por stored procedure. As `spt` são do consumidor, uma por transação; as `spx` e
as `fcn` são do motor, no schema `bks`. O estado durável fica em três tabelas:

| Tabela | O que guarda |
|---|---|
| `bks.business_log` | o log de negócio, uma linha por transação; é a fonte de verdade do desfecho |
| `bks.idempotency` | a chave, com `status` 1 em andamento, 2 concluída, 3 falhou, 4 aguardando decisão |
| `bks.idempotency_attempt` | a trilha da chave, uma linha por chamada que mudou o estado |

O catálogo, `bks.transaction_catalog`, diz qual `spt` roda cada código, o tempo limite e se o código grava
log, usa chave e leva a regra para a `spt`. Não há tabela de journal: o log, a chave e a trilha fazem esse
papel.

## 1. Ler o trace de uma transação

O motor emite pela fonte e pelo medidor `Bks.Engine`. Sem ouvinte, nenhum span é criado. O host liga a
telemetria com `AddBksEngineTelemetry`, ou acrescenta a fonte e o medidor ao provider dele.

### A forma do trace

Uma chamada a `ExecuteAsync` num código com log e chave, feita pela API de exemplo, gera esta árvore:

```text
POST /wallet/payments                   span Server da API de exemplo
├── bks.session.open                    abertura da sessão
│   └── bks.session.secret              ida à porta de segredo
└── bks.transaction.execute             a operação pública
    ├── bks.catalog.resolve             leitura da linha ativa do catálogo
    ├── step.10                         validação da entrada, quando registrada
    ├── step.20                         etapa da chave, só com uses_idempotency
    │   └── bks.idempotency.check       consulta ao cache e à chave
    ├── step.40                         o executor e a compensação
    │   ├── CALL {spt}                  Validate, quando a action chama a spt
    │   ├── CALL {spt}                  Execute
    │   ├── CALL {spt}                  Confirm
    │   └── CALL {spt}                  Cancel, só na compensação
    └── step.50                         pós-processamento, quando registrado
```

As outras operações trocam o nome do span da operação: `bks.transaction.execute_pending`,
`.evaluate`, `.confirm`, `.cancel`, `.recover`, `.close` e `.reverse`. As que leem a transação no log ganham
o filho `bks.transaction.read`: as duas decisões, a recuperação, o encerramento e o estorno.

Fora da API de exemplo, o span `Server` é o do seu host, quando ele instrumenta as requisições. Sem isso, os
spans do motor ficam na raiz do trace.

### O que cada span responde

| Span | Atributos | O que ele responde |
|---|---|---|
| `bks.session.open` | `bks.channel`, `bks.identity.refusal` | a sessão abriu? Na recusa de identidade, o motivo real: `resolver_refused` ou `tenant_mismatch` |
| `bks.transaction.{operação}` | `bks.transaction.code`, `bks.channel`, `bks.transaction.id`, `bks.authorization.refusal`, `bks.exception.type` | qual código, qual NSU, qual o desfecho; os eventos `bks.error` estão aqui |
| `bks.catalog.resolve` | `bks.transaction.code` | o catálogo respondeu? |
| `step.20` e `bks.idempotency.check` | `bks.idempotency.key`, `bks.idempotency.outcome`, `bks.idempotency.replay`, `bks.idempotency.cache.outcome` | quem respondeu à chave e se a resposta é reenvio |
| `step.40` | `bks.transaction.code` | o executor falhou? |
| `CALL {spt}` | `db.stored_procedure.name`, `bks.transaction.action`, `db.system.name`, `db.operation.name` | qual `spt`, em qual action, e se a chamada falhou |
| `step.50` | `bks.postprocessing.critical` | o pós-processamento é crítico? |

O `bks.idempotency.outcome` vale `registered` quando a chamada abriu a chave, `replayed` quando a resposta é
de uma chamada anterior, `in_progress` quando a chave está em andamento e `key_conflict` quando a chave é de
outro código ou outra sessão chegou antes. Um segundo `bks.idempotency.check` aparece quando o motor escreve
na chave depois do executor; a falha dessa escrita fica nele e não muda o resultado.

### Os eventos de erro

Na falha, o span da operação termina com status de erro e ganha um evento `bks.error` por erro da coleção,
na ordem dela. Cada evento leva:

| Atributo | O que é |
|---|---|
| `error.type` | a natureza: `Contract`, `Infrastructure`, `Business` ou `Security` |
| `bks.error.code` | o código, que leva à [tabela](#2-os-códigos-de-erro) |
| `bks.error.source` | onde o erro nasceu: `Arquivo.Membro` no motor, ou o `source` que a `spt` declarou no `p_error` |

A mensagem não entra no span. O primeiro evento costuma ser a causa. O último é, quase sempre, o
reportável `Business` que o motor acrescenta a toda falha: o `60999` por padrão, ou o `DefaultFailureCode`
das options.

Duas sequências pedem atenção. O `50204` depois de outro erro diz que a compensação falhou. O `50205` diz
que o pós-processamento crítico falhou e que o motor tentou desfazer a transação; com um `50204` depois
dele, o desfazer falhou. Nesse caso o span da operação ganha também o evento `bks.reversal.automatic`, com
o desfecho em `bks.outcome`.

A exceção inesperada vira `50002`, com o tipo dela em `bks.exception.type`, sem a mensagem. O span
`CALL {spt}` que falhou fica com status de erro, mas sem evento: o código está no span da operação.

### Do trace ao banco

Três atributos levam do trace às tabelas:

- `bks.transaction.id`, no span da operação, é o `transaction_id` de `bks.business_log`;
- `bks.idempotency.key`, no `bks.idempotency.check`, com `bks.channel`, é a chave em `bks.idempotency`;
- `bks.tenant.id`, no recurso do serviço quando o motor compõe a telemetria, é o `tenant_id` das três tabelas.

O canal ausente é gravado como texto vazio nas três tabelas. Use `''` nas consultas quando o span não traz
canal.

A chave de idempotência vai crua ao `bks.idempotency.check`. Quem lê os traces pode reenviá-la e receber a
primeira resposta da transação. Por isso o acesso ao backend de traces é controle de segurança, com o mesmo
cuidado que o acesso ao banco. Não copie a chave para chamado, chat ou log de texto livre.

### As métricas

| Instrumento | Para que olhar |
|---|---|
| `bks.transaction.duration` | a duração por `bks.operation`, código e `bks.outcome`; recusa e cancelamento incluídos |
| `db.client.operation.duration` | a duração de cada `spt` por action; `error.type` na falha |
| `bks.idempotency.outcomes` | a taxa de `in_progress` e de `key_conflict`, que denuncia chave presa ou reuso |
| `bks.idempotency.cache.failures` | as falhas do cache de idempotência |
| `bks.postprocessing.reversals` | os estornos automáticos, com o desfecho do desfazer |
| `bks.session.open.duration` | a abertura da sessão, com o canal e o desfecho |

Na métrica, o código sem registro aparece como `unregistered`, e `error.type` é a natureza do erro, nunca o
código. NSU, chave, usuário e dispositivo ficam só no span.

### Ver o trace na máquina local

A API de exemplo, em `samples/Bks.Engine.Sample.Api`, compõe a telemetria pelo motor e exporta por
OpenTelemetry Protocol (OTLP). Ela abre um span `Server` por rota, pai dos spans do motor, com o método, a
rota, o canal, o código, a operação, o status HTTP e se a `Idempotency-Key` veio, sem o valor dela.

Suba o painel do .NET Aspire, que recebe OTLP:

```shell
docker run --rm -d -p 18888:18888 -p 4317:18889 --name aspire-dashboard mcr.microsoft.com/aspire/dashboard:latest
```

Rode a API a partir de `app/dotnet/`, chame uma rota do `Bks.Engine.Sample.Api.http` e abra
`http://localhost:18888`. O token do login está no log do contêiner, em `docker logs aspire-dashboard`. O
serviço aparece como `bks-engine-sample-api`, ou com o valor de `Sample:Telemetry:ServiceName`.

## 2. Os códigos de erro

Toda falha volta em `BksResult<T>` como uma coleção de `BksError`, com natureza, origem, código, mensagem e
fonte. O consumidor trata o código pela constante de `BksErrorCodes`, e não pelo número. A origem diz quem
falou:

| Origem | Quem |
|---|---|
| `Engine` | o próprio motor |
| `SqlRuntime` | o banco, fora da procedure: a procedure ausente, o tempo esgotado, outro `SQLSTATE` |
| `SqlTransaction` | a `spt`, num erro declarado que não é de negócio, como o `50500` |
| `SqlBusiness` | a `spt`, numa recusa de negócio declarada no `p_error` |
| `Network` | a conexão com o banco |
| `Application` | o código do consumidor |

### Abertura da sessão

| Código | Constante | Natureza | Causa | Onde olhar |
|---|---|---|---|---|
| `40001` | `InvalidSessionHeader` | `Contract` | `DeviceId` vazio no cabeçalho da sessão | o `BksRequestHeader` que o host montou |
| `50001` | `UnexpectedSessionFailure` | `Infrastructure` | uma porta lançou exceção na abertura | `bks.exception.type` no `bks.session.open` |
| `52001` | `SecretUnavailable` | `Infrastructure` | a string de conexão não está na porta de segredo | o `ConnectionSecretName` das options e o `IBksSecretProvider` registrado |
| `52002` | `ConnectionStringRefused` | `Infrastructure` | a string não se lê, não tem `Host` ou `Database`, ou falta `SSL Mode` com host remoto | a política de conexão; host que não é `localhost` nem `127.0.0.1` exige `Require`, `VerifyCA` ou `VerifyFull` |
| `52003` | `ReferenceDateUnavailable` | `Infrastructure` | o provedor da data de referência falhou | o `IBksReferenceDateProvider` do host |
| `70001` | `IdentityRefused` | `Security` | usuário ausente, credencial recusada ou tenant diferente do das options | `bks.identity.refusal` no `bks.session.open`; a resposta é a mesma nos três casos |

### Contrato da chamada

| Código | Constante | Natureza | Causa | Onde olhar |
|---|---|---|---|---|
| `40002` | `TransactionNotRegistered` | `Contract` | o código não tem registro na composição | o `AddBksTransaction` do host |
| `40003` | `TransactionTypesMismatch` | `Contract` | `TIn` ou `TOut` diferentes dos do registro | a chamada contra o registro |
| `40004` | `BodyTypeMismatch` | `Contract` | o tipo do corpo da mensagem não bate com o `input_schema` | a mensagem lista o que falta, o que sobra e o tipo que não bate |
| `40005` | `PayloadViolatesInputSchema` | `Contract` | o valor enviado viola o `input_schema`, um erro por violação | a mensagem nomeia a violação |
| `40006` | `TwoTransitionsInMask` | `Contract` | duas actions transicionadoras na mesma máscara | defeito do motor; o executor do consumidor não provoca |
| `40007` | `IdempotencyKeyRequired` | `Contract` | chave nula, vazia ou só com espaços num código com `uses_idempotency`, ou no encerramento | a chave passada à operação |
| `40008` | `IdempotencyKeyAlreadyRegistered` | `Contract` | duas sessões disputaram a mesma chave, ou a chave já é de outro código | `bks.idempotency.outcome` `key_conflict`; o `transaction_code` da chave |
| `40009` | `ConcurrentSessionUse` | `Contract` | a mesma sessão recebeu duas chamadas ao mesmo tempo | o host, que compartilhou a sessão entre tarefas |
| `40010` | `ExecutionInProgress` | `Contract` | a chave está em 1, em andamento | a chamada original ainda rodando, ou a [chave travada](#4-chave-travada) |
| `40011` | `OperationRequiresLog` | `Contract` | modo pendente, decisão, recuperação, encerramento ou estorno num código sem `writes_log` | a coluna `writes_log` do catálogo |
| `40012` | `ReversalOfOtherCode` | `Contract` | a original informada é de outro código que o desfeito pelo estorno | o `.Reverses` do registro contra o código do `BksTransactionKey` |
| `40013` | `ReversalRouteMismatch` | `Contract` | código de estorno por `ExecuteAsync` ou `ExecutePendingAsync`, ou `ReverseAsync` com código sem ligação | o `.Reverses` do registro |
| `40014` | `PendingDecisionNotAllowed` | `Contract` | o pós-processamento decidiu a pendente fora do crítico, com falha, ou duas vezes | o registro do pós e a chamada ao `decision` |
| `70002` | `NotAuthorized` | `Security` | a porta de autorização negou o código | `bks.authorization.refusal` no span da operação, com usuário, aprovador e dispositivo trocados por `***` |

### Execução e banco

| Código | Constante | Natureza | Causa | Onde olhar |
|---|---|---|---|---|
| `50002` | `UnexpectedExecutionFailure` | `Infrastructure` | exceção de porta, fábrica, executor ou pós-processamento | `bks.exception.type` no span da operação |
| `50101` | `CatalogEntryNotFound` | `Infrastructure` | o código não tem linha ativa no catálogo | `bks.transaction_catalog`, coluna `active` |
| `50102` | `CatalogEntryUnreadable` | `Infrastructure` | schema do catálogo que não se lê, ou `spt_name` fora de `schema.nome` em minúsculas | `input_schema`, `output_schema` e `spt_name` da linha ativa |
| `50103` | `SptNotFound` | `Infrastructure` | o banco respondeu `42883`: a procedure chamada não existe com aquela assinatura | [procedure ausente](#6-procedure-ausente-ou-schema-desatualizado) |
| `50104` | `SptTimeout` | `Infrastructure` | o tempo limite da `spt` esgotou; o desfecho fica em aberto | [tempo limite](#8-tempo-limite-e-cancelamento); `timeout_seconds` do catálogo |
| `50105` | `DatabaseFailure` | `Infrastructure` | outro `SQLSTATE`, que vai na mensagem, ou a conexão que não abre | o `SQLSTATE` na mensagem do erro; `42501` é [permissão negada](#7-permissão-negada-42501) |
| `50106` | `SptReplyOutOfContract` | `Infrastructure` | `p_error` ilegível ou com `type` desconhecido, `Execute` com log sem `transaction_id`, ou saída que não desserializa no tipo | a mensagem diz qual; o retorno da `spt` |
| `50107` | `OutputViolatesOutputSchema` | `Infrastructure` | a saída da `spt` viola o `output_schema` | `p_payload_out` contra o `output_schema` do catálogo |
| `50201` | `TransitionWithoutSptCall` | `Infrastructure` | a action transicionadora devolveu sucesso sem chamar a `spt` | a action sobrescrita no executor |
| `50202` | `SecondSptCall` | `Infrastructure` | a action chamou a `spt` duas vezes | a action sobrescrita no executor |
| `50203` | `CallCancelledBeforeConfirm` | `Infrastructure` | o token da chamada cancelou entre o `Execute` e o `Confirm`; é a causa do `Cancel` | [cancelamento](#8-tempo-limite-e-cancelamento); `info_cancel` do log |
| `50204` | `CompensationFailed` | `Infrastructure` | o `Cancel` da compensação ou do desfazer falhou | [compensação que falhou](#5-compensação-que-falhou) |
| `50205` | `CriticalPostProcessingFailed` | `Infrastructure` | o pós-processamento crítico falhou, e o motor tentou desfazer | o erro do pós antes dele na coleção; `info_cancel` do log |
| `50301` | `CriticalIdempotencyCacheFailed` | `Infrastructure` | o cache de idempotência declarado crítico falhou | o evento `bks.error` do `bks.idempotency.check` e o próprio cache |
| `50500` | `SptUnexpectedFailure` | `Infrastructure` | falha inesperada dentro da `spt`, capturada pelo bloco `EXCEPTION` do template | `bks.error.source` traz a `spt`; o `SQLSTATE` não chega ao motor, veja [o caso](#6-procedure-ausente-ou-schema-desatualizado) |
| `50600` | `SptCalledWithoutLog` | `Infrastructure` | uma `spt` que grava foi chamada sem o bit de registro | `writes_log` falso no catálogo para uma `spt` com `c_persists` verdadeiro |

### Decisão, recuperação, encerramento e estorno

| Código | Constante | Natureza | Causa | Onde olhar |
|---|---|---|---|---|
| `60600` | `ReversalOriginalNotFound` | `Business` | a original do estorno não existe, é de outro código ou de outro tenant | o NSU e o código no log do tenant |
| `60601` | `ReversalOriginalIsReversal` | `Business` | a original é, ela mesma, um estorno | `reversal_of` da linha |
| `60602` | `ReversalOriginalNotConfirmed` | `Business` | a original não está confirmada | `status` da linha |
| `60603` | `ReversalOriginalAlreadyReversed` | `Business` | a original já foi estornada | `reversed_at` da linha |
| `60604` | `ReversalAlreadyConfirmed` | `Business` | o desfazer de um estorno já confirmado; vem da `bks.spx_reverse_transaction` | a linha do estorno; estorno confirmado não volta atrás |
| `60700` | `DecisionHeaderMismatch` | `Business` | o cabeçalho da decisão ou do encerramento difere do gravado; a mensagem nomeia o campo, sem valores | usuário, dispositivo, canal, chave e aprovador do log, ou usuário e dispositivo da chave |
| `60701` | `NoPendingTransaction` | `Business` | não há pendente com esse NSU e código, ou a decisão não cabe no estado | `status` e `reversed_at` da linha; duas decisões simultâneas gravam uma só |
| `60702` | `ConfirmOfCancelledTransaction` | `Business` | confirmar uma pendente já cancelada | a linha com `status` `P` e `reversed_at` |
| `60703` | `CancelOfReversedTransaction` | `Business` | cancelar uma transação já estornada | `reversal_transaction_id` da linha |
| `60704` | `RehydrationReturnedNull` | `Business` | a fábrica de reidratação devolveu nulo | o `rehydrate` do registro contra a entrada em `info_execute` |
| `60705` | `CancelledByDecision` | `Business` | a causa do cancelamento pedido; o reenvio da chave cancelada a devolve | `info_cancel` do log e a chave em 3 |
| `60706` | `TransactionNotFound` | `Business` | a recuperação não achou a transação; não diz se faltou o NSU, o código ou o tenant | o NSU ou a chave, o código e o tenant; chave em 2 ou 4 sem linha no log também recusa |
| `60707` | `CloseRequiresUnknownExecution` | `Business` | encerramento de um estado que não é `ExecutionUnknown`; a mensagem nomeia o estado | a [chave travada](#4-chave-travada) |
| `60708` | `ExecutionClosed` | `Business` | a chave foi encerrada; volta no reenvio dela e na `spt` atrasada | a trilha da chave, com o passo `Execute` em 3 |
| `60999` | `TransactionNotCompleted` | `Business` | o reportável padrão que o motor acrescenta a toda falha | os erros antes dele na coleção |

### As faixas do consumidor

Todo código fora das tabelas acima é do consumidor. O que vem com origem `SqlBusiness` ou `SqlTransaction` foi
declarado pela `spt` no `p_error`, e `bks.error.source` traz o nome dela. O que vem com origem `Application`
nasceu no executor ou na validação .NET do consumidor. A nota de exemplo do schema `bks_sample` usa o `60100`.
A API de exemplo reserva uma faixa por domínio: `62100` a `62199` na carteira, `62200` a `62299` na
academia e `62300` a `62399` na clínica.

O `60999` muda de número quando o host troca o `DefaultFailureCode` das options. Procure pelo código
configurado.

## 3. Consultas prontas

As consultas usam variáveis do `psql`. Defina as que a consulta pede antes de rodá-la:

```sql
\set tenant 'demo'
\set channel ''
\set key 'a-chave-do-span'
\set nsu 1042
\set minutes 10
```

O papel de runtime lê todas as tabelas do schema `bks` e executa as funções, então as consultas rodam com
ele. Nenhuma delas lê `raw_data`, `info_execute` inteiro ou `context`, que podem trazer dado do negócio;
abra esses campos só quando a investigação pedir.

### O desfecho de um NSU

```sql
SELECT l.transaction_id,
       l.transaction_code,
       l.status,
       l.reversed_at,
       l.reversal_transaction_id,
       l.reversal_of,
       CASE
           WHEN l.status = 'P' AND l.reversed_at IS NULL THEN 'Executed'
           WHEN l.status = 'C' AND l.reversed_at IS NULL THEN 'Confirmed'
           WHEN l.status = 'P' THEN 'Cancelled'
           ELSE 'Reversed'
       END AS log_state,
       l.channel,
       l.idempotency_key,
       l.user_id,
       l.device_id,
       l.approver_id,
       l.created_at,
       l.completed_at,
       l.info_cancel -> 'input' -> 'error' AS cancel_cause,
       l.info_cancel -> 'error' AS undo_errors
FROM bks.business_log AS l
WHERE l.tenant_id = :'tenant'
  AND l.transaction_id = :nsu;
```

O `log_state` lê só o log. A recuperação do motor olha também o último passo da trilha: com um `Cancel`
com `50204` no fim, o estado é `CompensationFailed`, e não `Executed` nem `Confirmed`. Confira a trilha
pela consulta seguinte, com o `channel` e o `idempotency_key` desta linha.

O `Cancelled` com `reversed_at` e sem `reversal_transaction_id` numa linha `C` é o estorno automático do
pós-processamento crítico. O `cancel_cause` traz o erro que motivou o `Cancel`, como o `50203` do
cancelamento da chamada. O `undo_errors` aparece só na linha confirmada desfeita.

### A chave e a trilha

```sql
SELECT i.transaction_code,
       i.status,
       CASE i.status
           WHEN 1 THEN 'in_progress'
           WHEN 2 THEN 'completed'
           WHEN 3 THEN 'failed'
           WHEN 4 THEN 'awaiting_decision'
       END AS key_state,
       i.transaction_id,
       i.user_id,
       i.device_id,
       i.error,
       i.created_at,
       i.completed_at,
       floor(extract(epoch FROM now() - i.created_at))::bigint AS age_seconds
FROM bks.idempotency AS i
WHERE i.tenant_id = :'tenant'
  AND i.channel = :'channel'
  AND i.idempotency_key = :'key';

SELECT a.sequence,
       CASE a.action & 15
           WHEN 1 THEN 'Validate'
           WHEN 2 THEN 'Execute'
           WHEN 4 THEN 'Confirm'
           WHEN 8 THEN 'Cancel'
       END AS action_name,
       a.action,
       a.status,
       a.transaction_id,
       a.code,
       a.message,
       a.created_at
FROM bks.fcn_idempotency_attempt(:'tenant', :'channel', :'key') AS a;
```

O `age_seconds` é medido pelo relógio do banco, como a recuperação mede. A `action` da trilha é a máscara
gravada: o bit `16` é o de registro, e o `& 15` tira ele. Cada linha da trilha traz o estado em que a
chave ficou depois daquela chamada. A chave sem trilha devolve zero linhas.

A transação com log e sem idempotência não tem chave nem trilha: a linha do log fica com
`idempotency_key` nulo.

### As chaves presas em 1 há mais de N minutos

```sql
SELECT i.tenant_id,
       i.channel,
       i.idempotency_key,
       i.transaction_code,
       i.transaction_id,
       i.user_id,
       i.device_id,
       i.created_at,
       floor(extract(epoch FROM now() - i.created_at))::bigint AS age_seconds,
       c.timeout_seconds,
       EXISTS (
           SELECT 1
           FROM bks.business_log AS l
           WHERE l.tenant_id = i.tenant_id
             AND l.channel = i.channel
             AND l.idempotency_key = i.idempotency_key
       ) AS has_log_row
FROM bks.idempotency AS i
LEFT JOIN bks.transaction_catalog AS c
       ON c.transaction_code = i.transaction_code
      AND c.active
WHERE i.status = 1
  AND i.created_at < now() - make_interval(mins => :minutes)
ORDER BY i.created_at;
```

O `has_log_row` separa os dois casos da [chave travada](#4-chave-travada). Sem linha no log e com
`age_seconds` acima de um `timeout_seconds` maior que zero, a recuperação devolve `ExecutionUnknown`. Com
linha no log, a transação gravou e espera decisão, ou a compensação falhou.

### As chaves aguardando decisão, em 4

```sql
SELECT i.tenant_id,
       i.channel,
       i.idempotency_key,
       i.transaction_code,
       i.transaction_id,
       i.created_at,
       floor(extract(epoch FROM now() - i.created_at))::bigint AS age_seconds,
       l.status AS log_status,
       l.reversed_at
FROM bks.idempotency AS i
LEFT JOIN bks.business_log AS l
       ON l.tenant_id = i.tenant_id
      AND l.transaction_id = i.transaction_id
WHERE i.status = 4
ORDER BY i.created_at;
```

A chave fica em 4 depois do `ExecutePendingAsync` e sai dele quando a decisão conclui a chave em 2 ou 3. O
reenvio da chave em 4 devolve a saída do `Execute` como sucesso, e não `40010`.

### As pendentes no log, com e sem chave

```sql
SELECT l.transaction_id,
       l.transaction_code,
       l.channel,
       l.idempotency_key IS NOT NULL AS has_key,
       l.created_at
FROM bks.business_log AS l
WHERE l.tenant_id = :'tenant'
  AND l.status = 'P'
  AND l.reversed_at IS NULL
ORDER BY l.created_at;
```

A consulta usa o índice parcial `ix_business_log_pending`. Ela pega também a transação do modo completo que
caiu entre o `Execute` e o `Confirm`, que a recuperação apura como `Executed`.

### As compensações que falharam

```sql
WITH last_step AS (
    SELECT DISTINCT ON (a.tenant_id, a.channel, a.idempotency_key)
           a.tenant_id, a.channel, a.idempotency_key, a.action, a.code, a.created_at
    FROM bks.idempotency_attempt AS a
    WHERE a.tenant_id = :'tenant'
    ORDER BY a.tenant_id, a.channel, a.idempotency_key, a.sequence DESC
)
SELECT l.transaction_id,
       l.transaction_code,
       l.status,
       s.channel,
       s.idempotency_key,
       s.created_at AS failed_cancel_at
FROM last_step AS s
JOIN bks.business_log AS l
  ON l.tenant_id = s.tenant_id
 AND l.channel = s.channel
 AND l.idempotency_key = s.idempotency_key
WHERE s.action & 15 = 8
  AND s.code = 50204
  AND l.reversed_at IS NULL
ORDER BY s.created_at;
```

É a mesma regra da recuperação: linha sem marca e último passo da trilha um `Cancel` com `50204`. A
consulta varre a trilha do tenant inteiro; num tenant grande, acrescente um filtro por `a.created_at`.

## 4. Chave travada

**Sintoma.** O reenvio da chave recebe `40010` sempre, e o `bks.idempotency.check` mostra `in_progress`. A
[consulta das chaves presas](#as-chaves-presas-em-1-há-mais-de-n-minutos) lista a chave em 1 bem depois do
tempo limite do código.

**Causa.** A chave fica em 1 enquanto o motor conduz a transação e só sai dali por um desfecho conhecido.
Ela fica presa quando o desfecho se perde:

- o tempo limite da `spt` esgotou no `Execute`, o `50104`, e o motor não sabe se ela commitou;
- o token da chamada cancelou depois de a chave abrir e antes de o `Execute` responder;
- a `spt` foi chamada e o runner lançou exceção sem resposta;
- a aplicação caiu no meio da chamada;
- a compensação falhou, e a chave fica em 1 com a linha do log gravada.

**Onde olhar.**

1. A consulta da [chave e da trilha](#a-chave-e-a-trilha): o último passo e a idade.
2. O `has_log_row` da consulta das chaves presas, ou o desfecho do NSU quando a chave tem `transaction_id`.
3. O `RecoverByKeyAsync` com o código e a chave, que apura o estado como o motor o vê.

**O que fazer.** Decida pelo estado que o `RecoverByKeyAsync` devolve, e não pela consulta:

| Estado | O que significa | O que fazer |
|---|---|---|
| `Executing` | a chave está em 1 sem linha no log, dentro do tempo limite, ou o tempo limite é zero | esperar o tempo limite; a chamada pode estar rodando |
| `ExecutionUnknown` | a chave está em 1 sem linha no log, além do tempo limite | `CloseUnknownAsync` com o mesmo código e chave |
| `Executed` | a `spt` gravou a linha `P`, e a decisão não veio | `ConfirmPendingAsync` ou `CancelPendingAsync` com o NSU e a mesma chave |
| `CompensationFailed` | o `Cancel` falhou com a linha gravada | o caso da [compensação que falhou](#5-compensação-que-falhou) |

O `CloseUnknownAsync` só funciona com uma sessão do mesmo usuário e dispositivo que abriram a chave. Senão,
ele recusa com `60700`. Ele conclui a chave em 3 com a causa `60708` e devolve `Cancelled`. Depois dele, o
reenvio da chave devolve `60708`, e a `spt` atrasada que ainda rodava no banco recusa com `60708` sem gravar.

Se a `spt` atrasada gravar a linha antes da conclusão, o encerramento recusa com `60707` e nada muda. Rode o
`RecoverByKeyAsync` de novo: o estado passou a `Executed`, e a saída é decidir a pendente.

Com `timeout_seconds` zero no catálogo, a chave em 1 sem linha nunca vira `ExecutionUnknown`. O encerramento
recusa com `60707`, e o motor não tem outra rota para liberar a chave. Evite tempo limite zero em código com
`uses_idempotency`.

Não apague nem altere a chave à mão. Com os papéis aplicados, a escrita direta recusa com `42501`. Feita
pelo dono, ela pode liberar uma segunda execução da mesma transação, e a chave apagada sem a trilha
mistura as duas sequências na recuperação.

## 5. Compensação que falhou

**Sintoma.** A coleção de erros termina com `50204` antes do reportável. O span da operação traz o evento
`bks.error` com `50204`. O `RecoverAsync` ou o `RecoverByKeyAsync` devolve `CompensationFailed`, sem action
permitida.

**Causa.** Algo falhou depois de o `Execute` commitar, e o `Cancel` que o motor chamou para desfazer
também falhou, ou lançou. A compensação dispara com a falha que o executor devolve depois da `spt` do
`Execute`, a saída fora do `output_schema`, a recusa no `Confirm` e o cancelamento entre o `Execute` e o
`Confirm`. O mesmo `50204` aparece quando o estorno automático do pós-processamento crítico falha, depois
do `50205`.

O banco fica como a `spt` do `Cancel` o deixou. Como o bloco `EXCEPTION` dela desfaz o que ela escreveu, a
linha do log segue sem marca e a chave não muda. O motor grava na trilha um passo `Cancel` com `50204`, sem
mudar a chave.

| Onde a falha aconteceu | Linha do log | Chave | Reenvio da chave |
|---|---|---|---|
| compensação, antes do `Confirm` | `P`, sem marca | 1 | `40010` |
| estorno automático, depois do `Confirm` | `C`, sem marca | 2 | o sucesso gravado pelo `Confirm` |

**Onde olhar.**

1. O span `CALL {spt}` com `bks.transaction.action` `Cancel` e status de erro, e o código antes do `50204`.
2. A [consulta das compensações que falharam](#as-compensações-que-falharam) e a trilha da chave.
3. O `bks.error.source` do erro do `Cancel`, quando a `spt` declarou um.

**O que fazer.** Corrija a causa da falha do `Cancel` antes de qualquer nova tentativa. O motor não
compensa de novo sozinho.

- **Linha `P`.** A regra de aceitação das decisões olha só o `status` e a marca do log, e não a trilha. Por
  isso o `CancelPendingAsync` com o NSU chama o `Cancel` de novo, mesmo com a recuperação sem action
  permitida. A sessão precisa do mesmo usuário, dispositivo, canal e aprovador da execução, e a chamada
  leva a mesma chave. No sucesso, a etapa 2 do log marca a linha e conclui a chave em 3.
- **Linha `C`.** A transação está confirmada, e o desfazer só volta por estorno: `ReverseAsync` com o código
  de estorno ligado ao original. Sem código de estorno registrado, ele recusa com `40013`.

O código sem `uses_idempotency` não tem trilha. Nele, o `Cancel` que falhou não deixa rastro no banco, e a
recuperação devolve `Executed`, e não `CompensationFailed`. O único sinal é o `50204` no resultado e no
trace.

## 6. Procedure ausente ou schema desatualizado

**Sintoma.** A chamada volta com `50103`, com `50105` e um `SQLSTATE` como `42P01` na mensagem, ou com
`50500` vindo da `spt`.

**Causa.** O motor chama por nome, com parâmetros nomeados, a `spt` do catálogo e as rotinas `bks.fcn_*` e
`bks.spx_*`. O `SQLSTATE` `42883` vira `50103` em qualquer uma delas, e ele aparece em três situações:

- a `spt` do `spt_name` não foi instalada, ou o nome no catálogo está errado;
- a `spt` existe com uma assinatura antiga, sem algum parâmetro que o motor passa, como `p_expected_status`;
- uma rotina do motor falta, ou ficou de uma versão anterior sem um parâmetro novo.

Na `spt`, a mensagem do `50103` nomeia a procedure. Nas rotinas do motor, o nome vem vazio: o span que
falhou diz qual. O `50103` na leitura da chave aparece no `bks.idempotency.check`, e na recuperação, no
`bks.transaction.read`. A tabela do motor ausente devolve `50105` com `SQLSTATE` `42P01`.

Dentro da `spt`, a rotina do motor ausente ou desatualizada é capturada pelo bloco `EXCEPTION` do template e
volta como `50500`. O `p_error` da `spt` traz o `sqlstate` e o `routine`, mas o motor não os lê, e eles não
chegam ao resultado nem ao span.

**Onde olhar.**

1. O span com status de erro: `CALL {spt}`, `bks.idempotency.check` ou `bks.transaction.read`.
2. A conferência da instalação, com o dono ou o papel de runtime:

   ```shell
   psql -v ON_ERROR_STOP=1 -f app/sql/postgresql/verify/verify.sql
   ```

   Ela termina sem saída quando está tudo lá. Senão, lança exceção que nomeia o que falta, como
   `bks verify: falta a rotina bks.spx_log_transaction`. Ela confere as tabelas, os índices, a sequência, as
   rotinas, as colunas `user_id` e `device_id` da chave, os parâmetros `p_expected_status` e
   `p_fail_completed` e a versão `1.0.0` em `bks.schema_version`.
3. As `spt` do catálogo, que o `verify.sql` não confere:

   ```sql
   SELECT c.transaction_code,
          c.version,
          c.spt_name,
          p.oid::regprocedure AS installed_signature,
          'p_expected_status' = ANY (p.proargnames) AS has_expected_status
   FROM bks.transaction_catalog AS c
   LEFT JOIN pg_proc AS p
          ON p.prokind = 'p'
         AND p.pronamespace::regnamespace::text || '.' || p.proname = c.spt_name
   WHERE c.active
   ORDER BY c.transaction_code;
   ```

   O `installed_signature` nulo é a `spt` ausente.
4. Para ver o `sqlstate` e o `routine` de um `50500`, chame a `spt` numa base de teste, com os mesmos
   parâmetros, e leia o `p_error` que ela devolve. O `routine` aponta a rotina e a linha que falharam.

**O que fazer.**

- `spt` ausente ou com nome errado: instale a `spt` ou corrija o `spt_name` numa nova versão da linha do
  catálogo.
- `spt` com assinatura antiga: refaça a `spt` a partir de `app/sql/postgresql/templates/spt_template.sql`,
  com os dois ramos do `Cancel`.
- schema do motor faltando ou antigo: aplique `tables/`, `functions/`, `procedures/` e `version/`, nessa
  ordem, e rode o `verify.sql` de novo. Os scripts podem rodar de novo sem falhar.
- depois de reaplicar os scripts, rode o `bks.spx_grant_runtime` de novo, como mostra o
  [caso seguinte](#7-permissão-negada-42501).

## 7. Permissão negada (`42501`)

**Sintoma.** A chamada volta com `50105` e a mensagem `Falha do banco sem envelope, SQLSTATE 42501.`, ou com
`50500` vindo da `spt` sem causa aparente.

**Causa.** A instalação separa dois papéis. O dono instala os scripts, é dono das tabelas e escreve o
catálogo. O papel de runtime é o da string de conexão da aplicação. Depois da instalação, o dono roda:

```sql
CALL bks.spx_grant_runtime('app_runtime');
```

A procedure passa as rotinas do motor a `SECURITY DEFINER`, com `search_path` fixo. Ela tira de `PUBLIC` e do
papel de runtime toda permissão nas tabelas e rotinas do motor. Depois dá ao runtime o uso do schema, a leitura
das tabelas e a execução das rotinas, menos a dela própria. O papel que não existe lança `22023`.

O `42501` aparece quando esse arranjo quebra:

| Situação | Onde aparece | Código |
|---|---|---|
| o runtime não tem `EXECUTE` na `spt`, que é do consumidor | `CALL {spt}` | `50105` |
| o `bks.spx_grant_runtime` não rodou, ou rodou antes de uma tabela nova | `bks.catalog.resolve`, `bks.idempotency.check` ou `bks.transaction.read` | `50105` |
| os scripts foram reaplicados depois do grant | a chave, na escrita; a `spt`, na gravação do log | `50105` no motor, `50500` na `spt` |
| a `spt` escreve direto numa tabela do motor | `CALL {spt}` | `50500` |

Reaplicar os scripts desfaz parte do grant. O `CREATE OR REPLACE` mantém o dono e as permissões, mas volta
a rotina a `SECURITY INVOKER`, sem o `search_path` fixo. A `bks.fcn_idempotency` é removida e criada de
novo, e perde o que o grant tinha feito nela. Aí a rotina roda como o papel de runtime, que não escreve nas
tabelas.

**Onde olhar.**

```sql
SELECT p.oid::regprocedure AS routine,
       p.prosecdef AS security_definer,
       p.proconfig AS settings,
       has_function_privilege('app_runtime', p.oid, 'EXECUTE') AS runtime_can_execute
FROM pg_proc AS p
WHERE p.pronamespace = 'bks'::regnamespace
ORDER BY 1;

SELECT t.tablename,
       has_table_privilege('app_runtime', format('bks.%I', t.tablename), 'SELECT') AS runtime_can_read
FROM pg_tables AS t
WHERE t.schemaname = 'bks'
ORDER BY 1;
```

Toda rotina, menos o `bks.spx_grant_runtime`, deve sair com `security_definer` verdadeiro, o `search_path`
em `settings` e `runtime_can_execute` verdadeiro. Troque `app_runtime` pelo papel da sua aplicação. Para
a `spt`, rode a mesma conferência de `has_function_privilege` no schema dela.

**O que fazer.**

- Rode `CALL bks.spx_grant_runtime('<papel de runtime>')` com o dono, depois de toda instalação, reinstalação
  ou migração.
- Dê ao papel de runtime o `EXECUTE` nas `spt` e o uso do schema delas. Essas permissões são do consumidor,
  e o grant do motor não as toca.
- A `spt` não escreve nas tabelas do motor: o log e a chave passam pelas rotinas, como no template.

Não resolva com `GRANT` de escrita nas tabelas `bks` ao runtime. Quem escreve direto na chave forja o
reenvio, e quem apaga `reversed_at` libera um estorno em dobro.

## 8. Tempo limite e cancelamento

**Sintoma.** A chamada volta com `50104`, ou a aplicação recebe uma `OperationCanceledException` em vez de
um resultado.

**Causa.** O motor separa o tempo limite da `spt` do cancelamento pedido pelo chamador.

O tempo limite vem do `timeout_seconds` da linha do catálogo, que vai ao comando; zero é sem limite. O tempo
esgotado no comando, ou o `SQLSTATE` `57014` do banco, vira `50104`, com origem `Network` ou `SqlRuntime`. A
falha ao abrir a conexão é sempre `50105`, mesmo quando o driver a reporta como tempo esgotado.

O cancelamento vem do `CancellationToken` da chamada e sobe como exceção, sem virar resultado. O token já
cancelado lança antes do primeiro passo. O cancelamento que nasce dentro de uma porta ou do executor, como o
tempo limite de um `HttpClient`, não é do token da chamada e vira `50002`.

O que fica no banco depende do ponto em que a chamada parou:

| Onde parou | Compensa | Chave | O que a recuperação mostra |
|---|---|---|---|
| `50104` no `Execute` | não | fica em 1 | `Executed` se a `spt` commitou; `Executing` e depois `ExecutionUnknown` se não |
| `50104` no `Confirm` | não | fica em 1 se o `Confirm` não commitou | `Executed` se não commitou; `Confirmed` se commitou |
| cancelamento antes de o `Execute` responder | não | fica em 1 | como o `50104` no `Execute` |
| cancelamento entre o `Execute` e o `Confirm` | sim, com causa `50203` | 3, pela etapa 2 do `Cancel` | `Cancelled` |
| cancelamento no pós-processamento crítico, no modo completo, com o executor em sucesso | sim, desfaz | 3 | `Reversed`, sem `ReversalTransactionId` |
| `50105` no `Execute` | não | o motor tenta concluir em 3; com a conexão caída, a escrita falha e a chave fica em 1 | `Executed` se a `spt` commitou antes da queda |

No cancelamento entre o `Execute` e o `Confirm`, o motor chama o `Cancel` com um token novo e depois relança a
exceção. O log guarda a causa em `info_cancel -> 'input' -> 'error' ->> 'code'`, e a chave conclui em 3 com o
`50203`.

**Onde olhar.**

1. O span da operação: o `50104` vem como evento `bks.error`. O cancelamento sem resultado fecha o span em
   erro, sem evento de código, e mede `Failure` no `bks.transaction.duration`.
2. O `db.client.operation.duration` da `spt`, contra o `timeout_seconds` do catálogo.
3. O `RecoverByKeyAsync`, ou o `RecoverAsync` quando há NSU, e a [chave e a trilha](#a-chave-e-a-trilha).

**O que fazer.**

- Siga o estado da recuperação, como no caso da [chave travada](#4-chave-travada): decidir a pendente,
  esperar ou encerrar a execução desconhecida.
- Não reenvie com uma chave nova para "destravar". Se a primeira `spt` commitou, a chave nova grava a
  transação duas vezes.
- Ajuste o `timeout_seconds` numa nova versão da linha do catálogo quando a `spt` passa do limite em
  operação normal. Mantenha-o acima de zero nos códigos com chave, para a execução desconhecida poder ser
  encerrada.
- Para cancelar a chamada sem deixar a chave presa, cancele o token antes de ela começar ou deixe-a chegar
  ao `Execute`. O cancelamento no meio da `spt` do `Execute` deixa o desfecho em aberto.
