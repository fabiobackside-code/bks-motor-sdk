# Módulo 6 — Estorno de uma transação confirmada

**Objetivo:** estornar um depósito e um pagamento confirmado, escrever a procedure de estorno no template, prever
as recusas do estorno e conferir o vínculo entre o estorno e a original no log.

**Duração estimada:** 55 minutos.

| Bloco | Minutos |
|---|---|
| Conceito | 12 |
| Demonstração | 7 |
| Exercícios | 36 |

**Pré-requisito:** módulos 1 a 5. O exercício 5 usa o saque do módulo 2, e o exercício 7, o pagamento do
módulo 5.

## Conceito

**O estorno é outra linha do catálogo.** Ela é de fase única e declara em `pReverses` o código numérico
que estorna:

```sql
CALL bks.spxCatalogRegister(1004, 'WALLET.DEPOSIT.REVERSE', 1, 'SinglePhase', 'wallet.sptDepositReverse',
    bks.fcnLayout('reason text(40) optional'), bks.fcnLayout('balance decimal, reverses integer'),
    pReverses => 1001);
```

**O estorno roda por `ReverseAsync`.** A chamada leva o código de estorno, o número de autorização da
original, a entrada e a chave:

```csharp
var reversed = await session.ReverseAsync(1004, originalAuthorizationCode, BksPayload.Parse("{}"), idempotencyKey, ct);
```

O código de estorno não roda por `ExecuteAsync`, e `ReverseAsync` não roda código comum. Os dois casos voltam
`40402` `CATALOG.MODEMISMATCH`.

**A procedure de estorno segue o template.** Ela tem os seis parâmetros de toda gravação e o corpo de sempre:
`Open`, o efeito num bloco interno, `Close` e `COMMIT`. O cabeçalho traz `reversesAuthorizationCode`. No trecho de
`Prepare`, a `wallet.sptDepositReverse` busca a linha da original em `bks.transactionLog`, lê a conta e o valor em
`input` e devolve o efeito. Se o saldo não cobre, ela recusa com `61003` `BALANCE.INSUFFICIENT` e levanta `BKS01`.
A linha do estorno fica `Refused`, com a recusa.

**`Open` confere a original antes do efeito.** Quando a original não serve, `Open` devolve outro `outcome` sem
gravar nada, a procedure pula direto para o `COMMIT`, e o motor responde pelo `outcome`:

| A original | `outcome` | Resposta |
|---|---|---|
| não existe no tenant, ou é de outro código | `OriginalNotFound` | `40601` `REVERSAL.ORIGINALNOTFOUND`, tipo `System`; `404` na API de exemplo |
| existe, mas não está confirmada: recusada, preparada ou desfeita | `OriginalNotConfirmed` | `40602` `REVERSAL.ORIGINALNOTCONFIRMED`, tipo `System`; `409` |
| já tem estorno em andamento ou concluído | `AlreadyReversed` | `40603` `REVERSAL.ALREADYREVERSED`, tipo `System`; `409` |

**Cada original tem um estorno só.** O log grava `reversesAuthorizationCode` na linha do estorno. O índice
único parcial `uxTransactionLogReversal` cobre só o estorno em `Running` ou `Succeeded`. O segundo estorno
espera o primeiro e recebe a recusa. O estorno recusado por negócio fica `Refused`, fora do índice, e não
conta.

**O estorno é uma gravação como as outras.** Tem chave obrigatória, reenvio pela chave e etapas em código,
se a linha pedir. O reenvio compara também a original: a mesma chave para outra original é `KEY.CONFLICT`.

**O registro confere o texto da procedure.** `bks.spxCatalogRegister` confere a procedure de estorno com
`bks.fcnProcedureDefects`, como faz com toda gravação. A de fase única precisa tratar as ações `Validate` e
`Prepare`, chamar `Open`, `Close` e `COMMIT` nessa ordem e ter o bloco que pega `BKS01`. A que falha recebe
SQLSTATE `42883`, com a lista dos defeitos.

**A preparada confirmada se estorna do mesmo jeito.** Desfazer a confirmada volta
`TWOPHASE.ALREADYCONFIRMED`. O caminho é um código de estorno que declare `pReverses => 1003`.

## Demonstração

Leia a `wallet.sptDepositReverse` de seis parâmetros, no fim de `Sql/900-sample.sql`: a leitura da original no
trecho de `Prepare`, o débito e a recusa por saldo. Rode no `Bks.Engine.Sample.Api.http` a chamada
"Estornar o depósito", trocando o número pelo `authorizationCode` de um depósito seu. Depois leia a linha
do estorno por `GET /transactions?key=` com a chave usada.

## Exercícios

```http
@api = http://localhost:5080
@s = a1
```

Todas as chamadas levam `X-Tenant: banco1`, `X-User: ana`, `X-Channel: caixa` e
`Content-Type: application/json`, salvo quando o exercício diz outro valor. Nas rotas, troque `{n1}`,
`{n2}` e os outros pelos números que você anotar. O número de uma transação dos módulos anteriores sai pela
chave:

```sql
SELECT idempotencyKey, authorizationCode, status FROM bks.transactionLog
 WHERE idempotencyKey IN ('m01-a1-dep', 'm03-a1-alto', 'm05-a1-p1', 'm05-a1-p2');
```

**Exercício 1 — estornar.** Deposite 100 na `002` com a chave `m06-{{s}}-dep1` e anote o número em `{n1}`.
Mande `POST {{api}}/reversals/1004/{n1}` com a chave `m06-{{s}}-rev1` e
`{"reason":"pedido do cliente"}`. Anote o `output` e confira o vínculo:

```sql
SELECT authorizationCode, transactionCode, transactionTag, reversesAuthorizationCode FROM bks.transactionLog
 WHERE idempotencyKey IN ('m06-a1-dep1', 'm06-a1-rev1');
```

**Exercício 2 — de novo.** Reenvie o estorno do exercício 1, igual. Depois estorne `{n1}` com a chave
`m06-{{s}}-rev2`. Por fim, use a chave `m06-{{s}}-rev1` para estornar outro depósito seu que ainda
não tenha estorno, como o do módulo 1.

**Exercício 3 — a original que não está confirmada.** Estorne o depósito recusado do módulo 3, de chave
`m03-a1-alto`, com a chave `m06-{{s}}-rev3`.

**Exercício 4 — a original errada.** Tente três estornos pelo código `1004`, cada um com uma chave
nova:

- do pagamento confirmado do módulo 5, a chave `m05-a1-p1`;
- do próprio estorno do exercício 1;
- de `{n1}`, com `X-Tenant: banco2`.

**Exercício 5 — o estorno recusado não conta.** Deposite 100 na `002` com a chave `m06-{{s}}-dep2` e anote
`{n2}`. Consulte o saldo da `002` e saque o que passar de 50, pelo `1005` `WALLET.WITHDRAW` do módulo 2. Estorne
`{n2}` com a chave `m06-{{s}}-rev5`. Depois deposite 200 na `002` com a chave `m06-{{s}}-dep3` e estorne
`{n2}` de novo, com a chave `m06-{{s}}-rev6`.

**Exercício 6 — os caminhos trocados.** Mande `POST {{api}}/transactions/1004` com a
chave `m06-{{s}}-x1` e `{}`. Depois mande `POST {{api}}/reversals/1001/{n1}` com a chave
`m06-{{s}}-x2` e `{"account":"001","amount":1}`. Por fim, estorne `{n2}` sem `Idempotency-Key`.

**Exercício 7 — estornar o pagamento.** Escreva o estorno do pagamento com cartão no template. Ele credita na
conta da original o valor que a confirmação debitou:

```sql
CREATE OR REPLACE PROCEDURE wallet.sptCardPaymentReverse(
    pHeader jsonb, pPayload jsonb, pRequest jsonb, INOUT pState jsonb, INOUT pOutput jsonb, INOUT pError jsonb)
LANGUAGE plpgsql AS $$
DECLARE
    vActions  jsonb  := pHeader->'actions';
    vTenant   text   := pHeader->>'tenantId';
    vReverses bigint := (pHeader->>'reversesAuthorizationCode')::bigint;
    vOriginal bks.transactionLog;
    vBalance  numeric;
BEGIN
    CALL bks.spxTransactionOpen(pHeader, pRequest, pState, pOutput, pError);
    IF pState->>'outcome' = 'Run' THEN
        BEGIN
            IF vActions ? 'Validate' THEN
                NULL;
            END IF;

            IF pError IS NULL AND vActions ? 'Prepare' THEN
                SELECT * INTO vOriginal FROM bks.transactionLog AS l WHERE l.tenantId = vTenant AND l.authorizationCode = vReverses;
                UPDATE wallet.account SET balance = balance + (vOriginal.input->>'amount')::numeric
                WHERE tenantId = vTenant AND number = vOriginal.input->>'account'
                RETURNING balance INTO vBalance;
                pOutput := jsonb_build_object('balance', vBalance, 'reverses', vOriginal.authorizationCode);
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

Antes de registrar, confira o texto e registre:

```sql
SELECT bks.fcnProcedureDefects('wallet.sptCardPaymentReverse', 'SinglePhase');

CALL bks.spxCatalogRegister(1007, 'CARD.PAYMENT.REVERSE', 1, 'SinglePhase', 'wallet.sptCardPaymentReverse',
    bks.fcnLayout('reason text(40) optional'), bks.fcnLayout('balance decimal, reverses integer'), pReverses => 1003);
```

Estorne por `POST {{api}}/reversals/1007/{n}` o pagamento confirmado do módulo 5, de chave `m05-a1-p1`, com a chave
`m06-{{s}}-card1`. Depois estorne o pagamento desfeito, de chave `m05-a1-p2`, com a chave
`m06-{{s}}-card2`. Por fim, crie uma cópia da procedure sem a linha do `Close`, com o nome
`wallet.sptCardPaymentReverseLab`, e passe-a por `bks.fcnProcedureDefects` com o modo `SinglePhase`.

## Gabarito

**Exercício 1.** `200` com `output` igual a `{"balance": ..., "reverses": n1}`: o saldo da `002` voltou ao de
antes do depósito. A linha do estorno tem `transactionCode` igual a `1004`, `transactionTag` igual a
`WALLET.DEPOSIT.REVERSE` e `reversesAuthorizationCode` igual a `{n1}`; a do depósito tem `1001`,
`WALLET.DEPOSIT` e nulo.

**Exercício 2.** O reenvio igual volta `200` com `isReplay` verdadeiro e o mesmo número. A chave nova volta
`409` com `40603` `REVERSAL.ALREADYREVERSED`. A chave `rev1` para outra original volta `409` com `40202` `KEY.CONFLICT`:
o reenvio compara a original junto com o código, o usuário e a entrada.

**Exercício 3.** `409` com `40602` `REVERSAL.ORIGINALNOTCONFIRMED`. A original existe, mas está `Refused`.

**Exercício 4.** Os três voltam `404` com `40601` `REVERSAL.ORIGINALNOTFOUND`. O pagamento é de outro código, o
estorno também é de outro código, e o tenant `banco2` não enxerga a linha do `banco1`.

**Exercício 5.** O primeiro estorno volta `422` com `61003` `BALANCE.INSUFFICIENT` e `source` igual a
`wallet.sptDepositReverse`: a `002` tinha menos do que os 100 do depósito. A linha dele fica `Refused`, com
`reversesAuthorizationCode` igual a `{n2}`. Depois do depósito de 200, o segundo estorno volta `200`. A recusa de
negócio ficou fora do índice único, então não contou como o estorno da original.

**Exercício 6.** Os dois primeiros voltam `500` com `40402` `CATALOG.MODEMISMATCH`, tipo `System`. O terceiro
volta `400` com `40201` `KEY.REQUIRED`.

**Exercício 7.** `bks.fcnProcedureDefects` volta `{}`, e o registro passa. O estorno do pagamento confirmado volta
`200`, com `reverses` igual ao número dele, e o saldo da `001` sobe 40. O do pagamento desfeito volta `409` com
`40602` `REVERSAL.ORIGINALNOTCONFIRMED`: `Open` recusou antes do efeito, porque a desfeita não está confirmada. A
cópia sem `Close` volta `{"não chama Open, Close e COMMIT nesta ordem"}`, e o registro dela seria recusado com
`42883`.
