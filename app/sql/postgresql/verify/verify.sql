-- Confere a instalação: a falta de um objeto, ou da versão, lança exceção que o nomeia.
DO $$
DECLARE
    v_name text;
    v_kind text;
BEGIN
    FOR v_name, v_kind IN
        SELECT * FROM (VALUES
            ('bks.schema_version', 'table'),
            ('bks.transaction_catalog', 'table'),
            ('bks.business_log', 'table'),
            ('bks.idempotency', 'table'),
            ('bks.idempotency_attempt', 'table'),
            ('bks.transaction_id_seq', 'sequence'),
            ('bks.ux_transaction_catalog_active', 'index'),
            ('bks.ux_business_log_key', 'index'),
            ('bks.ux_business_log_active_reversal', 'index'),
            ('bks.ix_business_log_pending', 'index'),
            ('bks.fcn_idempotency', 'routine'),
            ('bks.fcn_idempotency_attempt', 'routine'),
            ('bks.spx_idempotency', 'routine'),
            ('bks.spx_log_transaction', 'routine'),
            ('bks.spx_recover_transaction', 'routine'),
            ('bks.spx_reverse_transaction', 'routine'),
            ('bks.spx_grant_runtime', 'routine')
        ) AS expected (name, kind)
    LOOP
        IF v_kind = 'routine' THEN
            IF NOT EXISTS (
                SELECT 1 FROM pg_proc AS p JOIN pg_namespace AS n ON n.oid = p.pronamespace
                WHERE n.nspname || '.' || p.proname = v_name) THEN
                RAISE EXCEPTION 'bks verify: falta a rotina %', v_name;
            END IF;
        ELSIF to_regclass(v_name) IS NULL THEN
            RAISE EXCEPTION 'bks verify: falta % %', v_kind, v_name;
        END IF;
    END LOOP;

    IF (SELECT count(*) FROM information_schema.columns
        WHERE table_schema = 'bks' AND table_name = 'idempotency' AND column_name IN ('user_id', 'device_id')) <> 2 THEN
        RAISE EXCEPTION 'bks verify: falta user_id ou device_id em bks.idempotency';
    END IF;

    FOR v_name, v_kind IN
        SELECT * FROM (VALUES
            ('spx_log_transaction', 'p_expected_status'),
            ('spx_idempotency', 'p_fail_completed')
        ) AS expected (routine, parameter)
    LOOP
        IF NOT EXISTS (
            SELECT 1 FROM pg_proc AS p
            WHERE p.pronamespace = 'bks'::regnamespace AND p.proname = v_name AND v_kind = ANY (p.proargnames)) THEN
            RAISE EXCEPTION 'bks verify: falta o parâmetro % em bks.%', v_kind, v_name;
        END IF;
    END LOOP;

    IF NOT EXISTS (SELECT 1 FROM bks.schema_version WHERE version = '1.0.0') THEN
        RAISE EXCEPTION 'bks verify: falta a versão 1.0.0 em bks.schema_version';
    END IF;
END;
$$;
