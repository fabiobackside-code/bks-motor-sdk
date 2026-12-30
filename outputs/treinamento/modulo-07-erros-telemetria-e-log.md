# Módulo 7 — Erros, telemetria e o log como rastro

**Objetivo:** classificar qualquer erro do motor pelo tipo e pelo código, ligar cada SQLSTATE do template ao erro
que ele vira, ler o span e as medidas de cada operação e seguir uma transação pelo log, da correlação ao
desfecho.

**Duração estimada:** 75 minutos.

| Bloco | Minutos |
|---|---|
| Conceito | 18 |
| Demonstração | 8 |
| Exercícios | 49 |

**Pré-requisito:** módulos 1 a 6. Os exercícios 2 a 8 usam a cópia da API do módulo 4, com o ouvinte do
exercício 2.

## Conceito

**Todo erro tem código, tag, tipo e descrição.** O motor devolve `BksResult<T>` com uma lista de
`BksError` e não lança exceção de negócio:

```csharp
public sealed record BksError(
    int Code, string Tag, BksErrorKind Kind, string Description, string? Field = null, string? Source = null, string? StackTrace = null)
{
    public long? AuthorizationCode { get; init; }   // só no 40412
}
```

O código é numérico, a tag é o mesmo erro em texto estável, e o tipo sai da faixa do código. Leia o erro pelo
código ou pela tag, e classifique pelo tipo:

| `BksErrorKind` | Faixa | O que é | Exemplos |
|---|---|---|---|
| `Business` | 60000 a 69999 | a regra de negócio, que o usuário entende; o motor reserva 60000 a 60999, e a procedure e as etapas usam 61000 a 69999 | `61001` `AMOUNT.LIMIT`, `61003` `BALANCE.INSUFFICIENT` |
| `System` | 40000 a 49999 | o resto: entrada, chave, acesso, catálogo, procedure fora do template, duas fases, estorno e defeito | `40105` `INPUT.WRONGTYPE`, `40202` `KEY.CONFLICT`, `40408` `PROCEDURE.FAILURE` |
| `Infrastructure` | 50000 a 59999 | só o recurso indisponível: banco fora, conexão caída, tempo esgotado | `50101` `DATABASE.FAILURE`, `50102` `DATABASE.TIMEOUT` |

Os códigos que o próprio motor emite estão em `BksErrorCodes`, com o número e a tag lado a lado, como
`BksErrorCodes.KeyConflict`, que vale `40202`, e `BksErrorCodes.KeyConflictTag`, que vale `KEY.CONFLICT`.

| Família | Códigos |
|---|---|
| entrada | `40101` `INPUT.NOTJSON`, `40102` `INPUT.REQUIRED`, `40103` `INPUT.UNKNOWNFIELD`, `40104` `INPUT.TOOLONG`, `40105` `INPUT.WRONGTYPE`, `40106` `INPUT.INVALID` |
| chave | `40201` `KEY.REQUIRED`, `40202` `KEY.CONFLICT`, `40203` `KEY.TOOLONG` |
| acesso | `40301` `ACCESS.IDENTITYMISMATCH`, `40302` `ACCESS.DENIED` |
| catálogo | `40401` `CATALOG.CODENOTFOUND`, `40402` `CATALOG.MODEMISMATCH`, `40403` `CATALOG.NOTSUPPORTED`, `40404` `CATALOG.LAYOUTUNREADABLE`, `40405` `CATALOG.CHANGED`, `40406` `CATALOG.SENSITIVEKEYMISSING`, `40407` `CATALOG.REFUSALINVALID`, `40410` `CATALOG.OUTPUTINVALID`, `40412` `CATALOG.RESPONSEUNREADABLE` |
| procedure | `40408` `PROCEDURE.FAILURE`, erro de SQL ou ordem fora do template; `40413` `PROCEDURE.STATEMISSING`, a procedure voltou sem o `pState` do `Close` |
| banco, fora da procedure | `40409` `DATABASE.ERROR`, nos comandos do motor |
| duas fases | `40501` `TWOPHASE.NOTFOUND`, `40502` `TWOPHASE.NOTPREPARED`, `40503` `TWOPHASE.ALREADYCONFIRMED`, `40504` `TWOPHASE.ALREADYUNDONE`, `40505` `TWOPHASE.CONFLICT` |
| estorno | `40601` `REVERSAL.ORIGINALNOTFOUND`, `40602` `REVERSAL.ORIGINALNOTCONFIRMED`, `40603` `REVERSAL.ALREADYREVERSED` |
| infraestrutura | `50101` `DATABASE.FAILURE`, `50102` `DATABASE.TIMEOUT`, `50103` `DATABASE.OUTCOMEUNKNOWN` |
| negócio do motor | `60001` `BUSINESS.REFUSED`, reservado e sem uso nesta versão |

`CATALOG.CHANGED` aparece quando o catálogo muda duas vezes durante a mesma chamada. A resposta é tentar de
novo.

**O `40410` e o `40412` dizem coisas opostas sobre a gravação.** O `40410` `CATALOG.OUTPUTINVALID` quer dizer
que nada foi gravado: a saída da procedure não é objeto JSON. O `40412` `CATALOG.RESPONSEUNREADABLE` vem só da
chamada tipada, quando a saída não converte para o `TResponse`. A conversão acontece depois do `COMMIT`, então a
transação existe, e o número dela vem em `BksError.AuthorizationCode`. Leia o log pelo número. Não a trate como
desfeita e não reenvie com chave nova, porque isso grava a transação duas vezes.

**O SQLSTATE do banco vira um erro do motor.** O template usa SQLSTATE próprios, e o motor traduz cada um
que chega da `CALL`:

| SQLSTATE | De onde vem | Erro do motor |
|---|---|---|
| `BKS07` | `Close`: recusa com código fora de 61000 a 69999, ou sem tag ou descrição | `40407` `CATALOG.REFUSALINVALID` |
| `BKS08` | `Close`: `pError` preenchido sem passar pelo bloco que levanta `BKS01` | `40407` `CATALOG.REFUSALINVALID` |
| `BKS09` | `Open` ou `Close`: ações que não combinam com a fase, ou `Close` sem `Open` aberto para execução | `40408` `PROCEDURE.FAILURE` |
| `BKS10` | `Close`: a saída não é objeto JSON | `40410` `CATALOG.OUTPUTINVALID` |
| `55P03` | a espera por uma linha travada passou do `lock_timeout` que `Open` pôs | `50102` `DATABASE.TIMEOUT` |
| `57014`, classe `57P` ou classe `08` | o tempo do comando se esgotou, ou a conexão caiu, durante a `CALL` | `50103` `DATABASE.OUTCOMEUNKNOWN` |
| outro, como `P0001`, `25000` ou `25006` | a procedure falhou, ou saiu antes do `Close` | `40408` `PROCEDURE.FAILURE` |

Fora o `50103`, a `CALL` inteira é desfeita, nada fica no log e a chave fica livre. No `50103`, a procedure pode
ter comitado, e só o reenvio com a mesma chave diz o desfecho. O `BKS01` não aparece na tabela: ele é a recusa de
negócio, que o bloco interno pega e `Close` grava no log.

O comando da gravação espera o tempo limite da linha do catálogo mais 5 segundos, para o `lock_timeout` do banco
vencer antes. Nos comandos do motor fora da `CALL`, como a leitura do catálogo e do log, as classes 08, 53, 57 e 58
são `Infrastructure`, e o `57014` é `50102`. O resto é `40409` `DATABASE.ERROR`.

O cancelamento pelo `CancellationToken` de quem chama não vira `BksError`: sai como `OperationCanceledException`.
Depois do envio da `CALL`, ele deixa o desfecho incerto como o `50103`. Nos dois casos, reenvie com a mesma chave.

**A origem e o stack trace contam de onde o erro veio.** A descrição nunca traz valor de campo. A `Source` é
`Bks.Engine` no erro do motor, o nome da procedure na recusa dela e o nome da classe na recusa de uma etapa em
código. No erro do banco, ela traz também o SQLSTATE e a tabela, a coluna e a restrição, quando há. O texto da
mensagem, o `DETAIL` e o `HINT` não saem, porque podem levar valor de campo. O `StackTrace` vem só no erro nascido
de exceção. Uma API que repassa o erro inteiro expõe a estrutura interna: a de exemplo mostra os dois só em
`Development`, e uma API real os filtra antes de responder ao usuário final.

**O motor emite telemetria; a aplicação a exporta.** A fonte se chama `Bks.Engine`, no `ActivitySource` e
no `Meter`, e o nome está em `BksDiagnostics.SourceName`. Sem ouvinte, nada é criado.

Cada chamada de gravação, de validação, de consulta, de decisão e de estorno abre um span
`bks.transaction.{operação}`:

| Método | Span |
|---|---|
| `ExecuteAsync` | `bks.transaction.execute` |
| `PrepareAsync` | `bks.transaction.prepare` |
| `ValidateAsync` | `bks.transaction.validate` |
| `QueryAsync` | `bks.transaction.query` |
| `ConfirmAsync`, `UndoAsync` | `bks.transaction.confirm`, `bks.transaction.undo` |
| `ReverseAsync` | `bks.transaction.reverse` |

`FindTransactionAsync` e `ListPreparedAsync` não abrem span. O `40201` `KEY.REQUIRED` e o `40203` `KEY.TOOLONG`
voltam antes de o span ser aberto, e por isso não aparecem nos spans nem na medida de duração.

| Etiqueta ou evento | Quando |
|---|---|
| `bks.transaction.code`, `bks.channel` | sempre; o código é o número da transação. A decisão abre o span só com o localizador e ganha o código quando o motor acha a preparada |
| `bks.transaction.tag` | depois que o motor acha a linha do catálogo; é só a descrição, para quem lê o trace |
| `bks.authorization.code`, `bks.idempotency.replay`, `bks.transaction.status` | no sucesso |
| `bks.outcome` | `Success` ou `Failure` |
| evento `bks.error` | um por erro, com `bks.error.code`, `bks.error.tag`, `bks.error.kind` e, quando há, `bks.error.field`; no `40103` `INPUT.UNKNOWNFIELD`, o campo fica fora, porque o nome vem de quem chama |
| evento `bks.postprocessing.failed` | a [50] falhou, com o tipo da exceção em `bks.exception.type` |

O span fica com status `Error` só no erro `Infrastructure` e no erro nascido de exceção, como o
`PROCEDURE.FAILURE`. A recusa de negócio, de entrada ou de acesso não é falha da operação, e o span fica
`Unset`. O `40410` e o `40413` também deixam o span `Unset`: o motor os monta sem exceção.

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
| `output`, `error` | a saída, sem os campos marcados `sensitive` no layout de saída, ou a recusa de negócio da procedure, com código, tag, tipo, descrição, campo e origem |
| `sensitiveDigest` | o HMAC-SHA256 (Hash-based Message Authentication Code com SHA-256) dos campos sensíveis, para o reenvio conferir o valor sem guardá-lo |
| `context` | o contexto fixo, sem o espaço do cliente |
| `decision`, `decidedBy`, `decidedAt` | a decisão da preparada |
| `decisionInput`, `decisionOutput`, `decisionContext` | a entrada, a saída e o contexto da decisão |
| `decisionSensitiveDigest` | o HMAC-SHA256 dos campos sensíveis da entrada da decisão, para a decisão repetida conferir o valor |
| `reversesAuthorizationCode` | a original, na linha do estorno |

A falha técnica não deixa linha: o erro dela volta na chamada e vai à telemetria. A recusa da [10] ou da [20]
também não deixa linha, porque volta antes da `CALL`.

## Demonstração

Abra `Adapters/Outbound/Telemetry/EngineTelemetry.cs` em `src/Bks.Engine`. Mostre o nome do span, o método
`Identify`, que põe o código e a tag, as etiquetas do sucesso, o evento por erro, a regra do status `Error` e a
medida gravada no `Dispose`. Depois abra `Adapters/Outbound/Database/PostgreSql/PostgreSqlFailures.cs` e mostre a
tradução dos SQLSTATE do template.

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
6. a procedure preenche `pError` e chama `Close` sem levantar `BKS01`;
7. a procedure, trocada por `CREATE OR REPLACE` depois do registro, não chama `Open` nem `Close`;
8. a [20] devolve erro de tipo `Business`;
9. a procedure espera uma linha travada além do tempo limite da linha do catálogo;
10. a conexão cai depois do envio da `CALL`;
11. a procedure faz `RAISE EXCEPTION`.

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

**Exercício 4 — a decisão e o estorno.** Prepare 3 na `001` por `POST {{api}}/prepared/1003` com a chave
`m07-{{s}}-e`, com `acquirerCode` e `reason` nulos. Desfaça pela chave com
`{"account":"001","amount":3,"acquirerCode":null,"reason":"R"}`. Estorne o depósito
`m07-{{s}}-a` pelo código `1004` com a chave `m07-{{s}}-f`. Leia o log pela chave
`m07-{{s}}-a`. Anote o nome de cada span e compare `bks.transaction.code` e `bks.transaction.tag` no span da
preparação e no da decisão.

**Exercício 5 — o pós-processamento que falha.** No `PaymentSteps.cs` da cópia, faça a `PaymentLog` lançar
exceção quando o valor for 2. Acrescente `using System;` no arquivo e ponha no começo do `RunAsync`:

```csharp
if (context.Call.Payload.To<JsonObject>()!["amount"]!.GetValue<decimal>() == 2)
{
    throw new TimeoutException("fila fora");
}
```

Reinicie a API. Mande `POST {{api}}/transactions/1003` com a chave `m07-{{s}}-g`, o corpo
`{"account":"001","amount":2,"acquirerCode":"A2","reason":null}` e o cabeçalho
`X-Correlation-Id: 0b8f3c2e-1d4a-4c55-9a77-2f1e6d3b9c10`. Reenvie igual. Anote `postProcessingFailed` nas
duas respostas e as linhas do console.

**Exercício 6 — seguir pela correlação.** Ache a transação do exercício 5 pela correlação e pelo trace:

```sql
SELECT authorizationCode, transactionCode, transactionTag, status, context ->> 'traceId' AS traceId
  FROM bks.transactionLog WHERE context ->> 'correlationId' = '0b8f3c2e-1d4a-4c55-9a77-2f1e6d3b9c10';
```

Compare o `traceId` com o que a linha `span` do exercício 5 mostra depois do status.

**Exercício 7 — a espera pela trava.** Registre um depósito de laboratório com tempo limite de 3 segundos, sobre a
procedure de depósito do exemplo:

```sql
CALL bks.spxCatalogRegister(9701, 'LAB.DEPOSIT.LOCK', 1, 'SinglePhase', 'wallet.sptDeposit',
    bks.fcnLayout('account text(20), amount decimal'), bks.fcnLayout('balance decimal'), pTimeoutSeconds => 3);
```

Num `psql`, trave a conta `002` e deixe a transação aberta:

```sql
BEGIN;
SELECT balance FROM wallet.account WHERE tenantId = 'banco1' AND number = '002' FOR UPDATE;
```

Deposite 1 na `002` pelo código `9701` com a chave `m07-{{s}}-h`. Anote o tempo, a resposta e a linha `span`.
Rode `ROLLBACK;` no `psql` e reenvie o depósito igual, com a mesma chave.

**Exercício 8 — o template quebrado.** Crie e registre uma procedure de laboratório. Cada valor de 1 a 4 fere o
template num ponto diferente; os outros valores passam:

```sql
CREATE OR REPLACE PROCEDURE wallet.sptLabDefects(
    pHeader jsonb, pPayload jsonb, pRequest jsonb, INOUT pState jsonb, INOUT pOutput jsonb, INOUT pError jsonb)
LANGUAGE plpgsql AS $$
DECLARE
    vActions jsonb   := pHeader->'actions';
    vAmount  numeric := (pPayload->>'amount')::numeric;
BEGIN
    CALL bks.spxTransactionOpen(pHeader, pRequest, pState, pOutput, pError);
    IF pState->>'outcome' = 'Run' THEN
        BEGIN
            IF vActions ? 'Validate' AND vAmount = 1 THEN
                pError := '{"code":70001,"tag":"LAB.OUTOFRANGE","description":"Código fora da faixa."}';
            END IF;

            IF pError IS NULL AND vActions ? 'Prepare' THEN
                pOutput := CASE WHEN vAmount = 2 THEN '[2]'::jsonb ELSE jsonb_build_object('echo', vAmount) END;
            END IF;

            IF pError IS NOT NULL THEN
                RAISE EXCEPTION USING ERRCODE = 'BKS01';
            END IF;
        EXCEPTION WHEN SQLSTATE 'BKS01' THEN
            pState := pState || '{"outcome":"Refused"}';
        END;
        IF vAmount = 3 THEN
            pError := '{"code":61097,"tag":"LAB.REFUSED","description":"Recusa fora do bloco."}';
        END IF;
        IF vAmount = 4 THEN
            RETURN;
        END IF;
        CALL bks.spxTransactionClose(pHeader, pRequest, pState, pOutput, pError);
    END IF;
    COMMIT;
END $$;

CALL bks.spxCatalogRegister(9702, 'LAB.DEFECTS', 1, 'SinglePhase', 'wallet.sptLabDefects',
    bks.fcnLayout('amount decimal'), bks.fcnLayout('echo decimal'));
```

Mande `POST {{api}}/transactions/9702` com `{"amount":10}` e a chave `m07-{{s}}-t0`. Depois mande um valor de 1 a 4,
cada um com a chave `m07-{{s}}-t1` a `m07-{{s}}-t4`. Anote o código, a `source` e a linha `span` de cada um. Por
fim, troque a procedure por uma que não chama `Open` nem `Close`, mande `{"amount":10}` com a chave `m07-{{s}}-t5`
e confira o catálogo:

```sql
CREATE OR REPLACE PROCEDURE wallet.sptLabDefects(
    pHeader jsonb, pPayload jsonb, pRequest jsonb, INOUT pState jsonb, INOUT pOutput jsonb, INOUT pError jsonb)
LANGUAGE plpgsql AS $$
BEGIN
    pOutput := jsonb_build_object('echo', (pPayload->>'amount')::numeric);
    COMMIT;
END $$;

SELECT code, version, procedureName, defects FROM bks.fcnCatalogDefects();
```

Depois, recrie a primeira versão da procedure com o primeiro `CREATE OR REPLACE`.

**Exercício 9 — o rastro das duas fases e do estorno.** Liste o que aconteceu neste módulo:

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
| 5 | `System` | `40407` `CATALOG.REFUSALINVALID`, pelo `BKS07`; tudo é desfeito, sem log | 500 |
| 6 | `System` | `40407` `CATALOG.REFUSALINVALID`, pelo `BKS08`; tudo é desfeito, sem log | 500 |
| 7 | `System` | `40413` `PROCEDURE.STATEMISSING`; `bks.fcnCatalogDefects()` lista a linha | 500 |
| 8 | `Business` | o código da etapa, de 61000 a 69999; a recusa volta antes da `CALL`, não vai ao log e a chave fica livre | 422 |
| 9 | `Infrastructure` | `50102` `DATABASE.TIMEOUT`, pelo `55P03`; tudo é desfeito | 503 |
| 10 | `Infrastructure` | `50103` `DATABASE.OUTCOMEUNKNOWN`; reenvie com a mesma chave | 503 |
| 11 | `System` | `40408` `PROCEDURE.FAILURE`, com o SQLSTATE `P0001`; tudo é desfeito | 500 |

**Exercício 2.** Quatro spans e quatro medidas. O depósito é `bks.transaction.execute` com
`bks.transaction.code=1001`, `bks.transaction.tag=WALLET.DEPOSIT`, `bks.outcome=Success`, o número e
`bks.idempotency.replay=False`. O reenvio tem o mesmo número e `True`. O depósito alto tem status `Unset`,
`bks.outcome=Failure` e o evento `bks.error` com `bks.error.code=61001`, `bks.error.tag=AMOUNT.LIMIT` e
`bks.error.kind=Business`. A consulta é `bks.transaction.query`, sem número. Cada medida
`bks.transaction.duration` traz `bks.operation` e `bks.outcome`. A primeira chamada depois de reiniciar a
API dura mais, porque abre a conexão e lê o catálogo.

**Exercício 3.** A falha da procedure tem status `Error` e o evento com `bks.error.code=40408`,
`bks.error.tag=PROCEDURE.FAILURE` e `bks.error.kind=System`: o tipo é `System`, mas o erro nasceu de exceção.
O usuário barrado tem status `Unset`, `bks.outcome=Failure` e o evento com `40302` `ACCESS.DENIED`. Nenhum dos
dois deixa linha no log.

**Exercício 4.** Os spans são `bks.transaction.prepare`, `bks.transaction.undo` e
`bks.transaction.reverse`. Os dois primeiros terminam com `bks.transaction.code=1003` e
`bks.transaction.tag=CARD.PAYMENT`. A decisão só recebe o localizador: o span dela abre sem código e o ganha
quando o motor acha a preparada e lê a versão no catálogo. O estorno leva `1004` e `WALLET.DEPOSIT.REVERSE`.
A leitura do log não gera span nem medida.

**Exercício 5.** A primeira resposta é `200` com `postProcessingFailed` verdadeiro, e o pagamento ficou
gravado. O console mostra a medida `bks.postprocessing.failures 1` e o evento
`bks.postprocessing.failed` com `bks.exception.type=TimeoutException`, num span `bks.transaction.execute` com
`bks.outcome=Success`. O reenvio volta com `postProcessingFailed` falso: a [50] não roda no reenvio, então não há
nova tentativa.

**Exercício 6.** Uma linha, com `transactionCode` igual a `1003`, `transactionTag` igual a `CARD.PAYMENT` e
`status` igual a `Succeeded`, com o mesmo `traceId` da linha `span` da chamada. A correlação que o cliente mandou é
a ponte entre o log, o trace e o sistema dele.

**Exercício 7.** A resposta chega em cerca de 3 segundos: `503` com `50102` `DATABASE.TIMEOUT`, tipo
`Infrastructure`, e `source` com `wallet.sptDeposit: SQLSTATE 55P03`. O span tem status `Error` e
`bks.outcome=Failure`. A `CALL` foi desfeita, inclusive a linha que `Open` inseriu no log. Depois do `ROLLBACK`, o
reenvio volta `200` com `isReplay` falso: a chave estava livre, e o depósito rodou pela primeira vez.

**Exercício 8.**

| Chave | Resposta | `source` | Span |
|---|---|---|---|
| `t0` | `200` com `{"echo": 10}` | nenhuma | `Unset`, `bks.outcome=Success` |
| `t1` | `500` com `40407` `CATALOG.REFUSALINVALID` | `wallet.sptLabDefects: SQLSTATE BKS07` | `Error` |
| `t2` | `500` com `40410` `CATALOG.OUTPUTINVALID` | `wallet.sptLabDefects` | `Unset` |
| `t3` | `500` com `40407` `CATALOG.REFUSALINVALID` | `wallet.sptLabDefects: SQLSTATE BKS08` | `Error` |
| `t4` | `500` com `40408` `PROCEDURE.FAILURE` | `wallet.sptLabDefects: SQLSTATE 25000` | `Error` |
| `t5` | `500` com `40413` `PROCEDURE.STATEMISSING` | `wallet.sptLabDefects` | `Unset` |

No `t4`, o `RETURN` antes do `Close` deixou o log em `Running`, e o gatilho do log recusou o `COMMIT`. A consulta
ao catálogo lista a linha `9702` com três defeitos: não chama `Open`, `Close` e `COMMIT` nesta ordem, não tem o
bloco que desfaz o efeito na recusa e não trata todas as ações do modo dela. Só a `t0` deixou linha no log.

**Exercício 9.** O depósito `m07-a1-a` está `Succeeded`, e o estorno `m07-a1-f` traz o número dele em
`reversesAuthorizationCode`. O pagamento `m07-a1-e` está `Undone`, com `decision` igual a `Undo` e
`decidedBy` igual a `ana`. O pagamento `m07-a1-g` está `Succeeded`, com `decision` nulo, porque rodou o fluxo
inteiro numa chamada. O depósito alto `m07-a1-b` está `Refused`. O depósito `m07-a1-h` está `Succeeded`, e a
`m07-a1-t0`, também. A falha `m07-a1-c`, o usuário barrado `m07-a1-d` e as chaves `t1` a `t5` não aparecem. A
tentativa da `h` com a conta travada também não deixou linha.
