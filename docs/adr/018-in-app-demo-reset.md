# ADR-018: Resetting the demonstration data from inside the app

- Status: Proposed (becomes Accepted when you confirm D5 after the M0 reset-timing and rights spike)
- Date: 2026-12-14
- Phase: Mycroft M0 (`docs/mycroft-plan.md`)

## Context

`db/reset-db.ps1` rebuilds the database but needs PowerShell, `sqlcmd` and the database password on a command line. The API may run where none exists, and spawning processes from an HTTP request is a command-execution risk. A person demonstrating Mycroft wants one button that returns the data to its seeded state.

## Decision

The API runs the reset itself with a **shared manifest** (`db/reset-manifest.json`, read by the script and embedded in the API; `db:check` fails if they disagree), executing each file with `Microsoft.Data.SqlClient`. It is off by default (`Demo:ResetEnabled`) and needs the database to carry the `CampusInsightsDatabase` mark or be named `CampusInsights`, the new permission `ADMIN.DEMO` (platform administrator only), a typed confirmation phrase, one reset at a time and an audit trail written by the service itself (the reset drops the audit table, so it re-inserts a "reset by" event at the end). While it runs the API answers 503 with `Retry-After` except for health and an anonymous status endpoint, Mycroft workers pause, and clients sign out afterwards. A failed step is recorded in the database extended property `CampusInsightsResetState`; `reset-db.ps1` stays the documented recovery path.

## Consequences

One button instead of a terminal, at the price of a guarded, destructive endpoint that exists only in the demonstration environment. The M0 spike measures how long a hosted reset takes and whether the login may drop and create objects; if not, this ADR changes before M7 builds anything.
