# Release and rollback

**Before a release:** CI green (web checks, `dotnet build`, `dotnet test`, vulnerable-package scan, gitleaks). Locally: `npm run test`, `lint`, `npx tsc -b`, `build`, `bundle:check`, `api:check`, `api:gen:check`, `standalone:check`, `secrets:check`, `db:check`. Run the load test (`node scripts/load-test.mjs`) against a realistic database and read the p95 column. Take a backup and run the drill if the schema changed.

**Release:** build the API (`dotnet publish -c Release`) and the web app (`npm run build`, serve `dist/`). Schema changes go in `db/01-schema.sql` as re-runnable, additive steps; a destructive change needs a backup first and its own review (ADR 010).

**Rollback:** redeploy the previous build of the API and web app. The service worker caches the app shell only, so a rolled-back web app is picked up on the next load (the app tells the person when an update is ready). If a schema change was applied, additive columns and tables are harmless to the old build; for anything else restore the pre-release backup ([backup-restore.md](backup-restore.md)).

**Confirm:** `/health/ready` OK, sign in as a demo user, open the executive dashboard, check the version shown on About.
