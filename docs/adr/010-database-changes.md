# ADR-010: Database changes after the baseline

- Status: Accepted
- Date: 2026-12-06
- Phase: 1

## Context

The architecture document asks for one versioned-migration authority. `princess` uses plain scripts run by hand, with a re-runnable schema script and a numbered script for each change after the first run. The product owner runs the SQL by hand against a local SQL Server 2022 Developer instance.

## Decision

Plain `.sql` scripts, no migration framework. `db/01-schema.sql` is the baseline and is re-runnable. `db/00-drop-all.sql` is generated from it (`npm run db:gen`) and resets a test database. While only fictional demo data exists, a schema change edits `01-schema.sql` and the database is reset. Once data that cannot be regenerated exists, a change is a new numbered script under `db/changes/` that is safe to run once, and `01-schema.sql` is updated to the same end state so a fresh database matches an upgraded one. Scripts never create or drop the database, never run outside the `CampusInsights` database, and `db:check` keeps the ID contract and the drop script honest.

## Consequences

No dependency on EF migrations, DbUp or Flyway. The cost is manual ordering, which the numbering and `db:check` contain. If the product gets a real deployment pipeline, adopt a runner then and record it as a superseding ADR.
