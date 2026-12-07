# Backup and restore

**Backup:** `BACKUP DATABASE [CampusInsights] TO DISK = N'<folder>\CampusInsights.bak' WITH CHECKSUM, INIT` (add `COPY_ONLY` for an extra copy that must not disturb the schedule). The folder must be writable by the SQL Server service account. For anything beyond a demonstration use full backups with a schedule and log backups; the recovery point and time targets are a business decision recorded in the production review.

**Restore:** restore to a new name first (`RESTORE DATABASE [CampusInsights_Restored] FROM DISK = ... WITH MOVE ...`), check it, then switch the connection string or restore over the original with the API stopped. Never restore over a database someone is using.

**Drill (do this regularly, and after any schema change):** `./db/backup-restore-drill.ps1 -BackupPath '<folder>'` backs up, verifies the file, restores under `CampusInsights_RestoreDrill`, compares the row count of every table, then drops the copy. A backup that has never been restored is not yet a backup.

**After a restore:** run `db/02-verify.sql` (every Result should say PASS), sign in, open a dashboard. Refresh tokens and audit history come back as they were at backup time; people may need to sign in again.
