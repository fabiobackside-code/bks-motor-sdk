-- Carteira de exemplo da API de teste manual. Roda depois dos scripts do motor.
CREATE SCHEMA IF NOT EXISTS wallet;

CREATE TABLE IF NOT EXISTS wallet.account (
    tenantId text    NOT NULL,
    number   text    NOT NULL,
    balance  numeric NOT NULL,
    blocked  numeric NOT NULL DEFAULT 0,
    CONSTRAINT pkAccount PRIMARY KEY (tenantId, number)
);

INSERT INTO wallet.account (tenantId, number, balance) VALUES ('banco1', '001', 1000), ('banco1', '002', 50), ('banco2', '001', 300)
ON CONFLICT ON CONSTRAINT pkAccount DO NOTHING;

-- Depósito em fase única. Valor menor ou igual a zero, ou acima de 10000, é recusa de negócio.
CREATE OR REPLACE PROCEDURE wallet.sptDeposit(pHeader jsonb, pPayload jsonb, INOUT pOutput jsonb, INOUT pError jsonb)
LANGUAGE plpgsql AS $$
DECLARE
    vBalance numeric;
BEGIN
    IF (pPayload->>'amount')::numeric <= 0 THEN
        pError := '{"code":61006,"tag":"AMOUNT.INVALID","description":"O valor precisa ser maior que zero.","field":"amount"}';
        RETURN;
    END IF;
    IF (pPayload->>'amount')::numeric > 10000 THEN
        pError := '{"code":61001,"tag":"AMOUNT.LIMIT","description":"Valor acima do limite do depósito."}';
        RETURN;
    END IF;
    UPDATE wallet.account SET balance = balance + (pPayload->>'amount')::numeric
    WHERE tenantId = pHeader->>'tenantId' AND number = pPayload->>'account'
    RETURNING balance INTO vBalance;
    IF NOT FOUND THEN
        pError := '{"code":61002,"tag":"ACCOUNT.NOTFOUND","description":"Conta não encontrada.","field":"account"}';
        RETURN;
    END IF;
    pOutput := jsonb_build_object('balance', vBalance);
END $$;

-- Consulta de saldo, sem log.
CREATE OR REPLACE PROCEDURE wallet.sptBalance(pHeader jsonb, pPayload jsonb, INOUT pOutput jsonb, INOUT pError jsonb)
LANGUAGE plpgsql AS $$
BEGIN
    SELECT jsonb_build_object('balance', a.balance, 'blocked', a.blocked) INTO pOutput
    FROM wallet.account AS a WHERE a.tenantId = pHeader->>'tenantId' AND a.number = pPayload->>'account';
    IF pOutput IS NULL THEN
        pError := '{"code":61002,"tag":"ACCOUNT.NOTFOUND","description":"Conta não encontrada.","field":"account"}';
    END IF;
END $$;

-- Pagamento com cartão em duas fases: a preparação bloqueia, a confirmação debita e o desfazimento libera.
-- Na decisão, o valor vem do log da preparação; o acquirerCode chega nulo na preparação e preenchido na confirmação.
CREATE OR REPLACE PROCEDURE wallet.sptCardPayment(pHeader jsonb, pPayload jsonb, INOUT pOutput jsonb, INOUT pError jsonb)
LANGUAGE plpgsql AS $$
DECLARE
    vPhase   text := pHeader->>'phase';
    vAmount  numeric := (pPayload->>'amount')::numeric;
    vAccount wallet.account;
BEGIN
    IF vPhase <> 'Prepare' THEN
        SELECT (l.input->>'amount')::numeric INTO vAmount FROM bks.transactionLog AS l
        WHERE l.tenantId = pHeader->>'tenantId' AND l.authorizationCode = (pHeader->>'authorizationCode')::bigint;
    END IF;

    IF vPhase = 'Prepare' THEN
        IF vAmount <= 0 THEN
            pError := '{"code":61006,"tag":"AMOUNT.INVALID","description":"O valor precisa ser maior que zero.","field":"amount"}';
            RETURN;
        END IF;
        UPDATE wallet.account SET blocked = blocked + vAmount
        WHERE tenantId = pHeader->>'tenantId' AND number = pPayload->>'account' AND balance - blocked >= vAmount
        RETURNING * INTO vAccount;
        IF NOT FOUND THEN
            pError := '{"code":61003,"tag":"BALANCE.INSUFFICIENT","description":"Saldo insuficiente.","field":"amount"}';
            RETURN;
        END IF;
    ELSIF vPhase = 'Confirm' THEN
        IF pPayload->>'acquirerCode' IS NULL THEN
            pError := '{"code":61004,"tag":"ACQUIRER.REQUIRED","description":"A confirmação pede o código da adquirente.","field":"acquirerCode"}';
            RETURN;
        END IF;
        UPDATE wallet.account SET balance = balance - vAmount, blocked = blocked - vAmount
        WHERE tenantId = pHeader->>'tenantId' AND number = pPayload->>'account' RETURNING * INTO vAccount;
    ELSE
        UPDATE wallet.account SET blocked = blocked - vAmount
        WHERE tenantId = pHeader->>'tenantId' AND number = pPayload->>'account' RETURNING * INTO vAccount;
    END IF;
    pOutput := jsonb_build_object('balance', vAccount.balance, 'blocked', vAccount.blocked, 'phase', vPhase);
END $$;

-- Estorno do depósito: lê a original no log pelo número de autorização que vem no cabeçalho.
CREATE OR REPLACE PROCEDURE wallet.sptDepositReverse(pHeader jsonb, pPayload jsonb, INOUT pOutput jsonb, INOUT pError jsonb)
LANGUAGE plpgsql AS $$
DECLARE
    vOriginal bks.transactionLog;
    vBalance  numeric;
BEGIN
    SELECT * INTO vOriginal FROM bks.transactionLog AS l
    WHERE l.tenantId = pHeader->>'tenantId' AND l.authorizationCode = (pHeader->>'reversesAuthorizationCode')::bigint;
    UPDATE wallet.account SET balance = balance - (vOriginal.input->>'amount')::numeric
    WHERE tenantId = pHeader->>'tenantId' AND number = vOriginal.input->>'account' AND balance >= (vOriginal.input->>'amount')::numeric
    RETURNING balance INTO vBalance;
    IF NOT FOUND THEN
        pError := '{"code":61003,"tag":"BALANCE.INSUFFICIENT","description":"Saldo insuficiente para estornar."}';
        RETURN;
    END IF;
    pOutput := jsonb_build_object('balance', vBalance, 'reverses', vOriginal.authorizationCode);
END $$;

-- As mesmas três gravações no template de seis parâmetros: a procedure abre, grava o estado e comita.
-- Validate só lê; a conferência que depende do saldo se repete em Prepare, com a linha travada.

-- Depósito, modo SinglePhase: tudo numa chamada, ou validar antes e executar depois.
CREATE OR REPLACE PROCEDURE wallet.sptDeposit(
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
            IF vActions ? 'Validate' THEN
                IF vAmount <= 0 THEN
                    pError := '{"code":61006,"tag":"AMOUNT.INVALID","description":"O valor precisa ser maior que zero.","field":"amount"}';
                ELSIF vAmount > 10000 THEN
                    pError := '{"code":61001,"tag":"AMOUNT.LIMIT","description":"Valor acima do limite do depósito."}';
                ELSIF NOT EXISTS (SELECT 1 FROM wallet.account WHERE tenantId = vTenant AND number = vNumber) THEN
                    pError := '{"code":61002,"tag":"ACCOUNT.NOTFOUND","description":"Conta não encontrada.","field":"account"}';
                END IF;
            END IF;

            IF pError IS NULL AND vActions ? 'Prepare' THEN
                UPDATE wallet.account SET balance = balance + vAmount
                WHERE tenantId = vTenant AND number = vNumber RETURNING balance INTO vBalance;
                IF NOT FOUND THEN
                    pError := '{"code":61002,"tag":"ACCOUNT.NOTFOUND","description":"Conta não encontrada.","field":"account"}';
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

-- Pagamento com cartão, modo TwoPhase: aceita os três fluxos. Na decisão, conta e valor vêm do log da preparação.
CREATE OR REPLACE PROCEDURE wallet.sptCardPayment(
    pHeader jsonb, pPayload jsonb, pRequest jsonb, INOUT pState jsonb, INOUT pOutput jsonb, INOUT pError jsonb)
LANGUAGE plpgsql AS $$
DECLARE
    vActions jsonb   := pHeader->'actions';
    vTenant  text    := pHeader->>'tenantId';
    vNumber  text    := pPayload->>'account';
    vAmount  numeric := (pPayload->>'amount')::numeric;
    vAccount wallet.account;
BEGIN
    CALL bks.spxTransactionOpen(pHeader, pRequest, pState, pOutput, pError);
    IF pState->>'outcome' = 'Run' THEN
        BEGIN
            IF pHeader->>'phase' IN ('Confirm', 'Undo') THEN
                SELECT (l.input->>'amount')::numeric, l.input->>'account' INTO vAmount, vNumber FROM bks.transactionLog AS l
                WHERE l.tenantId = vTenant AND l.authorizationCode = (pState->>'authorizationCode')::bigint;
            END IF;

            IF vActions ? 'Validate' THEN
                IF vAmount <= 0 THEN
                    pError := '{"code":61006,"tag":"AMOUNT.INVALID","description":"O valor precisa ser maior que zero.","field":"amount"}';
                ELSIF NOT EXISTS (SELECT 1 FROM wallet.account WHERE tenantId = vTenant AND number = vNumber AND balance - blocked >= vAmount) THEN
                    pError := '{"code":61003,"tag":"BALANCE.INSUFFICIENT","description":"Saldo insuficiente.","field":"amount"}';
                END IF;
            END IF;

            IF pError IS NULL AND vActions ? 'Prepare' THEN
                UPDATE wallet.account SET blocked = blocked + vAmount
                WHERE tenantId = vTenant AND number = vNumber AND balance - blocked >= vAmount RETURNING * INTO vAccount;
                IF NOT FOUND THEN
                    pError := '{"code":61003,"tag":"BALANCE.INSUFFICIENT","description":"Saldo insuficiente.","field":"amount"}';
                END IF;
                pOutput := jsonb_build_object('balance', vAccount.balance, 'blocked', vAccount.blocked, 'phase', pHeader->>'phase');
            END IF;

            IF pError IS NULL AND vActions ? 'Confirm' THEN
                IF pPayload->>'acquirerCode' IS NULL THEN
                    pError := '{"code":61004,"tag":"ACQUIRER.REQUIRED","description":"A confirmação pede o código da adquirente.","field":"acquirerCode"}';
                ELSE
                    UPDATE wallet.account SET balance = balance - vAmount, blocked = blocked - vAmount
                    WHERE tenantId = vTenant AND number = vNumber AND blocked >= vAmount RETURNING * INTO vAccount;
                    IF NOT FOUND THEN
                        RAISE EXCEPTION 'wallet.sptCardPayment: a reserva da conta não cobre o valor';
                    END IF;
                END IF;
                pOutput := jsonb_build_object('balance', vAccount.balance, 'blocked', vAccount.blocked, 'phase', pHeader->>'phase');
            END IF;

            IF vActions ? 'Undo' THEN
                UPDATE wallet.account SET blocked = blocked - vAmount
                WHERE tenantId = vTenant AND number = vNumber AND blocked >= vAmount RETURNING * INTO vAccount;
                IF NOT FOUND THEN
                    RAISE EXCEPTION 'wallet.sptCardPayment: a reserva da conta não cobre o valor';
                END IF;
                pOutput := jsonb_build_object('balance', vAccount.balance, 'blocked', vAccount.blocked, 'phase', pHeader->>'phase');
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

-- Estorno do depósito, modo SinglePhase: lê a original no log pelo número que vem no cabeçalho.
CREATE OR REPLACE PROCEDURE wallet.sptDepositReverse(
    pHeader jsonb, pPayload jsonb, pRequest jsonb, INOUT pState jsonb, INOUT pOutput jsonb, INOUT pError jsonb)
LANGUAGE plpgsql AS $$
DECLARE
    vActions  jsonb  := pHeader->'actions';
    vTenant   text   := pHeader->>'tenantId';
    vReverses bigint := (pHeader->>'reversesAuthorizationCode')::bigint;
    vOriginal bks.transactionLog;
    vBalance  numeric;
BEGIN
    CALL bks.spxTransactionOpen(pHeader, pRequest, pState, pOutput, pError);
    IF pState->>'outcome' = 'Run' THEN
        BEGIN
            IF vActions ? 'Validate' THEN
                NULL;
            END IF;

            IF pError IS NULL AND vActions ? 'Prepare' THEN
                SELECT * INTO vOriginal FROM bks.transactionLog AS l WHERE l.tenantId = vTenant AND l.authorizationCode = vReverses;
                UPDATE wallet.account SET balance = balance - (vOriginal.input->>'amount')::numeric
                WHERE tenantId = vTenant AND number = vOriginal.input->>'account' AND balance >= (vOriginal.input->>'amount')::numeric
                RETURNING balance INTO vBalance;
                IF NOT FOUND THEN
                    pError := '{"code":61003,"tag":"BALANCE.INSUFFICIENT","description":"Saldo insuficiente para estornar."}';
                END IF;
                pOutput := jsonb_build_object('balance', vBalance, 'reverses', vOriginal.authorizationCode);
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

CALL bks.spxCatalogRegister(1001, 'WALLET.DEPOSIT', 1, 'SinglePhase', 'wallet.sptDeposit',
    bks.fcnLayout('account text(20), amount decimal'), bks.fcnLayout('balance decimal'));
CALL bks.spxCatalogRegister(1002, 'WALLET.BALANCE', 1, 'Query', 'wallet.sptBalance',
    bks.fcnLayout('account text(20)'), bks.fcnLayout('balance decimal, blocked decimal'));
CALL bks.spxCatalogRegister(1003, 'CARD.PAYMENT', 1, 'TwoPhase', 'wallet.sptCardPayment',
    bks.fcnLayout('account text(20), amount decimal, acquirerCode text(20) optional, reason text(40) optional'),
    bks.fcnLayout('balance decimal, blocked decimal, phase text'), pRequiresCode => true);
CALL bks.spxCatalogRegister(1004, 'WALLET.DEPOSIT.REVERSE', 1, 'SinglePhase', 'wallet.sptDepositReverse',
    bks.fcnLayout('reason text(40) optional'), bks.fcnLayout('balance decimal, reverses integer'), pReverses => 1001);
