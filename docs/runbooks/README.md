# Runbooks

Short procedures for the failures the architecture spec (section 20) names. Everything here is for the synthetic demonstration; a real deployment would add owners, contacts and on-call details. Each runbook has the same shape: how you know, what to check, what to do, how to confirm.

| Runbook | When |
|---|---|
| [api-unavailable.md](api-unavailable.md) | The app shows "could not be loaded" everywhere, or `/health/live` fails |
| [sql-unavailable.md](sql-unavailable.md) | `/health/ready` returns 503 |
| [stale-feed.md](stale-feed.md) | A dashboard shows STALE, PARTIAL or UNAVAILABLE |
| [backup-restore.md](backup-restore.md) | Taking a backup, restoring one, and the drill |
| [ai-unavailable-or-over-budget.md](ai-unavailable-or-over-budget.md) | The assistant answers offline, or says it has reached a limit |
| [data-scope-or-export-incident.md](data-scope-or-export-incident.md) | Someone saw data they should not, or an export went to the wrong place |
| [release-and-rollback.md](release-and-rollback.md) | Releasing, and undoing a release |

Useful anywhere: every response carries `X-Correlation-Id`; quote it and search the API log for it. `GET /api/v1/ops/request-metrics` (ADMIN.DATA) shows per-route counts and timings. The audit log (`audit.AuditEvent`) records sign-ins, denials, status changes and exports.
