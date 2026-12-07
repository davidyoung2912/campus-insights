# Phase 12.5 gap plan (closing the Phase 0 to 12 review)

Resumable: each part is self-contained, so the session can be cleared after any part. Read this file, `CLAUDE.md` and the Phase 10 to 12 notes in `docs/implementation-plan.md`, then start the first part marked TODO. Pattern to copy for every metric slice: `Metrics/Facilities*.cs`, `Services/FacilitiesDashboardBuilder.cs`, `Contracts/FacilitiesContracts.cs`, `Endpoints/FacilitiesEndpoints.cs`.

## Status

| Part | Scope | Status |
|---|---|---|
| A | Renewals (REN-001..009) and rent (LEA-016..018, REV-001..003): `sem` functions, registry and seed rows, calculators, services, endpoints, fixtures | Built |
| B | Occupancy and leasing leftovers: OCC-008..011, OCC-013, LEA-014, LEA-019, LEA-020 | Built |
| C | Enterprise metrics ENT-001..004 (exceptions and actions) | Built |
| D | Expenses and vendors (EXP-001..010 where data allows) and the Procurement workspace | Built (EXP-003, 006, 008, 010; the rest need records the data lacks) |
| E | Client: renewals and rent cards on leasing, regional and property dashboards; Procurement screen; forecast-quality card; saved-views screen | Built (the saved-views screen already existed in Reports) |
| F | Guard tests: ID exposure over every dashboard payload (server), front-end gate; demo script v0.2; stale docs; status table | Built |

## Summary

The review after Phase 12 found 61 dictionary codes with no registry row. The largest gap was renewals and rent realization (the product's first value statement), whose tables are seeded (`dw.FactRenewalEvent`, `dw.FactLeaseChargeSchedule`) but unread. The user asked (2026-12-07) for everything except the "correctly deferred" list to be done in one pass: Worker project, exception rules engine (15a), P95 under load (15b), email delivery, AI, forecast and scenarios (13), data-ops endpoints (15a), and the browser looks.

## Constraints that shape the parts

- No `dotnet` and no SQL run by me; every part ends with a run list. Because I cannot compile, new C# copies existing patterns closely and each part adds xUnit tests the user runs.
- A metric whose source data does not exist is not invented: it is listed under "Not built, with the reason" in the part's notes (the dictionary says so too). Every metric built gets a registry row, a seeded `ops.MetricDefinition` row, a dictionary heading and a hand fixture in `docs/kpi-fixtures.md`.
- Starting values are named constants flagged untuned.

## Open decisions

1. REN-007 (renewal rent change) needs a link between an expiring lease and its renewal; the schema has none. Not built unless a link column is added.
2. Procurement: build a thin expenses and vendors slice (Part D) rather than remove the persona.

## What shipped, and what changed from the plan

- A to C: as planned. LEA-020 was redefined (prospects whose window ended in the period) because a 90-day period could never contain a mature 120-day cohort.
- D: only the metrics the data supports. Vendor spend is the actual cost of completed work orders. `PROCUREMENT` is a workspace (home, Procurement tab, Work, Me) gated by `FINANCE.READ`; the saved-view and report module `PROCUREMENT` was added.
- E: renewals and rent cards sit beneath the leasing and regional dashboards (read from the two analytics endpoints, not folded into the server composite); forecast-quality cards sit beneath the finance dashboard. Saved views already had a section in the Reports screen, so no new screen.
- F: `IdentifierExposureTests`, `src/gates/identifiers.test.ts`, demo script v0.2, the README note in CLAUDE.md and the plan status table corrected.
- Not done, by decision: Worker project, rules engine, P95 under load, email, AI, Phase 13, data-ops endpoints, browser looks.
