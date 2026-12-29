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

CALL bks.spxCatalogRegister(1001, 'WALLET.DEPOSIT', 1, 'SinglePhase', 'wallet.sptDeposit',
    bks.fcnLayout('account text(20), amount decimal'), bks.fcnLayout('balance decimal'));
CALL bks.spxCatalogRegister(1002, 'WALLET.BALANCE', 1, 'Query', 'wallet.sptBalance',
    bks.fcnLayout('account text(20)'), bks.fcnLayout('balance decimal, blocked decimal'));
CALL bks.spxCatalogRegister(1003, 'CARD.PAYMENT', 1, 'TwoPhase', 'wallet.sptCardPayment',
    bks.fcnLayout('account text(20), amount decimal, acquirerCode text(20) optional, reason text(40) optional'),
    bks.fcnLayout('balance decimal, blocked decimal, phase text'), pRequiresCode => true);
CALL bks.spxCatalogRegister(1004, 'WALLET.DEPOSIT.REVERSE', 1, 'SinglePhase', 'wallet.sptDepositReverse',
    bks.fcnLayout('reason text(40) optional'), bks.fcnLayout('balance decimal, reverses integer'), pReverses => 1001);
