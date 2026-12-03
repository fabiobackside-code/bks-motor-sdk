-- Carteira: as contas, com a senha guardada só como hash bf, e os pagamentos com a reserva.
CREATE SCHEMA IF NOT EXISTS wallet;

CREATE TABLE IF NOT EXISTS wallet.account (
    tenant_id     text          NOT NULL,
    account_id    text          NOT NULL,
    password_hash text          NOT NULL,
    balance       numeric(18,2) NOT NULL DEFAULT 0,
    reserved      numeric(18,2) NOT NULL DEFAULT 0,
    CONSTRAINT pk_account PRIMARY KEY (tenant_id, account_id),
    CONSTRAINT ck_account_reserved CHECK (reserved >= 0 AND reserved <= balance)
);

CREATE TABLE IF NOT EXISTS wallet.payment (
    tenant_id      text          NOT NULL,
    transaction_id bigint        NOT NULL,
    account_id     text          NOT NULL,
    amount         numeric(18,2) NOT NULL,
    status         char(1)       NOT NULL,
    CONSTRAINT pk_payment PRIMARY KEY (tenant_id, transaction_id),
    CONSTRAINT ck_payment_amount CHECK (amount > 0),
    CONSTRAINT ck_payment_status CHECK (status IN ('R', 'D'))
);

COMMENT ON SCHEMA wallet IS 'Domínio da carteira da API de exemplo.';
COMMENT ON TABLE wallet.account IS 'Conta da carteira, com o saldo e o hash da senha.';
COMMENT ON COLUMN wallet.account.tenant_id IS 'Tenant dono da conta.';
COMMENT ON COLUMN wallet.account.account_id IS 'Identificador da conta no tenant.';
COMMENT ON COLUMN wallet.account.password_hash IS 'Hash da senha, pelo crypt do pgcrypto com o algoritmo bf.';
COMMENT ON COLUMN wallet.account.balance IS 'Saldo da conta.';
COMMENT ON COLUMN wallet.account.reserved IS 'Parte do saldo reservada por pagamentos pendentes.';
COMMENT ON TABLE wallet.payment IS 'Pagamento da carteira: reservado no Execute, debitado no Confirm, apagado no Cancel.';
COMMENT ON COLUMN wallet.payment.tenant_id IS 'Tenant do pagamento.';
COMMENT ON COLUMN wallet.payment.transaction_id IS 'NSU do log do motor que gravou o pagamento.';
COMMENT ON COLUMN wallet.payment.account_id IS 'Conta paga.';
COMMENT ON COLUMN wallet.payment.amount IS 'Valor do pagamento.';
COMMENT ON COLUMN wallet.payment.status IS 'R reservado, D debitado.';
