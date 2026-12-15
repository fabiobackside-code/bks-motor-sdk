-- Estado da chave de idempotência.
CREATE TABLE IF NOT EXISTS bks.idempotency (
    tenant_id        text        NOT NULL,
    channel          text        NOT NULL DEFAULT '',
    idempotency_key  text        NOT NULL,
    transaction_code text        NOT NULL,
    status           smallint    NOT NULL,
    transaction_id   bigint,
    raw_data         jsonb,
    user_id          text,
    device_id        text,
    error            jsonb,
    created_at       timestamptz NOT NULL DEFAULT now(),
    completed_at     timestamptz,
    CONSTRAINT pk_idempotency PRIMARY KEY (tenant_id, channel, idempotency_key),
    CONSTRAINT ck_idempotency_status CHECK (status BETWEEN 1 AND 4)
);

COMMENT ON TABLE bks.idempotency IS 'Estado de cada chave de idempotência.';
COMMENT ON COLUMN bks.idempotency.tenant_id IS 'Tenant dono da chave.';
COMMENT ON COLUMN bks.idempotency.channel IS 'Canal da chave; vazio quando não há canal.';
COMMENT ON COLUMN bks.idempotency.idempotency_key IS 'Chave de idempotência.';
COMMENT ON COLUMN bks.idempotency.transaction_code IS 'Código do tipo de transação.';
COMMENT ON COLUMN bks.idempotency.status IS '1 pendente, 2 concluída, 3 erro, 4 aguardando decisão.';
COMMENT ON COLUMN bks.idempotency.transaction_id IS 'Transação do log, a partir do Execute.';
COMMENT ON COLUMN bks.idempotency.raw_data IS 'Dados brutos do sucesso, nunca a resposta pronta.';
COMMENT ON COLUMN bks.idempotency.user_id IS 'Usuário da sessão que abriu a chave; não muda depois.';
COMMENT ON COLUMN bks.idempotency.device_id IS 'Dispositivo da sessão que abriu a chave; não muda depois.';
COMMENT ON COLUMN bks.idempotency.error IS 'Erro gravado na conclusão com erro.';
COMMENT ON COLUMN bks.idempotency.created_at IS 'Quando a chave foi registrada.';
COMMENT ON COLUMN bks.idempotency.completed_at IS 'Quando a chave foi concluída, com 2 ou 3.';
