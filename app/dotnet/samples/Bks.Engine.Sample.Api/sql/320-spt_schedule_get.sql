-- Consulta: devolve a agenda do médico do campo registry, ou de todos com o campo nulo.
CREATE OR REPLACE PROCEDURE clinic.spt_schedule_get(
    p_tenant_id          text,
    p_user_id            text,
    p_approver_id        text,
    p_channel            text,
    p_device_id          text,
    p_transaction_code   text,
    p_idempotency_key    text,
    p_action             smallint,
    p_expected_status    text,
    p_target_status      text,
    p_reference_date     date,
    INOUT p_transaction_id bigint,
    p_correlation_id     uuid,
    p_trace_id           text,
    p_span_id            text,
    p_context            jsonb,
    p_payload            jsonb,
    INOUT p_payload_out  jsonb,
    INOUT p_error        jsonb,
    INOUT p_status       integer)
LANGUAGE plpgsql
AS $$
DECLARE
    c_validate   constant smallint := 1;
    c_execute    constant smallint := 2;
    c_confirm    constant smallint := 4;
    c_cancel     constant smallint := 8;
    c_register   constant smallint := 16;
    c_persists   constant boolean  := false;
    c_source     constant text     := 'clinic.spt_schedule_get';
    v_transition integer := p_action & (c_execute | c_confirm | c_cancel);
    v_register   boolean := (p_action & c_register) <> 0 AND v_transition <> 0;
    v_rows       integer;
    v_context    text;
    v_registry   text := p_payload ->> 'registry';
BEGIN
    p_status := 0;
    p_error := NULL;
    p_payload_out := NULL;

    -- [bloco] Validate
    IF (p_action & c_validate) <> 0 THEN
        IF v_registry IS NOT NULL
           AND NOT EXISTS (SELECT 1 FROM clinic.doctor WHERE tenant_id = p_tenant_id AND registry = v_registry) THEN
            p_status := 62302;
            p_error := jsonb_build_object('type', 'Business', 'code', 62302,
                'message', 'Médico não encontrado.', 'source', c_source);
            RETURN;
        END IF;
        IF v_transition = 0 THEN
            RETURN;
        END IF;
    END IF;

    -- [bloco] Guarda do registro
    IF c_persists AND v_transition <> 0 AND (p_action & c_register) = 0 THEN
        p_status := 50600;
        p_error := jsonb_build_object('type', 'Infrastructure', 'code', 50600,
            'message', 'A transação persiste, mas a chamada não traz o registro.', 'source', c_source);
        RETURN;
    END IF;

    IF v_transition = 0 THEN
        RETURN;
    END IF;

    BEGIN
        -- [bloco] Registro, etapa 1
        IF v_register THEN
            CALL bks.spx_log_transaction(
                p_stage => 1::smallint, p_action => p_action, p_tenant_id => p_tenant_id, p_channel => p_channel,
                p_idempotency_key => p_idempotency_key, p_user_id => p_user_id, p_device_id => p_device_id,
                p_transaction_code => p_transaction_code, p_approver_id => p_approver_id,
                p_reference_date => p_reference_date, p_context => p_context, p_input => p_payload,
                p_reversal_of => NULL, p_transaction_id => p_transaction_id, p_rows => v_rows);
            IF v_rows = 0 THEN
                RETURN;
            END IF;
        END IF;

        -- [bloco] Execute
        IF v_transition = c_execute THEN
            SELECT jsonb_build_object('appointments', coalesce(jsonb_agg(jsonb_build_object(
                       'registry', a.registry, 'patient', a.patient_name, 'starts_at', a.starts_at) ORDER BY a.starts_at), '[]'::jsonb))
              INTO p_payload_out
              FROM clinic.appointment AS a
             WHERE a.tenant_id = p_tenant_id AND (v_registry IS NULL OR a.registry = v_registry);
        END IF;

        -- [bloco] Confirm
        IF v_transition = c_confirm THEN
            NULL;
        END IF;

        -- [bloco] Cancel
        IF v_transition = c_cancel THEN
            NULL;
        END IF;

        -- [bloco] Registro, etapa 2
        IF v_register THEN
            CALL bks.spx_log_transaction(
                p_stage => 2::smallint, p_action => p_action, p_tenant_id => p_tenant_id, p_channel => p_channel,
                p_idempotency_key => p_idempotency_key, p_user_id => p_user_id, p_device_id => p_device_id,
                p_transaction_code => p_transaction_code, p_output => p_payload_out,
                p_error => CASE WHEN v_transition = c_cancel THEN coalesce(p_payload -> 'error', p_error) ELSE p_error END,
                p_transaction_id => p_transaction_id, p_rows => v_rows);
        END IF;
    EXCEPTION
        WHEN OTHERS THEN
            -- Recusa de negócio: preencha p_status e p_error e lance a exceção que desfaz o bloco.
            IF p_status = 0 THEN
                GET STACKED DIAGNOSTICS v_context = PG_EXCEPTION_CONTEXT;
                p_status := 50500;
                p_error := jsonb_build_object('type', 'Infrastructure', 'code', 50500,
                    'message', 'A spt falhou de forma inesperada.', 'source', c_source, 'sqlstate', SQLSTATE,
                    'routine', array_to_string(regexp_match(v_context, 'function ([^(\s]+)\([^)]*\) (line \d+)'), ' '));
            END IF;
            p_payload_out := NULL;
            RETURN;
    END;

    -- [bloco] COMMIT
    COMMIT;
END;
$$;

COMMENT ON PROCEDURE clinic.spt_schedule_get(text, text, text, text, text, text, text, smallint, text, text, date, bigint, uuid, text, text, jsonb, jsonb, jsonb, jsonb, integer) IS
    'Consulta, com c_persists falso: o Validate recusa o médico que não existe com 62302, e o Execute devolve as consultas dele, ou de todos.';
