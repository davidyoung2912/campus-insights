# Database scripts

SQL Server 2022 (T-SQL), database `CampusInsights`, compatibility level 160. The scripts are plain `.sql` files that you run by hand; there are no migrations tools. The design source is `docs/CampusInsights_Technical_Architecture_and_Implementation_Specification.md` (section 4) and `docs/01_Business_Information_Model_and_Analytical_Specification.md`; the plan is `docs/implementation-plan.md` (Phase 1).

**You create the empty `CampusInsights` database once.** The scripts never create or drop the database. Every script checks the database name and refuses to run anywhere else (it prints an error and skips the rest), unless the database is marked as a hosted Campus Insights database (below).

## Run order

| Order | File | What it does |
| --- | --- | --- |
| 0 (optional) | `00-drop-all.sql` | **Test databases only. Destroys all data in the Campus Insights objects.** Drops every table, view and schema the schema script creates, listed by name, so anything else in the database is left alone. Generated: change the schema, then `npm run db:gen`. |
| 1 | `01-schema.sql` | Creates the schemas `ref`, `stg`, `dw`, `sem`, `app`, `ops`, `audit` and `mycroft`, 219 tables with their keys, constraints (including `CHECK`s on the status codes the KPIs use) and indexes, 6 `sem` views and 2 `sem` occupancy functions (`fnOccupancyInventoryAsOf`, `fnPreleasingAsOf`). `DimDate.DateKey` is `YYYYMMDD`. Re-runnable: an existing table, index or view is left alone. |
| 2 | `seed/01-synthetic-seed.sql` | Loads the fictional portfolio (16 properties, 11,000 beds, 9 campuses, 4 regions, leasing, finance, operations, 16 demo users). One atomic transaction; it takes a little while because the inventory is generated row by row. Runs only when `dw.DimProperty` is empty, so it never doubles the data. |
| 2b | `seed/02-collaboration.sql`, `seed/03-pricing-collections.sql`, `seed/04-turns-maintenance.sql` | Expansion batch 1: new permissions and shared-action data; rates, surveyed rents, concessions, resident accounts and charges; the turn board, equipment and preventive visits. Run in order after seed 01. Each is its own transaction and skips when already loaded, so on an existing database they are added **without a drop**: run `01-schema.sql` again first. |
| 2c | `seed/05-supply-utilities.sql`, `seed/06-market-experience.sql`, `seed/07-capital-close.sql`, `seed/08-people-risk.sql` | Expansion batch 3: new permissions (in 05, so run it first); contracts, orders, invoices and utility readings; enrolment, supply, campaigns and surveys; loans, change orders and month close; staffing, safety, insurance and the risk register. Run in order after seeds 01 to 04. Each skips when already loaded, so on an existing database run `01-schema.sql` again and then these four, **without a drop**. |
| 2d | `seed/09-living.sql` | Campus Living CL2: the `LIVING.USE` permission, the `RESIDENT` role and domain, and six demonstration residents (one per lease phase) linked to Harborstone resident accounts. Their dates are day offsets from today, so each stays in its phase. Skips when already loaded. On an existing database run `01-schema.sql` again first (it widens the three domain checks in place), then this file, **without a drop**. |
| 2g | `seed/12-move-in.sql` | Campus Living CL8: the readiness checklist for the six residents (Maya part way, the rest finished), 28 move-in slots at Harborstone (9 to 15 days from today), and the inspection answers (Jordan part way, four residents submitted). Skips when already loaded. On an existing database run `01-schema.sql` again first (it adds four tables), then this file, **without a drop**. |
| 2f | `seed/11-resident-comms.sql` | Campus Living CL7: the two staff permissions (`RESIDENTCOMMS.READ`, `RESIDENTCOMMS.SEND`), their grants to the property, regional, leasing, COO and executive roles, and four exception rules over resident touchpoints. Skips when already loaded. On an existing database run `01-schema.sql` again first (it adds a table and widens the rule kinds), then this file, **without a drop**. |
| 2e | `seed/10-touchpoints.sql` | Campus Living CL4: 33 touchpoints (notices, status updates, requests, acknowledgements and pulses in every status) for the six residents, with their events. Issue and due dates are day offsets from today. Skips when already loaded. On an existing database run `01-schema.sql` again first (it adds four tables), then seeds 09 and this file, **without a drop**. |
| 2h | `seed/13-mycroft.sql` | Mycroft M1: four permissions (`MYCROFT.READ`, `MYCROFT.ADMIN`, `MYCROFT.SIMULATE`, `ADMIN.DEMO`), the capture allow-list (nine source tables and their 44 captured columns), 10 metrics, the 28 monitors with the first version of six, their dependencies and ten settings. Skips when already loaded. On an existing database run `01-schema.sql` again first (it adds the `mycroft` schema and its tables), then this file, **without a drop**. |
| 2j | `seed/15-constituents.sql` | Campus apps CE4: four permissions (`FAMILY.USE`, `CREW.USE`, `LEASING.USE`, `CONNECT.USE`), four roles, two fictional organizations, nine demonstration accounts and their nine relationships. Skips when already loaded. On an existing database run `01-schema.sql` again first (it widens the access-domain checks and adds `app.Organization`, `app.Relationship`, `app.Invitation` and `app.ConsentGrant`), then this file, **without a drop**. |
| 2k | `seed/16-family-invitations.sql` | Campus Family FAM1: three demonstration invitations to the pre-arrival resident's family (open, expired, revoked; tokens `demo-family-invite`, `demo-family-expired`, `demo-family-revoked`, stored only as hashes). Skips when already loaded. Needs seed 15; on an existing database run it **without a drop** (no schema change). |
| 2l | `seed/17-family-tasks.sql` | Campus Family FAM2: the guaranty (sent for signature, the demonstration guarantor is the signer), the proof of insurance (not started) and three tasks with deadlines, for the pre-arrival resident's family. Skips when already loaded. Needs seeds 09 and 15. On an existing database run `01-schema.sql` again first (it adds `app.FamilyDocument` and `app.FamilyTask`), then this file, **without a drop**. |
| 2m | `seed/18-family-money.sql` | Campus Family FAM3: four charges raised by a simulated authority for the pre-arrival resident's family (guarantor: security deposit due, utility set-up paid; authorized payer: first month's rent due soon, parking permit overdue). Skips when already loaded. Needs seeds 09 and 15. On an existing database run `01-schema.sql` again first (it adds `app.FamilyCharge`), then this file, **without a drop**. |
| 2n | `seed/19-family-movein.sql` | Campus Family FAM4: five property notices (arrival, parking, loading, service, emergency) for the pre-arrival resident's property and the guarantor's four-item move-in checklist (one done). Skips when already loaded. Needs seeds 09 and 15. On an existing database run `01-schema.sql` again first (it adds `app.FamilyPropertyNotice`, `app.FamilyChecklistItem` and `app.FamilyNotificationPref`), then this file, **without a drop**. |
| 2o | `seed/20-vendors.sql` | Campus Crew CRW1: trade categories, approved properties, roster and compliance documents for the demonstration company (all in date, one worker suspended, one clearance ended) and two more fictional companies (one suspended by hand, one with expired insurance). Skips when already loaded. Needs seed 15. On an existing database run `01-schema.sql` again first (it adds `app.VendorCategory`, `app.VendorCoverage`, `app.VendorWorker` and `app.VendorDocument`), then this file, **without a drop**. |
| 2p | `seed/21-crew-jobs.sql` | Campus Crew CRW2: work orders already in the data offered as jobs to the demonstration company (offered, accepted, one offer past its date, one assigned to the suspended worker, one at the property whose approval ended, one declined, a short clarification) and two to the suspended company. Skips when already loaded. Needs seed 20. On an existing database run `01-schema.sql` again first (it adds `app.CrewJob` and `app.CrewJobMessage`), then this file, **without a drop**. |
| 2q | `seed/22-crew-field.sql` | Campus Crew CRW3: three more accepted jobs for the demonstration technician at different points of the work on site (on site with part of the checklist, a labour line and a before picture; blocked for no access; done and waiting for the property to review). Skips when already loaded. Needs seed 21. On an existing database run `01-schema.sql` again first (it adds `app.CrewJobVisit`, `app.CrewJobCheck`, `app.CrewJobLine` and `app.CrewJobEvidence`), then this file, **without a drop**. |
| 2r | `seed/23-crew-review.sql` | Campus Crew CRW4: three more finished jobs for the demonstration technician at different points of the property's review (handed over four days ago and still waiting, handed over and accepted, sent back for rework). Skips when already loaded. Needs seed 22. On an existing database run `01-schema.sql` again first (it adds `app.CrewJobReview`), then this file, **without a drop**. |
| 2s | `seed/24-crew-batches.sql` | Campus Crew CRW5: three crew batches for the demonstration company built from the turn board it already has (planned for 14 December with one unit done, planned for the next day, and one from 12 December with a unit done and a unit sent back for quality). A batch is one floor of one building at one property in one phase, so it is built from a group of at least two turns at the same stage on one floor; where there is none the batch is skipped. Skips when already loaded. Needs seed 23. On an existing database run `01-schema.sql` again first (it adds `app.CrewBatch` and `app.CrewBatchUnit`), then this file, **without a drop**. |
| 2t | `seed/25-leasing-content.sql` | Campus Leasing LSG1: a public listing (headline, summary, walking or riding note) and amenity codes for each of the sixteen properties. No rent, no availability, no lead. Skips when already loaded. On an existing database run `01-schema.sql` again first (it adds `app.LeasingListing`, `app.LeasingAmenity` and `app.LeasingLead`), then this file, **without a drop**. |
| 2u | `seed/26-leasing-tours.sql` | Campus Leasing LSG4: weekly staffed tour windows (10:00 and 14:00 on weekdays, 11:00 on Saturday; two newest properties add 16:00; S-004 has none, to show the staffed fallback). No booking. Skips when already loaded. Needs seed 25. On an existing database run `01-schema.sql` again first (it adds `app.LeasingTourWindow` and `app.LeasingTourBooking`), then this file, **without a drop**. |
| 2v | `seed/27-leasing-prospect.sql` | Campus Leasing LSG5: one earlier lead made with the demonstration prospect's own email address, so the Me page can show a lead linked after verification. Skips when already loaded. Needs seeds 15 and 25. On an existing database run `01-schema.sql` again first (it adds `app.LeasingProspectProfile`, `LeasingVerification`, `LeasingSavedPlace`, `LeasingHandoff` and `LeasingLivingInvitation`), then this file, **without a drop**. |
| 2w | `seed/28-leasing-funnel.sql` | Campus Leasing LSG6: the staff permission `LEASING.MANAGE` (property manager and leasing manager), and a history for the first three published properties so the funnel measures have figures: eighteen leads over the last 55 days (answered quickly, late and not yet; two with repeat submissions) and the staffed tours some booked (attended, no-show, booked and not yet recorded, cancelled). No application hand-off is seeded. Needs seeds 25 and 26. On an existing database run `01-schema.sql` again first (it adds `app.LeasingLead.ContactedAtUtc`), then this file, **without a drop**. |
| 2x | `seed/29-connect-agreements.sql` | Campus Connect CON1: two agreements for the demonstration housing office (P3-JUNIPER in force and permitting every data product at the property level; P3-SUMMIT with an access review date already passed, so it shows nothing until reviewed, and the project PRJ-C004). The partnership agreements themselves are not changed. Skips when already loaded. Needs seeds 01 and 15. On an existing database run `01-schema.sql` again first (it adds `app.ConnectAgreement`, `app.ConnectEntitlement` and `app.ConnectAgreementProject`), then this file, **without a drop**. |
| 2y | `seed/30-connect-packages.sql` | Campus Connect CON3: two reporting packages for P3-JUNIPER, one approved (the partner sees it) and one waiting for approval (the partner does not), made and decided by two different demonstration staff accounts. Illustrative frozen figures. |
| 2z | `seed/31-connect-obligations.sql` | Campus Connect CON4: for P3-JUNIPER one evidence submission waiting for review and one sent back (reference codes only), and three shared records (minutes, a decision, a partner-owned remediation step). The warehouse obligations are not changed. On an existing database run `01-schema.sql` again first (it adds `app.ConnectEvidence` and `app.ConnectRecord`), then this file, **without a drop**. |
| 2za | `seed/32-connect-relay.sql` | Campus Connect CON5: the partnership agreement P3-EASTGATE at E-001 (where the demonstration residents and family live) with a Connect agreement that permits resource links and emergency notices, three approved links, one waiting for approval and two relayed emergency notices. On an existing database run `01-schema.sql` again first (it adds `app.ConnectLink` and `app.ConnectEmergencyNotice`), then this file, **without a drop**. |
| 2zb | `seed/33-connect-room.sql` | Campus Connect CON6: on the approved package of P3-JUNIPER, one partner comment with a Campus reply, one comment waiting for a reply and four access events. On an existing database run `01-schema.sql` again first (it adds `app.ConnectComment` and `app.ConnectAccessEvent`), then this file, **without a drop**. |
| 2zc | `seed/34-living-daily.sql` | Campus Living CL9: repair requests (Priya three, Mateo one rated low), parcels, guest passes, four amenities and five bookings for the demonstration residents. Skips when already loaded. On an existing database run `01-schema.sql` again first (it adds five tables), then this file, **without a drop**. |
| 2ze | `seed/36-living-community-life.sql` | Campus Living CL10b: for each property with a demonstration resident, six events (one past, one nearly full, dietary tags offered), five announcements, five approved board posts, five clubs; two packing claims each for Ines and Noor; four household bills. Skips when already loaded. On an existing database run `01-schema.sql` again first (it adds ten tables), then this file, **without a drop**. |
| 2zd | `seed/35-living-community.sql` | Campus Living CL10: two households for the demonstration residents (Maya, pre-arrival, and Mateo, community), a roommate who has shared an intro and one who has not in each, and a household agreement waiting for Mateo's confirmation. Skips when already loaded. On an existing database run `01-schema.sql` again first (it adds five tables), then this file, **without a drop**. |
| 2zf | `seed/37-living-renewal.sql` | Campus Living CL11: a renewal offer for each demonstration resident (worked out from the lease rent), Sam's answer, and Chloe's household with two roommates who have answered. Skips what is already loaded. On an existing database run `01-schema.sql` again first (it adds three tables), then this file, **without a drop**. |
| 2zg | `seed/38-living-moveout.sql` | Campus Living CL12: a recorded deposit for each demonstration resident, and Sam's inspection booking, self-audit and two deductions. Skips what is already loaded. On an existing database run `01-schema.sql` again first (it adds four tables), then this file, **without a drop**. |
| 2i | `seed/14-playbooks.sql` | Phase 27 C5: four playbooks for the leasing pace gap (the step in words, the owning role, the measure to re-measure, when it applies). Skips when already loaded. On an existing database run `01-schema.sql` again first (it adds `app.Playbook`), then this file, **without a drop**. |
| 3 | `02-verify.sql` | Read-only checks. Every `Result` column should say PASS, the two convention queries should return no rows, and the region bed totals should be 2760 / 2820 / 2460 / 2960. It also checks the Phase 16 seed rules (no gate approved without evidence or by its requester, no pack or recipient approved by its own author, issue state matching its dates, roles inside their access domain); each count must be 0. |
| 3b (optional) | `fixtures/occupancy-fixture.sql` | Phase 3a KPI fixture check. Inserts five fictional `FX-` properties, compares `sem.fnOccupancyInventoryAsOf` and `sem.fnPreleasingAsOf` with the hand-calculated values in `docs/kpi-fixtures.md`, prints one PASS / FAIL row per check, then **rolls back** (it keeps nothing and changes no demo data). Run it after the seed; every `Result` should say PASS. |
| 12 (optional) | `fixtures/investor-legal-fixture.sql` | Phase 12 part 4 fixture check. Inserts four fictional `FXV-` ownership vehicles with commitment snapshots, distributions and legal obligations, compares `sem.fnOwnershipPosition` and `sem.fnLegalObligations` with the hand-calculated values in `docs/kpi-fixtures.md` section 18, checks that `app.fnAllowedVehicle` is reached only by an `OWNERSHIP_VEHICLE` grant, prints one PASS / FAIL row per check, then **rolls back**. Run it after the seed; every `Result` should say PASS. |
| 3b (optional) | `fixtures/leasing-fixture.sql` | Phase 3b KPI fixture check. Inserts five fictional `FX-` properties with two academic years, pace snapshots, prospects, applications, stage events, leases and cancellations; compares `sem.fnLeasingPaceAsOf`, `fnLeasingPaceCurve`, `fnLeasingFunnel`, `fnApplicationStageTransitions`, `fnLeaseCancellationCohort` and `fnOccupancyTrend` with the hand-calculated values in `docs/kpi-fixtures.md` sections 6 to 11, prints one PASS / FAIL row per check, then **rolls back**. Run it after the seed; every `Result` should say PASS. |
| 3c | `mycroft-capture-sim.sql` | Mycroft M1: the simulated change capture. Builds the schema `cdcsim` and, for every source in the allow-list of seed 13, a change table, an AFTER trigger on the source table and a reader function, then starts every checkpoint at the baseline. Runs after the seeds and `02-verify.sql` so the seed is not captured. Re-runnable (it removes its own objects first, which discards any unread captured changes). Never run in production, where real CDC takes its place. The reset runs it. |
| 3c2 | `mycroft-simulator.sql` | Mycroft M4: four procedures (`mycroft.usp_Sim_StallApplications`, `usp_Sim_RecoverApplications`, `usp_Sim_CriticalWorkOrder`, `usp_Sim_RecoverWorkOrder`) that the Simulator calls. They run as their owner and are the only way the API changes demonstration facts. **Demonstration databases only.** Runs after `mycroft-capture-sim.sql`; re-runnable. The reset runs it. |
| 3d (optional) | `fixtures/mycroft-capture-fixture.sql` | Mycroft M1 fixture check (`docs/kpi-fixtures.md` section 45). Two throwaway tables, real commits: order, update mask, visibility of open and multi-table transactions, a paused agent, retention and a gap, refusals, and the registry against the installed instances; then it removes everything it made. Run it after `mycroft-capture-sim.sql`; every `Result` should say PASS. |
| 3e (optional) | `fixtures/design-review-d1-d2-fixture.sql` | SQL design review D1 and D2 check (`docs/kpi-fixtures.md` section 67). Read only: compares the old logic of `app.fnAllowedProperty`, `sem.fnFinanceActuals` and `sem.fnWorkOrderBacklog` with the functions now, for every user and several dates. Every row should say PASS. |
| 4 (optional) | `03-roles.sql` | Creates the database roles `ci_api`, `ci_etl` and `ci_migrator` with least privilege. It creates no logins or users. |

## Run it

From a command line (needs `sqlcmd`; Windows authentication unless you give a user and password):

```
./db/reset-db.ps1                                   # drop, schema, seed, verify, roles
./db/reset-db.ps1 -Server "localhost\SQL2022"       # a named instance
./db/reset-db.ps1 -SkipDrop                         # an empty database: schema, seed, verify, roles
```

The hosted test database (**destroys all data in the Campus Insights objects**). The first run needs it empty. Its server, database and user are the defaults of `-Remote`:

```
./db/reset-db.ps1 -Remote -Password '<password>'
```

Or one file at a time, which is also how to find the line when something fails:

```
sqlcmd -S localhost -d CampusInsights -E -C -b -I -i db/00-drop-all.sql
sqlcmd -S localhost -d CampusInsights -E -C -b -I -i db/01-schema.sql
sqlcmd -S localhost -d CampusInsights -E -C -b -I -i db/seed/01-synthetic-seed.sql
sqlcmd -S localhost -d CampusInsights -E -C -b -I -i db/seed/02-collaboration.sql
sqlcmd -S localhost -d CampusInsights -E -C -b -I -i db/seed/03-pricing-collections.sql
sqlcmd -S localhost -d CampusInsights -E -C -b -I -i db/seed/04-turns-maintenance.sql
sqlcmd -S localhost -d CampusInsights -E -C -b -I -i db/seed/05-supply-utilities.sql
sqlcmd -S localhost -d CampusInsights -E -C -b -I -i db/seed/06-market-experience.sql
sqlcmd -S localhost -d CampusInsights -E -C -b -I -i db/seed/07-capital-close.sql
sqlcmd -S localhost -d CampusInsights -E -C -b -I -i db/seed/08-people-risk.sql
sqlcmd -S localhost -d CampusInsights -E -C -b -I -i db/seed/09-living.sql
sqlcmd -S localhost -d CampusInsights -E -C -b -I -i db/seed/10-touchpoints.sql
sqlcmd -S localhost -d CampusInsights -E -C -b -I -i db/seed/11-resident-comms.sql
sqlcmd -S localhost -d CampusInsights -E -C -b -I -i db/seed/12-move-in.sql
sqlcmd -S localhost -d CampusInsights -E -C -b -I -i db/seed/13-mycroft.sql
sqlcmd -S localhost -d CampusInsights -E -C -b -I -i db/seed/14-playbooks.sql
sqlcmd -S localhost -d CampusInsights -E -C -b -I -i db/seed/15-constituents.sql
sqlcmd -S localhost -d CampusInsights -E -C -b -I -i db/seed/16-family-invitations.sql
sqlcmd -S localhost -d CampusInsights -E -C -b -I -i db/seed/17-family-tasks.sql
sqlcmd -S localhost -d CampusInsights -E -C -b -I -i db/seed/18-family-money.sql
sqlcmd -S localhost -d CampusInsights -E -C -b -I -i db/seed/19-family-movein.sql
sqlcmd -S localhost -d CampusInsights -E -C -b -I -i db/seed/20-vendors.sql
sqlcmd -S localhost -d CampusInsights -E -C -b -I -i db/seed/21-crew-jobs.sql
sqlcmd -S localhost -d CampusInsights -E -C -b -I -i db/seed/22-crew-field.sql
sqlcmd -S localhost -d CampusInsights -E -C -b -I -i db/seed/23-crew-review.sql
sqlcmd -S localhost -d CampusInsights -E -C -b -I -i db/seed/24-crew-batches.sql
sqlcmd -S localhost -d CampusInsights -E -C -b -I -i db/seed/25-leasing-content.sql
sqlcmd -S localhost -d CampusInsights -E -C -b -I -i db/seed/26-leasing-tours.sql
sqlcmd -S localhost -d CampusInsights -E -C -b -I -i db/seed/27-leasing-prospect.sql
sqlcmd -S localhost -d CampusInsights -E -C -b -I -i db/seed/28-leasing-funnel.sql
sqlcmd -S localhost -d CampusInsights -E -C -b -I -i db/seed/29-connect-agreements.sql
sqlcmd -S localhost -d CampusInsights -E -C -b -I -i db/seed/30-connect-packages.sql
sqlcmd -S localhost -d CampusInsights -E -C -b -I -i db/02-verify.sql
sqlcmd -S localhost -d CampusInsights -E -C -b -I -i db/mycroft-capture-sim.sql
sqlcmd -S localhost -d CampusInsights -E -C -b -I -i db/mycroft-simulator.sql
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

## Seed shape (property profiles) and known gaps

The seed is still deterministic (fixed codes, hash-based variation, no random numbers), but since the visualisation work it is no longer flat. A table of **property profiles** (`#Prof` in `seed/01-synthetic-seed.sql`) holds each property's story: leased share and its yearly drift, a lease-up ramp, rent and cost levels, renewal rate and trend, delinquency, turn speed, inquiry share, conversion, response time, pace trend, cancellations, expense drift and marketing trend. Every fact generator reads it, so a property behaves the same way in leasing, finance and operations, and the rows follow the scenario catalogue (SCN-001 to SCN-015 in `docs/03`: Westfield Commons strong demand and weak conversion, Union Yard full but costs rising, Pioneer Court renewals falling, Riverbend slow turns, Foundry Lofts behind last year's pace, Lakeside Exchange utility spike from June 2026, Maple Row cancellations, Harborstone renewals improving, Parkline more marketing for little gain, Southbank Landing lease-up).

Volumes now (an approximate guide, `02-verify.sql` prints the exact counts): about 30,000 prospects, 70,000 lead events, up to 15,000 applications (about 75,000 stage events), leases for Fall 2025-26, 2026-27 and 2027-28 (rent follows property, floor plan, building and year), pace curves by year with real year-over-year differences, three renewal cohorts (Fall 2024, 2025, 2026), monthly operating snapshots from each property's opening, about 9,000 work orders, 3,000 unit turns, 6,000 cash applications, 13 monthly receivable snapshots, and marketing spend from 2024-01. The seed takes longer than before (several minutes is normal).

What is still thin, and tracked for later:

1. **Operating snapshots are monthly.** A weekly or daily grain (for zoom and brush on trend charts) needs a schema change and a reading of `sem.fnOccupancyTrend` that the finance and forecast stores do not assume is monthly. Not done.
2. **Lease history stops at Fall 2025-26.** Earlier cohorts (2023-24, 2024-25) have pace snapshots and renewals but no lease agreements.
3. **Some datasets are thin or absent.** Tours exist only as a `TOUR_BOOKED` lead-event type; there is no occupancy event ledger; vendors exist but no purchase orders, invoices or contract lines; SCN-010 (stale feed), SCN-012 (market context) and SCN-013 (shared-cost allocation) need data the schema does not hold yet.
4. **The bed rows do not model offline beds.** All 11,000 `dw.DimBed` rows are `RENTABLE`; offline beds exist only in the monthly operating snapshots (Copperfield House takes up to 14% offline during its 2026 renovation, Riverbend 3%). The snapshot bridge reconciles (rentable + offline = total, available = rentable - leased).
5. **Lease-up properties have fewer months.** Foundry Lofts, Summit Commons and Southbank Landing have snapshots and transactions only from their opening month, so portfolio trends before that date cover fewer properties (the API already reports how many properties each point covers).

These are tracked in `docs/implementation-plan.md` (Phase 1 notes) and will be fixed with fixtures first, as Phase 3 requires.