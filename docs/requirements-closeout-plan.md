# Requirements close-out plan (single pass)

Resumable: read this file, `CLAUDE.md` and `docs/requirements-coverage.md`, then work down the table. Branch: `requirements-check` (pushed; commit and push per part, merge to `main` when done). The user runs `dotnet` and the SQL scripts; finish with a run list. Build is green as of 2026-12-07 (user confirmed).

## Status

| Part | Scope | Status |
|---|---|---|
| A | Coverage matrix | DONE (`docs/requirements-coverage.md`) |
| B | Exceptions from rules: ACT-001, 003, 005, 006, 007 outcome | DONE (d33d092) |
| C | Governance and ops: OPS-002, 003, GOV-001, 003, 004, 005, DAT-001, 004, 008, 009, INT-001 | DONE (2e97cbf) |
| D | Access: IAM-004, 005, 006 | DONE (db84eb7) |
| E | Entity and reporting: ENT-007, 008, 009, POR-003, 006, 007, 008, 009, REP-004 (in-app delivery record), 006, 007, 008, P3-003, 004, 005, 006, 007, DEV-005, 006, 007, REV-005 | DONE (E1 c683290, E2 8ff94eb, E3 c1faf4d, E4 7a7b9fe, E5 acf41d9, E6 ad2ae8d, E7 ac52ed6) |
| F | Update the matrix, plan, CLAUDE.md, OpenAPI, KPI fixtures; run list | DONE, awaiting the user's `dotnet` and SQL run |

Left out on purpose (stay in the matrix as decisions): the bonus and portal items, IAM-001 (SSO), AI-008, EXP-002, INT-002..006, DAT-005, DAT-007, MKT-007, REP-009 delivery outside the app.

## Open decision (default taken if the user does not say)

A dataset-level exception has no property. Default: raise it once per property that reads the stale dataset, with the dataset code as the source, deduplicated by rule, scope and period.

## What shipped, and what changed from the plan

- **Counts now:** 166 built, 2 partly built (P3-005, P3-007), 25 recorded decisions (the four items left out on purpose that were still in Not built: DAT-005, DAT-007, INT-005, P3-006, moved to the decision table).
- **P3-005 and P3-007 stay partly built.** Packs, the issue log and commitment delivery exist per agreement; linking partnership performance to project and asset NOI and cost results needs a project-to-agreement link the data does not have.
- **REV-005 has no metric code.** The KPI dictionary already uses REV-005 for other operating revenue, so the collections forecast is a named forecast, not a registry metric. The method is deliberately simple (flat trailing average, backtested); it does not model seasonality or the aging of receivables, and says so on the page.
- **Cash history is as posted.** The ledger has no approval flag, so "approved history" in the requirement is met by stating that nothing is excluded.
- **Delivery is in the app only.** Recipients are internal employees; REP-009 (delivery outside the app) stays a decision.
- **Stage gate approval permission.** Deciding a gate and approving a partner pack use `REPORTS.APPROVE`, the existing approval permission, rather than a new code.
- **No new `sem` functions** were added in parts E4 to E7, so there is no new SQL fixture script. The rules that matter in the seed (a gate never approved without evidence or decided by its requester, a pack or recipient never approved by its own author, issue state matching its dates) are checked by new rows in `db/02-verify.sql`.
- **Seed order.** Rows that name a demo user are seeded after the users (the earlier position produced no rows).
- **OpenAPI.** Part C's commit shows a large OpenAPI diff because the helper script re-serialised the YAML once; the content change is small.

