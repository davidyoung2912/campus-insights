# KPI fixtures: hand-calculated expected values

Status: **Phase 3a (OCC-001..007).** The leasing fixtures (LEA-001..015) are added in Phase 3b. Every figure below is fictional and was calculated by hand (and checked independently of the code) before any implementation was written. The tests and the SQL fixture script assert against these tables; if a number here changes, it is a change request against `02_KPI_and_Financial_Calculation_Dictionary.md`, not a test edit.

Where each one is asserted:

| Layer | What it proves | Where |
| --- | --- | --- |
| Pure calculator | The formulas, ratio-of-sums, zero denominators, no-data | `server/CampusInsights.Api.Tests/OccupancyCalculatorTests.cs` (fixture rows in `KpiFixtures.cs`) |
| Status model | Which status each data condition earns | `MetricStatusTests.cs` |
| Service | Store rows, freshness and status combine into one result; warnings | `OccupancyServiceTests.cs` |
| Registry | Registry equals the seeded `ops.MetricDefinition` rows | `MetricRegistryTests.cs` |
| SQL | `sem.fnOccupancyInventoryAsOf` and `sem.fnPreleasingAsOf` return these counts on a real SQL Server | `db/fixtures/occupancy-fixture.sql` (you run it; it rolls back) |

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
