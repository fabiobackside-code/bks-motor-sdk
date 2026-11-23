-- Identidade da transação, usada pelo log.
CREATE SEQUENCE IF NOT EXISTS bks.transaction_id_seq AS bigint;

COMMENT ON SEQUENCE bks.transaction_id_seq IS 'Gera o transaction_id do log de negócio.';

-- Log de negócio, fonte de verdade do desfecho.
CREATE TABLE IF NOT EXISTS bks.business_log (
    tenant_id               text        NOT NULL,
    transaction_id          bigint      NOT NULL,
    channel                 text        NOT NULL DEFAULT '',
    idempotency_key         text,
    user_id                 text        NOT NULL,
    device_id               text        NOT NULL,
    approver_id             text,
    transaction_code        text        NOT NULL,
    status                  char(1)     NOT NULL,
    reversed_at             timestamptz,
    reversal_transaction_id bigint,
    reversal_of             bigint,
    reference_date          date,
    info_execute            jsonb,
    info_confirm            jsonb,
    info_cancel             jsonb,
    details                 text,
    context                 jsonb,
    created_at              timestamptz NOT NULL DEFAULT now(),
    completed_at            timestamptz,
    CONSTRAINT pk_business_log PRIMARY KEY (tenant_id, transaction_id),
    CONSTRAINT ck_business_log_status CHECK (status IN ('P', 'C'))
);

-- Uma chave, uma transação; linhas sem chave não colidem, porque nulo não repete no índice único.
CREATE UNIQUE INDEX IF NOT EXISTS ux_business_log_key
    ON bks.business_log (tenant_id, channel, idempotency_key);

-- Um estorno ativo por original; o cancelado fica como histórico.
CREATE UNIQUE INDEX IF NOT EXISTS ux_business_log_active_reversal
    ON bks.business_log (tenant_id, reversal_of)
    WHERE reversal_of IS NOT NULL AND reversed_at IS NULL;

-- Varredura das pendentes não marcadas.
CREATE INDEX IF NOT EXISTS ix_business_log_pending
    ON bks.business_log (tenant_id, created_at)
    WHERE status = 'P' AND reversed_at IS NULL;

COMMENT ON TABLE bks.business_log IS 'Log de negócio: uma linha por transação, fonte de verdade do desfecho.';
COMMENT ON COLUMN bks.business_log.tenant_id IS 'Tenant dono da transação.';
COMMENT ON COLUMN bks.business_log.transaction_id IS 'Identidade da transação, da sequência bks.transaction_id_seq.';
COMMENT ON COLUMN bks.business_log.channel IS 'Canal de origem; vazio quando não há canal.';
COMMENT ON COLUMN bks.business_log.idempotency_key IS 'Chave de idempotência da chamada; nula no código com log e sem idempotência.';
COMMENT ON COLUMN bks.business_log.user_id IS 'Usuário que executou.';
COMMENT ON COLUMN bks.business_log.device_id IS 'Dispositivo de origem.';
COMMENT ON COLUMN bks.business_log.approver_id IS 'Aprovador, quando houve.';
COMMENT ON COLUMN bks.business_log.transaction_code IS 'Código do tipo de transação.';
COMMENT ON COLUMN bks.business_log.status IS 'P pendente ou C confirmada.';
COMMENT ON COLUMN bks.business_log.reversed_at IS 'Marca de estorno: quando a transação foi desfeita.';
COMMENT ON COLUMN bks.business_log.reversal_transaction_id IS 'Estorno que desfez esta transação; nulo no cancelamento e no estorno automático.';
COMMENT ON COLUMN bks.business_log.reversal_of IS 'Nesta linha de estorno, a transação original.';
COMMENT ON COLUMN bks.business_log.reference_date IS 'Data de referência da transação.';
COMMENT ON COLUMN bks.business_log.info_execute IS 'Envelope de entrada e saída do Execute.';
COMMENT ON COLUMN bks.business_log.info_confirm IS 'Envelope de entrada e saída do Confirm.';
COMMENT ON COLUMN bks.business_log.info_cancel IS 'Envelope de entrada e saída do Cancel.';
COMMENT ON COLUMN bks.business_log.details IS 'Texto livre do consumidor.';
COMMENT ON COLUMN bks.business_log.context IS 'Atributos do consumidor, que o motor não abre.';
COMMENT ON COLUMN bks.business_log.created_at IS 'Quando a transação foi registrada.';
COMMENT ON COLUMN bks.business_log.completed_at IS 'Quando a transação foi concluída.';
