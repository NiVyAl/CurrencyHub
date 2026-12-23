CREATE TABLE IF NOT EXISTS "user" (
	id uuid PRIMARY KEY,
	name varchar(100) NOT NULL UNIQUE,
	password_hash text NOT NULL,
	created_at timestamptz NOT NULL DEFAULT now()
);

CREATE TABLE IF NOT EXISTS currency (
	id varchar(32) PRIMARY KEY,
	code varchar(3) NOT NULL UNIQUE,
	name varchar(200) NOT NULL,
	rate numeric(20, 10) NOT NULL CHECK (rate > 0),
	updated_at timestamptz NOT NULL
);

CREATE TABLE IF NOT EXISTS user_favorite_currency (
	user_id uuid NOT NULL REFERENCES "user" (id) ON DELETE CASCADE,
	currency_id varchar(32) NOT NULL REFERENCES currency (id) ON DELETE CASCADE,
	PRIMARY KEY (user_id, currency_id)
);

CREATE TABLE IF NOT EXISTS revoked_jwt (
	token_id varchar(128) PRIMARY KEY,
	expires_at timestamptz NOT NULL
);

CREATE INDEX IF NOT EXISTS ix_revoked_jwt_expires_at ON revoked_jwt (expires_at);
