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
| [mycroft-capture-stopped.md](mycroft-capture-stopped.md) | Mycroft stopped noticing changes: capture paused, a gap, or a growing lag |
| [mycroft-backlog.md](mycroft-backlog.md) | Mycroft events or checks are waiting, or a worker is stalled |
| [mycroft-hub-unavailable.md](mycroft-hub-unavailable.md) | Findings appear only after a refresh |
| [mycroft-reset-failed.md](mycroft-reset-failed.md) | A demonstration reset stopped at a step |
| [mycroft-ai-over-budget.md](mycroft-ai-over-budget.md) | What happens to Mycroft when the language model is off or over budget |
| [release-and-rollback.md](release-and-rollback.md) | Releasing, and undoing a release |
| [campus-leasing.md](campus-leasing.md) | A leasing page is refused, empty or stuck, or a simulated step is mistaken for a real one |
| [campus-living.md](campus-living.md) | A resident cannot sign in, sees an empty or wrong page, or something is wrong in the resident app |

Useful anywhere: every response carries `X-Correlation-Id`; quote it and search the API log for it. `GET /api/v1/ops/request-metrics` (ADMIN.DATA) shows per-route counts and timings. The audit log (`audit.AuditEvent`) records sign-ins, denials, status changes and exports.
