# VOCABULÁRIO — bks-motor-sdk

Documento normativo dos tipos públicos do `Bks.Engine`. A guarda de vocabulário lê a tabela abaixo e
a confronta com os tipos exportados; o teste não guarda cópia dela.

- **Estado** é `planejado` até a FEAT que entrega o tipo, que o vira para `entregue` na mesma entrega.
- **Tipo** genérico é escrito como em C# (`BksResult<T>`).
- Membro de tipo não entra no dicionário.
- A tabela tem forma fixa: o leitor da guarda depende das colunas.

## Tipos públicos

| Papel | Tipo | Namespace | Estado |
|---|---|---|---|
| configuração estática do motor | `BksEngineOptions` | `Bks.Engine.Hosting` | entregue |
| chave que escolhe o banco do motor | `BksDatabase` | `Bks.Engine.Hosting` | entregue |
| registro tipado de uma transação | `BksTransactionBuilder<TIn, TEnvelope, TOut>` | `Bks.Engine.Hosting` | entregue |
| composição recusada na subida | `BksCompositionException` | `Bks.Engine.Hosting` | entregue |
| composição do motor e troca das portas | `BksEngineServiceCollectionExtensions` | `Bks.Engine.Hosting` | entregue |
| o que o cliente entrega para compor a telemetria pelo motor | `BksTelemetryOptions` | `Bks.Engine.Hosting` | entregue |
| nomes da fonte, do medidor, dos spans, dos eventos, dos instrumentos e dos atributos | `BksDiagnostics` | `Bks.Engine.Diagnostics` | entregue |
| sessão aberta pelo consumidor | `IBksSession` | `Bks.Engine.Sessions` | entregue |
| fábrica que abre a sessão | `IBksSessionFactory` | `Bks.Engine.Sessions` | entregue |
| o que o host entrega para abrir a sessão | `BksRequestHeader` | `Bks.Engine.Sessions` | entregue |
| identificação de uma transação pelo NSU e pelo código: a pendente a decidir, a recuperada e a original do estorno | `BksTransactionKey` | `Bks.Engine.Sessions` | entregue |
| identidade resolvida na abertura da sessão | `BksIdentity` | `Bks.Engine.Sessions` | entregue |
| resultado com a coleção de erros | `BksResult<T>` | `Bks.Engine.Sessions.Results` | entregue |
| erro com natureza, origem, código, mensagem e fonte | `BksError` | `Bks.Engine.Sessions.Results` | entregue |
| natureza do erro | `BksErrorType` | `Bks.Engine.Sessions.Results` | entregue |
| origem do erro: motor, banco, rede ou aplicação | `BksErrorOrigin` | `Bks.Engine.Sessions.Results` | entregue |
| códigos de erro do motor, como constantes pelo significado | `BksErrorCodes` | `Bks.Engine.Sessions.Results` | entregue |
| actions por bitmask | `BksAction` | `Bks.Engine.Sessions.Transactions` | entregue |
| o que o log gravou no `Execute`, lido na reidratação | `BksRecordedExecution` | `Bks.Engine.Sessions.Transactions` | entregue |
| estado da transação, com os oito estados da máquina | `BksStatus` | `Bks.Engine.Sessions.Transactions` | entregue |
| o que o consumidor pode fazer com a transação no estado dela | `BksAllowedAction` | `Bks.Engine.Sessions.Transactions` | entregue |
| estado apurado de uma transação, com cabeçalho, passos e actions permitidas | `BksTransactionState` | `Bks.Engine.Sessions.Transactions` | entregue |
| cabeçalho com que a execução correu, sem credencial | `BksExecutionHeader` | `Bks.Engine.Sessions.Transactions` | entregue |
| passo da trilha da chave que mudou o estado | `BksTransactionStep` | `Bks.Engine.Sessions.Transactions` | entregue |
| base da etapa de validação da entrada | `BksValidationStep<TIn>` | `Bks.Engine.Sessions.Transactions` | entregue |
| base da etapa de pós-processamento | `BksPostProcessingStep<TEnvelope, TOut>` | `Bks.Engine.Sessions.Transactions` | entregue |
| decisão da pendente pelo pós-processamento crítico, na mesma requisição | `BksPendingDecision<TOut>` | `Bks.Engine.Sessions.Transactions` | entregue |
| base comum dos executores, que o consumidor não deriva | `BksExecutor<TEnvelope, TOut>` | `Bks.Engine.Sessions.Transactions` | entregue |
| base de toda transação, de gravação ou de consulta, com compensação | `BksTransactionalExecutor<TEnvelope, TValidation, TOut>` | `Bks.Engine.Sessions.Transactions` | entregue |
| chamada à `spt` amarrada à action | `BksSptCall<T>` | `Bks.Engine.Sessions.Transactions` | entregue |
| mensagem da action | `BksActionMessage` | `Bks.Engine.Sessions.Transactions` | entregue |
| modo de execução: completo, pendente, as decisões, o estorno e a avaliação | `BksExecutionMode` | `Bks.Engine.Sessions.Transactions` | entregue |
| contexto da transação, imutável e sem retorno da `spt` | `BksTransactionContext` | `Bks.Engine.Sessions.Transactions` | entregue |
| envelope da transação, que diz a mensagem de cada action | `BksTransactionEnvelope<TOut>` | `Bks.Engine.Sessions.Transactions` | entregue |
| semente que o motor entrega à fábrica do envelope | `BksEnvelopeSeed` | `Bks.Engine.Sessions.Transactions` | entregue |
| porta de identidade | `IBksIdentityResolver` | `Bks.Engine.Extensibility` | entregue |
| porta de segredo | `IBksSecretProvider` | `Bks.Engine.Extensibility` | entregue |
| segredo que não se revela no texto | `BksSecret` | `Bks.Engine.Extensibility` | entregue |
| porta de autorização | `IBksAuthorizer` | `Bks.Engine.Extensibility` | entregue |
| porta de cifra | `IBksCipher` | `Bks.Engine.Extensibility` | planejado |
| porta de data de referência | `IBksReferenceDateProvider` | `Bks.Engine.Extensibility` | entregue |
| cache de idempotência na frente do banco | `IBksIdempotencyCache` | `Bks.Engine.Extensibility` | entregue |
| o que identifica a chave na consulta ao cache | `BksIdempotencyLookup` | `Bks.Engine.Extensibility` | entregue |
| desfecho final de uma chave no cache | `BksIdempotencyEntry` | `Bks.Engine.Extensibility` | entregue |
