# V7: living simulation, decision lab, predictions, automation, Winston as a partner

Parent plan: `docs/industry-expansion-plan.md` (sections 7.2, 7.8, 7.9). This file is the checkpoint: a fresh session can resume from it. Branch `feat/industry-v7`.

| Part | Contents | Database | Status |
|---|---|---|---|
| V7a | Season core with one season type (lease-up crunch): journal, procedures, reset, date kept with the run, screen, banner, debrief | `app.Sim*`, `db/sim-procedures.sql`, `db/sim-reset.sql`, permissions | built; awaiting your database step and `dotnet` run |
| V7b | Decision lab: figures on each option, projected against actual by kind | columns and one table | built; awaiting your database step and `dotnet` run |
| V7c | Predictions with a backtest, withheld when poor | none | built; awaiting your `dotnet` run |
| V7d | Automation builder: when, draft, tell; dry run; second person | `ops.Automation`, `app.AutomationDraft` | built; awaiting your database step and `dotnet` run |
| V7e | Winston: plan my day, review with me, show differently, rehearse | none | built; awaiting your `dotnet` run |
| V7f | Reset removes work done in a season; marks on outputs | procedures | built; awaiting your database step and `dotnet` run |
| V7g | The other four seasons | procedures | built; awaiting your database step and `dotnet` run |

Stop after V7f for the database step, one `dotnet` run and the measurement (journal size, reset time). V7g follows it (parent plan 7.2).

## Summary

The demonstration world starts to answer decisions. A season begins on the demonstration date, moves a week at a time, changes some facts by published rules from what the players chose, and can be put back exactly. Around it: decisions that carry their projected figures, predictions that show their record, simple automations that draft and tell, and Winston working through things with a person.

## What the code does today

| # | Finding | Where |
|---|---|---|
| F1 | The demonstration date is held in memory and moved by `ADMIN.DATA` | `Domain/Clock.cs:16-31`, `Endpoints/DemoDateEndpoints.cs` |
| F2 | `ci_api` may only read `dw`, apart from three tables; a test forbids any API write to `dw.Fact*` | `db/03-roles.sql:26-53`, `src/gates/roles.test.ts:50` |
| F3 | The Mycroft Simulator changes facts through procedures with an undo list | `db/mycroft-simulator.sql`, `mycroft.SimRunItem` |
| F4 | Screens read the facts directly, mostly the weekly snapshots | `Metrics/LeasingStore.cs:180`, `Data/GovernanceStore.cs:317` |
| F5 | Decision options are lines of text; no figures, no kind | `app.DecisionRequest`, `db/01-schema.sql:5815` |
| F6 | Banners for the whole app sit in one place | `app/shell/Shell.tsx:163` |
| F7 | No report, export, snapshot or forecast table records that it was made during anything | `Data/ReportStore.cs`, `Data/ForecastVersionStore.cs` |

## Proposals

### V7a Season core

**Owner:** COO P02. **Also:** Regional Manager, Property Manager, Leasing (they make decisions); Data Administrator (health).

- **One writer.** Facts change only inside `app.usp_SimStartSeason`, `app.usp_SimAdvanceWeek` and `app.usp_SimReset` (`db/sim-procedures.sql`). Each journals before it changes, in the same transaction. The API role gets `EXECUTE` on them and **no new write on `dw`**, so F2's test stands. A gate test allows only `SeasonStore` to call them.
- **Journal.** `app.SimRun` (season, scope, seed, dates, week, state), `app.SimChange` (run, table, row key, inserted or updated, values before), `app.SimDecision` (run, week, property, lever, value, who, when).
- **Rules** are pure C# (`Metrics/SeasonRules.cs`) with a fixed seed: the same choices give the same season. Every constant is a named starting value, **untuned**.
- **Path with no action.** A week's change is the difference between what the players' choices and the season's shock give and what the seeded path holds. The journal's earlier values are that path, so the debrief compares the two.

| Lever (per property, holds until changed) | Range | Effect in the rules |
|---|---|---|
| Asking rent change | -5% to +8% | each point moves weekly leases the other way |
| Concession per new lease | $0 to $600 | lifts leases, with a cost on each |
| Follow-up speed | slow, standard, fast | lifts or lowers leases; fast costs hours |
| Extra leasing hours a week | 0 to 40 | lifts leases up to a cap, with a cost |

Lease-up crunch: demand falls by a stated share for the fall term. It changes the pace snapshots for the coming fall (leases, leads, applications) and adds cost entries to the ledger.

- **Reset** replays the journal backwards in one transaction, then compares row counts and totals of each touched table with those captured at the start and returns PASS or FAIL. `db/sim-reset.sql` calls the same procedure by hand.
- **Date.** While a season runs the date is the season's, stored in `app.SimRun`, restored when the API starts, and `PUT /demo/date` is refused.
- **Guards.** `SEASON.RUN` starts, advances and resets; `SEASON.PLAY` records decisions. One season at a time. A banner on every staff screen.

### V7b Decision lab
Each option of a decision request may carry up to four named figures with their basis and assumptions, and the request a kind (rent, concession, vendor, staffing, capital, other). On the review date the decider records the actual beside the projected. Calibration is by kind, never by person.

### V7c Predictions
Melt, late turns, equipment failure, renewal by cohort, cash. Pure engines, each with a backtest over seeded history. A prediction whose backtest is worse than its stated threshold is withheld and says so. No individual applicant or resident.

### V7d Automation builder
"When this, then draft that and tell them", composed only from listed triggers (exception rule kinds, knock-ons) and steps (draft an action with a checklist, notify a role). A dry run counts how often it would have fired over the last 90 days. A second person switches it on. It drafts and notifies only.

### V7e Winston as a working partner
Plan my day (inbox, calendar, duties); run a review with me, row by row; show me this differently, from governed measures; rehearse this decision in a season. Read-only and confirm-first as today.

### V7f Cleaning up
Reset removes actions, messages, review records and decision requests made during the season, keeping the audit trail (open decision 11 of the parent plan). Reports, exports, snapshots and forecast versions made then are marked "made during a season", worked out from the run's times, not stored on them.

## Phases

V7a to V7f back to back, one commit each; stop; V7g.

## Risks

| Risk | Response |
|---|---|
| Damage to the demonstration data | Journal in the same transaction, verified reset, hand-run script; full database reset as the last resort |
| C# and SQL cannot be run here | One stop with a run list; expect fixes |
| Simulation read as prediction | Banner, published rules, "simulated" on every figure it makes |
| A season changes what everyone sees | One at a time, its own permission, banner |
| Seeded pace rows may be sparse | A week applies to every later snapshot, so the effect shows at the next one |

## Open decisions

| # | Question | Taken as |
|---|---|---|
| 1 | Invent individual leases and prospects for simulated signings? | No: seasons change weekly snapshots, costs, work and turns. No invented people |
| 2 | Per-table grants (parent plan) or procedures? | Procedures: narrower, and journalling cannot be skipped |
| 3 | Read approved rate changes and concessions as decisions? | Not in V7a; decisions are made on the season screen |
| 4 | Season length | Eight weeks, adjustable 2 to 12 |

## Changed from the plan

- V7a: the season changes the coming fall's pace snapshots (leases, leads, applications) and adds concession (4090) and leasing-hours (5000) ledger lines. Occupancy, renewals, work and turns are untouched until V7g.
- V7a: decisions hold from the coming week; the path with no action is the seeded data, with no demand shock.
- V7a: the season screen is at `/season`, linked from Work. Files: `Services/SeasonService.cs`, `Data/SeasonStore.cs`, `Metrics/SeasonRules.cs`, `db/sim-procedures.sql`, `src/features/season/`, gate `src/gates/season.test.ts`, tests `SeasonTests.cs`.
- V7a: resetting does not yet remove work people did during the season (V7f).
- V7b: `app.DecisionFigure`, `DecisionRequest.KindCode`, `GET /decision-requests/calibration`, `Domain/DecisionLab.cs`, seed 124. Calibration reads every reviewed figure (a request itself stays private to the people on it), shows no median under 3 figures, and selects no person.
- V7c: `GET /predictions`, `Metrics/Predictions.cs`, `Data/PredictionStore.cs`, screen `/predictions`. No table. A prediction shows only after 3 tries on past data within its limit (limits untuned), so some may be withheld on the seeded history; that is intended.
- V7d: `/work/automations`, `Services/AutomationService.cs`, run by the exception rule runner. A draft becomes an action only when a person creates it. Triggers: six exception rule kinds and the knock-ons. No playbook or roll-out steps.
- V7e: "Plan my day" and "rehearse" phrases for Winston (existing read-only tools); a draft note on each row stepped through in a review (built in the client from the row's cells, not by a model); a link from an open decision to the season. "Show me this differently" was already there as the table and view requests.
- V7f: `app.SimWatermark` holds each work table's highest key at the start, so reset removes only what was added after it, for the season's properties: actions, review records, decision requests and their decisions, threads, messages, events, their notifications and automation drafts. Work with no property, and the audit trail, stay. Snapshots and exports made while a season is held carry a note line; the report list and forecast versions show a badge.
- V7g: storm week and turn weekend add work orders and unit turns (season rows only) that staff hours and outside crews clear; rate shock adds utility and insurance ledger lines; enrolment fall is the leasing rules with a 30% fall. All constants are untuned. Built before the journal size and reset time were measured, at your request.
