# Changelog

O que entra, sai e quebra em cada versão do `Bks.Engine` e dos scripts SQL que o acompanham. O pacote e o
arquivo de scripts saem da mesma tag, com a mesma versão.

## 1.0.0

Primeira versão publicada. Não há versão anterior, então nada sai nem quebra.

### O que entra no pacote

- **Composição:** `AddBksEngine`, com `BksEngineOptions` e o banco escolhido por chave, e
  `AddBksTransaction`, que registra cada código com envelope, executor, validação, pós-processamento e
  ligação de estorno. A troca das portas é feita por `AddBksIdentityResolver`, `AddBksAuthorizer`,
  `AddBksSecretProvider`, `AddBksReferenceDateProvider` e `AddBksIdempotencyCache`. O registro inválido
  recusa com `BksCompositionException`.
- **Sessão:** `IBksSessionFactory.OpenAsync`, com o `BksRequestHeader`, a identidade resolvida e a
  autorização por transação. O texto do cabeçalho esconde a credencial.
- **Operações da sessão:**
  - `ExecuteAsync`, a execução completa;
  - `ExecutePendingAsync`, `ConfirmPendingAsync` e `CancelPendingAsync`, para executar agora e decidir
    depois;
  - `EvaluateAsync`, a avaliação até a regra, sem gravar;
  - `RecoverAsync` e `RecoverByKeyAsync`, que apuram o estado;
  - `CloseUnknownAsync`, que encerra a execução de desfecho desconhecido;
  - `ReverseAsync`, o estorno da confirmada.
- **Transação:** `BksTransactionalExecutor` com `ValidateAsync`, `ApplyRuleAsync`, `ExecuteAsync`,
  `ConfirmAsync` e `CancelAsync` sobre a `spt` do consumidor, e `BksTransactionEnvelope` com as mensagens de
  cada ação. Etapas opcionais: `BksValidationStep` antes da chave e `BksPostProcessingStep`, crítico ou
  não, depois do executor. O crítico que falha desfaz a transação sozinho.
- **Idempotência:** a chave é consultada e registrada no banco, e o reenvio devolve a resposta da primeira
  chamada. O cache do consumidor é opcional e nunca diverge do banco.
- **Resultado:** `BksResult<T>` com a coleção de `BksError`, natureza e origem, sem exceção de negócio. Os
  códigos do motor estão em `BksErrorCodes`. Só o cancelamento do token da própria chamada sobe como
  exceção.
- **Telemetria:** `AddBksEngineTelemetry` compõe traces, métricas e log pelo OpenTelemetry, com exportação pelo
  protocolo do OpenTelemetry (OTLP) e o tenant no recurso. Há um span por operação pública, o span `CALL {spt}` e seis instrumentos.
  Os nomes estão em `BksDiagnostics`. O host acrescenta fonte e medidor próprios por
  `BksTelemetryOptions.Tracing` e `Metrics`.

### Dependências do pacote

`Npgsql` 10.0.3, `Dapper` 2.1.89, `NJsonSchema` 11.6.1, `Microsoft.Extensions.DependencyInjection.Abstractions`
10.0.14, `OpenTelemetry.Extensions.Hosting`, `OpenTelemetry.Exporter.OpenTelemetryProtocol` e
`OpenTelemetry.Api.ProviderBuilderExtensions` 1.19.1.

### O que entra nos scripts SQL

O arquivo `bks-engine-sql-1.0.0.tar.gz` traz:

- `tables/`: o schema `bks`, com `schema_version`, `transaction_catalog`, `business_log`, `idempotency` e
  `idempotency_attempt`;
- `functions/`: `bks.fcn_idempotency` e `bks.fcn_idempotency_attempt`;
- `procedures/`: `bks.spx_idempotency`, `bks.spx_log_transaction`, `bks.spx_recover_transaction`,
  `bks.spx_reverse_transaction` e `bks.spx_grant_runtime`, que separa o dono do papel de runtime;
- `version/`: grava `1.0.0` em `bks.schema_version`;
- `verify/verify.sql`: a conferência da instalação;
- `templates/spt_template.sql`: o modelo de uma `spt`;
- `samples/`: o schema `bks_sample` e as `spt` de demonstração;
- `migrations/`: vazia, porque a instalação do 1.0.0 é nova.
