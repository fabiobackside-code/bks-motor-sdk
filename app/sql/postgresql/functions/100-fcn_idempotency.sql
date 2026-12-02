-- Consulta da chave: sempre uma linha; chave ausente devolve outcome 0 e o resto nulo.
DROP FUNCTION IF EXISTS bks.fcn_idempotency(text, text, text);

CREATE FUNCTION bks.fcn_idempotency(
    p_tenant_id       text,
    p_channel         text,
    p_idempotency_key text)
RETURNS TABLE (outcome smallint, transaction_code text, transaction_id bigint, raw_data jsonb, error jsonb)
LANGUAGE sql
STABLE
AS $$
    SELECT CASE i.status
               WHEN 2 THEN 1
               WHEN 3 THEN 2
               WHEN 1 THEN 3
               WHEN 4 THEN 4
               ELSE 0
           END::smallint,
           i.transaction_code,
           i.transaction_id,
           i.raw_data,
           i.error
    FROM (SELECT 1) AS anchor
    LEFT JOIN bks.idempotency AS i
           ON i.tenant_id = p_tenant_id
          AND i.channel = coalesce(p_channel, '')
          AND i.idempotency_key = p_idempotency_key;
$$;

COMMENT ON FUNCTION bks.fcn_idempotency(text, text, text) IS
    'Consulta a chave de idempotência: o outcome traduz o estado (0 segue, 1 sucesso, 2 erro, 3 em andamento, 4 aguardando decisão), com o código da transação que a registrou.';
