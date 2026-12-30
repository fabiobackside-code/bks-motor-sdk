# Módulo 2 — A transação nasce no catálogo

**Objetivo:** escrever uma procedure no template de seis parâmetros, registrá-la no catálogo com o layout,
publicar uma versão nova e ver o que o banco recusa quando a procedure sai do template.

**Duração estimada:** 60 minutos.

| Bloco | Minutos |
|---|---|
| Conceito | 15 |
| Demonstração | 10 |
| Exercícios | 35 |

**Pré-requisito:** módulo 1, com o banco e a API no ar.

## Conceito

**Uma transação é uma linha do catálogo.** `bks.spxCatalogRegister` grava a linha:

```sql
CALL bks.spxCatalogRegister(1001, 'WALLET.DEPOSIT', 1, 'SinglePhase', 'wallet.sptDeposit',
    bks.fcnLayout('account text(20), amount decimal'),
    bks.fcnLayout('balance decimal'));
```

| Parâmetro | O que diz |
|---|---|
| `pCode`, `pVersion` | o código, um inteiro maior que zero, e a versão; os dois juntos são a chave da linha |
| `pTag` | a tag, obrigatória, só para leitura humana: sem formato, sem unicidade, e não localiza a linha |
| `pMode` | `SinglePhase`, `TwoPhase` ou `Query` |
| `pProcedure` | a procedure, com o esquema; obrigatória |
| `pInputLayout`, `pOutputLayout` | o layout da entrada e da saída, em JSON Schema |
| `pContract` | o contrato da procedure; o único valor aceito é `BKS`, que já é o padrão |
| `pRequiresCode` | a transação tem etapa em código; o padrão é falso |
| `pTimeoutSeconds` | o tempo limite da transação no banco, que vira o `lock_timeout`; o padrão é 30 |
| `pReverses` | o código numérico que esta linha estorna, assunto do módulo 6 |

**O registro confere a procedure antes de gravar a linha.** Sem procedure, ou com `pContract` diferente de
`BKS`, a linha é recusada com o SQLSTATE `22023`. A gravação cuja procedure não segue o template é recusada
com `42883` e a lista dos defeitos. A consulta precisa da assinatura `(pHeader, pPayload, INOUT pOutput, INOUT
pError)`, também sob pena de `42883`.

**O layout é um atalho para JSON Schema.** `bks.fcnLayout` lê uma lista de campos separados por vírgula. Cada
campo tem nome, tipo e, se quiser, tamanho e marcas:

| Parte | Valores |
|---|---|
| tipo | `text`, `decimal`, `integer`, `boolean`, `date`, `timestamp`, `uuid` |
| tamanho | só em `text`, como `text(20)` |
| `optional` | o campo pode faltar ou vir nulo |
| `sensitive` | o campo não vai ao log, assunto dos módulos 3 e 4 |

O layout gerado não aceita campo que não declarou. O motor confere a entrada pelo layout antes da `CALL`. O
layout de saída não recusa a saída: `bks.spxTransactionClose` o usa para tirar o campo sensível antes de gravar.

**A procedure de gravação tem seis parâmetros em JSON.**

```sql
CREATE PROCEDURE wallet.sptDeposit(
    pHeader jsonb, pPayload jsonb, pRequest jsonb, INOUT pState jsonb, INOUT pOutput jsonb, INOUT pError jsonb)
```

| Parâmetro | O que traz |
|---|---|
| `pHeader` | o contexto da transação: tenant, usuário, canal, fase, `actions`, `fromStatus`, `toStatus`, código em `transactionCode`, tag em `transactionTag`, chave e o espaço do cliente em `custom` |
| `pPayload` | a entrada, já conferida pelo layout |
| `pRequest` | o que o log grava: a entrada sem o campo sensível, a completada e o resumo do campo sensível |
| `pState` | o estado que `Open` abre e `Close` fecha; traz o `outcome` e o número de autorização |
| `pOutput` | a saída, um objeto JSON |
| `pError` | a recusa de negócio: `code` de 61000 a 69999, `tag`, `description` e, se for de um campo, `field` |

**O corpo segue sempre a mesma ordem.** A procedure chama `bks.spxTransactionOpen`, faz o efeito num bloco
interno só quando `pState->>'outcome'` é `Run`, chama `bks.spxTransactionClose` e roda o `COMMIT`. O `COMMIT`
fica fora do `IF`: no reenvio, `Open` já devolve a resposta gravada, e a procedure só comita.

```sql
CALL bks.spxTransactionOpen(pHeader, pRequest, pState, pOutput, pError);
IF pState->>'outcome' = 'Run' THEN
    BEGIN
        -- Validate confere; Prepare faz o efeito
        IF pError IS NOT NULL THEN
            RAISE EXCEPTION USING ERRCODE = 'BKS01';
        END IF;
    EXCEPTION WHEN SQLSTATE 'BKS01' THEN
        pState := pState || '{"outcome":"Refused"}';
    END;
    CALL bks.spxTransactionClose(pHeader, pRequest, pState, pOutput, pError);
END IF;
COMMIT;
```

O cabeçalho diz quais ações rodam em `pHeader->'actions'`. Na fase única, `ExecuteAsync` manda `Validate`,
`Prepare` e `Confirm`, e `ValidateAsync` manda só `Validate`. A procedure de fase única trata `Validate` e
`Prepare`; a de duas fases trata também `Confirm` e `Undo`, assunto do módulo 5.

**A recusa de negócio desfaz o efeito e fica no log.** A procedure preenche `pError` e levanta `BKS01` dentro
do bloco. O PostgreSQL desfaz o efeito até o início do bloco, `Close` grava a recusa no log como `Refused`, e
o `COMMIT` confirma a linha do log. O erro volta com tipo `Business` e com o nome da procedure em `source`.

```sql
pError := '{"code": 61001, "tag": "AMOUNT.LIMIT", "description": "Valor acima do limite do depósito."}';
```

**A recusa fora do contrato desfaz tudo.** O `pError` sem `code`, sem `tag` ou sem `description`, ou com o
código fora de 61000 a 69999, faz `Close` levantar `BKS07`. O `pError` preenchido sem passar pelo bloco que
levanta `BKS01` dá `BKS08`. Os dois chegam como `40407` `CATALOG.REFUSALINVALID`, tipo `System`, e a transação
inteira é desfeita, inclusive o log e a chave.

**O que o banco recusa quando a procedure sai do template:**

| Erro na procedure | SQLSTATE | Erro do motor |
|---|---|---|
| `Close` sem `Open` aberto para execução, ou ações que não combinam com a fase | `BKS09` | `40408` `PROCEDURE.FAILURE` |
| saída que não é objeto JSON | `BKS10` | `40410` `CATALOG.OUTPUTINVALID` |
| `RETURN` antes do `Close` | `25000`, do gatilho | `40408` `PROCEDURE.FAILURE` |
| gravar durante `Validate` | `25006`, do banco em somente leitura | `40408` `PROCEDURE.FAILURE` |
| a procedure volta sem o estado que `Close` grava | nenhum | `40413` `PROCEDURE.STATEMISSING` |

O `25000` vem dos gatilhos adiados `tgTransactionLogGuard` e `tgTransactionDecisionGuard`. Eles recusam o
commit com o log ainda em `Running` ou com a marca de decisão presente. Em todos os casos da tabela, nada fica
gravado e a chave fica livre.

**A conferência do template é pelo texto.** `bks.fcnProcedureDefects(procedure, modo)` devolve os defeitos de
uma procedure, vazia quando ela serve. Ela procura a assinatura de seis parâmetros, `SECURITY DEFINER` ou `SET`,
a ordem `Open`, `Close` e `COMMIT`, o bloco com `BKS01` e as ações do modo. Um `CREATE OR REPLACE` depois do
registro não passa pela conferência. Por isso o pipeline de cada banco roda `bks.fcnCatalogDefects()`, que
precisa voltar vazia.

**A versão 1 entra corrente; as seguintes esperam a ativação.** `bks.spxCatalogActivate` torna uma versão
corrente, e voltar atrás é a mesma chamada com a versão antiga. Versão publicada não muda: registrar de
novo com a mesma definição não faz nada, e com outra definição falha com "suba a versão".

O motor guarda a linha em memória. Quando o layout da memória recusa a entrada, o motor relê o catálogo e
confere de novo, uma vez. Quando `Open` vê que a versão da chamada não é mais a corrente e a chave é nova,
devolve `Stale` sem gravar nada, e o motor relê o catálogo e chama de novo, uma vez.

**Com o catálogo em memória, uma gravação é uma ida ao banco: a `CALL`.** A procedure é chamada sozinha,
fora de qualquer `BEGIN`. Chamada dentro de um bloco de transação, o `COMMIT` dela falharia com `2D000`.

**Os erros do banco têm duas leituras.** Fora da `CALL`, o SQLSTATE das classes 08, 53, 57 e 58 é
`Infrastructure`, e o `57014` é `50102` `DATABASE.TIMEOUT`. Dentro da `CALL`, a espera por linha travada além
do tempo limite sai como `55P03`, que é `50102`. A queda, o cancelamento ou o tempo esgotado depois do envio
são `50103` `DATABASE.OUTCOMEUNKNOWN`, assunto do módulo 3.

O resto é `40408` `PROCEDURE.FAILURE` quando veio da procedure, e `40409` `DATABASE.ERROR` nos comandos do
próprio motor. A descrição traz só o SQLSTATE. A `source` traz o nome da procedure, o SQLSTATE e a tabela, a
coluna e a restrição, quando há. O texto da mensagem, o `DETAIL` e o `HINT` não saem, porque podem levar valor
de campo.

## Demonstração

Abra `Sql/900-sample.sql` e leia a `wallet.sptDeposit` de seis parâmetros. O arquivo cria antes uma versão de
quatro parâmetros com o mesmo nome; ela não entra neste curso. Mostre o `Open`, o bloco interno e o `Close`.
Em `Validate`, ela recusa o valor menor ou igual a zero com `61006` `AMOUNT.INVALID` no campo `amount`, o valor
acima de 10000 com `61001` `AMOUNT.LIMIT` e a conta que não existe com `61002` `ACCOUNT.NOTFOUND` no campo
`account`. Em `Prepare`, soma o valor e devolve o saldo em `pOutput`. Mostre as quatro chamadas a
`bks.spxCatalogRegister` no fim do arquivo.

No `psql`, mostre o JSON Schema que o atalho gera e confira o catálogo inteiro:

```sql
SELECT bks.fcnLayout('account text(20), amount decimal, note text(40) optional');
SELECT code, version, procedureName, defects FROM bks.fcnCatalogDefects();
```

## Exercícios

```http
@api = http://localhost:5080
@s = a1
```

Todas as chamadas levam `X-Tenant: banco1`, `X-User: ana`, `X-Channel: caixa` e
`Content-Type: application/json`, salvo quando o exercício diz outro valor.

**Exercício 1 — o saque.** No `psql`, crie a procedure e registre o código:

```sql
CREATE OR REPLACE PROCEDURE wallet.sptWithdraw(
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
            IF vActions ? 'Validate' AND NOT EXISTS (
                SELECT 1 FROM wallet.account WHERE tenantId = vTenant AND number = vNumber AND balance - blocked >= vAmount) THEN
                pError := '{"code":61003,"tag":"BALANCE.INSUFFICIENT","description":"Saldo insuficiente.","field":"amount"}';
            END IF;

            IF pError IS NULL AND vActions ? 'Prepare' THEN
                UPDATE wallet.account SET balance = balance - vAmount
                WHERE tenantId = vTenant AND number = vNumber AND balance - blocked >= vAmount
                RETURNING balance INTO vBalance;
                IF NOT FOUND THEN
                    pError := '{"code":61003,"tag":"BALANCE.INSUFFICIENT","description":"Saldo insuficiente.","field":"amount"}';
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

CALL bks.spxCatalogRegister(1005, 'WALLET.WITHDRAW', 1, 'SinglePhase', 'wallet.sptWithdraw',
    bks.fcnLayout('account text(20), amount decimal'), bks.fcnLayout('balance decimal'));
```

O `Prepare` repete a conferência do saldo no `UPDATE`, com a linha travada: entre uma validação separada e a
execução, o saldo pode mudar. Saque 30 da conta `002` por `POST {{api}}/transactions/1005` com a chave
`m02-{{s}}-saque`. Anote o saldo devolvido.

**Exercício 2 — a recusa fica no log.** Saque 3000 da conta `002` com a chave `m02-{{s}}-muito`. Anote o
status HTTP, o código, a tag e a `source`. Depois rode:

```sql
SELECT status, error FROM bks.transactionLog WHERE idempotencyKey = 'm02-a1-muito';
SELECT balance FROM wallet.account WHERE tenantId = 'banco1' AND number = '002';
```

**Exercício 3 — o cabeçalho e o estado.** Crie uma procedure que devolve o próprio `pHeader` e o `pState` que
`Open` abriu, e registre o código:

```sql
CREATE OR REPLACE PROCEDURE wallet.sptHeaderEcho(
    pHeader jsonb, pPayload jsonb, pRequest jsonb, INOUT pState jsonb, INOUT pOutput jsonb, INOUT pError jsonb)
LANGUAGE plpgsql AS $$
BEGIN
    CALL bks.spxTransactionOpen(pHeader, pRequest, pState, pOutput, pError);
    IF pState->>'outcome' = 'Run' THEN
        BEGIN
            IF pHeader->'actions' ? 'Validate' THEN
                NULL;
            END IF;
            IF pHeader->'actions' ? 'Prepare' THEN
                pOutput := jsonb_build_object('header', pHeader, 'state', pState);
            END IF;
        EXCEPTION WHEN SQLSTATE 'BKS01' THEN
            pState := pState || '{"outcome":"Refused"}';
        END;
        CALL bks.spxTransactionClose(pHeader, pRequest, pState, pOutput, pError);
    END IF;
    COMMIT;
END $$;

CALL bks.spxCatalogRegister(9001, 'LAB.HEADER', 1, 'SinglePhase', 'wallet.sptHeaderEcho',
    bks.fcnLayout('note text(40) optional'), bks.fcnLayout('header text, state text'));
```

Mande `POST {{api}}/transactions/9001` com a chave `m02-{{s}}-cab`, o corpo `{}` e mais estes
cabeçalhos: `X-Agency: 12`, `X-Approver: sup`, `X-Device: pos-7` e `X-Reference-Date: 2026-12-28`. No
`header`, anote `phase`, `actions`, `fromStatus`, `toStatus`, `transactionCode`, `transactionTag`,
`authorizationCode`, `custom` e `sourceSystem`. No `state`, anote o `outcome` e o `authorizationCode`. Depois
leia a linha por `GET {{api}}/transactions?key=m02-{{s}}-cab` e compare o `context` com o cabeçalho.

**Exercício 4 — a procedure fora do template.** Tente registrar uma procedure com um parâmetro só:

```sql
CREATE PROCEDURE wallet.sptWrong(pPayload jsonb) LANGUAGE plpgsql AS $$ BEGIN END $$;
CALL bks.spxCatalogRegister(9002, 'LAB.WRONG', 1, 'SinglePhase', 'wallet.sptWrong',
    bks.fcnLayout('account text(20)'), bks.fcnLayout('balance decimal'));
```

Anote a mensagem. Agora crie uma procedure de seis parâmetros que recusa sem o bloco interno, e peça os
defeitos dela nos dois modos:

```sql
CREATE OR REPLACE PROCEDURE wallet.sptNoBlock(
    pHeader jsonb, pPayload jsonb, pRequest jsonb, INOUT pState jsonb, INOUT pOutput jsonb, INOUT pError jsonb)
LANGUAGE plpgsql AS $$
BEGIN
    CALL bks.spxTransactionOpen(pHeader, pRequest, pState, pOutput, pError);
    IF pState->>'outcome' = 'Run' THEN
        IF pHeader->'actions' ? 'Validate' AND (pPayload->>'amount')::numeric <= 0 THEN
            pError := '{"code":61006,"tag":"AMOUNT.INVALID","description":"O valor precisa ser maior que zero."}';
        END IF;
        IF pError IS NULL AND pHeader->'actions' ? 'Prepare' THEN
            pOutput := '{}';
        END IF;
        CALL bks.spxTransactionClose(pHeader, pRequest, pState, pOutput, pError);
    END IF;
    COMMIT;
END $$;

SELECT bks.fcnProcedureDefects('wallet.sptNoBlock', 'SinglePhase');
SELECT bks.fcnProcedureDefects('wallet.sptNoBlock', 'TwoPhase');
```

Por fim, tente registrar o depósito com outro contrato e um layout com tipo desconhecido:

```sql
CALL bks.spxCatalogRegister(9002, 'LAB.WRONG', 1, 'SinglePhase', 'wallet.sptDeposit',
    bks.fcnLayout('account text(20)'), bks.fcnLayout('balance decimal'), pContract => 'MEU');
SELECT bks.fcnLayout('account varchar(20)');
```

**Exercício 5 — a versão 2.** Registre a versão 2 do saque com um campo opcional novo:

```sql
CALL bks.spxCatalogRegister(1005, 'WALLET.WITHDRAW', 2, 'SinglePhase', 'wallet.sptWithdraw',
    bks.fcnLayout('account text(20), amount decimal, note text(40) optional'), bks.fcnLayout('balance decimal'));
```

Saque `{"account":"001","amount":1,"note":"caixa 3"}` com a chave `m02-{{s}}-v2a`. Rode
`CALL bks.spxCatalogActivate(1005, 2);` e repita o saque com a chave `m02-{{s}}-v2b`. Anote
os dois resultados.

**Exercício 6 — a versão publicada.** Registre a versão 2 de novo, agora sem o campo `note`. Depois volte
para a versão 1 com `CALL bks.spxCatalogActivate(1005, 1);` e repita o saque com `note`, com
a chave `m02-{{s}}-v1`.

**Exercício 7 — a procedure que sai antes do `Close`.** Crie uma procedure que soma 1 ao saldo e dá `RETURN`
dentro do bloco, sem fechar o estado:

```sql
CREATE OR REPLACE PROCEDURE wallet.sptEarlyReturn(
    pHeader jsonb, pPayload jsonb, pRequest jsonb, INOUT pState jsonb, INOUT pOutput jsonb, INOUT pError jsonb)
LANGUAGE plpgsql AS $$
BEGIN
    CALL bks.spxTransactionOpen(pHeader, pRequest, pState, pOutput, pError);
    IF pState->>'outcome' = 'Run' THEN
        BEGIN
            IF pHeader->'actions' ? 'Validate' THEN
                NULL;
            END IF;
            IF pHeader->'actions' ? 'Prepare' THEN
                UPDATE wallet.account SET balance = balance + 1 WHERE tenantId = pHeader->>'tenantId' AND number = pPayload->>'account';
                pOutput := '{}';
                RETURN;
            END IF;
        EXCEPTION WHEN SQLSTATE 'BKS01' THEN
            pState := pState || '{"outcome":"Refused"}';
        END;
        CALL bks.spxTransactionClose(pHeader, pRequest, pState, pOutput, pError);
    END IF;
    COMMIT;
END $$;

CALL bks.spxCatalogRegister(9003, 'LAB.RETURN', 1, 'SinglePhase', 'wallet.sptEarlyReturn',
    bks.fcnLayout('account text(20)'), bks.fcnLayout(''));
```

Mande `POST {{api}}/transactions/9003` com `{"account":"001"}` e a chave `m02-{{s}}-return`. Anote o
status, o código, a tag, a descrição e a `source`, e veja se veio `stackTrace`. Confira o saldo da `001`
antes e depois, e conte as linhas do log com essa chave.

**Exercício 8 — a saída que não é objeto.** Crie uma procedure que soma 1 ao saldo e devolve uma lista:

```sql
CREATE OR REPLACE PROCEDURE wallet.sptArrayOut(
    pHeader jsonb, pPayload jsonb, pRequest jsonb, INOUT pState jsonb, INOUT pOutput jsonb, INOUT pError jsonb)
LANGUAGE plpgsql AS $$
BEGIN
    CALL bks.spxTransactionOpen(pHeader, pRequest, pState, pOutput, pError);
    IF pState->>'outcome' = 'Run' THEN
        BEGIN
            IF pHeader->'actions' ? 'Validate' THEN
                NULL;
            END IF;
            IF pHeader->'actions' ? 'Prepare' THEN
                UPDATE wallet.account SET balance = balance + 1 WHERE tenantId = pHeader->>'tenantId' AND number = pPayload->>'account';
                pOutput := '[1]';
            END IF;
        EXCEPTION WHEN SQLSTATE 'BKS01' THEN
            pState := pState || '{"outcome":"Refused"}';
        END;
        CALL bks.spxTransactionClose(pHeader, pRequest, pState, pOutput, pError);
    END IF;
    COMMIT;
END $$;

CALL bks.spxCatalogRegister(9006, 'LAB.ARRAY', 1, 'SinglePhase', 'wallet.sptArrayOut',
    bks.fcnLayout('account text(20)'), bks.fcnLayout(''));
```

Mande `POST {{api}}/transactions/9006` com `{"account":"001"}` e a chave `m02-{{s}}-lista`. Anote o status, o
código, a tag e a `source`. Confira o saldo da `001` antes e depois, e conte as linhas do log com essa chave.

## Gabarito

**Exercício 1.** `200` com `{"balance":20}` num banco recém-criado: a conta `002` tinha 50.

**Exercício 2.** `422` com `61003` `BALANCE.INSUFFICIENT`, `kind` igual a `Business`, `field` igual a `amount`
e `source` igual a `wallet.sptWithdraw`. A recusa veio já de `Validate`. A linha do log tem `status` igual a
`Refused` e o erro inteiro em `error`: código, tag, tipo, descrição, campo e origem. O saldo continua o do
exercício 1: o bloco interno desfez o que houvesse de efeito, e `Close` gravou a recusa antes do `COMMIT`.

**Exercício 3.** No `header`, `phase` é `Single`, `actions` é `["Validate","Prepare","Confirm"]`,
`fromStatus` é nulo, `toStatus` é `Succeeded`, `transactionCode` é o número `9001` e `transactionTag` é
`LAB.HEADER`. O `authorizationCode` do cabeçalho é nulo, `custom` é `{"agency":"12"}` e `sourceSystem` é
`bks-engine-sample`, do `SourceSystem` do registro. No `state`, `outcome` é `Run` e `authorizationCode` é o
número desta transação: ele nasce no `Open`, e o motor monta o cabeçalho antes da `CALL`.

O `context` do log é o cabeçalho sem `custom`, com o mesmo `authorizationCode` nulo. O `custom` aparece no
`output` do log só porque a procedure o devolveu na saída.

**Exercício 4.** O primeiro registro falha com `42883` e a mensagem
`bks.spxCatalogRegister: wallet.sptWrong não segue o template: não existe com a assinatura de seis parâmetros`.
Os defeitos da `wallet.sptNoBlock` são `{"não tem o bloco que desfaz o efeito na recusa"}` no modo
`SinglePhase`. No modo `TwoPhase`, vem também `"não trata todas as ações do modo dela"`: faltam `Confirm` e
`Undo`. O registro com outro contrato falha com `22023` e a mensagem
`bks.spxCatalogRegister: 9002 pede uma procedure no contrato BKS`. O atalho falha com "campo fora do formato":
`varchar` não é um tipo do layout.

**Exercício 5.** Antes da ativação, `400` com `40103` `INPUT.UNKNOWNFIELD` no campo `note`: a versão 1 continua
corrente. Depois da ativação, `200`, sem reiniciar a API. O layout da versão 1, em memória, recusou o `note`; o
motor releu o catálogo, achou a versão 2 e conferiu de novo.

**Exercício 6.** O registro falha com a mensagem
`bks.spxCatalogRegister: 1005 versão 2 já está publicada com outra definição; suba a versão`. A mensagem cita
o código, e não a tag. Com a versão 1 de volta, o saque com `note` volta a dar `INPUT.UNKNOWNFIELD`. A memória
ainda tinha a versão 2, e a `CALL` saiu com ela. `Open` viu que a versão 2 não era mais a corrente e devolveu
`Stale` sem gravar. O motor releu o catálogo e conferiu com a versão 1.

**Exercício 7.** `500` com `40408` `PROCEDURE.FAILURE`, tipo `System`, e a descrição "A procedure falhou,
SQLSTATE 25000.". A `source` é `wallet.sptEarlyReturn: SQLSTATE 25000`, e o `stackTrace` vem preenchido,
porque o erro nasceu de exceção. O `RETURN` pulou o `Close` e o `COMMIT`. A transação terminou junto com a
`CALL`, e o gatilho `tgTransactionLogGuard` recusou o commit com o log ainda em `Running`.

O saldo não muda e a contagem dá `0`: a recusa do commit desfez o efeito e o log. O registro aceitou a
procedure, porque a conferência do texto acha `Open`, `Close` e `COMMIT` na ordem certa. Não é
`Infrastructure`: o banco estava no ar, e quem errou foi a procedure.

**Exercício 8.** `500` com `40410` `CATALOG.OUTPUTINVALID`, tipo `System`, e a descrição "A saída da transação
precisa ser um objeto JSON.". `Close` levantou `BKS10`. A `source` é `wallet.sptArrayOut`, sem SQLSTATE e sem
`stackTrace`: o motor traduz esse SQLSTATE do template para um erro próprio. O saldo não muda e a contagem dá
`0`. Como na recusa fora do contrato, a procedure quebrou o template, e a transação inteira foi desfeita,
inclusive o log e a chave.
