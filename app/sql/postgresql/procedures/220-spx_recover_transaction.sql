-- Lê o log pelo id ou, sem ele, pela chave, e a chave ao lado; só lê.
-- As assinaturas sem os parâmetros da chave não podem ficar instaladas ao lado da atual.
DROP PROCEDURE IF EXISTS bks.spx_recover_transaction(text, bigint, text, text, boolean, text, text, text, date, jsonb, text, text, timestamptz, bigint, bigint, jsonb, timestamptz, timestamptz, smallint);
DROP PROCEDURE IF EXISTS bks.spx_recover_transaction(text, bigint, text, text, boolean, text, text, text, date, jsonb, text, text, timestamptz, bigint, bigint, jsonb, jsonb, jsonb, timestamptz, timestamptz, smallint);

CREATE OR REPLACE PROCEDURE bks.spx_recover_transaction(
    p_tenant_id                     text,
    INOUT p_transaction_id          bigint      DEFAULT NULL,
    INOUT p_channel                 text        DEFAULT NULL,
    INOUT p_idempotency_key         text        DEFAULT NULL,
    INOUT p_found                   boolean     DEFAULT NULL,
    INOUT p_user_id                 text        DEFAULT NULL,
    INOUT p_device_id               text        DEFAULT NULL,
    INOUT p_approver_id             text        DEFAULT NULL,
    INOUT p_reference_date          date        DEFAULT NULL,
    INOUT p_context                 jsonb       DEFAULT NULL,
    INOUT p_transaction_code        text        DEFAULT NULL,
    INOUT p_status                  text        DEFAULT NULL,
    INOUT p_reversed_at             timestamptz DEFAULT NULL,
    INOUT p_reversal_transaction_id bigint      DEFAULT NULL,
    INOUT p_reversal_of             bigint      DEFAULT NULL,
    INOUT p_info_execute            jsonb       DEFAULT NULL,
    INOUT p_info_confirm            jsonb       DEFAULT NULL,
    INOUT p_info_cancel             jsonb       DEFAULT NULL,
    INOUT p_created_at              timestamptz DEFAULT NULL,
    INOUT p_completed_at            timestamptz DEFAULT NULL,
    INOUT p_key_status              smallint    DEFAULT NULL,
    INOUT p_key_user_id             text        DEFAULT NULL,
    INOUT p_key_device_id           text        DEFAULT NULL,
    INOUT p_key_age_seconds         bigint      DEFAULT NULL)
LANGUAGE plpgsql
AS $$
DECLARE
    v_channel text := coalesce(p_channel, '');
    v_key     text := p_idempotency_key;
BEGIN
    IF p_transaction_id IS NULL AND p_idempotency_key IS NULL THEN
        RAISE EXCEPTION 'bks.spx_recover_transaction: informe p_transaction_id ou p_idempotency_key'
            USING ERRCODE = '22023';
    END IF;

    SELECT l.transaction_id, l.channel, l.idempotency_key, l.user_id, l.device_id, l.approver_id,
           l.reference_date, l.context, l.transaction_code, l.status, l.reversed_at,
           l.reversal_transaction_id, l.reversal_of, l.info_execute, l.info_confirm, l.info_cancel,
           l.created_at, l.completed_at
    INTO p_transaction_id, p_channel, p_idempotency_key, p_user_id, p_device_id, p_approver_id,
         p_reference_date, p_context, p_transaction_code, p_status, p_reversed_at,
         p_reversal_transaction_id, p_reversal_of, p_info_execute, p_info_confirm, p_info_cancel,
         p_created_at, p_completed_at
    FROM bks.business_log AS l
    WHERE l.tenant_id = p_tenant_id
      AND ((p_transaction_id IS NOT NULL AND l.transaction_id = p_transaction_id)
        OR (p_transaction_id IS NULL AND l.channel = v_channel AND l.idempotency_key = v_key));

    p_found := FOUND;
    IF p_found THEN
        v_channel := p_channel;
        v_key := p_idempotency_key;
    ELSE
        p_channel := v_channel;
        p_idempotency_key := v_key;
    END IF;

    IF v_key IS NULL THEN
        RETURN;
    END IF;

    SELECT i.status, i.user_id, i.device_id, floor(extract(epoch FROM now() - i.created_at))::bigint
    INTO p_key_status, p_key_user_id, p_key_device_id, p_key_age_seconds
    FROM bks.idempotency AS i
    WHERE i.tenant_id = p_tenant_id AND i.channel = v_channel AND i.idempotency_key = v_key;
END;
$$;

COMMENT ON PROCEDURE bks.spx_recover_transaction(text, bigint, text, text, boolean, text, text, text, date, jsonb, text, text, timestamptz, bigint, bigint, jsonb, jsonb, jsonb, timestamptz, timestamptz, smallint, text, text, bigint) IS
    'Lê o log para a recuperação e a decisão, pelo id ou pela chave: devolve o cabeçalho, o status, a marca de estorno, o info_execute com a entrada e a saída do Execute, o info_confirm e o info_cancel com as do Confirm e do Cancel. Devolve também o estado da chave, o usuário e o dispositivo que a abriram e a idade dela em segundos, medida pelo now() do banco; sem linha no log, p_found é falso e a chave sai mesmo assim. Só lê.';
