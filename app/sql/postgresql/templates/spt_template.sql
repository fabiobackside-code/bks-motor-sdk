-- Template normativo da spt: copie, renomeie para o schema do consumidor e preencha os pontos de negócio.
-- Não faz parte da instalação e não é aplicado na base.
-- O bloco Cancel tem dois ramos, pelo p_expected_status, e quem escreve a spt implementa os dois.
CREATE OR REPLACE PROCEDURE spt_template(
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
    c_persists   constant boolean  := true;
    c_source     constant text     := 'spt_template';
    v_transition integer := p_action & (c_execute | c_confirm | c_cancel);
    v_register   boolean := (p_action & c_register) <> 0 AND v_transition <> 0;
    v_rows       integer;
    v_context    text;
    v_rule_in_spt boolean := coalesce((p_context -> 'bks' ->> 'rule_in_spt')::boolean, false);
BEGIN
    p_status := 0;
    p_error := NULL;
    p_payload_out := NULL;

    -- [bloco] Validate
    IF (p_action & c_validate) <> 0 THEN
        -- Negócio: validação, só consulta. Na recusa, preencha p_status e p_error e saia com RETURN.
        -- Ponto de regra: só age com v_rule_in_spt, lido de p_context -> 'bks' ->> 'rule_in_spt'.
        IF v_rule_in_spt THEN
            -- Regra: a validação que o catálogo declarou na spt. Recuse como acima.
            NULL;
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
                p_expected_status => p_expected_status, p_transaction_id => p_transaction_id, p_rows => v_rows);
            IF v_rows = 0 THEN
                -- Confirm ou Cancel sem linha a decidir: outra decisão chegou antes ou a transação não está pendente.
                -- Execute com a chave já concluída: a execução foi encerrada e a spt chegou atrasada.
                IF v_transition IN (c_confirm, c_cancel) THEN
                    p_status := 60701;
                    p_error := jsonb_build_object('type', 'Business', 'code', 60701,
                        'message', format('não há transação %s pendente a decidir', p_transaction_id), 'source', c_source);
                ELSE
                    p_status := 60708;
                    p_error := jsonb_build_object('type', 'Business', 'code', 60708,
                        'message', 'A execução já foi encerrada', 'source', c_source);
                END IF;
                RETURN;
            END IF;
        END IF;

        -- [bloco] Execute
        IF v_transition = c_execute THEN
            -- Negócio: grave aqui com p_transaction_id e devolva o resultado em p_payload_out.
            -- Ponto de regra: só age com v_rule_in_spt, lido de p_context -> 'bks' ->> 'rule_in_spt'.
            IF v_rule_in_spt THEN
                -- Regra: a decisão que o catálogo declarou na spt. Recuse como no bloco de exceção.
                NULL;
            END IF;
        END IF;

        -- [bloco] Confirm
        IF v_transition = c_confirm THEN
            -- Negócio: efetive o que o Execute deixou pendente.
            NULL;
        END IF;

        -- [bloco] Cancel
        IF v_transition = c_cancel THEN
            IF p_expected_status = 'Confirmed' THEN
                -- Negócio: desfaça o que o Confirm efetivou; vem do estorno automático da confirmada.
                NULL;
            ELSE
                -- Ramo Executed: a pendente não tem confirmação a desfazer.
                NULL;
            END IF;
            -- Negócio: desfaça o que o Execute gravou.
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
