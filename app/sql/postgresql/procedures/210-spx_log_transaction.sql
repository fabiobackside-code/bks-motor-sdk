-- Escreve o log em duas etapas por action; a guarda que não acha a linha, ou acha a chave já concluída, devolve p_rows = 0 e não muda nada.
-- A assinatura sem p_expected_status não pode ficar instalada ao lado da atual.
DROP PROCEDURE IF EXISTS bks.spx_log_transaction(smallint, smallint, text, text, text, text, text, text, text, date, jsonb, jsonb, jsonb, jsonb, bigint, bigint, integer);

CREATE OR REPLACE PROCEDURE bks.spx_log_transaction(
    p_stage            smallint,
    p_action           smallint,
    p_tenant_id        text,
    p_channel          text,
    p_idempotency_key  text,
    p_user_id          text,
    p_device_id        text,
    p_transaction_code text,
    p_approver_id      text    DEFAULT NULL,
    p_reference_date   date    DEFAULT NULL,
    p_context          jsonb   DEFAULT NULL,
    p_input            jsonb   DEFAULT NULL,
    p_output           jsonb   DEFAULT NULL,
    p_error            jsonb   DEFAULT NULL,
    p_reversal_of      bigint  DEFAULT NULL,
    INOUT p_transaction_id bigint  DEFAULT NULL,
    INOUT p_rows           integer DEFAULT NULL,
    p_expected_status  text    DEFAULT NULL)
LANGUAGE plpgsql
AS $$
DECLARE
    c_execute    constant smallint := 2;
    c_confirm    constant smallint := 4;
    c_cancel     constant smallint := 8;
    c_transition constant smallint := 14;
    c_pending    constant smallint := 1;
    c_done       constant smallint := 2;
    c_failed     constant smallint := 3;
    v_channel    text := coalesce(p_channel, '');
    v_transition integer := p_action & c_transition;
    v_raw_data   jsonb;
    v_key_status smallint;
    v_row_status char(1);
    v_not_executed constant jsonb := jsonb_build_object(
        'type', 'Business', 'code', 60999,
        'message', 'A transação não foi executada', 'source', 'bks.spx_log_transaction');
BEGIN
    IF p_stage IS NULL OR p_stage NOT IN (1, 2) THEN
        RAISE EXCEPTION 'bks.spx_log_transaction: p_stage % fora de 1 e 2', p_stage
            USING ERRCODE = '22023';
    END IF;

    IF v_transition IS NULL OR v_transition NOT IN (c_execute, c_confirm, c_cancel) THEN
        RAISE EXCEPTION 'bks.spx_log_transaction: p_action % precisa de exatamente um bit entre 2, 4 e 8', p_action
            USING ERRCODE = '22023';
    END IF;

    -- [bloco] Execute
    IF v_transition = c_execute THEN
        IF p_stage = 1 THEN
            IF p_idempotency_key IS NOT NULL THEN
                -- A chave concluída por outra sessão recusa a linha; o lock compartilhado espera quem a conclui.
                SELECT i.status INTO v_key_status
                FROM bks.idempotency AS i
                WHERE i.tenant_id = p_tenant_id AND i.channel = v_channel AND i.idempotency_key = p_idempotency_key
                FOR SHARE;
                IF FOUND AND v_key_status <> c_pending THEN
                    p_rows := 0;
                    RETURN;
                END IF;
            END IF;

            p_transaction_id := nextval('bks.transaction_id_seq');
            INSERT INTO bks.business_log
                (tenant_id, transaction_id, channel, idempotency_key, user_id, device_id, approver_id,
                 transaction_code, status, reversal_of, reference_date, info_execute, context)
            VALUES
                (p_tenant_id, p_transaction_id, v_channel, p_idempotency_key, p_user_id, p_device_id, p_approver_id,
                 p_transaction_code, 'P', p_reversal_of, p_reference_date, jsonb_build_object('input', p_input), p_context);
        ELSE
            UPDATE bks.business_log AS l
            SET info_execute = coalesce(l.info_execute, '{}'::jsonb) || jsonb_build_object('output', p_output)
            WHERE l.tenant_id = p_tenant_id AND l.transaction_id = p_transaction_id;
        END IF;
        GET DIAGNOSTICS p_rows = ROW_COUNT;
        RETURN;
    END IF;

    -- [bloco] Confirm
    IF v_transition = c_confirm THEN
        IF p_stage = 1 THEN
            UPDATE bks.business_log AS l
            SET status = 'C', info_confirm = jsonb_build_object('input', p_input)
            WHERE l.tenant_id = p_tenant_id AND l.transaction_id = p_transaction_id
              AND l.status = 'P' AND l.reversed_at IS NULL;
            GET DIAGNOSTICS p_rows = ROW_COUNT;
            RETURN;
        END IF;

        UPDATE bks.business_log AS l
        SET info_confirm = coalesce(l.info_confirm, '{}'::jsonb) || jsonb_build_object('output', p_output),
            completed_at = now()
        WHERE l.tenant_id = p_tenant_id AND l.transaction_id = p_transaction_id
        RETURNING coalesce(p_output, l.info_execute -> 'output') INTO v_raw_data;
        GET DIAGNOSTICS p_rows = ROW_COUNT;
        IF p_rows > 0 AND p_idempotency_key IS NOT NULL THEN
            -- A chave concluída devolve 1 em p_rows, o mesmo valor que a linha do log deixou.
            CALL bks.spx_idempotency(p_tenant_id, v_channel, p_idempotency_key, p_transaction_code,
                                     p_action, c_done, p_transaction_id, v_raw_data, NULL, NULL, NULL, p_rows);
        END IF;
        RETURN;
    END IF;

    -- [bloco] Cancel
    IF p_stage = 1 THEN
        IF p_expected_status IS NOT NULL AND p_expected_status NOT IN ('Executed', 'Confirmed') THEN
            RAISE EXCEPTION 'bks.spx_log_transaction: p_expected_status % fora de Executed e Confirmed', p_expected_status
                USING ERRCODE = '22023';
        END IF;

        UPDATE bks.business_log AS l
        SET reversed_at = now(), info_cancel = jsonb_build_object('input', p_input)
        WHERE l.tenant_id = p_tenant_id AND l.transaction_id = p_transaction_id
          AND l.status = CASE WHEN p_expected_status = 'Confirmed' THEN 'C' ELSE 'P' END
          AND l.reversed_at IS NULL;
        GET DIAGNOSTICS p_rows = ROW_COUNT;
        RETURN;
    END IF;

    -- A confirmada desfeita guarda os erros e mantém a conclusão da confirmação.
    UPDATE bks.business_log AS l
    SET info_cancel = coalesce(l.info_cancel, '{}'::jsonb) || jsonb_build_object('output', p_output)
                      || CASE WHEN l.status = 'C' THEN jsonb_build_object('error', coalesce(p_error, v_not_executed)) ELSE '{}'::jsonb END,
        completed_at = CASE WHEN l.status = 'C' THEN l.completed_at ELSE now() END
    WHERE l.tenant_id = p_tenant_id AND l.transaction_id = p_transaction_id
    RETURNING l.status INTO v_row_status;
    GET DIAGNOSTICS p_rows = ROW_COUNT;
    IF p_rows > 0 AND p_idempotency_key IS NOT NULL THEN
        -- A chave concluída devolve 1 em p_rows, o mesmo valor que a linha do log deixou.
        CALL bks.spx_idempotency(p_tenant_id, v_channel, p_idempotency_key, p_transaction_code,
                                 p_action, c_failed, p_transaction_id, NULL, coalesce(p_error, v_not_executed), NULL, NULL, p_rows,
                                 p_fail_completed => v_row_status = 'C');
    END IF;
END;
$$;

COMMENT ON PROCEDURE bks.spx_log_transaction(smallint, smallint, text, text, text, text, text, text, text, date, jsonb, jsonb, jsonb, jsonb, bigint, bigint, integer, text) IS
    'Escreve o log de negócio da spt em duas etapas por action: a 1 antes do negócio, a 2 depois. A etapa 1 do Execute com chave não insere, e devolve p_rows = 0, quando a chave existe e não está em andamento; lê a chave sob lock compartilhado. A etapa 2 do Confirm e a do Cancel concluem a chave, quando há chave; a do Confirm grava a saída do Confirm ou, vazia, a do Execute. A etapa 1 do Cancel marca só a linha P sem marca com p_expected_status Executed ou nulo, e só a C sem marca com Confirmed; a etapa 2 sobre a C grava os erros em info_cancel, mantém o completed_at e conclui em erro a chave já concluída com sucesso. Lança 22023 para p_expected_status fora de Executed e Confirmed no Cancel, etapa fora de 1 e 2 e action sem exatamente um bit de transição.';
