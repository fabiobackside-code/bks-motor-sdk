-- As sete linhas do catálogo da API de exemplo, com log, chave e regra como cada transação declara.
INSERT INTO bks.transaction_catalog
    (transaction_code, version, spt_name, input_schema, output_schema, active, timeout_seconds,
     writes_log, uses_idempotency, rule_in_spt)
VALUES
    ('WALLET.PASSWORD.VALIDATE', 1, 'wallet.spt_password_validate',
     '{"$schema": "http://json-schema.org/draft-07/schema#", "type": "object", "properties": {"account_id": {"type": "string", "minLength": 1}, "password": {"type": "string", "minLength": 1}}, "required": ["account_id", "password"], "additionalProperties": false}'::jsonb,
     '{"$schema": "http://json-schema.org/draft-07/schema#", "type": "object", "properties": {"valid": {"type": "boolean"}}, "required": ["valid"], "additionalProperties": false}'::jsonb,
     true, 30, false, false, false),
    ('WALLET.BALANCE.GET', 1, 'wallet.spt_balance_get',
     '{"$schema": "http://json-schema.org/draft-07/schema#", "type": "object", "properties": {"account_id": {"type": "string", "minLength": 1}}, "required": ["account_id"], "additionalProperties": false}'::jsonb,
     '{"$schema": "http://json-schema.org/draft-07/schema#", "type": "object", "properties": {"account_id": {"type": "string"}, "balance": {"type": "number"}}, "required": ["account_id", "balance"], "additionalProperties": false}'::jsonb,
     true, 30, false, false, false),
    ('WALLET.PAYMENT', 1, 'wallet.spt_payment',
     '{"$schema": "http://json-schema.org/draft-07/schema#", "type": "object", "properties": {"account_id": {"type": "string", "minLength": 1}, "amount": {"type": "number", "exclusiveMinimum": 0}}, "required": ["account_id", "amount"], "additionalProperties": false}'::jsonb,
     '{"$schema": "http://json-schema.org/draft-07/schema#", "type": "object", "properties": {"transaction_id": {"type": "integer"}, "account_id": {"type": "string"}, "amount": {"type": "number"}}, "required": ["transaction_id", "account_id", "amount"], "additionalProperties": false}'::jsonb,
     true, 30, true, true, false),
    ('GYM.STUDENT.CREATE', 1, 'gym.spt_student_create',
     '{"$schema": "http://json-schema.org/draft-07/schema#", "type": "object", "properties": {"name": {"type": "string", "minLength": 1}, "birth_date": {"type": "string", "format": "date"}}, "required": ["name", "birth_date"], "additionalProperties": false}'::jsonb,
     '{"$schema": "http://json-schema.org/draft-07/schema#", "type": "object", "properties": {"transaction_id": {"type": "integer"}}, "required": ["transaction_id"], "additionalProperties": false}'::jsonb,
     true, 30, true, true, false),
    ('GYM.WORKOUT.GET', 1, 'gym.spt_workout_get',
     '{"$schema": "http://json-schema.org/draft-07/schema#", "type": "object", "properties": {"weekday": {"type": "integer", "minimum": 1, "maximum": 7}}, "required": ["weekday"], "additionalProperties": false}'::jsonb,
     '{"$schema": "http://json-schema.org/draft-07/schema#", "type": "object", "properties": {"weekday": {"type": "integer"}, "title": {"type": "string"}, "exercises": {"type": "array", "items": {"type": "string"}}}, "required": ["weekday", "title", "exercises"], "additionalProperties": false}'::jsonb,
     true, 30, false, false, false),
    ('CLINIC.DOCTOR.CREATE', 1, 'clinic.spt_doctor_create',
     '{"$schema": "http://json-schema.org/draft-07/schema#", "type": "object", "properties": {"registry": {"type": "string", "minLength": 1}, "name": {"type": "string", "minLength": 1}}, "required": ["registry", "name"], "additionalProperties": false}'::jsonb,
     '{"$schema": "http://json-schema.org/draft-07/schema#", "type": "object", "properties": {"transaction_id": {"type": "integer"}}, "required": ["transaction_id"], "additionalProperties": false}'::jsonb,
     true, 30, true, true, true),
    ('CLINIC.SCHEDULE.GET', 1, 'clinic.spt_schedule_get',
     '{"$schema": "http://json-schema.org/draft-07/schema#", "type": "object", "properties": {"registry": {"type": ["string", "null"], "minLength": 1}}, "required": ["registry"], "additionalProperties": false}'::jsonb,
     '{"$schema": "http://json-schema.org/draft-07/schema#", "type": "object", "properties": {"appointments": {"type": "array", "items": {"type": "object"}}}, "required": ["appointments"], "additionalProperties": false}'::jsonb,
     true, 30, false, false, false)
ON CONFLICT ON CONSTRAINT pk_transaction_catalog DO NOTHING;
