# KPIs in the UX: yardsticks, scorecard and a KPI page

| Part | Scope | Status |
|---|---|---|
| K1 | Every figure card carries a yardstick and a status in words | built, awaiting your `dotnet` run |
| K2 | A role scorecard on Home, worst first | built, awaiting your `dotnet` run |
| K3 | A KPI page: trend, properties, definition, exceptions and actions | built, awaiting your `dotnet` run |

Phase 25. Built in one pass at the user's request; the server code has not been compiled. Resume from this file.

## Shipped

All three parts. Changes from the proposal made in conversation:

- Operating standards were added between target and budget, so facilities, procurement, partnership and legal roles have something to be measured against.
- On Home the role's own card strip becomes the scorecard (it keeps its place in a person's arrangement). Roles without a cockpit get a scorecard of leasing and occupancy.
- The KPI page has history and properties for occupancy, leasing pace and attainment, revenue, expenses (history only), NOI, margin and four facilities measures. Other measures show their definition and a note.
- Actions listed on the KPI page are those raised on an exception for the measure.
- The renewals, rent and forecast-quality cards are built from analytics endpoints, not dashboards, so they carry no yardstick yet.
- The seed already held approved occupancy and preleasing targets; no schema or seed change.

## Summary

A card says what a number is, not whether it is good enough. Each card now says what it is measured against, the three or so words that follow from that, and leads to a page about the measure.

## What the code does today

- `KpiMetric.TargetValue` exists (`Contracts/DashboardContracts.cs:7`) and no dashboard sets it, so the card's target bar (`shared/widgets/logic/kpiBullet.ts`) never draws.
- Approved annual targets for physical occupancy and preleasing are seeded (`db/seed/01-synthetic-seed.sql`, `dw.PropertyAnnualTarget`) and read only by the property structure screen.
- Comparisons exist for leasing pace (last year) and some finance cards (budget). Most cards have none.

## Proposals

Yardstick order: approved target, operating standard, budget, last year, else "No target set". Standards are named starting values in `YardstickParameters` (untuned) and are labelled as such on screen. A target over several properties is weighted by the ratio's own denominator and compared over only the properties that have one; the card says how many.

## Phases

K1 server `Metrics/Yardsticks.cs` and `Data/TargetStore.cs`, card line. K2 `shared/widgets/ui/Scorecard.tsx` on Home. K3 `GET /api/v1/kpis/{metricCode}` and `features/kpi/`. No schema or seed change.

## Risks

A standard read as a company target: every one says "standard (starting value)". A target compared over fewer properties than the card: the words say so and no target bar is drawn.

## Open decisions

The standard values themselves, and whether they should become approved data like annual targets.
