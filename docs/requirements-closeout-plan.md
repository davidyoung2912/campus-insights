# Requirements close-out plan (single pass)

Resumable: read this file, `CLAUDE.md` and `docs/requirements-coverage.md`, then work down the table. Branch: `requirements-check` (pushed; commit and push per part, merge to `main` when done). The user runs `dotnet` and the SQL scripts; finish with a run list. Build is green as of 2026-12-07 (user confirmed).

## Status

| Part | Scope | Status |
|---|---|---|
| A | Coverage matrix | DONE (`docs/requirements-coverage.md`) |
| B | Exceptions from rules: ACT-001, 003, 005, 006, 007 outcome | TODO |
| C | Governance and ops: OPS-002, 003, GOV-001, 003, 004, 005, DAT-001, 004, 008, 009, INT-001 | TODO |
| D | Access: IAM-004, 005, 006 | TODO |
| E | Entity and reporting: ENT-007, 008, 009, POR-003, 006, 007, 008, 009, REP-004 (in-app delivery record), 006, 007, 008, P3-003, 004, 005, 006, 007, DEV-005, 006, 007, REV-005 | TODO |
| F | Update the matrix, plan, CLAUDE.md, OpenAPI, KPI fixtures; run list | TODO |

Left out on purpose (stay in the matrix as decisions): the bonus and portal items, IAM-001 (SSO), AI-008, EXP-002, INT-002..006, DAT-005, DAT-007, MKT-007, REP-009 delivery outside the app.

## Open decision (default taken if the user does not say)

A dataset-level exception has no property. Default: raise it once per property that reads the stale dataset, with the dataset code as the source, deduplicated by rule, scope and period.
