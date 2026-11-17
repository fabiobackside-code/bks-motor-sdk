-- Uma linha por versão do esquema aplicada.
CREATE TABLE IF NOT EXISTS bks.schema_version (
    version     text        NOT NULL,
    description text        NOT NULL,
    applied_at  timestamptz NOT NULL DEFAULT now(),
    CONSTRAINT pk_schema_version PRIMARY KEY (version)
);

COMMENT ON TABLE bks.schema_version IS 'Versões do esquema do motor aplicadas nesta base.';
COMMENT ON COLUMN bks.schema_version.version IS 'Versão semântica aplicada, como 1.0.0.';
COMMENT ON COLUMN bks.schema_version.description IS 'O que a versão trouxe.';
COMMENT ON COLUMN bks.schema_version.applied_at IS 'Quando a versão foi aplicada.';
