-- Grava o estado da chave e acrescenta a linha da trilha, na transação de quem chama.
-- As assinaturas sem p_user_id e p_device_id não podem ficar instaladas ao lado da atual.
DROP PROCEDURE IF EXISTS bks.spx_idempotency(text, text, text, text, smallint, smallint, bigint, jsonb, jsonb);
DROP PROCEDURE IF EXISTS bks.spx_idempotency(text, text, text, text, smallint, smallint, bigint, jsonb, jsonb, integer);
DROP PROCEDURE IF EXISTS bks.spx_idempotency(text, text, text, text, smallint, smallint, bigint, jsonb, jsonb, text, text, integer);
DROP PROCEDURE IF EXISTS bks.spx_idempotency(text, text, text, text, smallint, smallint, bigint, jsonb, jsonb, text, text, integer, boolean);
DROP PROCEDURE IF EXISTS bks.spx_idempotency(text, text, text, text, smallint, smallint, bigint, jsonb, jsonb, text, text, integer, boolean, boolean);

CREATE OR REPLACE PROCEDURE bks.spx_idempotency(
    p_tenant_id        text,
    p_channel          text,
    p_idempotency_key  text,
    p_transaction_code text,
    p_action           smallint,
    p_status           smallint,
    p_transaction_id   bigint DEFAULT NULL,
    p_raw_data         jsonb  DEFAULT NULL,
    p_error            jsonb  DEFAULT NULL,
    p_user_id          text   DEFAULT NULL,
    p_device_id        text   DEFAULT NULL,
    INOUT p_rows       integer DEFAULT NULL,
    p_attempt_only     boolean DEFAULT false,
    p_close_unlogged   boolean DEFAULT false,
    p_fail_completed   boolean DEFAULT false)
LANGUAGE plpgsql
AS $$
DECLARE
    c_pending  constant smallint := 1;
    c_done     constant smallint := 2;
    c_failed   constant smallint := 3;
    c_waiting  constant smallint := 4;
    v_channel  text := coalesce(p_channel, '');
    v_current  smallint;
    v_current_transaction_id bigint;
    v_sequence integer;
    v_logged   smallint := p_status;
    v_last_error jsonb := CASE WHEN jsonb_typeof(p_error) = 'array' THEN p_error -> -1 ELSE p_error END;
BEGIN
    IF NOT p_attempt_only AND (p_status IS NULL OR p_status NOT BETWEEN c_pending AND c_waiting) THEN
        RAISE EXCEPTION 'bks.spx_idempotency: p_status % fora de 1 a 4', p_status
            USING ERRCODE = '22023';
    END IF;

    SELECT i.status, i.transaction_id INTO v_current, v_current_transaction_id
    FROM bks.idempotency AS i
    WHERE i.tenant_id = p_tenant_id
      AND i.channel = v_channel
      AND i.idempotency_key = p_idempotency_key
    FOR UPDATE;

    IF p_close_unlogged THEN
        IF p_attempt_only OR p_status IS DISTINCT FROM c_failed THEN
            RAISE EXCEPTION 'bks.spx_idempotency: p_close_unlogged exige p_status % e não combina com p_attempt_only', c_failed
                USING ERRCODE = '22023';
        END IF;

        -- A conclusão só vale para a chave pendente e sem linha no log, conferido sob o lock da chave.
        IF NOT FOUND OR v_current <> c_pending OR EXISTS (
            SELECT 1 FROM bks.business_log AS b
            WHERE b.tenant_id = p_tenant_id
              AND b.channel = v_channel
              AND b.idempotency_key = p_idempotency_key) THEN
            p_rows := 0;
            RETURN;
        END IF;
    END IF;

    IF p_attempt_only THEN
        -- Só registra o passo com o estado atual da chave; chave ausente não tem trilha.
        IF NOT FOUND THEN
            p_rows := 0;
            RETURN;
        END IF;

        v_logged := v_current;
    ELSIF NOT FOUND THEN
        IF p_status IN (c_done, c_failed) THEN
            RAISE EXCEPTION 'bks.spx_idempotency: p_status % numa chave ausente', p_status
                USING ERRCODE = '22023';
        END IF;

        INSERT INTO bks.idempotency (tenant_id, channel, idempotency_key, transaction_code, status, transaction_id, raw_data, user_id, device_id)
        VALUES (p_tenant_id, v_channel, p_idempotency_key, p_transaction_code, p_status, p_transaction_id,
                CASE WHEN p_status = c_waiting THEN p_raw_data END, p_user_id, p_device_id)
        ON CONFLICT ON CONSTRAINT pk_idempotency DO NOTHING;

        -- Outra sessão gravou a chave entre a leitura e o INSERT: a corrida recusa como chave existente.
        IF NOT FOUND THEN
            p_rows := 0;
            RETURN;
        END IF;
    ELSIF p_fail_completed AND NOT p_attempt_only AND v_current = c_done AND p_status = c_failed THEN
        -- A conclusão com sucesso só passa a erro por este pedido explícito, e guarda o erro inteiro.
        UPDATE bks.idempotency AS i
        SET status = c_failed, error = p_error
        WHERE i.tenant_id = p_tenant_id
          AND i.channel = v_channel
          AND i.idempotency_key = p_idempotency_key;
    ELSIF v_current IN (c_done, c_failed) THEN
        RAISE EXCEPTION 'bks.spx_idempotency: p_status % numa chave já concluída com %', p_status, v_current
            USING ERRCODE = '22023';
    ELSIF p_status = c_pending THEN
        -- Pedir de novo uma chave existente não muda nada nem grava trilha.
        p_rows := 0;
        RETURN;
    ELSE
        UPDATE bks.idempotency AS i
        SET status         = p_status,
            transaction_id = coalesce(p_transaction_id, i.transaction_id),
            raw_data       = CASE WHEN p_status IN (c_done, c_waiting) THEN p_raw_data ELSE i.raw_data END,
            error          = CASE WHEN p_status = c_failed THEN p_error ELSE i.error END,
            completed_at   = CASE WHEN p_status IN (c_done, c_failed) THEN now() ELSE i.completed_at END
        WHERE i.tenant_id = p_tenant_id
          AND i.channel = v_channel
          AND i.idempotency_key = p_idempotency_key;
    END IF;

    SELECT coalesce(max(a.sequence), 0) + 1 INTO v_sequence
    FROM bks.idempotency_attempt AS a
    WHERE a.tenant_id = p_tenant_id
      AND a.channel = v_channel
      AND a.idempotency_key = p_idempotency_key;

    INSERT INTO bks.idempotency_attempt
        (tenant_id, channel, idempotency_key, sequence, action, status, transaction_id, code, message)
    VALUES
        (p_tenant_id, v_channel, p_idempotency_key, v_sequence, p_action, v_logged,
         coalesce(p_transaction_id, v_current_transaction_id),
         (v_last_error ->> 'code')::integer, v_last_error ->> 'message');

    p_rows := 1;
END;
$$;

COMMENT ON PROCEDURE bks.spx_idempotency(text, text, text, text, smallint, smallint, bigint, jsonb, jsonb, text, text, integer, boolean, boolean, boolean) IS
    'Grava o estado da chave de idempotência e acrescenta uma linha na trilha; não abre transação. Grava p_user_id e p_device_id só quando a chave nasce, e nunca os muda. Grava raw_data no estado 4, aguardando decisão, e no 2, que o substitui. Devolve p_rows = 0 quando o estado 1 é pedido numa chave que existe, sem mudar nada, e 1 nos demais caminhos. Com p_attempt_only verdadeiro, só acrescenta à trilha o passo da action com o estado atual da chave e o código e a mensagem de p_error, sem mudar a chave; ignora p_status e, numa chave ausente, não grava nada e devolve p_rows = 0. Com p_close_unlogged verdadeiro, só conclui em 3 (exige p_status 3) se a chave existe, está em 1 e não há linha no bks.business_log do mesmo tenant, canal e chave, tudo sob o lock da chave; caso contrário não muda nada e devolve p_rows = 0, inclusive para chave ausente ou já concluída. Com p_fail_completed verdadeiro e p_status 3, a chave concluída com sucesso passa a erro, com o p_error inteiro; a concluída com erro segue recusada. O p_error pode ser uma lista: a chave a guarda na ordem, e a trilha leva o código e a mensagem do último item. Lança 22023 para estado fora de 1 a 4, conclusão de chave ausente e gravação em chave já concluída fora do pedido explícito.';
