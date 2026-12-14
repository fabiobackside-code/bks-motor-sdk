-- Restringe as tabelas do motor às rotinas dele: o papel de runtime só lê as tabelas e executa as rotinas.
CREATE OR REPLACE PROCEDURE bks.spx_grant_runtime(p_role text)
LANGUAGE plpgsql
AS $$
DECLARE
    v_routine regprocedure;
BEGIN
    IF p_role IS NULL OR NOT EXISTS (SELECT 1 FROM pg_roles WHERE rolname = p_role) THEN
        RAISE EXCEPTION 'bks.spx_grant_runtime: papel % inexistente', p_role USING ERRCODE = '22023';
    END IF;

    FOR v_routine IN
        SELECT p.oid::regprocedure
        FROM pg_proc AS p JOIN pg_namespace AS n ON n.oid = p.pronamespace
        WHERE n.nspname = 'bks' AND p.proname <> 'spx_grant_runtime'
    LOOP
        EXECUTE format('ALTER ROUTINE %s SECURITY DEFINER SET search_path = pg_catalog, bks, pg_temp', v_routine);
        EXECUTE format('REVOKE ALL ON ROUTINE %s FROM PUBLIC', v_routine);
        EXECUTE format('GRANT EXECUTE ON ROUTINE %s TO %I', v_routine, p_role);
    END LOOP;

    EXECUTE 'REVOKE ALL ON ALL TABLES IN SCHEMA bks FROM PUBLIC';
    EXECUTE 'REVOKE ALL ON ALL SEQUENCES IN SCHEMA bks FROM PUBLIC';
    EXECUTE format('REVOKE ALL ON ALL TABLES IN SCHEMA bks FROM %I', p_role);
    EXECUTE format('REVOKE ALL ON ALL SEQUENCES IN SCHEMA bks FROM %I', p_role);
    EXECUTE format('GRANT USAGE ON SCHEMA bks TO %I', p_role);
    EXECUTE format('GRANT SELECT ON ALL TABLES IN SCHEMA bks TO %I', p_role);
    EXECUTE format('REVOKE ALL ON ROUTINE bks.spx_grant_runtime(text) FROM PUBLIC, %I', p_role);
END;
$$;

COMMENT ON PROCEDURE bks.spx_grant_runtime(text) IS
    'Concede ao papel de runtime leitura das tabelas e execução das rotinas do motor, que passam a rodar como o dono com search_path fixo; nenhuma escrita direta. Chamada pelo dono no deploy; papel inexistente lança 22023.';
