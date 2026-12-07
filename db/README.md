# Database scripts

SQL Server 2022 (T-SQL), database `CampusInsights`, compatibility level 160. The scripts are plain `.sql` files that you run by hand; there are no migrations tools. The design source is `docs/CampusInsights_Technical_Architecture_and_Implementation_Specification.md` (section 4) and `docs/01_Business_Information_Model_and_Analytical_Specification.md`; the plan is `docs/implementation-plan.md` (Phase 1).

**You create the empty `CampusInsights` database once.** The scripts never create or drop the database. Every script checks the database name and refuses to run anywhere else (it prints an error and skips the rest).

## Run order

| Order | File | What it does |
| --- | --- | --- |
| 0 (optional) | `00-drop-all.sql` | **Test databases only. Destroys all data in the Campus Insights objects.** Drops every table, view and schema the schema script creates, listed by name, so anything else in the database is left alone. Generated: change the schema, then `npm run db:gen`. |
| 1 | `01-schema.sql` | Creates the schemas `ref`, `stg`, `dw`, `sem`, `app`, `ops`, `audit`, 79 tables with their keys, constraints (including `CHECK`s on the status codes the KPIs use) and indexes, 6 `sem` views and 2 `sem` occupancy functions (`fnOccupancyInventoryAsOf`, `fnPreleasingAsOf`). `DimDate.DateKey` is `YYYYMMDD`. Re-runnable: an existing table, index or view is left alone. |
| 2 | `seed/01-synthetic-seed.sql` | Loads the fictional portfolio (16 properties, 11,000 beds, 9 campuses, 4 regions, leasing, finance, operations, 16 demo users). One atomic transaction; it takes a little while because the inventory is generated row by row. Runs only when `dw.DimProperty` is empty, so it never doubles the data. |
| 3 | `02-verify.sql` | Read-only checks. Every `Result` column should say PASS, the two convention queries should return no rows, and the region bed totals should be 2760 / 2820 / 2460 / 2960. It also checks the Phase 16 seed rules (no gate approved without evidence or by its requester, no pack or recipient approved by its own author, issue state matching its dates, roles inside their access domain); each count must be 0. |
| 3b (optional) | `fixtures/occupancy-fixture.sql` | Phase 3a KPI fixture check. Inserts five fictional `FX-` properties, compares `sem.fnOccupancyInventoryAsOf` and `sem.fnPreleasingAsOf` with the hand-calculated values in `docs/kpi-fixtures.md`, prints one PASS / FAIL row per check, then **rolls back** (it keeps nothing and changes no demo data). Run it after the seed; every `Result` should say PASS. |
| 12 (optional) | `fixtures/investor-legal-fixture.sql` | Phase 12 part 4 fixture check. Inserts four fictional `FXV-` ownership vehicles with commitment snapshots, distributions and legal obligations, compares `sem.fnOwnershipPosition` and `sem.fnLegalObligations` with the hand-calculated values in `docs/kpi-fixtures.md` section 18, checks that `app.fnAllowedVehicle` is reached only by an `OWNERSHIP_VEHICLE` grant, prints one PASS / FAIL row per check, then **rolls back**. Run it after the seed; every `Result` should say PASS. |
| 3b (optional) | `fixtures/leasing-fixture.sql` | Phase 3b KPI fixture check. Inserts five fictional `FX-` properties with two academic years, pace snapshots, prospects, applications, stage events, leases and cancellations; compares `sem.fnLeasingPaceAsOf`, `fnLeasingPaceCurve`, `fnLeasingFunnel`, `fnApplicationStageTransitions`, `fnLeaseCancellationCohort` and `fnOccupancyTrend` with the hand-calculated values in `docs/kpi-fixtures.md` sections 6 to 11, prints one PASS / FAIL row per check, then **rolls back**. Run it after the seed; every `Result` should say PASS. |
| 4 (optional) | `03-roles.sql` | Creates the database roles `ci_api`, `ci_etl` and `ci_migrator` with least privilege. It creates no logins or users. |

## Run it

From a command line (needs `sqlcmd`; Windows authentication unless you give a user and password):

```
./db/reset-db.ps1                                   # drop, schema, seed, verify, roles
./db/reset-db.ps1 -Server "localhost\SQL2022"       # a named instance
./db/reset-db.ps1 -SkipDrop                         # an empty database: schema, seed, verify, roles
```

Or one file at a time, which is also how to find the line when something fails:

```
sqlcmd -S localhost -d CampusInsights -E -C -b -I -i db/00-drop-all.sql
sqlcmd -S localhost -d CampusInsights -E -C -b -I -i db/01-schema.sql
sqlcmd -S localhost -d CampusInsights -E -C -b -I -i db/seed/01-synthetic-seed.sql
sqlcmd -S localhost -d CampusInsights -E -C -b -I -i db/02-verify.sql
```

`-b` stops at the first error and `-I` turns on `QUOTED_IDENTIFIER`, which the scripts set themselves as well. In SSMS or Azure Data Studio, open each file with the `CampusInsights` database selected and run it; `run-all.sql` runs them together in SQLCMD mode.

Running the scripts twice in a row (drop, schema, seed, verify; then again) must give the same result. That is the Phase 1 exit check.

## Checks that need no SQL Server

```
npm run db:check        # schema conventions, seed inserts against the schema, drop script current, seed against the catalogue
npm run db:gen          # regenerate 00-drop-all.sql after changing 01-schema.sql
```

`db:check` verifies: every PK and FK is `BIGINT` and an FK matches the type of the column it references; tables are created after the tables their FKs point to; `PublicId` (unique, default `NEWID()`) exists on exactly the 16 tables the API names and nowhere else (`PUBLIC_ID` in `scripts/check-schema.mjs`, ADR-011); constraint and index names are unique per schema; every seed `INSERT` names real columns and supplies every `NOT NULL` column without a default; every `alias.column` in the seed's queries resolves (`scripts/check-seed-sql.mjs`, a stand-in for SQL Server's compile-time binding errors); the 16 properties, names, regions, bed counts (11,000; 2,760 / 2,820 / 2,460 / 2,960), 9 campuses and 5 academic years agree with the scenario catalogue. It cannot prove the SQL runs: that is what you do with the steps above.

## The ID contract

Every relational PK and FK is `BIGINT`. Only the 16 tables the API names in a route, filter or response id have a separate `PublicId UNIQUEIDENTIFIER`; everything else is reached through them (ADR-011). `DimDate.DateKey` is a smart key (`20261201`). Internal keys never leave the API's data-access layer (ADR-002).

## Changing the schema

After the baseline, a change is a new numbered script (`04-...sql`, in `db/changes/` once the first one exists), never an edit to `01-schema.sql` that production-like data would not pick up (ADR-010). While there is only demo data, editing `01-schema.sql` and running a reset is fine; keep `db:gen` and `db:check` green.

## Known gaps (the seed against the catalogue)

The seed is a deterministic formula-based bootstrap. It is enough to exercise the schema and the first screens, not yet to prove the KPIs or tell the catalogue's stories. Phase 3 and the later phases must close these:

1. **Leases exist only for Fall 2026-27 and Fall 2027-28.** The three historical cycles (2023-24 to 2025-26) have pace snapshots but no lease agreements, allocations or events, so lease-level history, cancellations and renewal cohorts cannot be reproduced for them.
2. **Every historical pace curve is the same.** The pace-rate steps and the per-property factor do not vary by academic year, so the prior-year pace delta (LEA-012) is zero for every property. The first slice needs years that differ.
3. **No catalogue scenario is engineered.** SCN-001 to SCN-015 (for example the Westfield Commons conversion gap, the Union Yard expense pressure, the delayed turns, the stale feed) are described in the catalogue but are not present as deliberate data patterns; the seed uses modulo formulas.
4. **Some datasets are thin or absent.** Tours exist only as a `TOUR_BOOKED` lead-event type (no completed, no-show or cancelled tours); there is no occupancy event ledger (only monthly operating snapshots); vendors exist but no purchase orders, invoices or contract lines (the API guide lists this as a known schema gap); there is a single renewal cohort. The catalogue's volumes are targets, not minimums.
5. **No source-feed failure data.** Every dataset refresh is `CURRENT` and every pipeline run succeeded, so the stale, partial and failed states (SCN-010) have nothing to show yet.
6. **The bed rows do not model offline beds.** All 11,000 `dw.DimBed` rows are `RENTABLE`; offline beds exist only in the monthly operating snapshots (property 9 has 2.5% offline). Since Phase 3a the snapshot bridge reconciles (rentable + offline = total, available = rentable - leased), and the occupancy metrics read the snapshot. Physical occupancy still exceeds leased occupancy in some months (Aug to Oct): the seed formulas are independent.

These are tracked in `docs/implementation-plan.md` (Phase 1 notes) and will be fixed with fixtures first, as Phase 3 requires.
