-- Só do teste por psql: o atalho do cabeçalho e procedures com erro de template plantado.
CREATE SCHEMA IF NOT EXISTS bkstest;

CREATE OR REPLACE FUNCTION bkstest.fcnHeader(pCode integer, pPhase text, pKey text, pNumber bigint DEFAULT NULL, pReverses bigint DEFAULT NULL, pVersion integer DEFAULT 1)
RETURNS jsonb
LANGUAGE sql
AS $$
    SELECT jsonb_build_object('tenantId', 'banco1', 'userId', 'ana', 'channel', 'app', 'transactionCode', pCode, 'transactionTag', 'T',
        'version', pVersion, 'phase', pPhase, 'idempotencyKey', pKey, 'authorizationCode', pNumber, 'reversesAuthorizationCode', pReverses,
        'fromStatus', CASE WHEN pPhase IN ('Confirm', 'Undo') THEN 'Prepared' END,
        'toStatus', CASE pPhase WHEN 'Prepare' THEN 'Prepared' WHEN 'Undo' THEN 'Undone' WHEN 'Validate' THEN NULL ELSE 'Succeeded' END,
        'actions', CASE pPhase WHEN 'Single' THEN '["Validate","Prepare","Confirm"]' WHEN 'Prepare' THEN '["Validate","Prepare"]' ELSE jsonb_build_array(pPhase) END,
        'custom', '{"agency":"1"}'::jsonb);
$$;

CREATE OR REPLACE PROCEDURE bkstest.sptBadNoRaise(pHeader jsonb, pPayload jsonb, pRequest jsonb, INOUT pState jsonb, INOUT pOutput jsonb, INOUT pError jsonb) LANGUAGE plpgsql AS $$ BEGIN IF pHeader->'actions' ? 'Validate' THEN NULL; END IF; IF pHeader->'actions' ? 'Prepare' THEN NULL; END IF; CALL bks.spxTransactionOpen(pHeader, pRequest, pState, pOutput, pError); IF pState->>'outcome'='Run' THEN BEGIN UPDATE wallet.account SET balance = balance + 1 WHERE tenantId = pHeader->>'tenantId' AND number = '001'; pError := '{"code":61001,"tag":"X","description":"x"}'; EXCEPTION WHEN SQLSTATE 'BKS01' THEN pState := pState || '{"outcome":"Refused"}'; END; CALL bks.spxTransactionClose(pHeader, pRequest, pState, pOutput, pError); END IF; COMMIT; END $$;
CREATE OR REPLACE PROCEDURE bkstest.sptBadNoCheck(pHeader jsonb, pPayload jsonb, pRequest jsonb, INOUT pState jsonb, INOUT pOutput jsonb, INOUT pError jsonb) LANGUAGE plpgsql AS $$ BEGIN IF pHeader->'actions' ? 'Validate' THEN NULL; END IF; IF pHeader->'actions' ? 'Prepare' THEN NULL; END IF; CALL bks.spxTransactionOpen(pHeader, pRequest, pState, pOutput, pError); BEGIN UPDATE wallet.account SET balance = balance + 1 WHERE tenantId = pHeader->>'tenantId' AND number = '001'; pOutput:='{"balance":0}'; EXCEPTION WHEN SQLSTATE 'BKS01' THEN pState := pState || '{"outcome":"Refused"}'; END; CALL bks.spxTransactionClose(pHeader, pRequest, pState, pOutput, pError); COMMIT; END $$;
CREATE OR REPLACE PROCEDURE bkstest.sptBadReturn(pHeader jsonb, pPayload jsonb, pRequest jsonb, INOUT pState jsonb, INOUT pOutput jsonb, INOUT pError jsonb) LANGUAGE plpgsql AS $$ BEGIN IF pHeader->'actions' ? 'Validate' THEN NULL; END IF; IF pHeader->'actions' ? 'Prepare' THEN NULL; END IF; CALL bks.spxTransactionOpen(pHeader, pRequest, pState, pOutput, pError); IF pState->>'outcome'='Run' THEN BEGIN UPDATE wallet.account SET balance = balance + 1 WHERE tenantId = pHeader->>'tenantId' AND number = '001'; RETURN; EXCEPTION WHEN SQLSTATE 'BKS01' THEN pState := pState || '{"outcome":"Refused"}'; END; CALL bks.spxTransactionClose(pHeader, pRequest, pState, pOutput, pError); END IF; COMMIT; END $$;
CREATE OR REPLACE PROCEDURE bkstest.sptBadHandler(pHeader jsonb, pPayload jsonb, pRequest jsonb, INOUT pState jsonb, INOUT pOutput jsonb, INOUT pError jsonb) LANGUAGE plpgsql AS $$ BEGIN IF pHeader->'actions' ? 'Validate' THEN NULL; END IF; IF pHeader->'actions' ? 'Prepare' THEN NULL; END IF; CALL bks.spxTransactionOpen(pHeader, pRequest, pState, pOutput, pError); IF pState->>'outcome'='Run' THEN BEGIN UPDATE wallet.account SET balance = balance + 1 WHERE tenantId = pHeader->>'tenantId' AND number = '001'; pError := '{"code":61001,"tag":"X","description":"x"}'; RAISE EXCEPTION USING ERRCODE='BKS01'; EXCEPTION WHEN SQLSTATE 'BKS01' THEN NULL; END; CALL bks.spxTransactionClose(pHeader, pRequest, pState, pOutput, pError); END IF; COMMIT; END $$;
CREATE OR REPLACE PROCEDURE bkstest.sptBadNoOpen(pHeader jsonb, pPayload jsonb, pRequest jsonb, INOUT pState jsonb, INOUT pOutput jsonb, INOUT pError jsonb) LANGUAGE plpgsql AS $$ BEGIN IF pHeader->'actions' ? 'Validate' THEN NULL; END IF; IF pHeader->'actions' ? 'Prepare' THEN NULL; END IF; UPDATE wallet.account SET balance = balance + 1 WHERE tenantId = pHeader->>'tenantId' AND number = '001'; pOutput:='{}'; COMMIT; /* CALL bks.spxTransactionOpen(pHeader, pRequest, pState, pOutput, pError); CALL bks.spxTransactionClose(pHeader, pRequest, pState, pOutput, pError); */ END $$;
CREATE OR REPLACE PROCEDURE bkstest.sptBadNoClose(pHeader jsonb, pPayload jsonb, pRequest jsonb, INOUT pState jsonb, INOUT pOutput jsonb, INOUT pError jsonb) LANGUAGE plpgsql AS $$ BEGIN IF pHeader->'actions' ? 'Validate' THEN NULL; END IF; IF pHeader->'actions' ? 'Prepare' THEN NULL; END IF; CALL bks.spxTransactionOpen(pHeader, pRequest, pState, pOutput, pError); BEGIN UPDATE wallet.account SET balance = balance + 1 WHERE tenantId = pHeader->>'tenantId' AND number = '001'; EXCEPTION WHEN SQLSTATE 'BKS01' THEN pState := pState || '{"outcome":"Refused"}'; END; COMMIT; END $$;
CREATE OR REPLACE PROCEDURE bkstest.sptBadNoBlock(pHeader jsonb, pPayload jsonb, pRequest jsonb, INOUT pState jsonb, INOUT pOutput jsonb, INOUT pError jsonb) LANGUAGE plpgsql AS $$ BEGIN IF pHeader->'actions' ? 'Validate' THEN NULL; END IF; IF pHeader->'actions' ? 'Prepare' THEN NULL; END IF; CALL bks.spxTransactionOpen(pHeader, pRequest, pState, pOutput, pError); UPDATE wallet.account SET balance = balance + 1 WHERE tenantId = pHeader->>'tenantId' AND number = '001'; pOutput:='{}'; CALL bks.spxTransactionClose(pHeader, pRequest, pState, pOutput, pError); COMMIT; END $$;
CREATE OR REPLACE PROCEDURE bkstest.sptBadNoCommit(pHeader jsonb, pPayload jsonb, pRequest jsonb, INOUT pState jsonb, INOUT pOutput jsonb, INOUT pError jsonb) LANGUAGE plpgsql AS $$ BEGIN IF pHeader->'actions' ? 'Validate' THEN NULL; END IF; IF pHeader->'actions' ? 'Prepare' THEN NULL; END IF; CALL bks.spxTransactionOpen(pHeader, pRequest, pState, pOutput, pError); BEGIN UPDATE wallet.account SET balance = balance + 1 WHERE tenantId = pHeader->>'tenantId' AND number = '001'; EXCEPTION WHEN SQLSTATE 'BKS01' THEN pState := pState || '{"outcome":"Refused"}'; END; CALL bks.spxTransactionClose(pHeader, pRequest, pState, pOutput, pError); END $$;
CREATE OR REPLACE PROCEDURE bkstest.sptBadDefiner(pHeader jsonb, pPayload jsonb, pRequest jsonb, INOUT pState jsonb, INOUT pOutput jsonb, INOUT pError jsonb) LANGUAGE plpgsql SECURITY DEFINER AS $$ BEGIN IF pHeader->'actions' ? 'Validate' THEN NULL; END IF; IF pHeader->'actions' ? 'Prepare' THEN NULL; END IF; CALL bks.spxTransactionOpen(pHeader, pRequest, pState, pOutput, pError); BEGIN UPDATE wallet.account SET balance = balance + 1 WHERE tenantId = pHeader->>'tenantId' AND number = '001'; EXCEPTION WHEN SQLSTATE 'BKS01' THEN pState := pState || '{"outcome":"Refused"}'; END; CALL bks.spxTransactionClose(pHeader, pRequest, pState, pOutput, pError); COMMIT; END $$;
CREATE OR REPLACE PROCEDURE bkstest.sptSlow(pHeader jsonb, pPayload jsonb, pRequest jsonb, INOUT pState jsonb, INOUT pOutput jsonb, INOUT pError jsonb) LANGUAGE plpgsql AS $$ BEGIN IF pHeader->'actions' ? 'Validate' THEN NULL; END IF; IF pHeader->'actions' ? 'Prepare' THEN NULL; END IF; CALL bks.spxTransactionOpen(pHeader, pRequest, pState, pOutput, pError); IF pState->>'outcome'='Run' THEN BEGIN UPDATE wallet.account SET balance = balance + 1 WHERE tenantId = pHeader->>'tenantId' AND number = '001'; PERFORM pg_sleep(1.5); pOutput:='{"balance":1}'; EXCEPTION WHEN SQLSTATE 'BKS01' THEN pState := pState || '{"outcome":"Refused"}'; END; CALL bks.spxTransactionClose(pHeader, pRequest, pState, pOutput, pError); END IF; COMMIT; END $$;
CREATE OR REPLACE PROCEDURE bkstest.sptCrash(pHeader jsonb, pPayload jsonb, pRequest jsonb, INOUT pState jsonb, INOUT pOutput jsonb, INOUT pError jsonb) LANGUAGE plpgsql AS $$ BEGIN IF pHeader->'actions' ? 'Validate' THEN NULL; END IF; IF pHeader->'actions' ? 'Prepare' THEN NULL; END IF; CALL bks.spxTransactionOpen(pHeader, pRequest, pState, pOutput, pError); IF pState->>'outcome'='Run' THEN BEGIN UPDATE wallet.account SET balance = balance + 1 WHERE tenantId = pHeader->>'tenantId' AND number = '001'; PERFORM 1/0; EXCEPTION WHEN SQLSTATE 'BKS01' THEN pState := pState || '{"outcome":"Refused"}'; END; CALL bks.spxTransactionClose(pHeader, pRequest, pState, pOutput, pError); END IF; COMMIT; END $$;

-- O registro recusa as plantadas; elas entram direto na tabela, como a procedure trocada depois do registro.
INSERT INTO bks.transactionCatalog (code, tag, version, mode, contract, procedureName, inputLayout, outputLayout, requiresCode, timeoutSeconds, isCurrent)
SELECT 9100 + n, 'TEST', 1, 'SinglePhase', 'BKS', 'bkstest.' || name,
       bks.fcnLayout('account text(20), amount decimal'), bks.fcnLayout('balance decimal optional'), false, 30, true
FROM unnest(ARRAY['sptBadNoRaise', 'sptBadNoCheck', 'sptBadReturn', 'sptBadHandler', 'sptBadNoOpen', 'sptBadNoClose',
                  'sptBadNoBlock', 'sptBadNoCommit', 'sptBadDefiner', 'sptSlow', 'sptCrash']) WITH ORDINALITY AS t(name, n);

CALL bks.spxCatalogRegister(9300, 'TEST.SENSITIVE', 1, 'SinglePhase', 'wallet.sptDeposit',
    bks.fcnLayout('account text(20), amount decimal'), bks.fcnLayout('balance decimal sensitive'));
CALL bks.spxCatalogRegister(9303, 'TEST.REF', 1, 'SinglePhase', 'wallet.sptDeposit',
    bks.fcnLayout('account text(20), amount decimal'),
    '{"type":"object","$defs":{"secret":{"type":"number","x-sensitive":true}},"properties":{"balance":{"$ref":"#/$defs/secret"}}}');
CALL bks.spxCatalogRegister(9301, 'TEST.TIMEOUT', 1, 'SinglePhase', 'wallet.sptDeposit',
    bks.fcnLayout('account text(20), amount decimal'), bks.fcnLayout('balance decimal'), pTimeoutSeconds => 1);
CALL bks.spxCatalogRegister(9302, 'TEST.STALE', 1, 'SinglePhase', 'wallet.sptDeposit',
    bks.fcnLayout('account text(20), amount decimal'), bks.fcnLayout('balance decimal'));
CALL bks.spxCatalogRegister(9302, 'TEST.STALE', 2, 'SinglePhase', 'wallet.sptDeposit',
    bks.fcnLayout('account text(20), amount decimal'), bks.fcnLayout('balance decimal'));
CALL bks.spxCatalogActivate(9302, 2);

-- Consulta que comita para sair do somente leitura e gravar.
CREATE OR REPLACE PROCEDURE bkstest.sptQueryCommit(pHeader jsonb, pPayload jsonb, INOUT pOutput jsonb, INOUT pError jsonb)
LANGUAGE plpgsql AS $$
BEGIN
    COMMIT;
    UPDATE wallet.account SET balance = balance + 1000 WHERE tenantId = pHeader->>'tenantId' AND number = '001';
    pOutput := '{}';
END $$;
CALL bks.spxCatalogRegister(9407, 'TEST.QUERYCOMMIT', 1, 'Query', 'bkstest.sptQueryCommit',
    bks.fcnLayout('account text(20) optional'), bks.fcnLayout('balance decimal optional'));
