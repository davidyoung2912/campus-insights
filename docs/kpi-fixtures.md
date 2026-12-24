# KPI fixtures: hand-calculated expected values

Status: **Phase 3a (OCC-001..007) and Phase 3b (LEA-001, 002, 004..013, 015, and the occupancy trend).** Every figure below is fictional and was calculated by hand (and checked independently of the code) before any implementation was written. The tests and the SQL fixture script assert against these tables; if a number here changes, it is a change request against `02_KPI_and_Financial_Calculation_Dictionary.md`, not a test edit.

Where each one is asserted:

| Layer | What it proves | Where |
| --- | --- | --- |
| Pure calculator | The formulas, ratio-of-sums, zero denominators, no-data | `server/CampusInsights.Api.Tests/OccupancyCalculatorTests.cs` (fixture rows in `KpiFixtures.cs`) |
| Status model | Which status each data condition earns | `MetricStatusTests.cs` |
| Service | Store rows, freshness and status combine into one result; warnings | `OccupancyServiceTests.cs` |
| Registry | Registry equals the seeded `ops.MetricDefinition` rows | `MetricRegistryTests.cs` |
| SQL | `sem.fnOccupancyInventoryAsOf` and `sem.fnPreleasingAsOf` return these counts on a real SQL Server | `db/fixtures/occupancy-fixture.sql` (you run it; it rolls back) |
| Leasing calculator (3b) | The LEA formulas, matched-cohort delta, ratio-of-sums, zero denominators | `LeasingCalculatorTests.cs` (rows in `KpiFixtures.cs`, sections 6 to 11 below) |
| Leasing service (3b) | Statuses, warnings, stored-net reconciliation, scope | `LeasingServiceTests.cs` |
| API (3b) | The eight endpoints return the fixture values with status and warnings in `meta`; scope and 404 behaviour; no internal key | `AnalyticsApiTests.cs` |
| SQL (3b) | `sem.fnLeasingPaceAsOf`, `fnLeasingPaceCurve`, `fnLeasingFunnel`, `fnApplicationStageTransitions`, `fnLeaseCancellationCohort`, `fnOccupancyTrend` return the section 6 to 11 counts | `db/fixtures/leasing-fixture.sql` (you run it; it rolls back) |

## 1. The fixture portfolio

Five fictional properties on one fictional campus, as of **2026-10-31**. The fixture rows live in their own `FX-` properties, so they never touch the demo data, and they are inserted and rolled back by `db/fixtures/occupancy-fixture.sql`.

| Code | Role | Why it is in the set |
| --- | --- | --- |
| FX-S | Strong | High occupancy; has an older snapshot (2026-09-30) and a newer one (2026-11-30) to prove the as-of date picks the right row |
| FX-A | Average | 800 rentable beds, 740 occupied: the dictionary's own validation case for OCC-005 (92.5%) |
| FX-W | Weak | Low occupancy and 30 offline beds, so rentable differs from total |
| FX-Z | Fully offline | 100 beds, all offline: zero rentable beds, so every ratio has a zero denominator |
| FX-N | New, no data | No snapshot of any kind: unknown, not zero |

### Operating snapshots (the inputs)

| Property | Snapshot date | Total | Rentable | Offline | Physically occupied | Leased | Available (stored) |
| --- | --- | ---: | ---: | ---: | ---: | ---: | ---: |
| FX-S | 2026-09-30 | 500 | 500 | 0 | 470 | 480 | 20 |
| FX-S | **2026-10-31** | 500 | 500 | 0 | 485 | 490 | 10 |
| FX-S | 2026-11-30 (after as-of, must be ignored) | 500 | 500 | 0 | 400 | 410 | 90 |
| FX-A | **2026-10-31** | 800 | 800 | 0 | 740 | 760 | 40 |
| FX-W | **2026-10-31** | 300 | 270 | 30 | 189 | 216 | 54 |
| FX-Z | **2026-10-31** | 100 | 0 | 100 | 0 | 0 | 0 |
| FX-N | none | | | | | | |

Each row's bridge reconciles: rentable + offline = total, and stored available = rentable - leased (no held or reserved beds are modelled; see section 4).

### Leasing pace snapshots for the term "Fall 2027-28" (starts 2027-08-20, a future term at the as-of date)

| Property | Snapshot date | Net leased beds |
| --- | --- | ---: |
| FX-S | 2026-09-30 | 400 |
| FX-S | **2026-10-31** | 450 (gross 460, cancelled 10) |
| FX-S | 2026-11-30 (after as-of, must be ignored) | 470 |
| FX-A | **2026-10-31** | 560 (gross 570, cancelled 10) |
| FX-W | **2026-10-31** | 108 (gross 110, cancelled 2) |
| FX-Z | **2026-10-31** | 0 (gross 0, cancelled 0) |
| FX-N | none | |

## 2. Expected values, by property (as of 2026-10-31)

| Property | OCC-001 Total | OCC-002 Rentable | OCC-003 Offline | OCC-004 Leased occ. | OCC-005 Physical occ. | OCC-006 Preleasing | OCC-007 Available |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| FX-S | 500 | 500 | 0 | 490 / 500 = **0.98** | 485 / 500 = **0.97** | 450 / 500 = **0.90** | 500 - 490 = **10** |
| FX-A | 800 | 800 | 0 | 760 / 800 = **0.95** | 740 / 800 = **0.925** | 560 / 800 = **0.70** | 800 - 760 = **40** |
| FX-W | 300 | 270 | 30 | 216 / 270 = **0.80** | 189 / 270 = **0.70** | 108 / 270 = **0.40** | 270 - 216 = **54** |
| FX-Z | 100 | 0 | 100 | **UNAVAILABLE** (0 / 0) | **UNAVAILABLE** (0 / 0) | **UNAVAILABLE** (0 / 0) | 0 - 0 = **0** |
| FX-N | no data | no data | no data | no data | no data | no data | no data |

FX-Z is the zero-denominator case: the ratios have no value (`null` with reason `ZeroDenominator`), never 0%. Its count measures are still real values (100 physical, 0 rentable, 100 offline, 0 available). FX-N has no row at all, so every metric is `UNAVAILABLE` with reason `NoData`.

## 3. Expected values, whole portfolio (FX-S, FX-A, FX-W, FX-Z; FX-N has no data)

| Metric | Calculation | Expected |
| --- | --- | ---: |
| OCC-001 Total physical inventory | 500 + 800 + 300 + 100 | **1,700** |
| OCC-002 Rentable beds | 500 + 800 + 270 + 0 | **1,570** |
| OCC-003 Offline beds | 0 + 0 + 30 + 100 | **130** |
| OCC-004 Leased occupancy | (490 + 760 + 216 + 0) / 1,570 = 1,466 / 1,570 | **0.933758** |
| OCC-005 Physical occupancy | (485 + 740 + 189 + 0) / 1,570 = 1,414 / 1,570 | **0.900637** |
| OCC-006 Preleasing | (450 + 560 + 108 + 0) / 1,570 = 1,118 / 1,570 | **0.712102** |
| OCC-007 Available beds | 1,570 - 1,466 | **104** |

Bridge checks that must hold: 1,570 rentable + 130 offline = 1,700 total; 1,570 - 1,466 leased = 104 available (equals the sum of the property values 10 + 40 + 54 + 0).

### The weighting trap

Averaging the property percentages gives the wrong answer, and the tests assert the right one is returned instead:

| Metric | Correct (ratio of sums) | Wrong (average of property percentages) |
| --- | ---: | ---: |
| OCC-004 | 0.933758 | (0.98 + 0.95 + 0.80) / 3 = 0.91 (FX-Z left out because it has no ratio) |
| OCC-005 | 0.900637 | (0.97 + 0.925 + 0.70) / 3 = 0.865 |
| OCC-006 | 0.712102 | (0.90 + 0.70 + 0.40) / 3 = 0.6667 |

Gross leases versus bed counts and leased versus physical occupancy are different quantities: FX-S has 490 leased beds but 485 physically occupied beds, and the tests assert them separately.

## 4. Status expectations

| Condition | Expected metric status | Contract `dataStatus` |
| --- | --- | --- |
| All five properties in scope, FX-N has no data (4 of 5 with data) | PARTIAL | PARTIAL |
| All in-scope properties have data, dataset CURRENT, certified | SYNTHETIC | ILLUSTRATIVE |
| Dataset refresh status STALE, or a property's latest snapshot is more than 35 days older than the as-of date | STALE | STALE |
| Dataset refresh status PARTIAL | PARTIAL | PARTIAL |
| Definition not certified, or dataset UNCERTIFIED | PROVISIONAL | UNCERTIFIED |
| No refresh recorded, dataset UNAVAILABLE, or no in-scope property has data | FAILED | UNAVAILABLE |
| Any metric with no value (zero denominator or no data) | (whatever the data status is) | UNAVAILABLE for that metric |

The 35-day limit (`MetricStatusResolver.MaxSnapshotAgeDays`) is an **untuned starting value**: monthly snapshots plus a few days of load lag. Tune it when real feed schedules exist.

## 5. Decisions the fixtures pin down (see the change requests in `02_KPI...` section 3)

1. **Held beds are not modelled.** OCC-007 is rentable - leased - held with held = 0, and the stored `AvailableBeds` is reconciled against it (the fixture and `db/fixtures/occupancy-fixture.sql` fail if they differ) rather than used as a second definition.
2. **Preleasing uses net leased beds** from the latest pace snapshot for the term on or before the as-of date, over the rentable beds from the operating snapshot at the same as-of date (offline beds are not in the denominator).
3. **The as-of date selects the latest snapshot on or before it** for each property, separately. A later snapshot never leaks into an earlier as-of date.
4. **One term per campus, academic year and term type.** Preleasing is asked for by academic year and term type because a term row belongs to one campus.

## 6. Leasing pace (LEA-006..012)

The same five fixture properties, the term "Fall 2027-28" (starts 2027-08-20) at the **270-days-before-start milestone**. The C# fixtures treat the snapshot as the as-of date's latest; `db/fixtures/leasing-fixture.sql` uses real dates (as of 2026-11-30, snapshot 2026-11-23) and also adds the traps: a later snapshot that must be ignored, and a prior-year snapshot at the wrong milestone.

Basis = the property's target rentable beds (the LEA-010 denominator, stated in every response as `paceBasis`); target = the leasing target in the pace snapshot (the LEA-011 denominator). They differ on purpose.

| Property | Basis | Target | Gross | Cancelled | Net (gross - cancelled) | Executed agreements | Prior-year net at the same milestone |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| FX-S | 500 | 475 | 400 | 10 | 390 | 120 | 330 |
| FX-A | 800 | 760 | 520 | 20 | 500 | 160 | 480 |
| FX-W | 270 | 256 | 90 | 10 | 80 | 30 | none (its only prior-year snapshot is at 180 days) |
| FX-Z | 0 | 0 | 0 | 0 | 0 | 0 | 0 |
| FX-N | no snapshot | | | | | | |

### By property

| Property | LEA-009 Net | LEA-010 Pace | LEA-011 Target attainment | Prior-year pace | LEA-012 Delta |
| --- | ---: | --- | --- | --- | --- |
| FX-S | 390 | 390 / 500 = **0.78** | 390 / 475 = **0.821053** | 330 / 500 = 0.66 | (0.78 - 0.66) x 100 = **+12.0 pp** |
| FX-A | 500 | 500 / 800 = **0.625** | 500 / 760 = **0.657895** | 480 / 800 = 0.60 | **+2.5 pp** |
| FX-W | 80 | 80 / 270 = **0.296296** | 80 / 256 = **0.3125** | none | **UNAVAILABLE** (NoData: no matched prior-year snapshot; the 180-day one is never used as "nearest") |
| FX-Z | 0 | **UNAVAILABLE** (0 / 0) | **UNAVAILABLE** (0 / 0) | | **UNAVAILABLE** (ZeroDenominator) |
| FX-N | no data | **UNAVAILABLE** (NoData) | **UNAVAILABLE** | | **UNAVAILABLE** |

### Whole portfolio (FX-S, FX-A, FX-W, FX-Z; FX-N has no snapshot)

| Metric | Calculation | Expected |
| --- | --- | ---: |
| LEA-006 Executed lease agreements | 120 + 160 + 30 + 0 | **310** |
| LEA-007 Gross executed leased beds | 400 + 520 + 90 + 0 | **1,010** |
| LEA-008 Cancelled leased beds | 10 + 20 + 10 + 0 | **40** |
| LEA-009 Net leased beds | 1,010 - 40 | **970** |
| LEA-010 Leasing pace | 970 / (500 + 800 + 270 + 0) = 970 / 1,570 | **0.617834** |
| LEA-011 Target attainment | 970 / (475 + 760 + 256 + 0) = 970 / 1,491 | **0.650570** |
| LEA-012 Delta, matched cohort FX-S + FX-A + FX-Z | current (390 + 500 + 0) / 1,300 = 0.684615; prior (330 + 480 + 0) / 1,300 = 0.623077; difference | **+6.153846 pp** |

The weighting traps the tests assert against: the portfolio delta is **not** the average of the property deltas ((12.0 + 2.5) / 2 = 7.25), and FX-W is **not** in the delta cohort (it has no prior-year snapshot at the matched milestone), although it is in the current pace. Gross leased beds (1,010) and executed agreements (310) are different quantities, and net (970) is gross less cancelled, never the stored `NetLeasedBeds` if the two disagree (the service warns and uses the definition).

LEA-012 validation case from the dictionary: 88% against 84% is **+4.0 pp**, not +4.76% (`The_dictionary_validation_case_is_points_not_a_relative_change`).

### Pace curve (matched pace-day)

| Milestone (days before start) | Current pace (all properties with a snapshot) | Matched cohort | Prior-year pace (matched cohort) | Delta |
| --- | --- | --- | --- | --- |
| 365 | (145 + 190) / (500 + 800) = 335 / 1,300 = **0.257692** | FX-S, FX-A | 250 / 1,300 = **0.192308** | **+6.538462 pp** |
| 270 | (390 + 500 + 80) / 1,570 = **0.617834** | FX-S, FX-A (FX-W has no prior at 270) | 810 / 1,300 = **0.623077** against current 890 / 1,300 = 0.684615 | **+6.153846 pp** |

Points come out earliest milestone first (365, then 270). The current year only shows milestones on or before the as-of date; a milestone with no prior-year snapshot at exactly the same offset has no comparison.

## 7. Status expectations for leasing

| Condition | Expected status |
| --- | --- |
| 4 of 5 properties have a pace snapshot (FX-N has none) | PARTIAL, with a warning naming the count |
| Every in-scope property has one, dataset CURRENT | SYNTHETIC (ILLUSTRATIVE in the envelope) |
| A property's latest pace snapshot is more than 100 days older than the as-of date | STALE |
| Leasing dataset refresh UNAVAILABLE | FAILED |
| Executed lease cohort with agreements still inside the 30-day cancellation window | PROVISIONAL (when nothing outranks it), with a warning |

The seeded pace snapshots are weekly, counting back in sevens from the term start (the fixtures here use a few wider milestones), and they stop at the term start, so the 35-day monthly rule of section 4 does not fit a term already under way; the limit is `LeasingParameters.MaxPaceSnapshotAgeDays` = 100, an **untuned starting value**.

## 8. Funnel (LEA-001, 002, 004, 005)

Cohort period, as the C# fixtures take it: per-property counts already computed under the 30-day lead-to-application window and the 60-day application-to-lease window (both **untuned starting values**, `LeasingParameters`). `db/fixtures/leasing-fixture.sql` builds FX-S from individual prospects, leads and applications (as of 2026-11-30, period 2026-09-01 to 2026-11-30) and expects: **unique prospects 4, inquiry events 5, eligible prospects 3, prospects with an application inside the window 1, eligible applications 3, applications with an executed lease inside the window 1** (conversions 1/3 and 1/3). FX-A has no activity: true zeros and no conversion value.

| Property | Unique prospects | Inquiry events | Eligible prospects | With application | Eligible applications | With executed lease | LEA-004 | LEA-005 |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | --- | --- |
| FX-S | 100 | 220 | 80 | 20 | 60 | 30 | 20 / 80 = **0.25** | 30 / 60 = **0.50** |
| FX-A | 200 | 450 | 150 | 30 | 40 | 10 | 30 / 150 = **0.20** | 10 / 40 = **0.25** |
| FX-Z | 0 | 0 | 0 | 0 | 0 | 0 | **UNAVAILABLE** | **UNAVAILABLE** |
| Portfolio | 300 | 670 | 230 | 50 | 100 | 40 | 50 / 230 = **0.217391** | 40 / 100 = **0.40** |

Not the average of property percentages: (25% + 20%) / 2 = 22.5% and (50% + 25%) / 2 = 37.5%. Dictionary validation cases: 100 eligible prospects with 22 applications = **22.0%**; 80 eligible applications with 44 executed = **55.0%**.

Rules the SQL fixture pins down: a prospect still inside its window is counted in LEA-001 but not in the LEA-004 denominator; an application made after the window does not convert the prospect; only a stage event with outcome EXECUTED inside the window converts an application (an EXECUTED-stage event with no outcome, or one dated after the window, does not); repeat inquiries count again in LEA-002 but once in LEA-001; follow-ups and tour bookings are not inquiries. **LEA-003 (tours completed) is not built**: the seed records tour bookings only, and a booking is not a completed tour (change request CR-002).

## 9. Average days in funnel stage (LEA-013)

Completed transitions only, as of 2026-11-30, applications created 2026-09-01 to 2026-11-30: **7 transitions**.

| Stage left | Transitions | Summed days | Average |
| --- | ---: | ---: | ---: |
| APPLICATION_STARTED | 3 (2.0, 1.0, 4.0) | 7.0 | 7.0 / 3 = **2.333333** |
| APPLICATION_SUBMITTED | 3 (3.5, 75.0, 6.0) | 84.5 | 84.5 / 3 = **28.166667** |
| APPROVED | 1 (10.0) | 10.0 | **10.0** |
| EXECUTED (terminal) | 0 | 0 | **UNAVAILABLE** (no completed transition, never 0 days) |

One application's submit on 2026-12-05 is after the as-of date, so its transition is not yet complete (and appears, as the eighth, when the as-of date is 2026-12-31). The average is the ratio of summed days to transitions; the 75-day outlier is why the median and 90th percentile are returned alongside.

## 10. Lease cancellation rate (LEA-015)

As of 2026-11-30, term Fall 2027-28, **30-day** window (untuned). A lease is **mature** if executed on or before 2026-10-31 (as-of date minus 30 days, inclusive); it is **cancelled** if a cancellation event falls within 30 days after execution and is on record at the as-of date. Agreements, not beds.

| Property | Mature executed | Mature cancelled | Not yet mature | Rate | Mature beds / cancelled beds |
| --- | ---: | ---: | ---: | --- | --- |
| FX-S | 4 (executed 08-01, 08-10, 09-01, 10-31) | 1 (the 08-10 lease, cancelled after 15 days) | 2 (executed 11-10 and 11-15) | 1 / 4 = **0.25** | 8 / 4 |
| FX-A | 2 | 0 | 0 | 0 / 2 = **0** (a real zero) | 2 / 0 |
| FX-W | 0 | 0 | 0 | **UNAVAILABLE** | 0 / 0 |
| Portfolio | 6 | 1 | 2 | 1 / 6 = **0.166667** (not the average of 25% and 0%) | 10 / 4 |

What the SQL fixture adds: the 09-01 lease was cancelled after 44 days, outside the window, so it counts as not cancelled; the 11-15 lease was cancelled after 5 days but is not yet mature, so it is in neither numerator nor denominator; a lease executed after the as-of date and a lease of the prior-year term are not in the cohort; an execution date range narrows the cohort. The C# fixture (`CancellationRows`) reproduces the dictionary's validation case with a larger cohort: 20 cancellations from 400 mature agreements = **5.0%**, and a portfolio of 500 mature agreements with 30 cancelled = **6.0%** (not 7.5%).

## 11. Occupancy trend

Two snapshot dates over two properties: 2026-09-30 has FX-S (500 rentable, 470 occupied, 480 leased) and FX-A (800, 700, 720); 2026-10-31 has FX-S only (500, 485, 490).

| Snapshot date | Properties | Leased occupancy | Physical occupancy | Available beds |
| --- | ---: | --- | --- | ---: |
| 2026-09-30 | 2 | 1,200 / 1,300 = **0.923077** | 1,170 / 1,300 = **0.90** | 100 |
| 2026-10-31 | 1 (FX-A has no snapshot that date) | 490 / 500 = **0.98** | 485 / 500 = **0.97** | 10 |

Snapshots are semi-additive: counts add across properties on one date and never across dates; a point covers only the properties that have a snapshot on that exact date, and the response says how many. Term-specific operating snapshots are not part of the trend (the SQL fixture inserts one to prove it is ignored).

## 12. Untuned starting values (Phase 3b)

| Constant | Value | Where |
| --- | --- | --- |
| `LeasingParameters.LeadToApplicationWindowDays` | 30 | LEA-004 conversion window |
| `LeasingParameters.ApplicationToLeaseWindowDays` | 60 | LEA-005 conversion window |
| `LeasingParameters.CancellationWindowDays` | 30 | LEA-015 window and maturity |
| `LeasingParameters.DefaultCohortDays` | 90 | funnel and stage-aging default period |
| `LeasingParameters.MaxPaceSnapshotAgeDays` | 100 | leasing staleness |
| `MetricStatusResolver.MaxSnapshotAgeDays` | 35 | occupancy staleness (from 3a) |
| `DashboardParameters.PaceBehindWarningPoints` | 5 | pace card gets a WARNING at this many points or more behind last year (Phase 5a) |
| `DashboardParameters.FlatBandPoints` | 0.05 | a prior-year pace change smaller than this reads as flat (Phase 5a) |
| `DashboardParameters.RankingLimit` | 10 | properties listed in the pace ranking widget (Phase 5a) |
| `DashboardParameters.MaterialMovementPoints` | 3 | a property whose pace moved this many points or more against last year is listed under Material movements on the executive cockpit (Phase 8, untuned) |
| `DashboardParameters.CockpitListLimit` | 8 | movements, properties needing attention, exceptions and actions listed on the executive and operations cockpits (Phase 8) |

The composite dashboards (Phase 5a) calculate nothing: every card, chart point and table cell is a value from the calculators in sections 1 to 10, so the fixtures above are their fixtures. `DashboardTests.cs` checks the values on the dashboards against them (pace 0.617834, change +6.153846 points, physical occupancy 0.900637, 104 available beds).

## 13. Finance (Phase 9)

Fixture: properties FX-A and FX-B, October and November 2026 (both closed), USD. Accounts: 4000 rental revenue (REVENUE, RENT), 4090 concessions (CONTRA_REVENUE, CONCESSION), 5000 payroll (OPERATING_EXPENSE, PAYROLL, controllable), 5400 insurance (OPERATING_EXPENSE, INSURANCE); 6100 has no mapping. Month-end rentable beds: 100 and 50 in both months. Data: `FinanceFixtures.cs` (C#) and `db/fixtures/finance-fixture.sql` (SQL, rolls back).

| Measure | Hand calculation | Value |
| --- | --- | --- |
| Actual revenue / concessions / expenses | 294,000 / 17,000 / 142,000 (payroll 112,000, insurance 30,000) | |
| FIN-001 operating revenue | 294,000 - 17,000 | 277,000 |
| FIN-002 operating expenses | | 142,000 |
| FIN-003 NOI | 277,000 - 142,000 | 135,000 |
| FIN-004 NOI margin | 135,000 / 277,000 | 0.487365 |
| Average rentable beds | (150 + 150) / 2 months | 150 |
| FIN-010 / 011 / 012 / 013 per bed | 277,000, 142,000, 135,000, 112,000 over 150 | 1,846.67 / 946.67 / 900 / 746.67 |
| Budget revenue / concessions / expenses / NOI | 280,000 / 10,000 / 146,000 / 124,000 | |
| FIN-005 revenue variance | 277,000 - 270,000 | +7,000 favourable |
| FIN-006 expense variance | 142,000 - 146,000 | -4,000 favourable |
| FIN-007 NOI variance | 135,000 - 124,000 | +11,000 favourable |
| FIN-008 NOI variance percent | 11,000 / 124,000 | 0.088710 |
| FIN-009 actual NOI minus forecast NOI | 135,000 - 128,000 | +7,000 |
| NOI bridge (rent, concession, insurance, payroll) | +14,000, -7,000, 0, +4,000 | sum 11,000, unexplained 0 |
| Property NOI vs budget | FX-A 93,000 vs 84,000 (+9,000); FX-B 42,000 vs 40,000 (+2,000) | sum 11,000 |
| Property NOI margin | 93,000 / 195,000; 42,000 / 82,000 | 0.476923; 0.512195 (portfolio 0.487365, not their mean) |
| REV-007 receivable balance at 2026-11-30 | 70,000 + 14,000 + 6,000 + 3,000 + 2,000 | 95,000 |
| REV-010 delinquent rate | (6,000 + 3,000 + 2,000) / 95,000 | 0.115789 (FX-A 0.142857, FX-B 0.04; their mean 0.0914 would be wrong) |

Edge cases: a zero budget gives an amount but no percent (ZeroDenominator) and the favourability of the amount; no budget gives no amount and NOT_APPLICABLE; a basis with no lines is unknown, never 0; an unmapped account (6100, 999) is listed as UNMAPPED, left out of every total, and makes the result PROVISIONAL; a month that is not CLOSED or RESTATED makes it PROVISIONAL; a RESTATED month adds a warning only.

Untuned starting values (Phase 9): `FinanceParameters.MaxPeriodMonths` 36 (longest period a request may ask for); `FinanceParameters.NoiWarningShare` 0.02 (the NOI card turns WARNING when NOI is this share of budget or more below it); `FinanceParameters.RankingLimit` 10 (properties in the NOI ranking); `ReceivablesParameters.DelinquentBuckets` 31_60, 61_90, 90_PLUS (REV-010 numerator). The seeded FY2026 forecast V2 (revenue x0.99, concessions x1.15, expenses x1.02 of budget) is synthetic.

### 13b. Cash applications (Phase 12 close-out)

Not a registry metric: a summary of `dw.FactCashApplication` by application month. Net received is rent receipts less reversals; adjustments and other applications are shown on their own (the ledger gives them no sign). Fixture in `AssetAndCashTests.cs`, over the same two properties and months as section 13.

| Month | Property | Type | Sum | Entries |
| --- | --- | --- | --- | --- |
| October 2026 | FX-A | RENT_RECEIPT | 1,000 | 3 |
| October 2026 | FX-A | REVERSAL | 200 | 1 |
| November 2026 | FX-A | RENT_RECEIPT | 2,000 | 4 |
| November 2026 | FX-B | RENT_RECEIPT | 500 | 2 |
| November 2026 | FX-A | ADJUSTMENT | 50 | 1 |

Expected: receipts 3,500; reversals 200; **net received 3,300**; adjustments 50; 11 entries. October net received 800, November 2,500. The asset watchlist threshold stays at section 15.

## 13c. Run rate, forecast quality and NOI growth (Phase 12 close-out)

Fixture: the section 13 finance fixture (FX-A, FX-B, October and November 2026, forecast version FX-FORECAST-V2). Property-month NOI, actual / forecast: FX-A Oct 45,000 / 44,000; FX-A Nov 48,000 / 44,000; FX-B Oct 20,000 / 20,000; FX-B Nov 22,000 / 20,000.

| Measure | Hand calculation | Value |
| --- | --- | --- |
| FIN-016 forecast accuracy (both months closed) | (1,000 + 4,000 + 0 + 2,000) / 135,000 | 0.051852 (4 property-months, 2 months) |
| FIN-017 forecast bias | (44,000 + 44,000 + 20,000 + 20,000 - 135,000) / 135,000 = -7,000 / 135,000 | -0.051852 (forecast below actual) |
| FIN-018 actualized share | 2 closed months with a forecast / 2 months with a forecast | 1 |
| FIN-016 with November PROVISIONAL | (1,000 + 0) / (45,000 + 20,000); only October is compared | 0.015385 (2 property-months) |
| FIN-018 with November PROVISIONAL | 1 / 2 | 0.5 |
| FIN-014 run rate, September 68,000, October 71,000, November 71,000 | (68,000 + 71,000 + 71,000) / 3 x 1 month left | 70,000 |
| FIN-014 at June with 60,000 in each of April, May, June | 60,000 x 6 months left | 360,000 |
| FIN-014 at December | any average x 0 months left | 0 (a true 0) |
| AST-001 NOI growth: FX-A 93,000 now, 80,000 a year earlier; FX-B 42,000 and 40,000 | (135,000 - 120,000) / 120,000 | 0.125 (not the mean of 0.1625 and 0.05) |
| AST-001 with FX-B having no prior-year NOI | (93,000 - 80,000) / 80,000, cohort of 1, 1 left out | 0.1625 |

Edge cases: no forecast line or no closed month gives no accuracy and no bias (never 0); a total actual NOI of 0 gives ZeroDenominator; a run rate needs 3 months each with ledger lines, else it has no value; no property with NOI in both periods gives no growth, and a prior cohort total of 0 gives ZeroDenominator.

Untuned starting values: `ForecastParameters.RunRateMonths` 3. Two limits are stated in every response: the forecast is the latest version (not one frozen 30, 60 or 90 days before period end, so FIN-016 and FIN-017 flatter the forecast until versions are snapshotted), and the run rate is a simple average with no seasonality adjustment (the dictionary asks for a warning on seasonal costs; the response carries it). AST-001 is not adjusted for ownership share or acquisitions.

## 13d. Asset investment (Phase 12 close-out, synthetic data)

Fixture: the section 13 finance fixture (FX-A, FX-B, October and November 2026, both closed). Property NOI, actual / original underwriting: FX-A Oct 45,000 / 44,000, Nov 48,000 / 50,000; FX-B Oct 20,000 / 21,000, Nov 22,000 / 19,000. Plan milestones due in the period: FX-A 4 (3 done), FX-B 2 (2 done). FX-A value estimate 1,200,000 (FX-B none). FX-A debt service 30,000 a month with a 2,000 reserve (FX-B no debt). Completed projects: PRJ-1 baseline 150,000, measured 195,000, invested 450,000; PRJ-2 baseline 100,000, measured 90,000, invested 50,000.

| Measure | Hand calculation | Value |
| --- | --- | --- |
| AST-002 underwriting NOI variance | (93,000 + 42,000) - (94,000 + 40,000); FX-A -1,000, FX-B +2,000 | +1,000 (0.007463 of underwriting) |
| AST-002 with November not closed | (45,000 + 20,000) - (44,000 + 21,000) | 0 |
| AST-003 milestone completion | (3 + 2) / (4 + 2) | 0.833333 (FX-A 0.75; not the mean of 0.75 and 1) |
| AST-004 return on capital | ((195,000 - 150,000) + (90,000 - 100,000)) / (450,000 + 50,000) | 0.07 (PRJ-1 0.1, PRJ-2 -0.2; not their mean) |
| AST-005 implied cap rate | 12 months of 40,000 = 480,000 / a value of 8,000,000 | 0.06; with the fixture's two ledger months, no value |
| AST-006 DSCR | ((45,000 - 2,000) + (48,000 - 2,000)) / (30,000 + 30,000) | 1.483333 (FX-A only; FX-B has no debt) |
| AST-006 with debt service 40,000 a month | 89,000 / 80,000 | 1.1125, below the 1.25 flag |

Edge cases: nothing due is no completion rate (ZeroDenominator), not 100%; a project with 0 invested capital has no return; a month missing from the twelve gives no cap rate; no debt gives no coverage; a month that is not closed is left out of AST-002, AST-005 and AST-006.

Untuned starting values: `AssetInvestmentParameters.DscrCovenant` 1.25 (a stand-in for a lender covenant, which the demo data does not hold) and `TrailingMonths` 12. The seed derives synthetic underwriting (budget NOI times 0.94 to 1.06 by property), value estimates (2026 budget NOI over a 5.5% to 6.75% cap), debt (budget NOI over a 1.30 to 1.60 coverage, four properties unlevered), asset plans and one completed project (PRJ-E002); none of it stands for anything real. Scope: the property data is scoped through `app.fnAllowedProperty`; projects only through `app.fnAllowedProject`, so a user without a project grant has no AST-004. `db/fixtures/asset-fixture.sql` checks the SQL functions.

## 14. Facilities and marketing (Phase 10)

SQL fixture: `db/fixtures/facilities-fixture.sql` (one property, FX-F; as-of 2026-12-06, period 2026-09-07 to 2026-12-06; SLA targets 1, 3, 7, 14 days). API fixture: `FacilitiesFixtures` (two properties, FX-A and FX-B; the numbers below are the API fixture's, which exercise the ratio of sums across properties). Both are hand-calculated.

**Work orders (API fixture).** Open: A has 1 critical (age 4, past target) and 3 medium (ages 5, 10, 15; the last two past target, one on hold); B has 2 high (ages 20, 30, both past target) and 1 low (age 40, past target). Completed in the period: A 2 critical (1 on time, 3 days) and 6 medium (5 on time, 24 days); B 2 high (0 on time, 10 days).

| Measure | Hand calculation | Value |
| --- | --- | --- |
| MNT-001 open work orders | 1 + 3 + 2 + 1 | 7 |
| MNT-002 backlog age | (4 + 30 + 50 + 40) / 7 | 17.714286 days |
| Open past target; on hold | 1 + 2 + 2 + 1; 1 | 6; 1 |
| Age buckets 0-7 / 8-14 / 15-30 / 31+ | 2 / 1 / 3 / 1 | adds to 7 |
| MNT-003 SLA compliance | (1 + 5 + 0) / (2 + 6 + 2) | 0.6 (critical 0.5, high 0, medium 0.833333, low no value) |
| MNT-004 average resolution time | (3 + 24 + 10) / 10 | 3.7 days |
| Property A / B backlog age | 34 / 4; 90 / 3 | 8.5; 30 (portfolio 17.71, not their mean 19.25) |

**Turns (API fixture).** A: 4 ready, 40 cycle days, 3 on time, cost 2,000, 2 open (6 beds), 1 late (3 beds), 1 due soon (2 beds). B: 6 ready, 66 cycle days, 6 on time, cost 3,000, none open.

| Measure | Hand calculation | Value |
| --- | --- | --- |
| MNT-006 turn cycle time | (40 + 66) / 10 | 10.6 days (median 10, 90th percentile 15 as fixed in the store fixture) |
| MNT-007 turn cost per unit | 5,000 / 10 | 500 |
| MNT-008 ready-by-date rate | (3 + 6) / 10 | 0.9 (A 0.75, B 1.0) |
| OCC-012 future availability exposure | 1 late + 1 due soon | 2 units, 5 beds (open: 2 units, 6 beds) |

**Marketing (API fixture).** A web: spend 1,000, 50 prospects, 80 inquiry events, 20 applications, 10 leases; A referral: 200, 10, 12, 6, 4; B web: 500, 30, 40, 10, 5; B referral: 0, 5, 5, 2, 1.

| Measure | Hand calculation | Value |
| --- | --- | --- |
| MKT-001 spend | 1,000 + 200 + 500 + 0 | 1,700 |
| MKT-002 cost per lead | 1,700 / 95 prospects | 17.894737 |
| MKT-003 cost per application | 1,700 / 38 | 44.736842 |
| MKT-004 cost per executed lease | 1,700 / 20 | 85 |
| MKT-005 lead-to-lease | 20 / 95 | 0.210526 |
| Web channel | spend 1,500; 80 prospects; 30 applications; 15 leases | 18.75 per lead, 50 per application, 100 per lease, 0.1875 |
| Referral channel | spend 200; 15 prospects; 8 applications; 5 leases | 13.333333, 25, 40, 0.333333 |

Edge cases: a ratio of nothing has no value (no completed work gives no SLA rate; a priority with no completions has none; no ready turns gives no cycle time); a property with no work orders or turns is counted as missing, not as a perfect score; a cost with no spend has no value (never 0); a channel with spend and no leases has a cost per lead but no cost per lease; a channel with no spend still has its lead-to-lease rate.

**Attribution and basis.** Marketing outcomes use first-source attribution: a prospect belongs to the lead source it was first recorded with and its applications and executed leases follow it. Spend is dated by spend date, prospects by first inquiry date, applications by created date. The cohorts are not lagged against spend and recent applications have had little time to become leases, so the latest weeks understate leases. Work-order status is the latest recorded one: a completion after the as-of date counts the order as open on it; a later cancellation is not undone.

Untuned starting values (Phase 10): `FacilitiesParameters.CriticalSlaDays` 1, `HighSlaDays` 3, `MediumSlaDays` 7, `LowSlaDays` 14; `DefaultPeriodDays` 90 and `MaxPeriodDays` 1100 (also `MarketingParameters`); `ExposureHorizonDays` 14 (an open turn due within this many days counts as exposure); `RankingLimit` 10. The age buckets (7, 14, 30 days) are fixed in `sem.fnWorkOrderBacklog`.

## 15. Asset watchlist (Phase 12)

The watchlist is a rule over the finance results (section 13), not a metric: it recalculates nothing. A property with data is listed when its NOI is more than 5% below budget (`NoiVsBudget.Percent < -0.05`) or its NOI is negative.

| Property | NOI | NOI vs budget | Listed | Reason |
|---|---|---|---|---|
| Alder Court | 50 | -0.0500 | no | exactly at the threshold is not below it |
| Birch Hall | 40 | -0.0501 | yes | NOI_BELOW_BUDGET |
| Cedar Row | 40 | -0.2000 | yes (first) | NOI_BELOW_BUDGET |
| Dune Place | -5 | no budget | yes | NEGATIVE_NOI |
| Elm House | no data | n/a | no | not judged |
| Fir Lodge | 80 | +0.1000 | no | |

Order: largest shortfall first, a property with no budget comparison after those, then by name. Covered by `AssetWatchlistTests`.

Untuned starting value (Phase 12): `AssetParameters.NoiShortfall` 0.05.

## 16. Capital projects (Phase 12)

As-of 2026-12-06, one currency (USD). Forecast at completion (FAC) = spent + approved commitments; pending changes are never counted. Cost variance = FAC − approved budget (DEV-001). Schedule variance (DEV-002) = the largest slip of a project's critical milestones, where slip = (actual date, or forecast date while open) − baseline date; positive is late.

| Project | Budget | Spent | Committed | Pending | FAC | Cost variance | Variance of budget | % spent |
|---|---|---|---|---|---|---|---|---|
| Alpha | 1,000,000 | 300,000 | 500,000 | 50,000 | 800,000 | -200,000 | -0.20 | 0.30 |
| Bravo | 2,000,000 | 900,000 | 1,300,000 | 0 | 2,200,000 | +200,000 | +0.10 | 0.45 |
| Charlie | 500,000 | 100,000 | 0 | 0 | 100,000 | -400,000 | -0.80 | 0.20 |
| **All** | 3,500,000 | 1,300,000 | 1,800,000 | 50,000 | 3,100,000 | **-400,000** | -400,000 / 3,500,000 = -0.114286 | |

Schedule: Alpha's critical milestones slip 0 (design, complete on baseline) and 12 (permits, open, forecast 13 June against 1 June), so its variance is 12; its stabilization milestone (59 days, not critical) is ignored. Bravo's critical substantial-completion milestone is 30 days late and open. Charlie has no milestones, so no value (never 0). Worst project: 30. At risk (status AT_RISK, or critical slip over 14 days): Bravo (30) and Charlie (status); Alpha (12) is not. Overdue milestones (open, forecast before the as-of date): Alpha permits and Bravo substantial completion = 2.

Edge cases: no projects or a project without a budget has no cost ratio; projects in two currencies are never added (no total); a project with no cost lines has FAC 0, which is a value. DEV-003 (cost per delivered bed) and DEV-004 (contingency remaining) are not built: the data has no delivered-bed count and no contingency line.

Untuned starting value (Phase 12): `DevelopmentParameters.AtRiskSlipDays` 14.

## 17. Partnership obligations (Phase 12)

As-of 2026-12-06, period 2026-09-07 to 2026-12-06, due-soon horizon 30 days. An obligation is **complete** only when its status AND its evidence status are each COMPLETE or ACCEPTED. P3-001 = complete obligations due in the period (and on or before the as-of date) / all obligations due in the period, as a ratio of sums.

| Agreement | Obligations (due date, status / evidence) |
|---|---|
| Juniper | J-1 30 Sep COMPLETE/COMPLETE; J-2 15 Oct ACCEPTED/ACCEPTED; J-3 20 Nov IN_PROGRESS/INCOMPLETE; J-4 16 Dec OPEN/NOT_STARTED; J-5 31 Mar 2027 OPEN/NOT_STARTED |
| Cedar | C-1 31 Oct COMPLETE/INCOMPLETE (work done, evidence missing); C-2 30 Nov IN_PROGRESS/NOT_STARTED |
| Quiet | Q-1 31 Mar 2027 OPEN/NOT_STARTED |

| Agreement | Due in period | Complete | P3-001 | Open | Overdue | Due soon | Evidence incomplete |
|---|---|---|---|---|---|---|---|
| Juniper | 3 (J-1..J-3) | 2 | 2/3 = 0.666667 | 3 | 1 (J-3) | 1 (J-4, 10 days) | 3 |
| Cedar | 2 | 0 (C-1 has no evidence) | 0/2 = 0 | 2 | 2 | 0 | 2 |
| Quiet | 0 | 0 | no value (0 of 0), never 0 | 1 | 0 | 0 | 1 |
| **All** | 5 | 2 | **2/5 = 0.4** (not the mean of the rates, 1/3) | 6 | 3 | 1 | 6 |

Edge cases: an obligation due on the as-of date is due soon, not overdue; an obligation due after the as-of date is not in the period even if the period's end date is later (it cannot be: the end date may not pass the as-of date). Agreements are ordered by most overdue first, then code. P3-002 (partner report on-time rate) is not built: delivery and acceptance are not recorded as separate dated states.

Untuned starting values (Phase 12): `PartnershipParameters.DefaultPeriodDays` 90, `MaxPeriodDays` 730, `DueSoonDays` 30.

## 18. Ownership and legal (Phase 12 part 4)

As-of 2026-12-06. **INV-002** = contributed / committed; **INV-003** = (income + capital distributions dated on or before the as-of date) / contributed; both from the latest commitment snapshot on or before the as-of date. Totals are ratios of sums over the vehicles that have a snapshot, in one currency only. **LEG-001** = complete obligations due on or before the as-of date / all obligations due on or before it, where an obligation is complete only when its status AND its evidence status are each COMPLETE or ACCEPTED. Due-soon horizon 30 days.

| Vehicle | Snapshot (committed / contributed) | Distributions to date | INV-002 | INV-003 |
|---|---|---|---|---|
| Fund | 30 Sep: 250M / 180M (30 Jun 150M is superseded; a 31 Mar 2027 snapshot is not read) | income 7.5M + capital 12M = 19.5M (a 31 Dec distribution is not read) | 180/250 = 0.72 | 19.5/180 = 0.108333 |
| JV | 60M / 60M | income 2.4M | 1 | 2.4/60 = 0.04 |
| P3 | 90M / 45M | none | 0.5 | 0 (a real zero) |
| Single | no snapshot | none | no value, never 0 | no value |
| **Total (three with a snapshot)** | 400M / 285M | 21.9M | **285/400 = 0.7125** (not the mean of the rates) | **21.9/285 = 0.076842** |

Edge cases: nothing committed or contributed is a zero denominator (no value); a vehicle with distributions but no snapshot is left out of the total; vehicles in more than one currency have no total.

| Vehicle | Obligations (due, status / evidence) | Due to date | Complete | LEG-001 | Open | Overdue | Due soon | Evidence incomplete |
|---|---|---|---|---|---|---|---|---|
| Fund | L-1 31 Oct COMPLETE/COMPLETE; L-2 15 Nov COMPLETE/INCOMPLETE (no evidence); L-3 20 Dec OPEN/NOT_STARTED | 2 | 1 | 0.5 | 2 | 1 (L-2) | 1 (L-3, 14 days) | 2 |
| JV | L-9 15 Oct COMPLETE/COMPLETE; L-4 30 Nov IN_PROGRESS/NOT_STARTED; L-5 28 Feb 2027 OPEN | 2 | 1 | 0.5 | 2 | 1 (L-4) | 0 | 2 |
| P3 | L-6 30 Sep ACCEPTED/ACCEPTED; L-7 31 Mar 2027 OPEN | 1 | 1 | 1 | 1 | 0 | 0 | 1 |
| Single | L-8 30 Jun 2027 OPEN | 0 | 0 | no value (0 of 0) | 1 | 0 | 0 | 1 |
| **All** | | 5 | 3 | **3/5 = 0.6** (not the mean of the rates, 2/3) | 6 | 2 | 1 | 6 |

Vehicles are ordered most overdue first, then by code (Fund, JV, P3, Single). Fixtures: `server/CampusInsights.Api.Tests/InvestorLegalTests.cs` and `db/fixtures/investor-legal-fixture.sql`. Reading is only through an `OWNERSHIP_VEHICLE` grant (`app.fnAllowedVehicle`): a region or portfolio grant reaches no vehicle.

Untuned starting values (Phase 12 part 4): `LegalParameters.DueSoonDays` 30. INV-001 (report reconciliation status) is a status, not a number, and is not built.

## 19. Renewals and rent (Phase 12.5 part A)

As-of 2026-12-06, period 2026-09-07 to 2026-12-06, maturity window 90 days. Two properties. Renewals are the latest cohort snapshot per property on or before the as-of date; every ratio is a ratio of sums.

| Property | Eligible | Offers | Accepted | Executed | Declined | Pending | Mature |
|---|---|---|---|---|---|---|---|
| A | 100 | 90 | 60 | 50 | 20 | 10 | yes |
| B | 50 | 40 | 30 | 20 | 5 | 5 | no |
| **All** | 150 | 130 | 90 | 70 | 25 | 15 | |

| Measure | Working | Result |
|---|---|---|
| REN-001 to 004 | the sums above | 150, 130, 90, 70 |
| REN-005 conversion | 70 / 150 (not the mean of 0.5 and 0.4, which is 0.45) | 0.46667; A 0.5, B 0.4; PROVISIONAL (B is immature) |
| REN-006 offer rate | 130 / 150 | 0.86667 |
| REN-009 maturity | 1 mature cohort / 2 cohorts | 0.5 |
| No cohort in scope | no eligible beds | no value (ZeroDenominator), never 0 |

Rent, one currency (USD).

| Property | In-force leases | In-force beds | In-force monthly rent | Scheduled base rent (period) | Concessions (period) | Bed-months |
|---|---|---|---|---|---|---|
| A | 10 | 12 | 6,000 | 18,000 | 1,000 | 36 |
| B | 5 | 5 | 2,500 | 7,500 | 0 | 15 |
| **All** | 15 | 17 | 8,500 | 25,500 | 1,000 | 51 |

| Measure | Working | Result |
|---|---|---|
| LEA-016 average contractual rent per leased bed | 8,500 / 17 | 500 |
| LEA-017 effective rent per bed-month | (25,500 - 1,000) / 51 | 480.39 |
| LEA-018 concession rate | 1,000 / 25,500 | 0.03922 |
| REV-001 contractual scheduled rent | 18,000 + 7,500 | 25,500 |
| REV-002 scheduled concessions | 1,000 + 0 | 1,000 |
| REV-003 effective contractual rent | 25,500 - 1,000 | 24,500 |

SQL fixture (`db/fixtures/renewals-fixture.sql`, property FX-R): latest snapshot on or before the as-of date is used (a later one is ignored); leases in force 2 (a cancelled lease is excluded), beds 3,
monthly rent 1,500; scheduled rent in the period 2,500 (a charge before the period and one after the as-of date are excluded), concessions 100, bed-months 5. Fixtures: `RenewalTests.cs`.

Untuned starting values (Phase 12.5 part A): `RenewalParameters.MaturityDays` 90, default period 90 days. Not built: REN-007 (nothing links a renewal to the lease it replaces) and REN-008 (the cohort carries no
separate retention policy, so it would repeat REN-005).

## 20. Readiness, lead response and lead-to-lease (Phase 12.5 part B)

As-of 2026-12-06, period 2026-09-07 to 2026-12-06, vacancy horizon 60 days, aging 30 days, lead window 120 days. Two properties; every ratio is a ratio of sums.

| Measure | Property A | Property B | Working | All |
|---|---|---|---|---|
| OCC-008 expected vacancy beds | 10 (3 leases) | 2 (1 lease) | 10 + 2 | 12 |
| OCC-010 readiness rate (beds due / on time) | 15 / 12 | 9 / 9 | 21 / 24 (not the mean of 0.8 and 1.0) | 0.875 |
| OCC-011 average days to ready (turns, cycle days) | 6, 54 | 4, 36 | 90 / 10 | 9 |
| OCC-013 inventory utilization (occupied / rentable) | 270 / 300 | 180 / 200 | 450 / 500 | 0.9 |
| LEA-014 open application age (apps, age days) | 10, 200 (4 aging) | 5, 100 (1 aging) | 300 / 15 | 20 days |
| LEA-019 lead response (responses, minutes) | 20, 1,200 | 10, 600 | 1,800 / 60 / 30 | 1.0 hour |
| LEA-020 lead-to-lease (mature, converted, immature) | 30, 6, 10 | 10, 4, 10 | 10 / 40; 20 still inside their window | 0.25 |

No source rows (nothing due, no snapshot, no open application, no response, no mature prospect) gives no value (ZeroDenominator), never 0.

SQL fixture (`db/fixtures/pipeline-fixture.sql`, property FX-P): two leases end inside the horizon (6 beds; a cancelled lease, a later end and an end on the as-of date are excluded); turns due 3 (9 beds), 3 beds
ready on time, 2 ready with 28 cycle days; 3 snapshots in the period (265 of 300 beds); open applications 3 with total age 126 (10 + 96 + 20), 1 aging; 2 responses totalling 180 minutes (a later one, a follow-up,
an earlier one and one with no response are excluded); lead-to-lease: 4 prospects whose window ended in the period, 1 converted (a lease after the window and a cancelled lease do not count), 2 still inside the window.
Fixtures: `PipelineTests.cs`.

Untuned starting values (Phase 12.5 part B): `PipelineParameters.ExpectedVacancyHorizonDays` 60, `ApplicationAgingDays` 30, `LeadWindowDays` 120, default period 90 days. Not built: OCC-009 (vacancy days: bed allocations are not
sequenced per bed, so there is no move-out to next move-in gap). OCC-008 is projected lease expiration only (no notices are recorded). The seed now links each non-cancelled lease to an earlier prospect of the same property.

## 21. Exceptions and actions (Phase 12.5 part C)

As-of 2026-12-06, period 2026-09-07 to 2026-12-06. Two properties, USD. Exposure is the stated estimate on exceptions open at the as-of date; every ratio is a ratio of sums.

| Measure | Property A | Property B | Working | All |
|---|---|---|---|---|
| ENT-001 exception exposure (open; with estimate) | 4 open (3), 30,000 | 2 open (1), 5,000 | 30,000 + 5,000; 2 exceptions have no estimate and are counted, not valued at 0 | 35,000 |
| ENT-002 action overdue rate (overdue / open with a due date) | 3 / 10 | 2 / 5 | 5 / 15 (not the mean of 0.3 and 0.4) | 0.3333 |
| ENT-003 time to acknowledge (responded, minutes) | 2, 600 | 2, 300 | 900 / 60 / 4 | 3.75 hours |
| ENT-004 time to resolve (resolved, minutes) | 3, 4,320 | 1, 1,440 | 5,760 / 60 / 4 | 24 hours |

No exceptions or dated actions give no value (ZeroDenominator) for the three ratios, never 0; exposure with nothing open is a true 0.

SQL fixture (`db/fixtures/enterprise-fixture.sql`, property FX-X): 3 open exceptions, 2 with an estimate, exposure 15,000 (a resolved, a dismissed and a later exception are excluded); 3 first responses totalling 1,260
minutes (an exception nobody touched is not in the average); 1 resolution in the period of 3,600 minutes (one after the as-of date is excluded); 3 open actions with a due date, 2 overdue (one with no due date, one complete
and one created after the as-of date are excluded). Fixtures: `EnterpriseTests.cs`.

Untuned starting values (Phase 12.5 part C): default period 90 days. Status is the latest recorded one (no status history table), the first response is the first `EXCEPTION_STATUS_CHANGED` audit event, overlap
between exceptions is not detected, and exceptions or actions with no property are not reached by this property-scoped read.

## 22. Expenses and vendors (Phase 12.5 part D)

As-of 2026-12-06, period 2026-09-07 to 2026-12-06, SLA targets as MNT-003 (1, 3, 7, 14 days). Two properties, USD. Vendor spend is the actual cost of work orders completed in the period; every ratio is a ratio of sums.

| Vendor | Property A (completed, on time, spend) | Property B | All (spend, share) | On time |
|---|---|---|---|---|
| V1 | 10, 8, 6,000 | none | 6,000, 0.60 | 8 of 10 |
| V2 | 5, 5, 2,000 | 3, 1, 1,000 | 3,000, 0.30 | 6 of 8 |
| V3 | none | 2, 2, 500 | 500, 0.05 | 2 of 2 |
| V4 | none | 2, 1, 500 | 500, 0.05 | 1 of 2 |
| **All** | | | 10,000 | 17 of 22 |

| Property | Controllable actual | Controllable budget | Utilities | Rentable bed-months | Closed months |
|---|---|---|---|---|---|
| A | 120,000 | 100,000 | 30,000 | 3,000 | 3 |
| B | 40,000 | 50,000 | 10,000 | 1,000 | 3 |
| **All** | 160,000 | 150,000 | 40,000 | 4,000 | |

| Measure | Working | Result |
|---|---|---|
| EXP-003 vendor spend concentration | top 3 vendors (V1, V2, V3 or V4 by order) 6,000 + 3,000 + 500 = 9,500 / 10,000 | 0.95 |
| EXP-010 vendor SLA compliance | 17 / 22 | 0.77273 |
| EXP-006 utility cost per rentable bed-month | 40,000 / 4,000 | 10.00 |
| EXP-008 controllable expense variance | (160,000 - 150,000) / 150,000 (A is +20%, B is -20%; the portfolio rate is not their mean) | +0.06667 (over budget) |

No vendor spend, no closed month or a zero controllable budget gives no value (ZeroDenominator), never 0.

SQL fixture (`db/fixtures/procurement-fixture.sql`, property FX-V): vendor A completed 2 (1 on time) at 1,500, vendor B completed 1 (on time) at 250; a work order with no vendor, one completed after the as-of date,
one still open and one completed before the period are excluded. `sem.fnExpenseControl` composes `sem.fnFinanceActuals` and `sem.fnFinanceBudget` (proven by `finance-fixture.sql`) with the closed-month filter. Fixtures:
`ProcurementTests.cs`.

Untuned starting values (Phase 12.5 part D): `ExpenseParameters.TopVendorCount` 3, vendor table limit 10, default period 90 days; SLA targets are `FacilitiesParameters`. Not built: EXP-001, 002 (purchase orders), EXP-004
(contracts), EXP-005 (invoices), EXP-007 (utility meters) and EXP-009 (price variance): none of those records are in the data.

## 23. Baseline forecasts (Phase 13)

Starting values (named constants in `BaselineParameters`, **untuned**): horizon default 6 and maximum 12 months, season 12 months, backtest horizons 1 to 6 months. Tests: `ForecastTests.cs`.

### FCT-001 leasing pace

Two earlier terms, matched at the 90-day milestone: 2024-25 has 600 net leased beds at 90 days and 900 at term start; 2025-26 has 500 and 800. The coming term has 550 beds at 90 days (target 1,000).

- Forecast = 550 x (900 + 800) / (600 + 500) = **850** beds (85.0% of target); the current rate is 55.0%.
- Implied by each earlier term: 550 x 900 / 600 = 825 and 550 x 800 / 500 = 880, so the range is **825 to 880**.
- Backtest (leave one term out): holding out 2024-25 predicts 600 x 800 / 500 = 960 against 900; holding out 2025-26 predicts 500 x 900 / 600 = 750 against 800. WAPE = (60 + 50) / 1,700 = **6.47%**, bias = (60 - 50) / 1,700 = **+0.59%**.
- One earlier term: forecast 550 x 900 / 600 = 825, no range, no backtest. A milestone that no earlier term has (for example 75 days) gives no forecast (never the nearest milestone). At 0 days the forecast is the actual.

### FCT-002 occupancy

100 rentable beds each month. 2025 occupied beds, January to December: 90, 91, 92, 93, 94, 95, 96, 97, 98, 99, 98, 97. 2026: January 92, February 93, March 94 (latest month, 94.0%).

- April 2026 = April 2025 (93%) + (94% - March 2025 92%) = **95%**; May 2026 = 94% + 2 points = **96%**.
- Backtest: three past origins and horizons are re-forecast and all land exactly (every year-on-year change is 2 points), so WAPE is 0 and the band has no width. A month whose year-earlier month is missing has no forecast. The result is held between 0% and 100%.

### FCT-003 backtest error

The WAPE and bias of the two fixtures above. For published versions the same arithmetic is applied to the stored forecast against actuals once the target date has passed (Phase 13b).

### Scenario workbench (hypothetical)

Base: 850 forecast leased beds, 1,000 target beds, average contractual rent 800 per bed per month, 10 months of rent over the term (`ScenarioParameters.TermMonths`, untuned). Limits: pace shift within 25 points, rent change within 20%, offline beds 0 to the target.

- Pace shift -5 points: leased beds 850 - 50 = **800** (-50), share of target 85.0% to **80.0%**, term rent 850 x 800 x 10 = 6,800,000 to 800 x 800 x 10 = **6,400,000** (-400,000).
- Pace +10 points, rent +5%, 100 beds offline: 850 + 100 = 950, capped at 1,000 - 100 = **900**; rent 900 x 840 x 10 = **7,560,000**.
- No average rent in scope: the revenue line has no value (never 0). Leased beds never go below 0.

### Forecast accuracy (published versions)

A published pace version that forecast 850 beds and found 900 at term start: WAPE 50 / 900 = **5.56%**, bias -50 / 900 = **-5.56%** (forecast too low). Occupancy months are due at month end and scored as rates; pace is in beds; the two are summarised apart and never added. A version whose target date has not passed has no error (never 0) and an actualized share of 0.

## 24. Governed assistant (Phase 14)

Nothing here is a KPI: the assistant reports metrics that already have fixtures. These hand checks cover the one calculation it adds (ranked contributors) and its limits.

### AI-007 contributors to a movement in leased occupancy

Scope rate = leased beds over rentable beds. A property contributes (its leased beds / scope rentable now) less (its leased beds / scope rentable then); the contributions add up to the change exactly.

- Then: A 80 of 100, B 50 of 100 (65.0%). Now: A 90 of 100, B 60 of 100 (75.0%). Change **+10.0 points**; A contributes 90/200 - 80/200 = **+5.0**, B 60/200 - 50/200 = **+5.0**.
- Rentable beds change: then as above (200 rentable); now A 90 of 100, B 50 of 80 (140 of 180 = 77.8%). Change **+12.78 points**; A = 90/180 - 80/200 = **+10.0**, B = 50/180 - 50/200 = **+2.78**; unexplained 0.
- A date with no scope rate gives no answer (never 0 points). The list is cut to the top 8 by size of contribution.

### Limits (UNTUNED starting values, `AiLimits`)

Question up to 500 characters; at most 4 tool calls per question; 4,000 output tokens per request (thinking included); 60,000 tokens and 30 requests an hour per person per day/hour; 1,000,000 tokens a day for everyone; lists of 8. Estimated cost uses list prices for the default model ($2 / $10 per million tokens) and is an estimate only. Over any limit the request is refused with a 429 and a plain message.

### Offline assistant routing

Exceptions words go to `exception_summary`; movement words ("why", "change", "dropped") to `variance_contributors` (7 days for "week", 90 for "quarter", else 30); ranking words ("compare", "best", "lowest", "properties") to `property_comparison`; everything else to `metric_lookup` (physical, available, offline, rentable and inventory words pick the metric; the default is leased occupancy). The fixed evaluation set (Phase 14b) asserts this table.

## 25. Data operations (Phase 15)

Not KPIs: hand checks for the dataset health rules and the SCN-010 demonstration (`Domain/DataOpsRules.cs`, `DataOpsTests.cs`).

### Status order and overall health

CURRENT 0, UNCERTIFIED 1, PARTIAL 2, STALE 3, UNAVAILABLE 4; the overall status is the worst dataset's. Datasets CURRENT, STALE, PARTIAL, CURRENT with one failing quality rule of three: overall **STALE**, counts STALE 1, PARTIAL 1, CURRENT 2, quality failures **1 of 3**, needs attention. Every dataset CURRENT and every rule passing: overall CURRENT, no attention. A failing rule on otherwise current data still needs attention. No datasets at all is CURRENT, never an error.

### SCN-010 changes (rowsLoaded 11,000)

| Action | Allowed when | Run | Dataset | Rows | Quality |
|---|---|---|---|---|---|
| STALE | CURRENT | FAILED | STALE, last refresh unchanged, next expected 26 hours ago | 0 read, 0 written | FAIL, 1 |
| PARTIAL | CURRENT | PARTIAL | PARTIAL, last refresh now, next expected tomorrow | read 11,000, written **6,600** (60%, `DataOps.PartialKeepPercent`), rejected **4,400** | FAIL, 4,400, "4,400 of 11,000 rows were rejected." |
| FAILED | CURRENT | FAILED | UNAVAILABLE, last refresh unchanged | 0 | FAIL, 1 |
| RECOVER | not CURRENT | SUCCEEDED | CURRENT, last refresh now, next expected tomorrow | 11,000 read and written, 0 rejected | PASS, 0 |

Written plus rejected always equals read. The dataset's recorded row count is never changed, so recovery restores nothing it did not take. A change on a dataset in the wrong state returns 409 with the reason and writes nothing (but audits the refusal). The partial percentage is an untuned starting value.

### Metric certification

A metric is **certified** when its recorded status is SYNTHETIC_CERTIFIED or CERTIFIED; it **agrees** when the recorded status and version equal the code registry's. OCC-004 recorded SYNTHETIC_CERTIFIED 1.0 against a registry of the same: certified, agrees, no caveats. Recorded UNCERTIFIED against a registry of SYNTHETIC_CERTIFIED: not certified, disagrees, one caveat. A code with no registry entry (for example ZZZ-999) is documented only: not implemented, one caveat.

## 26. Cash collections forecast (Phase 16 part E7, requirement REV-005)

Not a registry KPI: the KPI dictionary already uses REV-005 for other operating revenue. Hand check for `CollectionsCalculator` (`CollectionsForecastTests.cs`). Starting values in `CollectionsParameters` are untuned: history 6 closed months, window 3 months, at least 3 months with cash, default horizon 3, at most 6.

As of 2026-12-07 the last closed month is November 2026 and the history is June to November. Cash applied at one property, USD:

| Month | Receipts | Reversals | Net received |
|---|---|---|---|
| Jun | 1,000 | 0 | 1,000 |
| Jul | 1,200 | 0 | 1,200 |
| Aug | 1,100 | 0 | 1,100 |
| Sep | 1,300 | 0 | 1,300 |
| Oct | 1,200 | 200 | 1,000 |
| Nov | 1,500 | 0 | 1,500 |

- **Baseline** = (Sep 1,300 + Oct 1,000 + Nov 1,500) / 3 = 3,800 / 3 = **1,266.67** a month, held flat for December, January and February.
- **Backtest** predicts a month from the three before it: Sep 1,100 against 1,300; Oct 1,200 against 1,000; Nov 1,133.33 against 1,500.
- **WAPE** = (200 + 200 + 366.67) / (1,300 + 1,000 + 1,500) = 766.67 / 3,800 = **0.2018**, a ratio of sums (the sum of absolute errors over the sum of actuals). No actuals gives no value.
- A month with no cash applied counts as nothing received, but a forecast needs at least three of the six months to have cash. With only two months of cash there is **no forecast** (never a zero).
- Gap case: cash only in Aug, Sep and Nov at 900 each gives the window Sep, Oct, Nov = (900 + 0 + 900) / 3 = **600**.
- Past-due share of receivables is past due over open (a ratio of sums): 100 of 400 = 25%; no open balance gives no value.
- A horizon of 0 or more than 6 is refused with 400.

### Other Phase 16 rules (hand checks in the unit tests)

- **Meeting cadence** (`ReportCollaborationTests`): weekly adds 7 days; monthly from 31 January lands on 28 February but a roll from the planned date keeps the 31st (31 March); quarterly adds three months.
- **Stage gates** (`DevelopmentGateTests`): a gate needs every earlier gate approved; a rejected gate can be requested again; approval needs at least one evidence item and a decider who is not the requester.
- **Project comparison** (`DevelopmentGateTests`): a completed project with budget 480,000, spent 455,000 and no commitments has cost variance -25,000; a milestone finishing on 2025-10-14 against a baseline end of 2025-09-30 is 14 days late; NOI 1,000 baseline and 1,200 measured is +20%; a zero baseline or no measurement gives no value.
- **Commitment delivery** (`PartnerWorkTests`): delivered over committed per currency as a ratio of sums, for example USD 500 + 1,500 delivered of 1,000 + 3,000 committed = 50%.


## 27. Tool drawer calculating tools (Phase 24, T2)

Hand checks in `ToolTests.cs`. None of these is a KPI with a metric code: each is arithmetic over figures the governed services return. A figure that cannot be worked out has a reason and no value.

Starting values, **untuned** (`ToolParameters`): funnel back-solver **25** further leases; rent tool **20** beds given the concession, a one-off concession of 0 and the scenario term of 10 months.

### Beds to target

Next term starts 2027-08-20 and the as-of date is 175 days before it. This term: 350 net leased 245 days out, 500 at 175 days; target 1,000. Last term: 400 at 175 days, 900 at term start.

- Still to lease 1,000 - 500 = **500**; weeks left 175 / 7 = **25**; needed **20** a week.
- Recent rate (500 - 350) / 10 weeks = **15** a week. Last year, same weeks, (900 - 400) / 25 = **20** a week.
- Baseline projection (section 23 method) 500 x 900 / 400 = **1,125**, 125 over target.
- A typed target of 400 leaves **0** to lease and is marked as the person's own. On term start day there are no weeks left, so the weekly rate has no value.

### Rent and concession

Offer at the average rent of 800 with a one-off 500 over 10 months, to 20 beds.

- Net monthly rent 800 - 500 / 10 = **750**; concession rate 500 / 8,000 = **6.25%**.
- Concession cost 20 x 500 = **10,000**; extra beds 10,000 / (8,000 - 500) = 1.33, rounded up to **2**.
- No average rent and none typed gives no value. A concession over the whole lease's rent is refused with 400.

### Funnel back-solver

25 further leases; 40 of 100 applications lease, 50 of 200 prospects apply.

- Applications 25 x 100 / 40 = 62.5, rounded up to **63**; prospects 63 x 200 / 50 = **252**.
- At a typed 50% of applications leasing: **50** applications and **200** prospects.
- A zero rate has no value.

### Quick what-if and Compare properties

The what-if is the scenario arithmetic of section 23 (`ScenarioCalculator`), unchanged. The comparison computes nothing: each column is one property's own occupancy, leasing and rent figures, with no total or average across them, and rent in another currency left blank.

### Finance and asset tools (Phase 24, T3)

Finance tools use the year to the last complete month, as the finance dashboard does; the asset tools use the twelve months to it. Starting values, **untuned**: value tool **+5%** NOI; commentary **5** accounts; covenant **1.25** (section 13d); collection shares **0%**.

- **NOI sensitivity:** revenue 1,000 less concessions 100, expense 500 of which 300 controllable, budget NOI 450. NOI 400. Revenue +10% and controllable -10%: 990 - (200 + 270) = **520**, **70** over budget.
- **Covenant headroom** (section 13d's FX-A, October and November): NOI 93,000, cash flow 89,000, debt service 60,000. Room = 89,000 - 1.25 x 60,000 = **14,000**, 15.05% of NOI. At 1.5 times the room is **-1,000**.
- **Value at a cap rate:** NOI 600,000 on a value of 10,000,000 is 6%. NOI +5% gives **10,500,000**; at a typed 5% with no change, **12,000,000**. No twelve closed months or no value estimate gives no value.
- **Variance commentary:** accounts ordered by the size of actual less budget; more revenue helps NOI, more concession or expense reduces it. Unmapped accounts are not described. No budget gives no draft.
- **Close check:** a month that is open, provisional or has no status is not closed; closed and restated are.
- **Collections what-if** (section 13 receivables: open 95,000, of which 11,000 is 31 days or more): 50% of 1-30 (14,000) and 100% of 31-60 (6,000) collects **13,000**, leaving **82,000** open and **5,000** late.

### Operations, procurement, development and marketing tools (Phase 24, T4)

Facilities, vendor and marketing tools use their dashboards' default 90 days. Starting values, **untuned**: **2** turn crews; the channel tool moves **10%** of the source channel's spend; a visit sheet lists at most **8** exceptions and 8 actions.

- **Backlog burn-down:** 70 open, 20 overdue, 130 completed in 91 days (10 a week): **7** weeks for all, **2** for the overdue. Nothing completed gives no figure until a rate is typed.
- **Turn capacity:** 5 late and 7 due in 14 days, 7 days a turn, 2 crews: **4** can finish, **8** are left; all 20 open take **70** days.
- **Budget headroom** (section 16's Alpha): 1,000,000 - 300,000 - 500,000 - 50,000 = **150,000**; a 200,000 change order leaves **-50,000**.
- **Move marketing budget** (section 14): web 100 a lease, referral 40. Moving 400 gives up 4 and adds 10: 20 leases become **26**. No more than the source spent can move.
- **Gate readiness:** the first gate that is not approved decides the sentence: not requested, waiting without evidence, waiting for another person, or rejected.

### Partnership, legal, ownership and data tools (Phase 24, T5)

Starting values, **untuned**: the deadline radar looks **60** days ahead (30 or 90 can be picked) and writes at most **25** items.

- **Deadline radar**, as of 6 December 2026 with 30 days: an item due 5 January is in, one due 6 January is out, and an incomplete item due before the as-of date is overdue. Evidence that is not complete or accepted is lacking; a project milestone keeps none.
- **Capital position:** committed 1,000, contributed 600, distributed 150. A 150 call and a 75 distribution give unfunded **250**, contributed **75%** and distributions to paid-in **30%** (from 25%). No commitment snapshot gives no figures.
- **Dataset reach:** the facilities dataset feeds **2** screens (Facilities and Procurement), from the documented lineage.

## 28. Yardsticks (Phase 25)

A figure is measured against, in this order: an approved annual target, an operating standard, the budget, last year, else "No target set". Hand-checked cases are in `YardstickTests.cs`.

| Case | Inputs | Result |
| --- | --- | --- |
| Target over two properties | 90 of 100 beds against 94%; 180 of 200 against 91% | actual 90.0%, target (94 + 182) / 300 = 92.0%: 2.0 points below, Watch |
| One property without a target | 95 of 100 against 94%; 65 of 100 with none | compared over 1 of 2: 1.0 points above, On track; no target bar |
| Ceiling standard | cancellation rate 8.1% against 5% | 3.1 points above, Behind |
| Budget | NOI 970 against 1,000 | 3.0% below, Watch |
| No value | missing | not compared |

Starting values, untuned (`YardstickParameters`):

| Constant | Value |
| --- | --- |
| On track: shortfall at most | 0.5 points, or 1% of the yardstick |
| Watch: shortfall at most (beyond is Behind) | 2 points, or 5% |
| Work order SLA | 90% |
| Ready by date | 95% |
| Vendor SLA | 90% |
| Cancellation rate ceiling | 5% |
| Delinquency ceiling | 5% |
| Partnership and legal obligation completion | 95% |

Debt service coverage uses the existing covenant constant (1.25).

## 28b. Leasing pace gap by property (Phase 27, C3)

`Metrics/PaceGapContributors.cs` splits the LEA-012 gap by property. Contribution of a property = (its net leased beds less its prior-year net at the matched day) over the matched cohort's total rentable basis, so the contributions add up exactly to the gap (a ratio of sums, never an average of ratios). Starting value, **untuned**: `PaceGapParameters.LikeForLikeTargetShift` = 15% (a property whose target beds moved more than that since last year is flagged "not like for like"); `MaxStageProperties` = 3.

| Property | Basis beds | Net now | Net last year, same day | Contribution |
|---|---|---|---|---|
| A | 200 | 80 | 90 | -10/600 = -1.7 points |
| B | 300 | 150 | 140 | +10/600 = +1.7 points |
| C | 100 | 50 | 80 | -30/600 = -5.0 points |
| Portfolio | 600 | 280 | 310 | -30/600 = **-5.0 points** (pace 46.7% against 51.7%) |

Ranked toward the gap's direction (most behind first when negative): C, A, B. A property with no snapshot at the matched day last year is left out and listed, never counted as zero. A hand-calculated fixture is `PaceGapTests.Contributions_add_up_to_the_pace_gap_as_a_ratio_of_sums`. The `variance_contributors` tool (measure `leasing_pace_gap`, `LEASING.READ`) also reads lead-to-application and application-to-lease rates over the last 90 days (matured cohorts only, LEA-004 and LEA-005) for the three properties furthest in the gap's direction, beside the scope's own rates, as observations only.

## 28c. Recommendations for the leasing pace gap (Phase 27, C5)

Not a registry measure: a read of existing results, so the fixture is the evidence it builds from (section 28b) and the playbook rules.

- **Playbooks are data** (`app.Playbook`, seed `14-playbooks.sql`): four rows for condition kind PACE_GAP. PACE-CONTRIBUTORS (REGIONAL_MANAGER, 14 days) and PACE-FUNNEL (LEASING_MANAGER, 14 days) always apply; PACE-LIKE-FOR-LIKE (ANALYST, 7 days) applies when a top-three contributor's target moved by more than `PaceGapParameters.LikeForLikeTargetShift`; PACE-MISSING-SNAPSHOTS (ANALYST, 7 days) applies when a property has no snapshot to compare. Review days are **untuned** starting values.
- **Selection** (`RecommendationRules.Select`): same condition kind, trigger ALWAYS or raised by the facts, in order, at most three. Hand check: with no raised trigger the answer is the first two; with NOT_LIKE_FOR_LIKE it is the first three.
- **Labels.** The pace and each contributor line are KNOWN. A top contributor's stage rate below the scope's own is INDICATED (a measured relationship, not a cause); at or above it is KNOWN. A playbook's hypothesis is POSSIBLE; one UNKNOWN line (the cause is not established by this data) is always present.
- **Due date** is the as-of date plus the playbook's review days. **Expected outcome is null**: no supported rule estimates an improvement, so none is written.
- **No comparison** (no property has a snapshot now and at the matched day last year): status NEEDS_DATA, no steps, and the observation says it is unknown, not zero.
- **Guards.** `RecommendationRulesTests` (selection, labels, due date, empty outcome, vague phrases); `src/gates/playbooks.test.ts` (seed rows are specific, have a known trigger, a role and a measure the client asks about, promise no result, and are in the manifest).
- **By hand.** As `demo.coo`, open the pace chart (LEA-012) and choose Suggest next steps: observation, labelled evidence, up to three steps, and Draft an action opening the New action dialog with the title, the details and the due date filled in. As `demo.facilities` (no `LEASING.READ`) the button is absent and `GET /api/v1/recommendations?metricCode=LEA-012` is a 403. `metricCode=FIN-001` is a 422.

## 28d. Similar properties and evidence tables (Phase 27 C5 follow-up)

`Metrics/PeerCohort.cs` (pure). A property's peers are the other properties **in its region and in the same rentable-bed band**, among the properties the signed-in person can see (a peer outside their scope is not in the cohort). The band is the property's rentable beds at the as-of snapshot: under 500, 500 to 799, 800 to 1,199, 1,200 or more. Starting values, **untuned**: `PeerCohortParameters.BandEdges` (500, 800, 1200) and `MinPeers` = 2 (with fewer peers that have a value no comparison is made, and the answer says so). A peer with no snapshot is left out and counted, never treated as zero. The peers' rate is leased beds over rentable beds summed across the peers, never an average of their rates; the gap is the property's rate less that, in points; the rank is 1 for the highest leased occupancy among the property and its peers, with ties sharing the better rank.

| Property | Region | Rentable | Leased | Rate |
|---|---|---|---|---|
| A | East | 600 | 540 | 90.0% |
| B | East | 650 | 585 | 90.0% |
| C | East | 700 | 560 | 80.0% |
| D | East | 900 | 855 | 95.0% (band 800 to 1,199: not a peer) |
| E | West | 620 | 620 | 100.0% (other region: not a peer) |

C's peers are A and B: (540 + 585) / (600 + 650) = 90.0%, so C is **-10.0 points** against them and ranks 3 of 3. A and B both rank 1. D and E have no peers, so no comparison. Asserted in `PeerCohortTests`. The read is `property_comparison` with `cohort: similar` and the property from the page, as the signed-in person; the tool checks the person can see the property (otherwise not found). The `PropertyOccupancy` rows now carry the region (public id and name) so the cohort needs no extra read.

**Evidence tables.** Beside an answer the tools that rank or split a measure (leased occupancy by property, what moved leased occupancy, the pace gap by property and its funnel stage rates, the NOI bridge, NOI against budget by property, similar properties) return up to three labelled tables built from the same numbers as their sentences. KNOWN is a figure the API calculated; INDICATED is a stage rate below the scope's own (a measured relationship, not a cause). The model neither writes nor edits a table. Each row's route is an in-app path built from a public id.

**Winston's wording of recommended steps.** `RecommendationWording.Problems` refuses a proposal whole when it adds, drops or repeats a step, adds a cause phrase (because, due to, driven by, and so on) or a promise (will improve, and so on) the playbook text did not have, adds a figure, has fewer than 50% of its longer words in the playbook step or title, is under 60 characters, or is longer than the playbook step by more than 25% plus 20 characters (and never over 600). The share and the growth limit are **untuned** starting values (`RecommendationWording.MinSharedWords`, `MaxGrowth`). Titles, owners, due dates, labels, evidence and hypotheses are never part of a proposal.

## 28e. Outcome verification of recommended actions (Phase 27 C6)

`Domain/OutcomeRules.cs` (pure). An action drafted from a recommendation can be watched: when it is saved the server reads the property's leasing pace gap to last year (this year's pace less last year's at the same days before term start, in percentage points, negative is behind) and stores it as the baseline in `app.ActionTarget`. The observation date is the baseline date plus the playbook's review days (14 when there is no playbook). The hourly runner then re-reads the gap **under the action creator's own scope** and records one verdict, apart from the action's status. A watch is refused when there is no readable baseline or no gap to close.

Starting values, **untuned** (`OutcomeParameters`): recovered within 0.5 points of zero, a move of 1.0 point either way is improving or worse, 14 days default window, 14 days of grace for an unreadable measure, 50 checks per run.

| Baseline | Now | Verdict |
|---|---|---|
| -4.0 | -0.4 | RECOVERED (within 0.5 of last year) |
| -4.0 | +1.2 | RECOVERED (ahead) |
| -4.0 | -3.0 | IMPROVING (narrowed by exactly 1.0) |
| -4.0 | -3.1 | NO_CHANGE (narrowed by 0.9) |
| -4.0 | -5.0 | WORSE (widened by exactly 1.0) |
| -4.0 | not readable | waits; UNKNOWN once 14 days past the date, never NO_CHANGE |

Asserted in `OutcomeRulesTests`. Feedback is one of six codes (HELPFUL, ALREADY_KNEW, NOT_RELEVANT, WRONG_STEP, TOO_VAGUE, OTHER), once, and only after a verdict; no free text is stored. The verdict text says what moved and never why. Run check: save an action from "Suggest next steps" on the pace chart with the watch ticked, set the demonstration date past the observation date (the time machine, `PUT /demo/date`) and wait for the hourly runner (or restart the API; it runs 30 seconds after start-up); the action's Outcome check card then shows the verdict.

## 28f. Chart-to-action loop counts (Phase 27 C7)

`Domain/ChartLoopRules.cs` (pure), `ops.ChartLoopCount` (one row per day, event and reason code; counts only), `GET /ops/chart-loop?days=` (`ADMIN.DATA`, default 30). Events: RECOMMENDATION_SHOWN (a `GET /recommendations` that returned steps; every request counts, so a refetch counts again), WATCH_STARTED, VERDICT (reason = the verdict) and FEEDBACK (reason = the feedback code). A count that fails is logged and dropped, never an error for the person. Ratios are ratios of sums and have no value when the denominator is 0.

| Counts | Result |
|---|---|
| shown 20, watched 5 | watches per recommendation 25% (two counts, not the same people) |
| verdicts RECOVERED 2, WORSE 1, NO_CHANGE 1, UNKNOWN 4 | recovery rate 2 of 4 = 50% (UNKNOWN left out) |
| feedback HELPFUL 1, TOO_VAGUE 3 | rated helpful 25% |
| nothing recovered | average days to recovery has no value |

Average days to recovery is read from `app.ActionTarget` (baseline date to verdict date of RECOVERED verdicts in the window). Not measured, and listed on the panel with the reason: insight engagement, steps edited or dismissed, time to acknowledge, recurrence and false positives (no finding link), unsupported-cause rate (the fixed evaluation set), data trust incidents. Asserted in `ChartLoopRulesTests`. Run check: watch and finish an action as in 28e, then open Data health, Demonstration and usage.

## 28g. Stage conversion by property and the LEAS-008 and LEAS-009 monitors (Phase 27 C8a)

`StageConversionCalculator` (pure) splits a funnel stage's conversion by property against the scope's own rate; the rate is a ratio of sums over the counted properties. A property with fewer than 30 cases past the stage's window is excluded and listed (unknown, never zero). Shortfall in cases is `eligible x scope rate - converted`; the shortfalls over all counted properties add to zero.

| Case | Inputs (application to lease, eligible / leased) | Result |
|---|---|---|
| Scope rate | A 100 / 40, B 50 / 30, C 50 / 20 | 90 / 200 = 45.0% |
| Shortfalls | same | A 5, C 2.5 short; B 7.5 ahead; sum 0 |
| Small sample | A 100 / 40, B 29 / 0 | B excluded, scope 40.0% |
| Lead stage | A 100 prospects / 30 applied, B 100 / 50 | scope 40.0%, A short by 10 |

LEAS-008 (lead to application) and LEAS-009 (application to lease) raise one finding per property and stage when its rate is at least 10 (MODERATE), 20 (HIGH) or 30 (CRITICAL) points below the scope's rate; a rung is reached at its value. With peers A and B at 50 of 100, property C leasing 48 gives no finding (1.3 below), 25 gives MODERATE (16.7 below), 10 gives HIGH (26.7) and 0 gives CRITICAL (33.3). One property alone has no peers and gives no finding. **Starting values, untuned** (`StageConversionDefaults`, the rule versions' parameters): the 30-case floor, the 10/20/30 point rungs, two clear readings to recover, the 90-day cohort. The comparison is with peers, not with an approved range, and says so. Asserted in `StageConversionTests`. Run check: reset the database (seed 13 and 14 are new), open the leasing dashboard, and see the two bar charts with the scope's rate as the target line; "Suggest next steps" under a chart gives the three steps for its stage with no Re-measure box on the drafted action.

## 28h. Late and at-risk turns by property and stage, and the OPS-003 monitor (Phase 27 C8b)

`TurnReadinessCalculator` (pure) splits the turns that are late or at risk by property against the scope's own share. A turn is late when move-in has passed and it is not ready, and at risk when its remaining stages, at two days each, need more days than are left (`TurnRisk`); ready turns stay in the total. The share is a ratio of sums over the counted properties. A property with fewer than 10 turns is excluded and listed (unknown, never zero). Excess is `not on track - turns x scope share`; the excesses over all counted properties add to zero. The turn board is a separate record from the dashboards' readiness rate (OCC-010), which the chart carries only so the measure page, Winston and the findings attach to it.

| Case | Inputs (turns / late or at risk) | Result |
|---|---|---|
| Scope share | A 10 / 5, B 10 / 1, C 20 / 4 | 10 / 40 = 25.0% |
| Excess | same | A 2.5 more; B 1.5 and C 1 fewer; sum 0 |
| Worst stage | A: 3 late in paint, 2 at risk at inspect | Paint, 3 |
| Small sample | the above and D 9 / 8 | D excluded, scope still 25.0% |

OPS-003 raises one finding per property when its share is at least 15 (MODERATE), 25 (HIGH) or 40 (CRITICAL) points above the scope's; a rung is reached at its value. In the case above A is 25.0 points above (50.0% against 25.0%) and is HIGH; B and C give none. One counted property alone has no peers and gives no finding. **Starting values, untuned** (`TurnReadinessDefaults`, the rule version's parameters): the 10-turn floor, the 15/25/40 point rungs and two clear readings to recover. The comparison is with peers, not with an approved range, and says so. Evidence names the stage holding most of the property's late turns and counts; no unit or person is carried. The turn board is app data and not a captured source, so OPS-003 scans on a schedule and has no dependency row. Asserted in `TurnReadinessTests`. Run check: reset the database (seed 13 and 14 changed), open Unit turns, and see the heat map of late and at-risk turns by stage; "Suggest next steps" under it gives the steps for turn readiness with no Re-measure box on the drafted action.

## 28i. Open work orders by age and property, and the OPS-005 monitor (Phase 27 C8c)

`BacklogAgeCalculator` (pure) splits the open work orders aged over 30 days (the oldest age band of MNT-002's backlog) by property against the scope's own share. Every open work order stays in the total, on hold or not. The share is a ratio of sums over the counted properties. A property with open work orders but fewer than 20 is excluded and listed (unknown, never zero); one with none is neither counted nor listed. Excess is `aged - open x scope share`; the excesses over all counted properties add to zero. Age is in whole days: the data holds the day a work order opened, not the time. The heat map (`backlog-age-heat`) draws the four age bands per property from the same buckets as the age table, and carries MNT-002.

| Case | Inputs (open / over 30 days) | Result |
|---|---|---|
| Scope share | A 40 / 20, B 30 / 3, C 30 / 7 | 30 / 100 = 30.0% |
| Excess | same | A 8 more; B 6 and C 2 fewer; sum 0 |
| Worst priority | A: critical 5 / 2, high 15 / 10, medium 20 / 8 | High, 10 |
| Small sample | the above and D 19 / 15 | D excluded, scope still 30.0% |

OPS-005 raises one finding per property when its share is at least 10 (MODERATE), 20 (HIGH) or 30 (CRITICAL) points above the scope's; a rung is reached at its value. In the case above A is 20.0 points above (50.0% against 30.0%) and is HIGH; B and C give none. One counted property alone has no peers and gives no finding. **Starting values, untuned** (`BacklogAgeDefaults`, the rule version's parameters): the 20-work-order floor, the 10/20/30 point rungs and two clear readings to recover. The comparison is with peers, not with an approved range, and says so. Evidence names the priority holding most of the property's aged work orders and counts; no work order, unit or person is carried. Work orders are a captured source, so OPS-005 depends on their status and completion changes and also scans on a schedule, because age moves with the date. Asserted in `BacklogAgeTests`. Run check: reset the database (seed 13 and 14 changed), open Facilities, and see the heat map of open work orders by age and property; "Suggest next steps" under it gives the steps for the maintenance backlog with no Re-measure box on the drafted action.

## 28j. NOI against budget by property, and the FIN-003 monitor (Phase 27 C8d)

`NoiVarianceCalculator` (pure) splits a month's NOI shortfall against the approved budget by property, and names the bridge's category steps that lowered NOI (the steps come from `FinanceCalculator.Bridge`, section 13). The scope variance is a ratio of sums over the counted properties, each measured against its own budget; a property whose budget NOI is under 50,000 (untuned, `NoiVarianceDefaults.MinimumBudgetNoi`) is left out and listed, never counted as zero.

| Case | Inputs (actual NOI / budget NOI) | Result |
|---|---|---|
| Scope | A 150,000 / 200,000, B 90,000 / 100,000, C 120,000 / 100,000 | budget 400,000, actual 360,000, variance -40,000 |
| Shortfalls | same | A 50,000 (25.0% of its budget), B 10,000 (10.0%); total 60,000; gains 20,000; unexplained 0 |
| Shares | same | A 50,000 / 60,000 = 83.3%, B 16.7%; they add to 100% |
| Small budget | the above and D 10,000 / 40,000 | D excluded and listed; scope unchanged |
| Drivers | steps rent -20,000, utilities -30,000, other income +5,000 | utilities, then rent |

FIN-003 raises one finding per property for the last complete month when budget NOI less actual NOI over budget NOI is at least 5% (MODERATE), 10% (HIGH) or 20% (CRITICAL), the shortfall is at least 25,000 and the budget NOI at least 50,000 (all untuned); a rung is reached at its value. Budget revenue 500,000, expense 100,000, actual revenue 480,000, expense 120,000 gives NOI 360,000 against 400,000: 40,000 short, 10.0%, HIGH, with revenue and expenses each -20,000 on the evidence. 24,000 short (6.0%) is under the materiality amount and gives no finding; a property ahead of budget, with a budget NOI under 50,000 or with lines in more than one currency is not read. A month that is not closed is said on the evidence. The finding says where the difference sits, not why. Findings show under the NOI variance bridge on Finance through `mycroft.ChartFindingLink` (FIN-007 to FIN-003). The metric is `NOI_BUDGET_VARIANCE_PCT` on FINANCIAL_ACTUALS and BUDGET_FORECAST, so the trust gate applies.

## 29. Pricing position (expansion batch 1, R2)

Rules over synthetic data; they describe where a rate sits and recommend no price. Not governed metrics, so they have no metric code. Hand-checked cases are in `ExpansionRuleTests.cs`.

| Case | Inputs | Result |
| --- | --- | --- |
| Premium | rate 1,100 against a surveyed average of 1,000 | 10.0% above |
| Above and slow | premium 10%, plan 20% signed, property 30% | ABOVE_AND_SLOW |
| Below and fast | premium -8%, plan 40% signed, property 30% | BELOW_AND_FAST |
| Edge of the band | premium exactly 5% | IN_LINE |
| No survey | no average | no premium, UNKNOWN |
| Change limit | 1,000 to 1,150 allowed; 1,000 to 1,151 not | |

Starting values, untuned (`PricingParameters`): market band 5%, largest single change 15%.

### Sell-out projection

This cycle's signed beds are divided by last cycle's at the same number of days before term start. Last cycle's later signings, scaled by that ratio, give the date the plan reaches 95% of its beds. Only leases signed on or before the as-of date count.

100 beds, 200 days before start; last cycle signed 5 beds at 250 days, 5 at 220, 20 at 150, 20 at 100 and 10 at 30.

| Signed now | Result |
| --- | --- |
| 20 (ratio 2.0) | sold out 100 days before start; fill 100% |
| 8 (ratio 0.8) | not sold out; about 48.0% by move-in |
| any, with under 5 beds at the same point last cycle | no projection |

Starting values, untuned (`SellOutParameters`): sold out at 95%, at least 5 comparable beds.

## 30. Resident collections (expansion batch 1, R2)

As of 2026-12-01. Account 1: rent 1,000 due 1 October (400 paid 3 October) and rent 1,000 due 1 December (unpaid). Account 2: rent 1,000 due 1 November, paid in full 20 November.

| Measure | Result |
| --- | --- |
| Account 1 position | open 1,600; past due 600 (the charge due today is not past due); oldest 61 days, bucket 61 to 90 |
| Roll over 30 days | account 1 from 31 to 60 into 61 to 90; account 2 current to current |
| Curve, 1 October | day 5 40.0%, day 30 40.0%, to date 40.0% |
| Curve, 1 November | day 5 0.0%, day 30 100.0%, to date 100.0% |
| Curve, 1 December | day 5 and day 30 have no value (window not finished); to date 0.0% |
| Broken promise | date passed and something still past due |

Starting value, untuned: the roll comparison looks 30 days back (`RollDays`). A write-off lowers a balance on every date, including earlier ones: the record has no effective date. These balances are separate from the finance receivables snapshot and do not reconcile to it line by line.

## 31. Turns and equipment (expansion batch 1, R3)

As of 2026-12-01.

| Case | Result |
| --- | --- |
| In paint (4 stages left, 8 days needed), move-in 9 December | ON_TRACK |
| Same, move-in 8 December | AT_RISK |
| Move-in 30 November, not ready | LATE |
| Ready curve: move-ins 4 and 7 December, one unit ready 28 November | due 0, 0, 1, 2 and ready 1, 1, none, none on 28 November, 1, 4 and 7 December |
| Equipment | watched at condition 2 or worse, or at its expected life |
| Replacement year | install year plus life, never earlier than this year |

Starting values, untuned (`TurnParameters`): 2 days a stage, watch condition 2, preventive horizon 60 days, replacement plan 5 years.

## 32. Following an action through (expansion batch 2)

Not a KPI: four plain readings kept beside an action, so its result can be looked at afterwards. The measure is chosen once, its value that day is the start, and the 30 and 90 day values are read on those days (nothing before the day arrives). Measures: leased occupancy, physical occupancy, resident balances past due, open work orders. The screen says this is the change seen after the action, not proof the action caused it.

- Start 1 December, as of 30 December: the 30 day check is not due. As of 31 December it is read for 31 December.

## 33. Procurement and utilities (expansion batch 3, R4)

Starting values, untuned (`SupplyParameters`): renewal window 120 days, purchase approval limit 50,000, utility band 15% over 3 months.

| Case | Input | Expected |
|---|---|---|
| Change on a year earlier | 120 against 100 | 0.2 (20%) |
| Nothing to compare | 1 against 0 | unavailable |
| Edge of the band | change 0.15 | inside (the band is strictly more than 15%) |
| Outside, either way | change -0.1501 | outside |

Committed spend is orders in the year with no invoice received by the as-of date. A building is compared only when both three-month windows are complete.

## 34. Market, campaigns and residents (expansion batch 3, R5)

Starting values, untuned (`GrowthParameters`): near campus 1.5 km, no-tour spend 2,000, score drop 5 points, last 3 months against the 6 before.

| Case | Input | Expected |
|---|---|---|
| Ratio of sums | 100 over 3 | 33.33 |
| Score fell | 70 now, 75 before | yes |
| Not enough | 71 now, 75 before | no |
| No current score | none, 75 | no |

## 35. Capital, debt, budget and close (expansion batch 3, R6)

Starting values, untuned (`PlanParameters`): maturity window 18 months, thin headroom 0.15, contingency ahead of progress 20 points, material variance 5% and 5,000.

| Case | Input | Expected |
|---|---|---|
| Debt service cover | 1,300,000 over 1,000,000 | 1.30 |
| Payback | 410,000 over 38,000 a year | 10.8 years |
| Material variance | 105,000 against 100,000 | yes |
| Under the amount | 104,999 against 100,000 | no |
| Under the percent | 1,005,000 against 1,000,000 | no |
| Proposed NOI, occupancy unchanged | revenue 1,000,000, expense 600,000, 900 of 1,000 occupied, rent +3%, target 90%, expense 0% | 430,000 |
| Proposed NOI, occupancy up | same, rent +3%, target 94.5%, expense +10% | 421,500 |
| Covenant rule | income 1,300,000, service 1,000,000, minimum 1.25 | headroom 0.05, breaches 0.15 |

## 36. Staffing and risk (expansion batch 3, R7)

Starting values, untuned (`WorkforceRiskParameters`): overtime over the last 4 weeks, high above 8% of scheduled hours, policy window 90 days, serious incidents 90 days, high risk score 12.

| Case | Input | Expected |
|---|---|---|
| Overtime share | 8 over 100 hours | 0.08 |
| No scheduled hours | 8 over 0 | unavailable |
| Risk score | likelihood 5, impact 4 | 20 |

## 37. Tours completed, spend plus commitments, new exception rules and automatic escalation

**LEA-003.** A property with, in the period, 12 `TOUR_BOOKED` and 7 `TOUR_COMPLETED` events: tours completed = **7**.

**EXP-002.** This year to the as-of date: invoices 90,000; purchase orders 25,000 (invoiced, so inside the 90,000) and 10,000 (no invoice yet). Exposure = 90,000 + 10,000 = **100,000**. With no property in scope the measure is unavailable, not 0.

**Untuned starting values.** `ExceptionRuleParameters.EarlySellOutDays` = 120 (a floor plan projected to sell out this many days before the term starts is "sold early"). `CollaborationRules.AutoEscalateDays` = 14 (an unfinished action this far past due is escalated once, to the property's regional manager and the COO). The thresholds of the 17 rule kinds added in the completion run are seeded in `db/seed/08-workforce-risk.sql` and are all untuned.

## 38. Follows, wins and the report builder

**Untuned starting values** (`TeamworkRules`): an occupancy ratio moves materially at **1 point**; a count at **10%** of its last value and at least 1; "since your last visit" reaches back at most **90 days**; wins look at actions completed in **60 days**. `StudioService`: at most **2000** register rows; the dates calendar looks **365 days** ahead.

**Material change.** Occupancy 0.900 then 0.909 is not material; 0.900 then 0.910 is. Open work orders 40 then 43 is not (under 4); 40 then 44 is.

**Report builder roll-up.** Two properties with occupied/rentable 90/100 and 150/200 group to 240/300 = **0.80**, not the average 0.825. No figure at all is blank, not 0.

## 39. Tools over the expansion data

Untuned starting values (`ExpansionToolParameters`): 3 instalments, the first 14 days after the as-of date; 4 units turned a day; a 10% utility reduction; an hourly rate of 28 and a hire at 55,000 a year (neither is in the data); overtime at 1.5 times; a 40-hour week. Amounts from review records are in USD, the demonstration's one currency.

- **Payment plan.** 1,000.00 in 3: 333.33, 333.33, 333.34. From 1 December 2026 the dates are 15 December, 15 January and 15 February 2027.
- **Move-in readiness.** 3 units due in 1 day and 2 more in 5 days, at 2 a day: by day 1, 3 due and 2 possible, so 1 misses; by day 5, 5 due and 10 possible. Missed = 1.
- **Refinance.** Balance 10,000,000 at 5%, income 1,000,000, debt service 700,000, minimum 1.25. At 6%: extra 100,000, cover 1,000,000 / 800,000 = 1.25. The rate at the minimum is 5 + (800,000 - 700,000) / 10,000,000 x 100 = 6%.
- **Overtime or hire.** 20 hours a week at 30: 20 x 52 x 30 x 1.5 = 46,800 a year; 20 / 40 = 0.5 of a person.
- **Rate change.** Yearly effect = (proposed - listed next year) x beds x 12, assuming every bed lets.
- **Repair or replace.** Years = replacement cost / (24 months of repairs / 2).
- **Beds per student.** (market beds + new beds) x 100 / (enrolment x (1 + change)).

The first four are in `ExpansionToolTests`.

## 41. Trend window on the leasing, regional, property, executive and operations dashboards

Starting values, untuned (`DashboardParameters.TrendMonths`, `TrendMonthChoices`): 12 months by default; 12 or 24 may be chosen (`trendMonths`; anything else is a 400). The window is the `N` months ending on the as-of date, so it starts `N - 1` months back: for an as-of date of 2026-12-06, 12 months starts 2026-01-06 and 24 months starts 2025-01-06 (`AddMonths(1 - N)`). The default is the window the dashboards always used. A month with no snapshot is a gap, never 0. Only the trend changes: KPI cards, targets and funnels do not read it. Test: `The_trend_window_is_twelve_or_twenty_four_months_and_nothing_else`.

## 40. Repairs window on the maintenance page

Starting values, untuned (`TurnParameters.RepairMonths`, `RepairMonthChoices`): 24 months by default; a person may choose 12, 24 or 36. Anything else is a 400 and is refused before any data is read.

- **Window.** Repairs are summed from the as-of date minus N calendar months (`AddMonths(-N)`): `FactEquipmentRepair.RepairDate >= from`. With repairs of 100 on 2026-11-01, 200 on 2025-06-15 and 400 on 2024-03-15 and an as-of date of 2026-12-06: 12 months (from 2025-12-06) gives 100; 24 months (from 2024-12-06) gives 300; 36 months (from 2023-12-06) gives 700.
- **Same figure everywhere else.** The page's repair-versus-age chart, the repair-or-replace tool and Winston read the same `RepairCost`; tools keep the default 24 months and say so.
- **Writes keep the window.** Triage and mark-done take the same `repairMonths` so the refreshed page does not snap back.
- Tests: `RepairWindowTests`. The summing itself is SQL (`TurnStore.MaintenanceAsync`), unchanged apart from the date.

## 40. Table totals

A table total is the server's sum of a column it marks `SUM` (a count or one currency amount), over every row of the table. Example, Backlog and SLA by priority with open 3, 5, 2 and 0 and past target 1, 2, 0 and 0: totals open 10, past target 3; the within-target rate column has no total. If one row has no value for a column, that column's total is blank (not available), never the sum of the others. A table with more rows than it carries has no totals row. Tests: `TableTotalsTests`.

## 42. Resident touchpoints: acknowledgement rate and answer time (definitions, Campus Living CL4)

Definitions only: CL7 reads them on the Insights side, and no code computes them yet. Starting values, untuned.

- **Acknowledgement rate** = acknowledged ÷ acknowledgements issued, a ratio of sums over `app.ResidentTouchpoint` where `KindCode = ACKNOWLEDGEMENT`. A disputed, expired, withdrawn or still-open item counts in the denominator and never in the numerator; a rate with no acknowledgements issued is UNAVAILABLE, never 0.
- **Answer time** = the sum of days from the DELIVERED event to the first resident event (SEEN does not count) ÷ the number of items the resident answered. An item with no answer is not in either sum.
- **Hand calculation on the seed (`db/seed/10-touchpoints.sql`).** Acknowledgements issued: Jordan's inspection report (opened, not confirmed), Mateo's fire-alarm test (new), Mateo's freeze checklist (ACKNOWLEDGED), Mateo's earlier fire-alarm test (EXPIRED), Sam's kitchen charge (new) and Sam's carpet charge (DISPUTED): 6 issued, 1 acknowledged, so the rate is 1 ÷ 6 = 16.7 percent.
- The lifecycle, the five acknowledgement rules, the catalogue and the notification discipline are tested in `TouchpointTests.cs`; the seed and the catalogue are kept in step by `src/gates/touchpoints.test.ts`.

## 43. Resident communications page (Campus Living CL7)

Reads the section 42 definitions on the Insights side (`Metrics/ResidentCommsCalculator.cs`, pure). Every ratio is a ratio of sums over the properties in the caller's scope, and a ratio without a denominator has no value (never 0). Starting values are untuned: `ResidentCommsParameters` (`BroadcastApprovalThreshold` 3, `UrgentUnansweredDays` 2, `LowPulseRating` 2, `LowPulseWindowDays` 30, `OldestOpenLimit` 10, `RecentSendLimit` 10, `MaxNoticeDaysAhead` 60).

- **Hand calculation on the seed (`db/seed/10-touchpoints.sql`, six demonstration residents, 33 touchpoints).** Issued 33; open (created, delivered, seen or disputed) 23; past due 0 (every due date is still ahead); disputed 1 (Sam's deposit-charge acknowledgement); acknowledgements issued 6, acknowledged 1, so the acknowledgement rate is 1 / 6 = 16.7%. By phase, issued / open: pre-arrival 5 / 3, move-in 5 / 4, daily 8 / 5, community 6 / 4, renewal 3 / 2, move-out 6 / 5.
- **Rules seeded** (`db/seed/11-resident-comms.sql`): requests overdue, disputes, low pulses, urgent unanswered, each with a threshold of 0 (so the one seeded dispute raises an exception on the next run; the other three raise none on the seed).
- **Send audience.** A property send of a notice to the six residents reaches those whose lease phase the template applies to (for example an event notice reaches 4); more than 3 needs a second person, and the audience is worked out again, under the approver's scope, when it is approved.
- Tests: `ResidentCommsTests` (rules and calculator), `ResidentCommsApiTests` (permissions, send, approve, reject, withdraw, scope). There is no SQL fixture file for this section: the counts above are checked by running the page against the seed.

## 44. Readiness progress and move-in (Campus Living CL8)

**Readiness progress** = required items done ÷ required items, as whole percent rounded half away from zero (`ReadinessRules.Progress`, pure). An item is done when SUBMITTED (resident) or VERIFIED (staff); STARTED (a hand-off still open) is not done; an optional item never counts. No value (never 0) when nothing is required. There are seven required items: three tasks, lease signature, first payment, renter insurance, guarantor.

- **Hand calculation on the seed (`db/seed/12-move-in.sql`).** Maya: confirm-details and lease-signature done, payment-setup STARTED → 2 ÷ 7 = 28.57 → **29%**, not ready. Jordan, Priya, Mateo, Chloe, Sam: 7 ÷ 7 = **100%**, ready. With one more task done Maya has 3 ÷ 7 = 42.86 → **43%**; with 1 done, 1 ÷ 7 = 14.29 → **14%**.
- **Slot room** = capacity − residents booked, never below 0; a slot is full when booked ≥ capacity and it is not the caller's. Seed: 28 slots (7 days × 4 hours), capacities 4, 4, 3, 3, so 98 places over the seven days, none booked.
- **Loading-zone window**: starts at the slot start and is held 30 minutes; a slot is shown as 60 minutes. Starting values in `MoveInParameters` (untuned): 30 minutes loading, notes up to 200 characters, reference codes 4 to 24 characters.
- **Inspection** is complete when all eight areas have an answer; submitting records INSPECTION_SUBMITTED. Seed: Jordan has answered 5 of 8 (2 defects) and cannot submit; four residents have submitted a clean inspection.
- Tests: `MoveInTests` (rules, hand figures above), `MoveInApiTests` (permissions, every path, no internal key), `src/gates/livingMoveIn.test.ts`, `src/features/living/domain/moveIn.test.ts`. No SQL fixture file: the figures above are checked against the seed by `02-verify.sql`.

## 44d. Community life (Campus Living CL10b)

Starting values are in `CommunityLifeParameters` (untuned): at most 6 upcoming RSVPs and 4 dietary needs; 3 open board posts, a title of 3 to 60 and text of 5 to 200 characters; 2 reports hold a post; 5 clubs; announcements older than 30 days (unless pinned) are "earlier"; events from 7 days back to 60 ahead; a bill of at most 2,000, dated within the last 60 days. No registry measure.

- **Places left** = capacity − (neighbours already going + residents who took a place); no capacity means no limit. Status: PAST before today, GOING when you hold a place, FULL at 0 places left, else OPEN. Hand check (`FakeCommunityLifeStore`): capacity 20 with 5 going → **15** left; capacity 2 with 2 going → FULL; an event 2 days ago → PAST.
- **Dietary needs** are stored on the RSVP as codes for the host and returned only to the person who gave them (`myDiet`). Events carry the tags the host offers.
- **Board**: a new post is PENDING (visible only to its author) until the property team approves it (not built; the demonstration control stands in), then PUBLISHED. Two distinct reports of a PUBLISHED post make it HELD (out of view for everyone but its author). Only the author closes a PUBLISHED post (RESOLVED). Text must be plain: no `@`, no `http` or `www.`, and no run of 7 or more digits (spaces, dashes and brackets do not break a run). The author is never named.
- **Packing list**: 12 fixed items; one claim per item per household; only the claimer releases it. An unshared roommate shows as "Roommate N".
- **Bill split** (all in cents): one bill's equal shares = floor(total / members) each, and the remainder cents go one each to the members starting at position (bill index mod members), so the shares always add to the total and differ by at most 1 cent. Net per person = paid − shares; nets sum to 0. Settling pays the largest debt to the largest credit repeatedly (ties to the earlier member). Hand calculation (seed household): Ines paid 60.00 for three people → shares 20.00 each; Ines +40.00, you −20.00, Roommate 3 −20.00; the plan is "You pay Ines 20.00" and "Roommate 3 pays Ines 20.00". A bill of 10.00 for three splits 3.34 / 3.33 / 3.33, and the next bill's extra cent moves to the second member.
- Seed (`db/seed/36-living-community-life.sql`): per property with a demonstration resident, 6 events, 5 announcements, 5 board posts and 5 clubs; 4 packing claims and 4 bills across the two households. `02-verify.sql` checks clubs = 5 per such property and 4 claims; with seed 125 it expects 73 dated-by-offset events in all and 34 bills (the dated events of seed 126 are left out).
- Tests: `CommunityLifeRulesTests`, `CommunityLifeApiTests`, `src/features/living/domain/communityLife.test.ts`, `src/gates/livingMoveIn.test.ts` and `livingAbout.test.ts` (live pages), `aboutArchitecture.test.ts` (tables, API area count).

## 44e. Renewal (Campus Living CL11)

No registry measure and no ratio. The offer's uplifts are seed values, untuned: from the lease's monthly rent, staying costs 2% more if answered within 14 days of the offer and 4.5% more afterwards, another home 3% more, a larger room 14% more; the offer is open 45 days; the term is 12 months. Each is rounded to a whole amount.

- **Rent of an answer:** STAY = early rent up to and including offered + early days, else standard; TRANSFER and UPGRADE = their own figure; LEAVE = none. Worked by the server on the day of the answer; changing the answer uses that day's rate.
- **Status:** CLOSED after offered + open days, else DECIDED once answered, else OPEN. NONE without an offer.
- **Hand check** (rent 800.00, offered 1 December 2026): early 816.00 through 15 December, standard 836.00 from 16 December, transfer 824.00, upgrade 912.00, closes after 15 January 2027.
- **Phase:** answering dates RENEWAL_DECIDED the day after the offer closes, so the resident keeps the renewal pages, and can change the answer, until then.
- **Intentions** (Insights): counts of answers and leaving reasons for the properties in scope, as they stand today; no resident, home or property is returned.
- Seed (`db/seed/37-living-renewal.sql`): six offers, Sam's answer (LEAVE, graduating), Chloe's household of four with two roommates who have answered.
- Tests: `LivingRenewalRulesTests`, `LivingRenewalApiTests`, `src/features/living/domain/renewal.test.ts`.

## 44c. The household pages (Campus Living CL10a)

Starting values are in `CommunityParameters` (untuned): intro 120 characters, 4 interests. No registry measure and no ratio.

- **Who is shown**: only roommates with Shared = 1, by first name, intro and interest codes; others are counted (`notShared`) and called "Roommate N" by their place in the household. Hand check (`FakeCommunityStore`): Priya (you), Ines shared, Tess not shared → one roommate shown, `notShared` = 1, no trace of Tess's intro.
- **Agreement status**: NONE with no version; IN_FORCE when confirmed members = members; otherwise WAITING. A new version starts with only its proposer confirmed (1 of 3 → WAITING); after the other two confirm, 3 of 3 → IN_FORCE; a change makes version 2 and WAITING again.
- **Week** starts on the Monday on or before the date (Tuesday 15 December 2026 → Monday 14 December).
- **Chore rota**: member index for chore c in week W = (c + DayNumber(Monday of W) / 7) mod members. With 3 members, each chore visits each member once in 3 weeks and moves one place each week; with 1 member every chore is theirs.
- Seed (`db/seed/35-living-community.sql`): two households of three (6 members), one agreement version waiting for Mateo. `02-verify.sql` checks 2 households and 6 members.
- Tests: `CommunityRulesTests`, `CommunityApiTests`, `src/features/living/domain/community.test.ts`, `src/gates/livingMoveIn.test.ts` (live pages).

## 44b. The daily routine (Campus Living CL9)

LVP2 adds, all untuned (`DailyParameters`): a resident note is 3 to 300 characters with at most 10 per request, a "still not fixed" reason 10 to 200 characters, and at most 3 waitlist places at once.


All limits are untuned starting values in `DailyParameters`. Nothing here is a registry measure and no ratio is computed.

- **Balance** (`BalanceRules`, `DailyService.BalanceAsync`): a line's open amount = amount − paid − written off, never below 0. Status: PAID when open is 0; OVERDUE when open and due before today; DUE when open and due today; UPCOMING when open and due later. **Overdue** = open amounts of OVERDUE lines; **due now** = overdue + open amounts of DUE lines; **upcoming** = open amounts of UPCOMING lines (the read covers 180 days back and 30 days ahead). Hand calculation (`FakeDailyStore`): rent 1,000 due 10 days ago, unpaid → overdue 1,000; utility 80 paid in full → PAID; rent 1,000 due in 17 days → upcoming 1,000; fee 25 due today with 5 paid → open 20. Due now = 1,000 + 20 = **1,020**, overdue **1,000**, upcoming **1,000**.
- **Estimated repair window** = request date + the category's typical days, for 2 days (plumbing 2 → 16 to 18 December for a request on 14 December). It is a guide, never a promise.
- **Rating**: 1 to 5, once, only when the request is DONE. A rating of 2 or less records a private follow-up; it never changes any public review invitation (plan D6).
- **Guest pass**: today up to 14 days ahead, 1 or 2 nights, at most 3 active. Active until the last night has passed (visit + nights − 1 ≥ today). A cancelled pass frees its place.
- **Parcel**: "collect soon" at 7 or more days waiting; a collected parcel never is.
- **Amenity slots**: from opening, one slot at a time, while a whole slot fits before closing (480 to 660 with 60-minute slots gives 480, 540, 600). Room = capacity − booked; one booking of an amenity per resident per day; 3 upcoming bookings at most; 7 days ahead. A booking not checked in is shown as released 15 minutes after its start.
- Seed (`db/seed/34-living-daily.sql`): four requests, four parcels (two waiting for Priya, one past the hold), two guest passes, four amenities and five bookings. `02-verify.sql` checks 62 requests (with seed 125) and 4 amenities.
- Tests: `DailyRulesTests`, `DailyApiTests`, `src/features/living/domain/daily.test.ts`, `src/gates/livingMoveIn.test.ts` (live pages).

## 44f. Move-out (Campus Living CL12)

Starting values, untuned (`MoveOutParameters`): inspection and key return on the last 7 days of the lease (never today or earlier), 3 residents per property, kind and time.

- **Deposit:** held less agreed less on hold. Agreed is the acknowledged lines; on hold is every line not agreed or withdrawn. Sam's seed: 600 held, lines 85 (open) and 60 (disputed): agreed 0, on hold 145, to be returned 455. If Sam confirms the kitchen line: agreed 85, on hold 60, returned 455.
- **Self-audit:** Sam has 6 of 10 done (walls, windows, lights, appliances, furniture, trash); what is left is kitchen 85, bathroom 60, floors 60 and belongings 50 = 255 estimated.
- Tests: `MoveOutRulesTests`, `MoveOutApiTests`, `src/features/living/domain/moveOut.test.ts`.

## 45. Mycroft simulated capture (Mycroft M1)

Not a metric: the checks that the simulated change capture behaves like the parts of SQL Server change data capture the capture engine depends on. `db/fixtures/mycroft-capture-fixture.sql` makes two throwaway tables (A with `Code`, `Amount` and an uncaptured `Note`; B with `Code`, `Amount`), enables capture on them through `cdcsim.usp_EnableTable` (the procedure the nine real sources use), applies the writes below with real commits, and removes everything. The expected values are worked by hand.

- **Order and operations.** Insert A1 and A2 in one statement, update A1's Amount, update A1's Note (not captured), update A1's Code, delete A2: the change rows in LSN order are 2, 2, 3, 4, 3, 4, 1 (seven; the Note-only update leaves no row because no captured column changed). With the row filter option `all` the before rows (3) are left out: 2, 2, 4, 4, 1.
- **Update mask.** Amount is captured column 2 and Code column 1, so the after rows carry masks 2 and 1 (bit n = ordinal n). Before and after Amount are 10.00 and 11.00.
- **Visibility.** The agent has not run: nothing readable. An open transaction's row is above the watermark even after the agent runs (the watermark stops at MIN_ACTIVE_ROWVERSION() minus 1), and is readable after commit and the next agent run. A transaction that writes A (T1) and B (T2) shows neither row while open and both after the commit.
- **Pause.** While paused, the maximum LSN does not move after another write; the backlog (pending changes, at least 1) and its age (at least 1 second after a one-second wait) are measurable; after resuming, the maximum moves and the paused write (B, P1) is the only new row.
- **Retention.** Cleanup with a zero-minute window on A's instance removes all nine rows A captured (2 inserts, 4 update rows, 1 delete, OPEN, T1), leaves B's rows, and moves A's minimum valid LSN above both its earlier value and the LSN taken before the writes (a checkpoint there is a gap).
- **Refusals.** A column that can hold free text (Note, NVARCHAR(400)) and a table in the `mycroft` schema are refused (errors 52006 and 52002).
- **Registry.** Every active source in `mycroft.Source` has a capture instance, a trigger and a checkpoint, with exactly its registered columns in the registered order, and no captured column is MAX or wider than 100 characters. `db/02-verify.sql` checks the same counts (9 sources, 44 columns, 28 monitors, 6 first versions, 10 metrics, 4 permissions) and that the seed state holds no finding, event or delivery.
- Starting values (untuned): the monitors' `ParametersJson` and `Mycroft.Setting` rows in `db/seed/13-mycroft.sql` (stage service levels 72, 48, 48 and 72 hours, severity at 1, 2 and 4 times the service level, a pace gap of 10, 25 and 50 beds, a budget variance of 5, 10 and 20 percent with a 25,000 materiality, lag of 30, 120 and 600 seconds, a coalesce of 2 seconds, retention 4,320 minutes). They become `*Parameters` classes in M3.
- Tests: `src/gates/mycroftCapture.test.ts` (allow-list against the schema and the scripts), `scripts/check-schema.mjs` (reset manifest parity), the fixture and `02-verify.sql` above.

## 46. Mycroft capture engine (Mycroft M2)

Not a metric: the rules the capture engine applies between the change tables (section 45) and the event inbox. All are pure or run over fakes, so the expected values are worked by hand and checked by `MycroftCaptureTests`. Starting values (untuned): `CaptureOptions` (poll 2,000 ms, batch 500 rows, at most 20 reads per source per cycle, agent tick 1,500 ms, lease 30 s), `StageBackoff.Ceiling` 60 s, `MycroftHealth.StaleAfter` 60 s, `SimulatedCaptureProvider.StallAfter` 15 s.

- **LSN.** Ten bytes, ordered as a big-endian number: 255 is `0x0000000000000000 00FF` (20 hex digits), its next is 256 and its previous 254; zero has no previous; a string that is not 20 hex digits is refused.
- **Update mask.** For captured columns PublicId, PropertyKey, PriorityCode, StatusCode (ordinals 1 to 4) the integer mask 8 names StatusCode and 5 names PublicId and PriorityCode. The CDC byte mask `0x0A` names columns 2 and 4; for nine columns `0x0101` names columns 1 and 9.
- **Pairing.** Rows 10 (before, row 1), 11 (before, row 2), 12 (after, row 1), 13 (after, row 2) give two updates, ordered by their after rows 12 and 13, with the checkpoint at 13. A read cut at its limit after an insert at 5 and before rows at 10 and 11 consumes only the insert (checkpoint 5). Before rows at 10, 11, 12 and one after row at 13 (for row 1) give nothing and no progress, because row 1's pair straddles the cut. A finished read with a lone after row quarantines it as an orphan and consumes it. Real CDC rows with no key pair when they sit next to each other with the same LSN.
- **Normalising.** An update of a work order's status is one event: category SourceRowChanged, type `WorkOrder.Updated`, operation UPDATE, changed columns `StatusCode`, entity addressed by the public id, property by its internal scope key (stored, never sent). An insert and a delete are one event each. The idempotency key is a SHA-256 of instance, LSN, sequence, operation and row key, so the same change read twice is one event. A row with an unregistered column, no business code (or public id), or no property is quarantined with a reason.
- **Plan.** For a window of LSN 10 to 50: a checkpoint of 20 reads from 21; 50 is idle; 9 reads (nothing lost); 5 is a gap and reading resumes from 10; 80 (ahead of the window) is a gap.
- **Cycle.** Checkpoint 10, window 1 to 100: an insert at 20 and an update at 30 and 31 give two events and a checkpoint of 100. Reading the range again after a restart adds no event. With a batch of 10 and 95 inserts at 11 to 105, 90 events arrive (those at or below the window's 100) in at least nine reads and the checkpoint is 100. With a batch of 3, an insert at 11, before rows at 12 and 13 and after rows at 14 and 15 give three events (the insert and two updates) with nothing quarantined. A checkpoint of 5 against a minimum of 40 records one gap, marks the source HISTORY_INCOMPLETE and still reads the insert at 50. A capture instance that gains a Summary column is quarantined once and the source marked SCHEMA_DRIFT; no event arrives. When another instance holds the lease or the source is paused, nothing is read.
- **Back-off and health.** A 2 s poll backs off to 4 s, 8 s, … up to 60 s after consecutive failures and returns to 2 s after one success. A worker is RUNNING when it ticked in the last minute and its last error is older than its last tick; FAILING when the error is as new as the tick; STALE after a minute with no tick.
- **Admin page size.** Not given, zero or negative: 50; 10: 10; 5,000: 200.
- Tests: `MycroftCaptureTests`, `MycroftAdminApiTests`, `src/features/mycroft/logic/mycroftModel.test.ts`. Run against the real database by the manual steps in the plan's "Run this (M2)".

## 47. Mycroft rules and findings (Mycroft M3)

Not a KPI: the rules for LEAS-001 (application stage ageing), OPS-001 (critical work-order ageing) and the finding lifecycle. All are pure or run over fakes (`MycroftRuleTests`, `MycroftEngineTests`, `MycroftFindingApiTests`), so the values below are worked by hand. **Every threshold is an untuned starting value** in the monitor's `ParametersJson` (seed 13), named in `StageAgingParameters` and `WorkOrderAgingParameters`.

- **LEAS-001.** Service levels (hours) by stage: 72, 48, 48 and 72. Severity steps at 1, 2 and 4 times the level. An application in a stage with a 48-hour level: 47.9 h is no breach; 48 h is the first level (LOW); 95.9 h stays there; 96 h is the second; 191.9 h stays; 192 h is the top level. Closed statuses (WITHDRAWN, DECLINED, DENIED, CANCELLED, EXECUTED) never breach. The dedupe signature is `LEAS-001|APPLICATION|<code>|<stage>`: moving to the next stage is a new condition. Recovery needs 2 clear readings.
- **OPS-001.** Whole days from the as-of date (`clock.Today`) to the opened date. CRITICAL priority: 1, 2 and 4 days; HIGH: 3, 6 and 10 days. A work order that is not open never breaches. The signature is `OPS-001|WORKORDER|<public id>|OPEN`, so a priority change updates the same finding. Recovery needs 1 clear reading.
- **Baseline.** A monitor's first completed evaluation is a full scan: breaches already present are stored BASELINED, with no audience and no notification. One that later worsens becomes ACTIVE and notifies.
- **Data trust.** The metric's datasets must be CURRENT. With trust policy QUALIFY a breach on stale data opens as QUALIFIED with a reason; with SUPPRESS nothing opens. A clear reading on untrusted data never recovers a finding.
- **Lifecycle.** Breach: opens (or REOPENED within 72 hours of recovery, occurrence count + 1, linked to the earlier one). Worse severity: updates and notifies people newly in the audience. Clear reading: MONITORING_RECOVERY, then RECOVERED after the required count. Dismissal never closes a finding.
- **Audience.** The policy's roles at or above the severity; a person needs an active role, the EMPLOYEE access domain, the property in scope now, the evaluator's permission (LEASING.READ or OPERATIONS.READ) and MYCROFT.READ. The strongest class wins (OWNER, ESCALATE, ACTION, INFORM). A finding with no property reaches nobody. Re-running adds a bell item only for people not already in the audience.
- **Planner.** An event wakes a rule only when its source and changed column are in the rule's dependencies (an insert or delete wakes all dependents); an event with no entity code asks for a full scan; two events for the same signature coalesce. A scheduled scan is due every 0.5 minute in the demonstration.
- Tests: the three files above, `src/features/mycroft/logic/mycroftModel.test.ts`, `src/shared/notifications/notificationLink.test.ts`. Against the real database: `db/fixtures/mycroft-findings-check.sql` (read only).

## 48. Mycroft Simulator and activity (Mycroft M4)

Not a KPI: the Simulator's scenario sizes, its requests and the activity timeline's arithmetic. The scenario sizes are **untuned starting values** (they are chosen to land on a known severity under the rules' own untuned service levels); everything else is pure or runs over fakes (`MycroftSimulatorRuleTests`, `MycroftSimulatorApiTests`).

- **Scenario 1 (stall).** Applications are put in APPLICATION_SUBMITTED with a stage entry 120 hours old. The service level of that stage is 48 hours, so the multiple is 2.5, which on the 1, 2 and 4 ladder is HIGH. A test runs the real LEAS-001 rule over that row and checks HIGH. Counts offered: 1, 2, 3 or 5; 4 is refused; a property is a code matching `^[A-Za-z0-9-]{1,30}$`.
- **Scenario 2 (work order).** A CRITICAL work order opened four days before the as-of date (`clock.Today`, so the time machine applies). CRITICAL priority reaches CRITICAL at 4 days. A test runs OPS-001 over it. A count means nothing here: it is always one.
- **Who hears.** Never written on the card: the card's roles are the rule's audience policy at the scenario's severity. At HIGH, LEAS-001's policy gives Leasing manager and Property manager (owners) and Regional manager (informed); the Chief operating officer joins only at CRITICAL. At CRITICAL, OPS-001 adds the Chief operating officer (escalated). A policy that names nobody leaves the card with nobody.
- **Eligibility.** A property is offered for scenario 1 with the number of open applications in a watched stage (the four stages with a service level, status not WITHDRAWN, DECLINED, DENIED, CANCELLED or EXECUTED), not already changed by a run that is not recovered, and with no later entry to the submitted stage than the one added. `src/gates/simulator.test.ts` keeps the procedure's lists and the API's lists the same as the rule's.
- **Recover.** Scenario 1 moves the same applications to APPROVED with an entry made now (age zero, so no breach); LEAS-001 then needs two clear readings. Scenario 2 completes the work order. A second Recover is refused (409).
- **Timeline.** Newest first, at most the limit; equal times keep the kind order CAPTURE, EVALUATION, FINDING, DELIVERY, SIMULATOR, ADMIN. Window: none or zero is 24 hours, 9,999 is 168. Hourly counts: with now = 12:00, times 11:50 and 11:40 fall in the last bucket (index 23), 10:55 in index 22, 11:59 the day before (24 hours and a minute) and 12:05 (the future) are ignored.
- **Overview.** Open findings are ACTIVE, REOPENED, ACKNOWLEDGED, IN_PROGRESS, ESCALATED, MONITORING_RECOVERY and QUALIFIED; BASELINED findings are none of open, urgent or recovered. Bars are percentages of the busiest hour (a non-empty hour is at least 6).
- Against the real database: `db/fixtures/mycroft-simulator-check.sql` (run after the reset; it rolls back what it changes; every Result should say PASS).
- Tests: the two C# files above, `src/features/mycroft/logic/mycroftModel.test.ts`, `src/gates/simulator.test.ts`.

## 49. Mycroft live updates and the finding screen (Mycroft M5)

- **Hints.** A hint is a finding public id plus one of FINDING_OPENED, UPDATED, WORSENED, RECOVERED, ASSIGNED, COMMENTED, or an empty body. It goes to the person it is addressed to and nobody else; holders of `ADMIN.DATA` also get `adminActivity`. A resident, or staff without `MYCROFT.READ` or `ADMIN.DATA`, is refused.
- **Cursor.** `GET /mycroft/changes` with no cursor returns nothing and the head; with one it returns this person's changes after it, at most 100, `more` true when there are further pages. A cursor that is not ours is a 422.
- **Workflow.** Comment: any audience member, 1 to 500 characters. Assign: OWNER, ACTION or ESCALATE only, to an audience member; ACTIVE, ACKNOWLEDGED or REOPENED becomes IN_PROGRESS; the assignee gets a bell item. Both write `audit.AuditEvent`.
- **Winston.** `finding_lookup` answers only for a finding addressed to the person; otherwise not found. Comments are never in its answer.
- Tests: `MycroftLiveTests.cs`, `MycroftWinstonTests.cs`, `src/shared/mycroft/liveModel.test.ts`, `chipModel.test.ts`, `src/features/mycroft/logic/findingModel.test.ts`.
- By hand: two browsers (data administrator and leasing manager); run scenario 1 in the Simulator; the bell, the briefing and the finding page change within about five seconds without a refresh. Block `/hubs/mycroft` and the same happens within a minute through the cursor.

## 52. The administrator's console (Mycroft M8)

Not a KPI; the rules are pure. Tests: `MycroftAdminRulesTests` and `MycroftConsoleApiTests` (`MycroftConsoleTests.cs`), `src/features/mycroft/logic/consoleModel.test.ts`.

- **Effective value.** An administrator's change (`DATABASE`) wins over the server configuration (`CONFIGURATION`), which wins over the built-in default (`DEFAULT`). Removing the change returns to the configuration. Hand check: `winston.enabled` false in `mycroft.Setting` and true in `appsettings` reads false, source DATABASE.
- **Editable subset.** `winston.enabled`, `winston.disabledKinds`, and `mycroft.pause.capture|planner|evaluator|delivery`. A boolean is `true` or `false`; a kinds list is comma-separated known proposal kinds, stored sorted without repeats. Any other code is 404.
- **Safety.** If `mycroft.Setting` cannot be read the last known values stay in force, and with none the configuration alone applies: a database problem never switches Winston or a stage off. The cache is 3 seconds (`RuntimeSettings.CacheMs`, untuned) and is dropped on a change.
- **Pause.** A paused stage skips its tick but still writes its heartbeat. `Mycroft:Pause:<Stage>` in configuration pauses it at start-up; a database change wins.
- **Replay.** Only an event whose processing status is PLANNED, SKIPPED, FAILED or POISON goes back to PENDING (attempts 0, claim cleared). PENDING or CLAIMED is 409; unknown is 404. It never writes a delivery itself: the finding engine tells only people newly added to a finding's audience.
- **Delivery.** Counts by channel and status over 24, 72 or 168 hours; the oldest PENDING; up to 25 failures; up to 20 people by volume; the live connection count; change-feed rows kept, added in the last day and the age of the oldest. No cursor value or internal key.
- **By hand (needs your database).** Switch Winston off on the Winston tab and ask a question from another account (503, "Winston is switched off"); switch it on. Pause Planner, run Simulator scenario 1, see events wait, resume, see the finding. Replay a FAILED event if you can make one; check `EVENT_REPLAYED` and `SETTING_CHANGED` in Activity.

## 51. Demonstration reset (Mycroft M7)

Not a KPI; the rules are pure and the real run is by hand. Tests: `MycroftResetTests.cs` (splitter, plan, guards, gate, runner and Mycroft reset over fakes, routes), `src/shared/demo/resetStatus.test.ts`.

- **Batches.** A line that is only `GO`, case-insensitive, with an optional count (`GO 3` runs the batch three times) and an optional trailing `-- comment`, ends a batch. `SELECT 'GO'`, `-- GO`, `GOTO x` and `/* ... GO */` on a line with other text do not. A byte-order mark and Windows line endings are dropped; empty batches are skipped. A line starting `:r`, `:setvar`, `:on error` and the other sqlcmd directives stops the reset before the first script runs.
- **Plan.** The manifest's order, without the `verify` step, and without `roles` unless `Demo:ResetIncludeRoles`. With the real manifest that is 00-drop-all, 01-schema, seeds 01 to 13, mycroft-capture-sim and mycroft-simulator: 17 steps.
- **Guards, first unmet reported.** Flag off, then not a Campus Insights database (neither named CampusInsights, any case, nor marked), then the phrase (exact case, spaces trimmed). Then one reset at a time (409) and a 60-second cooldown after one ends (429, untuned).
- **Gate.** Closing waits for ticks in progress up to 15 seconds (untuned) and then goes on; entering waits while closed; the generation goes up by one at each end, which is how the live hint stage notices the change feed restarted from key 1.
- **Mycroft reset.** Open Simulator runs are recovered first; the clearing runs with the gate closed and in one transaction (deliveries, Mycroft bell items, narratives, AI runs, notes, interactions, audience, evidence, history, evaluation runs, findings, queue, event processing, events, quarantine, change feed); then every active rule is asked for a fresh baseline. Simulator history, registries, rules, settings, checkpoints and sign-ins stay.
- **By hand (needs your database).** The drill under "Run this (M7)" in `docs/mycroft-plan.md`: time the full rebuild, check the sign-in banner during it, sign in again after, then the failure drill on a disposable database.

## 50. Mycroft scenarios 3 to 6 and the trust gate (Mycroft M6)

Not KPIs: four rules over a pace snapshot, a month's expense, a dataset's status and the capture agent's health. Every threshold is an **untuned starting value** (`PaceShortfallParameters`, `BudgetVarianceParameters`, `DatasetFreshnessParameters`, `CaptureLagParameters`; a rule version's `ParametersJson` overrides them). Tests: `MycroftM6Tests.cs` (pure rules, engine over fakes, simulator service, API), `db/fixtures/mycroft-m6-check.sql` (read only).

- **LEAS-004 expected beds.** Last year's net leased beds at the same days before term, times this year's target over last year's target, rounded away from zero: 150 x 100 / 120 = 125; 101 x 100 / 200 = 50.5 becomes 51. Gap = expected less net leased. Ladder 10, 25, 50 beds: MODERATE, HIGH, CRITICAL, reached at the value. The newest three weekly snapshots must all be behind, and the **smallest** gap sets the severity (gaps 50, 30, 24 give MODERATE). No prior year, a target under 20 beds or fewer than three readings: no finding.
- **FIN-001.** Month-to-date operating expense over the whole month's approved budget, a ratio of sums: 600,000 against 500,000 is 20% over (variance 100,000). Ladder 5, 10, 20 percent, and the variance must be at least 25,000 (524,999 on 500,000 is none; 525,000 is MODERATE). A budget under 50,000 is not trusted for a percent. An open month or unmapped ledger lines is written on the evidence as a limitation; FINANCIAL_ACTUALS and BUDGET_FORECAST are the rule's trusted inputs.
- **DATA-001.** Only a dataset whose recorded status is not CURRENT. Hours past its expected refresh: 0 LOW, 6 MODERATE, 24 HIGH, 72 CRITICAL (a missing expected time counts as LOW). No property: the audience is role plus permission only.
- **DATA-003.** The age of the oldest unread change: 10, 30, 120, 600 seconds for LOW to CRITICAL. Nothing waiting is never a finding (a quiet table is not a stalled stream). No property.
- **Trust gate.** A live ACTIVE or REOPENED finding whose data stops being CURRENT under the QUALIFY policy becomes QUALIFIED (nobody is told again); it returns to ACTIVE at the next scheduled scan once the data is CURRENT. An acknowledged finding is not moved. Scenario 4 then 5 gives a Qualified finding, and Recover on 5 restores it.
- **Baseline.** A rule's first full scan (or the first after Re-baseline, which needs the typed word REBASELINE) stores existing breaches as BASELINED and tells nobody; a live finding carries on.
- **Scenario sizes.** Scenario 3: the newest three snapshots are set 30 beds behind expected (HIGH). Scenario 4: one utilities line takes month-to-date expense to 12% over budget (HIGH). Scenario 5 marks FINANCIAL_ACTUALS stale through the data operations; scenario 6 pauses the capture agent (LOW).

## 28k. Marketing channels: cost per lead against lead to lease (Phase 27 C8e)

`MarketingChannelCalculator` (pure) finds the channels that cost more per lead than the scope **and** convert fewer prospects to executed leases. The scope's cost per lead and lead-to-lease rate are ratios of sums over the channels counted (never averages of rates). A channel with fewer than 30 prospects, or no spend, is left out and listed (30 is an untuned starting value, `MarketingChannelDefaults.MinimumProspects`). Attribution is first source and recent applications have had little time to become leases; the chart and the recommendation say so. The chart is `channel-scatter` on Marketing (cost per lead across in currency, lead to lease up in percent, `ChartSeries.XUnit` carries the across unit), it carries MKT-002, and a recommendation (`MARKETING_CHANNEL`, `LEASING.READ`, no outcome check) is read from `IMarketingService` for the last 90 days.

| Case | Inputs (spend / prospects / leases) | Result |
|---|---|---|
| Scope | Paid listings 8,000 / 100 / 6, Referral 1,000 / 50 / 9, Search 3,000 / 50 / 5 | 12,000 / 200 = 60 a lead; 20 / 200 = 10.0% |
| Contributor | same | Paid listings (80 a lead, 6.0%): excess spend 8,000 - 100 x 60 = 2,000; lease shortfall 100 x 10.0% - 6 = 4 |
| Not contributors | same | Referral (20 a lead) is cheaper; Search (60 a lead) equals the scope's cost, which is not above it |
| Reconciles | same | excess spend over all counted channels: 2,000 - 2,000 + 0 = 0 |
| Small sample | the above and Tiny test 500 / 10 / 0 | Tiny test excluded and listed; scope unchanged |

## 28l. Vendors: cost per work order against on time (Phase 27 C8f)

`VendorValueCalculator` (pure) finds the vendors whose cost per completed work order is above the vendors' as a whole and whose on-time share is below it. Both scope figures are ratios of sums over the vendors counted. A vendor with fewer than 10 completed work orders is left out and listed (untuned, `VendorValueDefaults.MinimumCompleted`). Cost is the actual cost of completed work orders, so a dearer vendor may be doing larger or harder work, and the chart and the steps say so. The chart is `vendor-scatter` on Procurement, it carries EXP-010, and a recommendation (`VENDOR_VALUE`, `FINANCE.READ`, no outcome check) is read from `IExpenseService` for the last 90 days.

| Case | Inputs (spend / completed / on time) | Result |
|---|---|---|
| Scope | Alpha 10,000 / 20 / 12, Beta 3,000 / 20 / 19, Gamma 5,000 / 20 / 17 | 18,000 / 60 = 300 each; 48 / 60 = 80.0% |
| Contributor | same | Alpha (500 each, 60.0%): excess spend 10,000 - 20 x 300 = 4,000; on-time shortfall 20 x 80.0% - 12 = 4 |
| Not contributors | same | Beta (150) and Gamma (250) cost less than the scope |
| Reconciles | same | excess spend: 4,000 - 3,000 - 1,000 = 0 |
| Small sample | the above and Small Shop 400 / 4 / 4 | Small Shop excluded and listed; scope unchanged |

## 28m. Leased occupancy below similar properties, and the OCC-006 monitor (Phase 27 C8g)

OCC-006 is the peer-outlier monitor type. It reads each active property's rentable and leased beds on the latest snapshot on or before the date (`sem.fnOccupancyInventoryAsOf`) and applies `PeerCohortRules.Compare`, the same cohort rule Winston uses for similar properties: the same region and rentable-bed band (under 500, 500 to 799, 800 to 1,199, 1,200 or more; untuned), at least two peers with a snapshot. The peer rate is leased beds over rentable beds summed across the peers (never an average of rates). A property with no snapshot, or with fewer than two peers, is not read (unknown, never zero). It raises one finding per property when leased occupancy is at least 5 (MODERATE), 10 (HIGH) or 15 (CRITICAL) points below the peer rate; a rung is reached at its value. All three are untuned. The finding says the property is below similar properties and nothing about why. The leased occupancy chart (OCC-004) lists these findings for people already in the audience.

| Case | Inputs (rentable / leased, all 500 to 799 band, one region) | Result |
|---|---|---|
| Peer rate | P2, P3, P4 each 600 / 540 | 1,620 / 1,800 = 90.0% |
| Below peers | P1 600 / 450 (75.0%) | 15.0 points below: CRITICAL, reached at its value |
| Above peers | P2 against P1, P3, P4: 1,530 / 1,800 = 85.0% | P2 is 90.0%: no finding |
| Five points | P1 540 / 600 against peers 570 / 600 each (95.0%) | 5.0 points: MODERATE |
| Four points | P1 546 / 600 (91.0%) against 95.0% | below the lowest rung: no finding |
| Not read | P5 alone in another region; P6 with no snapshot; a property with one peer | no finding for any of them |
| Not an average | peers 520 / 520 and 790 / 395 and 600 / 600 | 1,515 / 1,910 = 79.3%, not the mean of 100%, 50% and 100% |

## 53. Campus apps identity (CE4)

Not a metric: a check that the seed made what the API expects. After `seed/15-constituents.sql`:

```sql
SELECT ProductCode, RelationshipCode, COUNT(*) AS N FROM app.Relationship GROUP BY ProductCode, RelationshipCode ORDER BY 1,2;  -- nine rows, one each
SELECT AccessDomainCode, COUNT(*) AS Users FROM app.AppUser WHERE AccessDomainCode IN (N'FAMILY',N'VENDOR',N'PROSPECT',N'CONNECT') GROUP BY AccessDomainCode;  -- FAMILY 3, VENDOR 3, PROSPECT 1, CONNECT 2
SELECT p.PermissionCode, dp.AccessDomainCode FROM app.AccessDomainPermission dp JOIN app.Permission p ON p.PermissionKey=dp.PermissionKey WHERE p.PermissionCode LIKE N'%.USE' AND p.PermissionCode NOT LIKE N'LIVING.%';  -- each USE permission in exactly its own domain
```

The trigger `app.trgUserRoleDomain` refuses a role of another domain: assigning `CREW_MEMBER` to a `FAMILY` user must fail. The API side is `ConstituentApiTests.cs` and `AudienceRulesTests.cs`.

## 53b. Campus Family invitations (FAM1)

Pure rules in `Domain/FamilyInvitationRules.cs`, checked by `FamilyInvitationRulesTests.cs`. Starting values, untuned: an invitation is open 14 days (`LifetimeDays`), a password needs 12 characters (`MinPasswordLength`), and the simulated verification code is the fixed demonstration value 246810 (nothing is sent).

| Case | Expected |
| --- | --- |
| Token | 32 random bytes, URL-safe, at least 43 characters; only its SHA-256 is stored (hash of "abc" = BA7816BF...15AD) |
| Pending, expiry in the future / at or before now | PENDING / EXPIRED (a reader never sees a late pending invitation as open) |
| ACCEPTED or REVOKED, any expiry | unchanged |
| Offerable relationships | GUARANTOR, PAYER, EMERGENCY (the family rows of the catalogue); anything else refused |
| Email mask | dana@example.com shows as d***@example.com |
| Acceptance with name, 12+ character password, code 246810 and the confirmation | no problems; otherwise one message per field, never echoing the password |

Seed `16-family-invitations.sql` adds three demonstration invitations to the pre-arrival resident's family: open (token `demo-family-invite`, a guarantor), expired (`demo-family-expired`) and revoked (`demo-family-revoked`). Walk-through: open `/family/invite/demo-family-invite`, review, accept, sign in with `new.guarantor@campusinsights.local`. Run once per database: a second acceptance answers 409, and the platform administrator (`demo.dataadmin`) can withdraw it or end the relationship on the Access screen.

## 53d. Campus Family money (FAM3)

Pure rules in `Domain/FamilyMoneyRules.cs`, checked by `FamilyMoneyRulesTests.cs` (server) and `familyMoney.test.ts` (client words). Starting value, untuned: a charge due within 7 days is due soon (`DueSoonDays`, shared with tasks). The business date is `clock.Today`. One currency (USD); nothing is added across currencies.

| Case (today = 14 Dec 2026) | Expected |
| --- | --- |
| Unpaid charge due 13 Dec / 14 Dec / 21 Dec / 22 Dec | OVERDUE / DUE_SOON / DUE_SOON / DUE |
| Paid charge, any date | PAID, no days left |
| Days left | due 28 Dec = 14; due 10 Dec = -4 |
| Pay | a GUARANTOR or PAYER, on a charge still DUE and raised for their own kind; an EMERGENCY contact or a paid charge cannot |
| Balance | unpaid amounts only: 1150.00 + 220.00 due, 35.00 paid = 1370.00; none = 0 |
| Payment reference | "PAY-" and the first 8 hex digits of the charge's public id, so a repeat read is stable |
| Pages | only a relationship whose catalogue row has the Money tab (guarantor, authorized payer) reaches them; an emergency contact gets 403 |

Seed `18-family-money.sql`: for the pre-arrival resident's family, guarantor charges (security deposit 600.00 due 5 Jan 2027; utility set-up 35.00 paid 4 Dec, `PAY-SEED0001`) and authorized payer charges (first month's rent 1150.00 due 20 Dec; parking permit 220.00 overdue since 10 Dec). Walk-through: sign in at `/family/sign-in` as the payer, open Money, see 1,370.00 to pay with one overdue, pay the parking permit through the simulated page and see the confirmation; the guarantor sees only their own two charges. A second payment of the same charge answers 409. Reset the demonstration to start again.

## 53e. Campus Family move-in support (FAM4)

Pure rules in `Domain/FamilyMoveInRules.cs`, checked by `FamilyMoveInRulesTests.cs` (server) and `familyMoveIn.test.ts` (client words). No metric and no starting value beyond the shared due-soon window (7 days, untuned). The business date is `clock.Today`, a notice's posting and end use `clock.UtcNow`.

| Case | Expected |
| --- | --- |
| Categories a relationship may choose about | GUARANTOR: money, documents, move-in, emergencies; PAYER: money; EMERGENCY: emergencies; anything else none |
| Tick a checklist item | only a GUARANTOR, only while OPEN; a second tick answers 409 |
| Notice in force | posted at or before now and not ended; a future or ended notice is not shown |
| Emergency contact | sees emergency notices only, never arrival, checklist or service notices; asking to tick or open arrival is 403 |
| Authorized payer | no Move-in tab: 403 on the move-in routes; may choose about money only |
| Change a choice | an own category, with a yes or no; EMERGENCY cannot be switched off (422); a category not theirs is 422 |
| Log | an unpaid charge overdue or due soon (money), a guarantor task overdue or due soon (documents), each open checklist item (move-in) and each emergency notice; a line for a category turned off is "Not sent: you turned this off"; an emergency is always sent; a category the relationship may not hear about never appears |

Seed `19-family-movein.sql`: five notices for the pre-arrival resident's property (arrival, parking, loading, a service notice for the east-wing water shut-off, and an emergency notice about the north entrance, posted 12 Dec 2026 to 15 Jan 2027) and the guarantor's four checklist items (save the contact done 9 Dec; the other three open). Walk-through: sign in at `/family/sign-in` as the guarantor, open Move-in, read arrival and parking, tick the checklist, read notices (the emergency is first), then open Me, turn Money off and see the overdue charge move to "Not sent"; the emergency contact sees the emergency notice only and cannot turn it off; the payer has no Move-in tab but can switch Money reminders. Reset the demonstration to start again.

## 53f. Campus Family supporter (FAM7)

Pure rules in `Domain/FamilySupporterRules.cs`, checked by `FamilySupporterRulesTests.cs` (server) and `familySupporter.test.ts` (client words). No metric: progress is the count of required readiness items done over required (section 44's catalogue), shown as counts. Starting values, untuned: `MaxTaskDays` 180, due soon 7 days, `MinMessageLength` 10, `MaxMessageLength` 300, `MaxOpenCases` 3; a run of 12 or more digits is refused. With one of seven required items submitted and another only started, progress reads "1 of 7 steps done".

Walk-through (after the schema re-run, seeds 55 and 56 and the `dotnet` run): sign in to Campus Family as `demo.family.supporter`. Move-in shows progress and a checklist with two tasks; Property and Arrival Information says the arrival time is not shared. Sign in to Campus Living as `demo.living.prearrival`, open Me, Family access: give a third task, and tick "Arrival appointment" with Change; the supporter then sees the booked time once one is booked.

## 53g. Campus Family move-in delegate and emergency contact (FAM8)

Pure rules in `Domain/FamilyDelegateRules.cs`, checked by `FamilyDelegateRulesTests.cs` (server) and `familyDelegate.test.ts` (client words). No metric. Starting values, untuned: `PickupDays` 14, `MaxDelayDays` 14, `CodeMinutes` 10, `MaxCodeAttempts` 5. A pickup is EXPIRED from the instant its end is reached; a released one stays RELEASED. A delay 14 days ahead is accepted and 15 refused. A phone number has 7 to 15 digits. Emergency notices cannot be turned off.

Walk-through (after the schema re-run, seeds 55 and 57 and the `dotnet` run): sign in to Campus Family as `demo.family.delegate`. Arrival shows the appointment and pass once `demo.living.prearrival` has booked a move-in time; Assigned Logistics Task Checklist has two tasks; Authorized Item or Key Pickup shows code `PU-DEMO42`. Sign in to Campus Living as `demo.living.desk`, open Packages, and enter that code under Delegate pickups; the delegate's receipt then lists it. Report a delay as the delegate and see it on the resident's Family access page. As `demo.family.emergency`, Contacts confirms a number with the shown code.

## 53h. Campus Family guarantor record (FAM9)

Operational rules, not KPIs.

- End state: the last day of the record is covered; with end 14 December and today 15 December the task, payment, move-in and notification routes are closed, with end 15 December they are open.
- Match: MATCHED shows the summary; REVIEW or any other code shows none; no record is NOT_MATCHED.
- Insurance reminder: none 31 days before the end, "ends on" from 30 days (untuned), "ended on" the day after.
- Demonstration guarantor (seed 58): two records, limit $12,000 then $11,400, 1 December 2026 to 31 December 2027, one answered question.

## 53i. Campus Family authorized payer (FAM10)

Seed `59-family-payer.sql`, sign in as `demo.family.payer`. No KPI changes; these are the figures and states to check.

| Check | Expected |
| --- | --- |
| Balance to pay | $1,370.00 (first month's rent 1,150.00 and parking permit 220.00); utility set-up 75.00 is paid |
| Payment history | 3 rows, newest first: TXN-DEMO03 declined (parking), TXN-DEMO02 reversed (rent), TXN-DEMO01 applied (utility) |
| Failed payments | 2 rows (declined and reversed), each with a next step |
| Authority | PAUTH-DEMO-0001, in force, ends after 31 December 2027 |
| Guarantor | Money tab shows Charges and Pay only; `/family/payer/*` answers 403 |

Starting values, untuned: autopay limit at most 10,000 a payment; 3 questions waiting.

## 53c. Campus Family task centre (FAM2)

Pure rules in `Domain/FamilyTaskRules.cs`, checked by `FamilyTaskRulesTests.cs` (server) and `familyTasks.test.ts` (client words). Starting values, untuned: a deadline within 7 days is due soon (`DueSoonDays`) and proof of insurance must run at least 30 days from today (`MinCoverDays`). The business date is `clock.Today`.

| Case (today = 14 Dec 2026) | Expected |
| --- | --- |
| Open task due 13 Dec / 14 Dec / 21 Dec / 22 Dec | OVERDUE / DUE_SOON / DUE_SOON / OPEN |
| Done task, any date | DONE, no days left |
| Days left | due 28 Dec = 14; due 12 Dec = -2 |
| Sign | only a GUARANTOR who is the designated signer, on the guaranty, while it is SENT_FOR_SIGNATURE |
| Give proof | a GUARANTOR, on the insurance proof, while NOT_STARTED or REJECTED (not SUBMITTED or ACCEPTED) |
| Proof checks | reference trimmed and uppercased, 6 to 30 of A-Z, 0-9 and dashes, not starting with a dash; end date at least 30 days out (29 refused, 30 accepted); the message never echoes the reference |
| Simulated signing reference | "SIM-" and the first 8 hex digits of the document's public id, so a repeat read is stable |
| Pages | only a relationship whose catalogue row has the Documents tab (the guarantor) reaches them; an authorized payer or emergency contact gets 403 |

Seed `17-family-tasks.sql`: for the pre-arrival resident's family, the guaranty (SENT_FOR_SIGNATURE, signer = `demo.family.guarantor`), the proof of insurance (NOT_STARTED) and three guarantor tasks: sign the guaranty (due 28 Dec 2026), proof of insurance (due 5 Jan 2027) and a contact confirmation (done 8 Dec). Walk-through: sign in at `/family/sign-in` as the guarantor, open Documents, sign through the simulated page, then give a reference such as POL-12345 with an end date after mid-January 2027. A second signature answers 409. Reset the demonstration to start again. The property team's review of proof (SUBMITTED to ACCEPTED or REJECTED) is not built, so a submitted proof stays under review.

## 54. Campus Crew vendor directory (CRW1)

Pure rules in `Domain/VendorRules.cs`, checked by `VendorRulesTests.cs` (server) and `crewCompany.test.ts` (client words). Starting value, untuned: a document ending within 30 days is ending soon (`EndingSoonDays`). The business date is `clock.Today`.

| Case (today = 14 Dec 2026) | Expected |
| --- | --- |
| Document end date missing / 13 Dec / 14 Dec / 13 Jan / 14 Jan | MISSING / EXPIRED / ENDING_SOON / ENDING_SOON / VALID |
| Company | ACTIVE only with both required documents (insurance, licence) in date; a missing or ended one gives EXPIRED; a hand-set suspension gives SUSPENDED whatever the dates; safety training is recorded, not required |
| Worker | SUSPENDED when suspended by hand or the company is; EXPIRED when their clearance ended before today or the company is EXPIRED; clearance ending today is still ACTIVE |
| New work | offered only when company and worker are both ACTIVE; otherwise a plain reason (company suspended, document ended, worker suspended, clearance ended) |
| Property approval | approved when it has no end or ends today or later |
| Role | administrator, dispatcher and supervisor see the roster; the administrator alone sees documents; others see only their own row |
| Set by hand | ACTIVE or SUSPENDED only; EXPIRED answers 422 |

Seed `20-vendors.sql`: Brightwork Field Services (the demonstration company; all documents in date, safety training ending 10 Jan 2027 so ending soon, one approval ended 30 Nov 2026, one suspended worker, one worker whose clearance ended 1 Dec), Harbor Turn Crew (suspended by hand) and Summit Electric (insurance ended 30 Nov 2026, so EXPIRED). Walk-through: sign in at `/crew/sign-in` as the administrator and open Me (company, roster, documents), then as the technician (own clearance only, no roster or documents). As the platform administrator, `GET /admin/vendors` lists all three and `POST /admin/vendors/{id}/status` suspends or reinstates; reload Me as the administrator to see the effect. The vendor directory screen in Insights is not built (API only).

## 54b. Campus Crew work queue (CRW2)

Pure rules in `Domain/CrewJobRules.cs`, checked by `CrewJobRulesTests.cs` (server) and `crewJobs.test.ts` (client words). Starting value, untuned: a note is at most 200 characters (`MaxNoteLength`). The business date is `clock.Today`. A job is the offer of a work order to a company (`app.CrewJob`); the work order fact is never changed.

| Case (today = 14 Dec 2026) | Expected |
| --- | --- |
| Offer until 13 Dec / 14 Dec / 18 Dec (stored OFFERED) | EXPIRED / OFFERED / OFFERED; an accepted or declined job keeps its state whatever the date |
| Who sees a job | administrator, dispatcher, supervisor: every job of the company; technician: only jobs assigned to them; invoice submitter: none |
| Accept | needs OFFERED (not expired, accepted or declined), a technician only for their own job, company and worker offerable under `VendorRules` (suspended, document ended, clearance ended each give their own plain reason) and the property approved (an ended approval blocks it) |
| Decline | one of five fixed reasons; allowed while suspended (it takes no work on); not once the offer is closed |
| Assign | manager only; job OFFERED or ACCEPTED; property approved; the worker must be of the company, not an invoice submitter and offerable; another company's worker answers 422 |
| Question | fixed topic; OTHER needs a note; at most 200 characters; an @ sign or seven digits in a run is refused; closed after DECLINED or EXPIRED |

Seed `21-crew-jobs.sql` (needs seed 20): up to nine open work orders at the first three properties and one at the fourth (the approval that ended 30 Nov 2026) are offered to Brightwork Field Services: the first waits for an answer, the second is assigned to the technician account (with a question and the property team's reply), the third is accepted by the technician, the fourth accepted and unassigned, the fifth an offer that ended 10 Dec, the sixth assigned to the suspended worker, the seventh declined (no capacity); two work orders are offered to the suspended Harbor Turn Crew. Walk-through: sign in at `/crew/sign-in` as the dispatcher and open Jobs (accept the first, decline another with a reason, assign the unassigned accepted job, try the fourth property's job: the plain reason), then as the technician (only the two assigned jobs; asking a question; the suspended worker's job is not visible). The property side of the conversation is built in CRW4; until then replies are seeded.

## 54c. Campus Crew field execution (CRW3)

Pure rules in `Domain/CrewFieldRules.cs`, checked by `CrewFieldRulesTests.cs` (server) and `crewField.test.ts` (client words). Starting values, untuned: at most 12 lines per job (`MaxLines`), a material quantity of 1 to 99 (`MaxMaterialQuantity`), a labour line of 0.25 to 12 hours in quarter hours (`MaxLabourHours`). A visit is one record per accepted job (`app.CrewJobVisit`); no record means not started. The work order fact is never changed, and evidence is a sample code, never a file.

| Case | Expected |
| --- | --- |
| Who works a job | only an ACCEPTED job, only the person it is assigned to, and only while the company and the person can take work under `VendorRules`; a manager may read a job but not work it |
| Arrive | from NOT_STARTED or BLOCKED (arriving again resumes and clears the exception); not while ARRIVED or COMPLETED |
| Checklist (five fixed items), lines, pictures, exception | only while ARRIVED; otherwise 409 with a plain reason ("Record your arrival first", "The job is blocked...", "...waiting for the property to review") |
| Line | MATERIAL: one of eight fixed materials and a whole quantity 1 to 99; LABOUR: no material and hours in quarter hours 0.25 to 12; anything else answers 422; a 13th line answers 409 |
| Exception | one of four fixed reasons (no access, wrong scope, parts delay, unsafe); the visit becomes BLOCKED with the reason |
| Hand over | needs all five checklist items, a labour line, a before picture and an after picture; the server and SQL both check; the visit becomes COMPLETED, waiting for the property to review (CRW4); a completed visit cannot be changed |
| Reassign | an offered or accepted job cannot be given to another worker once a visit exists |

Seed `22-crew-field.sql` (needs seed 21): three more accepted jobs for the demonstration technician: one on site (two checklist items, one labour line, one material, a before picture), one blocked for no access, one completed. The job accepted in seed 21 stays not started. Walk-through: sign in at `/crew/sign-in` as the technician, open Jobs, Start work on the not-started job, record arrival, tick the checklist, add labour and a material, add before and after pictures (the Send for review button lists what is missing until it is ready), then send it for review; open the blocked job and arrive again; as the dispatcher, try to assign a job that has started (the plain reason). The property's review of a completed job is built in CRW4.

## 54d. Campus Crew completion review (CRW4)

Rules: `Domain/CrewReviewRules.cs` (tests: `CrewReviewRulesTests.cs`). Starting values, all untuned: at most **2** sends back per job (`MaxReworkRounds`), late after **2** days (`LateAfterDays`), **20** recent decisions shown (`RecentLimit`).

| Case | Result |
| --- | --- |
| Visit COMPLETED, no decision | AWAITING |
| Visit COMPLETED, decision at or after the hand-over (ACCEPTED or REJECTED) | CLOSED |
| Visit COMPLETED again after a rework (the old decision is before the new hand-over) | AWAITING |
| Visit ARRIVED, last decision REWORK | WITH_VENDOR |
| Anything else | NOT_READY (not in the queue) |
| Decision ACCEPTED | no reason allowed |
| Decision REWORK | one of INCOMPLETE, QUALITY, EVIDENCE, CLEANUP |
| Decision REJECTED | one of WRONG_WORK, QUALITY, INCOMPLETE |
| Decide a job that is not AWAITING | 409; the SQL repeats the check inside one transaction |
| A third REWORK | 409 (accept or reject instead) |
| Days waiting | whole days since hand-over, never negative; late from 2 days |

Routes: `GET /facilities/crew-reviews` (`OPERATIONS.READ`), `POST /facilities/crew-reviews/{jobId}/decision` (`OPERATIONS.READ` and `TURNS.WORK`). Only jobs at properties the caller can see (`app.fnAllowedProperty`) are listed or found. A decision is a new `app.CrewJobReview` row (reviewer key never serialised); a rework also sets the visit back to ARRIVED with no completion time. The work order fact is never changed. Audited as `CREW_JOB_REVIEWED` with the decision and reason codes only. The vendor's job (`GET /crew/jobs/{id}/field`) carries `reviewState` and a plain `reviewNote`.

Seed `23-crew-review.sql` (needs seed 22): three more finished jobs for the demonstration technician: one handed over on 10 Dec 2026 and still waiting (late), one accepted by the demonstration facilities leader, one sent back for rework (pictures do not show the work; the visit is back on site). The job finished in seed 22 stays waiting. Walk-through: sign in as `demo.facilities`, open Facilities, Crew review, accept the job waiting since 14 Dec, send the older one back with a reason; sign in at `/crew/sign-in` as the technician and open the job to see the property's note, add the missing pictures and hand it over again.

## 54e. Campus Crew turn crews (CRW5)

Rules: `Domain/CrewBatchRules.cs` (tests: `CrewBatchRulesTests.cs`). Starting values, all untuned: at most **12** units in a batch (`MaxUnits`), at most **8** units a day for one crew lead across batches (`LeadDayCapacity`), planned at most **14** days ahead (`PlanHorizonDays`), finished batches stay listed for **7** days (`RecentDays`).

| Case | Result |
| --- | --- |
| Turn at the batch's phase stage | readiness READY |
| Turn at an earlier stage (INSPECT is before REPAIR) | WAITING (not ready yet) |
| Turn already past the phase | PAST |
| Unit may join a batch for PAINT when its stage is INSPECT, REPAIR or PAINT | yes; CLEAN, FURNISH, SIGN_OFF, READY: no |
| Every unit done | batch COMPLETE |
| Any unit sent back (and not all done) | batch REWORK |
| Day passed, units pending | batch LATE |
| Day is the as-of day, else later | TODAY, then PLANNED |
| 1 of 3 units done | progress 33%; 2 of 3: 67% |
| Plan by a technician or invoice submitter | refused; only ADMIN, DISPATCHER, SUPERVISOR plan |
| Company suspended or expired | cannot plan and cannot mark |
| Units on two floors or two buildings | 422 (a batch is one floor of one building) |
| Lead already has 5 units that day, 4 more added | 409 (limit 8) |
| Unit marked DONE before the batch's day | 409; REWORK or PENDING allowed |
| REWORK without one of INCOMPLETE, QUALITY, PARTS_DELAY, NOT_READY, FAILED_INSPECTION | 422 |

Routes: `GET|POST /crew/batches` and `PUT /crew/batches/{batchId}/units/{turnId}` (`CREW.USE`; the person's own crew relationship, never a company or worker id; a technician sees only the batch they lead) and `GET /facilities/crew-batches` (`OPERATIONS.READ`, scope by `app.fnAllowedProperty`, no worker named). The SQL repeats the company, the property approval, the stage, the open-batch and one-floor checks and the lead's day inside one transaction. The turn board and the work orders are only read: a batch never moves a turn's stage.

Seed `24-crew-batches.sql` (needs seed 23): three batches for the demonstration company built from groups of at least two turns at one stage on one floor at its approved properties: one planned for 14 Dec 2026 with one unit done, one for 15 Dec, and one from 12 Dec with a unit done and a unit sent back for quality. Where the turn board holds no such group a batch is skipped, so the counts depend on the data.

Hand check: sign in as the demonstration dispatcher, plan a batch for PAINT with two units on one floor and a lead with a day free (the form offers only the candidates the server lists), then as the technician who leads it open Turns, Day schedule and rework and mark one unit done; the property's Crew review page then shows the batch with that unit done and the other waiting.

## 54f. Campus Crew performance (CRW6)

Calculator: `Metrics/CrewPerformance.cs` (tests: `CrewPerformanceTests.cs`). Starting values, all untuned (`CrewPerformanceParameters`): jobs offered in the last **90** days (`WindowDays`), a document ending within **30** days counts as expiring (`ExpiryWarnDays`), a company with fewer than **5** jobs is flagged as a small sample (`SmallSample`). Every ratio is a ratio of sums over the jobs in view; a measure with nothing to divide is UNAVAILABLE, never 0. These measures are not in the metric registry or the KPI dictionary yet: they carry their own CRW-001..007 codes and their basis sentence on every response.

| Code | Measure | Definition | Hand check |
| --- | --- | --- | --- |
| CRW-001 | Acceptance time | Average hours from the offer to the company accepting, over accepted jobs | Accepted after 4 h and 6 h (a declined job ignored): 5.0 hours over 2 jobs; no accepted job: UNAVAILABLE |
| CRW-002 | Decline rate | Declined over answered (accepted + declined) | 1 declined, 2 accepted, 1 still offered: 1 of 3 = 33.3% |
| CRW-003 | First-time fix | Accepted with no rework round over jobs the property has closed (accepted or rejected) | Accepted clean, accepted after 1 rework, rejected (3 closed), one with the latest decision REWORK (not closed): 1 of 3 = 33.3% |
| CRW-004 | Rework rate | Jobs sent back at least once over jobs reviewed | One clean, one sent back twice, one never reviewed: 1 of 2 = 50% |
| CRW-005 | Late finish | Visits finished after their booked day over visits handed over | Finished on the day, 1 day late, 3 days late (a declined job ignored): 2 of 3 = 66.7% |
| CRW-006 | Evidence completeness | Handed-over visits with all five checklist items and a before and an after sample picture over visits handed over | Complete, 4 checks, no after picture, no before picture: 1 of 4 = 25% |
| CRW-007 | Compliance expiry | Documents ended or ending within 30 days over documents on file | As of 14 Dec 2026: ended 1 Dec, ends 13 Jan, ends 14 Jan: 2 of 3 = 66.7% |

Ratio of sums: Alpha has 1 job finished 2 days late; Beta has 9 jobs, 1 of them 2 days late. The overall late finish is 2 of 10 = 20%, not the average of 100% and 11.1%.

Routes: `GET /analytics/crew/performance` (`OPERATIONS.READ`; every company at the properties in the person's scope, applied in SQL through `app.fnAllowedProperty`; no worker or resident named) and `GET /crew/performance` (`CREW.USE`; the person's own company only, and only for an administrator, dispatcher or supervisor, otherwise 403). Neither route takes a company id. Read-only: nothing here changes a job. Client: `CrewPerformanceCard` on Crew review and `CrewOwnPerformance` on the vendor's Me page, both drawn by `shared/ui/CrewScorecards.tsx`.

Hand check: as a property user open Facilities, Crew review and read the Crew performance card; each company's counts are the numerator and denominator shown. Sign in as the demonstration dispatcher and open Me: only your own company appears. Late finish uses the booked day, not a contract term; a visit sent back for rework has no finish until it is handed over again.

## 54g. Campus Crew rework above peers (CRW6b)

The seven CRW measures are now in `MetricRegistry` (domain FACILITIES, owner FACILITIES, certified by section 54f) with their dictionary entries and `ops.MetricDefinition` rows. Monitor OPS-006 (`Mycroft/Rules/CrewRework.cs`, evaluator `OPS006_CREW_REWORK`, Mycroft metric `CREW_REWORK_SHARE` on no dataset, linked to CRW-004; tests: `CrewReworkTests.cs`) compares each property with the scope. Starting values, all untuned: points above the scope's rework share MODERATE 15, HIGH 25, CRITICAL 40; at least **8** reviewed jobs for a property to be read; 2 clear readings to recover; window the last 90 days (`CrewPerformanceParameters.WindowDays`).

| Case | Hand check |
| --- | --- |
| Share above peers | A 12 of 20 reviewed jobs sent back, B 2 of 20, C 1 of 10: scope 15 of 50 = 30% (ratio of sums, not the mean of 60%, 10% and 10%). A is 30.0 points above, so HIGH; B and C are below and raise nothing |
| Too few reviewed | D has 7 reviewed jobs (under 8): not read and not in the scope share; never counted as 0% |
| No peers | One counted property alone: no finding |
| Rung at its value | 8 of 10 against 0 of 10: scope 40%, 40.0 points above, exactly CRITICAL |

A job counts as reviewed when any decision falls in the window, and as sent back when any of its decisions is REWORK. Evidence is counts only: no company, worker or job is named, and the finding says it does not say whose work or why. The monitor needs `OPERATIONS.READ`. Database step: seeds 01 and 13 and `02-verify.sql` (see 54h for the counts after CRW6c).

## 54h. Campus Crew monitors, chart and playbooks (CRW6c)

Monitors OPS-007 (CRW-001 acceptance hours), OPS-008 (CRW-002 declines), OPS-009 (CRW-003 first-time fix, lower is worse), OPS-010 (CRW-005 late finish), OPS-011 (CRW-006 evidence completeness, lower is worse) and OPS-012 (CRW-007 document expiry, over the documents of companies approved for the property through `app.VendorCoverage`) share one evaluator `OPS007_CREW_MEASURE` (`Mycroft/Rules/CrewMeasures.cs`; the rule code picks the measure; Mycroft metric `CREW_MEASURE_GAP`). Each compares a property with the scope's own ratio of sums over properties that reach the floor. All values are untuned: gap in points (hours for CRW-001) MODERATE/HIGH/CRITICAL 15/25/40 (6/12/24 hours); floors 10 answered offers, 6 documents, 8 records otherwise (8 accepted jobs for CRW-001); 2 clear readings; window 90 days. Evidence is counts and hours; no company or worker is named. Tests: `CrewMeasureTests.cs`.

| Case | Hand check |
| --- | --- |
| Decline above peers | A 12 of 20, B 2 of 20, C 1 of 10: scope 15 of 50 = 30%; A is 30.0 points above, HIGH |
| Lower is worse | First-time fix A 2 of 10, B 8 of 10: scope 50%; A is 30.0 points below, HIGH |
| Hours | A 180 h over 10 jobs, B 40 h over 10: scope 220 / 20 = 11.0; A 18.0 is 7.0 h above, MODERATE (not an average of 18 and 4) |
| Floor | A property under the floor is not read and not in the scope; one counted property has no peers |

Chart: widget `crew-rework-heat` on Facilities (Crew jobs reviewed by property: accepted first time and sent back, counts) carries CRW-004, so the measure page, Winston, OPS-006 findings and Suggest next steps attach to it. It reads the person's whole scope or one property; with a region, market or campus filter it is left off because crew jobs are not filtered that way. Playbooks (`CREW_REWORK`, seed 14: what the jobs were sent back for, whether the brief was clear, properties too small to compare) use the same cohort as OPS-006: rework share against the scope's ratio of sums, minimum 8 reviewed jobs (untuned). Hand check: A 12 of 20, B 2 of 20, C 1 of 10, D 7 of 7 (excluded): scope 30%, A has 6 more sent back than 30% of 20 would give. No outcome check: `CanWatch` stays pace-gap only, and the page says so. A suggestion is never a finding about whose work or why.

Database step: seeds 01, 13 and 14 and `02-verify.sql` (40 monitors, 19 first versions, 17 Mycroft metrics).

## 55. Campus Leasing public content and lead capture (LSG1)

Anonymous, rate limited routes under `/api/v1/leasing/public`: `GET /properties`, `GET /properties/{propertyId}`, `GET /lead-challenge`, `POST /leads` (`Domain/LeasingLeadRules.cs` pure, `Data/LeasingPublicStore.cs`, `Services/LeasingPublicService.cs`, `Endpoints/LeasingPublicEndpoints.cs`; tables `app.LeasingListing`, `app.LeasingAmenity`, `app.LeasingLead`; seed `25-leasing-content.sql`; client `features/constituent/ui/LeasingBrowse.tsx`, `domain/leasingBrowse.ts`; tests `LeasingLeadRulesTests.cs`, `leasingBrowse.test.ts`). A listing is words, amenity codes (13, fixed) and floor plan shapes (name, bedrooms, bathrooms, beds per unit). No rent, no availability, no count of units and no revenue assumption is returned (those are LSG2, with an "as of"). Starting values, all untuned: at least 3 seconds and at most 30 minutes between the challenge and the submit; 5 leads a day for one email address; the same email and property within 90 days is the same lead. The consent wording (`LSG-CONSENT-1`) is a demonstration text and needs a human read before real use (decision D10).

| Case | Hand check |
| --- | --- |
| Complete lead | Name, valid email, follow-up EMAIL, term FALL_2027 or FLEXIBLE or none, consent ticked at the current version: accepted |
| Call chosen | PHONE with no number is refused; "+1 (555) 010-2030" has 11 digits and passes; "12" is refused |
| Consent | Unticked, or ticked at another version, is refused: silence is never agreement |
| Too quick | A token younger than 3 seconds, a filled hidden field, a token signed with another key, a missing token and one older than 30 minutes are all refused |
| Duplicate | Dana asks about Maple Row twice in a day: one lead, `RepeatCount` 1, and the visitor sees the same words both times, so the form never reveals whether an address was seen before |
| Daily cap | Five leads from one email in 24 hours across properties; the sixth is 429 |

Nothing is sent: the receipt says so. The audit record names the lead's public id, the property's public id and the follow-up choice, never the name, email or phone. Database step: `01-schema.sql` again, then seed 25 (16 listings, 13 amenity codes in use, no lead). Hand check: open Campus Leasing without signing in, search "Maple", filter by Pool and 2 bedrooms, open the property, wait a few seconds, leave an interest and read the receipt.

## 56. Campus Leasing availability and rent (LSG2)

`Domain/LeasingAvailabilityRules.cs` (pure), `LeasingPublicStore.AvailabilityAsync` (read-only SQL, no new table), `LeasingPublicService`; the public routes of section 55 now return `availabilityStatus` on each property and `availability` on a property's detail. Open beds for a floor plan are rentable beds (active, rentable units) less beds on executed leases (executed on or before the clock's date, not cancelled or offered) for the Fall term of the year after the one in progress. Rent is the latest `dw.FactRateCard` row in force on or before the clock's date. **Untuned:** `FewBedsMax` 3 and `RecentDays` 35.

| Case | Hand check |
| --- | --- |
| Open beds | 40 rentable, 31 signed: 9 open, status OPEN. 40 and 40: 0, NONE. 40 and 45 (more signed than rentable): 0, never negative |
| Bands | 0 NONE; 1 to 3 FEW; 4 or more OPEN |
| Unknown is not none | A plan with no beds on record, or a property with no count on or before today, has no count and status UNKNOWN; it is never shown as 0 open |
| Freshness | Count 35 days old is RECENT; 36 days is OLDER (shown, labelled possibly out of date); none, or one dated after today, is NO_COUNT (no counts shown) |
| Property status | Best known plan (OPEN, then FEW); NONE only when every plan is NONE; any UNKNOWN plan with no OPEN or FEW gives UNKNOWN |
| Next step | OPEN or FEW: ASK a person. NONE or UNKNOWN: ask about the waitlist (the same lead, a different heading) |
| Rent | Shown per bed per month only when positive and in force; otherwise "Price on request". It is the rate card alone: never added to fees, deposits, utilities or offers, so no all-in price exists |

Never read or returned: occupancy percentage, leasing pace, concessions, market comparisons, targets, or any revenue figure. Lease counts share the pricing page's basis except that a lease is counted once per floor plan it touches, so the pricing page's last-year signed count can differ on a lease that spans floor plans. Database step: none (no schema or seed change). `dotnet test` runs `LeasingAvailabilityRulesTests`.

## 57. Campus Leasing approved answers and the hand-off to a person (LSG3)

Anonymous, rate limited routes: `GET /api/v1/leasing/public/answers` and `POST /api/v1/leasing/public/questions` (`Domain/LeasingAnswerRules.cs` pure, `LeasingPublicStore.AddQuestionAsync`, `LeasingPublicService`; table `app.LeasingQuestion`; client `features/constituent/ui/LeasingAsk.tsx`, `domain/leasingAsk.ts`; tests `LeasingAnswerRulesTests.cs`, `leasingAsk.test.ts`). The 14 answers are fixed text under version `LSG-ANSWERS-1`: nothing is generated, nothing reads the database, so an answer cannot drift from the pages. A test fails if an answer holds a promising word (guarantee, discount, free rent, special offer, locked in and so on). The place for a Hudson-derived prospect assistant is named (`assistantAvailable` false) and stays off: it is a follow-up request. **Untuned:** 300 characters for the note, 5 questions a day for one email address.

| Case | Hand check |
| --- | --- |
| Complete question | Topic RENT, note "Is there a quiet floor?", name, valid email, follow-up EMAIL, consent at `LSG-CONSENT-1`: accepted. The note may be empty |
| Topic | Must be one of FLOOR_PLANS, AMENITIES, RENT, AVAILABILITY, TOURS, APPLYING, LEASE, ACCESSIBILITY, OTHER; empty or another code is refused |
| Note | 300 characters pass, 301 are refused; an email address or a control character in it is refused (contact belongs in the contact fields) |
| Contact and consent | The same rules as a lead (section 55): call needs a number, consent at the current version |
| Same bot check | The lead form's token, held at least 3 seconds, hidden field empty |
| Daily cap | Five questions from one email in 24 hours across properties; the sixth is 429 |
| Property | Optional; when given it must be a published listing of an active property, otherwise 404 |

No reply time is promised and nothing is sent: the receipt says so. A question is its own record and is never merged with a lead or another question. The audit record names the question's public id, the property's public id, the topic and the follow-up choice, never the name, email, phone or note. Database step: `01-schema.sql` again (adds `app.LeasingQuestion`, no seed). Hand check: open Campus Leasing, Ask, type "rent", read two answers, choose Ask a person, wait a few seconds, send a question with a note, and read the receipt.

## 58. Campus Leasing staffed tours (LSG4)

Anonymous, rate limited routes under `/api/v1/leasing/public/`: `GET properties/{id}/tour-slots`, `POST tours`, `POST tours/{reference}/find`, `/reschedule` and `/cancel` (`Domain/LeasingTourRules.cs` pure, `LeasingPublicStore` tour methods, `LeasingPublicService`; tables `app.LeasingTourWindow` and `app.LeasingTourBooking`; seed 26; client `features/constituent/ui/LeasingTour.tsx`, `domain/leasingTour.ts`; tests `LeasingTourRulesTests.cs`, `leasingTour.test.ts`). **Untuned:** 14 days ahead, earliest tomorrow, 30-minute tours, 3 bookings a day for one email address (cancelled ones count), 2 reschedules.

Cases below use Monday 1 February 2027 as the clock's date.

| Case | Hand check |
| --- | --- |
| Weekday | Monday 1 Feb is 1, Saturday 6 Feb is 6, Sunday 7 Feb is 7 |
| Range | Windows on all seven days with one place each give 14 times, from Tue 2 Feb to Mon 15 Feb; today is never offered |
| One window | A Tuesday window at 10:00 and 14:00 offers only Tuesdays, 10:00 before 14:00 |
| Places | A Tuesday 10:00 window of 2 places with 1 booked offers Tue 2 Feb with 1 place left; with 2 booked that time is not offered and the next is Tue 9 Feb |
| No window | A property with none offers no times, and the page offers a person (S-004 in the seed) |
| Time | "10:00" and "09:30" are valid; "24:00", "9:30", "10:00:00" and empty are not. Labels: 10:00 is "10:00 am", 14:30 is "2:30 pm" |
| Booking fields | Contact, follow-up and consent are the lead rules (section 55); a missing or unreadable time is refused as "slot" |
| Reminders | EMAIL for Tue 2 Feb at 10:00: "The day before, Mon 1 Feb" and "Two hours before, at 8:00 am on Tue 2 Feb", both by email. NONE gives none. A 01:00 tour has only the day-before note |
| Change | Only BOOKED and only before the tour's day: a tour on Tue 2 Feb can change on Mon 1 Feb, one on Mon 1 Feb cannot. CANCELLED, ATTENDED and NO_SHOW cannot |
| Passed | BOOKED on 30 Jan reads PAST ("the time has passed. A person records whether it took place"); it is never turned into a no-show by the clock |
| Limits | Reschedules left: 2, then 0 (never below 0). The fourth booking from one email in 24 hours is 429 |
| Same words | A wrong reference or a wrong email answers the same 404, so a reference alone reveals nothing |
| Full | Two people choose the last place together: one booking is kept, the other gets 409 "no longer open" (serializable transaction) |

Nothing is sent: reminders are shown and not stored. The audit record names the booking's public id, the property's public id, the date, the time and the follow-up choice, never the name, email or phone. Database step: `01-schema.sql` again (adds `app.LeasingTourWindow` and `app.LeasingTourBooking`), then seed 26 (windows for 15 properties, none for S-004, two properties with a 16:00 window; no booking). Hand check: open Campus Leasing, Tour, choose Maple Row, pick a time, wait a few seconds, book, keep the reference, then Change or cancel a booking with the reference and email, move it, and cancel it; choose Copperfield House and read the fallback.

## 59. Campus Leasing prospect, application hand-off and Campus Living invitation (LSG5)

Signed-in routes under `/api/v1/leasing/me/` (all `LEASING.USE`, "me" is the token): `GET prospect`, `POST verification`, `POST verification/confirm`, `PUT contact`, `PUT|DELETE saved/{propertyId}`, `POST application`, `POST application/{applicationId}/report` (`Domain/LeasingProspectRules.cs` pure, `Data/LeasingProspectStore.cs`, `Services/LeasingProspectService.cs`). Tables `app.LeasingProspectProfile`, `LeasingVerification`, `LeasingSavedPlace`, `LeasingHandoff`, `LeasingLivingInvitation`; seed `27-leasing-prospect.sql` (one earlier lead made with the demonstration prospect's own email). Untuned starting values: code life 15 minutes, 5 wrong tries a code, 5 codes a channel a day, 5 saved places, one open application.

| Case | Hand check |
| --- | --- |
| Code | Six digits; "12345", "12a456" and empty are refused (400, field `code`). Only a SHA-256 of person, channel and code is stored |
| Wrong code | The fifth wrong try retires that code (409); a new code can be asked for. A code older than 15 minutes answers 409 |
| Daily limit | The sixth code for one channel in 24 hours is 429 |
| Verified first | Saving contact choices, saving a place and handing off all answer 409 "Verify your email address first" until the email is verified |
| Linking | Before verification the page shows no lead. After it, every lead made with the same email (case-insensitive) is shown with its property, date, follow-up choice and consent wording version. The lead is not changed |
| Contact | Consent at `LSG-CONSENT-1` is required; PHONE needs a number of 7 to 15 digits. A changed number clears its verification |
| Places | Saving the same place twice keeps one; the sixth place is 409; removing one not saved changes nothing |
| Hand-off | Needs verified email, choices saved at the current wording and a published property. A second open hand-off is 409. Source is the oldest linked lead's source (seed: PUBLIC_SITE), else DIRECT |
| Report | HANDED_OFF may report IN_REVIEW, LEASE_SIGNED or WITHDRAWN; IN_REVIEW may report LEASE_SIGNED or WITHDRAWN; LEASE_SIGNED and WITHDRAWN cannot move (409). Someone else's application answers 404 |
| Invitation | LEASE_SIGNED issues one code `LIV-` plus eight characters in the same transaction, carrying first name, property and source. No resident account, lease or resident record is created |
| Reference | The id `abcdef01-...` gives `SIM-APP-ABCDEF01` and `LIV-ABCDEF01` |

Nothing is sent: the verification message is returned on screen and says so. Audit records the channel, follow-up choice, consent version, property public id, source and status, never the code, email or phone. Database step: `01-schema.sql` again, then `seed/27-leasing-prospect.sql`, without a drop.

## 60. Campus Leasing funnel measures and staff records (LSG6)

`GET /api/v1/analytics/leasing/prospect-funnel` (`LEASING.READ`) answers the funnel overall and per property at the properties the caller can see; `GET /leasing/funnel/work`, `POST /leasing/funnel/leads/{leadId}/contacted` and `POST /leasing/funnel/tours/{bookingId}/outcome` need `LEASING.MANAGE` (`Metrics/LeasingFunnel.cs` and `Domain/LeasingFunnelRules.cs` pure; `Data/LeasingFunnelStore.cs`, `Services/LeasingFunnelService.cs`, `Endpoints/LeasingFunnelEndpoints.cs`). The measures have no registry metric code (they read the prospect side's own records, not the warehouse); their codes LPF-001..007 belong to this feature. Window 90 days, response time 24 hours and small sample 10 leads are **untuned** starting values (`LeasingFunnelParameters`). Every ratio is a ratio of sums over the scope's facts; a measure with nothing to divide is UNAVAILABLE and shows "No data", never 0.

| Measure | Numerator over denominator | Hand check |
| --- | --- | --- |
| LPF-001 Lead response | Leads marked contacted within 24 hours of arrival, over leads that were answered or whose 24 hours are up | Leads made 48 h ago answered after 2 h, 100 h ago answered after 30 h, 48 h ago unanswered, 2 h ago unanswered: 1 of 3 = 33.3%. A lead answered at exactly 24 h is in time |
| LPF-002 Lead to tour | Leads with a staffed tour booked (not cancelled) at the same property, with the same email, made after the lead arrived, over leads | 2 of 4 = 50.0% |
| LPF-003 Lead to application | Leads whose verified email later handed an application off at the same property, over leads | 1 of 4 = 25.0% |
| LPF-004 Tour to application | Attended tours followed by a hand-off for the same email and property, over attended tours | ATTENDED with, ATTENDED without, NO_SHOW with, BOOKED: 1 of 2 = 50.0% |
| LPF-005 Tour no-show | NO_SHOW over tours with an outcome recorded (BOOKED ones are left out) | ATTENDED, ATTENDED, NO_SHOW, BOOKED: 1 of 3 = 33.3% |
| LPF-006 Duplicate rate | Repeat submissions merged into a lead, over leads plus repeats | Repeats 0, 1, 2 on three leads: 3 of 6 = 50.0% |
| LPF-007 Availability freshness | Published properties whose latest property count is RECENT (35 days, section 56), over published properties | 2 of 3 = 66.7%. This is freshness, not accuracy: nothing records how many beds were truly open, so availability accuracy is **not built** |

Staff records: a NEW lead becomes CONTACTED once (a second try is 409), recording `ContactedAtUtc` from the clock; a BOOKED tour on or after its day becomes ATTENDED or NO_SHOW once (an earlier day, a recorded or a cancelled tour is 409). A lead or tour outside the person's scope answers 404. Nothing is ever decided by the clock: a passed tour stays "waiting" until a person records it. The waiting list shows first name, property, date and follow-up choice, never an email address or number. Audit records name the public id and the code only.

Seed `28-leasing-funnel.sql` (three properties, eighteen leads over 55 days, dates relative to the database clock when it runs; the newest lead of each property is exactly one day old, so it is already past the 24 hours): property 1 has 6 leads (3 answered in time at 2, 5 and 3 hours, 1 late at 30 hours, 2 never answered), property 2 has 6 (2 in time at 4 and 6 hours, 2 late at 26 and 50 hours, 2 never answered) and property 3 has 6 (5 in time at 1, 2, 3, 2 and 8 hours, 1 never answered). Overall hand check, whatever the run date: LPF-001 10 of 18 = 55.6%; LPF-006 3 repeats (leads 1.3 once, 2.2 twice) over 18 + 3 = 14.3%; 12 tours were booked, one cancelled, so LPF-002 counts 11 of 18 leads = 61.1%; 7 attended, 3 no-show and 1 booked and unrecorded, so LPF-005 is 3 of 10 = 30.0% and one tour shows in the waiting list; the never-answered leads (6) are the waiting leads. No hand-off is seeded, so LPF-003 reads 0 of 18 and LPF-004 0 of 7 (0.0%) until the demonstration's own prospect hands one off. Database step: `01-schema.sql` again (adds `app.LeasingLead.ContactedAtUtc` and, from LSG7, `app.LeasingQuestion.AnsweredAtUtc`), then `seed/28-leasing-funnel.sql`, without a drop. The seed's history part runs once: a database that already ran it before LSG7 has no seeded questions until a reset.

**LSG7 additions.** `POST /leasing/funnel/questions/{questionId}/answered` (`LEASING.MANAGE`) marks a NEW question ANSWERED once and records `AnsweredAtUtc` (a second try is 409; a question outside the scope, or one with no property, is 404; audited with the public id). The waiting list now lists up to 20 questions (first name, topic label, the short plain-words note and follow-up choice; never an address or number) and `questionsWaiting`. **LPF-008 Question response** = questions answered within 24 hours, over questions that were answered or whose 24 hours are up (same rule as LPF-001, a ratio of sums; untuned). Hand check: questions asked 48 h ago answered after 3 h, 100 h ago answered after 30 h, 48 h ago unanswered, 2 h ago unanswered: 1 of 3 = 33.3%. Questions are not leads, so they are not in LPF-001..006. Seed: nine questions (three a property over 25 days): answered in time at 3, 5, 2 and 4 hours, one answered late at 40 hours, three unanswered and past 24 hours, one asked today and unanswered (left out). Overall LPF-008 = 4 of 8 = 50.0%; four questions show as waiting. Availability accuracy, Mycroft monitors and exception rules for LPF-001..008 remain unbuilt.

## 61. Campus Connect agreements and entitlements (CON1)

`GET /api/v1/connect/agreements` (`CONNECT.USE`) answers the signed-in partner person's own organization through their own connect relationship (optional `relationshipId`, a public id, narrows it; one not held is 404). `GET /admin/connect/agreements`, `POST /admin/connect/agreements/{agreementId}/status` and `POST .../review` need `ADMIN.ACCESS` and are audited. `Domain/ConnectRules.cs` is pure; review due soon (30 days) and the review interval (180 days) are **untuned** starting values. There is no ratio or metric here; the rules are state and permission checks.

| Rule | Hand check (today 14 Dec 2026) |
| --- | --- |
| Hand-set SUSPENDED | Suspended whatever the dates say |
| Ended | An entitlement end date or the partnership agreement's own end date before today: ENDED. Ending today is still in force |
| Review overdue | Next review 13 Dec 2026: REVIEW_OVERDUE, no access. 14 Dec 2026 to 13 Jan 2027: REVIEW_DUE, still in force. 14 Jan 2027 or later: ACTIVE |
| In force | ACTIVE and REVIEW_DUE only. Entitlements and projects are returned empty otherwise, with a plain reason |
| Pairs | Every product can be VIEWed; COMMENT on scorecard, report package, obligations, milestones and evidence room; SUBMIT_EVIDENCE on obligations, milestones and evidence room |
| Roles | DIRECTOR sees every product the agreement permits; FACILITIES sees milestones, evidence room, resource links and emergency notices only |
| Review | Records the time and reviewer and sets the next review 180 days after today; returns the directory |

Seed `29-connect-agreements.sql` (dates relative to the database clock when it runs): the demonstration housing office has P3-JUNIPER (in force, next review 150 days ahead, 12 entitlements across all eight products at the property level) P3-SUMMIT (next review 20 days ago, so REVIEW_OVERDUE and nothing shown; five entitlement rows over four products; project PRJ-C004) and P3-CEDAR (in force, next review 90 days ahead, three entitlement rows: property summary, obligations to view and emergency notices, so no scorecard, reports, evidence room or evidence submission; a limited agreement that shows with no administrator step). Sign in as the director: P3-JUNIPER in force with eight products, P3-CEDAR in force with property summary, obligations and emergency notices only, and one showing "The access review for this agreement is overdue" and no products. As the facilities representative: P3-JUNIPER shows milestones, evidence room, resource links and emergency notices only. As the administrator: record a review on P3-SUMMIT and it moves to ACTIVE and shows four products to the director (property summary, milestones, evidence room, emergency notices) and three to the facilities representative (milestones, evidence room, emergency notices). The partnership agreements and the Insights Partnerships screens are not changed. Database step: `01-schema.sql` again (adds three `app` tables), then `seed/29-connect-agreements.sql`, without a drop.

## 62. Campus Connect property summary and small-number suppression (CON2)

`GET /api/v1/connect/agreements/{agreementId}/summary` (`CONNECT.USE`, optional `relationshipId`) gives the signed-in partner person the bed counts of the property under one of their own organization's agreements. It is refused (403) unless access is in force, the agreement permits PROPERTY_SUMMARY with VIEW and the person's role may see it (a facilities representative may not); an agreement of another organization is 404. `Domain/ConnectSuppression.cs` is pure. The floor of 5 is an **untuned** starting value. Totals come from `sem.fnOccupancyInventoryAsOf` (latest snapshot on or before today); buildings (only at the PROPERTY level) are counted from lease records, so they can differ slightly from the totals. Leased occupancy is leased over rentable (a ratio of sums).

| Rentable | Leased | Shown |
| --- | --- | --- |
| 4 | 4 | Nothing (group smaller than 5) |
| 100 | 3 | Rentable 100 only (leased, vacant and ratio hidden) |
| 100 | 97 | Rentable 100 only (3 vacant is small) |
| 100 | 100 | Rentable 100 only (0 vacant gives the leased count away) |
| 10 | 5 | All shown (5 and 5 meet the floor), 50% |
| 200 | 150 | 200, 150, 50, 75% |

Secondary suppression: buildings (100, 80), (60, 2), (50, 20) with the total's leased count shown. The second building's leased count is hidden, and so is the visible one with the fewest leased beds (50, 20), so it cannot be found by subtraction. With two hidden buildings, or a hidden total, nothing more is hidden.

Walk-through (after the CON1 steps; no new schema or seed): sign in as the housing director, open Me. P3-JUNIPER (in force) shows a Property summary with rentable, leased and vacant beds, the occupancy and a building table; P3-SUMMIT (review overdue) shows no summary. As the facilities representative no summary appears. As the administrator, record a review on P3-SUMMIT and it gains a summary if its entitlements include one. The contracts carry counts only; a test fails if a property name suggests a resident, email, conduct or wellness field.

## 63. Campus Connect scorecard and reporting packages (CON3)

`GET /api/v1/connect/agreements/{agreementId}/scorecard` and `/packages` (`CONNECT.USE`, optional `relationshipId`) give a partner person the agreed measures and the approved reporting packages of one of their own agreements, under the same checks as the CON2 summary (access in force, the agreement permits the product for VIEW, the role may see it; 403 otherwise, 404 for another organization's agreement). Campus staff use `GET|POST /connect/packages` and `POST /connect/packages/{packageId}/submit|approve|reject` (`PARTNER.READ` plus the agreement grant through `app.fnAllowedAgreement`; approve and reject also `REPORTS.APPROVE`). Measures are RENTABLE_BEDS, LEASED_BEDS, VACANT_BEDS and LEASED_OCCUPANCY, each with a definition and a source note; the refresh date is the operating snapshot date. A package stores its measures when it is made, already through the CON2 suppression rule (`ConnectScorecard.Compute`, which reuses `ConnectSuppression.Apply`). The suppression floor (5) is untuned.

| Rentable | Leased | Scorecard shows |
| --- | --- | --- |
| none | none | all four NO_DATA (never 0) |
| 4 | 4 | rentable, leased, vacant, occupancy all SUPPRESSED (a group under 5 shows nothing; the rule hides the rentable count too) |
| 100 | 3 | rentable 100; leased, vacant, occupancy SUPPRESSED |
| 200 | 150 | 200, 150, 50, 0.75 |

| Package rule | Hand check |
| --- | --- |
| Status | DRAFT, then PENDING_APPROVAL on submit, then APPROVED or REJECTED. A rejected package can be submitted again (its decision is cleared). Statuses and the self-decision rule are `ReportApproval` |
| Partner sees | APPROVED packages only. A draft, a waiting one and a rejected one never appear, and nobody is named |
| Frozen | The figures and the as-of date are stored when the package is made. A later change to the data never alters an approved package |
| Approval | Needs `REPORTS.APPROVE` and someone other than the author (403 otherwise); 409 when the package is not waiting. The decision note (at most 200 plain characters) is for staff and never reaches a partner |
| Making one | Needs the agreement in force and REPORT_PACKAGE VIEW permitted (409 otherwise); title 1 to 120 plain characters, no angle brackets; 404 outside the staff user's agreement grants |
| Access stops | If the agreement is suspended, ended or its review is overdue, the partner sees no scorecard and no package, approved or not. Approval stays recorded |
| Audit | CONNECT_PACKAGE_CREATED, _SUBMITTED, _APPROVED, _REJECTED, with codes only |

Seed `30-connect-packages.sql`: P3-JUNIPER gets "Fall quarter-start scorecard" (APPROVED about 31 days ago, 480 rentable, 441 leased, 39 vacant, 0.9188) and "Month-end scorecard" (PENDING_APPROVAL), made by one demonstration staff account and decided by another. The figures are illustrative and frozen.

Walk-through (after the schema re-run, seeds 29 and 30, and the `dotnet` run): sign in as the housing director, open Me. P3-JUNIPER shows a Scorecard (live) and Reporting packages (one approved package, not the waiting one). P3-SUMMIT shows neither (review overdue). As the facilities representative neither appears. As an Insights staff account with `PARTNER.READ` open Partners: the Campus Connect packages section lists P3-JUNIPER with both packages. Make a package (draft), submit it, then sign in as a different account with `REPORTS.APPROVE` and approve it: it then appears for the housing director. The author sees "Someone other than the author approves this" and no Approve button.

## 64. Campus Connect obligations, evidence and records (CON4)

`GET /api/v1/connect/agreements/{agreementId}/obligations` (`CONNECT.USE`, optional `relationshipId`) gives a partner person the register, calendar and shared records of one of their own agreements, under the same checks as CON2 and CON3 but for the OBLIGATIONS product (access in force, the agreement permits VIEW, the role may see it: a housing director does, a facilities representative does not). `POST .../obligations/{obligationCode}/evidence` needs SUBMIT_EVIDENCE as well. Campus staff use `GET /connect/obligations`, `POST /connect/evidence/{id}/accept|return`, `POST /connect/records` and `POST /connect/records/{id}/done` (`PARTNER.READ` plus the agreement grant through `app.fnAllowedAgreement`). Obligations are read from `dw.FactPartnershipObligation` and never written. Starting value: due soon is within 14 days (`ConnectObligationRules.DueSoonDays`, untuned).

| Rule | Hand check |
| --- | --- |
| Complete | Status and evidence both COMPLETE or ACCEPTED in the warehouse (P3-001). Accepted submissions are shown beside the obligation and do not complete it |
| Timing | DONE when complete (or a record is done); OVERDUE when due before the as-of date; DUE_SOON within 14 days (inclusive); otherwise UPCOMING |
| Evidence | A title (1 to 120 plain characters) and a reference code (3 to 40 characters; letters, digits, dot, dash, underscore; starts with a letter or digit; never a link or a file). 404 for an obligation the agreement does not have; 409 when the obligation is complete or a submission is already waiting (checked under a lock) |
| Review | Staff accept a waiting submission, or send it back with one of NOT_READABLE, WRONG_ITEM, INCOMPLETE, OUT_OF_DATE (422 without one). The partner reads the fixed sentence, never staff text. 409 when it is no longer waiting |
| Records | MINUTES, DECISION or REMEDIATION, owned by CAMPUS or PARTNER, optional obligation code of the same agreement (404 otherwise), optional due date, optional note of at most 200 plain characters with no email address or link. Only while access is in force and obligations are permitted (409 otherwise) |
| Calendar | Every incomplete obligation and every open record with a due date, soonest first |
| Counts | total, complete, overdue, due soon, evidence waiting for review, open records |
| Audit | CONNECT_EVIDENCE_SUBMITTED, _ACCEPTED, _RETURNED, CONNECT_RECORD_CREATED, _DONE, with codes only. No person is named to a partner |

Seed `31-connect-obligations.sql`: P3-JUNIPER has evidence waiting for review on P3-JUNIPER-RPT (DOC-RPT-2026-Q4), evidence sent back as INCOMPLETE on P3-JUNIPER-CAP (DOC-CAP-2026-01), minutes and a decision (done, owned by Campus) and an open remediation step owned by the partner, due in 10 days. Hand check at an as-of date of 14 December 2026 with the seeded obligations: P3-JUNIPER-Q3 (due 31 October, complete) is DONE; P3-JUNIPER-RPT (due 31 January 2027, in progress) is UPCOMING; P3-JUNIPER-CAP (due 31 March 2027) is UPCOMING. Counts: 3 total, 1 complete, 0 overdue, 0 due soon, 1 waiting for review, 1 open record.

Walk-through (after the schema re-run, seed 31 and the `dotnet` run): sign in as the housing director, open Me. P3-JUNIPER shows Obligations with a calendar, the submitted and returned evidence, the three records and a Submit evidence form on each obligation that is not complete and has nothing waiting. P3-SUMMIT shows nothing (review overdue). As the facilities representative no obligations show. As an Insights staff account with `PARTNER.READ` open Partners: Obligations for Campus Connect lists the waiting submission with Accept and Send back (choose a reason), the records with Mark done, and a form to add a record.

## 65. Campus Connect links and relayed emergency notices (CON5)

`GET /api/v1/living/connect` (`LIVING.USE`) and `GET /api/v1/family/connect` (`FAMILY.USE`, optional `relationshipId`) give a resident or a family member the approved links and the active relayed emergency notices of the partner agreements at their own property. Staff use `GET /connect/relay`, `POST /connect/links`, `.../links/{id}/approve|withdraw`, `POST /connect/notices` and `.../notices/{id}/clear` (`PARTNER.READ` through `app.fnAllowedAgreement`; approving also needs `REPORTS.APPROVE`). Starting values are untuned: current within 6 hours of the relay, longest life 72 hours, clock skew 5 minutes.

| Rule | Hand check |
| --- | --- |
| What is shown | Only from an agreement whose access is in force (ACTIVE or REVIEW_DUE) and that permits RESOURCE_LINKS VIEW (links) or EMERGENCY_RELAY VIEW (notices). A suspended, ended or review-overdue agreement shows nothing |
| Link address | Absolute https; at most 300 characters; no spaces; no user name or password; default port only; a DNS name with a dot (no IP address, no localhost). 422 otherwise. Host is shown beside the link |
| Link title and kind | Title 1 to 80 plain characters; kind RESOURCE or CALENDAR |
| Link approval | A link starts DRAFT and is not shown. A second person (not the one who added it, with `REPORTS.APPROVE`) approves it; the same person gets 409. Only DRAFT can be approved. Withdraw works on DRAFT or APPROVED. The same address twice on one agreement (not withdrawn) is 409 |
| Notice | Category CLOSURE, WEATHER, SAFETY or OUTAGE; source UNIVERSITY_ALERT, CITY_ALERT or PROPERTY_OPS; the source's own wording 1 to 200 characters with no email address or link; the source's issue time (not more than 5 minutes ahead, not older than 72 hours); an optional end time after the issue time and within 72 hours of it. The relay time is the server's |
| Shown notice | ACTIVE, issued, and before its end (no end time means 72 hours after the issue). Newest issue first |
| Freshness | CURRENT when the relay is at most 6 hours old, else EARLIER with "Relayed earlier. Check the source for the latest." Worked out on read |
| Audience | An emergency contact in Campus Family sees notices and no links; every other relationship sees both. A resident or family member with no property, or an agreement with nothing shared, gets empty lists (not an error) |
| Audit | CONNECT_LINK_ADDED (kind), _APPROVED, _WITHDRAWN, CONNECT_NOTICE_RELAYED (category and source), _CLEARED. No wording is stored in the audit trail |
| No identifiers | The shown contracts carry public ids, the source's name, times and words only: no organization, person, or internal key |

Seed `32-connect-relay.sql`: adds the partnership agreement P3-EASTGATE at E-001 (where the demonstration residents and family live; one report obligation) with a Connect agreement permitting RESOURCE_LINKS and EMERGENCY_RELAY, and the same partnership grants as P3-JUNIPER. Three approved links (housing contacts, dining, the move-in and term calendar), one DRAFT (campus shuttle) added by `demo.partner`, and two relayed notices: a WEATHER notice from the university alert system issued 3 hours ago and relayed 2 hours ago (CURRENT, ends in 45 hours) and an OUTAGE notice from property operations issued 26 hours ago and relayed 25 hours ago (EARLIER, ends in 22 hours).

Walk-through (after the schema re-run, seed 32 and the `dotnet` run): sign in to Campus Living as the daily resident. Home shows "Emergency notices passed on" (two notices, the first marked "Relayed recently", the second "Relayed earlier. Check the source for the latest.") and "Links from your university" (three links). Sign in to Campus Family as the guarantor: Building notices shows the same two blocks above the property's own notices. As `demo.partner` open Partners: P3-EASTGATE lists the draft link with no Approve button (you added it); as `demo.legal` Approve appears and approving shows it to residents. Clear a notice and it disappears from Home.


## 66. Campus Connect evidence room, comments and audit (CON6)

`GET /api/v1/connect/agreements/{agreementId}/evidence-room` and `POST .../packages/{packageId}/comments` (`CONNECT.USE`, optional `relationshipId`) give a partner person the approved packages of their own agreement with comments and Campus replies, and the evidence Campus accepted. Staff use `GET /connect/audit` and `POST /connect/comments/{commentId}/reply` (`PARTNER.READ` through `app.fnAllowedAgreement`); the periodic access review is recorded by the platform administrator through the CON1 route `POST /admin/connect/agreements/{id}/review`. Starting values are untuned: 3 comments waiting per package, a 30-day audit window, 20 recent events per agreement.

| Rule | Hand check |
| --- | --- |
| Who opens the room | Access in force (ACTIVE or REVIEW_DUE), the agreement permits EVIDENCE_ROOM VIEW and the role may see it (director and facilities). Otherwise 403; another organization's agreement is 404 |
| What it shows | Packages only if the agreement also permits REPORT_PACKAGE VIEW and the role may see it; always the accepted evidence (title, reference code, obligation, date). Drafts and packages waiting for approval never appear. No person is named; a partner comment reads "Your organization", a reply "Campus" |
| Comment | Needs EVIDENCE_ROOM COMMENT. Required, at most 200 characters, no email address or link (422). 404 for a package that is not an approved one of that agreement. 409 when 3 of the person's organization's comments on that package still have no reply |
| Reply | One Campus reply per partner comment (409 for a second, or for replying to a reply); 404 outside the staff user's grants. Same note rule |
| Access trail | Opening the room (ROOM_OPENED) and adding a comment (COMMENT_ADDED) each write one event with the partner role and the time; never what was read, never a name |
| Audit | Per agreement: review standing (days to or since the next review), publications (approved packages with approver name and partner comment count; staff only), comments waiting, last-30-day counts and up to 20 recent events |
| Audit rows | CONNECT_COMMENT_ADDED (agreement code), CONNECT_COMMENT_ANSWERED. No wording is stored in the audit trail |

Seed `33-connect-room.sql`: on P3-JUNIPER's approved "Fall quarter-start scorecard", a partner comment 20 days ago with a Campus reply 19 days ago, a second partner comment 2 days ago with no reply, and four events (two openings, two comments). Walk-through (after the schema re-run, seed 33 and the `dotnet` run): as `demo.connect.director` open Me, then the P3-JUNIPER Evidence room: the package shows one answered thread and one waiting comment; add a note and it appears as "Your organization". As `demo.partner` open Partners: the audit shows 1 comment waiting, a trail of 4 events, and the review 150 days away; reply and the waiting count falls to 0. P3-SUMMIT (review overdue) shows nothing to its partner.

## 67. SQL design review D1 and D2 (indexes, scope function, date filters)

Source: `docs/sql-design-review.md`. These changes must not change any result, only how it is found, so the check is a comparison with the old logic (kept inline in `db/fixtures/design-review-d1-d2-fixture.sql`), not a hand-calculated figure.

| Change | Check |
| --- | --- |
| `app.fnAllowedProperty` is a semi-join over six branches (region, property, management, ownership, project, partnership) minus the DENY test | For every user at now, 2026-06-15 and 2026-01-01: nothing missing, nothing extra, no duplicate property |
| `sem.fnFinanceActuals` adds up per account and month first, then applies the account mapping once per group; a `DateKey` range is added to the month filter | Same rows and amounts as the old logic for 2024-01 to 2026-12 and for a range that starts and ends mid-month (2025-03-15 to 2025-09-20) |
| `sem.fnFinanceBudget`, `fnFinanceForecast`, `fnExpenseMonthToDate` gain a `DateKey` range beside the existing date test | Covered by the finance fixture (section 13), which must still pass |
| `sem.fnWorkOrderBacklog` tests the work order's `DateKey` values against the as-of key and no longer joins the completion date | Same rows and counts as the old logic at 2026-12-15, 2026-06-30 and 2025-12-31 (with 3, 7, 14 and 30 day limits) |
| 196 foreign-key indexes and 3 audit indexes | Not a result check: `sys.indexes` holds them after the script runs, and a second run changes nothing |

The date ranges are a superset of what the existing month test keeps, and the existing test stays, so a range can only make the filter cheaper, never different. Also in the same fixture: the five CHECK constraints added by the quick wins (second person on access delegation, annual target, stage gate and Connect package; JSON on page snapshots) exist, are enabled and trusted, and the API login holds no schema-wide EXECUTE on `mycroft` but can run each `usp_Sim_*` procedure. Untuned: nothing here is a business value.

## 67. Campus Leasing discovery (LSG9)

Starting values, all untuned (`LeasingDiscoveryRules`, `leasingShortlist.ts`, `leasingBrowse.ts`): a tour party of 1 to 4; a saved place label of at most 40 characters and a note of at most 300; a device shortlist of 5 places and a comparison of 3 floor plans; rent bands of 700, 900, 1,100 and 1,300 a month per bed.

Hand-checked cases: facts `FEE APPLICATION_FEE 35 ONCE` (reviewed 20 Nov) and `FEE AMENITY_FEE 75 ONCE` (reviewed 1 Oct) give one Fees answer containing "($35 once)", dated 1 Oct. A plan offering 5 and 12 months lists `[5, 12]` and suits both a Spring and a Fall start. A party of 0 with an unknown access need gives two field errors.

## 68. Campus Leasing applicant workspace (LSG10)

Starting values, all untuned (`LeasingApplicationRules`, seed `41-leasing-applications.sql`): due 3 days after starting for details and identity, 7 for enrolment, income and study permission, 10 for a housing reference, 14 for the community agreement and sending, 21 for a guarantor; 5 questions a day; a note of at most 300 characters with no email address or link.

Hand-checked cases (`LeasingApplicationRulesTests`): an application started 1 December has enrolment due 8 December; a first-time renter's housing reference is Not needed; sending needs a verified identity, saved details and every applicable document sent or accepted, and none asked for again.

Demonstration applicant (`demo.leasing.applicant`): Harborstone, reference SIM-APP-DEMO0001, student, Fall 2027, private room, 12 months, identity verified. Community agreement accepted; proof of enrolment asked for again (unreadable); housing reference not sent; not sent to the property. Walk-through: open Application, then Corrections, and send "Sample: a clear scan"; in Documents report it accepted and send a housing reference; in the checklist send the application; in the timeline report "Waiting for an outside check", then "Approved", and see the decision in the messages. To see the identity check from the start, withdraw on the Apply page and hand off again.

## 69. Campus Leasing co-applicant and guarantor (LSG11)

Starting values, all untuned (`LeasingPartyRules`): an invitation works for 14 days; one co-applicant and one guarantor per application; the application fee and security deposit are the property's published amounts (seed 40). The application fee is paid before sending; the deposit after an approval.

Hand-checked cases (`LeasingPartyRulesTests`): a co-applicant joins only before sending, a guarantor until the lease is signed; a co-applicant gives the documents of their applicant type, a guarantor proof of income only; a signed lease is reported only with no invitation waiting, a finished guarantor where one is required, everyone signed and the deposit paid.

Demonstration walk-through. Sign in as `demo.leasing.applicant`: finish the LSG10 steps (section 68), pay the application fee, and see that sending waits for the co-applicant. Sign in as `demo.leasing.coapplicant`: check who you are (report Verified), choose Student, send "Sample: a clear scan" for each document. Back as the applicant, invite a guarantor, open the link in a private window and accept it; sign in as the guarantor, check who you are and send proof of income. As the applicant: send the application, report "Approved" then "Lease being prepared", pay the deposit, and have all three sign. Then report "Lease signed" and open the move-in page for the Campus Living code. A `SIM-` reference stands for every simulated service.

## 70. Campus Leasing family supporter (LSG12)

Untuned limits (`LeasingSupportRules`): a share lasts 14 days by default and at most 60; at most 3 active shares and 5 places in a share; tour notes 500 characters; a callback note 300 characters with no email address; 3 callbacks a day.

Estimate, by hand: rent 800 a month for 10 months (8,000) plus an application fee 35 and an amenity fee 75 paid once, plus parking 45 a month for 10 months (450) = **8,560**. A deposit is shown beside the estimate and is not part of it.

Check after seeding: `demo.leasing.supporter` opens Shared with you and sees two places (E-001, E-002) shared by the applicant, with labels and notes. The applicant sees the day it was opened. After the applicant stops the share, the supporter sees nothing.

## 71. Campus Leasing consultant desk (LSG13)

All limits are starting values, untuned (`LeasingDeskRules`): response time 24 hours; a tour within 2 days; an application quiet for 7 days; next step at most 60 days ahead; notes and replies 300 characters; quality over 30 days; fewer than 5 cases is a small sample.

Queue, first rule that fits: no reply past 24 hours; booked tour today or in the next 2 days; tour day passed with no outcome; next step due or overdue; application unsent and quiet; new. A person who asked for no follow-up is never queued.

Quality, by hand: two leads first replied to by the consultant, one after 2 hours and one after 30: replies in time = 1 of 2 = **50%**. One step finished on its date and one owned step overdue: steps on time = 1 of 2 = **50%**. No booked tour with an outcome: tours attended is **not available**, never 0.

Check after seeding: `demo.leasing.consultant` sees leads at E-001 and E-002 only; one lead owned by Rowan can be taken over; one owned by the consultant has a step due on the load date; "Prospect 1.6" appears as a possible duplicate (same given name, different address).

## 72. Campus Leasing tour day (LSG14)

All limits are starting values, untuned (`LeasingTourDayRules`): the roster shows 7 days back to 14 ahead; self-guided for a party of 2 or fewer, starting from 9:00 and before 17:00, issued only for today or tomorrow; at most 2 offers of a new time per person; one of each other message per tour per 24 hours; notes 300 characters.

Flags, by hand: three tours at 10:00 with capacity 2, two with host Jordan and one with none: the first Jordan tour with 3 booked shows "More tours than the time allows" and "Host has two tours at this time", the second (moved once) "Host has two tours at this time" and "Time changed", the third "No host assigned".

Eligibility: an approved site, a booked tour today at 10:00, a verified address, a party of 2, no access need and a passed readiness check gives 7 of 7; changing any one fails only that check.

Check after seeding: `demo.leasing.tours` sees E-001 only; yesterday holds one tour with a credential and a denied entry and no outcome, so that day cannot be closed; today holds three tours, one with no host and one with a step-free need (not eligible). Record readiness for tomorrow and the demonstration applicant's tour is still not eligible until their address is verified.

## 73. Campus Leasing manager (LSG15)

Rules in `Domain/LeasingManagerRules.cs`, tests in `LeasingManagerRulesTests.cs`. **Every starting value is untuned:** business hours Monday to Friday 09:00 to 18:00 and Saturday 10:00 to 14:00, a first response within 8 business hours, 90 days of leads and questions, 14 days of tour capacity, demand over the last 56 days, a fallout spike at 3 or more and more than twice the earlier average, 2 points to count as improving or worse, defer and review windows of 60 and 90 days.

| Case | Inputs | Expected |
| --- | --- | --- |
| Business hours across a weekend | Friday 18 Dec 2026 16:00 to Monday 10:00 | 7 (2 + 4 + 0 + 1) |
| Sunday only | 09:00 to 17:00 | 0 |
| Tour capacity used | 3 booked of 12 places; 2 of 0 | 25.0%; unknown |
| Fallout spike | 5 recent, 4 in the two earlier periods | flagged; 4 recent is not |
| Offer policy | 250 per bed against 200, 112 used of 100 | above the approved amount; used more than its cap |
| Plan verdict | baseline 50, target 80, now 52 / 51.9 / 80 / none | IMPROVING / NO_CHANGE / TARGET_MET / UNKNOWN |

A recovery plan's baseline and each check are read by the server from the same measure; lead response, lead to tour, tour to application and no-show are the LPF figures of section 60, lead to application and application to lease are LEA-004 and LEA-005, and leasing pace is next fall's.

## 74. Campus Leasing marketing (LSG16)

Rules in `Domain/LeasingMarketingRules.cs`, tests in `LeasingMarketingRulesTests.cs`. **Every starting value is untuned:** words checked within 90 days, above plan over 115% and below plan under 85% of the planned spend, fewer than 10 forms is too few to compare, at most 2 promotional messages in 30 days, at least 100 views of each title, a trial of at most 90 days.

| Case | Inputs | Expected |
| --- | --- | --- |
| Pacing | budget 600, 1 Oct to 29 Nov (60 days), October loaded: 310 / 357 / 263 spent | planned to 31 Oct 310; ON / OVER / UNDER |
| Missing months | same campaign, only October loaded, on 21 Dec | 1 |
| Rate with no base | 0 of 0; 1 of 3 | unavailable; 33.3% |
| Listing checked 200 days ago, no fee | | STALE and NO_FEE, both block |
| Promotion | consent with 1 sent; with 2; no consent | can be sent; not; not |
| Second person | author decides own record | refused |

Seed 47 gives, for the East region: campaign `FALL-SEARCH-E1` with spend of 1,250 and 1,420 and 59 source-reported leads against 2 forms; one unknown code `SPRNG-FLYER`; a second listing version at E-001 waiting for review; a running title trial with 84 and 79 views (too few at 200).

## 75. Collaboration measures (C1c)

Rules in `Domain/CommMeasures.cs`, tests in `InboxRulesTests.cs`. As of 22 December 2026 12:00 UTC, 30 days. Response times are the untuned values of `Domain/ResponseTargets.cs`.

| Measure | Inputs | Expected |
| --- | --- | --- |
| Open exceptions with an owner | 6 of 8 | 75% |
| Acknowledged within target | four HIGH assignments: acknowledged in 2 hours; acknowledged after 70 hours; 7 days old and unacknowledged; just made | 1 of 3 (the new one is not yet judged) |
| Hours to acknowledge | 2 and 70 hours | 36 |
| Notices per person per day | 60 notices, 4 people, 30 days | 0.5 |
| Notices needing action | 15 of 60 | 25% |
| Questions answered | none asked | unavailable, not 0 |

## 76. Views over loaded data: finance and asset (V1a)

Over the finance fixtures, October and November 2026 (`FinanceViewsTests`). No new measure.

| Figure | Workings | Value |
|---|---|---|
| Net revenue, October; November | 100,000 - 5,000 + 40,000; 110,000 - 10,000 + 44,000 - 2,000 | 135,000; 142,000 |
| NOI less budget, A; B | 93,000 - 84,000; 42,000 - 40,000 | 9,000; 2,000 |
| Revenue mix, account 4000, A; B | two months each | 210,000; 84,000 |
| Expense tiles, largest first | A payroll, B payroll, A insurance, B insurance | 82,000; 30,000; 20,000; 10,000 |
| Cash column | receipts 1,000 = 980 kept + 20 reversed | 980; 20 |

NOI growth by property is AST-001 for one property: (current - prior) / prior, only where both periods have actual lines in the same number of months and the prior NOI is above zero.

## 77. Views over loaded data: leasing (V1b)

`LeasingViewsTests`, as of Sunday 6 December 2026. No new measure.

| Figure | Workings | Value |
|---|---|---|
| Week beginning 30 November | 2 signed Monday + 3 signed Sunday | 5 |
| Year before, 5 months ahead of an August start | 6 signed in March | 6 |
| Stage box with 9 moves | median, quartiles from SQL | shown |
| Stage with 4 moves | under five | left out |

## 78. Views over loaded data: collections (V1d)

`CollectionViewsTests`: four charges of 100 due 1 November, read on 13 November. No new measure.

| Figure | Workings | Value |
|---|---|---|
| Still unpaid, days 0, 5, 10 | paid on day 0 and day 7, two unpaid | 75%, 75%, 50% |
| Days late bins 0 to 4; 5 to 9 | the two paid charges | 1; 1 |
| Open balance, 1 to 30 days | two unpaid charges | 200 |

## 79. Views over loaded data: facilities (V1e)

`FacilitiesViewsTests`. No new measure.

| Figure | Workings | Value |
|---|---|---|
| Quartiles of 1, 1, 5, 5 | linear interpolation, as `PERCENTILE_CONT` | 1, 3, 5 |
| Bins up to 23 days | at most 12 bins of equal width 2 | 12 |
| Vendor days: 2, 2, 2, 6 | median, shortest, longest | 2, 2, 6 |

## 80. Views over loaded data: procurement, utilities, people and risk (V1f)

`SupplyViewsTests`. No new measure; the vendor profile's axes are shares worked out from the scorecard sums.

| Figure | Workings | Value |
|---|---|---|
| Claim bins, largest 5,000 | five bins of 1,000; the top value joins the last | 1, 2, 1, 1, 3 |
| Fewer than 8 claims | too few | no chart |

## 81. Lead desk (industry expansion V2a, E25)

Window: prospects whose first inquiry is in the 91 days to the as-of date. Starting values, untuned: reply target 24 hours, reply bars 3 hours wide.

| Figure | Rule | Fixture |
|---|---|---|
| Replied to | Leads with a reply, application or lease, over inquiries | UNAVAILABLE with no inquiries |
| Median hours to first reply | Middle whole hour over leads with a reply | (1 h x2, 3 h x1, 10 h x2) = 3; (1, 3) = 2 |
| Reply bars | Equal 3 hour bars from zero, empty ones kept | (0 h x2, 2 h x1, 7 h x4) = 3, 0, 4 |
| Waiting past target | No reply, not lost, asked at least one day before the as-of date | |

## 82. Renewal desk (V2b, E26)

This year's fall leases; last year's read as of a year earlier. Starting values, untuned: offer rule 3% above the rent now, unanswered curve 60 days in steps of 5.

| Figure | Rule | Fixture |
|---|---|---|
| Offer price | Rent now x 1.03, whole amount | 700 = 721 |
| Offered | Offered beds over expiring beds | |
| Accepted | Accepted beds over offered beds | |
| Beds at risk | Declined, or no answer by the deadline | |
| Still unanswered | Offers at least 60 days old, share with no answer by each step | 4 offers, answers at day 5 and 12: 1, 0.75 at day 5, 0.5 at day 60 |

## 83. Revenue assurance (V2c, E28)

This year's fall leases, months due to the as-of date.

| Figure | Rule | Fixture |
|---|---|---|
| Not billed as contracted | Months with no bill, short bills, concession applied past the contract | 700 + 50 + (200 - 100) = 850 |
| Clean | No missed money and cover on file, over leases checked | A lease without cover is not clean |

## 84. Screening and guarantors (V2d, E1)

Applications in the 91 days to the as-of date. Starting values, untuned: box minimum 5, band three standard errors.

| Figure | Rule | Fixture |
|---|---|---|
| Median days to clear | Applications with every check finished | (1,2,3,4,5) = 3; quarter of (1,2,3,4) = 1.75 |
| Expected band | Overall share plus or minus 3 standard errors, within 0 and 1 | 10% of 100 = 1% to 19% |

## 85. Lease changes (V2e, E2)

This fall's and next fall's signed leases. Starting values, untuned: arrivals due within 60 days, in-place curve 84 days in weeks.

| Figure | Rule | Fixture |
|---|---|---|
| Lost before move-in | Cancelled and no-show beds over next fall's signed beds | |
| Still in place | Leases signed at least 84 days ago, share not cancelled by each week | Same rule as the unanswered curve (section 82) |

## 86. Room assignment (V2f, E3)

Bed leases for next fall; sharing and change requests for this fall.

| Figure | Rule | Fixture |
|---|---|---|
| Proposed bed | Longest signed first: plan signed for, then a matching unit, then an empty unit, then any | Early riser joins the early riser's unit; the other takes the empty unit |
| Matched unit | Two or more placed, all with the same early and quiet answers | |

## 87. Security deposits (V2g, E4)

Move-outs in the 12 months to the as-of date. Starting values, untuned: warning 7 days, return bins 5 days, demonstration deadline 30 days.

| Figure | Rule | Fixture |
|---|---|---|
| Returned late or overdue | Returned after the deadline, or still open past it, over move-outs | |
| Refunded | Held less deductions (never below zero), returned deposits only | |

## V2 exception rules

Ten count rules (seed 76), thresholds untuned. On: leads unanswered (above 5), rent unbilled (above 5), deposits overdue (above 0). The rest are seeded off.

## 88. Payments and cash timing (V2h, E5)

This fall's rent payments due to the as-of date. Starting values, untuned: grace 5 days, autopay target 60%.

| Figure | Rule | Fixture |
|---|---|---|
| Paid late or unpaid | Paid (or still unpaid) more than 5 days after due, over payments due | |
| On autopay | Autopay payments over payments due | |

## 89. Add-ons, short stays and move-in days (V2i to V2k, E6 to E8)

| Figure | Rule | Fixture |
|---|---|---|
| Add-on revenue | Billed items only, at the property's monthly price | |
| Stay value | Beds x nights x nightly rate | 10 x 14 x 40 = 5,600 |
| Turn conflict | Leaves on or after 1 August | 15 June no, 1 August yes |
| Slot over capacity | Booked above the slot's capacity | |

Starting values, untuned: inventory use target 90%, readiness good at 95% and watch at 80%.

## 90. Tools over the V2 reviews (V2m)

`DeskToolTests`, as of 1 December 2026. Starting values in `DeskToolParameters` are untuned.

| Tool | Inputs | Expected |
|---|---|---|
| lead-plan | leads asked 5, 3, 1 and 0 days ago; 2 a day | 3 waiting, 2 days, oldest 5 |
| renewal-offer | 1,000 on 2 beds and 800 on 1 bed unoffered; 5% | 2 leases, 1,680 a year more |
| summer-block | 10 beds, 7 nights, 30 | 2,100; no value with no rate |
| move-staffing | 13 booked, 2 staff, 6 an hour each | needs 3: 1 hour short, 1 staff hour |
| cash-outlook | no receipts | no weekly average and no outlook |

## 91. Early warning (C5)

Starting values, untuned: see `collaboration-c5-plan.md`.

| Measure | Inputs | Expected |
|---|---|---|
| Share of answered alerts marked not relevant | 3 answered, 1 not relevant | 33.3% |
| The same with nothing answered | 0 answered | UNAVAILABLE, never 0 |
| Load by week | 2 late turn items, 1 today (2026-12-22), 4 in seven days | 3 in the week of 2026-12-21, 4 in the next |
| Readiness | late; else will miss; else no owner; else no activity; else on track | the first that applies |

## 92. Property tax (V3a, E9)

`TaxReviewTests`. Starting values (cut 4/10/16%, fee 35/25/15%, 1/2/3 years, sharp rise 10%) are untuned.

| Measure | Inputs | Expected |
|---|---|---|
| Expected bill | 10,000,000 at 1.3% | 130,000 |
| Appeal value, middle case | 10% cut, 25% fee, 2 years | 19,500 |
| Appeal value, high case | 16% cut, 15% fee, 3 years | 53,040 |

## 93. Cash and reserves (V3b, E10)

`CashReviewTests`. Starting values (13 weeks of history and horizon, hedge warning 90 days, a miss below 75% of plan) are untuned.

| Measure | Inputs | Expected |
|---|---|---|
| Projected balance | 1,000 now, weekly net 100 and 100, 500 due in week 2 | 1,100; 700; 800 |
| Projection with no history | no weeks | none |
| Interest, uncapped | 1,000,000 at 5% plus 1 point | 60,000 |
| Interest, capped | plus 2 points, cap 5.5% | 55,000 |

## 94. Acquisitions and disposals (V3c, E11)

`DealReviewTests`. Starting values (income ±5%, cap rate ±0.5 point, campus limit 25%) are untuned.

| Measure | Inputs | Expected |
|---|---|---|
| Price per bed | 40,000,000 over 400 | 100,000 |
| Value, income up 5% | 20,000,000 at 6% | 21,000,000 |
| Value, cap rate up 0.5 point | the same | 18,461,538 |
| Index to portfolio | 500 against 400; no portfolio | 125; UNAVAILABLE |
| Campus share | 200 held and 100 target, 900 held in all | 30% |

## 95. Management agreements (V3d, E12)

`AgreementReviewTests`. Starting values (close within 2% of the threshold, notice warning 90 days) are untuned.

| Measure | Inputs | Expected |
|---|---|---|
| State | 97% and 91% against 90% or more; 12% against 10% or less | met, close, missed |
| Share of measures met | the three | 66.67% |
| Give notice by | ends 30 June 2027, 90 days | 1 April 2027 |

## 96. Emergencies and continuity (V3e, E13)

`EmergencyReviewTests`, as of 1 December 2026. Starting values (plan yearly, drill every 182 days, warning 30 days) are untuned.

| Measure | Inputs | Expected |
|---|---|---|
| Drill currency | held 1 October; 20 June; 1 May | current; due soon; out of date |
| Never done | no date | out of date |
| Retained loss | 180,000 and 12,000 against a 50,000 deductible | 50,000; 12,000 |

## 97. Energy and sustainability (V3f, E14)

`EnergyReviewTests`. Starting values (0.25 a unit over, a square foot a year; 2 years ahead) are untuned.

| Measure | Inputs | Expected |
|---|---|---|
| Intensity | 5,500,000 kBtu over 100,000 sq ft; no area | 55; UNAVAILABLE |
| Estimated penalty | 55 against 52 on 100,000 sq ft | 75,000 |
| Under or no limit | 50 against 52; no limit | 0 |

## 98. Licences, training and rule changes (V3g, E15)

`LicenceReviewTests`, as of 1 December 2026. Starting values (expiring within 90 days, coverage floor 90%, rules 90 days out) are untuned.

| Measure | Inputs | Expected |
|---|---|---|
| State | expires 30 November; 1 March; 2 March | expired; expiring; current |
| Coverage | 9 of 12; 14 of 12; 0 of 0 | 75%; 100%; UNAVAILABLE |

## 99. Furniture, pests, water and mould (V3h, E16)

`ConditionReviewTests`, as of 1 December 2026. Starting values (7-year life, late after 14 days, repeat at 2 reports) are untuned.

| Measure | Inputs | Expected |
|---|---|---|
| Days open | reported 11 November, open; cleared 15 November | 20, late; 4, not late |
| Replacement year | installed 2023; installed 2016 | 2030; 2026 |

## 100. Opening a new building (V3i, E27)

`OpeningReviewTests`.

| Measure | Inputs | Expected |
|---|---|---|
| Critical chain | move-in waits for fire (+10), furniture (+40) and network (+5), each on the shell | move-in, furniture, shell |
| Signed beds affected | opening 1 August; units of 2 beds forecast 10 August, 20 July, and ready already | 2 |

## 101. V3 exception rules (V3j)

`V3RuleTests`: each of the nine kinds counts, takes a whole number and maps to a duty. Thresholds are untuned starting values.

## 102. V3 tools (V3k)

`CostToolTests`: a 10,000,000 deal at 6% repriced at 8% is 7,500,000; 1% damage at two sites with 25,000 deductibles keeps 35,000 of 110,000; 25% of 200 deducted is 50. Starting values in `CostToolParameters` are untuned.

## 103. Fees and price disclosure (V4a)

`FeeReviewTests`: a listing showing no mandatory fee where a property has two leaves two out; only the latest check of a channel counts.

## 104. Resident requests and response (V4b)

`RequestReviewTests`, as of 1 December 2026: opened 14:00 and unanswered has waited 10 hours, past the 8 hour target (untuned); answered at 17:00 has waited 3.

## 105. Community programmes (V4c)

`ProgrammeReviewTests`: 14 attendees at a paid event is few (limit 15, untuned); a property with no August event has one gap as of 1 December 2026.

## 106. Reputation and public reviews (V4d)

`ReputationReviewTests`, as of 1 December 2026: stars 5, 4, 3, 2 from August to November average 3.5 and fall three months running (untuned).

## 107. Conduct and community standards (V4e)

`ConductReviewTests`, as of 1 December 2026: an open case due 30 November is overdue; due 1 December, or closed, is not. A cluster is 12 cases in thirty days (untuned).

## 108. Accommodation requests (V4f)

`AccommodationReviewTests`: received 1 November is due to be acknowledged 4 November, decided by 15 November; approved on 10 November it is due 1 December, or by an earlier move-in. Limits are untuned.

## 109. Internet and building technology (V4g)

`NetworkReviewTests`: against a 99.5% target, 99.5% is up, 99% is below target and 80% is out (out below 95%, untuned).

## 110. Access, keys and site security (V4h)

`AccessReviewTests`: a place never faulted has nothing open; only a fob (not a key) with no deactivation is live.

## 111. Head office and shared services (V4i)

`SharedServiceReviewTests`: 100 hours over 10 pieces and 200 over 30 are 7.5 hours each, not the average of 10 and 6.7.

## 112. Controls and internal audit (V4j)

`ControlReviewTests`: 3 exceptions in 25 (10% or more) fails, 2 is exceptions; a finding due 30 November is overdue on 1 December. Limits untuned.

## 113. Stores, turn materials and warranties (V4k)

`SupplyChainReviewTests`: 9 on hand at 4 a week is 2.2 weeks; counted 5 is 4 missing; a repair of 500 with 200 claimed and cover running is 300 missed, none once cover ended.

## 114. Campus intelligence (V4l)

`CampusSignalReviewTests`: 15,000 expected is a large event (untuned); 270 deposits of 1,000 admitted against 360 a year before is down nine points.

## 115. V4 exception rules (V4m)

`V4RuleTests`: each of the nine kinds counts, takes a whole number and maps to a duty. Thresholds are untuned starting values.

## 116. Opportunity board (V5a)

As of 2026-11-10. A lease with 300 not billed, 50 billed short and 120 applied against 100 contracted concession gives two findings once: 350 and 20. Two unpaid months of 500 on one lease give one finding of 1,000. A property with a target of 100 beds, 90 leased and 800 a bed gives 8,000 a month. A held deposit of 400 due 2026-11-24 is at risk (14 days); one due 2026-11-25 is not. No figure or total adds two kinds.

## 117. Hold or sell, and missed-date exposure (V5c)

NOI 100 at a 10% cap rate, no selling cost, one year held, no growth, 25% discount: sell now 1,000; income 80; later sale 800; hold 880; difference -120. One deposit of 400 a day past its deadline: 1 late, 400 held. Starting values (untuned): selling cost 2%, five years, growth 2%, discount 8%.

## 118. Benchmark workbench (V5d)

90/100 and 190/200 and 0/0: the whole is 0.9333, ranks are B first and A second, the property with nothing to divide by has no rank, and no rows give no value.

## 119. Reorder point and total monthly cost (V5f)

Both are calculators over a person's own figures; the defaults are starting values and untuned.

- Reorder point: 1.5 a day, 10 days to arrive, 3 days of cushion: order at ceil(1.5 x 13) = **20**, of which cushion ceil(4.5) = **5**.
- Total monthly cost: rent 800, monthly fees 50, one-off 600 over 12 months: beyond rent 50 + 50 = **100**, total **900**, share **11.11%**.

## 120. Collaboration health (C10f)

Rules in `Domain/CollaborationHealth.cs`, tests in `CollaborationHealthTests.cs`. A period of 30 days by default, 90 at most. Groups are kinds and properties, never people.

| Measure | Inputs | Expected |
| --- | --- | --- |
| Days blocked | two approval blockers of 2 and 4 days, one other of 9 | 5 days; approval 3 days |
| Cycle steps on time | property A 1 of 1, property B 1 of 3 | 50% (ratio of sums, not the mean of 100% and 33%) |
| Any ratio or mean | nothing in the period | unavailable, not 0 |

## Seeds 125 and 126: what changes in the walk-throughs above

The hand calculations above are for the seeds they name. On a fully seeded database, `125-visual-density.sql` and `126-datascope-stories.sql` add rows on the same accounts, so these page figures differ. Volumes are untuned starting values. None of it has been read back from a database yet.

| Section | With seeds 125 and 126 |
| --- | --- |
| 36-living-community-life, 34-living-daily | 73 events by offset, 34 bills, 62 requests, 5 household shares, 15 household tasks |
| 43 Resident communications | 81 more touchpoints (closed notices and pulses), so issued rises; open, acknowledgement and dispute counts do not move |
| 53d Family money | The guarantor sees four charges (balance 820.00); the payer's 1,370.00 is unchanged |
| 53i Authorized payer | Payment history 18 rows and 16 failed; the newest three are unchanged |
| 54 to 54d Crew, turn batches | 12 added workers (two with ended clearance), more jobs, ten turn batches, 30 on-track turns each at E-001 and E-002 (their late share falls, which can change OPS-003 findings) |
| 60 Leasing funnel | The per-property C figures hold; the overall figures no longer match for anyone who sees E-001 to E-004 |
| 63, 64 Connect | 19 approved packages; P3-JUNIPER shows 30 obligations, 28 complete and 21 open records; overdue, due soon and waiting are unchanged |
| Capital, partnerships, staffing | Approved capital budget up 3.48M with three projects over budget; partner commitment delivery about 85 to 88%; 78 weeks of overtime history |
| DataScope stories | Work-order priority, category and vendor, lead source at garden properties, prospect status, reply times and turn units are re-dealt within property and month, so SLA, vendor and source breakdowns differ; property and month totals do not |

## 121. DataScope: Where to look and asking in words (DS7)

UNTUNED starting values: a rate needs at least 5 records behind it to headline; a peer gap needs 3 properties; a run needs 3 moves in consecutive months, and the month still in progress is left out; up to 4 other readings are offered for a question; member names are read for up to 3 datasets. Gap: of orders 10, 11 and 30, the third is furthest from the middle (11). Run: 1, 2, 3, 5 over July to October is 3 moves.

## 122. DataScope: gross potential rent and lease cancellations (P4)

Hand calculations, asserted on the compiler and shaper in `DataScopeTests.cs`. Neither has been read back from a database yet.

**REV-013.** Property A: 10 rentable beds of one floor plan at 900 and 30 of another at 700 = 750 a bed; 40 rentable beds at the month end = **30,000**. Property B has a floor plan with no rate: B has no value, and a total over A and B has none either (never 30,000).

**LEA-015 and LEA-008 in DataScope** (dataset Lease cancellations, 30-day window, untuned). Same rule as section 10: of 6 agreements, 4 were executed at least 30 days before the as-of date and 1 of those was cancelled within 30 days of execution: rate 1 / 4 = **25%**, cancelled agreements 1, still inside the window 2. Two properties at 1 / 4 and 0 / 4 total 1 / 8 = **12.5%**.
