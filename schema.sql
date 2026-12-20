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
