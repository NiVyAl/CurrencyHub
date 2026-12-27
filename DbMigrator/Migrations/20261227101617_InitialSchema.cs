using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DbMigrator.Migrations
{
    /// <inheritdoc />
    public partial class InitialSchema : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                CREATE TABLE IF NOT EXISTS currency (
                    id varchar(32) PRIMARY KEY,
                    code varchar(3) NOT NULL CONSTRAINT currency_code_key UNIQUE,
                    name varchar(200) NOT NULL,
                    rate numeric(20, 10) NOT NULL CONSTRAINT currency_rate_check CHECK (rate > 0),
                    updated_at timestamptz NOT NULL
                );

                CREATE TABLE IF NOT EXISTS revoked_jwt (
                    token_id varchar(128) PRIMARY KEY,
                    expires_at timestamptz NOT NULL
                );

                CREATE TABLE IF NOT EXISTS "user" (
                    id uuid PRIMARY KEY,
                    name varchar(100) NOT NULL CONSTRAINT user_name_key UNIQUE,
                    password_hash text NOT NULL,
                    created_at timestamptz NOT NULL DEFAULT now()
                );

                CREATE TABLE IF NOT EXISTS user_favorite_currency (
                    user_id uuid NOT NULL,
                    currency_id varchar(32) NOT NULL,
                    CONSTRAINT user_favorite_currency_pkey PRIMARY KEY (user_id, currency_id),
                    CONSTRAINT user_favorite_currency_user_id_fkey FOREIGN KEY (user_id) REFERENCES "user" (id) ON DELETE CASCADE,
                    CONSTRAINT user_favorite_currency_currency_id_fkey FOREIGN KEY (currency_id) REFERENCES currency (id) ON DELETE CASCADE
                );

                CREATE INDEX IF NOT EXISTS ix_revoked_jwt_expires_at ON revoked_jwt (expires_at);
                CREATE INDEX IF NOT EXISTS "IX_user_favorite_currency_currency_id" ON user_favorite_currency (currency_id);
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "revoked_jwt");

            migrationBuilder.DropTable(
                name: "user_favorite_currency");

            migrationBuilder.DropTable(
                name: "currency");

            migrationBuilder.DropTable(
                name: "user");
        }
    }
}
