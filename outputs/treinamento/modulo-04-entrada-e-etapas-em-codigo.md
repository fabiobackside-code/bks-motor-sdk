# Módulo 4 — A conferência da entrada e as etapas em código

**Objetivo:** ler os erros `INPUT.*` do layout, esconder um campo sensível do log e escrever as três
etapas em código de uma transação. A regra de limite fica na procedure. Preveja o que cada parte faz no
sucesso, na recusa e na falha.

**Duração estimada:** 60 minutos.

| Bloco | Minutos |
|---|---|
| Conceito | 15 |
| Demonstração | 8 |
| Exercícios | 37 |

**Pré-requisito:** módulos 1 a 3.

## Conceito

**O layout recusa com um erro por campo.** A conferência roda antes do banco, e a recusa não grava log nem
prende a chave. A descrição nunca traz o valor recebido. Todos são do tipo `System`, e o nome do campo vem
em `field`.

| Código | Tag | Quando |
|---|---|---|
| 40101 | `INPUT.NOTJSON` | o corpo não é um objeto JSON, ou repete uma chave, como `{"amount":1,"amount":2}` |
| 40102 | `INPUT.REQUIRED` | falta um campo obrigatório |
| 40103 | `INPUT.UNKNOWNFIELD` | o campo não existe no layout |
| 40104 | `INPUT.TOOLONG` | o texto passa do tamanho |
| 40105 | `INPUT.WRONGTYPE` | o tipo é diferente do layout |
| 40106 | `INPUT.INVALID` | outra regra do layout não atendida |

O campo opcional que chega nulo conta como ausente. Isso serve ao campo que só ganha valor numa fase
seguinte, como no módulo 5.

**O campo sensível não vai ao log.** A marca `sensitive` no layout vira `x-sensitive` no JSON Schema. O
motor tira o campo da entrada que manda ao log em `pRequest`, e `bks.spxTransactionClose` o tira da saída
gravada. O reenvio o confere pelo HMAC (Hash-based Message Authentication Code), como no módulo 3. A procedure
recebe o campo em `pPayload`; o log, não. No reenvio, a saída volta sem os campos sensíveis.

**As etapas têm ordem fixa.** Em toda fase, o motor roda três etapas que podem ser código da aplicação e,
entre elas, a `CALL` da procedure:

| Etapa | Herde de | Regra |
|---|---|---|
| [10] | `BksPreProcessingStep` | completa a entrada; roda também no reenvio, então não deve ter efeito fora dela |
| [20] | `BksValidationStep` | só olha a entrada; roda também no reenvio |
| — | do motor | a `CALL`: a procedure abre o estado, faz o efeito, fecha o estado e comita |
| [50] | `BksPostProcessingStep` | depois da resposta da `CALL`, uma vez por fase, só no sucesso |

As três rodam fora da transação de banco: [10] e [20] antes da `CALL`, [50] depois do `COMMIT` da procedure.
Nenhum código C# roda com a transação aberta. A regra que depende do saldo, do limite ou da hora fica na
procedure, que a confere com a linha travada.

**O registro é por código.** A aplicação declara as etapas com `.Transaction(1006, t => t.Step<...>())`,
no máximo uma de cada tipo, pelo código numérico da linha. A linha do catálogo leva `pRequiresCode => true`.
Os dois lados precisam combinar, ou a chamada volta `40403` `CATALOG.NOTSUPPORTED`: a marca sem etapa, ou a
etapa sem a marca. Registro repetido, vazio ou com código zero ou negativo falha na subida.

**O pré-processamento roda antes da conferência completa.** O motor confere o layout primeiro sem cobrar
os obrigatórios; o campo estranho já recusa ali. Depois roda a [10], confere tudo e roda a [20]. A coluna
`input` guarda a entrada recebida, e `completedInput` guarda a completada. O reenvio compara a recebida,
então um pré que gera valor novo não quebra a chave.

**A recusa de [10] ou [20] volta antes do banco.** A lista de erros que a [20] devolve volta inteira, nada é
gravado e a chave fica livre. O erro de tipo `System` ou `Infrastructure` sai do mesmo jeito. A exceção
lançada em [10] ou [20] chega direto a quem chamou, também antes da `CALL`, sem nada gravado.

**A etapa recusa com código da faixa do consumidor.** A recusa de negócio usa
`BksError.Business(code, tag, description, field)`, com o código de 61000 a 69999; fora da faixa, ou sem tag
ou descrição, o método lança `ArgumentException`. O erro de outro tipo usa o construtor de `BksError` com o
código na faixa do tipo, como 59001 para `Infrastructure`. O motor preenche a `source` com o nome da classe
da etapa.

**A recusa da procedure fica no log.** Quando a [20] libera, a procedure confere de novo o que é dela, como o
limite e a existência da conta, em `Validate`. A recusa dela levanta `BKS01`, desfaz o efeito e fica no log como
`Refused`, como no módulo 2. O reenvio devolve a mesma recusa, sem rodar a procedure de novo.

**A [50] não muda o resultado.** Ela roda depois do `COMMIT`, uma vez por fase, e não roda no reenvio. Recebe o
número de autorização preenchido. Se ela lança exceção, a resposta continua de sucesso, com
`postProcessingFailed` verdadeiro. Não há garantia de entrega: se o processo cair entre o `COMMIT` e a [50], ela
não roda depois, nem no reenvio. O aviso que não pode se perder vai para uma tabela gravada pela própria
procedure.

As etapas são criadas no escopo da sessão. Duas chamadas ao mesmo tempo na mesma sessão dividem a mesma
instância.

## Demonstração

Abra `PaymentSteps.cs` na API de exemplo. `UndoNeedsReason` é uma [20] que olha a fase em
`context.Phase`. `PaymentLog` é uma [50] que registra a fase e o número, sem dado da conta.

Em `src/Bks.Engine.Tests`, mostre três testes de `StepTests`. `ValidacaoRecusaSemLogEComOsErrosDela`: a [20]
recusa, nada vai ao log, e a mesma chave passa depois com outra entrada. `PosRodaUmaVezDepoisDoCommitESoNoSucesso`:
a [50] não roda no reenvio nem na recusa. `AplicacaoSemAEtapaRecusaEmVezDeRodarIncompleta`: a linha com a marca
numa aplicação sem as etapas é recusada sem efeito.

Mostre também `Architecture.TransactionControlTests.MotorNaoControlaTransacao`: ele recusa `BeginTransaction`,
`SAVEPOINT`, `COMMIT` e `ROLLBACK` no código do motor.

## Exercícios

```http
@api = http://localhost:5080
@s = a1
```

Todas as chamadas levam `X-Tenant: banco1`, `X-User: ana`, `X-Channel: caixa` e
`Content-Type: application/json`, salvo quando o exercício diz outro valor.

**Exercício 1 — um erro por campo.** Deposite pelo código `1001`, com a chave `m04-{{s}}-erros`, o corpo
`{"amount":"abc","extra":1,"account":"012345678901234567890"}`. Anote cada `code` com o seu `field`. Depois
mande a mesma chave com `[1]`, com `{"account":"001","amount":5,"amount":6}` e, por fim, com
`{"account":"001","amount":5}`.

**Exercício 2 — o campo sensível.** Use a `9005` `LAB.PIN` do módulo 3, com a API no ar com a chave de HMAC do
`banco1`. Deposite `{"account":"001","amount":1,"pin":"123456"}` com a chave `m04-{{s}}-pin`. Reenvie a
mesma chave com `"pin":"999999"`. Depois mande `"pin":"1234567"` com a chave `m04-{{s}}-pin2`. Confira o log:

```sql
SELECT input FROM bks.transactionLog WHERE idempotencyKey = 'm04-a1-pin';
```

**Exercício 3 — as três etapas e a procedure.** No `psql`, crie a procedure do depósito pelo caixa. Em
`Validate`, ela recusa acima de 500 e a conta que não existe:

```sql
CREATE OR REPLACE PROCEDURE wallet.sptDepositTeller(
    pHeader jsonb, pPayload jsonb, pRequest jsonb, INOUT pState jsonb, INOUT pOutput jsonb, INOUT pError jsonb)
LANGUAGE plpgsql AS $$
DECLARE
    vActions jsonb   := pHeader->'actions';
    vTenant  text    := pHeader->>'tenantId';
    vNumber  text    := pPayload->>'account';
    vAmount  numeric := (pPayload->>'amount')::numeric;
    vBalance numeric;
BEGIN
    CALL bks.spxTransactionOpen(pHeader, pRequest, pState, pOutput, pError);
    IF pState->>'outcome' = 'Run' THEN
        BEGIN
            IF vActions ? 'Validate' THEN
                IF vAmount > 500 THEN
                    pError := '{"code":61011,"tag":"AMOUNT.CAP","description":"Acima de 500 pelo caixa.","field":"amount"}';
                ELSIF NOT EXISTS (SELECT 1 FROM wallet.account WHERE tenantId = vTenant AND number = vNumber) THEN
                    pError := '{"code":61002,"tag":"ACCOUNT.NOTFOUND","description":"Conta não encontrada.","field":"account"}';
                END IF;
            END IF;

            IF pError IS NULL AND vActions ? 'Prepare' THEN
                UPDATE wallet.account SET balance = balance + vAmount
                WHERE tenantId = vTenant AND number = vNumber RETURNING balance INTO vBalance;
                IF NOT FOUND THEN
                    pError := '{"code":61002,"tag":"ACCOUNT.NOTFOUND","description":"Conta não encontrada.","field":"account"}';
                END IF;
                pOutput := jsonb_build_object('balance', vBalance);
            END IF;

            IF pError IS NOT NULL THEN
                RAISE EXCEPTION USING ERRCODE = 'BKS01';
            END IF;
        EXCEPTION WHEN SQLSTATE 'BKS01' THEN
            pState := pState || '{"outcome":"Refused"}';
        END;
        CALL bks.spxTransactionClose(pHeader, pRequest, pState, pOutput, pError);
    END IF;
    COMMIT;
END $$;
```

Na sua cópia da API de exemplo, crie `DepositSteps.cs`:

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

/// <summary>[20] O valor precisa ser positivo; o valor 13 simula o serviço de apoio fora do ar.</summary>
public sealed class PositiveAmount : BksValidationStep
{
    /// <inheritdoc />
    public override Task<IReadOnlyList<BksError>> RunAsync(BksStepContext context, CancellationToken ct) => Task.FromResult<IReadOnlyList<BksError>>(
        context.Payload.To<JsonObject>()!["amount"]!.GetValue<decimal>() switch
        {
            <= 0 => [BksError.Business(61010, "AMOUNT.NOTPOSITIVE", "O valor precisa ser positivo.", "amount")],
            13 => [new BksError(59001, "LAB.DOWN", BksErrorKind.Infrastructure, "Serviço fora do ar.")],
            _ => [],
        });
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

No `Program.cs`, acrescente o código `1006` depois do `1003`, o pagamento com cartão, reinicie a API e
registre a versão 1 sem a marca:

```csharp
    .Transaction(1003, static payment => payment
        .Step<UndoNeedsReason>()
        .Step<PaymentLog>())
    .Transaction(1006, static deposit => deposit
        .Step<DefaultAccount>()
        .Step<PositiveAmount>()
        .Step<DepositNotice>()));
```

```sql
CALL bks.spxCatalogRegister(1006, 'WALLET.DEPOSIT.TELLER', 1, 'SinglePhase', 'wallet.sptDepositTeller',
    bks.fcnLayout('account text(20), amount decimal'), bks.fcnLayout('balance decimal'));
```

Deposite `{"amount":10}` por `POST {{api}}/transactions/1006` com a chave `m04-{{s}}-tel0`. Anote o código, a tag e a descrição. Depois publique a
versão 2 com a marca:

```sql
CALL bks.spxCatalogRegister(1006, 'WALLET.DEPOSIT.TELLER', 2, 'SinglePhase', 'wallet.sptDepositTeller',
    bks.fcnLayout('account text(20), amount decimal'), bks.fcnLayout('balance decimal'), pRequiresCode => true);
CALL bks.spxCatalogActivate(1006, 2);
```

**Exercício 4 — o pré-processamento.** Deposite `{"amount":10}` pelo código `1006` com a chave
`m04-{{s}}-tel1`. Reenvie igual. Depois reenvie a mesma chave com `{"account":"001","amount":10}`. Confira
as duas colunas da entrada:

```sql
SELECT input, completedInput FROM bks.transactionLog WHERE idempotencyKey = 'm04-a1-tel1';
```

**Exercício 5 — a validação.** Deposite `{"amount":-5}` com a chave `m04-{{s}}-tel2`. Depois mande a mesma
chave com `{"amount":5,"x":1}`.

**Exercício 6 — a recusa de negócio na procedure.** Deposite `{"amount":600}` com a chave `m04-{{s}}-tel3` e
reenvie igual. Confira o `status` e o `error` da linha.

**Exercício 7 — a falha técnica em código.** Deposite `{"amount":13}` com a chave `m04-{{s}}-tel4` e conte as
linhas do log com essa chave. Depois mande a mesma chave com `{"amount":14}`.

**Exercício 8 — a conta que não existe.** Deposite `{"account":"999","amount":14}` com a chave
`m04-{{s}}-tel5`.

**Exercício 9 — o pós-processamento.** No console da API, procure a linha "Depósito pelo caixa
concluído". Conte quantas vezes ela aparece para os exercícios 4 a 8.

## Gabarito

**Exercício 1.** `400` com três erros: `40105` `INPUT.WRONGTYPE` em `amount`, `40104` `INPUT.TOOLONG` em
`account` e `40103` `INPUT.UNKNOWNFIELD` em `extra`. Com `[1]`, `400` com `40101` `INPUT.NOTJSON`. Com
`amount` repetido, o mesmo `40101`, sem exceção: o JSON com chave repetida não conta como objeto. Com o corpo
certo, `200`: as recusas do layout não gravaram log nem prenderam a chave.

**Exercício 2.** O primeiro volta `200`. O reenvio com outro `pin` volta `409` com `40202` `KEY.CONFLICT`: o
HMAC do valor novo não bate com o gravado. O terceiro volta `400` com `40104` `INPUT.TOOLONG` no campo `pin`.
A coluna `input` tem só `amount` e `account`.

**Exercício 3.** `500` com `40403` `CATALOG.NOTSUPPORTED` e a descrição "A aplicação tem etapa em código, mas a linha
do catálogo não leva a marca requiresCode.". Uma API sem essas etapas, como a de exemplo sem a sua mudança,
recebe a recusa contrária quando a versão 2 fica corrente: "A transação exige etapa em código, que esta aplicação não registrou.".

**Exercício 4.** O primeiro volta `200` e deposita 10 na `001`. O reenvio igual volta `isReplay`
verdadeiro. O reenvio com a conta explícita volta `409` com `40202` `KEY.CONFLICT`: o motor compara a entrada
recebida, `{"amount": 10}`, e não a completada. A consulta mostra `input` sem a conta e `completedInput`
com `"account": "001"`.

**Exercício 5.** O primeiro volta `422` com `61010` `AMOUNT.NOTPOSITIVE`, tipo `Business`, e `source` igual a
`PositiveAmount`, da [20], sem log. O segundo volta `400` com `40103` `INPUT.UNKNOWNFIELD` no campo `x`: o
campo estranho recusa antes da [10]. A chave continua livre.

**Exercício 6.** As duas chamadas voltam `422` com `61011` `AMOUNT.CAP`, no campo `amount`, e `source` igual a
`wallet.sptDepositTeller`. A [20] liberou, e a procedure recusou em `Validate`. A linha tem `status` igual a
`Refused` e o erro inteiro em `error`. O saldo não muda, e o reenvio devolveu a recusa gravada.

**Exercício 7.** `503` com `59001` `LAB.DOWN`, tipo `Infrastructure`, e `source` igual a `PositiveAmount`. A
contagem dá `0`: a [20] recusou antes da `CALL`, e nada foi ao banco. A mesma chave com 14 volta `200`, porque
a chave continuou livre.

**Exercício 8.** `422` com `61002` `ACCOUNT.NOTFOUND` no campo `account` e `source` igual a
`wallet.sptDepositTeller`. A [10] não mexe na conta que veio na entrada, e a procedure recusou a conta `999` em
`Validate`. A recusa fica no log como qualquer recusa de negócio.

**Exercício 9.** Duas vezes: no depósito do exercício 4 e no de 14 do exercício 7. A [50] não roda no
reenvio nem na recusa, e não roda quando a [20] recusou antes da `CALL`.
