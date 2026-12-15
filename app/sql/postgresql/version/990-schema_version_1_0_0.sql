-- Versão do esquema; roda por último na instalação.
INSERT INTO bks.schema_version (version, description)
VALUES ('1.0.0', 'Esquema inicial do motor: log de negócio, chave de idempotência, trilha, catálogo e rotinas.')
ON CONFLICT (version) DO NOTHING;
