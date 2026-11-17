-- Demonstração: o schema e a nota sobre a qual as spt de exemplo trabalham. Fora da instalação.
CREATE SCHEMA IF NOT EXISTS bks_sample;

CREATE TABLE IF NOT EXISTS bks_sample.note (
    tenant_id      text    NOT NULL,
    transaction_id bigint  NOT NULL,
    text           text    NOT NULL,
    confirmed      boolean NOT NULL DEFAULT false,
    CONSTRAINT pk_note PRIMARY KEY (tenant_id, transaction_id)
);

COMMENT ON SCHEMA bks_sample IS 'Demonstração do template da spt; não faz parte da instalação do motor.';
COMMENT ON TABLE bks_sample.note IS 'Nota de demonstração, gravada pela spt_sample_note.';
COMMENT ON COLUMN bks_sample.note.tenant_id IS 'Tenant dono da nota.';
COMMENT ON COLUMN bks_sample.note.transaction_id IS 'Transação que gravou a nota.';
COMMENT ON COLUMN bks_sample.note.text IS 'Texto da nota.';
COMMENT ON COLUMN bks_sample.note.confirmed IS 'Se o Confirm já efetivou a nota.';
