#!/bin/sh
# Sourced by the official entrypoint on a NEW database; can also be run manually
# for an existing Olomove database, with the API stopped and a verified backup.
(
set -eu
psql -v ON_ERROR_STOP=1 --username "$POSTGRES_USER" --dbname "$POSTGRES_DB" \
    --set=app_password="$APP_DB_PASSWORD" <<'SQL'
SELECT 'CREATE ROLE olomove_app LOGIN NOSUPERUSER NOCREATEDB NOCREATEROLE NOREPLICATION'
WHERE NOT EXISTS (SELECT FROM pg_roles WHERE rolname = 'olomove_app')
\gexec
ALTER ROLE olomove_app NOSUPERUSER NOCREATEDB NOCREATEROLE NOREPLICATION PASSWORD :'app_password';
ALTER DATABASE olomove OWNER TO olomove_app;
ALTER SCHEMA public OWNER TO olomove_app;

-- Existing project tables/sequences must have the same owner for EF migrations.
-- Limit the conversion to this application's public schema, not system objects.
DO $$
DECLARE item record;
BEGIN
    FOR item IN SELECT schemaname, tablename FROM pg_tables WHERE schemaname = 'public'
    LOOP
        EXECUTE format('ALTER TABLE %I.%I OWNER TO olomove_app', item.schemaname, item.tablename);
    END LOOP;
    FOR item IN SELECT sequence_schema, sequence_name FROM information_schema.sequences WHERE sequence_schema = 'public'
    LOOP
        EXECUTE format('ALTER SEQUENCE %I.%I OWNER TO olomove_app', item.sequence_schema, item.sequence_name);
    END LOOP;
END $$;
SQL
)
