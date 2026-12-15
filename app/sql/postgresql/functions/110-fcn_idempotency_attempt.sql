-- Trilha da chave em ordem de sequence; só metadados, sem payload.
CREATE OR REPLACE FUNCTION bks.fcn_idempotency_attempt(
    p_tenant_id       text,
    p_channel         text,
    p_idempotency_key text)
RETURNS TABLE (
    sequence       integer,
    action         smallint,
    status         smallint,
    transaction_id bigint,
    code           integer,
    message        text,
    created_at     timestamptz)
LANGUAGE sql
STABLE
AS $$
    SELECT a.sequence, a.action, a.status, a.transaction_id, a.code, a.message, a.created_at
    FROM bks.idempotency_attempt AS a
    WHERE a.tenant_id = p_tenant_id
      AND a.channel = coalesce(p_channel, '')
      AND a.idempotency_key = p_idempotency_key
    ORDER BY a.sequence;
$$;

COMMENT ON FUNCTION bks.fcn_idempotency_attempt(text, text, text) IS
    'Devolve a trilha da chave de idempotência, uma linha por chamada que mudou o estado, em ordem de sequence; chave sem trilha devolve zero linhas.';
