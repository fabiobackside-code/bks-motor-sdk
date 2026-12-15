-- Carga de exemplo das consultas, no tenant demo do appsettings.json.
INSERT INTO wallet.account (tenant_id, account_id, password_hash, balance)
VALUES ('demo', 'acc-001', crypt('senha-001', gen_salt('bf')), 1500.00),
       ('demo', 'acc-002', crypt('senha-002', gen_salt('bf')), 42.50)
ON CONFLICT ON CONSTRAINT pk_account DO NOTHING;

INSERT INTO gym.workout (tenant_id, weekday, title, exercises)
VALUES ('demo', 1, 'Peito e tríceps', ARRAY['supino reto', 'crucifixo', 'tríceps na polia']),
       ('demo', 2, 'Costas e bíceps', ARRAY['puxada frontal', 'remada curvada', 'rosca direta']),
       ('demo', 3, 'Pernas', ARRAY['agachamento', 'leg press', 'cadeira extensora']),
       ('demo', 4, 'Ombros', ARRAY['desenvolvimento', 'elevação lateral']),
       ('demo', 5, 'Corpo inteiro', ARRAY['levantamento terra', 'flexão', 'prancha'])
ON CONFLICT ON CONSTRAINT pk_workout DO NOTHING;

INSERT INTO clinic.doctor (tenant_id, registry, name, confirmed)
VALUES ('demo', 'CRM-SP-100001', 'Dra. Beatriz Lima', true),
       ('demo', 'CRM-SP-100002', 'Dr. Carlos Souza', true)
ON CONFLICT ON CONSTRAINT uq_doctor_registry DO NOTHING;

INSERT INTO clinic.appointment (tenant_id, registry, patient_name, starts_at)
SELECT 'demo', 'CRM-SP-100001', 'Paciente A', timestamptz '2026-12-01 09:00-03'
 WHERE NOT EXISTS (SELECT 1 FROM clinic.appointment WHERE tenant_id = 'demo');
INSERT INTO clinic.appointment (tenant_id, registry, patient_name, starts_at)
SELECT 'demo', 'CRM-SP-100002', 'Paciente B', timestamptz '2026-12-01 10:30-03'
 WHERE (SELECT count(*) FROM clinic.appointment WHERE tenant_id = 'demo') = 1;
