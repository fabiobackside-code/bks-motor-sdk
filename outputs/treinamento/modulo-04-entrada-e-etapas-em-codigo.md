# Módulo 4 — A conferência da entrada e as etapas em código

**Objetivo:** ler os erros `INPUT.*` do layout, esconder um campo sensível do log e escrever as quatro
etapas em código de uma transação, prevendo o que cada uma faz no sucesso, na recusa e na falha.

**Duração estimada:** 60 minutos.

| Bloco | Minutos |
|---|---|
| Conceito | 15 |
| Demonstração | 8 |
| Exercícios | 37 |

**Pré-requisito:** módulos 1 a 3.

## Conceito

**O layout recusa com um erro por campo.** A conferência roda antes do banco, e a recusa não grava log nem
prende a chave. A mensagem nunca traz o valor recebido.

| Código | Quando |
|---|---|
| `INPUT.NOTJSON` | o corpo não é um objeto JSON |
| `INPUT.REQUIRED` | falta um campo obrigatório |
| `INPUT.UNKNOWNFIELD` | o campo não existe no layout |
| `INPUT.TOOLONG` | o texto passa do tamanho |
| `INPUT.WRONGTYPE` | o tipo é diferente do layout |
| `INPUT.INVALID` | outra regra do layout não atendida |

O campo opcional que chega nulo conta como ausente. Isso serve ao campo que só ganha valor numa fase
seguinte, como no módulo 5.

**O campo sensível não vai ao log.** A marca `sensitive` no layout vira `x-sensitive` no JSON Schema. O
motor tira o campo da entrada e da saída antes de gravar, e o reenvio não o compara. A procedure recebe o
campo; o log, não. No reenvio, a saída volta sem os campos sensíveis.

**As etapas têm ordem fixa.** O motor roda cinco etapas em toda fase, e quatro delas podem ser código da
aplicação:

| Etapa | Herde de | Regra |
|---|---|---|
| [10] | `BksPreProcessingStep` | completa a entrada; roda também no reenvio, então não deve ter efeito fora dela |
| [20] | `BksValidationStep` | só olha a entrada; roda também no reenvio |
| [30] | do motor | registra a chave e o log |
| [40] | `BksProcessingStep` | o efeito de negócio, na conexão da transação; pode chamar a procedure com `CallProcedureAsync` |
| [50] | `BksPostProcessingStep` | depois do commit, uma vez, só no sucesso |

**O registro é por código.** A aplicação declara as etapas com `.Transaction(code, t => t.Step<...>())`,
uma de cada tipo. A linha do catálogo leva `pRequiresCode => true`. Os dois lados precisam combinar, ou a
chamada volta `CATALOG.NOTSUPPORTED`: a marca sem etapa, ou a etapa sem a marca. Registro repetido ou vazio
falha na subida.

**O pré-processamento roda antes da conferência completa.** O motor confere o layout primeiro sem cobrar
os obrigatórios; o campo estranho já recusa ali. Depois roda a [10], confere tudo e roda a [20]. A coluna
`input` guarda a entrada recebida, e `completedInput` guarda a completada. O reenvio compara a recebida,
então um pré que gera valor novo não quebra a chave.

**A [20] recusa sem log.** A lista de erros que ela devolve volta inteira, e nada vai ao banco.

**A [40] roda na transação do log.** `BksProcessingContext` traz a entrada completa, o
`AuthorizationCode`, a `Connection` e `CallProcedureAsync`. Sem procedure no catálogo, registre a linha com
`NULL` no lugar do nome, e a [40] faz todo o efeito.

| A [40] devolve | O motor |
|---|---|
| sucesso | conclui o log e faz o commit |
| erro `Business` | desfaz o efeito, grava a recusa no log e faz o commit |
| erro de outro tipo | desfaz tudo e libera a chave |
| exceção | desfaz tudo e libera a chave; a que não é do banco chega a quem chamou |

O commit que a [40] mandar pela conexão é recusado pelo gatilho do log, e a falha desfaz tudo.

**A [50] não muda o resultado.** Ela roda depois do commit, uma vez por fase, e não roda no reenvio. Se ela
lança exceção, a resposta continua de sucesso, com `postProcessingFailed` verdadeiro. Não há garantia de
entrega: se o processo cair entre o commit e a [50], ela não roda depois.

As etapas são criadas no escopo da sessão. Duas chamadas ao mesmo tempo na mesma sessão dividem a mesma
instância.

## Demonstração

Abra `PaymentSteps.cs` na API de exemplo. `UndoNeedsReason` é uma [20] que olha a fase em
`context.Phase`. `PaymentLog` é uma [50] que registra a fase e o número, sem dado da conta.

Mostre `StepTests.FalhaTecnicaDoCodigoDesfazTudoELiberaAChave` em `tests/Bks.Engine.Tests`: os três casos
são o erro técnico, o commit pela conexão e a exceção da aplicação.

## Exercícios

```http
@api = http://localhost:5080
@s = a1
```

Todas as chamadas levam `X-Tenant: banco1`, `X-User: ana`, `X-Channel: caixa` e
`Content-Type: application/json`, salvo quando o exercício diz outro valor.

**Exercício 1 — um erro por campo.** Deposite em `WALLET.DEPOSIT`, com a chave `m04-{{s}}-erros`, o corpo
`{"amount":"abc","extra":1,"account":"012345678901234567890"}`. Anote cada `code` com o seu `field`. Depois
mande a mesma chave com `[1]` e, por fim, com `{"account":"001","amount":5}`.

**Exercício 2 — o campo sensível.** Registre uma transação com senha, que usa a procedure do depósito:

```sql
CALL bks.spxCatalogRegister('LAB.PIN', 1, 'SinglePhase', 'wallet.sptDeposit',
    bks.fcnLayout('account text(20), amount decimal, pin text(6) sensitive'), bks.fcnLayout('balance decimal'));
```

Deposite `{"account":"001","amount":1,"pin":"123456"}` com a chave `m04-{{s}}-pin`. Reenvie a mesma chave
com `"pin":"999999"`. Depois mande `"pin":"1234567"` com a chave `m04-{{s}}-pin2`. Confira o log:

```sql
SELECT input FROM bks.transactionLog WHERE idempotencyKey = 'm04-a1-pin';
```

**Exercício 3 — as quatro etapas.** Na sua cópia da API de exemplo, crie `DepositSteps.cs`:

```csharp
using System.Collections.Generic;
using System.Text.Json.Nodes;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;

namespace Bks.Engine.Sample.Api;

/// <summary>[10] Sem conta na entrada, usa a conta 001.</summary>
public sealed class DefaultAccount : BksPreProcessingStep
{
    /// <inheritdoc />
    public override Task<BksResult<BksPayload>> RunAsync(BksStepContext context, CancellationToken ct)
    {
        var fields = context.Payload.To<JsonObject>()!;
        fields["account"] ??= "001";
        return Task.FromResult(BksResult<BksPayload>.Success(BksPayload.From(fields)));
    }
}

/// <summary>[20] O valor precisa ser positivo.</summary>
public sealed class PositiveAmount : BksValidationStep
{
    /// <inheritdoc />
    public override Task<IReadOnlyList<BksError>> RunAsync(BksStepContext context, CancellationToken ct) => Task.FromResult<IReadOnlyList<BksError>>(
        context.Payload.To<JsonObject>()!["amount"]!.GetValue<decimal>() > 0
            ? []
            : [new(BksErrorKind.Input, "AMOUNT.NOTPOSITIVE", "O valor precisa ser positivo.", "amount")]);
}

/// <summary>[40] Recusa acima de 500 e, abaixo disso, chama a procedure do catálogo.</summary>
public sealed class DepositCap : BksProcessingStep
{
    /// <inheritdoc />
    public override Task<BksResult<BksPayload>> RunAsync(BksProcessingContext context, CancellationToken ct) =>
        context.Call.Payload.To<JsonObject>()!["amount"]!.GetValue<decimal>() switch
        {
            > 500 => Task.FromResult(BksResult<BksPayload>.Failure(new BksError(BksErrorKind.Business, "AMOUNT.CAP", "Acima de 500 pelo caixa.", "amount"))),
            13 => Task.FromResult(BksResult<BksPayload>.Failure(new BksError(BksErrorKind.Infrastructure, "LAB.DOWN", "Serviço fora do ar."))),
            _ => context.CallProcedureAsync(ct),
        };
}

/// <summary>[50] Registra a transação concluída.</summary>
public sealed partial class DepositNotice(ILogger<DepositNotice> logger) : BksPostProcessingStep
{
    /// <inheritdoc />
    public override Task RunAsync(BksPostProcessingContext context, CancellationToken ct)
    {
        Done(logger, context.Reply.AuthorizationCode);
        return Task.CompletedTask;
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Depósito pelo caixa concluído, autorização {AuthorizationCode}")]
    private static partial void Done(ILogger logger, long? authorizationCode);
}
```

No `Program.cs`, acrescente o código depois do `CARD.PAYMENT`, reinicie a API e registre a versão 1 sem a
marca:

```csharp
    .Transaction("CARD.PAYMENT", static payment => payment
        .Step<UndoNeedsReason>()
        .Step<PaymentLog>())
    .Transaction("WALLET.DEPOSIT.TELLER", static deposit => deposit
        .Step<DefaultAccount>()
        .Step<PositiveAmount>()
        .Step<DepositCap>()
        .Step<DepositNotice>()));
```

```sql
CALL bks.spxCatalogRegister('WALLET.DEPOSIT.TELLER', 1, 'SinglePhase', 'wallet.sptDeposit',
    bks.fcnLayout('account text(20), amount decimal'), bks.fcnLayout('balance decimal'));
```

Deposite `{"amount":10}` com a chave `m04-{{s}}-tel0`. Anote o código e a mensagem. Depois publique a
versão 2 com a marca:

```sql
CALL bks.spxCatalogRegister('WALLET.DEPOSIT.TELLER', 2, 'SinglePhase', 'wallet.sptDeposit',
    bks.fcnLayout('account text(20), amount decimal'), bks.fcnLayout('balance decimal'), pRequiresCode => true);
CALL bks.spxCatalogActivate('WALLET.DEPOSIT.TELLER', 2);
```

**Exercício 4 — o pré-processamento.** Deposite `{"amount":10}` em `WALLET.DEPOSIT.TELLER` com a chave
`m04-{{s}}-tel1`. Reenvie igual. Depois reenvie a mesma chave com `{"account":"001","amount":10}`. Confira
as duas colunas da entrada:

```sql
SELECT input, completedInput FROM bks.transactionLog WHERE idempotencyKey = 'm04-a1-tel1';
```

**Exercício 5 — a validação.** Deposite `{"amount":-5}` com a chave `m04-{{s}}-tel2`. Depois mande a mesma
chave com `{"amount":5,"x":1}`.

**Exercício 6 — a recusa de negócio em código.** Deposite `{"amount":600}` com a chave `m04-{{s}}-tel3` e
reenvie igual. Confira o `status` e o `error` da linha.

**Exercício 7 — a falha técnica em código.** Deposite `{"amount":13}` com a chave `m04-{{s}}-tel4`. Depois
mande a mesma chave com `{"amount":14}`.

**Exercício 8 — a procedure dentro do código.** Deposite `{"account":"999","amount":14}` com a chave
`m04-{{s}}-tel5`.

**Exercício 9 — o pós-processamento.** No console da API, procure a linha "Depósito pelo caixa
concluído". Conte quantas vezes ela aparece para os exercícios 4 a 8.

## Gabarito

**Exercício 1.** `400` com três erros: `INPUT.WRONGTYPE` em `amount`, `INPUT.TOOLONG` em `account` e
`INPUT.UNKNOWNFIELD` em `extra`. Com `[1]`, `400` com `INPUT.NOTJSON`. Com o corpo certo, `200`: as recusas
do layout não gravaram log nem prenderam a chave.

**Exercício 2.** O primeiro volta `200`. O reenvio com outro `pin` volta `200` com o mesmo número e
`isReplay` verdadeiro: o campo sensível fica fora da comparação. O terceiro volta `400` com
`INPUT.TOOLONG` no campo `pin`. A coluna `input` tem só `amount` e `account`.

**Exercício 3.** `503` com `CATALOG.NOTSUPPORTED` e a mensagem "A aplicação tem etapa em código, mas a linha
do catálogo não leva a marca requiresCode.". Uma API sem essas etapas, como a de exemplo sem a sua mudança,
recebe a recusa contrária quando a versão 2 fica corrente: "A transação exige etapa em código, que esta aplicação não registrou.".

**Exercício 4.** O primeiro volta `200` e deposita 10 na `001`. O reenvio igual volta `isReplay`
verdadeiro. O reenvio com a conta explícita volta `409` com `KEY.CONFLICT`: o motor compara a entrada
recebida, `{"amount": 10}`, e não a completada. A consulta mostra `input` sem a conta e `completedInput`
com `"account": "001"`.

**Exercício 5.** O primeiro volta `400` com `AMOUNT.NOTPOSITIVE`, da [20], sem log. O segundo volta `400`
com `INPUT.UNKNOWNFIELD` no campo `x`: o campo estranho recusa antes da [10]. A chave continua livre.

**Exercício 6.** As duas chamadas voltam `422` com `AMOUNT.CAP`. A linha tem `status` igual a `Refused` e o
erro em `error`. O saldo não muda.

**Exercício 7.** `503` com `LAB.DOWN`, tipo `Infrastructure`. Nada fica no log. A mesma chave com 14 volta
`200`: o erro técnico desfez tudo e liberou a chave.

**Exercício 8.** `422` com `ACCOUNT.NOTFOUND` no campo `account`. A recusa veio da procedure, chamada pela
[40] com `CallProcedureAsync`, e fica no log como qualquer recusa de negócio.

**Exercício 9.** Duas vezes: no depósito do exercício 4 e no de 14 do exercício 7. A [50] não roda no
reenvio nem na recusa, e não roda quando a falha técnica desfez tudo.
