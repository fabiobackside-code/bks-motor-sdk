-- Trilha da chave: uma linha por chamada que mudou o estado.
CREATE TABLE IF NOT EXISTS bks.idempotency_attempt (
    tenant_id       text        NOT NULL,
    channel         text        NOT NULL DEFAULT '',
    idempotency_key text        NOT NULL,
    sequence        integer     NOT NULL,
    action          smallint    NOT NULL,
    status          smallint    NOT NULL,
    transaction_id  bigint,
    code            integer,
    message         text,
    created_at      timestamptz NOT NULL DEFAULT now(),
    CONSTRAINT pk_idempotency_attempt PRIMARY KEY (tenant_id, channel, idempotency_key, sequence)
);

COMMENT ON TABLE bks.idempotency_attempt IS 'Trilha da chave de idempotência, uma linha por chamada que mudou o estado.';
COMMENT ON COLUMN bks.idempotency_attempt.tenant_id IS 'Tenant dono da chave.';
COMMENT ON COLUMN bks.idempotency_attempt.channel IS 'Canal da chave; vazio quando não há canal.';
COMMENT ON COLUMN bks.idempotency_attempt.idempotency_key IS 'Chave de idempotência.';
COMMENT ON COLUMN bks.idempotency_attempt.sequence IS 'Ordem da chamada na chave: 1, 2, 3.';
COMMENT ON COLUMN bks.idempotency_attempt.action IS 'Action da chamada, em bitmask.';
COMMENT ON COLUMN bks.idempotency_attempt.status IS 'Estado gravado na chave.';
COMMENT ON COLUMN bks.idempotency_attempt.transaction_id IS 'Transação do log; nula antes do Execute.';
COMMENT ON COLUMN bks.idempotency_attempt.code IS 'Código do erro; nulo no sucesso.';
COMMENT ON COLUMN bks.idempotency_attempt.message IS 'Mensagem do erro; nula no sucesso.';
COMMENT ON COLUMN bks.idempotency_attempt.created_at IS 'Quando a chamada foi registrada.';
