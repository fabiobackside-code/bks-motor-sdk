# Módulo 3 — Idempotência: o reenvio pela chave

**Objetivo:** prever a resposta de um reenvio pela mesma `Idempotency-Key`, no sucesso, na recusa e no
conflito, ver que a falha técnica libera a chave e conferir o campo sensível no reenvio pelo HMAC (Hash-based Message
Authentication Code).

**Duração estimada:** 60 minutos.

| Bloco | Minutos |
|---|---|
| Conceito | 16 |
| Demonstração | 8 |
| Exercícios | 36 |

**Pré-requisito:** módulos 1 e 2.

## Conceito

**Toda gravação tem chave.** `ExecuteAsync`, `PrepareAsync` e `ReverseAsync` recebem a chave de
idempotência, e a chave vazia volta `40201` `KEY.REQUIRED` antes de qualquer ida ao banco. A chave tem até 200
caracteres; acima disso, volta `40203` `KEY.TOOLONG`, também antes do banco. A decisão das duas fases usa a
chave da preparação. `ValidateAsync` e a consulta não têm chave nem log.

**A chave e o log moram na mesma linha.** A primeira coisa que a procedure faz é chamar
`bks.spxTransactionOpen`. Na gravação nova, ele insere a linha de `bks.transactionLog` em `Running` antes do
efeito, e devolve `outcome` igual a `Run`. O índice único `uxTransactionLogKey`, sobre tenant, canal e chave,
decide quem chegou primeiro.

| Situação | Resposta |
|---|---|
| chave nova | a transação roda |
| a mesma chave, concluída com sucesso | a primeira saída, o mesmo `authorizationCode` e `isReplay` verdadeiro |
| a mesma chave, recusada por negócio | o mesmo erro, sem rodar a procedure de novo |
| a mesma chave com outro código, outro usuário ou outra entrada | `40202` `KEY.CONFLICT`, tipo `System` |
| a mesma chave em outro fluxo, como `PrepareAsync` e depois `ExecuteAsync` com a mesma entrada | `40202` `KEY.CONFLICT`, tipo `System` |
| a mesma chave com outro valor no campo sensível | `40202` `KEY.CONFLICT`, tipo `System` |
| a mesma chave ainda em andamento | a segunda chamada espera no índice até a primeira comitar e recebe a resposta dela |

Quando a chave já existe, `Open` não roda o efeito: devolve `outcome` igual a `Replay`, com a resposta
gravada, ou `Conflict`. A procedure pula o bloco e só comita.

**O reenvio compara a entrada recebida e a fase.** A entrada vai ao log como chegou, depois de tirar o campo
sensível, e o banco compara os dois JSON. `100` e `100.0` são o mesmo número. A fase entra na comparação: a
chave pertence ao fluxo que a usou. O reenvio não compara o resto do contexto, porque o trace e o momento mudam
a cada chamada.

**O campo sensível se confere pelo HMAC.** O valor do campo marcado `sensitive` nunca vai ao log. Para o
reenvio com outro PIN (Personal Identification Number) não passar como reenvio, o motor guarda o HMAC SHA-256 dos campos sensíveis da entrada recebida, em ordem de nome, na coluna `sensitiveDigest`. No
reenvio, ele compara o HMAC além de código, usuário e entrada: o mesmo valor devolve a primeira resposta, e
outro valor dá `KEY.CONFLICT`. A chave do HMAC é do tenant, e o diretório de tenants a entrega em
`BksTenant.SensitiveKey`; tenants diferentes dão HMAC diferentes para o mesmo valor. O tenant é criado com
inicializador de objeto:

```csharp
return BksResult<BksTenant>.Success(new BksTenant
{
    TenantId = tenantId, ConnectionString = new BksSecret(connection), SensitiveKey = new BksSecret(hmacKey),
});
```

Sem a chave, a gravação de transação com campo sensível é `40406` `CATALOG.SENSITIVEKEYMISSING`, antes da
`CALL`. A
transação sem campo sensível não exige a chave. Na API de exemplo, a chave vem da configuração
`SensitiveKeys:{tenant}`, que o `appsettings.json` não traz.

**A chave é do canal e do tenant.** A mesma chave em outro canal ou em outro tenant é outra chave. Dentro do
canal, ela pertence a um código e a um usuário: quem reenvia com outro usuário recebe `KEY.CONFLICT`. Gere
a chave do lado do cliente, uma por operação, como um GUID (identificador global único).

**A falha técnica desfaz tudo, inclusive a chave.** O erro de SQL que escapa do bloco interno, a espera por
linha travada além do tempo limite e a procedure fora do template desfazem a `CALL` inteira. O `Open` também é
desfeito, então nenhuma linha fica no log. O reenvio com a mesma chave roda como chamada nova, com qualquer
entrada. Só o erro de tipo `Business` é recusa gravada.

**`50103` `DATABASE.OUTCOMEUNKNOWN` é a dúvida que pede reenvio.** Ele vem quando a conexão cai depois do envio
da `CALL`, quando a resposta se perde depois do `COMMIT` e quando o tempo do comando se esgota. Nos três casos
a procedure pode ter terminado e comitado. O cancelamento pelo `CancellationToken` de quem chama sai como
`OperationCanceledException`, e depois do envio deixa a mesma dúvida.

A resposta é reenviar com a **mesma chave**. Se a primeira chamada comitou, volta a resposta dela, com
`isReplay`. Se ela ainda está rodando, o reenvio espera no índice e devolve a mesma resposta. Se nada foi
gravado, a transação roda. Reenviar com chave nova grava a transação duas vezes.

**O número de autorização tem lacunas.** Ele sai de uma sequence. O reenvio que bate na chave existente e a
transação desfeita por falha técnica consomem um número sem gravar linha.

## Demonstração

Rode no `Bks.Engine.Sample.Api.http` as duas primeiras chamadas: "Depósito em fase única" e "O mesmo
depósito de novo". A segunda devolve o mesmo `authorizationCode`, com `isReplay` verdadeiro, e o saldo
sobe uma vez só.

Mostre `bks.spxTransactionOpen` em `app/sql/postgresql/210-spxTransaction.sql`. Leia o
`INSERT ... ON CONFLICT DO NOTHING`, a leitura da linha existente e a comparação que decide entre `Replay` e
`Conflict`: código, usuário, entrada, fase, original do estorno e resumo do campo sensível.

## Exercícios

```http
@api = http://localhost:5080
@s = a1
```

Todas as chamadas levam `X-Tenant: banco1`, `X-User: ana`, `X-Channel: caixa` e
`Content-Type: application/json`, salvo quando o exercício diz outro valor.

Os exercícios 6 e 7 usam uma procedure de laboratório, no template. Depois de somar o valor, ela falha
quando o valor é 13 e espera 3 segundos quando o valor é 7. A falha é um `RAISE EXCEPTION` comum, que o bloco
interno não pega, porque ele só pega `BKS01`. Crie e registre no `psql`:

```sql
CREATE OR REPLACE PROCEDURE wallet.sptDepositLab(
    pHeader jsonb, pPayload jsonb, pRequest jsonb, INOUT pState jsonb, INOUT pOutput jsonb, INOUT pError jsonb)
LANGUAGE plpgsql AS $$
DECLARE
    vAmount  numeric := (pPayload->>'amount')::numeric;
    vBalance numeric;
BEGIN
    CALL bks.spxTransactionOpen(pHeader, pRequest, pState, pOutput, pError);
    IF pState->>'outcome' = 'Run' THEN
        BEGIN
            IF pHeader->'actions' ? 'Validate' THEN
                NULL;
            END IF;
            IF pHeader->'actions' ? 'Prepare' THEN
                UPDATE wallet.account SET balance = balance + vAmount
                WHERE tenantId = pHeader->>'tenantId' AND number = pPayload->>'account'
                RETURNING balance INTO vBalance;
                IF vAmount = 13 THEN
                    RAISE EXCEPTION 'falha simulada';
                END IF;
                IF vAmount = 7 THEN
                    PERFORM pg_sleep(3);
                END IF;
                pOutput := jsonb_build_object('balance', vBalance);
            END IF;
        EXCEPTION WHEN SQLSTATE 'BKS01' THEN
            pState := pState || '{"outcome":"Refused"}';
        END;
        CALL bks.spxTransactionClose(pHeader, pRequest, pState, pOutput, pError);
    END IF;
    COMMIT;
END $$;

CALL bks.spxCatalogRegister(9004, 'LAB.DEPOSIT', 1, 'SinglePhase', 'wallet.sptDepositLab',
    bks.fcnLayout('account text(20), amount decimal'), bks.fcnLayout('balance decimal'));
```

**Exercício 1 — o mesmo depósito duas vezes.** Deposite `{"account":"001","amount":100}` em
`POST {{api}}/transactions/1001` duas vezes com a chave `m03-{{s}}-dep`. Na segunda, escreva o valor como `100.0`. Compare os dois `authorizationCode` e os
dois `isReplay`, e conte as linhas:

```sql
SELECT count(*) FROM bks.transactionLog WHERE idempotencyKey = 'm03-a1-dep';
```

**Exercício 2 — outro corpo, outro usuário.** Reenvie a chave `m03-{{s}}-dep` com o valor 200. Depois
reenvie com o valor 100 e `X-User: bia`. Anote os dois resultados e o saldo da `001`.

**Exercício 3 — a mesma chave em outro canal e em outro tenant.** Reenvie o depósito de 100 com a chave
`m03-{{s}}-dep` e `X-Channel: web`. Depois reenvie com `X-Channel: caixa` e `X-Tenant: banco2`. Anote os
dois `authorizationCode`.

**Exercício 4 — o reenvio da recusa.** Deposite 20000 com a chave `m03-{{s}}-alto`. Reenvie a mesma
chave, com o mesmo corpo. Anote os dois resultados e o estado da linha:

```sql
SELECT status, error ->> 'code' AS code FROM bks.transactionLog WHERE idempotencyKey = 'm03-a1-alto';
```

**Exercício 5 — sem chave e com chave longa demais.** Deposite 10 sem o cabeçalho `Idempotency-Key`. Depois
deposite 10 com uma chave de 201 caracteres, como a letra `k` repetida 201 vezes. Anote o status e o código
das duas.

**Exercício 6 — a falha técnica libera a chave.** Deposite 13 pelo código `9004`, conta `002`, com a chave
`m03-{{s}}-falha`. Anote o resultado, o saldo da `002` e a contagem de linhas da chave. Depois mande a
mesma chave com o valor 5.

**Exercício 7 — duas chamadas ao mesmo tempo.** Em dois terminais, mande quase juntas duas chamadas
iguais pelo código `9004`, com `{"account":"002","amount":7}` e a chave `m03-{{s}}-junto`. Com `curl`:

```bash
curl -s -X POST localhost:5080/transactions/9004 -H "X-Tenant: banco1" -H "X-User: ana" \
  -H "X-Channel: caixa" -H "Content-Type: application/json" -H "Idempotency-Key: m03-a1-junto" \
  -d '{"account":"002","amount":7}'
```

Enquanto a primeira espera, rode no `psql`:

```sql
SELECT pid, wait_event_type, wait_event, left(query, 50) FROM pg_stat_activity
 WHERE datname = 'bks' AND state <> 'idle' AND pid <> pg_backend_pid();
```

Anote os dois `isReplay` e quanto o saldo da `002` subiu.

**Exercício 8 — as lacunas.** Liste os números de autorização gravados até aqui:

```sql
SELECT authorizationCode, idempotencyKey, status FROM bks.transactionLog ORDER BY authorizationCode;
```

Explique por que a sequência pula números.

**Exercício 9 — o campo sensível no reenvio.** Registre uma transação com senha, que usa a procedure do
depósito:

```sql
CALL bks.spxCatalogRegister(9005, 'LAB.PIN', 1, 'SinglePhase', 'wallet.sptDeposit',
    bks.fcnLayout('account text(20), amount decimal, pin text(6) sensitive'), bks.fcnLayout('balance decimal'));
```

Deposite `{"account":"001","amount":1,"pin":"123456"}` pelo código `9005` com a chave `m03-{{s}}-pin` e anote o
resultado. Pare a API e suba de novo com uma chave de HMAC para o `banco1`, só de laboratório:

```bash
dotnet run --launch-profile Bks.Engine.Sample.Api -- --SensitiveKeys:banco1=chave-do-laboratorio
```

Repita o depósito, igual. Reenvie igual. Reenvie a mesma chave com `"pin":"999999"`. Por fim, mande o
primeiro corpo com `X-Tenant: banco2`. Confira o log:

```sql
SELECT input, sensitiveDigest FROM bks.transactionLog WHERE idempotencyKey = 'm03-a1-pin';
```

## Gabarito

**Exercício 1.** Os dois `200` trazem o mesmo `authorizationCode`. O primeiro tem `isReplay` falso e o
segundo, verdadeiro. A contagem dá `1`: `100` e `100.0` são a mesma entrada, e a procedure não rodou de
novo.

**Exercício 2.** As duas chamadas voltam `409` com `40202` `KEY.CONFLICT`. A chave já pertence a outro pedido: o
valor mudou na primeira, e o usuário mudou na segunda. O saldo da `001` subiu só 100 neste módulo.

**Exercício 3.** As duas voltam `200` com `authorizationCode` novo e `isReplay` falso. A chave é única por
tenant e canal, e as duas combinações são novas: cada uma é outra transação e outro depósito.

**Exercício 4.** As duas chamadas voltam `422` com `61001` `AMOUNT.LIMIT`. A linha tem `status` igual a
`Refused` e `code` igual a `61001`. O reenvio devolveu o erro gravado, sem chamar a procedure.

**Exercício 5.** Sem chave, `400` com `40201` `KEY.REQUIRED`, tipo `System`. Com 201 caracteres, `400` com
`40203` `KEY.TOOLONG`, também `System`. Nos dois casos, nada vai ao banco. Com 200 caracteres, o depósito passa.

**Exercício 6.** `500` com `40408` `PROCEDURE.FAILURE`, tipo `System`, e `SQLSTATE P0001` na descrição, o
código do `RAISE EXCEPTION`. A `source` traz `wallet.sptDepositLab: SQLSTATE P0001`, sem o texto do `RAISE`. O saldo da
`002` não muda e a contagem dá `0`: a exceção saiu da procedure e desfez a `CALL` inteira, com o `UPDATE` e a
linha que `Open` inseriu. A mesma chave com o valor 5 volta `200` e um número novo, sem `KEY.CONFLICT`: a
falha desfez a chave junto com o resto.

**Exercício 7.** A consulta mostra a primeira chamada parada em `PgSleep` e a segunda em `Lock`
`transactionid`, as duas dentro da `CALL`. As duas respostas trazem o mesmo `authorizationCode`; uma tem
`isReplay` falso e a outra, verdadeiro. O saldo sobe 7 uma vez só. O `INSERT` da segunda no `Open` esperou no
índice único até a primeira comitar, e então leu a linha que ela gravou.

**Exercício 8.** Faltam números entre os gravados. Cada reenvio dos exercícios 1, 2, 4 e 7 e a falha do
exercício 6 tiraram um número da sequence sem deixar linha. A procedure que saiu antes do `Close` e a saída em
lista do módulo 2 fizeram o mesmo. O número identifica a transação; não serve para contar transações.

**Exercício 9.** Sem a chave de HMAC, `500` com `40406` `CATALOG.SENSITIVEKEYMISSING`: a recusa vem antes da
`CALL`, e nada fica no log. Com a chave, o depósito volta `200` com `isReplay` falso, e o reenvio
igual volta o mesmo número com `isReplay` verdadeiro. Com outro `pin`, `409` com `40202` `KEY.CONFLICT`: o
HMAC do valor novo não bate com o gravado. O `banco2` volta `500` com `40406`, porque só o `banco1` ganhou
chave. A coluna `input` tem só `amount` e `account`, e `sensitiveDigest` traz o HMAC em 64 dígitos
hexadecimais, sem o PIN. Na aplicação real, a chave vem do cofre pelo diretório de tenants, nunca da linha de
comando.
