# Migrar do Bks.Engine 1.0.0 para o 2.0

O 2.0 não é compatível com o 1.0.0 em nenhuma camada: a API pública, o esquema SQL e a assinatura da
procedure mudam. A migração é por transação, e as duas versões podem conviver em bancos ou esquemas separados
enquanto ela acontece. O 1.0.0 segue na tag `v1.0.0` e no branch `dev-1.0.0`.

## 1. O registro no DI

| 1.0.0 | 2.0 |
|---|---|
| `AddBksEngine(new BksEngineOptions { TenantId = ..., Secrets = ... })` | `AddBksEngine(engine => engine.UsePostgreSql()...)` |
| tenant fixo em `BksEngineOptions.TenantId` | `IBksTenantDirectory`: o tenant vem na abertura da sessão, e a porta devolve a conexão dele |
| `IBksSecretProvider` para a conexão | a conexão vem do `IBksTenantDirectory`, dentro de um `BksSecret` |
| `IBksIdentityResolver.ResolveAsync(BksRequestHeader)` | `IBksIdentityResolver.ResolveAsync(BksSessionRequest)`; a identidade tem só `TenantId` e `UserId` |
| `IBksAuthorizer.AuthorizeAsync(identity, code, BksAction)` | `IBksAuthorizer.AuthorizeAsync(identity, int code)`; não há mais ação por chamada |
| `IBksReferenceDateProvider` | `BksSessionRequest.ReferenceDate`, que a aplicação preenche |
| `AddBksIdempotencyCache<T>` | não existe: a chave vive no log, na mesma linha da transação |
| `AddBksEngineTelemetry(...)` | não existe: a fonte `Bks.Engine` emite spans e medidas, e a aplicação liga o exportador dela |
| `AddBksTransaction<TIn, TEnvelope, TOut>(code, ...)` | só para a transação com etapa em código: `.Transaction(code, t => t.Step<...>())` |

`BksIdentity` e `BksTenant` são criados com inicializador de objeto:
`new BksIdentity { TenantId = tenantId, UserId = userId }`.

Os padrões que confiavam no host, como `TrustedHostIdentityResolver` e `TrustedHostAuthorizer`, não existem:
`AddBksEngine` falha na subida se faltar banco, tenant, identidade ou autorização.

## 2. A transação

No 1.0.0, cada transação era um envelope, um executor e o registro C#. No 2.0, ela nasce numa linha do
catálogo:

```sql
CALL bks.spxCatalogRegister(1005, 'WALLET.PAYMENT', 1, 'SinglePhase', 'wallet.sptPayment',
    bks.fcnLayout('account text(20), amount decimal'), bks.fcnLayout('balance decimal'));
```

O código da transação é um inteiro maior que zero; o texto vira a tag da linha, só de descrição. Quem usa código
numérico no 1.0.0 pode mantê-lo.

| 1.0.0 | 2.0 |
|---|---|
| `BksTransactionEnvelope<TOut>.ToInputMessage()` | a entrada é o JSON, conferido pelo layout da linha |
| `ToConfirmMessage` e `ToCancelMessage` | a confirmação e o desfazimento recebem entrada nova, no mesmo layout |
| `BksTransactionalExecutor.ApplyRuleAsync` | `BksValidationStep` ou `BksProcessingStep`, com `pRequiresCode => true` na linha |
| `BksValidationStep<TIn>.ValidateAsync` → `BksResult<bool>` | `BksValidationStep.RunAsync(BksStepContext)` → a lista de erros |
| `BksPostProcessingStep<TEnvelope, TOut>`, crítico ou não | `BksPostProcessingStep`, sempre depois do commit; a falha marca `PostProcessingFailed` |
| `.Reverses(code)` no registro C# | `pReverses => 1001`, o código numérico, na linha do catálogo |
| `writes_log`, `uses_idempotency` e `rule_in_spt` no catálogo | toda gravação tem log e chave; a consulta não tem nenhum dos dois |

## 3. A sessão

| 1.0.0 | 2.0 |
|---|---|
| `IBksSessionFactory.OpenAsync(BksRequestHeader)` | `IBksEngine.OpenSessionAsync(BksSessionRequest)` |
| `BksRequestHeader(deviceId, channel, userId, approverId, credential, headers)` | `BksSessionRequest { TenantId, UserId, Channel, ApproverId, DeviceId, ReferenceDate, CorrelationId, Custom }` |
| `ExecuteAsync<TIn, TOut>(code, input, key)` | `ExecuteAsync(int code, BksPayload, key)`, ou `ExecuteAsync<TResponse>(BksTransaction<TResponse>, key)` |
| a chave opcional, conforme o catálogo | a chave é obrigatória em toda gravação |
| `ExecutePendingAsync` | a linha do catálogo com o modo `TwoPhase`, chamada pelo mesmo `ExecuteAsync` |
| `ConfirmPendingAsync(BksTransactionKey, key)` | `ConfirmAsync(BksTransactionLocator, BksPayload)` |
| `CancelPendingAsync(BksTransactionKey, key)` | `UndoAsync(BksTransactionLocator, BksPayload)` |
| `ReverseAsync<TIn, TOut>(code, BksTransactionKey, input, key)` | `ReverseAsync(code, authorizationCode, BksPayload, key)` |
| `EvaluateAsync` | não existe; a regra que só olha a entrada é uma `BksValidationStep` |
| `RecoverAsync(BksTransactionKey)` e `RecoverByKeyAsync(code, key)` | `FindTransactionAsync(BksTransactionLocator)`, que devolve a linha do log |
| `CloseUnknownAsync` | não existe: a falha técnica desfaz tudo, inclusive a chave, e o reenvio com a mesma chave refaz |
| sem equivalente | `QueryAsync`, a consulta sem log, e `ListPreparedAsync` |

`BksTransactionKey(transactionSeqLogId, code)` vira `BksTransactionLocator`: pelo número de autorização, pela
chave de idempotência, ou pelos dois. O código da transação não entra mais na identificação.

## 4. Resultado e erro

| 1.0.0 | 2.0 |
|---|---|
| `BksResult<T>.TransactionSeqLogId` | `BksReply.AuthorizationCode` |
| chave de idempotência sem limite declarado | até 200 caracteres; acima disso, `40203` `KEY.TOOLONG` |
| `BksError(Type, Origin, int Code, Message, Source)` | `BksError(int Code, string Tag, Kind, Description, Field, Source, StackTrace)` |
| sem equivalente | `BksError.AuthorizationCode`, preenchido no `40412`: a transação foi gravada, mas a saída não converte para o tipo da chamada tipada; não reenvie com chave nova |
| `BksErrorType`: Contract, Infrastructure, Business, Security | `BksErrorKind`: Business, System, Infrastructure |
| códigos numéricos, como `40007` e `60701` | códigos numéricos novos, com a tag ao lado, em `BksErrorCodes`: `40201` `KEY.REQUIRED`, `40502` `TWOPHASE.NOTPREPARED` |
| `BksStatus`: oito estados | o status do log: `Running`, `Prepared`, `Succeeded`, `Refused` e `Undone` |

A recusa de negócio da procedure volta como `BksErrorKind.Business`, com o código, a tag e a descrição que a
procedure devolveu em `pError`. O código fica de 61000 a 69999. Os números do 1.0.0 não valem no 2.0: a faixa
40000 agora é Sistema, e não contrato, e a 70000 saiu.

## 5. A procedure

A procedure do 1.0.0 tinha vinte parâmetros, a máscara de ação e o próprio `COMMIT`. A do 2.0 tem quatro, e
o commit é do motor:

```sql
CREATE PROCEDURE wallet.sptPayment(pHeader jsonb, pPayload jsonb, INOUT pOutput jsonb, INOUT pError jsonb)
```

| 1.0.0 | 2.0 |
|---|---|
| `p_tenant_id`, `p_user_id`, `p_channel`, `p_device_id` e os demais | os campos de `pHeader`; `transactionCode` é número e `transactionTag`, texto |
| `p_action` com Validate, Execute, Confirm e Cancel | `pHeader->>'phase'`: `Single`, `Query`, `Prepare`, `Confirm` ou `Undo` |
| `p_transaction_id` | `pHeader->>'authorizationCode'` |
| `p_context->>'reversal_of'` | `pHeader->>'reversesAuthorizationCode'` |
| `p_payload` e `p_payload_out` | `pPayload` e `pOutput` |
| `p_error` e `p_status` | `pError`, com `code` de 61000 a 69999, `tag`, `description` e `field` |
| `CALL bks.spx_log_transaction` e `COMMIT` | nada: o motor grava o log e faz o commit; a procedure que faz commit é barrada, e a etapa em código que encerra a transação recebe `40411` |
| o ramo de Cancel que desfazia a confirmada | o estorno, como outra linha do catálogo |

A procedure que não pode mudar de assinatura continua atendida por um `BksTransactionContract` do cliente,
registrado com `.Contract<T>()` e escolhido na linha com `pContract`.

## 6. O esquema SQL

| 1.0.0 | 2.0 |
|---|---|
| `bks.transaction_catalog` | `bks.transactionCatalog` |
| `bks.business_log`, `bks.idempotency` e `bks.idempotency_attempt` | `bks.transactionLog`, com log e chave na mesma linha |
| `bks.transaction_id_seq` | `bks.sqTransactionLog`, que gera o `authorizationCode` |
| `bks.spx_idempotency`, `bks.spx_log_transaction`, `bks.spx_recover_transaction` e `bks.spx_reverse_transaction` | `bks.spxTransactionRegister`, `spxTransactionFinish`, `spxTransactionDecide` e `spxTransactionConclude`, só do motor |
| `bks.schema_version` | não existe ainda |

Os nomes do 2.0 não têm sublinhado. Os dois esquemas usam o nome `bks`: instale o 2.0 num banco novo, ou
renomeie o esquema do 1.0.0 antes.

## 7. O log antigo

O log do 1.0.0 não migra sozinho. Os estados, as colunas e a chave são diferentes, e não há script de
conversão. Duas consequências:

- O reenvio de uma chave usada no 1.0.0 não acha a resposta antiga no 2.0. Termine as transações em andamento
  e as pendentes no 1.0.0 antes de virar o canal.
- O estorno no 2.0 só alcança transação gravada no 2.0. Para estornar uma transação do 1.0.0, use o 1.0.0
  enquanto ele estiver no ar.

## 8. Ordem sugerida

1. Instalar o esquema do 2.0 num banco novo, ou num banco com o esquema do 1.0.0 renomeado.
2. Escrever as procedures novas de quatro parâmetros, ou um contrato do cliente para as que ficam.
3. Registrar cada transação no catálogo.
4. Trocar o registro no DI e a abertura da sessão.
5. Levar a regra C# de cada executor para uma etapa em código.
6. Virar o canal por transação, depois de concluir as pendentes no 1.0.0.
