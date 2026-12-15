-- Marca a original no Execute do estorno e desfaz a marca no Cancel dele; recusa em p_error, sem exceção.
CREATE OR REPLACE PROCEDURE bks.spx_reverse_transaction(
    p_tenant_id                text,
    p_original_transaction_id  bigint,
    p_reversal_transaction_id  bigint,
    p_undo                     boolean DEFAULT false,
    INOUT p_rows               integer DEFAULT NULL,
    INOUT p_error              jsonb   DEFAULT NULL)
LANGUAGE plpgsql
AS $$
DECLARE
    c_source constant text := 'bks.spx_reverse_transaction';
    v_original bks.business_log%ROWTYPE;
    v_reversal_status char(1);
BEGIN
    IF p_tenant_id IS NULL OR p_original_transaction_id IS NULL OR p_reversal_transaction_id IS NULL OR p_undo IS NULL THEN
        RAISE EXCEPTION 'bks.spx_reverse_transaction: p_tenant_id, p_original_transaction_id, p_reversal_transaction_id e p_undo são obrigatórios'
            USING ERRCODE = '22023';
    END IF;

    p_rows := 0;
    p_error := NULL;

    IF p_undo THEN
        SELECT l.status INTO v_reversal_status
        FROM bks.business_log AS l
        WHERE l.tenant_id = p_tenant_id AND l.transaction_id = p_reversal_transaction_id;

        -- O estorno confirmado só desfaz a marca quando a etapa 1 do Cancel já o marcou como desfeito.
        IF v_reversal_status = 'C' AND NOT EXISTS (
            SELECT 1 FROM bks.business_log AS l
            WHERE l.tenant_id = p_tenant_id AND l.transaction_id = p_reversal_transaction_id AND l.reversed_at IS NOT NULL) THEN
            p_error := jsonb_build_object('type', 'Business', 'code', 60604,
                'message', 'O estorno já foi confirmado e não desfaz a marca', 'source', c_source);
            RETURN;
        END IF;

        UPDATE bks.business_log AS l
        SET reversed_at = NULL, reversal_transaction_id = NULL
        WHERE l.tenant_id = p_tenant_id
          AND l.transaction_id = p_original_transaction_id
          AND l.reversal_transaction_id = p_reversal_transaction_id;
        GET DIAGNOSTICS p_rows = ROW_COUNT;
        RETURN;
    END IF;

    SELECT * INTO v_original
    FROM bks.business_log AS l
    WHERE l.tenant_id = p_tenant_id AND l.transaction_id = p_original_transaction_id
    FOR UPDATE;

    IF NOT FOUND THEN
        p_error := jsonb_build_object('type', 'Business', 'code', 60600,
            'message', 'A transação original não existe', 'source', c_source);
    ELSIF v_original.reversal_of IS NOT NULL THEN
        p_error := jsonb_build_object('type', 'Business', 'code', 60601,
            'message', 'A transação original é um estorno', 'source', c_source);
    ELSIF v_original.status <> 'C' THEN
        p_error := jsonb_build_object('type', 'Business', 'code', 60602,
            'message', 'A transação original não está confirmada', 'source', c_source);
    ELSIF v_original.reversed_at IS NOT NULL THEN
        p_error := jsonb_build_object('type', 'Business', 'code', 60603,
            'message', 'A transação original já foi estornada', 'source', c_source);
    ELSE
        UPDATE bks.business_log AS l
        SET reversed_at = now(), reversal_transaction_id = p_reversal_transaction_id
        WHERE l.tenant_id = p_tenant_id AND l.transaction_id = p_original_transaction_id;
        GET DIAGNOSTICS p_rows = ROW_COUNT;
    END IF;
END;
$$;

COMMENT ON PROCEDURE bks.spx_reverse_transaction(text, bigint, bigint, boolean, integer, jsonb) IS
    'Marca a transação original com o estorno, ou desfaz a marca com p_undo. Recusa em p_error, sem mudar nada: 60600 original ausente, 60601 original que é estorno, 60602 original não confirmada, 60603 original já estornada, 60604 estorno já confirmado no desfazer, salvo o confirmado que a etapa 1 do Cancel já marcou como desfeito.';
