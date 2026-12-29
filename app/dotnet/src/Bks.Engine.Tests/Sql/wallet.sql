CREATE SCHEMA wallet;
CREATE TABLE wallet.account (tenantId text, number text, balance numeric NOT NULL, blocked numeric NOT NULL DEFAULT 0, PRIMARY KEY (tenantId, number));

CREATE PROCEDURE wallet.sptDeposit(pHeader jsonb, pPayload jsonb, INOUT pOutput jsonb, INOUT pError jsonb)
LANGUAGE plpgsql AS $$
DECLARE vBalance numeric;
BEGIN
    UPDATE wallet.account SET balance = balance + (pPayload->>'amount')::numeric
    WHERE tenantId = pHeader->>'tenantId' AND number = pPayload->>'account'
    RETURNING balance INTO vBalance;
    IF NOT FOUND THEN
        pError := '{"code":61001,"tag":"ACCOUNT.NOTFOUND","description":"Conta não encontrada."}';
        RETURN;
    END IF;
    IF (pPayload->>'amount')::numeric > 1000 THEN
        pError := '{"code":61002,"tag":"AMOUNT.LIMIT","description":"Valor acima do limite."}';
        RETURN;
    END IF;
    IF (pPayload->>'amount')::numeric = 13 THEN
        RAISE EXCEPTION 'falha com dado sigiloso %', pPayload;
    END IF;
    IF (pPayload->>'amount')::numeric = 14 THEN
        PERFORM pg_terminate_backend(pg_backend_pid());
    END IF;
    IF (pPayload->>'amount')::numeric = 15 THEN
        PERFORM pg_sleep(3);
    END IF;
    IF (pPayload->>'amount')::numeric = 16 THEN
        pError := '{"tag":"NO.CODE","description":"Sem código."}';
        RETURN;
    END IF;
    IF (pPayload->>'amount')::numeric = 17 THEN
        pError := '{"code":60500,"tag":"ENGINE.RANGE","description":"Código da faixa do motor."}';
        RETURN;
    END IF;
    IF (pPayload->>'amount')::numeric = 18 THEN
        pError := '{"code":"61009","tag":"TEXT.CODE","description":"Código em texto."}';
        RETURN;
    END IF;
    IF (pPayload->>'amount')::numeric = 19 THEN
        PERFORM 1 / 0;
    END IF;
    pOutput := jsonb_build_object('balance', vBalance);
END $$;

-- A versão 2 dobra o valor, para o teste ver qual procedure rodou.
CREATE PROCEDURE wallet.sptDepositDouble(pHeader jsonb, pPayload jsonb, INOUT pOutput jsonb, INOUT pError jsonb)
LANGUAGE plpgsql AS $$
BEGIN
    CALL wallet.sptDeposit(pHeader, pPayload || jsonb_build_object('amount', (pPayload->>'amount')::numeric * 2), pOutput, pError);
END $$;

CREATE PROCEDURE wallet.sptBalance(pHeader jsonb, pPayload jsonb, INOUT pOutput jsonb, INOUT pError jsonb)
LANGUAGE plpgsql AS $$
BEGIN
    SELECT jsonb_build_object('balance', balance) INTO pOutput FROM wallet.account
    WHERE tenantId = pHeader->>'tenantId' AND number = pPayload->>'account';
END $$;

CREATE PROCEDURE wallet.sptWrong(pPayload jsonb) LANGUAGE plpgsql AS $$ BEGIN END $$;

-- Procedure antiga, com outra assinatura e nomes com sublinhado: o contrato do cliente a atende sem mudança.
CREATE PROCEDURE wallet.old_deposit(p_empresa varchar, p_conta varchar, p_valor numeric, INOUT p_saldo numeric, INOUT p_retorno smallint)
LANGUAGE plpgsql AS $$
BEGIN
    UPDATE wallet.account SET balance = balance + p_valor WHERE tenantId = p_empresa AND number = p_conta RETURNING balance INTO p_saldo;
    p_retorno := CASE WHEN NOT FOUND THEN 7 WHEN p_valor > 1000 THEN 9 ELSE 0 END;
END $$;

CREATE PROCEDURE wallet.old_commit(p_empresa varchar, p_conta varchar, p_valor numeric, INOUT p_saldo numeric, INOUT p_retorno smallint)
LANGUAGE plpgsql AS $$
BEGIN
    UPDATE wallet.account SET balance = balance + p_valor WHERE tenantId = p_empresa AND number = p_conta;
    COMMIT;
END $$;

-- Duas fases: a preparação bloqueia o valor, a confirmação o debita e o desfazimento o libera. Confirmar 77 é recusado.
-- Na decisão, o valor vem do log da preparação, e não da entrada nova.
CREATE PROCEDURE wallet.sptReserve(pHeader jsonb, pPayload jsonb, INOUT pOutput jsonb, INOUT pError jsonb)
LANGUAGE plpgsql AS $$
DECLARE
    vAmount numeric := (pPayload->>'amount')::numeric;
    vAccount wallet.account;
BEGIN
    IF pHeader->>'phase' <> 'Prepare' THEN
        SELECT (l.input->>'amount')::numeric INTO vAmount FROM bks.transactionLog AS l
        WHERE l.tenantId = pHeader->>'tenantId' AND l.authorizationCode = (pHeader->>'authorizationCode')::bigint;
    END IF;
    IF pHeader->>'phase' = 'Prepare' THEN
        UPDATE wallet.account SET blocked = blocked + vAmount
        WHERE tenantId = pHeader->>'tenantId' AND number = pPayload->>'account' AND balance - blocked >= vAmount
        RETURNING * INTO vAccount;
        IF NOT FOUND THEN
            pError := '{"code":61003,"tag":"BALANCE.INSUFFICIENT","description":"Saldo insuficiente."}';
            RETURN;
        END IF;
    ELSIF pHeader->>'phase' = 'Confirm' THEN
        IF vAmount = 77 THEN
            pError := '{"code":61004,"tag":"CONFIRM.REFUSED","description":"Confirmação recusada."}';
            RETURN;
        END IF;
        UPDATE wallet.account SET balance = balance - vAmount, blocked = blocked - vAmount
        WHERE tenantId = pHeader->>'tenantId' AND number = pPayload->>'account' RETURNING * INTO vAccount;
    ELSE
        UPDATE wallet.account SET blocked = blocked - vAmount
        WHERE tenantId = pHeader->>'tenantId' AND number = pPayload->>'account' RETURNING * INTO vAccount;
    END IF;
    pOutput := jsonb_build_object('balance', vAccount.balance, 'blocked', vAccount.blocked, 'phase', pHeader->>'phase');
END $$;

-- Estorno do depósito: lê o valor da original no log. O motivo "no" é recusado.
CREATE PROCEDURE wallet.sptDepositReverse(pHeader jsonb, pPayload jsonb, INOUT pOutput jsonb, INOUT pError jsonb)
LANGUAGE plpgsql AS $$
DECLARE
    vOriginal bks.transactionLog;
    vBalance numeric;
BEGIN
    IF pPayload->>'reason' = 'no' THEN
        pError := '{"code":61005,"tag":"REVERSAL.REFUSED","description":"Estorno recusado."}';
        RETURN;
    END IF;
    SELECT * INTO vOriginal FROM bks.transactionLog
    WHERE tenantId = pHeader->>'tenantId' AND authorizationCode = (pHeader->>'reversesAuthorizationCode')::bigint;
    UPDATE wallet.account SET balance = balance - (vOriginal.input->>'amount')::numeric
    WHERE tenantId = pHeader->>'tenantId' AND number = vOriginal.input->>'account'
    RETURNING balance INTO vBalance;
    pOutput := jsonb_build_object('balance', vBalance, 'reverses', (pHeader->>'reversesAuthorizationCode')::bigint);
END $$;

-- O limite do dia que o processamento em código dos testes soma na preparação e subtrai no desfazimento.
CREATE TABLE wallet.daily (tenantId text PRIMARY KEY, used numeric NOT NULL);

-- Grava e devolve uma lista no lugar do objeto de saída.
CREATE PROCEDURE wallet.sptList(pHeader jsonb, pPayload jsonb, INOUT pOutput jsonb, INOUT pError jsonb)
LANGUAGE plpgsql AS $$
BEGIN
    IF pHeader->>'phase' <> 'Query' THEN
        UPDATE wallet.account SET balance = balance + 1 WHERE tenantId = pHeader->>'tenantId';
    END IF;
    pOutput := '[1]';
END $$;

-- Devolve o cabeçalho recebido, para o teste ver o contexto que a procedure recebe.
CREATE PROCEDURE wallet.sptEcho(pHeader jsonb, pPayload jsonb, INOUT pOutput jsonb, INOUT pError jsonb)
LANGUAGE plpgsql AS $$
BEGIN
    pOutput := jsonb_build_object('header', pHeader);
END $$;
