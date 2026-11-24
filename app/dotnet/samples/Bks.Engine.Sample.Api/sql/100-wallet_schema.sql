-- Carteira: as contas, com a senha guardada só como hash bf.
CREATE SCHEMA IF NOT EXISTS wallet;

CREATE TABLE IF NOT EXISTS wallet.account (
    tenant_id     text          NOT NULL,
    account_id    text          NOT NULL,
    password_hash text          NOT NULL,
    balance       numeric(18,2) NOT NULL DEFAULT 0,
    CONSTRAINT pk_account PRIMARY KEY (tenant_id, account_id)
);

COMMENT ON SCHEMA wallet IS 'Domínio da carteira da API de exemplo.';
COMMENT ON TABLE wallet.account IS 'Conta da carteira, com o saldo e o hash da senha.';
COMMENT ON COLUMN wallet.account.tenant_id IS 'Tenant dono da conta.';
COMMENT ON COLUMN wallet.account.account_id IS 'Identificador da conta no tenant.';
COMMENT ON COLUMN wallet.account.password_hash IS 'Hash da senha, pelo crypt do pgcrypto com o algoritmo bf.';
COMMENT ON COLUMN wallet.account.balance IS 'Saldo da conta.';
