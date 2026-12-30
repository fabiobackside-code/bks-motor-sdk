DROP PROCEDURE IF EXISTS bks.spxTransactionRegister(text, text, text, text, text, integer, jsonb, jsonb, jsonb, bigint, text, bigint, jsonb, jsonb);
DROP PROCEDURE IF EXISTS bks.spxTransactionRegister(text, text, text, text, text, integer, jsonb, jsonb, jsonb, bigint, text, text, bigint, jsonb, jsonb);

DROP PROCEDURE IF EXISTS bks.spxTransactionDecide(text, bigint, jsonb, text, text, boolean, jsonb);
DROP PROCEDURE IF EXISTS bks.spxTransactionConclude(text, bigint, text, text, jsonb, jsonb, jsonb);

-- Etapa [30]: grava log e chave numa linha só. A mesma chave em andamento espera a primeira terminar.
-- pOutcome: Registered, Stale (o catálogo mudou), Conflict (chave de outro pedido), o status gravado no reenvio,
-- ou, no estorno, OriginalNotFound, OriginalNotConfirmed e AlreadyReversed.
CREATE OR REPLACE PROCEDURE bks.spxTransactionRegister(
    pTenantId text, pUserId text, pChannel text, pIdempotencyKey text, pCode integer, pTag text, pVersion integer, pContext jsonb, pInput jsonb,
    pCompletedInput jsonb, pReversesAuthorizationCode bigint, pSensitiveDigest text,
    INOUT pOutcome text, INOUT pAuthorizationCode bigint, INOUT pOutput jsonb, INOUT pError jsonb)
LANGUAGE plpgsql
AS $$
DECLARE
    vStored   bks.transactionLog;
    vReverses integer;
BEGIN
    IF pReversesAuthorizationCode IS NOT NULL THEN
        SELECT c.reverses INTO vReverses FROM bks.transactionCatalog AS c WHERE c.code = pCode AND c.version = pVersion;
        SELECT * INTO vStored FROM bks.transactionLog AS l WHERE l.tenantId = pTenantId AND l.authorizationCode = pReversesAuthorizationCode;
        IF NOT FOUND OR vStored.transactionCode IS DISTINCT FROM vReverses THEN
            pOutcome := 'OriginalNotFound';
            RETURN;
        END IF;
        IF vStored.status <> 'Succeeded' THEN
            pOutcome := 'OriginalNotConfirmed';
            RETURN;
        END IF;
    END IF;

    BEGIN
        INSERT INTO bks.transactionLog
            (tenantId, channel, idempotencyKey, userId, transactionCode, transactionTag, version, status, context, input, completedInput, reversesAuthorizationCode,
             sensitiveDigest)
        VALUES (pTenantId, pChannel, pIdempotencyKey, pUserId, pCode, pTag, pVersion, 'Running', pContext, pInput, pCompletedInput, pReversesAuthorizationCode,
                pSensitiveDigest)
        ON CONFLICT ON CONSTRAINT uxTransactionLogKey DO NOTHING
        RETURNING authorizationCode INTO pAuthorizationCode;
    EXCEPTION WHEN unique_violation THEN
        pOutcome := 'AlreadyReversed';
        RETURN;
    END;

    IF pAuthorizationCode IS NOT NULL THEN
        pOutcome := CASE WHEN EXISTS (
            SELECT 1 FROM bks.transactionCatalog AS c WHERE c.code = pCode AND c.version = pVersion AND c.isCurrent)
            THEN 'Registered' ELSE 'Stale' END;
        RETURN;
    END IF;

    SELECT * INTO vStored FROM bks.transactionLog AS l
    WHERE l.tenantId = pTenantId AND l.channel = pChannel AND l.idempotencyKey = pIdempotencyKey;

    IF vStored.transactionCode <> pCode OR vStored.userId <> pUserId OR vStored.input <> pInput
        OR vStored.reversesAuthorizationCode IS DISTINCT FROM pReversesAuthorizationCode
        OR vStored.sensitiveDigest IS DISTINCT FROM pSensitiveDigest THEN
        pOutcome := 'Conflict';
        RETURN;
    END IF;

    pOutcome := vStored.status;
    pAuthorizationCode := vStored.authorizationCode;
    pOutput := vStored.output;
    pError := vStored.error;
END $$;

-- Conclui o registro: Refused com erro, Prepared quando pPrepare, senão Succeeded.
CREATE OR REPLACE PROCEDURE bks.spxTransactionFinish(pTenantId text, pAuthorizationCode bigint, pOutput jsonb, pError jsonb, pPrepare boolean)
LANGUAGE plpgsql
AS $$
BEGIN
    UPDATE bks.transactionLog AS l
    SET status = CASE WHEN pError IS NOT NULL THEN 'Refused' WHEN pPrepare THEN 'Prepared' ELSE 'Succeeded' END,
        output = pOutput, error = pError, finishedAt = clock_timestamp()
    WHERE l.tenantId = pTenantId AND l.authorizationCode = pAuthorizationCode AND l.status = 'Running';
    IF NOT FOUND THEN
        RAISE EXCEPTION 'bks.spxTransactionFinish: transação % não está em andamento', pAuthorizationCode USING ERRCODE = '22023';
    END IF;
END $$;

-- Trava a linha para a decisão e devolve o estado dela. pSameInput diz se a decisão já gravada teve esta entrada,
-- o mesmo resumo do campo sensível e o mesmo usuário.
CREATE OR REPLACE PROCEDURE bks.spxTransactionDecide(
    pTenantId text, pAuthorizationCode bigint, pUserId text, pInput jsonb, pSensitiveDigest text,
    INOUT pStatus text, INOUT pDecision text, INOUT pSameInput boolean, INOUT pDecisionOutput jsonb)
LANGUAGE plpgsql
AS $$
BEGIN
    SELECT l.status, l.decision,
           l.decisionInput = pInput AND l.decidedBy = pUserId AND l.decisionSensitiveDigest IS NOT DISTINCT FROM pSensitiveDigest,
           l.decisionOutput
    INTO pStatus, pDecision, pSameInput, pDecisionOutput
    FROM bks.transactionLog AS l
    WHERE l.tenantId = pTenantId AND l.authorizationCode = pAuthorizationCode
    FOR UPDATE;

    IF pStatus = 'Prepared' THEN
        INSERT INTO bks.transactionDecisionMark (authorizationCode) VALUES (pAuthorizationCode);
    END IF;
END $$;

-- Grava a decisão na preparada travada por bks.spxTransactionDecide. Sem a marca, a trava se perdeu e nada é gravado.
CREATE OR REPLACE PROCEDURE bks.spxTransactionConclude(
    pTenantId text, pAuthorizationCode bigint, pDecision text, pUserId text, pContext jsonb, pInput jsonb, pOutput jsonb,
    pSensitiveDigest text)
LANGUAGE plpgsql
AS $$
BEGIN
    DELETE FROM bks.transactionDecisionMark AS m WHERE m.authorizationCode = pAuthorizationCode;
    IF NOT FOUND THEN
        RAISE EXCEPTION 'bks.spxTransactionConclude: transação % não está em decisão', pAuthorizationCode USING ERRCODE = '22023';
    END IF;

    UPDATE bks.transactionLog AS l
    SET status = CASE pDecision WHEN 'Confirm' THEN 'Succeeded' ELSE 'Undone' END,
        decision = pDecision, decidedBy = pUserId, decidedAt = clock_timestamp(),
        decisionContext = pContext, decisionInput = pInput, decisionOutput = pOutput, decisionSensitiveDigest = pSensitiveDigest
    WHERE l.tenantId = pTenantId AND l.authorizationCode = pAuthorizationCode AND l.status = 'Prepared';
    IF NOT FOUND THEN
        RAISE EXCEPTION 'bks.spxTransactionConclude: transação % não está preparada', pAuthorizationCode USING ERRCODE = '22023';
    END IF;
END $$;

-- A transação no banco: a procedure de negócio chama bks.spxTransactionOpen, faz o efeito, chama
-- bks.spxTransactionClose e comita. As procedures acima atendem quem ainda roda a forma em que o motor abre e comita.

-- As cinco chamadas da máquina de estados: as ações e os estados que cada uma admite.
CREATE OR REPLACE FUNCTION bks.fcnFlowFits(pHeader jsonb)
RETURNS boolean
LANGUAGE sql
IMMUTABLE
AS $$
    SELECT coalesce(CASE pHeader->>'phase'
        WHEN 'Validate' THEN pHeader->'actions' = '["Validate"]' AND pHeader->>'toStatus' IS NULL
        WHEN 'Single'   THEN pHeader->'actions' = '["Validate","Prepare","Confirm"]' AND pHeader->>'toStatus' = 'Succeeded'
        WHEN 'Prepare'  THEN pHeader->'actions' = '["Validate","Prepare"]' AND pHeader->>'toStatus' = 'Prepared'
        WHEN 'Confirm'  THEN pHeader->'actions' = '["Confirm"]' AND pHeader->>'fromStatus' = 'Prepared' AND pHeader->>'toStatus' = 'Succeeded'
        WHEN 'Undo'     THEN pHeader->'actions' = '["Undo"]' AND pHeader->>'fromStatus' = 'Prepared' AND pHeader->>'toStatus' = 'Undone'
    END, false);
$$;

-- Quantas marcas x-sensitive o filtro alcança por properties e items. Campo marcado sai inteiro, com as marcas de dentro.
CREATE OR REPLACE FUNCTION bks.fcnSensitiveReached(pLayout jsonb)
RETURNS integer
LANGUAGE plpgsql
IMMUTABLE
AS $$
DECLARE
    vRule  jsonb;
    vTotal integer := 0;
BEGIN
    IF jsonb_typeof(pLayout) <> 'object' THEN
        RETURN 0;
    END IF;
    IF jsonb_typeof(pLayout->'properties') = 'object' THEN
        FOR vRule IN SELECT f.rule FROM jsonb_each(pLayout->'properties') AS f(name, rule) LOOP
            vTotal := vTotal + CASE WHEN (vRule->'x-sensitive') = 'true'
                THEN (SELECT count(*) FROM jsonb_path_query(vRule, 'strict $.** ? (@."x-sensitive" == true)') AS m(node))::integer
                ELSE bks.fcnSensitiveReached(vRule) END;
        END LOOP;
    END IF;
    IF jsonb_typeof(pLayout->'items') = 'object' THEN
        vTotal := vTotal + bks.fcnSensitiveReached(pLayout->'items');
    END IF;
    RETURN vTotal;
END $$;

-- Tira os campos marcados com x-sensitive, em qualquer nível de objeto ou lista.
-- Recusa referência, que o filtro não resolve, e marca fora do alcance dele: o campo iria para o log.
CREATE OR REPLACE FUNCTION bks.fcnWithoutSensitive(pLayout jsonb, pJson jsonb)
RETURNS jsonb
LANGUAGE plpgsql
IMMUTABLE
AS $$
DECLARE
    vName  text;
    vRule  jsonb;
    vItems jsonb;
BEGIN
    IF jsonb_path_exists(pLayout, 'strict $.** ? (exists(@."$ref") || exists(@."$dynamicRef") || exists(@."$recursiveRef"))')
        OR (SELECT count(*) FROM jsonb_path_query(pLayout, 'strict $.** ? (@."x-sensitive" == true)') AS m(node))
           <> bks.fcnSensitiveReached(pLayout) THEN
        RAISE EXCEPTION 'bks.fcnWithoutSensitive: o layout marca campo sensível fora de properties e items, onde o filtro não chega' USING ERRCODE = '0A000';
    END IF;
    IF jsonb_typeof(pJson) = 'object' THEN
        FOR vName, vRule IN SELECT f.name, f.rule FROM jsonb_each(coalesce(pLayout->'properties', '{}')) AS f(name, rule) LOOP
            CONTINUE WHEN NOT pJson ? vName;
            IF (vRule->'x-sensitive') = 'true' THEN
                pJson := pJson - vName;
            ELSE
                pJson := jsonb_set(pJson, ARRAY[vName], bks.fcnWithoutSensitive(vRule, pJson->vName));
            END IF;
        END LOOP;
    ELSIF jsonb_typeof(pJson) = 'array' AND pLayout ? 'items' THEN
        SELECT coalesce(jsonb_agg(bks.fcnWithoutSensitive(pLayout->'items', i.value) ORDER BY i.ordinality), '[]') INTO vItems
        FROM jsonb_array_elements(pJson) WITH ORDINALITY AS i;
        pJson := vItems;
    END IF;
    RETURN pJson;
END $$;

-- Confere a chave e abre o estado. outcome Run manda fazer o efeito; qualquer outro valor já é a resposta.
-- Na decisão, trava a preparada; na validação, põe a transação em somente leitura e não grava nada.
CREATE OR REPLACE PROCEDURE bks.spxTransactionOpen(
    pHeader jsonb, pRequest jsonb, INOUT pState jsonb, INOUT pOutput jsonb, INOUT pError jsonb)
LANGUAGE plpgsql
AS $$
DECLARE
    vTenant   text    := pHeader->>'tenantId';
    vCode     integer := (pHeader->>'transactionCode')::integer;
    vVersion  integer := (pHeader->>'version')::integer;
    vPhase    text    := pHeader->>'phase';
    vDecision text    := CASE WHEN pHeader->>'phase' IN ('Confirm', 'Undo') THEN pHeader->>'phase' END;
    vNumber   bigint  := (pHeader->>'authorizationCode')::bigint;
    vReverses bigint  := (pHeader->>'reversesAuthorizationCode')::bigint;
    vCatalog  bks.transactionCatalog;
    vStored   bks.transactionLog;
    vSame     boolean;
BEGIN
    pOutput := NULL;
    pError := NULL;
    SELECT * INTO vCatalog FROM bks.transactionCatalog AS c WHERE c.code = vCode AND c.version = vVersion;
    PERFORM set_config('lock_timeout', coalesce(vCatalog.timeoutSeconds, 30) || 's', true);

    IF NOT bks.fcnFlowFits(pHeader) THEN
        RAISE EXCEPTION 'bks.spxTransactionOpen: ações ou estados não combinam com a chamada %', vPhase USING ERRCODE = 'BKS09';
    END IF;
    IF vPhase = 'Prepare' AND vCatalog.mode IS DISTINCT FROM 'TwoPhase' THEN
        RAISE EXCEPTION 'bks.spxTransactionOpen: a transação % não é de duas fases e não pode ficar preparada', vCode USING ERRCODE = 'BKS09';
    END IF;

    IF vPhase = 'Validate' THEN
        IF NOT coalesce(vCatalog.isCurrent, false) THEN
            pState := jsonb_build_object('outcome', 'Stale');
            RETURN;
        END IF;
        PERFORM set_config('transaction_read_only', 'on', true);
        pState := jsonb_build_object('outcome', 'Run');
        RETURN;
    END IF;

    IF vDecision IS NOT NULL THEN
        SELECT * INTO vStored FROM bks.transactionLog AS l
        WHERE l.tenantId = vTenant AND l.authorizationCode = vNumber AND l.transactionCode = vCode
        FOR UPDATE;
        IF NOT FOUND THEN
            pState := jsonb_build_object('outcome', 'NotFound');
            RETURN;
        END IF;
        IF vStored.status = pHeader->>'fromStatus' THEN
            INSERT INTO bks.transactionDecisionMark (authorizationCode) VALUES (vNumber);
            pState := jsonb_build_object('outcome', 'Run', 'status', vStored.status, 'authorizationCode', vNumber);
            RETURN;
        END IF;
        vSame := vStored.decisionInput = pRequest->'input' AND vStored.decidedBy = pHeader->>'userId'
             AND vStored.decisionSensitiveDigest IS NOT DISTINCT FROM pRequest->>'sensitiveDigest';
        pState := jsonb_build_object('status', vStored.status, 'authorizationCode', vNumber, 'outcome', CASE
            WHEN vStored.decision IS NULL THEN 'NotPrepared'
            WHEN vStored.decision <> vDecision THEN 'AlreadyDecided'
            WHEN vSame THEN 'Replay'
            ELSE 'Conflict' END);
        IF pState->>'outcome' = 'Replay' THEN
            pOutput := vStored.decisionOutput;
        END IF;
        RETURN;
    END IF;

    IF vReverses IS NOT NULL THEN
        SELECT * INTO vStored FROM bks.transactionLog AS l WHERE l.tenantId = vTenant AND l.authorizationCode = vReverses;
        IF NOT FOUND OR vStored.transactionCode IS DISTINCT FROM vCatalog.reverses THEN
            pState := jsonb_build_object('outcome', 'OriginalNotFound');
            RETURN;
        END IF;
        IF vStored.status <> 'Succeeded' THEN
            pState := jsonb_build_object('outcome', 'OriginalNotConfirmed');
            RETURN;
        END IF;
    END IF;

    -- O catálogo mudou e a chave é nova: nada é gravado e o motor relê a linha.
    IF NOT coalesce(vCatalog.isCurrent, false) AND NOT EXISTS (
        SELECT 1 FROM bks.transactionLog AS l
        WHERE l.tenantId = vTenant AND l.channel = pHeader->>'channel' AND l.idempotencyKey = pHeader->>'idempotencyKey') THEN
        pState := jsonb_build_object('outcome', 'Stale');
        RETURN;
    END IF;

    BEGIN
        INSERT INTO bks.transactionLog
            (tenantId, channel, idempotencyKey, userId, transactionCode, transactionTag, version, status, context, input, completedInput,
             reversesAuthorizationCode, sensitiveDigest)
        VALUES (vTenant, pHeader->>'channel', pHeader->>'idempotencyKey', pHeader->>'userId', vCode, pHeader->>'transactionTag', vVersion,
                'Running', pHeader - 'custom', pRequest->'input', nullif(pRequest->'completedInput', 'null'), vReverses, pRequest->>'sensitiveDigest')
        ON CONFLICT ON CONSTRAINT uxTransactionLogKey DO NOTHING
        RETURNING authorizationCode INTO vNumber;
    EXCEPTION WHEN unique_violation THEN
        pState := jsonb_build_object('outcome', 'AlreadyReversed');
        RETURN;
    END;

    IF vNumber IS NOT NULL THEN
        pState := jsonb_build_object('outcome', 'Run', 'status', 'Running', 'authorizationCode', vNumber);
        RETURN;
    END IF;

    SELECT * INTO vStored FROM bks.transactionLog AS l
    WHERE l.tenantId = vTenant AND l.channel = pHeader->>'channel' AND l.idempotencyKey = pHeader->>'idempotencyKey';
    IF vStored.transactionCode <> vCode OR vStored.userId <> pHeader->>'userId' OR vStored.input <> pRequest->'input'
        OR vStored.context->>'phase' <> vPhase
        OR vStored.reversesAuthorizationCode IS DISTINCT FROM vReverses
        OR vStored.sensitiveDigest IS DISTINCT FROM pRequest->>'sensitiveDigest' THEN
        pState := jsonb_build_object('outcome', 'Conflict');
        RETURN;
    END IF;
    pState := jsonb_build_object('outcome', 'Replay', 'status', vStored.status, 'authorizationCode', vStored.authorizationCode);
    pOutput := vStored.output;
    pError := vStored.error;
END $$;

-- Fecha o estado, na mesma transação do efeito. Saída ou recusa fora do contrato levanta erro e desfaz tudo.
CREATE OR REPLACE PROCEDURE bks.spxTransactionClose(
    pHeader jsonb, pRequest jsonb, INOUT pState jsonb, INOUT pOutput jsonb, INOUT pError jsonb)
LANGUAGE plpgsql
AS $$
DECLARE
    vPhase   text   := pHeader->>'phase';
    vNumber  bigint := (pState->>'authorizationCode')::bigint;
    vCatalog bks.transactionCatalog;
    vSafe    jsonb;
    vStatus  text;
BEGIN
    IF coalesce(pState->>'outcome', '') NOT IN ('Run', 'Refused') THEN
        RAISE EXCEPTION 'bks.spxTransactionClose: o estado não foi aberto para execução' USING ERRCODE = 'BKS09';
    END IF;
    -- Só o bloco EXCEPTION põe Refused: a recusa sem ele deixaria o efeito gravado.
    IF (pError IS NOT NULL) <> (pState->>'outcome' = 'Refused') THEN
        RAISE EXCEPTION 'bks.spxTransactionClose: a recusa não passou pelo bloco que desfaz o efeito' USING ERRCODE = 'BKS08';
    END IF;
    SELECT * INTO vCatalog FROM bks.transactionCatalog AS c
    WHERE c.code = (pHeader->>'transactionCode')::integer AND c.version = (pHeader->>'version')::integer;

    IF pError IS NOT NULL THEN
        IF NOT coalesce(jsonb_typeof(pError->'code') = 'number' AND (pError->>'code')::numeric BETWEEN 61000 AND 69999
            AND btrim(pError->>'tag') <> '' AND btrim(pError->>'description') <> '', false) THEN
            RAISE EXCEPTION 'bks.spxTransactionClose: recusa fora do contrato' USING ERRCODE = 'BKS07';
        END IF;
        pOutput := NULL;
        pError := jsonb_strip_nulls(jsonb_build_object('code', (pError->>'code')::integer, 'tag', pError->>'tag', 'kind', 'Business',
            'description', pError->>'description', 'field', pError->>'field', 'source', vCatalog.procedureName));
    ELSE
        IF vPhase = 'Validate' THEN
            pOutput := coalesce(pOutput, '{}');
        END IF;
        IF jsonb_typeof(pOutput) IS DISTINCT FROM 'object' THEN
            RAISE EXCEPTION 'bks.spxTransactionClose: a saída precisa ser um objeto JSON' USING ERRCODE = 'BKS10';
        END IF;
        vSafe := bks.fcnWithoutSensitive(vCatalog.outputLayout, pOutput);
    END IF;

    IF vPhase = 'Validate' THEN
        pState := jsonb_build_object('outcome', 'Done', 'status', CASE WHEN pError IS NULL THEN 'Valid' ELSE 'Refused' END);
        RETURN;
    END IF;

    IF vPhase IN ('Confirm', 'Undo') THEN
        DELETE FROM bks.transactionDecisionMark AS m WHERE m.authorizationCode = vNumber;
        vStatus := CASE WHEN pError IS NOT NULL THEN pHeader->>'fromStatus' ELSE pHeader->>'toStatus' END;
        IF pError IS NULL THEN
            UPDATE bks.transactionLog AS l
            SET status = vStatus, decision = vPhase, decidedBy = pHeader->>'userId', decidedAt = clock_timestamp(),
                decisionContext = pHeader - 'custom', decisionInput = pRequest->'input', decisionOutput = vSafe,
                decisionSensitiveDigest = pRequest->>'sensitiveDigest'
            WHERE l.tenantId = pHeader->>'tenantId' AND l.authorizationCode = vNumber AND l.status = 'Prepared';
        END IF;
    ELSE
        vStatus := CASE WHEN pError IS NOT NULL THEN 'Refused' ELSE pHeader->>'toStatus' END;
        UPDATE bks.transactionLog AS l
        SET status = vStatus, output = vSafe, error = pError, finishedAt = clock_timestamp()
        WHERE l.tenantId = pHeader->>'tenantId' AND l.authorizationCode = vNumber AND l.status = 'Running';
    END IF;
    pState := jsonb_build_object('outcome', 'Done', 'status', vStatus, 'authorizationCode', vNumber);
END $$;

-- Consulta em somente leitura, sem chave e sem estado, numa CALL só.
CREATE OR REPLACE PROCEDURE bks.spxQueryRun(pHeader jsonb, pPayload jsonb, INOUT pOutput jsonb, INOUT pError jsonb)
LANGUAGE plpgsql
AS $$
DECLARE
    vProcedure text;
BEGIN
    SET TRANSACTION READ ONLY;
    SELECT c.procedureName INTO vProcedure FROM bks.transactionCatalog AS c
    WHERE c.code = (pHeader->>'transactionCode')::integer AND c.version = (pHeader->>'version')::integer AND c.mode = 'Query';
    IF vProcedure IS NULL THEN
        RAISE EXCEPTION 'bks.spxQueryRun: % versão % não é consulta no catálogo', pHeader->>'transactionCode', pHeader->>'version' USING ERRCODE = '22023';
    END IF;
    EXECUTE format('CALL %s($1, $2, $3, $4)', vProcedure) INTO pOutput, pError USING pHeader, pPayload, NULL::jsonb, NULL::jsonb;
END $$;
