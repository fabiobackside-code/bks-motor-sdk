# Scripts SQL do Bks.Engine 2.0

O esquema `bks` do motor, para PostgreSQL 16 ou mais novo; a suíte roda no 18. A instalação é repetível: rodar
de novo não apaga dado. O banco criado por uma prévia anterior à `2.0.0-rc.4` precisa ser recriado, porque o log
ganhou a coluna `decisionSensitiveDigest` e não há migração de dados.

A transação é do banco. O motor manda uma `CALL` à procedure de negócio, e ela abre o estado com
`bks.spxTransactionOpen`, faz o efeito, fecha o estado com `bks.spxTransactionClose` e roda o `COMMIT`.

## Instalar

Rode os arquivos de `postgresql/` em ordem de nome, com um usuário que possa criar esquema:

| Arquivo | O que cria |
|---|---|
| `010-tables.sql` | o catálogo, o log com a chave e os gatilhos que recusam commit com a transação ou a decisão em andamento |
| `100-fcnLayout.sql` | o atalho que transforma `conta text(20), valor decimal` em JSON Schema |
| `200-spxCatalog.sql` | o registro e a ativação de versões, e as funções que conferem o template |
| `210-spxTransaction.sql` | `Open`, `Close`, `spxQueryRun` e a retirada do campo sensível da saída |

O `210-spxTransaction.sql` ainda instala as rotinas que a `2.0.0-rc.4` chama, para as duas versões usarem o mesmo
banco durante a troca. Elas saem quando nenhuma aplicação rodar mais a rc.4 naquele banco.

## Registrar uma transação

```sql
CALL bks.spxCatalogRegister(1001, 'WALLET.DEPOSIT', 1, 'SinglePhase', 'wallet.sptDeposit',
    bks.fcnLayout('account text(20), amount decimal'),
    bks.fcnLayout('balance decimal'));
```

A versão 1 já entra ativa. Da 2 em diante, a nova só atende depois de `CALL bks.spxCatalogActivate(código, versão)`.
A linha de estorno leva o código que ela estorna (`pReverses => 1001`). O log chama de `authorizationCode` o número
sequencial que dá a cada transação gravada, e guarda o contexto dela em `context`.

O registro recusa a linha sem procedure ou com `pContract` diferente de `BKS`, com SQLSTATE `22023`. Na gravação,
ele passa a procedure por `bks.fcnProcedureDefects` e recusa com `42883` a que tem defeito. Na consulta, recusa com
`42883` a que não tem a assinatura de quatro parâmetros.

## A procedure no template

Toda procedure que grava tem seis parâmetros e o mesmo esqueleto. Este é o depósito da API de exemplo:

```sql
CREATE OR REPLACE PROCEDURE wallet.sptDeposit(
    pHeader jsonb, pPayload jsonb, pRequest jsonb, INOUT pState jsonb, INOUT pOutput jsonb, INOUT pError jsonb)
LANGUAGE plpgsql AS $$
DECLARE
    vActions jsonb   := pHeader->'actions';
    vAmount  numeric := (pPayload->>'amount')::numeric;
    vBalance numeric;
BEGIN
    CALL bks.spxTransactionOpen(pHeader, pRequest, pState, pOutput, pError);
    IF pState->>'outcome' = 'Run' THEN
        BEGIN
            IF vActions ? 'Validate' AND vAmount > 10000 THEN
                pError := '{"code":61001,"tag":"AMOUNT.LIMIT","description":"Valor acima do limite do depósito."}';
            END IF;

            IF pError IS NULL AND vActions ? 'Prepare' THEN
                UPDATE wallet.account SET balance = balance + vAmount
                WHERE tenantId = pHeader->>'tenantId' AND number = pPayload->>'account' RETURNING balance INTO vBalance;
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

O cabeçalho diz quais ações rodam nesta chamada, em `pHeader->'actions'`:

| Chamada do motor | `actions` | `fromStatus` | `toStatus` |
|---|---|---|---|
| `ExecuteAsync` | `Validate`, `Prepare`, `Confirm` | — | `Succeeded` |
| `ValidateAsync` | `Validate` | — | — |
| `PrepareAsync` | `Validate`, `Prepare` | — | `Prepared` |
| `ConfirmAsync` | `Confirm` | `Prepared` | `Succeeded` |
| `UndoAsync` | `Undo` | `Prepared` | `Undone` |

A procedure de fase única trata `Validate` e `Prepare`. A de duas fases trata as quatro. Na decisão, ela lê os
valores da preparação no log pelo `authorizationCode` de `pState`, e não de `pPayload`.

### O que cada parte faz

- **`Open`** lê a linha do catálogo, põe o `lock_timeout` no tempo limite dela e decide a chamada. Na gravação
  nova, insere o log em `Running` e devolve `outcome` igual a `Run` com o `authorizationCode`. Na decisão, trava a
  preparada. Na validação, põe a transação em somente leitura.
- **O bloco interno** é uma subtransação do PostgreSQL. A recusa levanta `BKS01`, o bloco desfaz o efeito e marca
  `outcome` como `Refused`, e o log continua para gravar a recusa.
- **`Close`** confere a recusa e a saída, tira o campo sensível da saída e grava o estado final no log. Na
  validação, não grava nada.
- **`COMMIT`** fica fora do `IF`: no reenvio, `Open` devolve a resposta gravada sem `Run`, e a procedure só comita.

Quando `Open` não devolve `Run`, o `outcome` diz por quê, e o motor responde por ele:

| `outcome` | O que o motor devolve |
|---|---|
| `Replay` | a resposta gravada, com `IsReplay` |
| `Conflict` | `KEY.CONFLICT` na gravação, `TWOPHASE.CONFLICT` na decisão |
| `Stale` | relê o catálogo e chama de novo, uma vez |
| `NotFound`, `NotPrepared`, `AlreadyDecided` | os erros `TWOPHASE.*` da decisão |
| `OriginalNotFound`, `OriginalNotConfirmed`, `AlreadyReversed` | os erros `REVERSAL.*` do estorno |

### O que o banco recusa

| Erro na procedure | Quem pega | SQLSTATE | Erro do motor |
|---|---|---|---|
| recusa fora de 61000 a 69999, ou sem tag ou descrição | `Close` | `BKS07` | `40407` `CATALOG.REFUSALINVALID` |
| `pError` preenchido sem passar pelo bloco que levanta `BKS01` | `Close` | `BKS08` | `40407` `CATALOG.REFUSALINVALID` |
| `Close` sem `Open` aberto para execução, ou ações que não combinam com a fase | `Open` ou `Close` | `BKS09` | `40408` `PROCEDURE.FAILURE` |
| saída que não é objeto JSON | `Close` | `BKS10` | `40410` `CATALOG.OUTPUTINVALID` |
| `RETURN` antes do `Close` | o gatilho do log | `25000` | `40408` `PROCEDURE.FAILURE` |
| gravar durante `Validate` | o banco, em somente leitura | `25006` | `40408` `PROCEDURE.FAILURE` |
| esquecer o `IF` do `outcome` | `Close`, só no reenvio | `BKS09` | `40408` `PROCEDURE.FAILURE` |

Em todos, nada fica gravado e a chave fica livre. O efeito escrito fora do bloco interno não é barrado por
nada, porque a conferência só procura as partes no texto. Por isso, cada procedure precisa de três testes que
confiram o saldo: sucesso, reenvio e recusa.

A procedure com `SECURITY DEFINER` ou cláusula `SET` não pode comitar. Para esconder as tabelas da aplicação,
ponha o efeito numa procedure interna com essas cláusulas, que não comita, e chame-a de dentro do bloco.

## Conferir o catálogo no pipeline

`bks.fcnProcedureDefects(procedure, modo)` devolve a lista de defeitos de uma procedure, vazia quando ela serve:

```sql
SELECT bks.fcnProcedureDefects('wallet.sptDeposit', 'TwoPhase');
-- {"não trata todas as ações do modo dela"}
```

Os defeitos que ela procura são a assinatura de seis parâmetros, `SECURITY DEFINER` ou `SET`, a ordem `Open`,
`Close` e `COMMIT`, o bloco com `EXCEPTION WHEN SQLSTATE 'BKS01'` e as ações do modo. O registro chama essa função,
mas um `CREATE OR REPLACE` posterior troca a procedure sem passar por ele. `bks.fcnCatalogDefects()` confere todas
as linhas correntes de gravação e precisa voltar vazia no pipeline de cada banco:

```sql
SELECT code, version, procedureName, defects FROM bks.fcnCatalogDefects();
```

## Consulta

A procedure de consulta tem quatro parâmetros: `(pHeader jsonb, pPayload jsonb, INOUT pOutput jsonb, INOUT pError
jsonb)`. O motor chama `bks.spxQueryRun`, que põe a transação em somente leitura, acha a procedure pelo código e
pela versão do cabeçalho e a chama. A consulta não grava log nem usa chave, e o `COMMIT` dentro dela é recusado
pelo banco com `2D000`.

## Testar sem C#

`test/run.sh` roda os casos do template contra um banco descartável com os arquivos de `postgresql/`, o SQL da API
de exemplo e `test/900-test-procedures.sql`, que planta procedures com defeito. Ele usa `PGHOST`, `PGPORT`, `PGUSER`
e `PGDATABASE`, e sai com 1 se algum caso falhar. O pipeline roda esse kit num PostgreSQL 18.
