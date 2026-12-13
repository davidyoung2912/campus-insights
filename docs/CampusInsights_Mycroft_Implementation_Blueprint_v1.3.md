# Campus Insights — Mycroft Implementation Blueprint

**Filename:** `CampusInsights_Mycroft_Implementation_Blueprint_v1.3.md`  
**Version:** 1.3 — Implementation blueprint and executable monitoring specifications  
**Date:** 9 December 2026  
**Product:** Campus Insights  
**Backend assistant:** Mycroft  
**UX assistant:** Winston  
**Status:** Proposed engineering baseline  
**Companion specification:** `CampusInsights_Mycroft_Functional_Requirements_v1.2_Expanded_Persona_Event_Catalogue.md`  
**Database:** `CampusInsights` SQL Server demonstration schema  
**Technology direction:** SQL Server Change Data Capture (CDC), .NET background workers, ASP.NET Core APIs, React/TypeScript PWA

> This is an independent synthetic-data proof of concept. All properties, applicants, leases, financials, employees, vendors, partners and other business records are fictional. This document does not imply authorization, integration or validation by Campus Apartments.

---

# 1. Purpose

Mycroft is the always-on backend intelligence capability behind Winston. It monitors selected Campus Insights data, identifies meaningful business conditions, creates durable findings, routes findings to authorized users, and tracks whether conditions improve, recur or require escalation.

Version 1.2 defines **what Mycroft should monitor and why** across the 16 personas. This complementary Version 1.3 defines **how to build it**: SQL Server CDC, normalized event processing, source dependencies, metric governance, monitor evaluation, findings, audience routing, Winston contracts, simulation, testing and operations.

This blueprint covers:
1. SQL Server CDC strategy, capture configuration, checkpoints, retention and recovery.
2. Source-table and capture-column inventory grounded in the existing SQL model.
3. The dependency chain from SQL change to business event, metric, rule, finding, persona and Winston.
4. A normalized event contract and idempotent processing.
5. A governed metric dictionary.
6. Twenty-eight worked monitor specifications.
7. Finding, evidence, lifecycle, audience and notification requirements.
8. Winston API/tool contracts and interaction patterns.
9. Mycroft persistence model.
10. Synthetic simulation and acceptance testing.
11. Administration, intelligence quality and platform health.
12. Schema gaps, delivery priorities and definition of done.

Where a monitor requires missing data or a workflow not in the current model, it must be marked `NotSupported`, `BlockedByData` or `ShadowOnly`. Mycroft must never turn missing data into zero, infer approval from silence, or state that correlation proves causation.

## 1.1 Governing principle

**Mycroft watches the business. Winston helps the user understand and respond. The user retains decision authority.**

Mycroft owns deterministic monitoring, event correlation, finding lifecycle, evidence lineage, audience resolution, delivery state and recovery detection. Winston owns user-facing explanation, contextual investigation, presentation of options and preparation of permitted actions. Authorized humans make material business decisions.

## 1.2 Success criteria

A useful finding:
- Detects a meaningful condition early enough to matter.
- Has traceable source evidence and governed calculations.
- Identifies entity, period, scope and affected business process.
- Respects source freshness, completeness, sample size and data quality.
- Reaches the right authorized audience without duplicate interruptions.
- Explains why it matters now.
- Offers a reasonable next step, or says no action is currently required.
- Defines how recovery will be recognized.
- Retains history from source change through user outcome.

---

# 2. Relationship to v1.2

Version 1.2 remains the authoritative functional/persona requirements baseline. This file is its engineering companion, not a replacement.

| v1.2 defines | v1.3 makes implementable |
|---|---|
| 16 personas and business responsibilities | Audience resolution, role/scope checks and persona views |
| Business events worth monitoring | SQL sources, captured columns and normalized event types |
| Monitoring frequencies | CDC polling, micro-batch, scheduled and expected-event evaluators |
| Conditions and thresholds | Metric formulas, predicates, materiality, persistence and recovery |
| Cross-persona awareness | One parent finding with authorized persona views |
| Winston capabilities | API payloads, evidence contracts and typed operations |
| Data-trust requirements | Dependency-aware suppression and freshness/completeness policies |
| Synthetic working examples | Repeatable simulation fixtures and acceptance tests |

Persona identifiers remain:

| ID | Persona |
|---|---|
| P01 | Executive Leadership |
| P02 | COO / Portfolio Operations |
| P03 | CFO / Controller / FP&A |
| P04 | Asset Manager / Investment |
| P05 | Regional Manager |
| P06 | Property Manager |
| P07 | Leasing Operations Manager |
| P08 | Leasing / Business Analyst |
| P09 | Marketing Analyst |
| P10 | University Partnership / P3 Manager |
| P11 | Facilities / Maintenance Leader |
| P12 | Procurement / Vendor Manager |
| P13 | Development / Capital Projects Leader |
| P14 | Investor / Ownership Reporting |
| P15 | CIO / Data / Platform Administrator |
| P16 | Legal / Risk / Compliance |

Users may hold multiple personas, but persona selection never broadens authorization. Every finding, evidence item and action is authorized server-side.

---

# 3. Architecture and non-negotiable decisions

## 3.1 Recommended architecture

Implement Mycroft as modules and background workers within the existing ASP.NET Core modular monolith. Do not introduce distributed microservices until scale/deployment needs justify them.

```text
Campus Insights SQL Server
  ├── Selected CDC capture instances
  │      └── CDC change tables/query functions
  │                └── Mycroft CDC adapter
  └── Application transactional outbox
           └── Mycroft domain-event adapter
                    |
                    v
            Normalized event inbox
                    |
            Event normalization/enrichment
                    |
            Dependency resolver and evaluation planner
                    |
            Deterministic rule engine
                    |
             Findings + data-trust state
                    |
            Correlation/parent-child findings
                    |
            Authorization-aware audience resolver
                    |
              +-----+------+
              |            |
          Winston API   Notification dispatcher
              |            |
              +-----+------+
                    |
               Campus Insights PWA
```

## 3.2 Technology baseline

| Area | Recommendation |
|---|---|
| Database change awareness | SQL Server CDC on selected tables |
| Business-semantic events | Transactional outbox for known application operations |
| Processing | .NET hosted background workers |
| Durable state | SQL Server event inbox, checkpoints and evaluation queue |
| Rule engine | Deterministic, versioned .NET evaluators |
| Calculations | Governed semantic metric services/views |
| Findings | Mycroft finding/evidence/lifecycle model |
| API | ASP.NET Core `/api/v1/mycroft/...` |
| Authorization | OIDC/OAuth2 JWT bearer; server-side role and scope |
| UX | React + TypeScript PWA |
| Live updates | Polling initially; SignalR later if justified |
| AI | Winston may use LLM for grounded explanations, never authoritative predicates, severity or access control |

## 3.3 CDC plus application domain events

Use both mechanisms for different purposes.

**CDC** provides database-level awareness, including authorized writes from imports, pipelines or SQL clients that bypass the PWA.

**Application domain events** provide semantics that the application knows at command time, e.g.:
- `Application.Submitted`
- `Application.Approved`
- `LeaseAgreement.Executed`
- `LeaseAgreement.Cancelled`
- `Renewal.OfferAccepted`
- `Forecast.VersionSubmitted`
- `CapitalProject.MilestoneCompleted`

Write outbox records in the same transaction as the application business update. This is application logic, not a SQL trigger. Normalize CDC and outbox inputs into one pipeline and deduplicate correlated representations without losing CDC reconciliation.

## 3.4 Identifier and security invariants

- Every relational PK/FK uses `BIGINT`.
- Every API-addressable entity has a separate `UNIQUEIDENTIFIER PublicId`.
- BIGINT surrogate IDs remain internal.
- Never expose them in URLs, JSON, API payloads, browser state, notifications, exports, JWT claims, Winston tools/context or user-visible logs.
- Resolve PublicIds to BIGINTs only in trusted server-side code after authorization.
- GUIDs are not authorization. Verify identity, scope, permission and operation on every request.
- Numeric business values (money/counts/beds) remain numeric; the restriction applies to surrogate identifiers.

## 3.5 Business logic and human approval boundaries

CDC detects change; Mycroft determines meaning. Do not put long-running calculations, cross-domain logic, notifications or AI calls in SQL triggers.

Mycroft may capture/evaluate, create findings, route notifications, prepare follow-up work and track recovery. It must not autonomously change rents, concessions, budgets, forecasts, journal entries, approve applications/leases/POs/invoices/contracts/capital changes, make legal determinations, issue payments, send external communications, expand user access or alter production thresholds without approval.

Winston may prepare an action. The user sees the exact proposal and confirms where policy requires.

---

# 4. SQL Server CDC design

## 4.1 What CDC provides

SQL Server CDC reads the transaction log asynchronously and records selected changes in capture-instance change tables. Query functions expose changes over bounded LSN ranges. An update can be consumed as after-image-only or with before/after images.

CDC gives Mycroft:
- Insert/update/delete awareness on selected tables.
- Captured column values and operation metadata.
- Transaction ordering metadata through LSN and sequence values.
- A queryable/replayable change feed within the retention/validity window.
- Coverage independent of which authorized process wrote the row.

CDC is not a business-event model. A financial row change is not automatically a finding that NOI deteriorated. Mycroft must combine the change with semantic calculations and governed rules.

## 4.2 Validate version, edition and hosting

Before implementation verify SQL Server version, edition, hosting model, SQL Server Agent, recovery/backup behavior, permissions and operational owner. The currently published SQL Server 2025 feature matrix lists CDC in Standard and Enterprise but not Express; SQL Server Agent is unavailable in Express. Verify the matrix for the actual deployment. See references in section 24.

CDC administration requires elevated privileges. The Mycroft runtime identity should receive only the permissions needed to read configured CDC metadata/functions and Mycroft state, not general `db_owner`.

## 4.3 Capture-instance strategy

Enable CDC at database level and on a selected allow-list of tables. Use stable names such as:
- `mycroft_FactApplication`
- `mycroft_FactApplicationStageEvent`
- `mycroft_FactLeaseAgreement`
- `mycroft_FactRenewalEvent`
- `mycroft_FactFinancialTransaction`

Capture only columns needed for entity resolution, metric invalidation and rule evaluation. Do not capture every column or sensitive text by default.

Use before/after update images where the rule requires comparison. If only current state is needed, treat CDC as metric invalidation and query the current semantic state during evaluation.

SQL Server allows at most two concurrent capture instances per source table. Plan capture-instance versioning/cutover when captured columns change.

## 4.4 LSN polling and checkpointing

The CDC adapter:
1. Loads the active capture-instance registry.
2. Reads minimum valid LSN and maximum captured LSN.
3. Compares the persisted committed checkpoint to minimum valid LSN.
4. Selects a bounded LSN interval using documented helper functions.
5. Reads changes with generated capture-instance functions.
6. Preserves `__$start_lsn`, `__$seqval`, `__$operation` and update-mask metadata as appropriate.
7. Normalizes and durably stores events using idempotency keys.
8. Advances checkpoint only after all events in the interval are durably stored.
9. Continues from the next LSN.

Use `sys.fn_cdc_get_min_lsn`, `sys.fn_cdc_get_max_lsn`, `sys.fn_cdc_increment_lsn`, `cdc.fn_cdc_get_all_changes_<capture_instance>` and documented LSN/time mapping functions. Never construct LSN values manually; respect capture-instance validity intervals.

Persist:
- Database/capture-instance code.
- Source schema/table and operation.
- Start LSN and sequence value.
- Capture timestamp if available.
- Internal source row key.
- Source PublicId where present.
- Changed-column mask/list.
- Event contract/source schema version.
- Ingestion batch/correlation identity.

A transaction may update several tables. Preserve ordering metadata but do not assume all related CDC rows are visible to a business evaluator at exactly the same instant. Coalesce the LSN interval or wait for a batch-completion marker before evaluating cross-table conditions.

## 4.5 Idempotency and replay

Assume at-least-once processing. A worker may restart after persisting events but before checkpoint update.

Build a stable identity from database, capture instance, LSN, sequence, operation and source row identity. Enforce uniqueness in the event inbox. Re-reading an event must not create duplicate findings or notifications.

Replay is explicit, scoped and audited; it records operator/run, uses the correct rule version and never resends historic notifications by default. External side effects are separate from event replay.

## 4.6 Retention and checkpoint gaps

CDC retention must exceed expected outage plus detection, response and recovery time with a safety margin. Do not assume the default retention is enough.

If a checkpoint is older than the minimum available LSN:
- Mark `CheckpointGap`.
- Stop claiming complete event history.
- Raise a P15 finding.
- Identify affected rules/metrics and missing period.
- Reconcile current source state against trusted Mycroft state.
- Perform controlled snapshot/re-baseline.
- Mark findings `HistoryIncomplete` if appropriate.
- Resume only after documenting the gap and new checkpoint.

Never silently skip a gap.

## 4.7 Schema evolution

Maintain source schema versions. Migrations declare captured-column/key/meaning changes. At startup, validate actual CDC metadata against the registry.

If a captured field disappears, changes type or meaning, quarantine incompatible events, stop the affected adapter/dependent rules, raise a P15 finding, migrate and cut over the capture instance, reconcile/backfill where feasible and retain the old version metadata. Never guess at unknown payload shapes.

## 4.8 CDC health monitoring

Monitor capture/cleanup job state, LSN progression, capture lag relative to transaction activity, minimum LSN/checkpoint, retention headroom, change-table size, transaction-log pressure, rows read, poll duration, ingestion/evaluation lag, worker backlog and throughput.

A quiet table is not automatically a stalled stream. Consider job state, database activity and LSN progress together.

## 4.9 Starting cadences

These are initial targets to validate under load, not guarantees.

| Activity | Initial target |
|---|---|
| SQL CDC capture | Continuous under SQL Server capture process |
| Mycroft CDC poll | 5–15 seconds |
| Urgent event-to-finding | Target <1 minute after required data is available |
| Burst consolidation | 1–5 minutes |
| Operational aging scan | 15 minutes |
| Expected deadline scan | Daily; hourly near critical deadline |
| Source freshness | 5–15 minutes around expected feed schedule |
| Daily leasing/operations | After complete source refresh |
| Weekly cohorts/trends | Weekly after completeness |
| Finance period evaluation | After period data load; provisional daily only if labelled |
| CDC/worker health | 1–5 minutes |
| Rule quality review | Weekly operations; monthly business owner |

Capture cadence is not business notification cadence. A row may be captured immediately, coalesced for two minutes, wait for batch completion and only then create a finding.

---

# 5. SQL source inventory and CDC capture plan

The inventory below is grounded in the existing Campus Insights SQL provisioning and API design. Verify exact deployed column names/types before enabling CDC. Candidate columns are an allow-list proposal, not a requirement to capture every field.

**Tiers:** Tier 0 = initial; Tier 1 = early expansion; Tier 2 = conditional on richer model/populated data. Exclude sensitive/irrelevant tables by default.

## 5.1 Leasing and demand

| Table | Tier | Candidate captured fields | Monitor use / personas | Caveat |
|---|---:|---|---|---|
| `dw.FactProspect` | 0 | `PropertyKey`, `LeadSourceKey`, `FirstInquiryDateKey`, `ProspectStatusCode` | Funnel/source/status; P07/P08/P09 | Exclude applicant PII from broad payload |
| `dw.FactLeadEvent` | 0 | `ProspectKey`, `PropertyKey`, `EventDateKey`, `EventTypeCode`, `ResponseMinutes`, `CampaignCode` | Response/funnel/campaign; P07/P08/P09 | Not full omnichannel conversation history |
| `dw.FactApplication` | 0 | `ProspectKey`, `PropertyKey`, `CreatedDateKey`, `CurrentStageCode`, `ApplicationStatusCode`, `DecisionDateKey` | Stage and queue; P06/P07/P08/P05 | Event history is better for dwell |
| `dw.FactApplicationStageEvent` | 0 | `ApplicationKey`, `ProspectKey`, `PropertyKey`, `LeaseStageKey`, `EventDateKey`, `EventAtUtc`, `OutcomeCode` | Stage dwell/transition/loops; P07/P08/P05 | Preferred sequence source |
| `dw.FactLeaseAgreement` | 0 | `PropertyKey`, `AcademicTermKey`, `ProspectKey`, `ExecutedDateKey`, `LeaseStartDateKey`, `LeaseEndDateKey`, `LeaseStatusCode`, `ContractualMonthlyRent`, `TotalConcessionAmount`, `IsRenewal`, `AllocatedBedCount` | Leasing/cancellation/rent/occupancy; P03/P04/P05/P06/P07/P01 | Charges are not GL revenue |
| `dw.FactLeaseEvent` | 0 | `LeaseKey`, `EventDateKey`, `EventTypeCode`, `EventAtUtc`, `EventReasonCode` | Cancellation/amendment/lifecycle; P06/P07/P08/P04 | Avoid relying only on current state |
| `dw.FactLeaseChargeSchedule` | 0 | `LeaseKey`, `ChargeDateKey`, `ChargeTypeCode`, `ChargeAmount`, `IsConcession`, `CurrencyId` | Charge/concession; P03/P04/P07 | Check duplicate agreement/charge representation |
| `dw.FactRenewalEvent` | 0 | `PropertyKey`, `AcademicTermKey`, `EventDateKey`, `RenewalCohortCode`, `EligibleBeds`, `OffersSentBeds`, `AcceptedBeds`, `ExecutedRenewalBeds`, `DeclinedBeds`, `PendingBeds` | Renewal coverage; P07/P06/P05/P04/P01 | Aggregate counts, not lease-level offer history |
| `dw.FactLeasingPaceSnapshot` | 0 | `PropertyKey`, `AcademicTermKey`, `SnapshotDateKey`, `DaysBeforeTermStart`, `TargetBeds`, `GrossLeasedBeds`, `CancelledBeds`, `NetLeasedBeds`, `LeadCount`, `ApplicationCount`, `ExecutedLeaseCount` | Pace; P07/P05/P04/P02/P01 | Snapshot; do not sum across dates |
| `dw.BridgeLeaseSpaceAllocation` | 0 | `LeaseKey`, `PropertyKey`, `UnitKey`, `BedKey`, `AllocationQuantity`, `EffectiveStartDate`, `EffectiveEndDate`, `AllocationGrainCode` | Lease/inventory impact; P06/P07/P05 | Internal key only; bridge may lack PublicId |

## 5.2 Occupancy, inventory and facilities

| Table | Tier | Candidate fields | Monitor use / personas | Caveat |
|---|---:|---|---|---|
| `dw.FactPropertyOperatingSnapshot` | 0 | `PropertyKey`, `SnapshotDateKey`, `AcademicTermKey`, `TotalBedCapacity`, `RentableBeds`, `OfflineBeds`, `PhysicalOccupiedBeds`, `LeasedBeds`, `AvailableBeds`, `ReadyVacantBeds` | Occupancy/inventory; P06/P05/P02/P04/P01 | Semi-additive snapshot |
| `dw.FactWorkOrder` | 0 | `PropertyKey`, `UnitKey`, `BedKey`, `VendorKey`, `OpenedDateKey`, `CompletedDateKey`, `CategoryCode`, `PriorityCode`, `StatusCode`, `EstimatedCost`, `ActualCost` | Backlog/cost; P11/P06/P05/P02/P12/P03 | No full response/acceptance SLA timestamps |
| `dw.FactWorkOrderEvent` | 0 | `WorkOrderKey`, `EventDateKey`, `EventAtUtc`, `EventTypeCode` | Progression/recurrence; P11/P06/P05 | Capture notes only if justified/classified |
| `dw.FactUnitTurn` | 0 | `PropertyKey`, `UnitKey`, `MoveOutDateKey`, `TurnStartDateKey`, `ReadyDateKey`, `TurnStatusCode`, `TurnCost`, `RequiredReadyDate` | Turn readiness; P06/P11/P05/P02 | Basic readiness source |
| `dw.DimUnit` | 1 | `PropertyKey`, `UnitStatusCode`, `IsRentable`, `BedCapacity` | Unit status; P06/P11/P05 | Add history for historical status analysis |
| `dw.DimBed` | 1 | `PropertyKey`, `UnitKey`, `IsRentable`, `InventoryClassCode` | Bed capacity/eligibility; P06/P05 | Current state not full history |

## 5.3 Finance and planning

| Table | Tier | Candidate fields | Monitor use / personas | Caveat |
|---|---:|---|---|---|
| `dw.FactFinancialTransaction` | 0 | `PropertyKey`, `LegalEntityKey`, `AccountKey`, `PostingDateKey`, `AccountingDateKey`, `CurrencyId`, `Amount`, `VendorKey`, `ProjectKey`, `SourceSystemId`, `SourceRecordCode` | Actual/NOI/variance; P03/P04/P05/P02/P12/P13/P01 | Description not needed for most rules |
| `dw.FactBudgetLine` | 0 | `PropertyKey`, `LegalEntityKey`, `AccountKey`, `PeriodDateKey`, `PlanVersionKey`, `CurrencyId`, `BudgetAmount` | Budget variance; P03/P04/P05/P01 | Use approved plan |
| `dw.FactForecastLine` | 0 | `PropertyKey`, `LegalEntityKey`, `AccountKey`, `PeriodDateKey`, `PlanVersionKey`, `ScenarioKey`, `CurrencyId`, `ForecastAmount` | Forecast drift; P03/P04/P05/P01 | Govern scenario/version |
| `dw.FactReceivableSnapshot` | 0 | `PropertyKey`, `LegalEntityKey`, `SnapshotDateKey`, `AgingBucketCode`, `OpenBalance`, `PastDueBalance`, `CurrencyId` | Aging; P03/P06/P05/P02/P01 | Snapshot, select as-of |
| `dw.FactCashApplication` | 1 | `PropertyKey`, `LegalEntityKey`, `ApplicationDateKey`, `CashReferenceCode`, `AppliedAmount`, `CurrencyId`, `ApplicationTypeCode` | Cash application; P03 | Applied amount alone does not prove unapplied cash |
| `dw.DimAccount` | 0 | `StatementSectionCode`, `AccountCategoryCode`, `IsOperatingRevenue`, `IsOperatingExpense`, `IsContraRevenue`, `IsCapital`, `NormalBalanceCode`, `IsActive` | Classification; P03/P04/P01 | Version/effective-date mapping preferred |
| `dw.DimPlanVersion` | 0 | `PlanTypeCode`, `FiscalYear`, `VersionNumber`, `ApprovalStatusCode`, `CreatedDate`, `IsCurrent` | Plan selection; P03/P04/P14/P01 | Change may invalidate many metrics |
| `ref.Currency` | 1 | `CurrencyCode`, `DecimalPlaces`, `IsActive` | Currency metadata | No FX rates |
| `dw.DimLegalEntity` | 1 | `CurrencyId`, confidentiality and active-state fields | Financial scope; P03/P14/P16 | Confidentiality affects routing |

## 5.4 Projects, marketing, vendor and partnerships

| Table | Tier | Candidate fields | Monitor use / personas | Caveat |
|---|---:|---|---|---|
| `dw.DimProject` | 1 | `PropertyKey`, `ProjectTypeCode`, `ProjectStatusCode`, `BaselineStartDate`, `BaselineEndDate`, `ApprovedBudget`, `CurrencyId` | Project status; P13/P04/P03/P02/P01 | Approved budget ≠ forecast-at-completion |
| `dw.FactProjectMilestone` | 1 | `ProjectKey`, `MilestoneCode`, `BaselineDate`, `ForecastDate`, `ActualDate`, `MilestoneStatusCode`, `IsCritical` | Slippage; P13/P02/P05/P01 | No full baseline-version history |
| `dw.FactCapitalProjectCost` | 1 | `ProjectKey`, `PropertyKey`, `CostDateKey`, `CostTypeCode`, `CostStatusCode`, `CostAmount`, `CurrencyId` | Capital cost; P13/P03/P04/P01 | Validate actual/committed/pending mapping |
| `dw.DimVendor` | 1 | `VendorCategoryCode`, `IsActive` | Vendor concentration; P12/P11/P13 | No full parent/contract/SLA model |
| `dw.FactMarketingSpend` | 1 | `PropertyKey`, `LeadSourceKey`, `SpendDateKey`, `CampaignCode`, `SpendAmount`, `CurrencyId` | Spend-to-funnel; P09/P07/P08/P03 | Attribution may be incomplete |
| `dw.FactPartnershipAgreement` | 2 | `UniversityKey`, `PropertyKey`, `AgreementTypeCode`, `AgreementStatusCode`, `EffectiveStartDate`, `EffectiveEndDate`, `IsConfidential` | Agreement status; P10/P16/P01 | Confidentiality must be enforced |
| `dw.FactPartnershipObligation` | 2 | `PartnershipAgreementKey`, `ObligationCode`, `DueDate`, `ObligationStatusCode`, `EvidenceStatusCode`, `InternalOwnerRoleCode` | Deadlines; P10/P16/P02 | Monitor populated structured obligations only |

## 5.5 Pipeline, quality, metrics, actions and authorization

| Table | Tier | Candidate fields | Monitor use / personas | Caveat |
|---|---:|---|---|---|
| `stg.IngestionBatch` | 0 | `DatasetCode`, `StartedAtUtc`, `CompletedAtUtc`, `StatusCode`, `RowsReceived`, `RowsAccepted`, `RowsRejected`, watermarks | Batch completion/failure; P15 | Evaluation barrier |
| `stg.RejectRecord` | 1 | `RuleCode`, `SeverityCode`, `RejectedAtUtc`, inbound reference | Quality; P15 | Never expose raw payload |
| `ops.PipelineRun` | 0 | `PipelineCode`, `StartedAtUtc`, `CompletedAtUtc`, `StatusCode`, `RowsRead`, `RowsWritten`, `RowsRejected` | Pipeline health; P15 | Expected-event source |
| `ops.DatasetRefresh` | 0 | `DatasetCode`, `SourceSystemId`, `PipelineRunKey`, `LastRefreshAtUtc`, `NextExpectedAtUtc`, `DataStatusCode`, `RowsLoaded`, `DataVersion` | Freshness; P15/all dependent personas | Core dependency |
| `ops.DataQualityResult` | 0 | `DataQualityRuleKey`, `PipelineRunKey`, `EvaluatedAtUtc`, `StatusCode`, `FailedRecordCount` | Quality; P15/domain owner | Link severity and dataset |
| `ops.MetricDefinition` | 0 | `MetricCode`, `FormulaText`, `UnitCode`, `AggregationRule`, `CertificationStatusCode`, `DefinitionVersion`, `IsActive` | Definition drift; P03/P04/P08/P15/P14 | Version changes |
| `app.ActionItem` | 0 | `ExceptionKey`, `PropertyKey`, `ProjectKey`, `AssignedToUserKey`, `PriorityCode`, `StatusCode`, `DueDate`, `CompletedAtUtc` | Overdue actions; all personas | Existing action workflow |
| `app.Exception` | 0 | Exception code/type/severity/status, scope, metric, exposure, detected/resolved timestamps | Legacy issue bridge | Avoid dual authority |
| `app.UserRole` | 1 | User/role refs and effective dates | Role changes; P15/P16 | Invalidate audience cache |
| `app.UserScopeGrant` | 1 | User, scope type, target PublicId, grant type, effective dates | Scope change; P15/P16 | Recheck at read time |
| `app.RolePermission` | 1 | Role/permission refs | Permission change; P15/P16 | Audit changes |
| `audit.AuditEvent` | 0 | Governed audit metadata | Security/admin; P15/P16 | Avoid recursive CDC of Mycroft writes |

## 5.6 Exclusions and privacy

Do not enable CDC on every table. Exclude static references without a rule dependency, dashboards/preferences, large staging payloads, report binaries, applicant/resident PII without explicit approved need, and Mycroft's own finding/event/notification tables. Monitor Mycroft with application telemetry/audit to avoid recursive event amplification.

Every captured column needs a purpose, sensitivity class, retention policy and dependent-rule list.

---

# 6. Dependency graph: change to Winston

## 6.1 Canonical chain

`SQL source table/column → CDC capture instance → normalized event → business entity → semantic metric → rule version → finding → authorized persona → Winston interaction`

This is many-to-many: one change can invalidate several metrics; one metric uses several tables; one metric may feed several rules; one finding may have many events/evidence records and several authorized persona views.

## 6.2 Dependency registries

Maintain versioned registries for:
- Source table/capture instance/schema version.
- Source column allow-list/sensitivity.
- Metric source dependencies.
- Metric code/owner/formula version/grain/status.
- Rule code/owner/version/state/persona support.
- Rule-to-metric dependencies.
- Rule-to-normalized-event dependencies.
- Audience role/persona/scope policies.
- Action templates/approval levels.

Rule or metric changes create immutable versions. A finding records the exact rule and metric versions used.

## 6.3 Affected-rule planning

Do not execute every rule for every CDC row.

For each normalized event:
1. Identify source, changed columns and entity.
2. Resolve property/region/term/legal entity/project/vendor/partner scope.
3. Find only dependent rules.
4. Determine immediate, micro-batch, batch-complete, scheduled or expected-event mode.
5. Enqueue by deduplicated rule/version/entity/grain/window.
6. Evaluate once after coalescing and retain source-event references.

An application-stage change should enqueue stage/queue monitors, not portfolio P&L.

## 6.4 Example dependency map

| Source change | Metric invalidation | Rules | Personas |
|---|---|---|---|
| `FactApplication.CurrentStageCode` | Active apps by stage | LEAS-001/002/003 | P06/P07/P08/P05 |
| `FactApplicationStageEvent.EventAtUtc` | Stage age/transition rate | LEAS-001/002 | P07/P08/P05 |
| `FactLeaseAgreement.LeaseStatusCode` | Gross/net leased beds | LEAS-003/004/005 | P06/P07/P05/P01 |
| `FactLeasingPaceSnapshot.NetLeasedBeds` | Pace/gap | LEAS-004 | P07/P05/P04/P02/P01 |
| `FactRenewalEvent.OffersSentBeds` | Renewal offer coverage | LEAS-006 | P07/P06/P05/P04 |
| `FactFinancialTransaction.Amount` | Actual/NOI/variance | FIN-001/002/003 | P03/P04/P05/P01 |
| `FactBudgetLine.BudgetAmount` | Budget baseline/variance | FIN-001/003 | P03/P04/P01 |
| `FactForecastLine.ForecastAmount` | Forecast drift | FIN-004 | P03/P04/P05/P01 |
| `FactWorkOrder.StatusCode` | Open backlog/age | OPS-001/002 | P11/P06/P05/P02 |
| `FactUnitTurn.TurnStatusCode` | Readiness/turn cycle | OPS-003/004 | P06/P11/P05/P02 |
| `FactProjectMilestone.ForecastDate` | Schedule variance | CAP-001 | P13/P02/P05/P01 |
| `DatasetRefresh.DataStatusCode` | Metric freshness | DATA-001 | P15 + affected consumers |
| `DataQualityResult.StatusCode` | Data trust | DATA-002 | P15 + domain owners |
| CDC checkpoint/LSN | Capture lag/replayability | DATA-003/004 | P15 |

## 6.5 Direct-event vs metric invalidation

A stage transition is a direct event. A financial transaction normally invalidates a property/account/period metric. Account mapping changes may invalidate historical NOI. Metric-definition changes invalidate dependent metrics/rules. Batch completion tells Mycroft the consolidated source is ready for evaluation.

Support direct event predicates and state/metric reevaluation.

---

# 7. Normalized event contract

## 7.1 Event categories

Use a small controlled vocabulary:
- `SourceRowChanged`
- `DomainOperationCompleted`
- `SourceBatchCompleted`
- `DataQualityEvaluated`
- `MetricDefinitionChanged`
- `AuthorizationChanged`
- `ScheduledEvaluationDue`
- `MycroftOperationalStateChanged`

## 7.2 Event envelope

Illustrative contract:

```json
{
  "eventPublicId": "GUID",
  "eventContractVersion": "1.0",
  "eventCategory": "SourceRowChanged",
  "eventType": "leasing.application.stage-updated",
  "source": {
    "systemCode": "CampusInsightsSql",
    "schema": "dw",
    "table": "FactApplication",
    "captureInstance": "mycroft_FactApplication",
    "captureMethod": "CDC"
  },
  "change": {
    "operation": "Update",
    "startLsn": "opaque-cdc-lsn",
    "sequenceValue": "opaque-cdc-sequence",
    "changedColumns": ["CurrentStageCode", "ApplicationStatusCode"]
  },
  "entity": {
    "entityType": "Application",
    "entityPublicId": "GUID"
  },
  "scope": {
    "propertyPublicId": "GUID",
    "academicTermPublicId": "GUID"
  },
  "occurredAtUtc": "2026-12-09T18:00:00Z",
  "capturedAtUtc": "2026-12-09T18:00:04Z",
  "correlationPublicId": "GUID",
  "causationPublicId": null,
  "payloadReference": "internal-event-payload-reference",
  "sensitivityCode": "BusinessOperational",
  "dataVersion": "source-schema-version"
}
```

Do not include unneeded row values. Internal processing records may contain protected internal source keys; API/Winston/PWA payloads use PublicIds only.

Requirements:
- Events immutable after acceptance; processing state separate.
- Unique idempotent event identity.
- Source/CDC/outbox provenance and schema version.
- Distinct source, capture, ingestion and evaluation timestamps.
- Preserve transaction ordering metadata.
- Deletes create tombstones with entity identity where available.
- Unknown schemas are quarantined.
- Sensitivity and retention explicit.
- Replay cannot repeat external effects by default.

---

# 8. Metric dictionary and calculation governance

Every metric-driven rule references a stable metric code and immutable version. A metric definition has owner, formula, numerator/denominator, grain, roll-up, calendar/timezone, inclusion/exclusion, currency policy, source dependencies, freshness, minimum sample, certification, known limitations, version and effective date.

## 8.1 Initial metric dictionary

| Metric code | Definition | Source/grain | Guardrail |
|---|---|---|---|
| `LEASING_PACE_ATTAINMENT` | Net leased beds ÷ target beds | Pace snapshot; property/term/date | Target positive; compare equivalent days-before-term |
| `LEASING_PACE_GAP_BEDS` | Expected cumulative target less net leased beds | Approved target curve + pace | Full time-phased curve may need extension |
| `GROSS_TO_NET_LEASE_LOSS` | Cancelled beds ÷ gross leased beds | Pace/lease events | Count cancellation once |
| `APPLICATION_STAGE_AGE_HOURS` | Now minus latest valid stage-entry time | Stage events; application | Exclude terminal/paused stages |
| `APPLICATION_STAGE_TRANSITION_RATE` | Applications entering next stage ÷ eligible prior-stage cohort | Stage events | Maturity and sample-size guards |
| `LEAD_RESPONSE_MINUTES` | Source response minutes or creation-to-first-contact elapsed time | Lead events | Stored field may not represent full lifecycle |
| `RENEWAL_OFFER_COVERAGE` | Offered beds ÷ eligible beds | Renewal event | Offer/acceptance/execution distinct |
| `RENEWAL_EXECUTION_RATE` | Executed renewal beds ÷ governed denominator | Renewal event | Define eligible vs accepted denominator |
| `LEASE_CONCESSION_RATIO` | Concession value ÷ defined contractual lease value | Agreement/charge schedule | Avoid duplicate representation |
| `PHYSICAL_OCCUPANCY_RATE` | Physically occupied beds ÷ rentable beds | Operating snapshot | Different from leased beds |
| `LEASED_BED_UTILIZATION` | Leased beds ÷ rentable beds | Operating snapshot | Future lease is not physical occupancy |
| `NOI` | Approved operating revenue less operating expenses | Transactions/account mapping | No certification without close/quality |
| `BUDGET_VARIANCE` | Actual minus approved budget | Actual/budget by account/entity/period | Favorability follows account classification |
| `BUDGET_VARIANCE_PCT` | Variance ÷ absolute budget | Same | Guard zero/immaterial denominator |
| `FORECAST_VARIANCE` | Difference between comparable forecast versions or actual and forecast | Forecast/actual | Match scenario/currency/period |
| `EXPENSE_RUN_RATE` | Period-to-date spend ÷ elapsed days × period days | Transactions | Label linear estimate as assumption |
| `RECEIVABLE_PAST_DUE_RATIO` | Past-due balance ÷ open balance | Receivable snapshot | Select one snapshot |
| `WORK_ORDER_OPEN_AGE_DAYS` | As-of date minus opened date for non-terminal orders | Work order | Date grain until timestamps exist |
| `WORK_ORDER_RECURRENCE_RATE` | Repeat same-category asset/unit incidents ÷ eligible orders | Work orders/events | Requires stable issue taxonomy |
| `TURN_ON_TIME_RATE` | Turns ready by required date ÷ turns due | Unit turn | Requires valid dates |
| `PROJECT_MILESTONE_SLIP_DAYS` | Forecast minus baseline; actual minus baseline when complete | Project milestone | Baseline version history absent |
| `PROJECT_COST_TO_BUDGET_RATIO` | Eligible actual/committed costs ÷ approved budget | Project cost | Validate statuses/no duplicate spend |
| `MARKETING_COST_PER_APPLICATION` | Spend ÷ attributed applications | Spend/funnel | Attribution and cohort maturity |
| `PARTNERSHIP_OBLIGATION_DAYS_TO_DUE` | Due date minus now | Obligation register | Structured obligations only |
| `DATASET_FRESHNESS_AGE` | Now minus last successful refresh | Dataset refresh | Dataset-specific schedule |
| `DATA_QUALITY_FAILURE_COUNT` | Failed records/rules per dataset/run | Quality/pipeline | Separate rule count from record count |
| `CDC_CAPTURE_LAG_SECONDS` | Database time minus mapped max captured-LSN time | CDC metadata | Combine with job/activity |
| `MYCROFT_EVENT_BACKLOG_AGE` | Now minus oldest accepted unprocessed event | Event inbox | Segment by source/priority |

## 8.2 Aggregation/time/currency

- Do not compare currencies without an approved FX source/policy. `ref.Currency` defines currency metadata, not exchange rates.
- Distinguish accounting date and posting date.
- Compare like-for-like fiscal periods and academic-term milestones.
- Occupancy and receivables snapshots are semi-additive; do not sum across dates.
- Do not average percentages without weighting denominators.
- Portfolio occupancy is sum occupied beds divided by sum capacity, not the mean of property rates.
- Attach scope, grain, period, metric version, freshness and status to each finding's evidence.

---

# 9. First implementation catalogue — 28 worked monitoring rules

The 28 monitors below make the v1.2 examples implementable. Thresholds are configurable and must be calibrated by named business owners. A rule is enabled only when its source data is present, complete and governed.

## 9.1 Leasing and applications

### LEAS-001 — Application stage aging
- **Owner/audience:** P07; P06/P05/P08 views.
- **Sources:** `FactApplication`, `FactApplicationStageEvent`, `DimLeaseStage`.
- **CDC:** Application create/status/stage update; stage event insert.
- **Cadence:** Event-driven plus 15-minute active-app scan.
- **Predicate:** Active non-terminal application where `now - latest valid stage entered timestamp` exceeds the stage-specific SLA.
- **Required extension/config:** Current stage dimension lacks a full SLA policy; define stage SLA, business calendar, pause/exclusion and escalation rules.
- **Consolidation:** One finding per application/current stage; property roll-up for managers.
- **Guards:** Exclude withdrawn/declined/terminal and approved pauses. Missing stage history is a data-quality issue, not evidence of aging.
- **Severity:** Stage age, SLA multiple, term proximity and affected beds.
- **Winston:** “Eight active applications are beyond expected processing time. Five are in review; three have no subsequent stage event.” Show authorized list, aging, ownership and property comparison.
- **Action/recovery:** Prepare queue review. Recover when stage advances or valid terminal/approved exception recorded.
- **Acceptance:** Create applications, advance test clock, verify boundary and recovery behavior.

### LEAS-002 — Stage loop/rework
- **Owner/audience:** P07/P08; P05/P06 summaries.
- **Sources:** `FactApplicationStageEvent`, `FactApplication`.
- **Cadence:** Event-driven after coalescing; daily sequence scan.
- **Predicate:** Repeated return sequence such as A→B→A, or stage re-entry above count/window.
- **Consolidation:** Per application pattern; property cluster after minimum cohort count.
- **Guards:** Complete ordered history; exclude coded administrative corrections. Similar notes do not prove common cause.
- **Severity:** Re-entry count, elapsed time, criticality and cohort size.
- **Winston:** Show transition path/time lost; describe a possible rework pattern, not an invented cause.
- **Action/recovery:** Draft process review; recover when recurrence falls below threshold for observation period.
- **Acceptance:** Test one app and cohort; no alert per row event.

### LEAS-003 — Approved application to lease handoff delay
- **Owner/audience:** P07/P06; P05 summary.
- **Sources:** `FactApplication`, `FactApplicationStageEvent`, `FactLeaseAgreement`, `FactLeaseEvent`.
- **Cadence:** Event-driven on approval/lease-ready; 15-minute follow-up scan.
- **Predicate:** Eligible application reaches lease-ready stage but no linked lease appears within configured interval.
- **Consolidation:** Per application; property summary.
- **Guards:** Prospect join can be ambiguous when several applications exist for one prospect. Prefer explicit `ApplicationKey` relation or bridge; never guess.
- **Severity:** Handoff age, term proximity and beds.
- **Winston:** “Four approved applications have no corresponding lease; two relate to the upcoming term.” Show join evidence and ambiguity.
- **Action/recovery:** Lease setup task; resolve when matching lease/approved exception exists.
- **Acceptance:** Test unique and ambiguous mappings.

### LEAS-004 — Leasing pace shortfall/deterioration
- **Owner/audience:** P07/P05/P04/P02/P01.
- **Sources:** `FactLeasingPaceSnapshot`, lease agreement/event, applications, academic term.
- **Cadence:** After complete daily snapshot; event-driven reevaluation after material lease/cancellation.
- **Predicate:** Net leased beds ÷ target falls below approved milestone by configured gap for consecutive snapshots, or crosses urgent threshold during critical term window.
- **Consolidation:** Property/term; region and portfolio parent without double-counting.
- **Guards:** Positive target; equivalent days-before-term; complete snapshot; cancellations counted once. Full time-phased target curve may need extension.
- **Severity:** Bed gap, days to term, recent velocity and persistence.
- **Winston:** Achieved/expected pace, gap, remaining days, contributors; funnel detail for P07 and portfolio exposure for P01.
- **Action/recovery:** Prepare recovery review; recover after separate recovery threshold holds for configured snapshots.
- **Acceptance:** Sustained gap, new lease and hysteresis tests.

### LEAS-005 — Lease cancellation spike
- **Owner/audience:** P07/P06/P05/P04/P01.
- **Sources:** `FactLeaseEvent`, `FactLeaseAgreement`, allocation and pace snapshot.
- **Cadence:** Event-driven cancellation; daily cohort analysis.
- **Predicate:** Cancelled beds or cancellation rate exceeds absolute and baseline-relative tolerance by property/term.
- **Consolidation:** Property/term/reason cohort; regional parent.
- **Guards:** Count each lease once; validate event type; exclude test corrections. Missing current row is not cancellation evidence.
- **Severity:** Beds lost, timing, reasons and remaining term.
- **Winston:** Show count, bed impact and recorded reasons; do not speculate if blank.
- **Action/recovery:** Retention review where permitted; recover when rate returns within range or disposition approved.
- **Acceptance:** Duplicate cancellation events do not inflate counts.

### LEAS-006 — Renewal offer coverage/execution risk
- **Owner/audience:** P07/P06/P05/P04/P01.
- **Sources:** `FactRenewalEvent`, lease and term dimensions.
- **Cadence:** Daily after refresh; hourly near deadline.
- **Predicate:** Offers sent/eligible or executed renewals/eligible falls below cumulative target for time remaining.
- **Consolidation:** Property/term/renewal cohort.
- **Guards:** Offer, acceptance, decline and execution are distinct. Existing aggregate event does not provide lease-level offer history; add it for individualized deadlines.
- **Severity:** Eligible beds not offered, accepted-but-not-executed, deadline proximity.
- **Winston:** Explain which stage has the gap; never call pending declined.
- **Action/recovery:** Renewal worklist; recover when coverage/execution improves or population is dispositioned.
- **Acceptance:** Progress counts through separate lifecycle states.

### LEAS-007 — Concession pressure
- **Owner/audience:** P07/P04/P03/P05.
- **Sources:** `FactLeaseAgreement`, `FactLeaseChargeSchedule`, property/term/source.
- **Cadence:** Event-driven lease/charge change; weekly cohort review.
- **Predicate:** Concession amount/incidence exceeds approved band or increases while effective rent realization weakens.
- **Consolidation:** Property/term/lease-type/source cohort.
- **Guards:** Avoid double-counting agreement total and charge-level concessions; define lease-term basis/currency; distinguish approved promotion.
- **Severity:** Amount, ratio and population share.
- **Winston:** Distinguish contractual rent, concession and effective rent; explain cohort/limitations.
- **Action/recovery:** Draft review; no automatic rent/concession change.
- **Acceptance:** Duplicate representation, currency and promotion exclusion.

## 9.2 Finance and planning

### FIN-001 — Material actual-versus-budget variance
- **Owner/audience:** P03/P04/P05/P01.
- **Sources:** `FactFinancialTransaction`, `FactBudgetLine`, `DimAccount`, `DimPlanVersion`, property/entity.
- **Cadence:** After complete finance batch; daily provisional, period-complete evaluation.
- **Predicate:** Actual minus approved budget exceeds absolute and relative tolerance by account/property/entity/period.
- **Consolidation:** Account → property/period → region/portfolio; no duplicate exposure.
- **Guards:** Approved plan, valid account mapping, same currency, complete batch, known period state. No certified label without close/certification workflow.
- **Severity:** Amount, percentage, direction, account criticality and persistence.
- **Winston:** Budget, actual, variance, favorable/unfavorable classification, contributors and provisional status.
- **Action/recovery:** Prepare investigation/forecast review; recover inside band or approved disposition.
- **Acceptance:** Test sign logic, currency, plan version and partial batch.

### FIN-002 — Expense run-rate acceleration
- **Owner/audience:** P03/P04/P05/P02/P01.
- **Sources:** Financial transactions, account mapping, budget and forecast.
- **Cadence:** Daily after refresh; weekly.
- **Predicate:** Actual spend run-rate implies period-end spend over plan by configured materiality. Linear estimate is labelled provisional.
- **Consolidation:** Property/account category/period.
- **Guards:** Exclude capital where appropriate; do not extrapolate from too few days; consider seasonality.
- **Severity:** Projected overrun, period elapsed and persistence.
- **Winston:** Actual, elapsed period, estimated run-rate, assumptions and leading accounts.
- **Action/recovery:** Expense review; no automatic budget change.
- **Acceptance:** Stable vs accelerating spend, early-period suppression.

### FIN-003 — NOI deterioration
- **Owner/audience:** P03/P04/P05/P02/P01.
- **Sources:** Financial transactions, account mapping, plan, property/entity.
- **Cadence:** Daily provisional; monthly complete period.
- **Predicate:** `NOI = approved operating revenue - approved operating expense`; decline beyond threshold or across comparable periods.
- **Consolidation:** Property/entity/period; portfolio sums components.
- **Guards:** Valid account map/currency/complete data; exclude capex unless defined; no certification without formal close.
- **Severity:** Dollar/percentage, trajectory and contributor spread.
- **Winston:** Revenue/expense bridge, accounts, comparison and certification; separate fact from hypothesis.
- **Action/recovery:** Finance review/scenario; recover above threshold or approved disposition.
- **Acceptance:** Contra accounts, capex exclusion, weighted roll-up.

### FIN-004 — Forecast drift/repeated bias
- **Owner/audience:** P03/P04/P05/P01.
- **Sources:** Forecast lines, plan versions/scenarios, actuals.
- **Cadence:** On completed version; monthly after actuals.
- **Predicate:** Approved comparable forecast changes materially or forecast vintages repeatedly miss actuals at equal horizon.
- **Consolidation:** Property/account/period/scenario.
- **Guards:** Same currency, period and scenario; draft is not approved.
- **Severity:** Amount changed, periods affected and historical error.
- **Winston:** Prior/current bridge, version and actual comparison.
- **Action/recovery:** Forecast review; resolve with approved version/disposition.
- **Acceptance:** Version and scenario integrity.

### FIN-005 — Receivables aging deterioration
- **Owner/audience:** P03/P06/P05/P02/P01, subject to scope.
- **Sources:** `FactReceivableSnapshot`, property/entity.
- **Cadence:** Daily after complete snapshot.
- **Predicate:** Past-due balance, older-bucket mix or ratio exceeds threshold or worsens across snapshots.
- **Consolidation:** Property/entity/aging bucket/as-of.
- **Guards:** Latest complete snapshot only; do not sum dates; currency consistency; aggregate by default.
- **Severity:** Amount, older bucket share, age and concentration.
- **Winston:** Aging distribution and movement; account detail only for authorized roles.
- **Action/recovery:** Approved follow-up; resolve after improvement or documented dispute/adjustment.
- **Acceptance:** No additive snapshot error.

### FIN-006 — Cash application reconciliation/backlog
- **Owner/audience:** P03; P06 only if authorized.
- **Sources:** `FactCashApplication`, receivable snapshots, financial transactions.
- **Cadence:** After payment/receivable feed; daily.
- **Predicate:** Enable unapplied/unmatched monitor only when explicit receipt amount, unapplied status or validated mapping exists.
- **Consolidation:** Entity/property/currency/application type.
- **Guards:** Existing table has applied amount/type but does not by itself prove receipt amount or unapplied balance. Zero applied amount is not proof.
- **Severity:** Amount/age only when supported.
- **Winston:** Distinguish confirmed unapplied, unmatched and insufficient detail.
- **Action/recovery:** Prepare reconciliation; never auto-apply cash.
- **Acceptance:** Current model reports unsupported until required fields are added.

## 9.3 Property and facilities

### OPS-001 — Critical/high-priority work-order aging
- **Owner/audience:** P11/P06/P05/P02.
- **Sources:** `FactWorkOrder`, `FactWorkOrderEvent`, unit/property/vendor.
- **Cadence:** Event-driven on status/priority; 15-minute scan.
- **Predicate:** Non-terminal work order open longer than category/priority threshold.
- **Consolidation:** Per work order; property/category/priority/vendor roll-up.
- **Guards:** Current baseline is date-based and lacks complete acceptance/response SLA timestamps. Do not label SLA breach without SLA clock.
- **Severity:** Priority, age, affected unit/bed, recurrence and move-in dependency.
- **Winston:** Show queue, age and readiness dependency; say open aging, not SLA breach where unmeasured.
- **Action/recovery:** Authorized follow-up; resolve on validated terminal status.
- **Acceptance:** Priority thresholds and terminal exclusion.

### OPS-002 — Repeat work-order recurrence
- **Owner/audience:** P11/P06/P05/P02.
- **Sources:** Work orders/events, unit/property/category/vendor.
- **Cadence:** Daily rolling window; critical repeats event-driven.
- **Predicate:** Same unit/asset/category has more than configured incidents or repeated reopenings in window.
- **Consolidation:** Unit/category cluster; property parent.
- **Guards:** Stable issue taxonomy and entity link; similar free text is not root cause proof.
- **Severity:** Count, interval, cost and criticality.
- **Winston:** Prior tickets, dates, vendor and costs; call it possible recurrence.
- **Action/recovery:** Inspection/root-cause task; recover when below limit for observation window.
- **Acceptance:** Same-unit recurrence vs unrelated units.

### OPS-003 — Unit turn readiness risk
- **Owner/audience:** P06/P11/P05/P02.
- **Sources:** `FactUnitTurn`, `FactWorkOrder`, `FactLeaseAgreement`, `BridgeLeaseSpaceAllocation`.
- **Cadence:** Event-driven turn/work-order changes; hourly before required-ready date.
- **Predicate:** Turn incomplete/not ready by required date; raise urgency when validated lease allocation/move-in intersects.
- **Consolidation:** Unit-turn, property parent.
- **Guards:** Reliable lease-to-unit mapping; missing readiness record is not confirmed not-ready.
- **Severity:** Days to due, blockers and linked move-in.
- **Winston:** Unit, deadline, status, blocker and latest safe date.
- **Action/recovery:** Task to owner/vendor; resolve on valid ready date/status.
- **Acceptance:** Join turn, work order and allocation, then test recovery.

### OPS-004 — Ready inventory/demand mismatch
- **Owner/audience:** P06/P07/P05/P02/P04.
- **Sources:** Operating snapshot, turns, pace, applications, lease allocation.
- **Cadence:** Daily complete snapshots; event-driven major readiness changes.
- **Predicate:** High demand or executed lease obligations coexist with insufficient ready-vacant beds or high offline capacity for the period.
- **Consolidation:** Property/term; regional roll-up.
- **Guards:** Distinguish physical occupied, leased, available, ready-vacant and offline; future leases are not physical occupancy.
- **Severity:** Ready-bed shortage and move-in timing.
- **Winston:** Explain bed mismatch and capacity categories.
- **Action/recovery:** Readiness review; resolve when supported readiness covers demand or demand changes.
- **Acceptance:** Total availability appears adequate but ready-vacant inventory is not.

## 9.4 Projects, marketing, vendor and partnership

### CAP-001 — Critical project milestone slippage
- **Owner/audience:** P13/P02/P05/P01.
- **Sources:** `FactProjectMilestone`, `DimProject`, project costs.
- **Cadence:** Event-driven forecast/actual/status; daily look-ahead.
- **Predicate:** Critical milestone forecast exceeds baseline by tolerance or becomes due/overdue without actual completion.
- **Consolidation:** Project/milestone, parent by project/property.
- **Guards:** No full critical-path graph or baseline-version history. Report milestone slip, not unmodeled critical-path delay.
- **Severity:** Slip days, critical flag, downstream relationship and cost exposure.
- **Winston:** Baseline/forecast/actual, owner, decision and missing dependency data.
- **Action/recovery:** Recovery review; resolve on actual completion or approved revised baseline.
- **Acceptance:** Critical/noncritical milestone changes.

### CAP-002 — Capital cost exposure
- **Owner/audience:** P13/P03/P04/P02/P01.
- **Sources:** Project budget, capital costs, project-coded financial transactions.
- **Cadence:** After project/finance loads; daily materiality scan.
- **Predicate:** Eligible actual/committed project costs exceed budget/tolerance.
- **Consolidation:** Project/currency then property/portfolio.
- **Guards:** Validate actual/committed/pending mapping and avoid duplicate representation across facts; forecast-at-completion needs richer model.
- **Severity:** Amount, percentage of budget and project stage.
- **Winston:** Show supported budget/actual/committed/pending/forecast components; label missing pieces.
- **Action/recovery:** Cost review; no automatic budget amendment.
- **Acceptance:** Status mapping, duplicate cost and currency tests.

### MKT-001 — Marketing spend-to-funnel deterioration
- **Owner/audience:** P09/P07/P08/P03.
- **Sources:** `FactMarketingSpend`, prospect, lead, application and lease facts.
- **Cadence:** Daily after refresh; weekly mature cohorts.
- **Predicate:** Spend rises while qualified applications/leases per spend decline versus mature baseline.
- **Consolidation:** Property/campaign/source/cohort.
- **Guards:** Attribution may be incomplete; require mapping and maturity. Correlation is not causation.
- **Severity:** Spend, conversion decline and sample confidence.
- **Winston:** Spend plus downstream funnel, attribution coverage and caveats.
- **Action/recovery:** Suggest review, not automatic reallocation.
- **Acceptance:** Immature cohorts, unknown source and delayed conversion.

### VEND-001 — Vendor concentration/dependency
- **Owner/audience:** P12/P11/P13/P02.
- **Sources:** Work-order VendorKey, financial transaction VendorKey, `DimVendor`.
- **Cadence:** Weekly concentration scan; event-driven vendor state/critical assignment.
- **Predicate:** Vendor exceeds configured share of critical work orders or validated spend in trade/property/region.
- **Consolidation:** Vendor/category/region; property views.
- **Guards:** No full vendor hierarchy, contracts, capacity or SLA model; do not call concentration contractual lock-in.
- **Severity:** Critical work share, spend share and dependent properties.
- **Winston:** Explain concentration, trade, properties, sample size and coding coverage.
- **Action/recovery:** Procurement review; no automatic supplier choice/PO.
- **Acceptance:** Inactive vendor and multi-property concentration.

### PART-001 — Partnership obligation due/evidence risk
- **Owner/audience:** P10/P16/P02.
- **Sources:** Partnership agreement and obligation facts.
- **Cadence:** Daily; hourly near deadline; event-driven status/evidence.
- **Predicate:** Due date enters lead-time window without required evidence/status, or passes without approved extension/closure.
- **Consolidation:** Agreement/obligation; parent by partner/property.
- **Guards:** Only structured obligations; enforce agreement confidentiality.
- **Severity:** Days to due, obligation type, evidence status and configured risk.
- **Winston:** Show deadline/status/evidence/owner role; no legal conclusion.
- **Action/recovery:** Evidence/follow-up task; resolve on verified completion or approved extension.
- **Acceptance:** Approaching, missed, completed and confidential obligation.

## 9.5 Portfolio, actions and platform

### EXEC-001 — Cross-domain property risk concentration
- **Owner/audience:** P01/P02/P04/P05.
- **Sources:** Active leasing, finance, operations and capital findings.
- **Cadence:** On material finding changes; hourly roll-up; daily executive briefing.
- **Predicate:** Property has several distinct adverse domains or normalized exposure/persistence exceeds threshold.
- **Consolidation:** One property/window parent; regional/portfolio summaries.
- **Guards:** Count distinct domains, not duplicate child findings; qualify stale sources and avoid double-counted exposure.
- **Severity:** Highest child severity, distinct domain count, exposure and duration.
- **Winston:** “Three operating areas need attention at this property: leasing pace, turn readiness and expense variance.” Explain priority and evidence.
- **Action/recovery:** Property review; resolve when children recover or are dispositioned.
- **Acceptance:** Multiple findings on one vs separate properties.

### ACT-001 — Important action overdue/blocked
- **Owner/audience:** Action owner and escalation roles.
- **Sources:** `app.ActionItem`, comments/status/audit and linked finding/property/project.
- **Cadence:** 15-minute due scan; event-driven high-priority blocked state.
- **Predicate:** Active action is overdue, unassigned, blocked too long or misses a required checkpoint.
- **Consolidation:** Per action; parent by source finding/owner/team.
- **Guards:** Respect effective role/scope; departure from a role does not imply arbitrary reassignment.
- **Severity:** Priority, overdue duration and origin finding.
- **Winston:** Show owner/due/origin/next step; offer reassignment only if permitted.
- **Action/recovery:** Update with permission; resolve on completion/cancellation with reason or authorized acceptance.
- **Acceptance:** Completed/cancelled item is not overdue; scope denial test.

### DATA-001 — Dataset freshness failure
- **Owner/audience:** P15/data owner; impacted users see qualified metrics.
- **Sources:** `ops.DatasetRefresh`, `ops.PipelineRun`, `stg.IngestionBatch`.
- **Cadence:** 5–15 minutes around expected schedule; event-driven failure.
- **Predicate:** Last successful refresh exceeds SLA, expected refresh missed or latest run/batch failed/partial.
- **Consolidation:** Dataset/source; parent identifies dependent metrics/personas.
- **Guards:** Dataset-specific schedules/time zones. Unscheduled source is `NotMonitored`, not assumed stale.
- **Severity:** Duration, criticality and dependency count.
- **Winston:** “Leasing source data is partial; pace findings are delayed/qualified.” Show impacted measures.
- **Action/recovery:** Pipeline investigation; recover after successful refresh and validation.
- **Acceptance:** Missing feed, failed batch, recovery and dependent suppression.

### DATA-002 — Critical data-quality failure
- **Owner/audience:** P15/data owner; affected persona metrics qualified.
- **Sources:** `ops.DataQualityResult`, quality rules, pipeline run, reject metadata.
- **Cadence:** Immediate for critical rule; otherwise after batch completion.
- **Predicate:** Critical/high quality rule fails or failed count/rate exceeds tolerance.
- **Consolidation:** Dataset/rule/run; parent by metric/domain.
- **Guards:** No rejected raw payload in Winston. Separate failed record count from failed rule count.
- **Severity:** Rule severity, volume and downstream impact.
- **Winston:** Explain unavailable/partial/uncertified metric and reason.
- **Action/recovery:** Data remediation task; dependent findings suppressed/qualified until pass plus refresh.
- **Acceptance:** Quality failure blocks untrusted business notification.

### DATA-003 — CDC capture lag/stall
- **Owner/audience:** P15.
- **Sources:** CDC metadata, job state, mapped LSN timestamps and telemetry.
- **Cadence:** Every 1–5 minutes.
- **Predicate:** Capture job fails/stops, watermark stalls while writes occur, or lag exceeds threshold.
- **Consolidation:** Database/capture instance, parent lists dependent monitors.
- **Guards:** Quiet source is not a stall; use job state and activity.
- **Severity:** Lag, duration, affected tables and log pressure.
- **Winston:** “The application/lease capture stream is delayed; findings from it may be late.”
- **Action/recovery:** Platform incident; recover when capture resumes and backlog drains.
- **Acceptance:** Pause capture in isolated test.

### DATA-004 — CDC retention/checkpoint gap
- **Owner/audience:** P15.
- **Sources:** Mycroft checkpoint, CDC minimum valid LSN, cleanup/capture status.
- **Cadence:** Every 1–5 minutes.
- **Predicate:** Checkpoint approaches minimum LSN within safety margin or falls outside valid interval.
- **Consolidation:** Capture instance/database.
- **Guards:** Track committed checkpoint separately from last-read and last-evaluated positions.
- **Severity:** Retention headroom, confirmed gap and downstream impact.
- **Winston:** Distinguish risk from confirmed history gap.
- **Action/recovery:** Controlled re-baseline/reconciliation; close only after integrity restored/documented.
- **Acceptance:** Expired checkpoint must stop unsafe ingestion.

### AUTH-001 — Unexpected role/scope expansion
- **Owner/audience:** P15/P16.
- **Sources:** `app.UserRole`, `app.UserScopeGrant`, `app.RolePermission`, audit events.
- **Cadence:** Event-driven every grant/revoke/permission change; daily pattern scan.
- **Predicate:** Scope/permission expands outside policy, grants overlap unexpectedly or required approval/audit context is absent.
- **Consolidation:** User/role/scope/grant; parent by administrator/change batch.
- **Guards:** Do not expose records newly accessible to target user. Notify only authorized P15/P16; invalidate audience caches.
- **Severity:** Permission type, breadth, sensitivity and approval context.
- **Winston:** “A scope grant changed and now includes another property.” Details only to authorized security/platform users.
- **Action/recovery:** Authorized review/revoke; close after permission validation and audit.
- **Acceptance:** Grant/revoke validates cache invalidation and evidence denial.

---

# 10. Finding, evidence and lifecycle model

A finding is the durable business issue. A notification is one delivery of information about that finding to a particular user/workspace/channel.

Dismissing a notification does not close the finding. Acknowledgement does not prove recovery. Completing an action does not prove the metric improved.

Suggested lifecycle:

`Candidate → Evaluating → Active → Acknowledged → InProgress → MonitoringRecovery → Recovered → Resolved`

Additional states: `Suppressed`, `InsufficientData`, `HistoryIncomplete`, `Escalated`, `DismissedWithReason`, `Reopened`.

The business state is separate from user interaction state. User A may acknowledge while User B has not seen the finding.

## 10.1 Deduplication

Build a stable dedupe key from rule family/code, business entity type/PublicId, scope/grain, period/cohort and condition signature. Do not include timestamps unless distinct episodes are intended.

Worsening updates an existing finding with new evidence. Breach after recovery creates a recurrence link or reopens according to policy.

## 10.2 Severity versus user priority

Finding severity describes condition (`Informational`, `Low`, `Moderate`, `High`, `Critical`). User priority depends on role, scope, ownership, decision authority and deadline. A severe issue may be an executive awareness item; a moderate one may be urgent for its operational owner.

Severity is deterministic and explainable. Never let the LLM assign authoritative severity.

## 10.3 Recovery/hysteresis

Each rule defines breach, escalation and recovery thresholds, number/duration of observations needed, cooldown, recurrence window, terminal-state and insufficient-data behavior. Hysteresis prevents rapid open/close flapping.

## 10.4 Evidence contract

A finding retains/references rule and metric versions, evaluation timestamp, source as-of/freshness, scope/grain/period, numerator/denominator, actual/baseline/threshold/variance, affected entity PublicIds, source event references, cohort methodology, completeness and limitations.

Do not copy entire source rows into findings. Store concise observations/references and fetch detailed source data through authorized APIs.

Winston distinguishes observation, calculation, comparison, rule interpretation, hypothesis and recommendation. Temporal correlation does not prove causation.

---

# 11. Multi-persona audience and notification design

One underlying issue can create tailored views:

| Persona | Example Winston view |
|---|---|
| P06 Property Manager | Applications, renewals, readiness and local follow-up |
| P07 Leasing Operations | Funnel stages, aging, source and conversion |
| P05 Regional Manager | Property comparison and intervention |
| P02 COO | Operating capacity and clustered blockers |
| P04 Asset Manager | Asset plan, rent, occupancy and trajectory |
| P01 Executive Leadership | Portfolio exposure and strategic decisions |

Do not create unrelated copies of one alert. Keep one authoritative finding with authorized audience views and separate per-user acknowledgement/delivery states.

Define accountable owner, action owner, decision owner, informed audience and escalation audience. Use explicit role/team/property responsibility mapping; do not infer an individual owner only from persona.

At delivery and read time verify authenticated subject, roles, scope grants, entity sensitivity, evidence permissions, confidentiality, action permission and notification preferences. Persona alone is insufficient.

## 11.1 Notification classes

| Type | Behavior |
|---|---|
| Critical interruption | Immediate only for genuinely urgent conditions |
| New important finding | In-app notification and briefing |
| Material worsening | Update same finding; notify owner |
| Action due/overdue | Action owner and escalation policy |
| Recovery | Low-interruption update |
| Positive opportunity | Digest/contextual insight |
| Data-trust warning | Qualify/suppress dependent findings and inform data owner |
| Daily/weekly briefing | Consolidated changes since last review |
| Technical incident | P15 incident and affected-domain qualification |

Notify on meaningful state transition, escalation, assignment/deadline change or material update—not every small numeric movement.

---

# 12. Winston API and tool contracts

## 12.1 Winston responsibilities

Winston retrieves authorized findings, explains why they exist, shows evidence/calculations, compares periods/properties/cohorts, explores contributors through semantic APIs, presents options, prepares permitted actions, obtains confirmation and follows recovery.

Winston must not invent findings, override rules/severity, suppress issues because of dismissal, resolve without evidence/policy, query SQL or bypass authorization.

## 12.2 Proposed endpoints

These are proposed additions, not existing deployed endpoints. Reconcile with the current OpenAPI contract.

| Method/route | Purpose |
|---|---|
| `GET /api/v1/mycroft/briefing` | Findings since user/persona cursor |
| `GET /api/v1/mycroft/findings` | Search/filter authorized findings |
| `GET /api/v1/mycroft/findings/{findingPublicId}` | Finding detail/lifecycle |
| `GET /api/v1/mycroft/findings/{findingPublicId}/evidence` | Metric/provenance |
| `GET /api/v1/mycroft/findings/{findingPublicId}/related` | Parent/child/recurrence |
| `POST /api/v1/mycroft/findings/{findingPublicId}/acknowledgements` | Acknowledge/mark seen |
| `POST /api/v1/mycroft/findings/{findingPublicId}/assignments` | Assign authorized owner |
| `POST /api/v1/mycroft/findings/{findingPublicId}/comments` | Auditable comment |
| `POST /api/v1/mycroft/findings/{findingPublicId}/actions` | Prepare/create permitted action |
| `GET /api/v1/mycroft/actions` | User/team action queue |
| `POST /api/v1/mycroft/actions/{actionPublicId}/status` | Update allowed status |
| `POST /api/v1/mycroft/feedback` | Relevance/correctness feedback |
| `GET /api/v1/mycroft/health/summary` | P15-only operational status |

Follow existing API convention: `data`/`meta`, request/correlation IDs, generated/as-of time, scope, data status, freshness and warnings. Errors use `application/problem+json`.

## 12.3 Typed Winston capabilities

- `getMycroftBriefing`
- `getMycroftFinding`
- `getFindingEvidence`
- `getRelatedFindings`
- `compareFindingCohorts`
- `getFindingActions`
- `prepareFindingAction`
- `submitFindingAction`
- `acknowledgeFinding`
- `recordFindingFeedback`
- `getMycroftStatus` (P15 only)

Do not give Winston arbitrary SQL or unrestricted action tools. Detailed source records are fetched only when asked and authorized.

## 12.4 Example finding payload

Illustrative only; IDs are GUID placeholders.

```json
{
  "findingPublicId": "GUID",
  "findingCode": "LEAS-001",
  "ruleVersion": "1.0",
  "title": "Application stage aging above expected processing time",
  "status": "Active",
  "severity": "High",
  "detectedAtUtc": "2026-12-09T18:00:00Z",
  "lastEvaluatedAtUtc": "2026-12-09T18:00:00Z",
  "scope": {
    "propertyPublicId": "GUID",
    "academicTermPublicId": "GUID"
  },
  "summary": {
    "affectedApplicationCount": 8,
    "oldestStageAgeHours": 96,
    "stageCode": "REVIEW"
  },
  "evidence": [
    {
      "metricCode": "APPLICATION_STAGE_AGE_HOURS",
      "metricVersion": "1.0",
      "actual": 96,
      "threshold": 48,
      "unit": "hours",
      "dataStatus": "CURRENT"
    }
  ],
  "dataTrust": {
    "status": "CURRENT",
    "freshnessAsOfUtc": "2026-12-09T17:50:00Z",
    "completeness": "COMPLETE",
    "limitations": []
  },
  "audienceView": {
    "personaCode": "P07",
    "availableActions": ["ViewApplications", "PrepareAction", "AssignOwner"]
  }
}
```

The server returns only authorized fields. Winston cannot assume an action is executable merely because it appears in the response.

## 12.5 Conversation pattern

For each finding Winston supports:
1. Explain — what happened and why?
2. Evidence — which data/calculation?
3. Impact — what and how material?
4. Investigate — what patterns/contributors?
5. Options — choices and trade-offs?
6. Prepare — draft task/assignment/report.
7. Confirm — show exact action and request approval.
8. Follow up — compare outcome to baseline.
9. Close out — explain recovery or record disposition.

---

# 13. Mycroft persistence model

The current `app.Exception`, `app.ActionItem` and `app.AppNotification` are useful concepts, but Mycroft needs richer finding/evidence lifecycle. Prefer dedicated `mycroft` schema/module. This is logical design, not final DDL.

| Table | Purpose |
|---|---|
| `mycroft.Source` | Registered source/capture instance/schema version/state |
| `mycroft.SourceColumn` | Captured columns, sensitivity and dependencies |
| `mycroft.CaptureCheckpoint` | Durable LSN position per capture instance |
| `mycroft.EventInbox` | Immutable normalized events and idempotency |
| `mycroft.EventProcessing` | Attempts, state, claims and errors |
| `mycroft.EventQuarantine` | Unknown schema/invalid events |
| `mycroft.Rule` | Stable rule identity, owner, priority and state |
| `mycroft.RuleVersion` | Immutable evaluator, predicates, thresholds and approval |
| `mycroft.Metric` | Stable metric identity/domain/owner |
| `mycroft.MetricVersion` | Formula, grain, units, certification and dependencies |
| `mycroft.RuleDependency` | Rule-to-source/metric/event links |
| `mycroft.EvaluationQueue` | Deduplicated rule/entity/grain/window work |
| `mycroft.EvaluationRun` | Evaluation audit/result/data status/duration |
| `mycroft.Finding` | Durable issue, severity, scope and dedupe key |
| `mycroft.FindingEvidence` | Values, thresholds, periods and provenance |
| `mycroft.FindingRelationship` | Parent/child/related/recurrence links |
| `mycroft.FindingAudience` | Authorized user/role/persona view |
| `mycroft.FindingInteraction` | Acknowledge/dismiss/feedback and actor |
| `mycroft.Action` | Follow-up, owner, due date and approval state |
| `mycroft.ActionComment` | Action discussion/audit |
| `mycroft.NotificationDelivery` | Per-user/channel delivery/read state |
| `mycroft.BriefingCursor` | "Since last looked" user/workspace/persona cursor |
| `mycroft.RuleFeedback` | Rule-version quality feedback |
| `mycroft.OperationalIncident` | Mycroft technical incident |
| `mycroft.AdminAudit` | Configuration/source/rule audit |

All PK/FK columns remain BIGINT and addressable entities have GUID PublicIds.

**Existing integration decision:** Mycroft should own the richer finding lifecycle. Existing `app.Exception` can migrate or be exposed through a compatibility adapter; never keep two authoritative issue records for one condition. `app.ActionItem` may remain the canonical general task if its lifecycle/authorization fit. `app.AppNotification` can be the UX delivery projection but must reference a finding PublicId; notification is not the finding.

---

# 14. Synthetic simulation and acceptance testing

Mycroft must prove the complete intelligence loop, not just that CDC emits rows.

A harness prepares known baseline, applies controlled mutations, waits for CDC, evaluates rules, inspects findings/evidence, calls Winston APIs, simulates acknowledgement/actions, applies recovery changes and emits machine-readable results.

## 14.1 Test layers

| Layer | Validation |
|---|---|
| CDC integration | Insert/update/delete and LSN checkpoint |
| Event normalization | Schema mapping, identity and idempotency |
| Rule unit tests | Predicate boundaries, exceptions and recovery |
| Semantic integration | Metrics against controlled fixtures |
| Finding lifecycle | Dedup, escalation, acknowledgement, recovery, recurrence |
| Audience/authorization | Persona and scope enforcement |
| Winston contract | Evidence, data status and action availability |
| Notification delivery | Retry, dedup, read/ack |
| Recovery/replay | Restart, duplicates, gaps and re-baseline |
| Performance | Bursts, backlog and latency |

Every rule requires tests for normal/no-finding, below/at/above threshold, materiality not met, sample too small, missing/stale/partial sources, duplicate CDC, out-of-order data, burst coalescing, recovery, near-recovery, recurrence, unauthorized evidence, dismissed notification and rule version change.

## 14.2 Demonstration A — application stage aging

1. Create 20 synthetic applications for one property/term.
2. Insert stage events.
3. Leave 5 eligible cases in review.
4. Advance a test-only time provider beyond SLA.
5. Run evaluator.
6. Verify one finding per qualifying application and property roll-up.
7. Retrieve through Winston API and verify evidence.
8. Verify P05 receives only authorized regional summary.
9. Insert next-stage events.
10. Verify recovery.

**Pass:** Evidence-backed finding; no applicant data leakage.

## 14.3 Demonstration B — leasing pace

Prepare three property/term trajectories: near target, slightly below and materially below for multiple snapshots. Verify only the configured persistent gap opens. Add lease executions, update snapshot and verify finding recovery/hysteresis. Verify regional/portfolio roll-up without double-counting. Ask Winston for top contributors.

**Pass:** One underlying issue with persona-appropriate views.

## 14.4 Demonstration C — finance and data trust

Seed approved budgets/mappings, load actuals, create material variance and evaluate FIN-001/002. Mark source stale or fail quality check. Verify dependent findings become qualified/suppressed. Restore successful batch and refresh, then verify Winston explains period status/calculation.

**Pass:** Incomplete financial source never appears certified.

## 14.5 Demonstration D — work order/turn readiness

Create turn and required-ready date, add unresolved high-priority work order, link upcoming lease allocation where valid, advance time, verify OPS-001/003/004 consolidate, complete work/turn and verify recovery only on supported state.

**Pass:** Winston tells Property Manager which unit is at risk, why and what should happen next.

## 14.6 Demonstration E — CDC failure/recovery

Establish checkpoint/throughput, pause capture in isolated database, continue synthetic writes, verify DATA-003, resume before retention boundary and verify dedup. Separately force checkpoint below minimum valid LSN, verify DATA-004 halts unsafe ingestion and requires re-baseline, then verify history is labelled incomplete.

**Pass:** Mycroft reports loss of visibility rather than silently claiming complete/current state.

## 14.7 Machine-readable test result

```json
{
  "testRunPublicId": "GUID",
  "scenarioCode": "MYCROFT-LEASING-STAGE-AGING-01",
  "result": "Passed",
  "assertions": [
    {"assertionCode": "ONE_FINDING_PER_APPLICATION", "result": "Passed"},
    {"assertionCode": "PROPERTY_ROLLUP_DEDUPLICATED", "result": "Passed"},
    {"assertionCode": "UNAUTHORIZED_EVIDENCE_DENIED", "result": "Passed"}
  ]
}
```

External interfaces use PublicIds; internal harness may use surrogate IDs privately.

---

# 15. Mycroft administration workspace

A dedicated P15 workspace is essential; business owners also need read-only views of rules/findings relevant to them.

## 15.1 Areas

**Source monitoring**
- Registered capture instances, enabled tables/columns, last progress/checkpoint, min/max LSN, retention headroom, capture/cleanup job status, schema/config version, last replay/rebaseline and sensitivity class.

**Event processing**
- Captured/normalized/processed/retried/quarantined counts, oldest unprocessed age, queue depth by source/type, worker heartbeat/build, poison events and replay/checkpoint state.

**Rule administration**
- Rule/version/owner/personas/dependencies, lifecycle state, cadence/last/next evaluation, thresholds/suppression/recovery, approval/effective date and synthetic coverage.

**Findings/notifications**
- Active findings by domain/severity/persona, parent-child relationships, ownerless findings, delivery failures, acknowledgement/action/resolution rates, escalation and recurrence.

**Data trust/lineage**
- Dataset freshness, metric dependencies, metric version/certification, failed quality checks, qualified/suppressed metrics and findings impacted by restatement.

**Feedback/tuning**
- Useful/not useful/incorrect/incomplete, dismissal reason by version, evidence correction, action conversion, recovery and candidate tuning awaiting approval.

Rule lifecycle: `Draft → Testing → Shadow → Approved → Active → Paused → Deprecated`. Only approved versions can notify users. New versions normally pass synthetic tests and shadow observation first.

---

# 16. Measure platform reliability and intelligence quality

## 16.1 Platform measures

| Measure | Definition |
|---|---|
| CDC capture lag | Source commit to CDC availability |
| Event ingest lag | Capture to normalized event persistence |
| Evaluation latency | Event acceptance to rule completion |
| Finding latency | Source event to finding update |
| Notification latency | Finding change to UX availability |
| Event backlog age | Oldest unprocessed event |
| Replay completeness | Replayed events processed/deduplicated |
| CDC retention headroom | Distance before checkpoint leaves valid retention |
| Rule execution duration | Runtime by rule/grain |
| API latency | Mycroft operation response |
| Evidence query latency | Winston evidence retrieval time |

Initial engineering targets to validate:
- Critical event-to-finding under 60 seconds after required data is available.
- Standard event-to-finding under 5 minutes for event-driven rules.
- Scheduled scans complete within their intervals.
- No unreported CDC checkpoint gap.
- No BIGINT surrogate IDs in user-facing contracts.
- Every active rule has owner and passing synthetic tests.

These are targets, not guarantees.

## 16.2 Intelligence quality measures

| Measure | Interpretation |
|---|---|
| Findings per rule/version | Potential noise/calibration issue |
| Duplicate finding rate | Consolidation quality |
| Acknowledgement rate | Whether intended audience recognizes it |
| Dismissal reason | Routing or utility concern |
| Evidence correction rate | Calculation/fact issue |
| Action conversion | Whether finding drives follow-up |
| Time to acknowledgement/action/resolution | Response and outcome |
| Recurrence rate | Conditions returning after close |
| Sustained recovery | Improvement persists |
| Data-trust suppression rate | Unsupported conclusions prevented |
| Cross-persona duplication | Redundant notifications |
| Opportunity acceptance | User willingness to investigate |

Do not optimize only for low dismissal. Dismissal is an interaction, not resolution.

## 16.3 Shadow mode

For each new rule:
1. Evaluate without notification.
2. Persist findings/evidence as shadow.
3. Rule owner reviews sample.
4. Compare to expected business conditions.
5. Record false positives, missed findings, data gaps and routing feedback.
6. Change through a new version.
7. Retest and observe.
8. Enable notifications only with approval.

Never auto-tune thresholds because users dismiss alerts.

---

# 17. Opportunity intelligence

Mycroft should identify improvement and opportunity as well as deterioration. Default these to weekly digest/contextual views, not interruptions.

| Persona | Opportunity | Evidence |
|---|---|---|
| P01 | Several properties/regions outperform strategic metric | Comparable complete portfolio snapshots |
| P02 | Operating practice appears associated with better outcomes | Comparable work-order/turn/action data |
| P03 | Expense category has favorable variance without service deterioration | Complete finance + operational quality |
| P04 | Rent realization/occupancy may support plan review | Comparable lease/concession/occupancy |
| P05 | One property recovers faster than peers | Matched cohort/recovery timeline |
| P06 | Upcoming renewals/turnovers allow earlier preparation | Valid unit/lease/renewal dates |
| P07 | Lead source/stage outperforms matched cohort | Mature funnel cohort |
| P08 | Corrected data quality restores metric reliability | Quality result/refresh lineage |
| P09 | Campaign/source yields high qualified applications | Spend, attribution and mature funnel |
| P10 | Partnership milestone completes early or demand changes | Structured milestone/partner source |
| P11 | Recurring defect suggests preventive intervention | Recurrence and asset/category evidence |
| P12 | Vendor demand could support consolidation review | Reliable spend/category/vendor data |
| P13 | Schedule/cost trend improves ahead of baseline | Baseline/forecast/actual history |
| P14 | Report preparation/metric stability improves | Report and certification history |
| P15 | Pipeline reliability or monitor precision improves | Processing, freshness, quality and feedback |
| P16 | Obligation/evidence workflow completes early | Structured obligation/evidence history |

Use factual language for observed performance and hypothesis language for possible transfer. "Property A recovered faster than peers" can be factual; "the same intervention will work at Property B" is a hypothesis.

---

# 18. Schema extensions required for richer monitoring

The current schema supports a useful first release. Add richer structures as those workflows are developed.

| Domain | Current support | Recommended extension |
|---|---|---|
| Lead response SLA | `FactLeadEvent.ResponseMinutes`; partial | First-contact timestamp, assigned queue, channel, SLA policy, pause history |
| Application-to-lease linkage | Prospect join may be ambiguous | Explicit ApplicationKey or governed bridge |
| Stage SLA | Stage sequence/terminal metadata | SLA, business calendar, pause and escalation policy |
| Renewal detail | Aggregate `FactRenewalEvent` | Lease-level offer/sent/expiry/response/execution history |
| Inventory history | Current attributes/snapshots | Effective-dated unit/bed status and reason |
| Work-order SLA | Priority/status/open/completed date | Assigned/accepted/first-response timestamp, SLA calendar, pause reason |
| Maintenance assets | Unit/bed/work order | Asset/system register and preventive schedule |
| Cash application | Applied amount/type | Receipt/unapplied amount, customer/lease link, match state |
| Financial close | Actual/budget/forecast/quality | Close state, journal/posting approval, reconciliation and certification |
| Procurement | Vendor/spend/work order | PO/line/approval/receipt/invoice/contract/sourcing |
| Vendor contracts | Vendor dimension | Contract start/end, notice, SLA, coverage and renewal |
| Project cost forecast | Budget/cost and generic forecast | Forecast-to-complete, commitments, change orders, baseline versions |
| Project dependencies | Milestone baseline/forecast/actual | Dependency graph, float, critical path and baseline history |
| Partnership obligations | Agreement/obligation primitive | Evidence reference, approval, extension and history |
| Investor reporting | Ownership/report primitives | Package snapshot/version/approval, distributions/covenants |
| Legal/compliance | Audit and partnership obligation | Structured controls, evidence metadata, legal hold/retention |
| Campaign attribution | Spend/source/lead events | Campaign IDs, attribution version, channel touch history |
| Staffing/capacity | Not sufficient | Team workload/capacity/absence data if approved |
| Notification preferences | Basic preferences | Category/channel/quiet-hours/escalation model |
| Action ownership | General action item | Team delegation, blocked reason, due-date change audit |

Do not block already-supported monitors on future model gaps. Mark unsupported monitors explicitly.

---

# 19. Delivery priorities and work packages

## 19.1 Initial vertical slice

Start with:
- P07 Leasing Operations.
- P03 Finance/FP&A.
- P06 Property Management.
- P05 Regional Management.
- P15 Platform Administration.

This proves operational monitoring, financial interpretation, property follow-through, management escalation and Mycroft self-monitoring.

## 19.2 Waves

**Wave 1 — CDC foundation and leasing**
- CDC Tier 0 sources, source registry, allow-list, LSN checkpoint/replay, normalized inbox, dedup.
- LEAS-001 to LEAS-006.
- DATA-001, DATA-003, DATA-004.
- Winston briefing/finding/evidence API.

**Wave 2 — Finance**
- FIN-001 to FIN-005, metric/account sign mapping, currency/data-trust policy, DATA-002, P03/P04/P01 views.
- Do not claim formal close certification.

**Wave 3 — Property operations**
- OPS-001 to OPS-004, ACT-001, action ownership/escalation, parent-child views, P11/P06/P05/P02.

**Wave 4 — Projects, marketing, vendor and partnership**
- CAP-001/002, MKT-001, VEND-001, PART-001, EXEC-001.
- Enable only after mappings and quality are verified.

**Wave 5 — Opportunity and advanced intelligence**
- Opportunity digest, forecast bias, advanced risk concentration, richer procurement/investor/legal/compliance, full administration and rule-quality recommendations.

## 19.3 Work packages and exit criteria

| WP | Deliverable | Exit criterion |
|---|---|---|
| WP-01 | Run DDL/seed; validate tables, keys, views and data | Local checks pass |
| WP-02 | CDC allow-list, permissions, jobs, retention | Insert/update/delete tests pass |
| WP-03 | CDC reader, LSN checkpoint, idempotent inbox | Restart/replay passes |
| WP-04 | Metric registry, rule versions, evaluation queue/engine | Sample predicates pass |
| WP-05 | Finding/evidence/relationship/audience/action | Dedup and recovery pass |
| WP-06 | Winston briefing/finding/evidence API | Scoped grounded finding returned |
| WP-07 | Leasing slice | Leasing simulations pass |
| WP-08 | Finance slice | Finance/data-trust passes |
| WP-09 | Operations/actions | Turn/work-order scenario passes |
| WP-10 | Platform/admin/access monitors | CDC gap and scope tests pass |
| WP-11 | Shadow pilot | Business owners approve rules |
| WP-12 | Broader persona rollout | Every rule has owner/tests/audience |

---

# 20. CI/CD, security and operations

## 20.1 Deployment configuration

Manage securely: CDC enablement, runtime reader permissions, capture/cleanup jobs, worker identity/secrets, source schema contract, rule/metric versions, OIDC issuer/audience/scopes, notification settings and shadow-mode flags. Never hard-code credentials.

## 20.2 CI gates

Automate:
- SQL migrations against disposable SQL Server.
- CDC registry vs actual capture-instance/column comparison.
- Source dependency validation.
- Rule metadata and test-fixture completeness.
- Metric formula tests.
- OpenAPI validation and TypeScript client build.
- Scope/authorization tests.
- BIGINT surrogate-ID leak checks in API, notification, logs and Winston tools.
- Duplicate CDC replay/finding idempotency.
- Historical rule-version traceability.

The previous SQL package was statically checked but not executed against a live SQL Server in its authoring environment. Validate locally before CDC integration.

## 20.3 Operational playbooks

Create runbooks for capture job stopped, cleanup job stopped, checkpoint near retention boundary, confirmed checkpoint gap, worker backlog, poison/schema event, rule evaluator failure, notification outage, metric-definition change, incomplete batch, authorization change and replay/re-baseline.

Each runbook specifies owner, detection, user impact, containment, recovery, validation and audit.

---

# 21. Open decisions

| Decision | Why it matters | Recommendation |
|---|---|---|
| SQL Server version/edition/hosting | CDC support and Agent behavior | Verify actual target first |
| Retention | Must exceed outage/recovery | Set to recovery objective and event volume |
| Poll interval | Latency/load trade-off | Begin 5–15 seconds and tune |
| Captured columns | Usefulness/privacy/volume | Only rule dependencies |
| Payload retention | Privacy/storage | Compact events; fetch detail through authorized API |
| Outbox scope | Semantics/atomicity | Add for high-value commands; CDC observes cross-writer |
| Rule configuration | Governance/testability | Versioned config plus registered evaluator |
| Threshold ownership | Prevent policy drift | Named owner and approval |
| Finance close | Certified vs provisional | Add close workflow before certification |
| Responsibility mapping | Routing correctness | Explicit role/team/property ownership |
| Live delivery | UX freshness | Poll first; SignalR if justified |
| AI boundary | Avoid unsupported claim | Deterministic finding/access; LLM grounded explanation |
| Test clock | Reproducible aging/deadlines | Inject test-only clock |

---

# 22. Definition of done

## Capture
- Only approved tables/columns are CDC-enabled.
- Capture/cleanup health monitored.
- LSN checkpoint durable and tested.
- Duplicate delivery harmless.
- Retention gaps explicitly handled.
- Schema changes fail safely.

## Intelligence
- Metrics versioned and owned.
- Rules specify predicate, grain, cadence, materiality, exceptions and recovery.
- Missing/stale/partial data cannot appear as zero/confirmed breach.
- Findings deduplicated and linked across personas.
- Each finding has traceable evidence.

## Winston/UX
- Structured finding/evidence contracts.
- Winston investigates without SQL access.
- Persona views tailored but server-authorized.
- Actions require permission/confirmation.
- Notification dismissal does not resolve finding.
- Feedback does not silently change rule behavior.

## Operations/governance
- P15 can inspect Mycroft health.
- Rule versions/approvals audited.
- Shadow mode supported.
- Tests cover breach, non-breach, recovery, replay, stale data and authorization.
- Rule owners review quality before activation.

---

# 23. Recommended next engineering step

Do not implement all 28 monitors immediately. Build a thin but complete slice:

1. Validate local SQL schema and seed.
2. Enable CDC for selected Tier 0 leasing, finance, operations and pipeline sources.
3. Build CDC reader with durable LSN checkpoints and idempotent event persistence.
4. Implement normalized event envelope and source/metric/rule dependency registry.
5. Implement two leasing rules, one finance rule and Mycroft's CDC-health rule.
6. Persist evidence-backed findings with complete lifecycle.
7. Expose findings/evidence to Winston through authorization-aware APIs.
8. Prove detect → interpret → prioritize → explain → decide → act → recover using synthetic tests.
9. Run shadow mode and tune before notifications.

**The product value is the closed loop: Detect → Interpret → Prioritize → Explain → Decide → Act → Verify recovery.**

That is what makes Mycroft a genuine partner to Winston rather than a database alert service.

---

# 24. References and companion materials

## Companion Campus Insights documents
- `CampusInsights_Mycroft_Functional_Requirements_v1.2_Expanded_Persona_Event_Catalogue.md` — functional/persona baseline.
- `CampusInsights_Provisioning.sql` — SQL Server DDL baseline.
- `CampusInsights_Synthetic_Seed.sql` — synthetic source data.
- `CampusInsights_API_Implementation_and_Swagger_Reference.md` — API mappings, semantic query guidance, authorization and UX response conventions.
- `CampusInsights_API_OpenAPI_3.1.yaml` — proposed API contract.
- `CampusInsights_Engineering_Package_README.md` — local database runbook.

## Microsoft technical references
Verify these against the exact SQL Server version and hosting model selected:
1. [About Change Data Capture (SQL Server)](https://learn.microsoft.com/en-us/sql/relational-databases/track-changes/about-change-data-capture-sql-server)
2. [Administer and monitor Change Data Capture](https://learn.microsoft.com/en-us/sql/relational-databases/track-changes/administer-and-monitor-change-data-capture-sql-server)
3. [Track data changes (SQL Server)](https://learn.microsoft.com/en-us/sql/relational-databases/track-changes/track-data-changes-sql-server)
4. [CDC all-changes query function](https://learn.microsoft.com/en-us/sql/relational-databases/system-functions/cdc-fn-cdc-get-all-changes-capture-instance-transact-sql)
5. [CDC net-changes query function](https://learn.microsoft.com/en-us/sql/relational-databases/system-functions/cdc-fn-cdc-get-net-changes-capture-instance-transact-sql)
6. [CDC minimum LSN function](https://learn.microsoft.com/en-us/sql/relational-databases/system-functions/sys-fn-cdc-get-min-lsn-transact-sql)
7. [Work with CDC change data](https://learn.microsoft.com/en-us/sql/relational-databases/track-changes/work-with-change-data-sql-server)
8. [Enable CDC for a table](https://learn.microsoft.com/en-us/sql/relational-databases/system-stored-procedures/sys-sp-cdc-enable-table-transact-sql)
9. [SQL Server 2025 editions and supported features](https://learn.microsoft.com/en-us/sql/sql-server/editions-and-components-of-sql-server-2025)

---

**End of document — Campus Insights Mycroft Implementation Blueprint v1.3**
