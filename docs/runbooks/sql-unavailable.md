# SQL Server unavailable

**You know:** `GET /health/ready` returns 503 ("A required service is unavailable"); dashboards fail while `/health/live` passes.

**Check:** the SQL Server service is running; the connection string host, instance and database (`CampusInsights`); the login can connect (`sqlcmd -S <server> -d CampusInsights -E -C -Q "SELECT 1"`); disk space; whether a restore is running.

**Do:** start the service or correct the connection string in user-secrets. Do not run `db/00-drop-all.sql` to "fix" it: that destroys all data. If the database is damaged, restore the latest backup ([backup-restore.md](backup-restore.md)).

**Confirm:** `/health/ready` OK and a dashboard loads. The API reconnects by itself; no restart is needed.
