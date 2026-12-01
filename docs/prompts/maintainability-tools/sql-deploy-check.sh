#!/usr/bin/env bash
# Prova de deploy dos scripts do motor num PostgreSQL descartável, para o parecer de manutenibilidade.
# Uso: bash sql-deploy-check.sh <raiz do projeto> [porta]
# Sobe postgres:18-alpine local, aplica a instalação duas vezes, roda o verify.sql e três sondas:
# deriva de tabela que o IF NOT EXISTS esconde, sobrecarga que o verify não vê e o erro do Cancel nas
# samples. Derruba o contêiner no fim, com ou sem falha.
set -u
# no Git Bash do Windows, impede a conversão de /sql em caminho do host
export MSYS_NO_PATHCONV=1
ROOT="${1:?raiz do projeto}"
PORT="${2:-55440}"
NAME="bks-sql-maint-${PORT}"
command -v cygpath >/dev/null && ROOT="$(cygpath -m "${ROOT}")"
SQL="${ROOT}/app/sql/postgresql"

cleanup() { docker rm -f "${NAME}" >/dev/null 2>&1; }
trap cleanup EXIT

docker run --rm -d --name "${NAME}" -e POSTGRES_HOST_AUTH_METHOD=trust -p "127.0.0.1:${PORT}:5432" postgres:18-alpine >/dev/null
for _ in $(seq 1 60); do
  docker exec "${NAME}" pg_isready -U postgres -q && break
  sleep 1
done
# o entrypoint reinicia o servidor uma vez; espera a segunda subida
sleep 3
until docker exec "${NAME}" pg_isready -U postgres -q; do sleep 1; done
docker cp "${SQL}" "${NAME}:/sql" >/dev/null || { echo "docker cp falhou"; exit 1; }

psql_db() { docker exec -i "${NAME}" psql -U postgres -d "$1" -v ON_ERROR_STOP=1 -q -X "${@:2}"; }
newdb() { docker exec "${NAME}" psql -U postgres -q -X -c "CREATE DATABASE $1" >/dev/null; }
install() {
  local db="$1" f
  for dir in tables functions procedures version; do
    for f in $(docker exec "${NAME}" sh -c "ls /sql/${dir}/*.sql 2>/dev/null | sort"); do
      docker exec "${NAME}" psql -U postgres -d "${db}" -v ON_ERROR_STOP=1 -q -X -f "${f}" >/dev/null || { echo "FALHOU ${f}"; return 1; }
    done
  done
}
verify() { docker exec "${NAME}" psql -U postgres -d "$1" -v ON_ERROR_STOP=1 -q -X -f /sql/verify/verify.sql 2>&1; }

echo "== 1. instalação numa base nova"
newdb t1
start=$(date +%s%N); install t1 && echo "ok, $(( ($(date +%s%N) - start) / 1000000 )) ms"
echo "== 2. instalação repetida"
install t1 && echo "ok"
echo "== 3. verify.sql (saída vazia = ok)"
echo "[$(verify t1)]"
echo "== 4. objetos do schema bks"
psql_db t1 -At -c "SELECT 'tabelas=' || count(*) FILTER (WHERE c.relkind = 'r') || ' indices=' || count(*) FILTER (WHERE c.relkind = 'i') || ' sequencias=' || count(*) FILTER (WHERE c.relkind = 'S') FROM pg_class c JOIN pg_namespace n ON n.oid = c.relnamespace WHERE n.nspname = 'bks'"
psql_db t1 -At -c "SELECT p.proname || ' sobrecargas=' || count(*) FROM pg_proc p JOIN pg_namespace n ON n.oid = p.pronamespace WHERE n.nspname = 'bks' GROUP BY p.proname ORDER BY 1"
psql_db t1 -At -c "SELECT 'versoes=' || string_agg(version, ',') FROM bks.schema_version"

echo "== 5. sonda: tabela de catálogo anterior às três declarações; a instalação passa por cima?"
newdb t2
psql_db t2 -c "CREATE SCHEMA bks; CREATE TABLE bks.transaction_catalog (transaction_code text NOT NULL, version integer NOT NULL, spt_name text NOT NULL, input_schema jsonb NOT NULL, output_schema jsonb NOT NULL, active boolean NOT NULL DEFAULT true, timeout_seconds integer NOT NULL DEFAULT 30, created_at timestamptz NOT NULL DEFAULT now(), CONSTRAINT pk_transaction_catalog PRIMARY KEY (transaction_code, version));" >/dev/null
install t2 && echo "instalação: ok"
echo "verify: [$(verify t2)]"
psql_db t2 -At -c "SELECT 'colunas writes_log/uses_idempotency/rule_in_spt presentes=' || count(*) FROM information_schema.columns WHERE table_schema = 'bks' AND table_name = 'transaction_catalog' AND column_name IN ('writes_log', 'uses_idempotency', 'rule_in_spt')"

echo "== 6. sonda: sobrecarga antiga da spx_log_transaction ao lado da atual; o verify vê?"
newdb t3
install t3 >/dev/null
psql_db t3 -c "CREATE PROCEDURE bks.spx_log_transaction(p_stage smallint, p_action smallint) LANGUAGE plpgsql AS \$\$ BEGIN NULL; END; \$\$;" >/dev/null
echo "verify: [$(verify t3)]"
psql_db t3 -At -c "SELECT 'sobrecargas de spx_log_transaction=' || count(*) FROM pg_proc WHERE proname = 'spx_log_transaction'"

echo "== 7. sonda: o Cancel da sample de estorno grava na chave o erro mandado pelo motor?"
newdb t4
install t4 >/dev/null
for f in $(docker exec "${NAME}" sh -c "ls /sql/samples/*.sql | sort"); do
  docker exec "${NAME}" psql -U postgres -d t4 -v ON_ERROR_STOP=1 -q -X -f "${f}" >/dev/null
done
psql_db t4 -At <<'SQL'
\set err '{"type": "Infrastructure", "code": 50999, "message": "causa do motor", "source": "engine"}'
CREATE TEMP TABLE r (k text, id bigint);
-- original k1: Execute|Register e Confirm|Register
CALL bks.spx_idempotency('t', '', 'k1', 'NOTE', 2::smallint, 1::smallint);
DO $$ DECLARE v_id bigint; v_out jsonb; v_err jsonb; v_st integer; BEGIN
  CALL bks_sample.spt_sample_note(p_tenant_id => 't', p_user_id => 'u', p_approver_id => NULL, p_channel => '', p_device_id => 'd',
    p_transaction_code => 'NOTE', p_idempotency_key => 'k1', p_action => 18::smallint, p_expected_status => NULL, p_target_status => NULL,
    p_reference_date => NULL, p_transaction_id => v_id, p_correlation_id => NULL, p_trace_id => NULL, p_span_id => NULL,
    p_context => NULL, p_payload => '{"text": "nota"}', p_payload_out => v_out, p_error => v_err, p_status => v_st);
  INSERT INTO r VALUES ('k1', v_id);
END $$;
DO $$ DECLARE v_id bigint := (SELECT id FROM r WHERE k = 'k1'); v_out jsonb; v_err jsonb; v_st integer; BEGIN
  CALL bks_sample.spt_sample_note(p_tenant_id => 't', p_user_id => 'u', p_approver_id => NULL, p_channel => '', p_device_id => 'd',
    p_transaction_code => 'NOTE', p_idempotency_key => 'k1', p_action => 20::smallint, p_expected_status => NULL, p_target_status => NULL,
    p_reference_date => NULL, p_transaction_id => v_id, p_correlation_id => NULL, p_trace_id => NULL, p_span_id => NULL,
    p_context => NULL, p_payload => '{"text": "nota"}', p_payload_out => v_out, p_error => v_err, p_status => v_st);
END $$;
-- nota k3: Execute|Register e Cancel|Register com o erro do motor no p_payload
CALL bks.spx_idempotency('t', '', 'k3', 'NOTE', 2::smallint, 1::smallint);
DO $$ DECLARE v_id bigint; v_out jsonb; v_err jsonb; v_st integer; BEGIN
  CALL bks_sample.spt_sample_note(p_tenant_id => 't', p_user_id => 'u', p_approver_id => NULL, p_channel => '', p_device_id => 'd',
    p_transaction_code => 'NOTE', p_idempotency_key => 'k3', p_action => 18::smallint, p_expected_status => NULL, p_target_status => NULL,
    p_reference_date => NULL, p_transaction_id => v_id, p_correlation_id => NULL, p_trace_id => NULL, p_span_id => NULL,
    p_context => NULL, p_payload => '{"text": "outra"}', p_payload_out => v_out, p_error => v_err, p_status => v_st);
  INSERT INTO r VALUES ('k3', v_id);
END $$;
DO $$ DECLARE v_id bigint := (SELECT id FROM r WHERE k = 'k3'); v_out jsonb; v_err jsonb; v_st integer; BEGIN
  CALL bks_sample.spt_sample_note(p_tenant_id => 't', p_user_id => 'u', p_approver_id => NULL, p_channel => '', p_device_id => 'd',
    p_transaction_code => 'NOTE', p_idempotency_key => 'k3', p_action => 24::smallint, p_expected_status => NULL, p_target_status => NULL,
    p_reference_date => NULL, p_transaction_id => v_id, p_correlation_id => NULL, p_trace_id => NULL, p_span_id => NULL,
    p_context => NULL, p_payload => '{"text": "outra", "error": {"type": "Infrastructure", "code": 50999, "message": "causa do motor", "source": "engine"}}',
    p_payload_out => v_out, p_error => v_err, p_status => v_st);
END $$;
-- estorno k2 da original k1: Execute|Register e Cancel|Register com o mesmo erro do motor
CALL bks.spx_idempotency('t', '', 'k2', 'NOTE_REV', 2::smallint, 1::smallint);
DO $$ DECLARE v_id bigint; v_out jsonb; v_err jsonb; v_st integer; v_orig bigint := (SELECT id FROM r WHERE k = 'k1'); BEGIN
  CALL bks_sample.spt_sample_note_reversal(p_tenant_id => 't', p_user_id => 'u', p_approver_id => NULL, p_channel => '', p_device_id => 'd',
    p_transaction_code => 'NOTE_REV', p_idempotency_key => 'k2', p_action => 18::smallint, p_expected_status => NULL, p_target_status => NULL,
    p_reference_date => NULL, p_transaction_id => v_id, p_correlation_id => NULL, p_trace_id => NULL, p_span_id => NULL,
    p_context => NULL, p_payload => jsonb_build_object('original_transaction_id', v_orig), p_payload_out => v_out, p_error => v_err, p_status => v_st);
  INSERT INTO r VALUES ('k2', v_id);
END $$;
DO $$ DECLARE v_id bigint := (SELECT id FROM r WHERE k = 'k2'); v_out jsonb; v_err jsonb; v_st integer; v_orig bigint := (SELECT id FROM r WHERE k = 'k1'); BEGIN
  CALL bks_sample.spt_sample_note_reversal(p_tenant_id => 't', p_user_id => 'u', p_approver_id => NULL, p_channel => '', p_device_id => 'd',
    p_transaction_code => 'NOTE_REV', p_idempotency_key => 'k2', p_action => 24::smallint, p_expected_status => NULL, p_target_status => NULL,
    p_reference_date => NULL, p_transaction_id => v_id, p_correlation_id => NULL, p_trace_id => NULL, p_span_id => NULL,
    p_context => NULL, p_payload => jsonb_build_object('original_transaction_id', v_orig,
      'error', '{"type": "Infrastructure", "code": 50999, "message": "causa do motor", "source": "engine"}'::jsonb),
    p_payload_out => v_out, p_error => v_err, p_status => v_st);
END $$;
SELECT idempotency_key || ' status=' || status || ' erro=' || coalesce(error ->> 'code', '-') FROM bks.idempotency ORDER BY idempotency_key;
SQL
echo "== fim"
