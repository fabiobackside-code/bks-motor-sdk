-- Catálogo dos tipos de transação; preenchido pelo consumidor, lido pelo motor.
CREATE TABLE IF NOT EXISTS bks.transaction_catalog (
    transaction_code text        NOT NULL,
    version          integer     NOT NULL,
    spt_name         text        NOT NULL,
    input_schema     jsonb       NOT NULL,
    output_schema    jsonb       NOT NULL,
    active           boolean     NOT NULL DEFAULT true,
    timeout_seconds  integer     NOT NULL DEFAULT 30,
    created_at       timestamptz NOT NULL DEFAULT now(),
    CONSTRAINT pk_transaction_catalog PRIMARY KEY (transaction_code, version),
    CONSTRAINT ck_transaction_catalog_version CHECK (version > 0),
    CONSTRAINT ck_transaction_catalog_timeout_seconds CHECK (timeout_seconds >= 0)
);

-- Uma linha ativa por código.
CREATE UNIQUE INDEX IF NOT EXISTS ux_transaction_catalog_active
    ON bks.transaction_catalog (transaction_code)
    WHERE active;

COMMENT ON TABLE bks.transaction_catalog IS 'Tipos de transação: a spt que executa cada um, os contratos e o tempo limite.';
COMMENT ON COLUMN bks.transaction_catalog.transaction_code IS 'Código do tipo de transação.';
COMMENT ON COLUMN bks.transaction_catalog.version IS 'Versão do tipo de transação, maior que zero.';
COMMENT ON COLUMN bks.transaction_catalog.spt_name IS 'Nome da spt, qualificado pelo schema.';
COMMENT ON COLUMN bks.transaction_catalog.input_schema IS 'JSON Schema da entrada.';
COMMENT ON COLUMN bks.transaction_catalog.output_schema IS 'JSON Schema da resposta.';
COMMENT ON COLUMN bks.transaction_catalog.active IS 'Se esta é a versão em uso do código.';
COMMENT ON COLUMN bks.transaction_catalog.timeout_seconds IS 'Tempo limite da execução, em segundos; zero é sem limite.';
COMMENT ON COLUMN bks.transaction_catalog.created_at IS 'Quando a linha foi criada.';
