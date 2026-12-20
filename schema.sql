-- TDP D1 schema
-- Deliberately excludes citizen identity, card numbers, photographs and card-derived fields.
CREATE TABLE IF NOT EXISTS app_settings (
  config_key TEXT PRIMARY KEY,
  config_value TEXT NOT NULL,
  updated_at TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP
);
INSERT OR IGNORE INTO app_settings (config_key, config_value)
VALUES ('app_version', '0.1.0'),
       ('card_data_policy', 'never_persist_card_data');

-- Private, password-protected PDFs. Store only opaque token hashes and
-- PBKDF2 password verifiers; never store citizen identifiers or birth dates.
CREATE TABLE IF NOT EXISTS private_documents (
  token_hash TEXT PRIMARY KEY,
  object_key TEXT NOT NULL UNIQUE,
  password_salt TEXT NOT NULL,
  password_hash TEXT NOT NULL,
  created_at INTEGER NOT NULL,
  attempts INTEGER NOT NULL DEFAULT 0,
  locked_until INTEGER NOT NULL DEFAULT 0,
  last_attempt_at INTEGER NOT NULL DEFAULT 0
);
CREATE INDEX IF NOT EXISTS idx_private_documents_created_at
  ON private_documents(created_at);

-- Upload throttling stores a one-way IP fingerprint, not the source IP address.
CREATE TABLE IF NOT EXISTS document_upload_limits (
  ip_hash TEXT PRIMARY KEY,
  window_started INTEGER NOT NULL,
  uploads INTEGER NOT NULL DEFAULT 0
);
