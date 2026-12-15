# SQL design review

Review of `db/01-schema.sql`, `db/03-roles.sql`, `db/mycroft-simulator.sql`, `db/mycroft-capture-sim.sql`, the `sem` functions and `db/backup-restore-drill.ps1`, dated 2026-12-15.

Method: a static read. A script parsed the schema (289 tables, 2,947 columns, 518 foreign keys, 86 indexes). No script was run, so there are no execution plans or row counts, and the Dapper SQL in `server/` was not reviewed. Every finding is a recommendation until you decide it.

## Status

| Part | Area | Findings | Status |
|---|---|---|---|
| D1 | Indexes (1a, 1b, 1e) | scope-function columns, unindexed foreign keys, audit index | Built, awaiting your schema re-run |
| D2 | Query shape (1c, 1d) | date-key filters, per-row mapping lookup | Built (partly: see below), awaiting your run |
| D3 | Credential and role grants (4b, 4c, 4g) | credential schema, per-procedure execute, collation | Proposed |
| D4 | Audit trail (4d) | actor key, indexes, append-only | Proposed |
| D5 | Type and naming standard (2a to 2f) | widths, VARCHAR/NVARCHAR, scale, names | Proposed, needs decisions |
| D6 | Enumerations and separation (3a, 3b, 3c) | one source for code lists, separation checks | Proposed, needs decisions |
| D7 | Prospect data (3d, 4e, 4f) | one contact record, retention, classification, code hashing | Proposed, needs decisions |
| D8 | Row-level security (4a) | session-context backstop | Proposed, needs decisions |
| D9 | Fact idempotency and lineage (3e) | natural keys, batch column | Proposed |
| D10 | Migration policy (4i) | numbered scripts or edit in place | Decision |

## Summary

The schema is consistent where it matters most: every primary and foreign key is `BIGINT`, every API-facing table has a unique `PublicId`, all timestamps are `DATETIME2(3)` with a `Utc` suffix, there is no `FLOAT` or `MONEY`, and scope grants use an exclusive-arc `CHECK`. The gaps are mostly index coverage, drift in widths and code lists, and security that depends on the application alone.

## What the code does today

### 1. Performance

- **1a. Scope function.** `app.fnAllowedProperty` (01-schema.sql) has five correlated `EXISTS` branches inside one `OR`. The columns it probes have no leading index: `BridgePropertyManagement` (`PropertyKey`, `OrganizationKey`), `BridgePropertyOwnership` (`PropertyKey`, `OwnershipVehicleKey`), `DimProject.PropertyKey`, `FactPartnershipAgreement.PropertyKey`, and the six target columns of `UserScopeGrant`.
- **1b. Foreign keys.** 356 of 518 have no index led by the FK. 52 are `PropertyKey` on fact and app tables, about 70 are child-to-parent links (`FactLeaseEvent.LeaseKey`, `FactWorkOrderEvent.WorkOrderKey`, `ActionComment.ActionItemKey`, `Finding.MonitorRuleVersionKey`), about 106 are user keys, 27 are `DateKey` and 18 are `CurrencyId`. The last three groups need no index.
- **1c. Date filters.** `DateKey` is `YYYYMMDD` and `CK_DimDate_Key` guarantees it, yet `sem.fnWorkOrderBacklog`, `fnFinanceActuals` and others join `DimDate` and filter on `DateValue` or `MonthStartDate`, so date indexes on the fact cannot seek.
- **1d. Mapping lookup.** `sem.fnFinanceActuals` runs `OUTER APPLY (SELECT TOP(1) ... dw.AccountMapping ...)` once per transaction row.
- **1e. Other.** `audit.AuditEvent` has no index. No table has a `ROWVERSION`. No columnstore or compression (not needed at the current size). `NEWID()` for `PublicId` is correct because the clustered key is the identity column.

### 2. Data types

- **2a. Width drift.** About 55 column names differ in type or width: `StatusCode` is `NVARCHAR` 8, 10, 12, 16, 20 or 30; `CategoryCode` and `Title` have 6 widths; `ReferenceCode` 5; `FiscalYear`, `VersionNumber` and `FloorNumber` mix `SMALLINT`, `TINYINT` and `INT`.
- **2b. VARCHAR.** 10 columns in `ops.*` and `app.WinstonOutcome` are `VARCHAR`; about 650 code columns are `NVARCHAR`.
- **2c. Scale.** Money is `DECIMAL(19,4)` in `dw`; `app.FamilyCharge.Amount` is (12,2) and `app.HouseholdBill.Amount` is (9,2). Percentages are (9,6), (7,4), (5,2) and (6,3) with no stated basis.
- **2d. DateKey.** `dw.DimDate.DateKey` is `BIGINT` with 27 or more foreign keys.
- **2e. Names.** `ref` tables and currency and source references use `*Id`; all others use `*Key`. Contact columns are `Email`, `EmailAddress` and `InviteeEmail` at widths 200 and 254; `PhoneText` is unvalidated.
- **2f. JSON.** `app.PageSnapshot.ContentJson` lacks the `ISJSON` check the other 14 have.

### 3. Normalization

- **3a. Code lists.** 234 `CHECK ... IN` lists and 3 `ref` lookup tables. The access-domain list is repeated in three constraints and widened by three drop-and-add blocks. Also repeated: priority (4), notification channel (4), `OPEN`/`DONE` (5), product code (3).
- **3b. No check and no FK.** 79 code columns (23 fact, 15 dimension, 13 in `mycroft`, others). `ref.DataStatus` has 0 references; `ops.DatasetRefresh` and `mycroft.EvaluationRun` store the text.
- **3c. Decisions.** Seven tables carry `Decided*`, others `Approved*` or `Reviewed*`, with three names for the note. Six tables have a second-person `CHECK`; `AccessDelegation`, `PropertyAnnualTarget`, `ProjectStageGate` and `ConnectPackage` do not.
- **3d. Contact copies.** `GivenName`, `Email` and `PhoneText` appear in `LeasingLead`, `LeasingQuestion`, `LeasingTourBooking` and `LeasingProspectProfile`; `LeasingVerification.TargetText` repeats the address; `CrewJobMessage.SenderGivenName` copies a worker name.
- **3e. Facts.** 12 of 60 fact tables have no unique constraint beyond the identity key (`FactLeadEvent`, `FactApplicationStageEvent`, `FactLeaseEvent`, `FactRenewalEvent`, `FactForecastLine`, `FactWorkOrderEvent`, `FactMarketingSpend`, `FactProjectMilestone`, `FactCapitalProjectCost`, `FactPartnershipObligation`, `FactOwnershipDistribution`, `FactEquipmentRepair`). 57 of 60 have no source or batch column.

### 4. Security

- **4a.** No row-level security. Scope is applied by the application only; one principal reads all of `dw`.
- **4b.** `ci_api` has `SELECT, INSERT, UPDATE, DELETE` on all of `app`, which holds `AppUser.PasswordHash`, `RefreshToken.TokenHash`, `Invitation.TokenHash` and `LeasingVerification.CodeHash`. Only `ForecastVersion` and `PageSnapshot` have immutability triggers.
- **4c.** The eight simulator procedures run `EXECUTE AS OWNER` and rewrite fact tables. `03-roles.sql` grants `EXECUTE` on the whole `mycroft` schema. Demonstration databases only, but a future procedure in the schema is executable automatically.
- **4d.** `audit.AuditEvent` has no index, a free-text `ActorSubject NVARCHAR(200)` that can hold an email address, and a free-form `MetadataJson`.
- **4e.** No sensitivity classification, masking or encryption. Prospect tables have no retention column. `stg.InboundRecord.PayloadJson` is kept indefinitely. The backup drill checks checksums but does not encrypt.
- **4f.** `LeasingVerification.CodeHash` is an unsalted SHA-256. If the code is short it can be reversed from a dump. Confirm the code format in the API before deciding.
- **4g.** `UQ_AppUser_Email` depends on the database default collation; the schema sets none.
- **4h.** `seed/01` commits a PBKDF2 hash for the synthetic users. Acceptable for synthetic data; relevant because the project publishes to a test host.
- **4i.** The `01-schema.sql` header says changes after the baseline are numbered scripts (ADR-010), but the file holds in-place `ALTER` blocks and `CLAUDE.md` says to edit it.

## Proposals

- **D1.** One script of indexes: the scope-function columns, the `PropertyKey` and child-to-parent foreign keys, and `audit.AuditEvent` (`OccurredAtUtc`, `ResourcePublicId`). Rewrite `fnAllowedProperty` as `UNION ALL` of seekable branches. Fixture: compare results of old and new functions for every seeded user.
- **D2.** Filter `sem` functions on a date-key range. Resolve account mapping once per account and month. Fixtures in `docs/kpi-fixtures.md` must still match.
- **D3.** Move `PasswordHash` and the token and code hashes to a credential schema with its own role. Grant `EXECUTE` per simulator procedure. Set an explicit case-insensitive collation on emails.
- **D4.** Replace `ActorSubject` text with an actor key or public id, index the audit table, and decide whether it becomes an append-only ledger table (SQL Server 2022).
- **D5.** Write the standard (widths, one string type, scale per measure kind, `*Key` naming, one email and phone shape), then fix outliers. Add a gate test that fails on new drift.
- **D6.** One source for code lists (a `ref` code table or generated `CHECK` text), a `CHECK` on the 79 columns that should have one, and second-person `CHECK`s on the four tables above.
- **D7.** One prospect contact record referenced by leads, questions, tours and profiles; a retention column and a purge job; `ADD SENSITIVITY CLASSIFICATION`; an HMAC with a pepper held outside the database for short codes.
- **D8.** Row-level security keyed on `SESSION_CONTEXT` for resident, prospect and property-scoped tables, as a backstop to the application.
- **D9.** Unique natural keys on the 12 fact tables and a batch column on facts before any real feed.
- **D10.** Choose one migration policy and make the header, ADR-010 and `CLAUDE.md` agree.

## What shipped for D1 and D2, and what changed from the plan

- **D1:** 196 single-column indexes on foreign keys (96 in `dw`, 82 in `app`, 18 in `mycroft`), chosen by rule: property, parent-to-child and hierarchy keys; user, date, currency and `ref`/`ops`/`stg` targets left out. The management and ownership bridge indexes also carry the dates the scope function tests. Three audit indexes (time, resource, actor). All at the end of `01-schema.sql`, re-runnable.
- **D1:** `app.fnAllowedProperty` is rewritten as a semi-join over six seekable branches with the same DENY test. Same signature.
- **D2:** `fnFinanceActuals` aggregates before it applies the mapping; `fnFinanceBudget`, `fnFinanceForecast`, `fnExpenseMonthToDate` and `fnWorkOrderBacklog` filter on `DateKey` ranges. Every old date test stays, so results cannot change.
- **Not done, on purpose:** `fnUnitTurns`, `fnOpenApplications` and `fnExceptionActivity` (the date logic is repeated nine times or is already sargable), and the per-row mapping lookup in `fnFinanceBudget` and `fnFinanceForecast` (lower volume; add it only if a plan shows it).
- **Quick wins done with it (D3 part, D6 part, 2f):** `CK_AccessDelegation_SecondPerson`, `CK_PropertyAnnualTarget_SecondPerson`, `CK_ProjectStageGate_SecondPerson`, `CK_ConnectPackage_SecondPerson` and `CK_PageSnapshot_Json` at the end of `01-schema.sql`; `03-roles.sql` now revokes the schema-wide `EXECUTE` on `mycroft` and grants each of the eight `usp_Sim_*` procedures. The `cdcsim` grant is unchanged (its procedures are a separate set).
- **Found on the way:** the wrong-database guard's `SET NOEXEC OFF` was at line 3200 of `01-schema.sql`, so about 250 lines of later tables ran unguarded. It is now on the last line.
- Fixture: `db/fixtures/design-review-d1-d2-fixture.sql`, `docs/kpi-fixtures.md` section 67.

## Phases

Order by value and risk: D1, D3, D4, D2, D5, D6, D9, D7, D8, D10. Each part is one commit named "Phase N: ...". Each part that changes SQL ends with the run list (`npm run db:gen`, `npm run db:check`, the scripts in order, then `dotnet build` and `dotnet test`), and waits for your result.

## Risks

- D3 and D4 change tables the API reads and writes, so the C# store code and `src/gates/roles.test.ts` change in the same part.
- D5 width changes are metadata-only except where a column is in an index key; check the 900-byte limit.
- D7 and D8 touch the resident, family, crew, leasing and Connect apps and need your sign-off on behaviour.
- D1 and D2 change plans, not results, but only a run against your instance proves the gain.

## Open decisions

1. **DateKey (2d):** allow `INT` for `DimDate` and small dimensions, or keep `BIGINT` everywhere?
2. **Code lists (3a):** a `ref` code table or generated `CHECK` text?
3. **Audit (4d):** append-only ledger table, or a normal table with an actor key and indexes?
4. **Row-level security (4a):** add it, or record in an ADR that scope is application-only?
5. **Prospect retention (4e):** how many days to keep leads, questions and tours?
6. **Verification codes (4f):** what format and length are they today?
7. **Migration policy (4i):** numbered scripts or edit `01-schema.sql`?
8. **Type standard (2a, 2b):** which widths, and keep `NVARCHAR` or move to `VARCHAR` with a UTF-8 collation?
