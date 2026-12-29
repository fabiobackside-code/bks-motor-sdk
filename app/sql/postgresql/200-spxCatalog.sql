DROP PROCEDURE IF EXISTS bks.spxCatalogRegister(text, integer, text, text, jsonb, jsonb, text, boolean, integer, text);
DROP PROCEDURE IF EXISTS bks.spxCatalogActivate(text, integer);

-- Registra uma versão. Sem procedure (nulo), a etapa principal é em código e pRequiresCode é obrigatório. A versão 1 já entra corrente; da 2 em diante, só depois de bks.spxCatalogActivate.
-- pReverses diz qual código a transação estorna.
CREATE OR REPLACE PROCEDURE bks.spxCatalogRegister(
    pCode           integer,
    pTag            text,
    pVersion        integer,
    pMode           text,
    pProcedure      text,
    pInputLayout    jsonb,
    pOutputLayout   jsonb,
    pContract       text    DEFAULT 'BKS',
    pRequiresCode   boolean DEFAULT false,
    pTimeoutSeconds integer DEFAULT 30,
    pReverses       integer DEFAULT NULL)
LANGUAGE plpgsql
AS $$
DECLARE
    vStored bks.transactionCatalog;
BEGIN
    IF pProcedure IS NOT NULL AND pContract = 'BKS' AND NOT EXISTS (
        SELECT 1
        FROM pg_proc AS p
        JOIN pg_namespace AS n ON n.oid = p.pronamespace
        WHERE lower(n.nspname || '.' || p.proname) = lower(pProcedure)
          AND p.prokind = 'p'
          AND p.proallargtypes::oid[] = ARRAY['jsonb', 'jsonb', 'jsonb', 'jsonb']::regtype[]::oid[]
          AND p.proargmodes = ARRAY['i', 'i', 'b', 'b']::"char"[]
          AND p.proargnames = ARRAY['pheader', 'ppayload', 'poutput', 'perror']) THEN
        RAISE EXCEPTION 'bks.spxCatalogRegister: % não existe com a assinatura (pHeader jsonb, pPayload jsonb, INOUT pOutput jsonb, INOUT pError jsonb)', pProcedure
            USING ERRCODE = '42883';
    END IF;

    INSERT INTO bks.transactionCatalog
        (code, tag, version, mode, contract, procedureName, inputLayout, outputLayout, requiresCode, timeoutSeconds, reverses, isCurrent)
    VALUES
        (pCode, pTag, pVersion, pMode, pContract, pProcedure, pInputLayout, pOutputLayout, pRequiresCode, pTimeoutSeconds, pReverses,
         pVersion = 1 AND NOT EXISTS (SELECT 1 FROM bks.transactionCatalog AS c WHERE c.code = pCode AND c.isCurrent))
    ON CONFLICT ON CONSTRAINT pkTransactionCatalog DO NOTHING;

    IF FOUND THEN
        RETURN;
    END IF;

    SELECT * INTO vStored FROM bks.transactionCatalog AS c WHERE c.code = pCode AND c.version = pVersion;
    IF (vStored.tag, vStored.mode, vStored.contract, lower(vStored.procedureName), vStored.inputLayout, vStored.outputLayout, vStored.requiresCode, vStored.timeoutSeconds,
        vStored.reverses)
        IS DISTINCT FROM (pTag, pMode, pContract, lower(pProcedure), pInputLayout, pOutputLayout, pRequiresCode, pTimeoutSeconds, pReverses) THEN
        RAISE EXCEPTION 'bks.spxCatalogRegister: % versão % já está publicada com outra definição; suba a versão', pCode, pVersion
            USING ERRCODE = '23505';
    END IF;
END $$;

-- Torna uma versão corrente. Voltar atrás é a mesma chamada com a versão antiga.
CREATE OR REPLACE PROCEDURE bks.spxCatalogActivate(pCode integer, pVersion integer)
LANGUAGE plpgsql
AS $$
BEGIN
    PERFORM 1 FROM bks.transactionCatalog AS c WHERE c.code = pCode ORDER BY c.version FOR UPDATE;
    IF NOT EXISTS (SELECT 1 FROM bks.transactionCatalog AS c WHERE c.code = pCode AND c.version = pVersion) THEN
        RAISE EXCEPTION 'bks.spxCatalogActivate: % versão % não está no catálogo', pCode, pVersion USING ERRCODE = '22023';
    END IF;

    UPDATE bks.transactionCatalog AS c SET isCurrent = false WHERE c.code = pCode AND c.isCurrent AND c.version <> pVersion;
    UPDATE bks.transactionCatalog AS c SET isCurrent = true WHERE c.code = pCode AND c.version = pVersion AND NOT c.isCurrent;
END $$;
