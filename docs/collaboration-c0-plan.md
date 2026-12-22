# C0: people, responsibility, exception owners, sharing and notices

Parent plan: `docs/collaboration-requirements-plan.md` (section 9, row C0). This file is the checkpoint: a fresh session can resume from it.

| Part | Scope | Status |
|---|---|---|
| C0a | Schema (`app.Responsibility`, `app.ExceptionAssignment`, `app.fnDutyCandidates`), seed 60, pure rules and tests | built (C# tests and SQL not run) |
| C0b | Routing on raise, ownership and map endpoints, owner notices (RSP-01..04, 06, 07), OpenAPI | built (not compiled; C# tests not run) |
| C0c | Screens: exception owner, "Who handles this", map and coverage | built |
| C0d | ASK-04, ASK-05, MTG-05, G13 | built (not compiled; C# tests not run) |

## Summary

Every open exception gets a named owner from a responsibility map (duty x place, primary and backup). Responsibility never grants access: it chooses among people who already see the scope.

## What the code does today

- Exceptions are inserted in two places with no owner: `Data/ActionStore.cs:184` (by hand) and `Data/ExceptionRuleStore.cs:363` (rules).
- Notices for new exceptions: `Domain/ExceptionNotices.cs` (role based, no owner).
- Seeded people: one property manager (E-001), one regional and one asset manager (East): `db/seed/01-synthetic-seed.sql:858`.

## Proposals

- Duties are codes in `Domain/ResponsibilityRules.cs`: the plan's fourteen plus GENERAL (a home for exceptions of no particular kind).
- The duty of an exception comes from its rule kind, else its type.
- Candidates are ordered property, region, organization; primary before backup; the first who can see the property owns it.
- "Not mine" moves to the next candidate nobody has declined; with none left the exception is unowned and shows as a gap.
- New permission `RESPONSIBILITY.MANAGE`: regional manager, COO, data administrator, within their scope.
- "Ask" in "Who handles this" uses the existing send-a-page until C3 builds questions on anything.

## Risks

- New seed users change the demo's user count; `demo.facilities` keeps its four properties so existing figures do not move.
- An exception raised before the map is seeded stays unowned until the next rules run.

## Open decisions

None for C0.

## Changed from the plan

- Candidates must also hold `PORTFOLIO.READ`, so the data administrator and the Living and Leasing staff apps cannot own an Insights exception. Staff apps join with RSP-08 (C1).
- The data-feed duty is seeded on the analyst, not the data administrator.
- Acknowledge and "not mine" need only `PORTFOLIO.READ` (and being the owner), so procurement can answer for its own items.
- ASK-05 warns and still sends: the receiving page shows only what the reader’s own access allows.
- MTG-05 requires owner and due date in meeting mode only; the general action form is unchanged. Ticks are saved for the day (`app.MeetingAgendaItem.CoveredOn`), and editing a pack’s agenda clears them.
- G13 opens the team page on the property with the note marked, not a separate note screen.
