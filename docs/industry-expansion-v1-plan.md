# V1: new views over data already loaded (37 charts, no database change)

Parent plan: `docs/industry-expansion-plan.md` (sections 5, 6 and 9). This file is the checkpoint: a fresh session can resume from it.

| Part | Scope | Charts | Status |
|---|---|---|---|
| V1a | Finance, capital and asset | 10 | built (C# not compiled); front end checked |
| V1b | Leasing | 6 | built (C# not compiled); front end checked |
| V1c | Occupancy | 4 | built (C# not compiled); front end checked |
| V1d | Collections and pricing | 6 | built (C# not compiled); front end checked |
| V1e | Facilities | 5 | built (C# not compiled) |
| V1f | Procurement, utilities, people and risk | 6 | built (C# not compiled) |

## To finish V1 (yours to run)

1. `cd server && dotnet build && dotnet test` (V0's database step and build, if still waiting, come first).
2. No database script is needed for V1.
3. Look at Finance, Assets, Leasing, Regional, Operations, Marketing, Facilities, Pricing, Collections, Maintenance and the contracts, utilities, people and risk reviews.

## Summary

Every chart in section 6 is built on the server from tables already seeded. No schema or seed change. Ratios, bins and quartiles are worked out in C#; the client only draws.

## What the code does today

Charts are `ChartWidget` records (`Contracts/DashboardContracts.cs:35`). A dashboard screen draws whatever widgets its builder returns; a new widget key also goes in `src/shared/sections/sectionPlans.ts`, `Domain/WidgetCatalog.cs` and, for tables, `Domain/AiPolicy.cs`. How each form reads its points: `src/shared/widgets/logic/formsMore.ts`. Lines below are approximate.

| Chart | Where it goes | Data |
|---|---|---|
| Finance: mix (MARIMEKKO), expense by account and property (TREEMAP) | `Services/FinanceDashboardBuilder.cs` `Build` :227 | new property-by-account field in `Metrics/FinanceService.cs` |
| Finance: NOI either side of budget (DIVERGING), margin (STRIP), margin tile map (RANKING), net revenue by month (BAR) | same | `r.Properties`, `r.Months` |
| Cash applied by month (STACKED_BAR) | same; `FinanceDashboardService` :256 takes `ICashApplicationService` | `Metrics/CashApplication.cs` |
| Value at the last two valuations (SLOPE) | `Services/AssetDashboardBuilder.cs` :123 | all-dates read of `dw.FactPropertyValuation` in `Metrics/AssetInvestment.cs` |
| Yield, growth, size (BUBBLE), plan progress (BULLET) | same | `investment.Result.Properties`, current and prior NOI by property |
| Weekly leases by plan (STACKED_AREA), signed by month (BAR) | `Services/DashboardBuilder.cs` `Leasing` :281 | new query in `Metrics/LeasingStore.cs` |
| Days in application stage (BOXPLOT) | same, beside `StageAgingChart` :174 | extend `StageAgingAsync` with quartiles |
| Pace rank by week (BUMP), this year against last (DUMBBELL) | same | per-property rows in `LeasingService.PaceAsync`; summary properties |
| Funnel by lead source (MULTIPLES) | `Services/FacilitiesDashboardBuilder.cs` `Marketing` :267 | `MarketingResult.Channels` |
| Occupancy over time (HORIZON) | `DashboardBuilder.Regional` :296 | per-property values added to `OccupancyTrendResult` |
| Occupied beds of 100 (WAFFLE), renewal tile map (RANKING) | `Operations` :423, `Regional` | occupancy metrics; `IRenewalService` |
| Beds by region and plan (SUNBURST) | regional screen card, like `features/performance/ui/InventoryMixCard.tsx` | `Metrics/InventoryMix.cs`, grouped by region |
| Survival, days-late histogram, aging donut | `Metrics/WorklistCharts.cs` `Collections` :68 | `app.ResidentCharge` |
| Comparables (DUMBBELL), plan by year (HEATMAP), spread across properties (RANGE) | `WorklistCharts.Pricing` :33 | `PricingStore.SheetAsync` |
| Facilities: days to complete, vendor range, turn days, opened by month | `FacilitiesDashboardBuilder.Facilities` :147 | new queries in `Metrics/FacilitiesStore.cs` |
| Equipment (BUBBLE) | `WorklistCharts.Maintenance` :136 | equipment in hand |
| Spend treemap, vendor radar, order amount range | `Metrics/SupplyReviews.cs` `Contracts` :47 | `Data/ReviewStore.Contracts.cs` |
| Use per bed (MULTIPLES) | `SupplyReviews.Utilities` :103 | `Data/ReviewStore.Utilities.cs` |
| Overtime (HEATMAP), claim sizes (HISTOGRAM) | `Metrics/WorkforceRiskReviews.cs` :27, :85 | facts in hand |

Review charts are appended, never put first: Home shows `Charts[0]`.

## Proposals: where section 6 is changed

| Section 6 says | Built instead | Why |
|---|---|---|
| Work order arrivals, punch card | Work orders opened by month and category (heat map) | every order is seeded as opened at 09:00 |
| Turn stage duration (box plot) | Turn days by property | only the current stage is recorded |
| Unit price spread (range) | Purchase order amount spread by category | orders have no quantity or unit price |
| Value two years apart | Value at the last two valuations | two valuations, six months apart |
| Use per bed by building | By property | building use is split evenly by the seed |
| Occupancy horizon | Vacancy over time | 85 to 99% from zero draws as flat |
| Beds by region, property and plan | Region and plan | the sunburst has two rings |
| Margin and renewal "map" | Tile map of properties grouped by region | no region rate is implied |

## Phases

The parts in the table, back to back. Each part: builder and query, unit tests, widget registries, OpenAPI and API reference where a response shape changes, then front-end checks. Then stop for `dotnet`.

## Risks

- The C# is not compiled here, and V0's C# and database step are still unconfirmed, so their errors will surface together.
- Seed stories are weak for: revenue mix (two revenue accounts), leases by floor plan, days to complete, vendor ranges, comparables, claim sizes. The charts are true but say little.
- `FinanceServiceTests` asserts the exact widget keys. Positional fact records in tests need new fields to be optional.

## Open decisions

None blocking.

## Changed from the plan

- V1a: the client's widget map did not know most chart kinds, so a dashboard would have dropped them; it now takes every kind the library draws, and the OpenAPI `widgetType` enums list them.
- V1a: cash applied is stacked as net received and reversed, not by property.
- V1a: the yield chart is read to the last closed month, since a cap rate needs twelve closed months.
- V1c: the region sunburst has its own endpoint, `GET /analytics/occupancy/inventory-regions`, and a card on the regional view.
- V1d: the survival curve follows each month's charges only as far as all of them have had, and counts an early payment as day 0. The histogram leaves out unpaid charges.
- V1f: the vendor profile's axes are share of spend, share of invoices, invoices with an order and properties served. Electricity per bed uses the nine properties using most. A claim spread needs at least 8 claims.
- Starting values, untuned: treemap tiles 40, weeks shown 16 (signings) and 12 (rank), histogram bins 12, box minimum 5, survival 90 days in steps of 5, late bins of 5 days.
