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

**Todo erro tem código, tag, tipo e descrição.** O motor devolve `BksResult<T>` com uma lista de
`BksError` e não lança exceção de negócio:

```csharp
public sealed record BksError(
    int Code, string Tag, BksErrorKind Kind, string Description, string? Field = null, string? Source = null, string? StackTrace = null);
```

O código é numérico, a tag é o mesmo erro em texto estável, e o tipo sai da faixa do código. Leia o erro pelo
código ou pela tag, e classifique pelo tipo:

| `BksErrorKind` | Faixa | O que é | Exemplos |
|---|---|---|---|
| `Business` | 60000 a 69999 | a regra de negócio, que o usuário entende; o motor reserva 60000 a 60999, e a procedure e as etapas usam 61000 a 69999 | `61001` `AMOUNT.LIMIT`, `61003` `BALANCE.INSUFFICIENT` |
| `System` | 40000 a 49999 | o resto: entrada, chave, acesso, catálogo, duas fases, estorno e defeito | `40105` `INPUT.WRONGTYPE`, `40202` `KEY.CONFLICT`, `40408` `PROCEDURE.FAILURE` |
| `Infrastructure` | 50000 a 59999 | só o recurso indisponível: banco fora, conexão caída, tempo esgotado | `50101` `DATABASE.FAILURE`, `50102` `DATABASE.TIMEOUT` |

Os códigos que o próprio motor emite estão em `BksErrorCodes`, com o número e a tag lado a lado, como
`BksErrorCodes.KeyConflict`, que vale `40202`, e `BksErrorCodes.KeyConflictTag`, que vale `KEY.CONFLICT`.

| Família | Códigos |
|---|---|
| entrada | `40101` `INPUT.NOTJSON`, `40102` `INPUT.REQUIRED`, `40103` `INPUT.UNKNOWNFIELD`, `40104` `INPUT.TOOLONG`, `40105` `INPUT.WRONGTYPE`, `40106` `INPUT.INVALID` |
| chave | `40201` `KEY.REQUIRED`, `40202` `KEY.CONFLICT`, `40203` `KEY.TOOLONG` |
| acesso | `40301` `ACCESS.IDENTITYMISMATCH`, `40302` `ACCESS.DENIED` |
| catálogo | `40401` `CATALOG.CODENOTFOUND`, `40402` `CATALOG.MODEMISMATCH`, `40403` `CATALOG.NOTSUPPORTED`, `40404` `CATALOG.LAYOUTUNREADABLE`, `40405` `CATALOG.CHANGED`, `40406` `CATALOG.SENSITIVEKEYMISSING`, `40407` `CATALOG.REFUSALINVALID`, `40410` `CATALOG.OUTPUTINVALID` |
| erro do banco que não é de disponibilidade | `40408` `PROCEDURE.FAILURE`, na procedure; `40409` `DATABASE.ERROR`, nos comandos do motor |
| etapa em código | `40411` `STEP.TRANSACTIONENDED`, a etapa fez `COMMIT` ou `ROLLBACK` e seguiu |
| duas fases | `40501` `TWOPHASE.NOTFOUND`, `40502` `TWOPHASE.NOTPREPARED`, `40503` `TWOPHASE.ALREADYCONFIRMED`, `40504` `TWOPHASE.ALREADYUNDONE`, `40505` `TWOPHASE.CONFLICT` |
| estorno | `40601` `REVERSAL.ORIGINALNOTFOUND`, `40602` `REVERSAL.ORIGINALNOTCONFIRMED`, `40603` `REVERSAL.ALREADYREVERSED` |
| infraestrutura | `50101` `DATABASE.FAILURE`, `50102` `DATABASE.TIMEOUT`, `50103` `DATABASE.OUTCOMEUNKNOWN` |
| negócio do motor | `60001` `BUSINESS.REFUSED`, reservado e sem uso nesta versão |

`CATALOG.CHANGED` aparece quando o catálogo muda duas vezes durante a mesma chamada. A resposta é tentar de
novo.

`CATALOG.OUTPUTINVALID` cobre três casos: a saída que não é objeto JSON, a resposta da procedure sem `pOutput`
ou sem `pError`, e, na chamada tipada, a saída que não converte para o `TResponse`. No último, a conversão
acontece depois do commit: **a transação já foi gravada**, e quem chama consulta o log pela chave em vez de
tratá-la como desfeita.

**O erro do banco se classifica pelo SQLSTATE.** As classes 08, 53, 57 e 58 são `Infrastructure`, e o `57014`
é o tempo esgotado. O resto é `System`: a procedure que falhou não é banco fora do ar.

**A origem e o stack trace contam de onde o erro veio.** A descrição nunca traz valor de campo. A `Source` é
`Bks.Engine` no erro do motor, o nome da procedure na recusa dela e o nome da classe na recusa de uma etapa em
código. No erro do banco, ela traz também o SQLSTATE e a tabela, a coluna e a restrição, quando há; o texto da
mensagem, o `DETAIL` e o `HINT` não saem, porque podem levar valor de campo. O `StackTrace` vem só no erro nascido de exceção. Uma API que repassa o erro
inteiro expõe a estrutura interna: a de exemplo mostra os dois só em `Development`, e uma API real os filtra
antes de responder ao usuário final.

**O motor emite telemetria; a aplicação a exporta.** A fonte se chama `Bks.Engine`, no `ActivitySource` e
no `Meter`, e o nome está em `BksDiagnostics.SourceName`. Sem ouvinte, nada é criado.

Cada chamada de `ExecuteAsync`, `QueryAsync`, `ConfirmAsync`, `UndoAsync` e `ReverseAsync` abre um span
`bks.transaction.{operação}`: `execute`, `query`, `confirm`, `undo` e `reverse`. `FindTransactionAsync` e
`ListPreparedAsync` não abrem span.

| Etiqueta ou evento | Quando |
|---|---|
| `bks.transaction.code`, `bks.channel` | sempre; o código é o número da transação. A decisão abre o span só com o localizador e ganha o código quando o motor acha a preparada |
| `bks.transaction.tag` | depois que o motor acha a linha do catálogo; é só a descrição, para quem lê o trace |
| `bks.authorization.code`, `bks.idempotency.replay`, `bks.transaction.status` | no sucesso |
| `bks.outcome` | `Success` ou `Failure` |
| evento `bks.error` | um por erro, com `bks.error.code`, `bks.error.tag`, `bks.error.kind` e, quando há, `bks.error.field`; no `40103` `INPUT.UNKNOWNFIELD`, o campo fica fora, porque o nome vem de quem chama |
| evento `bks.postprocessing.failed` | a [50] falhou, com o tipo da exceção em `bks.exception.type` |
| evento `bks.rollback.failed` | o desfazimento da transação de banco falhou |
| evento `bks.transaction.ended` | a etapa em código encerrou a transação do motor, junto com o `40411` |

O span fica com status `Error` só no erro `Infrastructure` e no erro nascido de exceção, como o
`PROCEDURE.FAILURE`. A recusa de negócio, de entrada ou de acesso não é falha da operação, e o span fica
`Unset`.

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
| `output`, `error` | a saída ou a recusa de negócio, com o erro inteiro: código, tag, tipo, descrição, campo, origem e stack trace |
| `sensitiveDigest` | o HMAC-SHA256 dos campos sensíveis, para o reenvio conferir o valor sem guardá-lo |
| `context` | o contexto fixo, sem o espaço do cliente |
| `decision`, `decidedBy`, `decidedAt` | a decisão da preparada |
| `decisionInput`, `decisionOutput`, `decisionContext` | a entrada, a saída e o contexto da decisão |
| `decisionSensitiveDigest` | o HMAC-SHA256 dos campos sensíveis da entrada da decisão, para a decisão repetida conferir o valor |
| `reversesAuthorizationCode` | a original, na linha do estorno |

A falha técnica não deixa linha: o erro dela volta na chamada e vai à telemetria.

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

**Exercício 1 — classificar.** Sem rodar nada, diga o tipo, o código, a tag e o status HTTP da API de exemplo
para cada caso:

1. depósito com `"amount":"dez"`;
2. depósito com a chave de outro depósito de valor diferente;
3. confirmação de uma preparada já desfeita;
4. consulta por `POST /transactions/1002`;
5. a procedure devolve `pError` sem `code`;
6. a conexão cai durante o commit;
7. a [40] devolve erro de tipo `Business`;
8. a procedure faz `RAISE EXCEPTION`.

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

**Exercício 3 — a falha técnica no span.** Deposite 13 pelo código `9004`, conta `002`, com a chave
`m07-{{s}}-c`. Depois deposite 1 pelo código `1001` com `X-User: blocked` e a chave `m07-{{s}}-d`. Compare
o status dos dois spans.

**Exercício 4 — a decisão e o estorno.** Prepare 3 na `001` pelo código `1003` com a chave `m07-{{s}}-e`,
com `acquirerCode` e `reason` nulos. Desfaça pela chave com
`{"account":"001","amount":3,"acquirerCode":null,"reason":"R"}`. Estorne o depósito
`m07-{{s}}-a` pelo código `1004` com a chave `m07-{{s}}-f`. Leia o log pela chave
`m07-{{s}}-a`. Anote o nome de cada span e compare `bks.transaction.code` e `bks.transaction.tag` no span da
preparação e no da decisão.

**Exercício 5 — o pós-processamento que falha.** Na `DepositNotice` do módulo 4, faça a etapa lançar
exceção quando o valor for 2. Acrescente `using System;` no arquivo:

```csharp
if (context.Call.Payload.To<JsonObject>()!["amount"]!.GetValue<decimal>() == 2)
{
    throw new TimeoutException("fila fora");
}
```

Reinicie a API. Deposite `{"amount":2}` pelo código `1006` com a chave `m07-{{s}}-g` e o cabeçalho
`X-Correlation-Id: 0b8f3c2e-1d4a-4c55-9a77-2f1e6d3b9c10`. Reenvie igual. Anote `postProcessingFailed` nas
duas respostas e as linhas do console.

**Exercício 6 — seguir pela correlação.** Ache a transação do exercício 5 pela correlação e pelo trace:

```sql
SELECT authorizationCode, transactionCode, transactionTag, status, context ->> 'traceId' AS traceId
  FROM bks.transactionLog WHERE context ->> 'correlationId' = '0b8f3c2e-1d4a-4c55-9a77-2f1e6d3b9c10';
```

Compare o `traceId` com o que a linha `span` do exercício 5 mostra depois do status.

**Exercício 7 — o rastro das duas fases e do estorno.** Liste o que aconteceu com o pagamento e com o
depósito estornado:

```sql
SELECT authorizationCode, transactionCode, transactionTag, status, userId, decision, decidedBy, reversesAuthorizationCode
  FROM bks.transactionLog WHERE idempotencyKey LIKE 'm07-a1-%' ORDER BY authorizationCode;
```

## Gabarito

**Exercício 1.**

| Caso | Tipo | Código e tag | Status |
|---|---|---|---|
| 1 | `System` | `40105` `INPUT.WRONGTYPE`, no campo `amount` | 400 |
| 2 | `System` | `40202` `KEY.CONFLICT` | 409 |
| 3 | `System` | `40504` `TWOPHASE.ALREADYUNDONE` | 409 |
| 4 | `System` | `40402` `CATALOG.MODEMISMATCH` | 500 |
| 5 | `System` | `40407` `CATALOG.REFUSALINVALID`; tudo é desfeito, sem log | 500 |
| 6 | `Infrastructure` | `50103` `DATABASE.OUTCOMEUNKNOWN`; reenvie com a mesma chave | 503 |
| 7 | `Business` | o código da etapa, de 61000 a 69999; o efeito some e a recusa fica no log | 422 |
| 8 | `System` | `40408` `PROCEDURE.FAILURE`, com o SQLSTATE `P0001`; tudo é desfeito | 500 |

**Exercício 2.** Quatro spans e quatro medidas. O depósito é `bks.transaction.execute` com
`bks.transaction.code=1001`, `bks.transaction.tag=WALLET.DEPOSIT`, `bks.outcome=Success`, o número e
`bks.idempotency.replay=False`. O reenvio tem o mesmo número e `True`. O
depósito alto tem status `Unset`, `bks.outcome=Failure` e o evento `bks.error` com `bks.error.code=61001`,
`bks.error.tag=AMOUNT.LIMIT` e `bks.error.kind=Business`. A consulta é `bks.transaction.query`, sem número. Cada medida
`bks.transaction.duration` traz `bks.operation` e `bks.outcome`. A primeira chamada depois de reiniciar a
API dura mais, porque abre a conexão e lê o catálogo.

**Exercício 3.** A falha da procedure tem status `Error` e o evento com `bks.error.code=40408`,
`bks.error.tag=PROCEDURE.FAILURE` e `bks.error.kind=System`: o tipo é `System`, mas o erro nasceu de exceção.
O usuário barrado tem status `Unset`, `bks.outcome=Failure` e o evento com `40302` `ACCESS.DENIED`. Nenhum dos
dois deixa linha no log.

**Exercício 4.** Os spans são `bks.transaction.execute`, `bks.transaction.undo` e
`bks.transaction.reverse`. Os dois primeiros terminam com `bks.transaction.code=1003` e
`bks.transaction.tag=CARD.PAYMENT`. A decisão só recebe o localizador: o span dela abre sem código e o ganha
quando o motor acha a preparada e lê a versão no catálogo. O estorno leva `1004` e `WALLET.DEPOSIT.REVERSE`.
A leitura do log não gera span nem medida.

**Exercício 5.** A primeira resposta é `200` com `postProcessingFailed` verdadeiro, e o depósito ficou
gravado. O console mostra a medida `bks.postprocessing.failures 1` e o evento
`bks.postprocessing.failed` com `bks.exception.type=TimeoutException`, num span com `bks.outcome=Success`.
O reenvio volta com `postProcessingFailed` falso: a [50] não roda no reenvio, então não há nova tentativa.

**Exercício 6.** Uma linha, com `transactionCode` igual a `1006` e `transactionTag` igual a
`WALLET.DEPOSIT.TELLER`, com o mesmo `traceId` da linha `span` da chamada. A correlação
que o cliente mandou é a ponte entre o log, o trace e o sistema dele.

**Exercício 7.** O depósito `m07-a1-a` está `Succeeded`, e o estorno `m07-a1-f` traz o número dele em
`reversesAuthorizationCode`. O pagamento `m07-a1-e` está `Undone`, com `decision` igual a `Undo` e
`decidedBy` igual a `ana`. O depósito alto `m07-a1-b` está `Refused`, e o do exercício 5, `m07-a1-g`, está `Succeeded`. A falha `m07-a1-c` e o usuário
barrado `m07-a1-d` não aparecem.
