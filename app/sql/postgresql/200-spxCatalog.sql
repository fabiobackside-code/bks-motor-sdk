DROP PROCEDURE IF EXISTS bks.spxCatalogRegister(text, integer, text, text, jsonb, jsonb, text, boolean, integer, text);
DROP PROCEDURE IF EXISTS bks.spxCatalogActivate(text, integer);

-- Os defeitos de template que o texto da procedure de seis parâmetros mostra. Vazio quando ela serve.
CREATE OR REPLACE FUNCTION bks.fcnProcedureDefects(pProcedure text, pMode text)
RETURNS text[]
LANGUAGE plpgsql
STABLE
AS $$
DECLARE
    vProcedure pg_proc;
    vSource    text;
    vDefects   text[] := '{}';
BEGIN
    SELECT p.* INTO vProcedure
    FROM pg_proc AS p
    JOIN pg_namespace AS n ON n.oid = p.pronamespace
    WHERE lower(n.nspname || '.' || p.proname) = lower(pProcedure)
      AND p.prokind = 'p'
      AND p.proallargtypes::oid[] = array_fill('jsonb'::regtype::oid, ARRAY[6])
      AND p.proargmodes = ARRAY['i', 'i', 'i', 'b', 'b', 'b']::"char"[]
      AND p.proargnames = ARRAY['pheader', 'ppayload', 'prequest', 'pstate', 'poutput', 'perror'];
    IF NOT FOUND THEN
        RETURN ARRAY['não existe com a assinatura de seis parâmetros'];
    END IF;

    vSource := lower(regexp_replace(regexp_replace(vProcedure.prosrc, '/\*.*?\*/', '', 'g'), '--[^\n]*', '', 'g'));
    IF vProcedure.prosecdef OR vProcedure.proconfig IS NOT NULL THEN
        vDefects := vDefects || 'tem SECURITY DEFINER ou SET, que impedem o COMMIT'::text;
    END IF;
    IF vSource !~ 'bks\.spxtransactionopen.*bks\.spxtransactionclose.*\mcommit\s*;' THEN
        vDefects := vDefects || 'não chama Open, Close e COMMIT nesta ordem'::text;
    END IF;
    IF vSource !~ 'exception\s+when\s+sqlstate\s+''bks01''' THEN
        vDefects := vDefects || 'não tem o bloco que desfaz o efeito na recusa'::text;
    END IF;
    IF vSource !~ '''validate''' OR vSource !~ '''prepare''' OR (pMode = 'TwoPhase' AND (vSource !~ '''confirm''' OR vSource !~ '''undo''')) THEN
        vDefects := vDefects || 'não trata todas as ações do modo dela'::text;
    END IF;
    RETURN vDefects;
END $$;

-- As linhas correntes com defeito de template. Roda na pipeline, porque CREATE OR REPLACE muda a procedure depois do registro.
CREATE OR REPLACE FUNCTION bks.fcnCatalogDefects()
RETURNS TABLE (code integer, version integer, procedureName text, defects text[])
LANGUAGE sql
STABLE
AS $$
    SELECT c.code, c.version, c.procedureName, d.defects
    FROM bks.transactionCatalog AS c
    CROSS JOIN LATERAL (SELECT bks.fcnProcedureDefects(c.procedureName, c.mode) AS defects) AS d
    WHERE c.isCurrent AND c.mode <> 'Query' AND cardinality(d.defects) > 0;
$$;

-- Registra uma versão. A gravação pede a procedure no template de seis parâmetros, sem defeito; a consulta, a de quatro.
-- A versão 1 já entra corrente; da 2 em diante, só depois de bks.spxCatalogActivate. pReverses diz qual código a transação estorna.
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
    vStored  bks.transactionCatalog;
    vDefects text[];
BEGIN
    IF pProcedure IS NULL OR pContract IS DISTINCT FROM 'BKS' THEN
        RAISE EXCEPTION 'bks.spxCatalogRegister: % pede uma procedure no contrato BKS', pCode USING ERRCODE = '22023';
    END IF;
    IF pMode = 'Query' AND NOT EXISTS (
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
    IF pMode <> 'Query' THEN
        vDefects := bks.fcnProcedureDefects(pProcedure, pMode);
        IF cardinality(vDefects) > 0 THEN
            RAISE EXCEPTION 'bks.spxCatalogRegister: % não segue o template: %', pProcedure, array_to_string(vDefects, '; ')
                USING ERRCODE = '42883';
        END IF;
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
