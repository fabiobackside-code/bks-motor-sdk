-- Esquema do motor 2.0. Instalação repetível.
CREATE SCHEMA IF NOT EXISTS bks;

CREATE TABLE IF NOT EXISTS bks.transactionCatalog (
    code           integer     NOT NULL CONSTRAINT ckTransactionCatalogCode CHECK (code > 0),
    tag            text        NOT NULL,
    version        integer     NOT NULL CONSTRAINT ckTransactionCatalogVersion CHECK (version > 0),
    mode           text        NOT NULL CONSTRAINT ckTransactionCatalogMode CHECK (mode IN ('SinglePhase', 'TwoPhase', 'Query')),
    contract       text        NOT NULL,
    procedureName  text        CONSTRAINT ckTransactionCatalogProcedure CHECK (procedureName ~ '^[A-Za-z][A-Za-z0-9_]*\.[A-Za-z][A-Za-z0-9_]*$'),
    inputLayout    jsonb       NOT NULL,
    outputLayout   jsonb       NOT NULL,
    requiresCode   boolean     NOT NULL,
    timeoutSeconds integer     NOT NULL CONSTRAINT ckTransactionCatalogTimeout CHECK (timeoutSeconds > 0),
    reverses       integer,
    isCurrent      boolean     NOT NULL,
    createdAt      timestamptz NOT NULL DEFAULT now(),
    CONSTRAINT pkTransactionCatalog PRIMARY KEY (code, version),
    CONSTRAINT ckTransactionCatalogMain CHECK (procedureName IS NOT NULL OR (requiresCode AND mode <> 'Query')),
    CONSTRAINT ckTransactionCatalogReverses CHECK (reverses IS NULL OR mode = 'SinglePhase')
);

CREATE UNIQUE INDEX IF NOT EXISTS uxTransactionCatalogCurrent
    ON bks.transactionCatalog (code) WHERE isCurrent;

COMMENT ON TABLE bks.transactionCatalog IS 'Transações do banco: código, versão, modo, procedure e layouts. Uma versão corrente por código.';
COMMENT ON COLUMN bks.transactionCatalog.tag IS 'Descrição legível da transação; não localiza a linha.';
COMMENT ON COLUMN bks.transactionCatalog.reverses IS 'O código que esta transação estorna; nulo quando não é estorno.';

CREATE TABLE IF NOT EXISTS bks.transactionLog (
    authorizationCode bigint    GENERATED ALWAYS AS IDENTITY (SEQUENCE NAME bks.sqTransactionLog),
    tenantId        text        NOT NULL,
    channel         text        NOT NULL,
    idempotencyKey  text        NOT NULL,
    userId          text        NOT NULL,
    transactionCode integer     NOT NULL,
    transactionTag  text        NOT NULL,
    version         integer     NOT NULL,
    status          text        NOT NULL CONSTRAINT ckTransactionLogStatus CHECK (status IN ('Running', 'Prepared', 'Succeeded', 'Refused', 'Undone')),
    context         jsonb       NOT NULL,
    input           jsonb       NOT NULL,
    completedInput  jsonb,
    output          jsonb,
    error           jsonb,
    createdAt       timestamptz NOT NULL DEFAULT now(),
    finishedAt      timestamptz,
    decision        text        CONSTRAINT ckTransactionLogDecision CHECK (decision IN ('Confirm', 'Undo')),
    decidedBy       text,
    decidedAt       timestamptz,
    decisionContext jsonb,
    decisionInput   jsonb,
    decisionOutput  jsonb,
    reversesAuthorizationCode bigint,
    sensitiveDigest text,
    decisionSensitiveDigest text,
    CONSTRAINT pkTransactionLog PRIMARY KEY (authorizationCode),
    CONSTRAINT uxTransactionLogKey UNIQUE (tenantId, channel, idempotencyKey),
    CONSTRAINT fkTransactionLogReverses FOREIGN KEY (reversesAuthorizationCode) REFERENCES bks.transactionLog (authorizationCode)
);

CREATE UNIQUE INDEX IF NOT EXISTS uxTransactionLogReversal
    ON bks.transactionLog (reversesAuthorizationCode) WHERE status IN ('Running', 'Succeeded');

CREATE INDEX IF NOT EXISTS ixTransactionLogPrepared
    ON bks.transactionLog (tenantId, createdAt) WHERE status = 'Prepared';

COMMENT ON COLUMN bks.transactionLog.authorizationCode IS 'O número de autorização (NSU) que o log dá à transação; o reenvio devolve o mesmo.';
COMMENT ON COLUMN bks.transactionLog.context IS 'O contexto fixo da gravação, sem o espaço do cliente.';
COMMENT ON COLUMN bks.transactionLog.input IS 'A entrada recebida; é ela que o reenvio compara.';
COMMENT ON COLUMN bks.transactionLog.completedInput IS 'A entrada depois do pré-processamento; nula quando não há essa etapa.';
COMMENT ON TABLE bks.transactionLog IS 'Log de negócio e chave de idempotência na mesma linha. Campo sensível não é gravado.';
COMMENT ON COLUMN bks.transactionLog.status IS 'A máquina de estados: Running, e então Succeeded ou Refused; nas duas fases, Prepared antes de Succeeded ou Undone.';
COMMENT ON COLUMN bks.transactionLog.decision IS 'Como a preparada saiu de Prepared: Confirm ou Undo.';
COMMENT ON COLUMN bks.transactionLog.decisionInput IS 'A entrada recebida na decisão; é ela que a decisão repetida compara.';
COMMENT ON COLUMN bks.transactionLog.decisionSensitiveDigest IS 'O HMAC dos campos sensíveis da entrada da decisão; a decisão repetida o compara.';
COMMENT ON COLUMN bks.transactionLog.reversesAuthorizationCode IS 'A transação confirmada que esta estorna; um estorno em andamento ou concluído por original.';

-- Nenhum commit passa com a transação em andamento, nem o que uma etapa em código fizer por conta própria.
CREATE OR REPLACE FUNCTION bks.fcnTransactionLogGuard()
RETURNS trigger
LANGUAGE plpgsql
AS $$
BEGIN
    IF EXISTS (SELECT 1 FROM bks.transactionLog AS l WHERE l.authorizationCode = NEW.authorizationCode AND l.status = 'Running') THEN
        RAISE EXCEPTION 'bks.transactionLog: commit antes de concluir a transação %', NEW.authorizationCode USING ERRCODE = '25000';
    END IF;
    RETURN NULL;
END $$;

DROP TRIGGER IF EXISTS tgTransactionLogGuard ON bks.transactionLog;
CREATE CONSTRAINT TRIGGER tgTransactionLogGuard
    AFTER INSERT ON bks.transactionLog
    DEFERRABLE INITIALLY DEFERRED
    FOR EACH ROW EXECUTE FUNCTION bks.fcnTransactionLogGuard();

-- A marca existe só durante a decisão: o commit com ela presente é recusado.
CREATE TABLE IF NOT EXISTS bks.transactionDecisionMark (
    authorizationCode bigint NOT NULL,
    CONSTRAINT pkTransactionDecisionMark PRIMARY KEY (authorizationCode)
);

COMMENT ON TABLE bks.transactionDecisionMark IS 'Vazia fora da decisão: a linha nasce ao travar a preparada e sai ao concluir, na mesma transação.';

CREATE OR REPLACE FUNCTION bks.fcnTransactionDecisionGuard()
RETURNS trigger
LANGUAGE plpgsql
AS $$
BEGIN
    IF EXISTS (SELECT 1 FROM bks.transactionDecisionMark AS m WHERE m.authorizationCode = NEW.authorizationCode) THEN
        RAISE EXCEPTION 'bks.transactionDecisionMark: commit antes de concluir a decisão da transação %', NEW.authorizationCode USING ERRCODE = '25000';
    END IF;
    RETURN NULL;
END $$;

DROP TRIGGER IF EXISTS tgTransactionDecisionGuard ON bks.transactionDecisionMark;
CREATE CONSTRAINT TRIGGER tgTransactionDecisionGuard
    AFTER INSERT ON bks.transactionDecisionMark
    DEFERRABLE INITIALLY DEFERRED
    FOR EACH ROW EXECUTE FUNCTION bks.fcnTransactionDecisionGuard();
