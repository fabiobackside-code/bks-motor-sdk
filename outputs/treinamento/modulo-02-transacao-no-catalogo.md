# Módulo 2 — A transação nasce no catálogo

**Objetivo:** escrever uma procedure de quatro parâmetros, registrá-la no catálogo com o layout, publicar
uma versão nova e ver por que o commit é do motor.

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
| `pProcedure` | a procedure, com o esquema; `NULL` quando a etapa principal é em código |
| `pInputLayout`, `pOutputLayout` | o layout da entrada e da saída, em JSON Schema |
| `pContract` | o contrato da procedure; o padrão é `BKS`, a assinatura de quatro parâmetros |
| `pRequiresCode` | a transação tem etapa em código; o padrão é falso |
| `pTimeoutSeconds` | o tempo limite de cada ida ao banco; o padrão é 30 |
| `pReverses` | o código numérico que esta linha estorna, assunto do módulo 6 |

**O layout é um atalho para JSON Schema.** `bks.fcnLayout` lê uma lista de campos separados por vírgula. Cada
campo tem nome, tipo e, se quiser, tamanho e marcas:

| Parte | Valores |
|---|---|
| tipo | `text`, `decimal`, `integer`, `boolean`, `date`, `timestamp`, `uuid` |
| tamanho | só em `text`, como `text(20)` |
| `optional` | o campo pode faltar ou vir nulo |
| `sensitive` | o campo não vai ao log, assunto dos módulos 3 e 4 |

O layout gerado não aceita campo que não declarou. O motor confere a entrada pelo layout antes de abrir a
transação de banco. O layout de saída não recusa a saída: o motor o usa para tirar o campo sensível antes de
gravar.

**A procedure tem quatro parâmetros em JSON.**

```sql
CREATE PROCEDURE wallet.sptDeposit(pHeader jsonb, pPayload jsonb, INOUT pOutput jsonb, INOUT pError jsonb)
```

| Parâmetro | O que traz |
|---|---|
| `pHeader` | o contexto da transação: tenant, usuário, canal, fase, código em `transactionCode`, tag em `transactionTag`, chave, número de autorização e o espaço do cliente em `custom` |
| `pPayload` | a entrada, já conferida pelo layout |
| `pOutput` | a saída, um objeto JSON; outra coisa é `40410` `CATALOG.OUTPUTINVALID`, e tudo é desfeito |
| `pError` | a recusa de negócio: `code` de 61000 a 69999, `tag`, `description` e, se for de um campo, `field` |

O registro confere a assinatura no `pg_proc`. A procedure com outra assinatura não entra no catálogo. A que
já existe com outra assinatura entra por um contrato do cliente, `BksTransactionContract`, registrado com
`.Contract<T>()` e escolhido em `pContract`.

**A recusa de negócio desfaz o efeito e fica no log.** O motor abre um savepoint antes da procedure. Se
ela preenche `pError`, o motor volta ao savepoint, conclui o log como `Refused` e faz o commit. O efeito
some; a linha do log e o erro ficam. O erro volta com tipo `Business` e com o nome da procedure em `source`.

```sql
pError := '{"code": 61001, "tag": "AMOUNT.LIMIT", "description": "Valor acima do limite do depósito."}';
```

**A recusa fora do contrato desfaz tudo.** O `pError` sem `code`, sem `tag` ou sem `description`, ou com o
código fora de 61000 a 69999, é `40407` `CATALOG.REFUSALINVALID`, do tipo `System`. O motor trata como falha
técnica: desfaz o efeito, o log e a chave.

**A versão 1 entra corrente; as seguintes esperam a ativação.** `bks.spxCatalogActivate` torna uma versão
corrente, e voltar atrás é a mesma chamada com a versão antiga. Versão publicada não muda: registrar de
novo com a mesma definição não faz nada, e com outra definição falha com "suba a versão".

O motor guarda a linha em memória e confere a versão no registro da transação. Se a versão mudou, ele
desfaz, relê o catálogo e tenta uma vez mais. A chamada que chega logo depois da ativação já usa a versão
nova.

**O commit é do motor.** Uma gravação de fase única faz 4 idas ao banco e 1 commit: o registro com o
`BEGIN`, a procedure, a conclusão do log e o commit. A procedure não faz `COMMIT`. O PostgreSQL recusa o
`COMMIT` dentro de procedure chamada num bloco de transação, com o SQLSTATE `2D000`.

O gatilho `tgTransactionLogGuard` é adiado até o commit e recusa qualquer commit com a linha ainda em
`Running`. Ele pega o commit que uma etapa em código mandar pela conexão. Nos dois casos, a falha é técnica
e desfaz tudo, inclusive o log.

**O erro do banco que não é de disponibilidade é `System`.** Só o SQLSTATE das classes 08, 53, 57 e 58 é
`Infrastructure`, e o `57014` é `50102` `DATABASE.TIMEOUT`. O resto é `40408` `PROCEDURE.FAILURE` quando veio da
procedure, e `40409` `DATABASE.ERROR` nos comandos do próprio motor. A descrição traz só o SQLSTATE. A `source`
traz o nome da procedure, o SQLSTATE e a tabela, a coluna e a restrição, quando há. O texto da mensagem, o
`DETAIL` e o `HINT` não saem, porque podem levar valor de campo.

## Demonstração

Abra `Sql/900-sample.sql` e leia a `wallet.sptDeposit`: ela lê `tenantId` em `pHeader` e recusa o valor menor
ou igual a zero com `61006` `AMOUNT.INVALID` no campo `amount`. Também recusa acima de 10000 com `61001`
`AMOUNT.LIMIT`, recusa a conta que não existe com `61002` `ACCOUNT.NOTFOUND` no campo
`account` e devolve o saldo em `pOutput`. Mostre as quatro chamadas a
`bks.spxCatalogRegister` no fim do arquivo.

No `psql`, mostre o JSON Schema que o atalho gera:

```sql
SELECT bks.fcnLayout('account text(20), amount decimal, note text(40) optional');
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
CREATE OR REPLACE PROCEDURE wallet.sptWithdraw(pHeader jsonb, pPayload jsonb, INOUT pOutput jsonb, INOUT pError jsonb)
LANGUAGE plpgsql AS $$
DECLARE
    vBalance numeric;
BEGIN
    UPDATE wallet.account SET balance = balance - (pPayload->>'amount')::numeric
    WHERE tenantId = pHeader->>'tenantId' AND number = pPayload->>'account'
      AND balance - blocked >= (pPayload->>'amount')::numeric
    RETURNING balance INTO vBalance;
    IF NOT FOUND THEN
        pError := jsonb_build_object('code', 61003, 'tag', 'BALANCE.INSUFFICIENT', 'description', 'Saldo insuficiente.', 'field', 'amount');
        RETURN;
    END IF;
    pOutput := jsonb_build_object('balance', vBalance);
END $$;

CALL bks.spxCatalogRegister(1005, 'WALLET.WITHDRAW', 1, 'SinglePhase', 'wallet.sptWithdraw',
    bks.fcnLayout('account text(20), amount decimal'), bks.fcnLayout('balance decimal'));
```

Saque 30 da conta `002` por `POST {{api}}/transactions/1005` com a chave `m02-{{s}}-saque`. Anote o saldo devolvido.

**Exercício 2 — a recusa fica no log.** Saque 3000 da conta `002` com a chave `m02-{{s}}-muito`. Anote o
status HTTP, o código, a tag e a `source`. Depois rode:

```sql
SELECT status, error FROM bks.transactionLog WHERE idempotencyKey = 'm02-a1-muito';
SELECT balance FROM wallet.account WHERE tenantId = 'banco1' AND number = '002';
```

**Exercício 3 — o cabeçalho.** Crie uma procedure que devolve o próprio `pHeader` e registre o código:

```sql
CREATE OR REPLACE PROCEDURE wallet.sptHeaderEcho(pHeader jsonb, pPayload jsonb, INOUT pOutput jsonb, INOUT pError jsonb)
LANGUAGE plpgsql AS $$
BEGIN
    pOutput := jsonb_build_object('header', pHeader);
END $$;

CALL bks.spxCatalogRegister(9001, 'LAB.HEADER', 1, 'SinglePhase', 'wallet.sptHeaderEcho',
    bks.fcnLayout('note text(40) optional'), bks.fcnLayout('header text'));
```

Mande `POST {{api}}/transactions/9001` com a chave `m02-{{s}}-cab`, o corpo `{}` e mais estes
cabeçalhos: `X-Agency: 12`, `X-Approver: sup`, `X-Device: pos-7` e `X-Reference-Date: 2026-12-28`. Anote
`phase`, `transactionCode`, `transactionTag`, `authorizationCode`, `custom` e `sourceSystem`. Depois leia a linha por
`GET {{api}}/transactions?key=m02-{{s}}-cab` e compare o `context` com o cabeçalho.

**Exercício 4 — a assinatura errada.** Tente registrar uma procedure com um parâmetro só:

```sql
CREATE PROCEDURE wallet.sptWrong(pPayload jsonb) LANGUAGE plpgsql AS $$ BEGIN END $$;
CALL bks.spxCatalogRegister(9002, 'LAB.WRONG', 1, 'SinglePhase', 'wallet.sptWrong',
    bks.fcnLayout('account text(20)'), bks.fcnLayout('balance decimal'));
```

Anote a mensagem. Depois tente `SELECT bks.fcnLayout('account varchar(20)');`.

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

**Exercício 7 — o commit da procedure.** Crie uma procedure que faz o próprio commit:

```sql
CREATE OR REPLACE PROCEDURE wallet.sptCommitDemo(pHeader jsonb, pPayload jsonb, INOUT pOutput jsonb, INOUT pError jsonb)
LANGUAGE plpgsql AS $$
BEGIN
    UPDATE wallet.account SET balance = balance + 1 WHERE tenantId = pHeader->>'tenantId' AND number = pPayload->>'account';
    COMMIT;
    pOutput := '{}';
END $$;

CALL bks.spxCatalogRegister(9003, 'LAB.COMMIT', 1, 'SinglePhase', 'wallet.sptCommitDemo',
    bks.fcnLayout('account text(20)'), bks.fcnLayout(''));
```

Mande `POST {{api}}/transactions/9003` com `{"account":"001"}` e a chave `m02-{{s}}-commit`. Anote o
status, o código, a tag, a descrição e a `source`, e veja se veio `stackTrace`. Confira o saldo da `001`
antes e depois, e conte as linhas do log com essa chave.

**Exercício 8 — a saída que não é objeto.** Crie uma procedure que soma 1 ao saldo e devolve uma lista:

```sql
CREATE OR REPLACE PROCEDURE wallet.sptArrayOut(pHeader jsonb, pPayload jsonb, INOUT pOutput jsonb, INOUT pError jsonb)
LANGUAGE plpgsql AS $$
BEGIN
    UPDATE wallet.account SET balance = balance + 1 WHERE tenantId = pHeader->>'tenantId' AND number = pPayload->>'account';
    pOutput := '[1]';
END $$;

CALL bks.spxCatalogRegister(9006, 'LAB.ARRAY', 1, 'SinglePhase', 'wallet.sptArrayOut',
    bks.fcnLayout('account text(20)'), bks.fcnLayout(''));
```

Mande `POST {{api}}/transactions/9006` com `{"account":"001"}` e a chave `m02-{{s}}-lista`. Anote o status, o
código, a tag e a `source`. Confira o saldo da `001` antes e depois, e conte as linhas do log com essa chave.

## Gabarito

**Exercício 1.** `200` com `{"balance":20}` num banco recém-criado: a conta `002` tinha 50.

**Exercício 2.** `422` com `61003` `BALANCE.INSUFFICIENT`, `kind` igual a `Business`, `field` igual a `amount`
e `source` igual a `wallet.sptWithdraw`. A linha do log tem `status` igual a `Refused` e o erro inteiro em
`error`: código, tag, tipo, descrição, campo e origem. O saldo continua o do exercício 1: o motor voltou ao
savepoint, e o efeito sumiu.

**Exercício 3.** `phase` é `Single`, `transactionCode` é o número `9001`, `transactionTag` é `LAB.HEADER`,
`authorizationCode` é o número desta transação, `custom` é
`{"agency":"12"}` e `sourceSystem` é `bks-engine-sample`, do `SourceSystem` do registro. O `context` do log
não tem `custom` e traz `authorizationCode` nulo. O `custom` aparece no `output` do log só porque a
procedure o devolveu na saída.

**Exercício 4.** O registro falha com a mensagem
`bks.spxCatalogRegister: wallet.sptWrong não existe com a assinatura (pHeader jsonb, pPayload jsonb, INOUT pOutput jsonb, INOUT pError jsonb)`.
O atalho falha com "campo fora do formato": `varchar` não é um tipo do layout.

**Exercício 5.** Antes da ativação, `400` com `40103` `INPUT.UNKNOWNFIELD` no campo `note`: a versão 1 continua
corrente. Depois da ativação, `200`: a chamada usa a versão 2 sem reiniciar a API.

**Exercício 6.** O registro falha com a mensagem
`bks.spxCatalogRegister: 1005 versão 2 já está publicada com outra definição; suba a versão`. A mensagem cita
o código, e não a tag. Com a versão 1 de volta, o saque com `note` volta a dar `INPUT.UNKNOWNFIELD`. O motor percebeu
que a versão em memória não era mais a corrente, releu o catálogo e conferiu com a versão 1.

**Exercício 7.** `500` com `40408` `PROCEDURE.FAILURE`, tipo `System`, e a descrição "A procedure falhou,
SQLSTATE 2D000.". A `source` é `wallet.sptCommitDemo: SQLSTATE 2D000`, e o
`stackTrace` vem preenchido, porque o erro nasceu de exceção. O saldo não muda e a contagem dá `0`: a falha
técnica desfez o efeito e o log. Não é `Infrastructure`: o banco estava no ar, e quem errou foi a procedure.

**Exercício 8.** `500` com `40410` `CATALOG.OUTPUTINVALID`, tipo `System`, e a descrição "A saída da transação
precisa ser um objeto JSON.". A `source` é `wallet.sptArrayOut`, sem `stackTrace`: o motor recusou a saída sem
exceção. O saldo não muda e a contagem dá `0`. Como no `pError` fora do contrato, a procedure quebrou o
contrato, e o motor desfaz o efeito, o log e a chave.
