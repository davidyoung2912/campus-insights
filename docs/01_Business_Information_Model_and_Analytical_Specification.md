# Campus Apartments Enterprise PWA
## Business Information Model & Analytical Specification

**Document ID:** CA-EIP-BIM-001  
**Version:** 1.0 — Assumption-Based Enterprise Baseline  
**Prepared:** December 6, 2026  
**Status:** Proposed business and analytical model; not authorized, approved or validated by Campus Apartments  
**Companion documents:** CA-EIP-KPI-001 (KPI & Financial Calculation Dictionary); CA-EIP-SYN-001 (Canonical Synthetic Enterprise & Scenario Catalogue)  
**Upstream baseline:** CA-EIP-VIS-002 (Full Product Vision); CA-EIP-MFR-001 (Master Functional Requirements & Traceability Specification)

---

## Document purpose and use

This document defines the business concepts, entity relationships, event and snapshot semantics, analytical grains, dimensions, facts, data provenance and temporal rules required to support a long-term Student Housing Enterprise Operating Intelligence Platform.

It is the business-facing bridge between the product requirements and subsequent physical data architecture. It deliberately does **not** commit to a final SQL Server implementation, table naming convention, index strategy, microservice decomposition or source-system integration design. Those decisions belong in the technical architecture stage after the business model is reviewed.

No internal Campus Apartments data, spreadsheets, process documents, employee interviews, system credentials or non-public financial information have been used. The proposed business structure is based on common student-housing operating concepts, the prior product research and explicit design assumptions. Every company-specific workflow, title, source system, business rule, contract obligation and KPI definition must be validated through authorized discovery before production use.

### Evidence and confidence labels

| Label | Meaning | Use in this document |
|---|---|---|
| Public context | Information already identified in the prior public-company research | Establishes broad business domains only; does not establish internal process details |
| Industry-derived assumption | Common or plausible student-housing / real-estate operating construct | Suitable for the proposed canonical model and synthetic data |
| Product design proposal | Deliberate design choice to improve analysis, consistency or governance | Subject to product and user validation |
| Validation required | Depends on company-specific policy, source, contract or accounting treatment | Must remain configurable or unresolved until validated |
| Synthetic illustration | Fictional entity, value, formula example or scenario | For development and demonstration only; never represent as company fact |

---

# 1. Executive definition

## 1.1 The business information model in one sentence

The platform must understand how **organizations, ownership structures, universities, markets, properties, rentable inventory, prospects, applications, leases, occupancy, renewals, financial transactions, operating activities, projects, vendors and plans** relate over time, so the same governed facts can support the decisions of all 16 proposed personas.

## 1.2 Core design principle

Model the real business concepts first; model source-system records second; model dashboards and reports third.

A source system's current table structure should not dictate the enterprise business vocabulary. Equally, the platform must preserve source lineage and must not erase source-specific statuses or accounting facts when mapping them into common concepts.

## 1.3 Target product outcomes supported by this model

- Consistent, reconciled financial and operational reporting.
- Bed-, unit-, lease-, property-, region-, entity-, fund- and portfolio-level analysis where the required data and permissions exist.
- Academic-cycle-aware leasing, renewal, availability and occupancy analysis.
- Financial analysis connecting operating drivers to revenue, expense, NOI and cash outcomes.
- Comparison of actual results against budget, forecast, underwriting and prior periods without confusing those bases.
- Historical reconstruction: what was known, expected, contracted, occupied, budgeted or forecast at a prior point in time.
- Cross-functional diagnosis and action management.
- Controlled investor, lender and university-partner reporting where agreements permit.
- Explainable forecasting and AI-assisted analysis built on governed metrics.

## 1.4 What this model is not

It is not a resident database, leasing transaction system, accounting ledger, applicant-screening engine, payment processor, legal contract repository, maintenance dispatch system or investment advisory system. Those systems may be integrated with approved read-only feeds or narrowly governed workflow APIs. The PWA's initial responsibility is to integrate, standardize, analyze, explain and coordinate—not silently replace systems of record.

---

# 2. Modeling principles and non-negotiable distinctions

## 2.1 Distinguish the property, its owner, its manager and its university partner

These are separate entities and can have many-to-many or effective-dated relationships.

- A **Property** is the physical real-estate asset / operating community used for property-level reporting.
- A **Legal Owner** is the entity holding title or ownership rights, where that information is available and relevant.
- An **Ownership Vehicle / Fund / JV** is an investment or holding structure. It is not automatically the same thing as the legal owner.
- A **Property Manager / Management Organization** is the organization responsible for management under an agreement.
- A **University / Campus** is an institutional partner or nearby institution. A property may serve one or multiple campuses; a campus may have multiple housing partners.
- A **P3 Agreement / Partnership** captures a specific contractual relationship and associated obligations, which may cover one or more assets or projects.

The model must never assume that property, owner, fund, manager and university are interchangeable hierarchy levels.

## 2.2 Distinguish property, building, unit, room and bed

A student-housing property may be managed at per-unit, per-room or per-bed grain. Some leases may cover an entire unit; others may be individual bed-space agreements. Inventory can be offline, held, under renovation, rentable, leased for a future term or physically occupied.

The data model must support:

- Property → one or more buildings (building may be optional for a single-building property).
- Building → one or more units / suites.
- Unit → zero or more rooms / bedrooms.
- Room → one or more rentable bed spaces where the operating model requires it.
- Rentable inventory represented consistently at the smallest unit that is independently leasable or allocatable.
- Unit-based leasing without forcing artificial bed allocations when the bed-level allocation is not meaningful.

**Canonical analytical rule:** preserve the source lease's commercial grain, then use an allocation or bridge model when bed-level analytics are required. Never convert one whole-unit lease into multiple independent lease agreements simply to make bed counts easier.

## 2.3 Distinguish status from event

A status is the current or effective state of an entity. An event is something that occurred at a point in time. For example:

- Lease status = Executed; lease event = lease executed on a date.
- Inventory status = Make-ready; event = move-out, inspection completed, work order closed.
- Project status = At risk; event = milestone moved, change order approved, forecast-at-completion updated.

Store status history or event history when it is needed to reconstruct past states, calculate elapsed time, or explain a trend. Do not rely on a mutable current-status column for historical analysis.

## 2.4 Distinguish contractual, operational and accounting measures

These concepts are related but not interchangeable:

- **Contractual rent:** amount promised under a lease, subject to lease terms and timing.
- **Scheduled rent:** expected billings under defined lease terms and period allocation.
- **Effective rent:** an analytical measure adjusted for defined concessions / incentives; calculation convention must be explicit.
- **Recognized rental revenue:** accounting amount recognized for the reporting period under approved accounting policy.
- **Receivable:** amount owed at a point in time.
- **Cash collection:** cash applied / received in a period.
- **Physical occupancy:** physically occupied rentable inventory on a date.
- **Leased occupancy:** inventory covered by qualifying leases for a defined date or term.
- **Preleasing:** executed future-term leases as a share of future-term inventory, measured as of a snapshot date.
- **NOI:** management / investment measure whose inclusions, exclusions and accounting bridge must be approved by Finance.

The model must retain separate facts for these concepts and expose clearly labeled metrics. A visually similar percentage must never be silently substituted for another.

## 2.5 Separate actual, budget, forecast, underwriting and scenario

These are different data bases and need versioning:

- Actual: posted or approved transaction / operational fact.
- Budget: approved plan version for a financial or operational period.
- Forecast: latest expected outcome, with version, creation date and assumptions.
- Underwriting: approved or archived investment assumptions at acquisition / investment decision.
- Scenario: hypothetical modeled assumptions, not an approved plan or forecast.
- Target: operating goal or threshold, which may not equal budget.

Comparisons must identify the basis, version, period and status. Never overwrite prior forecast versions if forecasting accuracy or management history is to be measured.

## 2.6 Separate business effective time from system-recorded time

For any entity or fact that changes over time, capture as appropriate:

- **Effective time:** when the fact was true in the business.
- **Recorded time:** when the platform received or recorded the fact.
- **Snapshot time:** when a periodic state was measured.
- **As-of time:** the time context selected by the user or report.

This supports late-arriving transactions, backdated lease changes, historical budgets, corrections and “what did we know then?” analysis.

## 2.7 Design for multiple currencies, time zones and calendars

The initial synthetic company may use USD and one configured fiscal calendar, but the model should not embed those assumptions. Currency, exchange-rate basis, property time zone, local business date, fiscal calendar and academic calendar must be explicit attributes or related reference entities.

---

# 3. Conceptual enterprise domain map

The following diagram describes logical relationships, not a physical ERD. Cardinalities and optionality must be refined during authorized discovery.

```mermaid
erDiagram
    ORGANIZATION ||--o{ PROPERTY_ORG_ASSIGNMENT : manages_or_operates
    ORGANIZATION ||--o{ OWNERSHIP_RELATIONSHIP : participates_in
    OWNERSHIP_ENTITY ||--o{ OWNERSHIP_RELATIONSHIP : owns_or_holds
    OWNERSHIP_ENTITY ||--o{ PROPERTY_OWNERSHIP : holds_interest_in
    PROPERTY ||--o{ PROPERTY_OWNERSHIP : has
    PROPERTY ||--o{ BUILDING : contains
    BUILDING ||--o{ UNIT : contains
    UNIT ||--o{ ROOM : contains
    ROOM ||--o{ BED : contains
    PROPERTY }o--o{ CAMPUS : serves
    CAMPUS ||--o{ UNIVERSITY : belongs_to
    PROPERTY ||--o{ PARTNERSHIP_ASSET : participates_in
    PARTNERSHIP_AGREEMENT ||--o{ PARTNERSHIP_ASSET : governs
    UNIVERSITY ||--o{ PARTNERSHIP_AGREEMENT : partner_to
    PROPERTY ||--o{ PROSPECT_ACTIVITY : receives
    PROSPECT ||--o{ PROSPECT_ACTIVITY : generates
    PROSPECT ||--o{ APPLICATION : submits
    APPLICATION ||--o{ LEASE_AGREEMENT : may_result_in
    LEASE_AGREEMENT ||--o{ LEASE_SPACE_ALLOCATION : allocates
    BED ||--o{ LEASE_SPACE_ALLOCATION : may_be_allocated
    UNIT ||--o{ LEASE_SPACE_ALLOCATION : may_be_allocated
    LEASE_AGREEMENT ||--o{ LEASE_EVENT : has
    PROPERTY ||--o{ OCCUPANCY_SNAPSHOT : measured_by
    BED ||--o{ INVENTORY_STATUS_EVENT : has
    PROPERTY ||--o{ FINANCIAL_TRANSACTION : records
    ACCOUNT ||--o{ FINANCIAL_TRANSACTION : classifies
    PROPERTY ||--o{ BUDGET_LINE : planned_by
    PROPERTY ||--o{ FORECAST_LINE : forecast_by
    PROPERTY ||--o{ WORK_ORDER : has
    VENDOR ||--o{ WORK_ORDER : may_service
    VENDOR ||--o{ PURCHASE_ORDER : receives
    DEVELOPMENT_PROJECT ||--o{ PROJECT_MILESTONE : contains
    PROPERTY ||--o{ DEVELOPMENT_PROJECT : may_be_subject_to
    PROPERTY ||--o{ CAPITAL_PROJECT : has
    CAPITAL_PROJECT ||--o{ CAPITAL_COMMITMENT : incurs
```

### 3.1 Common analytical contexts

The same business fact may be viewed by:

- Portfolio / management company.
- Region / market.
- Property / building / unit / room / bed.
- Campus / university / partnership agreement.
- Legal entity / ownership vehicle / fund / JV.
- Academic year / academic term / milestone / calendar date.
- Lease type / resident cohort (aggregate only by default) / lead source / campaign.
- Account / financial statement category / vendor / project.
- Budget version / forecast version / underwriting version / scenario.

Not every fact can or should be sliced by every context. The model must specify supported dimensions for each fact to prevent invalid joins and misleading aggregation.

---

# 4. Proposed domain catalogue and entity definitions

The entity list below is a logical starting point. It is intentionally broader than the first release. Each entry identifies a proposed grain, key relationships and why it matters. Physical tables and column types are deferred to the architecture specification.

## 4.1 Corporate organization, roles and scope

| Entity | Proposed grain | Key relationships | Purpose / important attributes |
|---|---|---|---|
| Organization | One organization / legal or operating unit per effective version | Parent organization; property assignments; ownership relationships | Management company, operating entity, department, investment vehicle or partner organization. Include organization type, status, effective dates and stable business ID. |
| Organization Unit | One department / team / operating unit per effective version | Parent organization unit; employee assignment | Supports proposed role ownership, reporting responsibility and action routing. Avoid hard-coding actual Campus Apartments departments before validation. |
| User / Employee Reference | One internal application identity; optional pseudonymous employee mapping | Role assignments; scope assignments | Application account and approved role mapping. POC uses synthetic users only; do not store unnecessary HR personal data. |
| Persona Role | One reusable responsibility profile | User-role assignment; permission policy | Executive, COO, CFO/FP&A, asset, regional, property, leasing, analyst, marketing, university partnership, facilities, procurement, development, investor reporting, IT/data and legal/risk. |
| Role Assignment | One user-to-role assignment with effective period | User; role; approver | Supports multiple concurrent roles, delegation, effective dates and expiry. |
| Scope Assignment | One user/role-to-data-scope assignment | User/role; property/region/entity/fund/project/partner scope | Supports row-level entitlements. Scope is distinct from persona role. |

## 4.2 Portfolio, property and asset hierarchy

| Entity | Proposed grain | Key relationships | Purpose / important attributes |
|---|---|---|---|
| Portfolio | One reportable portfolio grouping per effective version | Properties; ownership vehicles; report scope | A management, investment or planning grouping. Portfolio membership may overlap and should be effective-dated. |
| Region | One operational region per effective version | Markets; properties; manager assignment | Organizational/geographic roll-up; may change without changing property's identity. |
| Market | One defined market / campus market per version | Campuses; properties; market indicators | Geography used for comparisons and external context. Include definition, boundaries, source and version. |
| University | One institution | Campuses; agreements | Institutional counterparty; include identifiers and approved public reference data only. |
| Campus | One campus / campus location | University; properties; academic calendar | A university may have multiple campuses; properties may serve multiple campuses. |
| Property | One physical property / operating asset per effective version | Buildings; management; ownership; campus; projects | Stable property business ID, name, address (if approved), property type, status, opening/stabilization dates, time zone, market, region, campus relationships. |
| Building | One physical building per property | Property; units | Optional where the property is modeled as one building. |
| Unit | One apartment / suite / rooming unit | Building/property; rooms; leases | Unit code, floor plan, capacity, rentable status, unit-based rent basis. |
| Room | One separately identified room or bedroom where required | Unit; beds | Enables individual bedroom-level leasing within a unit. |
| Bed | One independently leasable / allocatable bed space | Room/unit/property; inventory status; lease allocation | Canonical smallest inventory grain for per-bed operations. Include rentable flag, capacity, effective dates, attributes. |
| Floor Plan | One reusable floor-plan type / version | Unit; property | Bedroom/bath count, area, bed capacity, layout classification and effective dates. |
| Property Attribute History | One property attribute / effective interval | Property | Historical record of status, class, ownership/management assignment, rentable inventory or other historically reportable characteristics. |

## 4.3 Ownership, management and investment structure

| Entity | Proposed grain | Key relationships | Purpose / important attributes |
|---|---|---|---|
| Legal Entity | One legal entity | Ownership vehicle; property; contract | Distinguish legal owner, operating entity, borrower, manager and counterparty. Entity identifiers are restricted. |
| Ownership Vehicle | One fund / JV / investment vehicle | Investors; property interests; financial statements | Investment grouping distinct from physical asset and legal owner. |
| Ownership Relationship | One entity-to-entity relationship for an effective interval | Legal entity; ownership vehicle; parent entity | Ownership percentage, relationship type, effective dates and source evidence. |
| Property Ownership Interest | One ownership interest in a property for an effective interval | Property; legal entity / vehicle | Percentage or share, interest basis, effective dates, source and confidentiality class. |
| Management Agreement | One agreement/assignment governing management of asset(s) | Property; management organization; owner | Management scope, term, fees, service obligations and status; contractual details restricted. |
| Investment | One acquisition, disposition or investment event | Property; vehicle; counterparty | Purchase/sale date, decision status, approved basis, capital invested and source. Sensitive and permission-limited. |
| Underwriting Version | One version of investment assumptions for an asset/deal | Property/investment; scenario | Rent, occupancy, concessions, expenses, capex, timing, exit and valuation assumptions. Preserve prior versions. |
| Asset Plan | One approved plan per asset / planning period / version | Property; objectives; actions; budgets | NOI, leasing, capital, service, staffing and market goals; owner, approval, status and milestones. |

## 4.4 University partnerships and P3

| Entity | Proposed grain | Key relationships | Purpose / important attributes |
|---|---|---|---|
| Partnership Agreement | One agreement / amendment version | University; company/legal entity; properties/projects | Agreement type, parties, effective dates, term, obligations, reporting requirements, confidentiality and source repository reference. Do not store legal interpretation as fact. |
| Partnership Asset | One agreement-to-property/project relationship | Agreement; property or project | Captures which assets and development projects fall under agreement scope. |
| Partnership Obligation | One deliverable / obligation under agreement | Agreement; owner; due date | Obligation type, KPI, due date, status, evidence link, approver and notification rule. |
| Partner Report Definition | One recurring report specification per partner/agreement | Agreement; KPI; audience | Approved measures, period, due date, format, recipients, review/approval and retention. |
| Partner Meeting / Decision | One meeting/decision record | University; agreement; action | Optional relationship history and action tracker; access limited. |

## 4.5 Academic calendar and time

| Entity | Proposed grain | Key relationships | Purpose / important attributes |
|---|---|---|---|
| Calendar Date | One calendar date | Fiscal calendar; academic term; facts | Day, week, month, quarter, year, holiday and reporting period attributes. |
| Fiscal Calendar | One organization's reporting calendar | Fiscal periods | Fiscal year start, period definitions, close schedule and version. |
| Fiscal Period | One fiscal reporting period | Fiscal calendar | Period number, start/end, open/closed status, close version. |
| Academic Calendar | One university/campus calendar version | Campus; terms; milestones | Academic-calendar source, version and effective dates. |
| Academic Year | One academic year | Campus/calendar; terms | Start/end dates, label, summer treatment, cohort mapping. |
| Academic Term | One term within academic year | Academic year; campus | Term start/end, lease-up window, move-in/out window and target inventory. |
| Academic Milestone | One milestone date per term/version | Academic term | Days-before-start reference points: 365/270/180/120/90/60/30 etc.; move-in, classes begin, exams, break and move-out. Milestone names are configurable. |
| Business Date Context | One property-local business-date context for a timestamp | Property time zone; calendar date | Avoids UTC/local-date errors for daily reports and cutoff logic. |

## 4.6 Demand, leasing and renewal

| Entity | Proposed grain | Key relationships | Purpose / important attributes |
|---|---|---|---|
| Prospect (pseudonymous) | One prospect identity within permitted deduplication scope | Lead activity; applications; property/campaign | POC uses generated opaque IDs only. Production identity resolution must follow privacy and policy. |
| Lead / Inquiry Event | One inquiry or lead event | Prospect; property; campaign; source | Event timestamp, channel, source, desired term, property interest, attribution and status. Preserve event history. |
| Tour / Engagement Event | One tour or engagement event | Prospect; property; staff/resource (optional) | Scheduled/completed/no-show/cancelled, channel, timestamps and outcome. |
| Application | One application submission / version | Prospect; property; desired term; screening source | Track status and timestamps only in analytics unless approved. Do not ingest protected attributes or screening rationale by default. |
| Application Stage Event | One stage transition event | Application; stage definition | From/to stage, timestamp, source and actor class; used for funnel and ageing. |
| Lease Agreement | One legal/contractual lease agreement version | Property; lessee surrogate; term; lease-space allocation | Lease ID, type, executed/start/end dates, status, rent terms, deposits/fees (if allowed), amendment/version and renewal flag. Resident PII excluded from POC. |
| Lease Space Allocation | One lease-to-inventory allocation interval | Lease; bed and/or unit | Quantity, allocation dates and allocation basis. Supports both individual-bed and entire-unit leasing. |
| Lease Event | One lease lifecycle event | Lease; property; academic term | Created, offered, executed, amended, renewed, transferred, cancelled, terminated, move-in/out. |
| Lease Charge Schedule | One scheduled charge component/period per lease version | Lease; revenue category | Contractual charges and timing. Should only be used if accounting/lease data rights allow. |
| Concession | One incentive/concession component attached to lease/campaign | Lease; campaign; charge schedule | Amount, type, timing, term, effective dates and approval basis. Distinguish recurring rent discount from one-time credit. |
| Renewal Cohort | One defined set of expiring lease/bed records at a snapshot | Property; term; lease | Cohort eligibility rule/version, snapshot date, eligible count and outcome window. |
| Renewal Offer | One offer event per eligible lease/bed cohort member | Lease; offer template/version | Offer date, proposed terms, accepted/declined/pending/expired status; personal communications excluded. |
| Renewal Outcome | One final / interim renewal result per cohort member | Renewal offer; new lease | Status, date, new rent/terms and transition. Separate accepted from executed. |

## 4.7 Inventory, occupancy and availability

| Entity | Proposed grain | Key relationships | Purpose / important attributes |
|---|---|---|---|
| Inventory Status Definition | One controlled status value and meaning | Bed/unit; status event | Rentable, offline, held, available, leased future, occupied, notice, vacant, make-ready, ready, maintenance hold. Definitions must be mutually consistent. |
| Inventory Status Event | One status transition for one inventory item | Bed/unit; property; date/time | From/to status, effective timestamp, recorded timestamp, reason category and source. |
| Occupancy Event | One occupancy lifecycle event for a bed/unit | Bed/unit; lease; move-in/out | Physical move-in/out and effective dates. A lease alone does not prove physical occupancy. |
| Occupancy Snapshot | One inventory item or property aggregate at a defined snapshot date and term | Property; bed/unit; term | Status, rentable/offline, leased, occupied, available and snapshot metadata. Prefer item-level snapshot where feasible; aggregate snapshots can be derived. |
| Availability Forecast | One forecasted inventory status interval / period | Bed/unit; property; scenario | Expected availability date, confidence, cause and model version. Not an actual state. |
| Unit Turn | One turn / make-ready event per unit/bed | Inventory; move-out; work orders; vendor | Move-out date, inspection, work started/completed, ready date, cost and reason. Define whether turn is unit or bed level. |

## 4.8 Finance, accounting and planning

| Entity | Proposed grain | Key relationships | Purpose / important attributes |
|---|---|---|---|
| Chart of Accounts | One account mapping/version | Legal entity; account category; financial statement line | Account number, description, effective dates, account type and mapping approval. |
| Account Mapping | One source account-to-enterprise category mapping version | Source system/account; enterprise account | Enables cross-system standardized reporting while preserving source account. |
| Financial Transaction | One posted / imported accounting line item | Entity; property; account; date; vendor (optional) | Amount, debit/credit or signed amount convention, currency, accounting date, posting date, document reference, source ID and close status. |
| Financial Transaction Allocation | One transaction-to-property / cost center / project allocation | Transaction; property/project/entity | Supports shared costs. Allocation percentages must sum to 100% where fully allocated. |
| Revenue Schedule / Recognition | One recognized revenue amount by lease/accounting period | Lease/charge; property; GL account | If available; distinguish contractual schedule from accounting recognition. |
| Receivable Snapshot | One customer/contract balance at snapshot | Lease/charge; property; date | Aggregate aging and balance; avoid unnecessary identity attributes. |
| Cash Receipt / Application | One receipt/application allocation | Receivable; lease; property | Cash amount/date/application state; payment identifiers restricted. |
| Budget Version | One approved or working budget version per scope/fiscal year | Entity; property; owner; approval | Status, version, creation/approval dates and assumptions. |
| Budget Line | One budget amount per account/category/property/entity/period/version | Budget version; account; period | Amount, currency, allocation basis and confidence/status. |
| Forecast Version | One forecast run / version for a scope and horizon | Scenario; property; period | Snapshot creation date, forecast model/version, assumptions and approval state. |
| Forecast Line | One forecast measure per entity/property/account/period/version | Forecast version; dimensions | Amount/quantity, actualized portion, forecast portion, scenario and confidence band where supported. |
| Scenario Assumption | One assumption per scenario/version/entity/period | Scenario; metric; property/market | Rent growth, occupancy, concessions, wage/utilities inflation, capex timing etc. |
| Close Status / Reconciliation | One close/reconciliation status per entity/period/process | Fiscal period; entity | Data source close date, reconciliation outcome, exceptions and signoff. |

## 4.9 Operations, maintenance and services

| Entity | Proposed grain | Key relationships | Purpose / important attributes |
|---|---|---|---|
| Work Order | One service/maintenance request | Property; unit/bed; category; vendor | Work type, priority, opened/closed timestamps, status, work-order cost, source ID. Sensitive resident narrative should be excluded or redacted. |
| Work Order Event | One status/action transition | Work order; date/time; role/actor class | Assigned, accepted, scheduled, in progress, parts hold, completed, reopened. |
| Maintenance Category | One normalized work type | Work orders | Plumbing, HVAC, electrical, appliance, grounds, life safety etc. Configurable taxonomy. |
| Inspection | One inspection occurrence | Unit/bed/building; property | Type, due date, completion date, result category and corrective action. |
| Preventive Maintenance Plan | One recurring maintenance schedule | Asset/equipment/property | Interval, asset, task, owner and compliance evidence. |
| Service Request / Case | One resident or operational service case | Property; category; linked work order | Aggregate service categories and resolution; narrative/PII restricted. |
| Utility Consumption | One meter/account/commodity/period measure | Property/building; vendor; period | Consumption, cost, units, meter, degree-day or occupancy normalization inputs. |
| Vendor | One vendor / service provider | Contracts; PO; invoice; work order | Approved vendor identity, categories, status, region, insurance/compliance state. |
| Vendor Contract | One contract/version | Vendor; property/entity; scope | Start/end, rate schedule, service level, renewal/notice and scope. Contract details restricted. |
| Purchase Order | One PO header/version | Vendor; entity; property/project | Approval status, committed amount, currency and expected date. |
| Purchase Order Line | One PO line | PO; account/category; item/service | Quantity, unit price, allocation and property/project. |
| Invoice | One vendor invoice/header | Vendor; PO; entity | Invoice date, due date, amount, approval/payment status; line-level detail where approved. |
| Invoice Line | One invoice line allocation | Invoice; account; property/project | Cost classification and allocation. |

## 4.10 Marketing, market intelligence and demand context

| Entity | Proposed grain | Key relationships | Purpose / important attributes |
|---|---|---|---|
| Campaign | One campaign/version | Channel; market; property; academic term | Campaign objective, dates, budget, owner, audience and attribution model. |
| Marketing Channel | One standardized channel/source category | Lead events; campaign | Paid search, organic, referral, campus, social, listing marketplace, events, other. |
| Lead Source Mapping | One raw source-to-standardized channel mapping version | Source system; marketing channel | Preserve raw source text and mapped category. |
| Marketing Spend | One spend line by campaign/channel/period/property/market | Campaign; account; period | Actual and committed expense with currency and source. |
| Market Indicator | One indicator by geography/source/period | Market; campus; property cohort | Enrollment, supply, deliveries, rent trend, competitor supply, employment or other licensed/public indicator. Each measure requires source, definition and rights. |
| Competitor Property | One public competitor asset/reference | Market; campus | Publicly available attributes only; not a claim of complete market coverage. |
| Competitor Snapshot | One observed public metric per competitor/date/source | Competitor; market; indicator | Asking rent, advertised availability or other observed item; record capture date and methodology. |

## 4.11 Development, capital and asset execution

| Entity | Proposed grain | Key relationships | Purpose / important attributes |
|---|---|---|---|
| Development Project | One project / phase | Property; campus; partnership; ownership vehicle | Project type, stage, planned/actual dates, total beds, budget, source and approval status. |
| Project Phase | One phase per project | Project; milestones | Design, approvals, construction, commissioning, lease-up etc. |
| Project Milestone | One milestone/version | Project/phase; owner | Baseline date, current forecast date, actual date, criticality and status. |
| Capital Project | One capital initiative / work package | Property; asset plan; vendor | Scope, owner, approved budget, expected benefit, schedule and status. |
| Capital Commitment | One commitment / cost item | Capital project; PO/invoice | Committed, actual, forecast-at-completion and contingency draw. |
| Project Change Order | One approved/pending scope or cost change | Project; vendor; approval | Amount, schedule impact, reason and approval state. |
| Project Benefit Outcome | One post-project measure / evaluation period | Capital/development project; property KPI | Before/after metrics, baseline, target and realized outcome; must control for confounding factors. |

## 4.12 Reporting, action, governance and AI

| Entity | Proposed grain | Key relationships | Purpose / important attributes |
|---|---|---|---|
| Metric Definition | One versioned KPI/measure definition | Data elements; owner; tests | Formula, units, grain, aggregation, effective date, status and certification. |
| Data Source | One logical source system/feed | Dataset; owner; connector | Source owner, criticality, sensitivity, SLA, permitted purpose and rights. |
| Data Load Batch | One ingestion/extract/load run | Source; dataset; pipeline | Started/ended, watermark, row counts, rejects, status and code version. |
| Data Quality Result | One rule result per dataset/run/partition | Rule; source; load batch | Pass/fail/warning, severity, affected records and remediation owner. |
| Report Definition | One report template/configuration/version | Metrics; audience; scope | Layout, filters, period logic, owner, approval and output class. |
| Report Run | One generated report instance | Definition; user; data snapshot | Parameters, generation time, dataset version, approvals, recipients and retention. |
| Exception | One actionable signal / issue instance | Metric/entity; rule; owner | Threshold, impact, severity, state, evidence and lifecycle. |
| Action | One assigned task or corrective action | Exception; property/project; owner | Description, due date, expected outcome, status, evidence and closure. |
| Decision Record | One decision / approval record | Action; scenario; meeting; approver | Decision, rationale, options, date, authority and related evidence. |
| Audit Event | One auditable application/data event | User/service; object; time | Actor, action, object, result, request ID and before/after reference where permitted. |
| AI Interaction Metadata | One AI request metadata record | User, tool, metric, model/version | Purpose, token/cost class, tools invoked, latency, feedback and outcome; avoid retaining unnecessary prompt content. |

---

# 5. Relationship rules and business invariants

These are business-level invariants to validate and test, not merely database foreign-key constraints.

## 5.1 Organization and asset invariants

1. A property has one stable property business ID even if its name, region, owner or management assignment changes.
2. Property-to-region, property-to-market, property-to-campus, property-to-manager and property-to-owner relationships are effective-dated where change history matters.
3. A property may have multiple ownership interests; percentages must reconcile according to the defined ownership basis and date.
4. Legal owner, managing entity, investment vehicle and university partner must remain distinct roles.
5. A portfolio is a reporting grouping, not necessarily a legal ownership group.
6. Aggregations across properties must respect the user's permitted organizational scope.

## 5.2 Inventory invariants

1. A bed cannot be counted as both online rentable inventory and offline inventory for the same effective instant under the same inventory policy.
2. Inventory status definitions must specify whether states such as held, leased future, occupied, notice, vacant, make-ready and ready are mutually exclusive, overlapping flags or separate lifecycle dimensions.
3. Rentable inventory denominator must be defined per measure and date. Offline / non-leasable inventory must not silently enter a rentable-bed denominator.
4. A unit-based lease may consume the full unit capacity; bed allocations must not exceed the unit's allocatable capacity unless a documented exception applies.
5. A lease allocation must be valid only for its effective date interval and must not create overlapping exclusive allocations for the same bed unless an approved shared/alternate model exists.
6. Current physical occupancy requires a valid move-in / move-out or authoritative occupancy state, not just an executed lease.
7. Future leasing and current physical occupancy are separate facts.

## 5.3 Leasing invariants

1. Funnel metrics must state whether they count unique prospects, application records, leases, beds, units or events.
2. Prospect deduplication must be governed; raw leads are not automatically unique prospects.
3. Gross executed leases and net leased beds are distinct; cancellations / reversals must be counted using event timing and cohort logic.
4. Renewal eligibility and conversion must use a documented cohort window and rules.
5. A renewal accepted but not executed must not be reported as an executed renewal unless the metric explicitly describes accepted renewals.
6. Leasing pace comparisons must align dates by comparable academic milestones when used for term performance.
7. Leasing targets must be versioned and traceable to an approved source or clearly labeled as synthetic / provisional.

## 5.4 Financial invariants

1. Every financial amount has a currency, sign convention, accounting date, posting/source date and source lineage.
2. Account mappings are versioned and Finance-approved before metrics are labeled certified.
3. Shared costs require allocation rules and reconciliation to the original amount.
4. Actuals, budget, forecast, underwriting and scenarios remain separate records / bases.
5. Budget variance favorability depends on category: higher revenue is generally favorable; higher operating expense is generally unfavorable, but special cases require explicit rules.
6. NOI must have an approved included/excluded account mapping and accounting basis.
7. Cash collections, receivables, recognized revenue and contractual rent must not be combined into one “revenue” measure.
8. Portfolio per-bed metrics use a consistent and disclosed denominator and period basis.
9. Multi-currency aggregation requires an explicit conversion date/rate type and reporting currency.

## 5.5 Temporal invariants

1. Every effective-dated record has non-overlapping effective intervals where exclusivity is required.
2. Historical snapshots preserve the reference data / definitions that applied at capture time or carry version keys so results can be reconstructed.
3. Late-arriving corrections are traceable; reports can indicate whether historical totals have been restated.
4. Academic term comparisons must use a consistent milestone convention and term cohort mapping.
5. Date/time values used in operational daily workflows must be interpreted in the property's local time zone; storage timestamps should preserve an unambiguous instant.

---

# 6. Canonical business processes and event lifecycles

## 6.1 Prospect-to-lease lifecycle

```mermaid
flowchart LR
    A[Inquiry / Lead] --> B[Prospect Qualified]
    B --> C[Tour / Engagement]
    C --> D[Application Started]
    D --> E[Application Submitted]
    E --> F[Application Decision]
    F --> G[Lease Offered]
    G --> H[Lease Executed]
    H --> I[Pre-Move-In]
    I --> J[Move-In / Physical Occupancy]
    E --> X[Withdrawn / Abandoned]
    F --> Y[Declined / Cancelled]
    G --> Z[Offer Expired]
    H --> K[Amended / Transferred / Cancelled]
```

The model records events and durations between stages, not merely a current status. Actual stage definitions, event timestamps and cohort attribution must be validated against the source system.

## 6.2 Lease-to-occupancy lifecycle

Lease execution does not immediately imply physical occupancy. Inventory may transition from available to leased-future, then move-in / occupied, then notice, move-out, make-ready, ready and available. Some stages can overlap with work-order states; therefore inventory status, lease status and physical occupancy should be separate but related dimensions.

## 6.3 Renewal lifecycle

Identify an expiring lease / bed cohort → establish eligibility under configured policy → send offer → pending → accepted / declined / expired → execute new lease → transfer or move-out. Store the cohort snapshot date and the rule version so conversion rates can be reconstructed.

## 6.4 Financial close lifecycle

Source transaction ingestion → account mapping → validation / allocation → close status → reconciliation → certified period → report publication. Data loaded before close is provisional if it may change. A report must display its accounting basis and close status.

## 6.5 Budget and forecast lifecycle

Plan assumptions → working budget → review → approval → locked approved version → actualization / forecast updates → reforecast version → variance and forecast accuracy evaluation. Forecast versions must be immutable once published, even if superseded.

## 6.6 Work-order and unit-turn lifecycle

Request opened → priority/triage → assigned → scheduled → in progress / parts hold → completed → verified / reopened. Unit-turn lifecycle includes notice / move-out, inspection, scope, work, quality check and ready-for-occupancy. Capture both elapsed time and waiting time categories where possible.

## 6.7 Capital / development lifecycle

Concept / feasibility → approved scope and budget → design / entitlement → procurement → construction → change control → commissioning → lease-up / stabilization → benefits review. Baseline dates and budgets must be immutable versions to measure variance.

---

# 7. Analytical architecture: logical facts, dimensions and grain

## 7.1 Modeling approach

Use a dimensional analytical model with conformed dimensions and business-friendly semantic views. Preserve source-level staging and lineage; use enterprise facts for reusable analysis; use semantic models for curated calculations; and use application APIs for authorization, query validation, aggregation and response metadata.

A star schema is the default for reporting simplicity, but not every data domain should be forced into one universal fact. Event facts, periodic snapshots, transaction facts, accumulating snapshots and bridge tables serve different analytical purposes.

## 7.2 Recommended fact-table families

| Fact family | Recommended grain | Main use | Important caution |
|---|---|---|---|
| FactProspectEvent | One source-normalized inquiry / engagement event | Demand, source, funnel and response-time analysis | Deduplicate prospects separately from events. |
| FactApplicationStageEvent | One application stage transition | Funnel conversion and stage aging | Keep application and prospect count grains distinct. |
| FactLeaseBedAllocation | One lease-to-bed allocation interval/version | Bed leasing, rent, term and renewal analysis | Use bridge / allocation for unit-based leases; do not multiply lease count. |
| FactLeaseChargeSchedule | One lease charge component per scheduled period/version | Contractual rent / concession schedules | Not equal to GL-recognized revenue. |
| FactInventoryStatusEvent | One inventory item status transition | Status history and availability lifecycle | Must capture effective and recorded timestamps. |
| FactInventorySnapshot | One bed/unit per snapshot date and academic term context | Occupancy, leased, available inventory | Snapshot is semi-additive over time; do not sum across dates. |
| FactOccupancyEvent | One move-in / move-out / occupancy event | Physical occupancy and duration | Event status can be corrected or backdated. |
| FactRenewalEvent | One renewal lifecycle event per eligible item | Renewal funnel and retention | Preserve cohort snapshot and maturity window. |
| FactGLTransaction | One posted accounting transaction line | Actual revenue/expense and audit drill-through | Do not aggregate with invoice/PO amounts without mapping. |
| FactFinancialPeriodSummary | One account/property/entity/period/close-version | Faster management P&L analysis | Must reconcile to transaction facts. |
| FactReceivableSnapshot | One receivable balance per snapshot / due category | Aging and collection risk | Balance is semi-additive; do not sum across snapshot dates. |
| FactCashApplication | One cash application allocation | Cash collected and application tracking | Avoid double-counting cash receipt header and allocation. |
| FactBudgetLine | One account/property/entity/fiscal-period/budget-version | Budget versus actual | Budget versions are immutable. |
| FactForecastLine | One measure/account/property/period/forecast-version | Forecast and scenario comparisons | Preserve run date and forecast horizon. |
| FactWorkOrderEvent | One work-order state transition | Service operations and SLA analysis | Count unique work orders separately from events. |
| FactWorkOrderSnapshot | One work order per snapshot date | Backlog / aging trends | Snapshot measures are semi-additive over time. |
| FactUnitTurn | One unit or bed turn cycle | Days-to-ready and vacancy exposure | Grain must match unit/bed model. |
| FactUtilityUsage | One meter / commodity / period | Consumption and cost normalization | Meter allocation / estimated reads need flags. |
| FactMarketingSpend | One campaign/channel/property/market/period spend line | Cost per lead/lease and channel ROI | Attribution windows and shared spend allocation matter. |
| FactCapitalSpend | One project / cost code / transaction or commitment | Capex budget, commitments and actuals | Separate commitment, invoice and paid cash. |
| FactProjectMilestoneSnapshot | One project milestone / snapshot or version | Schedule variance and delivery risk | Keep baseline vs current forecast vs actual. |
| FactMarketIndicator | One market / indicator / period / source | Market context and competitive signals | Source rights, comparability and confidence required. |
| FactActionEvent | One action lifecycle event | Action accountability and outcome | Do not equate task closure with business outcome. |

## 7.3 Conformed dimensions

Minimum logical dimensions:

- DimDate, DimTime (only if time-of-day analysis is needed), DimProperty, DimBuilding, DimUnit, DimRoom, DimBed.
- DimOrganization, DimOrganizationUnit, DimRegion, DimMarket, DimCampus, DimUniversity.
- DimOwnershipEntity, DimOwnershipVehicle, DimFund/JV, DimManagementOrganization.
- DimAcademicYear, DimAcademicTerm, DimAcademicMilestone, DimFiscalCalendar, DimFiscalPeriod.
- DimLeaseType, DimLeaseStatus, DimLeaseStage, DimLeadSource, DimCampaign, DimRenewalCohort.
- DimAccount, DimRevenueCategory, DimExpenseCategory, DimVendor, DimProject, DimCapitalCategory.
- DimScenario, DimBudgetVersion, DimForecastVersion, DimUnderwritingVersion.
- DimCurrency, DimSourceSystem, DimDataQualityStatus.

Some dimensions are role-playing dimensions, such as executed date, lease start date, lease end date, posting date, accounting date and snapshot date. Reuse the same date dimension with clearly named roles rather than creating semantically inconsistent date tables.

## 7.4 Bridge tables and many-to-many relationships

Use explicit bridges for relationships that are naturally many-to-many:

- Property ↔ Campus (with primary/secondary service relationship and effective dates).
- Property ↔ Portfolio (membership period and reporting allocation).
- Property ↔ Ownership Entity / Vehicle (ownership interests by effective period).
- Property ↔ Management Organization (contract/assignment period).
- Lease ↔ Bed/Unit (allocation quantity and date interval).
- Shared financial transaction ↔ Property / project / cost center (allocation percent and method).
- User ↔ Role ↔ Scope (authorization assignment; managed in application security domain).
- Agreement ↔ Property / Development Project (partnership scope).

Never solve a many-to-many relationship by duplicating facts without an explicit allocation rule. Repeated joins are a frequent cause of inflated financial totals and duplicated lease/bed counts.

## 7.5 Slowly changing dimensions and historical attributes

Use effective-dated / Type 2 history for attributes where a past report must reflect the historical value, such as property region assignment, ownership/management scope, property status, market classification, floor plan classification, account mapping and approved metric definition. Use Type 1 overwrite only for corrections that intentionally restate history (for example, fixing a typographical label), with an audit record.

A new dimension version does not automatically mean every fact must restate. The analytical requirement must state whether the fact should report under current hierarchy or historically effective hierarchy. Support both views where business users need them (e.g. “current regional rollup” vs “region at time of transaction”).

## 7.6 Snapshot and semi-additive handling

Occupancy, receivables, inventory status, work-order backlog and balance-sheet-style facts are usually snapshots. They can be summed across properties at the same snapshot date, but must not be summed across multiple snapshot dates to produce a meaningful total. The semantic layer must require a selected date or a defined period-end / average rule.

## 7.7 Data grain declaration standard

Every fact must document:

1. A single sentence stating exactly what one row represents.
2. Natural/business key and surrogate key.
3. Event time, effective time, recorded time and snapshot time where applicable.
4. Supported conformed dimensions.
5. Additive, semi-additive and non-additive measures.
6. Allocation / bridge rules.
7. Duplicate detection and source correction behavior.
8. Expected load frequency and late-arrival window.
9. Data sensitivity and authorized drill-down level.
10. Reconciliation source and test.

---

# 8. Semantic layer and business calculation contracts

## 8.1 Purpose

The semantic layer is the single governed definition of metrics used by dashboards, reports, exports, APIs, forecasts and AI tools. The React application must not calculate core business measures independently. AI must not invent formula logic or query raw tables to calculate official metrics.

## 8.2 Metric definition contract

Each KPI definition must include:

| Field | Description |
|---|---|
| Metric ID / key | Stable identifier, e.g. `LEA-001` / `leasing.pace_pct` |
| Display name | Business-friendly label |
| Definition | Plain-language meaning and business purpose |
| Owner / steward | Proposed accountable domain; validation required |
| Grain | Bed, lease, prospect, property-period, transaction, etc. |
| Numerator / denominator | Explicit components where applicable |
| Formula | Mathematical expression and implementation rule |
| Inclusion / exclusion | Event/status/account rules |
| Date basis | Execution, effective, posting, accounting, snapshot, term-relative |
| Aggregation | Sum, ratio-of-sums, weighted average, end-of-period, average balance, latest value |
| Unit / currency | Count, beds, USD, percent, days, per-bed, etc. |
| Comparison logic | Prior year, pace date, budget, forecast, underwriting, peer group |
| Missing/zero behavior | N/A, zero, unknown, not loaded; never silently substitute |
| Certification | Draft, provisional, certified, retired |
| Version / effective date | Preserves historical meaning |
| Tests | Deterministic fixture and reconciliation cases |

The companion CA-EIP-KPI-001 provides the initial dictionary and calculation test suite.

## 8.3 Aggregation standards

- Ratios: aggregate numerator and denominator first, then divide; do not average percentages unless a weighted average is explicitly intended.
- Weighted rent: weight by bed-months or unit-months as appropriate.
- Per-bed measures: use a defined average inventory or occupied-bed denominator; label the period.
- Financial amounts: sum only within compatible currency, period, accounting basis and entity scope.
- Forecasts: compare version to version or basis to basis; do not add forecast and actual portions twice.
- Snapshots: use selected date, period end or an explicitly defined average; do not sum across snapshot dates.
- Cohort metrics: use a stable cohort membership rule and maturity window; incomplete cohorts should be labeled provisional.
- Market benchmarks: use source-defined methodology and peer grouping; show sample size and source date where material.

## 8.4 Report and AI result metadata

Every material result should return: metric IDs/versions; selected scope; date/period basis; currency/unit; filters; aggregation; as-of timestamp; source refresh timestamp; source quality status; close / forecast status; permission scope; and drill-through reference when permitted.

---

# 9. Data provenance, source ownership and ingestion contract

## 9.1 Candidate source domains

The following are source *types*, not claims that Campus Apartments uses any specific vendor or product.

| Business data | Candidate source type | Proposed data owner | Ingestion / quality considerations |
|---|---|---|---|
| Property / building / unit / bed | PMS / property inventory | Property operations | Reconcile inventory capacity and effective dates; distinguish offline from absent. |
| Lead / tour / application | CRM / leasing platform | Leasing / marketing | Preserve raw event; deduplicate; attribution and privacy controls. |
| Lease and renewal | Leasing / PMS / lease document system | Leasing operations | Status history, amendments, cancellation events and per-bed allocation. |
| Move-in / move-out / occupancy | PMS / resident operations | Property operations | Lease does not prove occupancy; local-time event handling. |
| GL actuals / account mapping | Accounting / ERP / GL | Controller / Finance | Reconcile to closed books; retain account/source ID; signed amount conventions. |
| AP / vendor / invoice / PO | AP / procurement system | Finance / procurement | Separate commitments, invoices, accruals and payment. |
| Budgets / forecasts | Planning tools / controlled spreadsheets | FP&A | Immutable versions, scenario assumptions and approval status. |
| Work orders / turns / inspections | Maintenance / facilities platform | Facilities / property ops | Status history, priority, SLA calendar and unit/bed links. |
| Marketing campaigns / spend | Marketing automation / ad platform / GL | Marketing and Finance | Attribution window, shared spend and licensed-data constraints. |
| Ownership / underwriting | Investment management / legal records | Asset / investment / legal | Sensitive, effective-dated, approved disclosure scope. |
| P3 / university agreements | Contract repository / partnership records | University partnership / Legal | Obligation, due date, evidence, approval and audience rights. |
| Development / capital | Project management / cost system | Development / Finance | Baseline vs forecast vs actual, change control, commitments. |
| Market data | Licensed research / public datasets | Investment / market research | Source rights, date, methodology, geography and comparability. |

## 9.2 Source data contract

Each source feed should define:

- Source system and business owner.
- Dataset, object, field and natural key.
- Business purpose and permitted use.
- Data classification and personal/sensitive fields.
- Event / effective / recorded timestamp semantics.
- Currency, time zone and code mappings.
- Expected update frequency, delivery mechanism and availability target.
- Incremental extraction and deletion/correction behavior.
- Late-arriving and backdated data policy.
- Reconciliation totals and quality checks.
- Retention, licensing and redistribution restrictions.
- Failure escalation and source owner contacts.

## 9.3 Data lineage

For every reportable metric, maintain lineage from metric definition → semantic expression → curated fact/dimension → transformation rule → staged record → source dataset/field → load batch. Where full column-level lineage is not initially practical, begin with dataset and transformation-level lineage and expand by materiality.

## 9.4 Data quality dimensions

- Completeness: expected records and required fields present.
- Validity: values within allowed domains/ranges.
- Consistency: related facts agree (e.g. capacity and allocated beds).
- Uniqueness: duplicate natural keys and events identified.
- Timeliness: feed freshness relative to agreed SLA.
- Reconciliation: totals tie to source / control totals.
- Referential integrity: facts resolve to valid dimensions or approved unknown members.
- Historical continuity: events/snapshots support required trend reconstruction.
- Traceability: source, batch, transformation and definition version present.

## 9.5 Quality status behavior

Recommended statuses: Certified, Provisional, Stale, Partial, Failed, Not Available, Not Applicable. A page should not quietly display a number from a failed or partial feed as if it were current. The status must be visible at metric or dataset level, with an explanation and last successful refresh.

---

# 10. Temporal model: academic, fiscal and operational time

## 10.1 Four clocks

The model must be able to distinguish:

1. **Calendar time:** date and time in the property or corporate time zone.
2. **Academic time:** academic year, term, milestone and days-before-term-start.
3. **Fiscal time:** fiscal year, accounting period, close status and posting date.
4. **Operational / event time:** lease execution, move-in/out, work-order transitions, inspection, turn and project milestones.

## 10.2 Academic pace alignment

A leasing pace curve is usually most useful when compared at the same number of days before a term start or the same academic milestone. Define:

`PaceDay = TermStartLocalDate - SnapshotLocalDate`

A pace comparison must also align property inventory cohort, term type, status inclusion, lease measure (leases vs beds), and target basis. For a term with a different calendar, the date-offset key is more reliable than comparing identical calendar dates.

## 10.3 Lease and revenue periods

Lease execution date, lease effective start/end, rent schedule dates, charge due dates, accounting recognition periods and cash receipt dates are separate date roles. A monthly rent schedule may span multiple fiscal periods. Finance determines accounting recognition; analytics may calculate contractual scheduled rent separately.

## 10.4 Historical snapshots

Capture regular snapshots at a cadence appropriate to each analytical need:

- Leasing funnel / pace: daily or weekly during leasing season; less frequently outside peak season.
- Inventory / availability: daily where operational changes matter.
- Occupancy: daily or month-end, depending on source and use.
- Receivables: daily/weekly or accounting-period snapshot.
- Financial actuals: transaction-level loads plus certified period close.
- Work-order backlog: daily or weekly.
- Forecast: each approved run; preserve run/version and assumptions.
- Project schedule/cost: at baseline changes and regular progress updates.

Cadences are proposed; source capability, business usage and cost determine production SLAs.

---

# 11. Financial information model and reporting bases

## 11.1 Financial statement and management reporting layers

Separate the raw source chart of accounts from standardized management categories and formal reporting structures. Proposed layers:

1. Source account / transaction line.
2. Enterprise account mapping and category hierarchy.
3. Management P&L presentation.
4. Approved NOI definition / reconciliation bridge.
5. Budget / forecast / underwriting mapping.
6. Partner / investor / lender reporting view where authorized.

Do not discard source account or journal identifiers when mapping to common categories.

## 11.2 Suggested high-level management P&L taxonomy

This is a neutral illustrative taxonomy, not Campus Apartments' actual chart of accounts:

- Rental income / scheduled rent.
- Concessions and rental credits.
- Other property income / fees.
- Vacancy / bad debt / collection adjustments (treatment requires Finance approval).
- Net operating revenue.
- Payroll and benefits.
- Repairs and maintenance.
- Utilities.
- Contract services / security / cleaning / grounds.
- Marketing and leasing expense.
- Insurance / taxes / other property operating costs.
- Property management fees (classification requires entity/accounting context).
- Total operating expenses.
- NOI / management operating result.
- Below-NOI items: interest, depreciation, amortization, taxes, capital, corporate allocations and other non-operating items as relevant.

The model should not imply that one P&L layout or NOI convention applies to every ownership/management agreement.

## 11.3 Accrual, cash and commitment basis

For finance and operations, preserve separate measures:

- Posted actual expense / revenue.
- Accrued but unposted expense (if approved and sourced).
- Open purchase commitments.
- Invoice received / approved / paid.
- Cash collected / applied.
- Scheduled contractual rent.
- Recognized revenue.
- Forecast run-rate.

Any “current spend” or “forecast expense” metric must state whether it includes commitments, accruals or only posted GL actuals.

## 11.4 Shared-cost allocation

Where corporate or regional costs are allocated to properties, store the original transaction and a separate allocation record containing amount, allocation basis, driver, percentage, version and approval. Support views both before and after allocations where Finance needs to reconcile them.

## 11.5 NOI integrity

NOI must be a certified metric only after Finance approves the included/excluded accounts, accounting basis, property management fee treatment, taxes/insurance treatment, corporate allocations, one-time items and period conventions. Any POC NOI is an explicitly illustrative management measure.

---

# 12. Data sensitivity, access and permitted analytical grain

## 12.1 Suggested data classification

| Classification | Examples | Default handling |
|---|---|---|
| Public | Public campus names, public market data, public property facts | Usable subject to source rights and accuracy labels. |
| Internal | Aggregate operational KPIs, property performance, internal report configurations | Authenticated users; scoped by role/property/region. |
| Confidential business | Property financials, budgets, forecasts, vendor prices, investment assumptions | Need-to-know access; entity/property/fund/project scope; audit access. |
| Restricted personal / contractual | Resident identity, applicant data, employee data, bank/payment detail, confidential agreement terms, investor identity | Excluded from synthetic POC; production ingestion only with documented purpose, legal review, strict access and minimization. |

## 12.2 Analytical minimization

The analytics layer should prefer aggregated, pseudonymous or de-identified facts. Most business questions can be answered at property, bed, term, cohort, account or category level without displaying resident names, contact details, protected attributes or application screening details.

## 12.3 Permission-aware aggregation

Authorization applies to both detail and aggregate results. The service must prevent leakage through filters, row counts, drill-through, exports, AI answers, error messages and saved reports. Small-cell suppression or aggregation thresholds may be required for sensitive cohorts; the threshold is a policy decision to validate.

## 12.4 External audiences

University, owner, investor and lender access must use separate audience entitlements tied to agreements and disclosure rights. Internal dashboard visibility does not imply external report eligibility. Each external report needs an audience, approval, permitted KPI set, period, delivery record and retention rule.

---

# 13. Persona-to-information model coverage

The 16 proposed personas should use the same conformed facts but different default scopes, metrics and interaction patterns.

| Persona | Primary business information domains | Typical decisions supported |
|---|---|---|
| P01 Executive leadership | Portfolio, finance, leasing, occupancy, asset plans, risk, capital, forecast | Capital allocation, intervention, strategic priorities and performance review |
| P02 COO / portfolio operations | Property, leasing, occupancy, maintenance, turns, service, staffing, action | Operating standards, resource allocation and escalation |
| P03 CFO / Controller / FP&A | GL, accounts, budget, forecast, AR, cash, commitments, NOI, entity | Close, budget, variance, liquidity, forecast and reporting control |
| P04 Asset manager / investment | Property, ownership, underwriting, NOI drivers, capex, market, forecast | Asset plan, capex, rent/expense actions, hold/renovate/finance analysis |
| P05 Regional manager | Region/property, leasing, occupancy, renewals, operations, P&L, actions | Coaching, property intervention and regional resource allocation |
| P06 Property manager | Bed/unit, lease/renewal, occupancy, lead, work order, turns, expenses | Daily prioritization, availability, service and local operating decisions |
| P07 Leasing operations manager | Funnel, leases, renewals, rent, concessions, inventory, targets | Leasing process, team productivity, price/concession strategy and retention |
| P08 Leasing / business data analyst | All approved analytical domains, snapshots, definitions, reports | Forecasting, analysis, reconciliation, report creation and insight |
| P09 Marketing / demand-generation analyst | Campaign, spend, lead, funnel, market, campus and property | Channel allocation, campaign optimization and demand generation |
| P10 University partnership / P3 manager | Agreement, obligations, partner reports, projects, property, KPIs | Contract/partner delivery, issue escalation and relationship management |
| P11 Facilities / maintenance leader | Work orders, turns, inspections, utilities, vendors, asset condition | Work prioritization, readiness, service standards and maintenance spend |
| P12 Procurement / vendor management | Vendor, contract, purchase order, invoice, category, property/project | Sourcing, contract compliance, spend control and supplier performance |
| P13 Development / capital projects leader | Project, milestone, capex, commitments, change order, lease-up | Schedule/cost control, risk mitigation and project delivery |
| P14 Investor / ownership reporting | Ownership vehicle, property, approved financial and operational KPIs, reports | Authorized performance oversight and reporting (restricted) |
| P15 CIO / data / platform administrator | Sources, pipelines, lineage, quality, identity, usage, reliability | Data trust, access, platform operation and integration governance |
| P16 Legal / risk / compliance | Agreements, obligations, approvals, audit, access, issue and policy | Contract compliance, disclosure control, audit and risk oversight |

### 13.1 Cross-persona shared concepts

The highest-value shared concepts are property, rentable inventory, academic term, lease and renewal cohort, occupancy, operating revenue, expense, budget/forecast version, NOI, market, action/exception and data freshness. These must be defined once and exposed through permission-aware services.

---

# 14. Business-domain analytical subject areas

| Subject area | Core facts | Conformed dimensions | Principal outputs |
|---|---|---|---|
| Portfolio performance | Financial period summaries, occupancy snapshots, forecast lines, actions | Property, region, portfolio, period, scenario | Executive scorecard and portfolio variance |
| Leasing demand | Prospect events, application stage events, lease allocations | Property, campus, term, channel, campaign, date | Funnel, conversion, lead response and source performance |
| Leasing pace | Lease events, lease-bed allocations, inventory snapshots | Property, term, pace-day, lease type | Pace curve, target attainment and prior-year comparison |
| Occupancy / availability | Inventory snapshots, occupancy events, unit turns | Property, bed/unit, term, date, status | Current/future occupancy and vacancy exposure |
| Renewals | Renewal cohort, offers, outcomes, lease facts | Property, term, cohort, date | Eligibility, conversion, retention and rent change |
| Revenue / receivables | GL transactions, rent schedule, receivable snapshots, cash applications | Property, account, period, lease/term | Rent realization, receivables and collections |
| Expense / procurement | GL/AP, PO, vendor contract, invoice, commitment | Property, vendor, account, category, period | Budget variance, vendor spend and cost per bed |
| NOI / planning | GL, budget, forecast, shared cost allocations | Property, entity, account, fiscal period, version | NOI bridge, forecast and scenario |
| Maintenance / readiness | Work-order events/snapshots, turn facts, inspections | Property, unit/bed, category, vendor, date | Backlog, SLA, days-to-ready and maintenance cost |
| Marketing | Campaign, spend, prospect/lead events | Campaign, channel, property, market, term | Cost per lead/application/lease and attribution |
| Asset / investment | Underwriting, asset plan, financial facts, capital spend, market facts | Property, vehicle, scenario, period | Plan-versus-actual and investment sensitivities |
| Development / capital | Project, milestone, change order, commitment and spend | Project, phase, property, vendor, period | Cost/schedule variance and forecast-at-completion |
| University / P3 | Agreement, obligation, partner report, development project | University, agreement, property, project, period | Obligation status and partner KPI pack |
| Investor / ownership | Approved financial summaries, ownership relationships, report runs | Vehicle, entity, property, period | Controlled ownership reporting |
| Data quality / governance | Load batch, quality result, audit, metric version | Source, dataset, property, period, status | Freshness, completeness, lineage and certification |

---

# 15. Canonical synthetic enterprise: model contract

A separate companion document, CA-EIP-SYN-001, defines the fictional demonstration company, 16 properties, regions, academic calendars, operating assumptions, data volumes and deliberately engineered business scenarios. This business model document establishes the rules that the synthetic dataset must follow.

## 15.1 Synthetic data rules

- Use entirely fictional company, property, campus, employee, vendor, prospect and resident-surrogate names.
- Do not use Campus Apartments' internal or confidential information.
- Do not use actual resident or applicant personal data.
- Use stable deterministic identifiers and a fixed random seed so all modules produce reproducible results.
- Every generated source record must include synthetic source name, synthetic source ID, batch ID and generated timestamp.
- Label all displayed financial figures as fictional demonstration data.
- Synthetic financial values are not market benchmarks, underwriting advice or claims about Campus Apartments.
- Generate both normal operating data and controlled anomalies / exceptions to demonstrate how the product works.

## 15.2 Canonical model acceptance

The synthetic environment is accepted when:

1. Property, building, unit and bed counts reconcile.
2. Every lease allocation references valid inventory and an academic term.
3. No inventory item has an impossible overlapping exclusive lease allocation.
4. Occupancy and leasing facts remain distinct and reconcile to generated lifecycle events.
5. Financial transaction debits/credits or signed amounts reconcile to generated source control totals.
6. Account mapping produces the expected management P&L.
7. Budget, actual, forecast and scenario remain distinct and versioned.
8. Regional and portfolio aggregations reconcile to property totals.
9. Scenario anomalies trigger the intended KPI and exception behavior.
10. All generated facts can be reproduced from a fixed seed and generator version.

---

# 16. Traceability to the master functional requirement domains

The business model must support, at minimum, the following requirement prefixes from CA-EIP-MFR-001. The traceability matrix should be expanded to individual requirement IDs in the detailed backlog.

| Requirements domain | Business model elements | Required analytical outputs |
|---|---|---|
| ENT — Enterprise workspace | Persona, role, scope, property context, metric metadata | Role-specific home, common navigation and context |
| POR — Portfolio / property | Portfolio, region, market, property, ownership, management | Portfolio hierarchy, property comparisons and current/historical grouping |
| LEA — Leasing | Prospect, lead event, application, lease, allocation, stage | Funnel, conversion, pace, cancellation and rent |
| OCC — Occupancy / inventory | Bed/unit, status event, occupancy event, snapshot, turn | Rentable, leased, physical, available and forecast inventory |
| REN — Renewals | Cohort, eligibility, offer, outcome, renewal lease | Retention, conversion and rent change |
| REV — Revenue / receivables | Charge schedule, GL, receivable, cash application | Contractual / scheduled / recognized / collected distinctions |
| FIN — Financial performance | Account, mapping, transaction, budget, forecast, close | P&L, variance, NOI and forecast |
| EXP — Expense / procurement | Vendor, contract, PO, invoice, GL allocation | Spend, commitment, cost driver and vendor performance |
| MNT — Maintenance / facilities | Work order, event, turn, inspection, utility | Backlog, SLA, readiness and cost |
| MKT — Marketing / market | Campaign, channel, spend, lead, market indicator | Channel effectiveness and market context |
| AST — Asset / investment | Ownership, underwriting, asset plan, capital, NOI | Plan-versus-actual and investment sensitivity |
| DEV — Development / capital | Project, phase, milestone, commitment, change order | Cost/schedule control and stabilization |
| REP — Reporting | Metric version, report definition/run, audience | Reusable reports and controlled distribution |
| ACT — Exception / action | Exception, action, decision, metric | Prioritization, accountability and outcome |
| IAM — Identity / access | User, role, scope, audience, organization | Scoped row-level permissions and separation of duties |
| DAT — Data / metrics | Source, batch, lineage, quality, metric definition | Certified metrics, freshness and reconciliation |
| INT — Integration | Source feed, key mappings, load batch, source event | Controlled ingestion and source lineage |
| GOV — Governance | Owner, steward, approval, version, retention | Metric / data ownership and change control |
| AI — AI | Metric, approved tool, interaction metadata, source reference | Grounded analysis and controlled model use |
| P3 — Partnerships | University, agreement, obligation, partner report | Contract-aligned partner performance |
| INV — Investor reporting | Ownership vehicle, property interest, audience, report | Restricted investor/owner analytics |
| LEG — Legal / risk | Agreement, obligation, approval, audit, issue | Compliance and evidence tracking |
| OPS — Platform / data operations | Source, batch, quality result, refresh and incident | Data availability, recovery and operational observability |

---

# 17. Decisions intentionally deferred to technical architecture

The following are not business-model decisions and should be determined later:

- Physical database schemas, table names, data types, indexes, partitioning and retention implementation.
- SQL Server edition / hosting and deployment topology.
- ELT/ETL technology, orchestration and CDC approach.
- API service boundaries, endpoint naming, pagination and caching implementation.
- Authentication provider, SSO protocol, identity lifecycle and authorization engine.
- Data lake / warehouse / lakehouse platform choices.
- Front-end state management, charting library, component framework and PWA cache strategy.
- AI model provider, hosting, orchestration, embedding and retrieval implementation.
- Monitoring, logging, alerting, backup, disaster recovery and security tooling.

These choices must satisfy the business requirements but should not redefine the business concepts.

---

# 18. Open business-model decisions for authorized discovery

Prioritize validation of the following before declaring the model company-ready:

1. What is the actual rentable inventory grain for each property archetype: unit, room, bed, or mixed?
2. Are beds independently leased, and how are unit-based and bed-based leases represented?
3. What is the authoritative property and inventory master?
4. How are properties grouped for operational, geographic, financial and ownership reporting?
5. What are the exact academic calendar types, terms and leasing milestones?
6. What are the canonical lease lifecycle statuses and event timestamps?
7. How are prospects deduplicated across channels and properties?
8. What counts as a new lease, renewal, transfer, cancellation and executed bed?
9. How is renewal eligibility defined, and when does the renewal denominator mature?
10. What is the source of physical occupancy and move-in/move-out evidence?
11. Which accounting basis and chart of accounts should drive management reporting?
12. What is the approved NOI definition for each relevant report type/entity?
13. How are concessions, fees, bad debt, write-offs, refunds and credits classified?
14. How are shared costs and corporate allocations handled?
15. What budget and forecast versions exist, and who approves them?
16. What are the close cadence and provisional/certified financial cutoffs?
17. Which operational metrics are captured in source systems (turns, work orders, utilities, inspections)?
18. Which external market data sources are licensed and can be redistributed internally or externally?
19. Which ownership, lender, investor and JV structures must be modeled?
20. Which P3 / university agreements require distinct reporting and obligations?
21. Which employee roles can see which property, entity, fund, project and partner data?
22. Which metrics can be shared with university partners, investors or lenders?
23. What privacy, legal, contractual, audit and retention rules apply to source facts?
24. Which current Excel reports are business-critical, and what formulas or manual adjustments do they contain?
25. Which metrics are already certified by Finance / Operations, and which remain informal?

---

# 19. Recommended review and approval gates

| Gate | Review participants (proposed) | Exit criteria |
|---|---|---|
| G1 — Domain model review | Product, business analysis, property operations, leasing | Entity names, grains, relationships and workflow concepts accepted or marked open |
| G2 — Financial model review | Finance, Controller, FP&A, asset management | Account mapping approach, financial bases, NOI governance and variance rules approved |
| G3 — Leasing / inventory review | Leasing, property operations, regional operations | Bed/unit model, lease events, academic terms, occupancy and renewal logic approved |
| G4 — Extended domain review | Facilities, procurement, development, university partnership, legal | Source and obligation concepts validated for future roadmap |
| G5 — Data governance review | Data/IT, security, privacy, legal, business data owners | Classification, provenance, quality, authorization and retention approach approved |
| G6 — Analytics certification | Named metric owners and product | KPI definitions, tests, aggregation and certification status approved |
| G7 — Technical handoff | Architecture, engineering, QA, data engineering | Physical logical mapping, API contract and implementation backlog can be derived without unresolved critical ambiguities |

A signoff may approve the model as an assumption-based design for a synthetic product without representing Campus Apartments endorsement. Company-specific production approval requires authorized discovery and formal sponsorship.

---

# 20. Exit criteria for the Business Information & Analytical Model stage

This stage is complete when:

- The enterprise entity catalogue is approved as a logical baseline.
- Business relationships and cardinalities are documented.
- Bed/unit/lease inventory semantics are resolved for the intended product baseline.
- The academic / fiscal / operational temporal model is defined.
- Core business glossary terms are unambiguous.
- The priority KPI dictionary has formulas, owners, grain, aggregation and test cases.
- Financial reporting bases and NOI governance are explicit.
- Fact-table grains and supported dimensions are documented.
- Many-to-many relationships and allocations are modeled safely.
- Source ownership, provenance, lineage and quality contracts are defined.
- Security classifications and analytical grain constraints are documented.
- A canonical synthetic enterprise can exercise the core relationships and scenarios.
- Every requirement domain in CA-EIP-MFR-001 maps to one or more business concepts / analytical subject areas.
- Open questions and assumptions have named owners or explicit validation gates.

---

# 21. Next-stage deliverables

Once this model is reviewed, the next technical package should contain:

1. Logical-to-physical SQL Server mapping and DDL.
2. Source/staging, warehouse, semantic, application, audit and operations schemas.
3. ETL/ELT and synthetic data generation architecture.
4. Dimension/fact load sequencing and history handling.
5. Semantic SQL views / calculation contracts for certified KPIs.
6. ASP.NET Core API service boundaries, endpoint contracts and authorization enforcement.
7. React/TypeScript application architecture and persona workspace map.
8. Identity, audit, privacy, security and operational deployment specifications.
9. AI orchestration contracts using approved metric APIs and bounded tools.
10. Engineering epics and acceptance-linked backlog.

**The recommended immediate implementation priority remains the common property / academic term / inventory / leasing / finance model.** It is the smallest shared information foundation that supports the analyst, property manager, regional manager, finance, asset manager and executive experiences while allowing the broader platform to grow.

---

## Document control

| Attribute | Value |
|---|---|
| Document ID | CA-EIP-BIM-001 |
| Version | 1.0 |
| Status | Proposed / assumption-based |
| Owner | Product / Business Architecture (proposed) |
| Review cadence | At each major domain-model or KPI governance change |
| Change control | Version business definitions; do not silently change certified KPI meaning |
| Companion | CA-EIP-KPI-001 and CA-EIP-SYN-001 |

