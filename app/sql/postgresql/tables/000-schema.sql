-- Schema do motor. Instalação repetível.
CREATE SCHEMA IF NOT EXISTS bks;

COMMENT ON SCHEMA bks IS 'Objetos do motor de transações: log de negócio, chave de idempotência, trilha e catálogo.';
