-- Clínica: os médicos, um por registro no tenant, e as consultas marcadas.
CREATE SCHEMA IF NOT EXISTS clinic;

CREATE TABLE IF NOT EXISTS clinic.doctor (
    doctor_id      bigint  GENERATED ALWAYS AS IDENTITY,
    tenant_id      text    NOT NULL,
    registry       text    NOT NULL,
    name           text    NOT NULL,
    transaction_id bigint,
    confirmed      boolean NOT NULL,
    CONSTRAINT pk_doctor PRIMARY KEY (doctor_id),
    CONSTRAINT ck_doctor_confirmed CHECK (confirmed OR transaction_id IS NOT NULL),
    CONSTRAINT uq_doctor_registry UNIQUE (tenant_id, registry)
);

CREATE TABLE IF NOT EXISTS clinic.appointment (
    appointment_id bigint      GENERATED ALWAYS AS IDENTITY,
    tenant_id      text        NOT NULL,
    registry       text        NOT NULL,
    patient_name   text        NOT NULL,
    starts_at      timestamptz NOT NULL,
    CONSTRAINT pk_appointment PRIMARY KEY (appointment_id),
    CONSTRAINT fk_appointment_doctor FOREIGN KEY (tenant_id, registry) REFERENCES clinic.doctor (tenant_id, registry)
);

COMMENT ON SCHEMA clinic IS 'Domínio da clínica da API de exemplo.';
COMMENT ON TABLE clinic.doctor IS 'Médico da clínica; o registro é único no tenant.';
COMMENT ON COLUMN clinic.doctor.doctor_id IS 'Identificador do médico.';
COMMENT ON COLUMN clinic.doctor.tenant_id IS 'Tenant dono do cadastro.';
COMMENT ON COLUMN clinic.doctor.registry IS 'Registro profissional do médico.';
COMMENT ON COLUMN clinic.doctor.name IS 'Nome do médico.';
COMMENT ON COLUMN clinic.doctor.transaction_id IS 'Transação que cadastrou o médico; nula na carga de exemplo.';
COMMENT ON COLUMN clinic.doctor.confirmed IS 'Se o cadastro já foi efetivado; o Execute grava falso e o Confirm, verdadeiro.';
COMMENT ON CONSTRAINT ck_doctor_confirmed ON clinic.doctor IS 'Médico sem transação, o da carga, só entra confirmado.';
COMMENT ON TABLE clinic.appointment IS 'Consulta marcada com um médico.';
COMMENT ON COLUMN clinic.appointment.appointment_id IS 'Identificador da consulta.';
COMMENT ON COLUMN clinic.appointment.tenant_id IS 'Tenant dono da consulta.';
COMMENT ON COLUMN clinic.appointment.registry IS 'Registro do médico da consulta.';
COMMENT ON COLUMN clinic.appointment.patient_name IS 'Nome do paciente.';
COMMENT ON COLUMN clinic.appointment.starts_at IS 'Início da consulta.';
