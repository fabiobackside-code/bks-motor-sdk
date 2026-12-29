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
