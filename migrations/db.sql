PRAGMA foreign_keys = ON;

CREATE TABLE IF NOT EXISTS users (
    user_id TEXT NOT NULL PRIMARY KEY,
    display_name TEXT NOT NULL,
    created_utc TEXT NOT NULL
);

CREATE TABLE IF NOT EXISTS roles (
    role_id INTEGER NOT NULL PRIMARY KEY,
    role_name TEXT NOT NULL UNIQUE
);

CREATE TABLE IF NOT EXISTS chats (
    chat_id TEXT NOT NULL PRIMARY KEY,
    user_id TEXT NOT NULL,
    title TEXT NOT NULL,
    created_utc TEXT NOT NULL,
    updated_utc TEXT NOT NULL,
    FOREIGN KEY(user_id) REFERENCES users(user_id) ON DELETE CASCADE
);

CREATE TABLE IF NOT EXISTS messages (
    message_id TEXT NOT NULL PRIMARY KEY,
    chat_id TEXT NOT NULL,
    role_id INTEGER NOT NULL,
    sequence_no INTEGER NOT NULL,
    content TEXT NOT NULL,
    created_utc TEXT NOT NULL,
    FOREIGN KEY(chat_id) REFERENCES chats(chat_id) ON DELETE CASCADE,
    FOREIGN KEY(role_id) REFERENCES roles(role_id),
    UNIQUE(chat_id, sequence_no)
);

CREATE INDEX IF NOT EXISTS idx_chats_user_updated ON chats(user_id, updated_utc DESC);
CREATE INDEX IF NOT EXISTS idx_messages_chat_sequence ON messages(chat_id, sequence_no);

INSERT OR IGNORE INTO roles (role_id, role_name) VALUES
    (1, 'system'),
    (2, 'user'),
    (3, 'assistant');
