BEGIN;
-- Serialize startup migrations when several API hosts share a database.
SELECT pg_advisory_xact_lock(386, 1);
CREATE TABLE IF NOT EXISTS meeting_types (
    id text PRIMARY KEY,
    name text NOT NULL,
    description text NOT NULL,
    duration_minutes integer NOT NULL CHECK (duration_minutes > 0)
);
COMMIT;
