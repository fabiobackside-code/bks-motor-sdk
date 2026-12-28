# Módulo 7 — Erros, telemetria e o log como rastro

**Objetivo:** classificar qualquer erro do motor pelo tipo e pelo código, ler o span e as medidas de cada
operação e seguir uma transação pelo log, da correlação ao desfecho.

**Duração estimada:** 60 minutos.

| Bloco | Minutos |
|---|---|
| Conceito | 15 |
| Demonstração | 8 |
| Exercícios | 37 |

**Pré-requisito:** módulos 1 a 6. Os exercícios 2 a 5 usam a cópia da API com as etapas do módulo 4.

## Conceito

**Todo erro tem tipo, código, mensagem e campo.** O motor devolve `BksResult<T>` com uma lista de
`BksError(Kind, Code, Message, Field)` e não lança exceção de negócio. O tipo diz quem tem de agir:

| `BksErrorKind` | Quem age | Exemplos |
|---|---|---|
| `Input` | quem montou o pedido | `INPUT.*`, `KEY.REQUIRED`, `TWOPHASE.NOTFOUND`, `REVERSAL.ORIGINALNOTFOUND` |
| `Access` | a identidade ou a permissão | `ACCESS.DENIED`, `ACCESS.IDENTITYMISMATCH` |
| `Business` | a regra de negócio; o código vem da procedure ou da etapa | `AMOUNT.LIMIT`, `BALANCE.INSUFFICIENT` |
| `Conflict` | o estado atual da transação ou da chave | `KEY.CONFLICT`, `TWOPHASE.*`, `REVERSAL.ALREADYREVERSED` |
| `Infrastructure` | a operação: banco, catálogo ou configuração | `DATABASE.*`, `CATALOG.*` |

Os códigos que o próprio motor emite estão em `BksErrorCodes`. A mensagem nunca traz o valor do campo
nem a mensagem do banco: a falha do banco sai só com o SQLSTATE.

| Família | Códigos |
|---|---|
| entrada | `INPUT.NOTJSON`, `INPUT.REQUIRED`, `INPUT.UNKNOWNFIELD`, `INPUT.TOOLONG`, `INPUT.WRONGTYPE`, `INPUT.INVALID` |
| chave | `KEY.REQUIRED`, `KEY.CONFLICT` |
| acesso | `ACCESS.IDENTITYMISMATCH`, `ACCESS.DENIED` |
| catálogo | `CATALOG.CODENOTFOUND`, `CATALOG.MODEMISMATCH`, `CATALOG.NOTSUPPORTED`, `CATALOG.LAYOUTUNREADABLE`, `CATALOG.CHANGED` |
| banco | `DATABASE.FAILURE`, `DATABASE.TIMEOUT`, `DATABASE.OUTCOMEUNKNOWN` |
| duas fases | `TWOPHASE.NOTFOUND`, `TWOPHASE.NOTPREPARED`, `TWOPHASE.ALREADYCONFIRMED`, `TWOPHASE.ALREADYUNDONE`, `TWOPHASE.CONFLICT` |
| estorno | `REVERSAL.ORIGINALNOTFOUND`, `REVERSAL.ORIGINALNOTCONFIRMED`, `REVERSAL.ALREADYREVERSED` |

`CATALOG.CHANGED` aparece quando o catálogo muda duas vezes durante a mesma chamada. A resposta é tentar de
novo.

**O motor emite telemetria; a aplicação a exporta.** A fonte se chama `Bks.Engine`, no `ActivitySource` e
no `Meter`, e o nome está em `BksDiagnostics.SourceName`. Sem ouvinte, nada é criado.

Cada chamada de `ExecuteAsync`, `QueryAsync`, `ConfirmAsync`, `UndoAsync` e `ReverseAsync` abre um span
`bks.transaction.{operação}`: `execute`, `query`, `confirm`, `undo` e `reverse`. `FindTransactionAsync` e
`ListPreparedAsync` não abrem span.

| Etiqueta ou evento | Quando |
|---|---|
| `bks.transaction.code`, `bks.channel` | sempre; o código fica vazio na decisão, que só tem o localizador |
| `bks.authorization.code`, `bks.idempotency.replay`, `bks.transaction.status` | no sucesso |
| `bks.outcome` | `Success` ou `Failure` |
| evento `bks.error` | um por erro, com `bks.error.code` e `bks.error.field` |
| evento `bks.postprocessing.failed` | a [50] falhou, com o tipo da exceção em `bks.exception.type` |
| evento `bks.rollback.failed` | o desfazimento da transação de banco falhou |

O span fica com status `Error` só no erro `Infrastructure`. A recusa de negócio, de entrada ou de acesso
não é falha da operação.

| Medida | Tipo | Etiquetas |
|---|---|---|
| `bks.transaction.duration` | histograma, em segundos | `bks.operation`, `bks.outcome` |
| `bks.postprocessing.failures` | contador | nenhuma |

Nenhum valor de campo entra na telemetria. Na aplicação real, ligue a fonte no OpenTelemetry com os pacotes
`OpenTelemetry.Extensions.Hosting` e `OpenTelemetry.Exporter.OpenTelemetryProtocol`:

```csharp
builder.Services.AddOpenTelemetry()
    .WithTracing(tracing => tracing.AddSource(BksDiagnostics.SourceName).AddOtlpExporter())
    .WithMetrics(metrics => metrics.AddMeter(BksDiagnostics.SourceName).AddOtlpExporter());
```

O OTLP (protocolo do OpenTelemetry) leva os dados ao coletor que a operação usa.

**O log é o rastro de negócio.** Cada linha de `bks.transactionLog` tem a entrada, a saída ou o erro, o
contexto e o desfecho. O `context` traz `correlationId`, `traceId` e `spanId` do momento do registro.
Sem `X-Correlation-Id`, o motor gera uma correlação. A linha se lê por `FindTransactionAsync`, pelo número
ou pela chave, ou direto no banco.

| Coluna | O que guarda |
|---|---|
| `status` | `Running`, `Prepared`, `Succeeded`, `Refused` ou `Undone` |
| `input`, `completedInput` | a entrada recebida e a completada pela [10], sem campo sensível |
| `output`, `error` | a saída ou a recusa de negócio |
| `context` | o contexto fixo, sem o espaço do cliente |
| `decision`, `decidedBy`, `decidedAt` | a decisão da preparada |
| `decisionInput`, `decisionOutput`, `decisionContext` | a entrada, a saída e o contexto da decisão |
| `reversesAuthorizationCode` | a original, na linha do estorno |

A falha técnica não deixa linha: o rastro dela está no span com status `Error`.

## Demonstração

Abra `Adapters/Outbound/Telemetry/EngineTelemetry.cs` em `src/Bks.Engine`. Mostre o nome do span, as
etiquetas do sucesso, o evento por erro e a medida gravada no `Dispose`.

## Exercícios

```http
@api = http://localhost:5080
@s = a1
```

Todas as chamadas levam `X-Tenant: banco1`, `X-User: ana`, `X-Channel: caixa` e
`Content-Type: application/json`, salvo quando o exercício diz outro valor.

**Exercício 1 — classificar.** Sem rodar nada, diga o tipo, o código e o status HTTP da API de exemplo para
cada caso:

1. depósito com `"amount":"dez"`;
2. depósito com a chave de outro depósito de valor diferente;
3. confirmação de uma preparada já desfeita;
4. consulta por `POST /transactions/WALLET.BALANCE`;
5. a procedure devolve `pError` sem `code`;
6. a conexão cai durante o commit;
7. a [40] devolve erro de tipo `Business`.

**Exercício 2 — um ouvinte no console.** Na cópia da API do módulo 4, crie `EngineListener.cs`:

```csharp
using System;
using System.Diagnostics;
using System.Diagnostics.Metrics;
using System.Linq;

namespace Bks.Engine.Sample.Api;

/// <summary>Escreve no console os spans e as medidas da fonte do motor.</summary>
public static class EngineListener
{
    /// <summary>Liga os dois ouvintes; guarde o retorno enquanto a aplicação rodar.</summary>
    public static IDisposable Start()
    {
        var spans = new ActivityListener
        {
            ShouldListenTo = static source => source.Name == BksDiagnostics.SourceName,
            Sample = static (ref ActivityCreationOptions<ActivityContext> _) => ActivitySamplingResult.AllDataAndRecorded,
            ActivityStopped = static activity => Console.WriteLine(
                $"span {activity.OperationName} {activity.Status} {activity.TraceId} {activity.Duration.TotalMilliseconds:F0} ms "
                + string.Join(" ", activity.TagObjects.Select(static tag => $"{tag.Key}={tag.Value}"))
                + string.Concat(activity.Events.Select(static e => $" [{e.Name} {string.Join(" ", e.Tags.Select(static t => $"{t.Key}={t.Value}"))}]"))),
        };
        ActivitySource.AddActivityListener(spans);

        var measures = new MeterListener
        {
            InstrumentPublished = static (instrument, listener) =>
            {
                if (instrument.Meter.Name == BksDiagnostics.SourceName)
                {
                    listener.EnableMeasurementEvents(instrument);
                }
            },
        };
        measures.SetMeasurementEventCallback<double>(static (instrument, value, tags, _) =>
            Console.WriteLine($"medida {instrument.Name} {value:F3} {string.Join(" ", tags.ToArray().Select(static tag => $"{tag.Key}={tag.Value}"))}"));
        measures.SetMeasurementEventCallback<long>(static (instrument, value, _, _) => Console.WriteLine($"medida {instrument.Name} {value}"));
        measures.Start();
        return measures;
    }
}
```

No `Program.cs`, ligue o ouvinte antes do `Build` e reinicie a API:

```csharp
using var listener = EngineListener.Start();
var app = builder.Build();
```

Faça, nesta ordem: um depósito de 1 na `001` com a chave `m07-{{s}}-a`; o mesmo reenvio; um depósito de
20000 com a chave `m07-{{s}}-b`; e uma consulta de saldo. Copie as linhas `span` e `medida` do console.

**Exercício 3 — a falha técnica no span.** Deposite 13 em `LAB.DEPOSIT`, conta `002`, com a chave
`m07-{{s}}-c`. Depois deposite 1 em `WALLET.DEPOSIT` com `X-User: blocked` e a chave `m07-{{s}}-d`. Compare
o status dos dois spans.

**Exercício 4 — a decisão e o estorno.** Prepare 3 na `001` por `CARD.PAYMENT` com a chave `m07-{{s}}-e`,
com `acquirerCode` e `reason` nulos. Desfaça pela chave com
`{"account":"001","amount":3,"acquirerCode":null,"reason":"R"}`. Estorne o depósito
`m07-{{s}}-a` por `WALLET.DEPOSIT.REVERSE` com a chave `m07-{{s}}-f`. Leia o log pela chave
`m07-{{s}}-a`. Anote o nome de cada span e a etiqueta que falta no da decisão.

**Exercício 5 — o pós-processamento que falha.** Na `DepositNotice` do módulo 4, faça a etapa lançar
exceção quando o valor for 2. Acrescente `using System;` no arquivo:

```csharp
if (context.Call.Payload.To<JsonObject>()!["amount"]!.GetValue<decimal>() == 2)
{
    throw new TimeoutException("fila fora");
}
```

Reinicie a API. Deposite `{"amount":2}` em `WALLET.DEPOSIT.TELLER` com a chave `m07-{{s}}-g` e o cabeçalho
`X-Correlation-Id: 0b8f3c2e-1d4a-4c55-9a77-2f1e6d3b9c10`. Reenvie igual. Anote `postProcessingFailed` nas
duas respostas e as linhas do console.

**Exercício 6 — seguir pela correlação.** Ache a transação do exercício 5 pela correlação e pelo trace:

```sql
SELECT authorizationCode, transactionCode, status, context ->> 'traceId' AS traceId
  FROM bks.transactionLog WHERE context ->> 'correlationId' = '0b8f3c2e-1d4a-4c55-9a77-2f1e6d3b9c10';
```

Compare o `traceId` com o que a linha `span` do exercício 5 mostra depois do status.

**Exercício 7 — o rastro das duas fases e do estorno.** Liste o que aconteceu com o pagamento e com o
depósito estornado:

```sql
SELECT authorizationCode, transactionCode, status, userId, decision, decidedBy, reversesAuthorizationCode
  FROM bks.transactionLog WHERE idempotencyKey LIKE 'm07-a1-%' ORDER BY authorizationCode;
```

## Gabarito

**Exercício 1.**

| Caso | Tipo | Código | Status |
|---|---|---|---|
| 1 | `Input` | `INPUT.WRONGTYPE`, no campo `amount` | 400 |
| 2 | `Conflict` | `KEY.CONFLICT` | 409 |
| 3 | `Conflict` | `TWOPHASE.ALREADYUNDONE` | 409 |
| 4 | `Infrastructure` | `CATALOG.MODEMISMATCH` | 503 |
| 5 | `Business` | `BUSINESS.REFUSED` | 422 |
| 6 | `Infrastructure` | `DATABASE.OUTCOMEUNKNOWN`; reenvie com a mesma chave | 503 |
| 7 | `Business` | o código da etapa; o efeito some e a recusa fica no log | 422 |

**Exercício 2.** Quatro spans e quatro medidas. O depósito é `bks.transaction.execute` com
`bks.outcome=Success`, o número e `bks.idempotency.replay=False`. O reenvio tem o mesmo número e `True`. O depósito alto tem `bks.outcome=Failure` e o evento `bks.error` com
`bks.error.code=AMOUNT.LIMIT`. A consulta é `bks.transaction.query`, sem número. Cada medida
`bks.transaction.duration` traz `bks.operation` e `bks.outcome`. A primeira chamada depois de reiniciar a
API dura mais, porque abre a conexão e lê o catálogo.

**Exercício 3.** A falha técnica tem status `Error` e o evento com `DATABASE.FAILURE`. O usuário barrado tem
status `Unset`, `bks.outcome=Failure` e o evento com `ACCESS.DENIED`. Nenhum dos dois deixa linha no log.

**Exercício 4.** Os spans são `bks.transaction.execute`, `bks.transaction.undo` e
`bks.transaction.reverse`. O da decisão não tem `bks.transaction.code`: a decisão só recebe o localizador.
A leitura do log não gera span nem medida.

**Exercício 5.** A primeira resposta é `200` com `postProcessingFailed` verdadeiro, e o depósito ficou
gravado. O console mostra a medida `bks.postprocessing.failures 1` e o evento
`bks.postprocessing.failed` com `bks.exception.type=TimeoutException`, num span com `bks.outcome=Success`.
O reenvio volta com `postProcessingFailed` falso: a [50] não roda no reenvio, então não há nova tentativa.

**Exercício 6.** Uma linha, do `WALLET.DEPOSIT.TELLER`, com o mesmo `traceId` da linha `span` da chamada. A correlação
que o cliente mandou é a ponte entre o log, o trace e o sistema dele.

**Exercício 7.** O depósito `m07-a1-a` está `Succeeded`, e o estorno `m07-a1-f` traz o número dele em
`reversesAuthorizationCode`. O pagamento `m07-a1-e` está `Undone`, com `decision` igual a `Undo` e
`decidedBy` igual a `ana`. O depósito alto `m07-a1-b` está `Refused`, e o do exercício 5, `m07-a1-g`, está `Succeeded`. A falha `m07-a1-c` e o usuário
barrado `m07-a1-d` não aparecem.
