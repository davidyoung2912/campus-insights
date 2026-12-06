# Campus Apartments Enterprise PWA
## Master Functional Requirements & Traceability Specification

**Document ID:** CA-EIP-MFR-001  
**Version:** 1.0 — Assumption-Based Enterprise Baseline  
**Prepared:** December 6, 2026  
**Document status:** Proposed product requirements; not authorized, approved or validated by Campus Apartments  
**Audience:** Product leadership, prospective business sponsors, business analysts, data owners, solution architects, engineering, security, finance and operations stakeholders  
**Relationship:** Fourth major product document, derived from the public research proposal, the POC implementation specification and the full product vision / enterprise requirements analysis.  
**Technology direction:** SQL data platform / warehouse, C#/.NET REST APIs, React + TypeScript responsive PWA, optional AI orchestration and approved source integrations.

---

## Document purpose and important limitation

This is the master functional requirements baseline for a possible Student Housing Enterprise Operating Intelligence Platform, using Campus Apartments as the prospective demonstration audience. It is intentionally more complete than a proof of concept and describes a long-term enterprise product. No internal Campus Apartments data, spreadsheets, process documentation, system credentials or employee interviews have been used. No part of this document should be represented as a verified statement about Campus Apartments' actual systems, workflows, policies, job descriptions, data definitions or unmet needs.

The document therefore uses **proposed roles, candidate source systems, illustrative data contracts and explicit validation questions**. Its purpose is to make the product concept sufficiently precise to plan, evaluate, discuss and eventually implement—while preserving a clear distinction between known public context and hypotheses that require authorized discovery.

The PWA is framed as a governed **system of insight and action coordination**, not automatically as a replacement for property-management, leasing, accounting, CRM, maintenance, ERP, investor, document or university-partner systems of record.

# Part I — Requirements framework and product controls

## 1. Executive definition

### 1.1 Product statement

Provide every authorized employee with one trusted, timely and actionable view of the student-housing business, tailored to the decisions they own, while using common financial and operational definitions and connecting insight to accountable follow-up.

### 1.2 Outcomes the platform is intended to improve

1. **Revenue realization:** qualified demand, lead conversion, leasing pace, rent realization, renewal retention, availability, collections and reduction of avoidable vacancy.
2. **Operating margin:** visibility and control over controllable expenditure, maintenance, turns, utilities, procurement, vendor performance and service productivity.
3. **Asset and capital performance:** actual versus business plan, NOI drivers, development delivery, capex prioritization and post-investment review.
4. **Planning quality:** forecasts, scenarios, target setting, variance explanations and early warning of emerging exposure.
5. **Management cadence:** less manual reporting, consistent operating reviews, clearer accountability and better follow-through.
6. **Data trust:** certified metrics, traceable source lineage, freshness indicators, data quality and controlled access.
7. **Partner and ownership confidence:** timely, accurate, contract-aligned and auditable reporting for authorized external stakeholders.
8. **Employee effectiveness:** reduce spreadsheet assembly and reconciliation while increasing time available for investigation, coaching and action.

These are intended outcomes, not claims that the software alone will create a particular financial result. Each benefit must be measured against a pre-launch baseline and evaluated with confounding factors such as market conditions, staffing, pricing, property renovations and policy changes.

### 1.3 Product boundaries

**In scope:** enterprise analytics, role-specific workspaces, historical and comparative analysis, KPI/semantic services, operational and financial forecasting, exception and action tracking, reporting, selected workflow coordination, governed external reporting, data administration and AI-assisted interpretation.

**Out of scope by default:** replacing PMS/CRM/GL/AP/AR systems; executing leases or changing resident records; performing autonomous pricing or applicant decisions; approving payments, journal entries, concessions or capital expenditure; making legal, credit, employment or investment decisions; or collecting sensitive personal data without a separately approved need and controls.

### 1.4 Foundational design principles

- One common analytical truth, multiple role experiences.
- Persona is a responsibility/decision profile, not a hard-coded job title.
- Metrics are calculated in governed services, not independently in React widgets or AI prompts.
- Every material figure carries scope, period, source timestamp, freshness and definition.
- The property, bed, lease, operating entity, legal owner, fund/JV and university partner are distinct business concepts.
- Historical reporting must reflect the hierarchy, inventory state, metric definition and budget version applicable to the selected period.
- The application should expose exceptions and action ownership, not only visualizations.
- Human review remains required for consequential actions and externally distributed outputs.
- Read-only integration is the default; write-back is a separate, approved capability.
- Security is enforced in the API/data layer, never only by hiding UI elements.

## 2. How to use this specification

### 2.1 Relationship between product vision and requirements

The full product vision expresses the opportunity, personas, problems and strategic capabilities. This master specification converts those concepts into traceable requirements, data/KPI contracts, permission expectations, acceptance intent and test evidence. It is the bridge between the product blueprint and subsequent solution architecture, detailed design and engineering backlog.

### 2.2 Requirement record content

Every requirement is identified by a stable ID and must be maintained with the following fields. Fields marked **TBD / validate** remain explicit open questions; they must not be silently guessed during implementation.

| Field | Required content |
|---|---|
| ID / title | Stable unique identifier; descriptive title; domain; version history |
| Priority / horizon | Must / Should / Bonus plus separate delivery horizon |
| Persona / decision | Roles that consume or own the capability; decisions it supports |
| Problem / outcome | Current-state problem hypothesis and desired business outcome |
| Functional behavior | Inputs, state transitions, business rules, edge cases and outputs |
| UI acceptance | Screen, interaction, context, mobile/tablet/desktop behavior and usability outcome |
| Source data / ownership | Candidate source, dataset/entity, grain, candidate steward and validation status |
| KPI contract | Metric IDs, numerator/denominator, date basis, aggregation, exclusions and calculation tests |
| API/service contract | Service capability, operation, filters, response metadata, error states and versioning |
| Permission rule | Required role, organizational scope, data classification and action permission |
| Freshness/failure | Expected refresh class, stale threshold, partial failure, fallback and user messaging |
| Audit/retention | Events captured, actor, timestamp, before/after where appropriate, retention policy owner |
| Verification | Unit, integration, data reconciliation, authorization, UI, accessibility and E2E tests |
| Telemetry | Product events and business adoption/outcome measures, not sensitive content |
| Dependencies / traceability | Parent capability, related requirements, source fields, metrics, tests and release |

A requirement is not considered implementation-ready until its mandatory fields are completed, reviewed by the relevant business/data/security owners and linked to testable acceptance criteria. This document proposes initial values and identifies where validation is needed.

### 2.3 Requirement ID conventions

| Prefix | Domain |
|---|---|
| ENT | Enterprise workspace, navigation and context |
| POR | Portfolio, property and ownership hierarchy |
| LEA | Leasing and demand |
| OCC | Inventory, occupancy and availability |
| REN | Renewals and retention |
| REV | Revenue, receivables and collections |
| FIN | Financial performance, close and planning |
| EXP | Expense, cost and procurement analytics |
| MNT | Maintenance, facilities and readiness |
| MKT | Marketing and market intelligence |
| AST | Asset and investment management |
| DEV | Development and capital projects |
| REP | Reporting and controlled distribution |
| ACT | Exception and action management |
| IAM | Identity, access and separation of duties |
| DAT | Data quality, lineage, metrics and historical data |
| INT | Source integration and ingestion |
| GOV | Data / product governance |
| AI | Governed AI capabilities |
| P3 | University partnership and public-private partnership management |
| INV | Investor / ownership reporting |
| LEG | Legal, risk, obligations and compliance support |
| OPS | Platform, data operations and service health |

IDs are stable even if priorities or delivery phases change. Retired requirements are marked Retired; IDs are never reused.

### 2.4 Priority semantics and delivery horizon

| Priority | Meaning | Guidance |
|---|---|---|
| **Must** | Required for a trustworthy, secure and coherent enterprise capability or essential persona workflow. | Implement once dependencies and validation gates are satisfied. “Must” does not mean “first release.” |
| **Should** | Materially improves effectiveness, depth, control or adoption. | Plan into an appropriate horizon after foundation and source-data readiness. |
| **Bonus** | Differentiated or advanced capability with meaningful potential, but dependent on maturity, economics or additional controls. | Evaluate by evidence and measured adoption, not novelty alone. |

Delivery horizon is separate: **H0 Governance / foundation**, **H1 Core shared analytics**, **H2 Operational execution**, **H3 Financial and planning intelligence**, **H4 Asset / capital / partner intelligence**, **H5 Advanced optimization / AI**. A Must may be delivered in H4 if its source data and governance prerequisites are not ready sooner.

### 2.5 Evidence and confidence labels

| Label | Definition | Permitted use |
|---|---|---|
| Public fact | Published by the company or a source cited in the product research | Context only; retain date and source |
| Industry signal | External sector or technology observation | Rationale, never company-specific proof |
| Strong assumption | Highly plausible student-housing operating practice | Synthetic data and initial requirement proposal |
| Design proposal | Product capability intentionally proposed as an improvement | Product vision and user testing |
| Requires validation | Depends on internal policy, workflow, source system, role, contract or metric | Must be resolved before production release |

### 2.6 Definition of Ready (DoR)

A requirement is Ready when: its problem and persona are validated or explicitly accepted as a design assumption; outcome and priority are approved; behavior and UI states are described; all business terms are defined; required data and source owners are identified; KPI semantics and calculation tests exist; API contract and permission rule are agreed; stale/failure behavior is specified; audit/retention class is reviewed; acceptance criteria are testable; dependencies are understood; and product telemetry is defined.

### 2.7 Definition of Done (DoD)

A requirement is Done only when: implemented behind appropriate feature/access controls; code and data tests pass; acceptance scenarios pass; authorization tests prove both allowed and denied access; metrics reconcile to test fixtures/source totals; accessibility and responsive checks pass; freshness/failure states are verified; audit events are present; telemetry has been validated without collecting unnecessary personal data; documentation and runbooks are updated; product/business owner accepts it; and known limitations are visible to users.

## 3. Assumptions and validation register

The following assumptions support an implementable initial product model. The confidence labels describe the plausibility of the design assumption—not whether Campus Apartments currently does it.

| ID | Assumption / design proposition | Confidence | Why it is needed | What must be validated |
|---|---|---|---|---|
| AS-001 | Properties are managed at some combination of property, building, unit, room and bed grain. | Strong | Student housing often requires per-bed inventory analysis. | Actual inventory grain and whether beds can be independently leased. |
| AS-002 | Leasing is seasonal and associated with academic years/terms. | Strong | Supports pace comparisons and term forecasting. | Academic calendar conventions, milestones, term types and exceptions. |
| AS-003 | The company tracks a leasing funnel from lead/inquiry through executed lease and move-in. | Strong | Supports conversion and demand analysis. | Actual stage names, source systems, deduplication and cohort rules. |
| AS-004 | Renewal decisions form a distinct operational cohort. | Strong | Renewal retention and future availability need separate tracking. | Eligibility, offer timing, transfer and roommate-change treatment. |
| AS-005 | Property performance is reviewed against budget and/or business plan. | Strong | Supports variance and management accountability. | Budget ownership, versions, period basis and approval process. |
| AS-006 | Financial actuals originate in an accounting/ERP/GL system. | Strong | Avoids treating spreadsheets as the financial system of record. | Actual systems, accounting basis, chart of accounts and close schedule. |
| AS-007 | Operational reports are assembled or enhanced in spreadsheets. | User-provided project premise | Guides Excel continuity and reporting migration. | Report inventory, owners, formulas, cadence and criticality. |
| AS-008 | A SQL warehouse is being introduced. | User-provided project premise | Makes a shared analytical layer plausible. | Warehouse platform, schemas, ingestion approach, ownership and maturity. |
| AS-009 | Property managers and regional managers need different levels of aggregation and action capability. | Strong | Drives persona-aware workspaces. | Actual roles, scope, decision rights and role overlap. |
| AS-010 | Finance requires controlled account mappings, close status and reconciliation. | Strong | Financial metrics must be trusted and auditable. | Close workflow, mapping governance, accounting treatment. |
| AS-011 | Maintenance readiness can affect vacancy/turn timing and resident service. | Strong | Connects operations to occupancy and revenue. | Maintenance source, turn process, make-ready statuses and SLA policy. |
| AS-012 | Marketing channel attribution may be available but imperfect. | Strong | Marketing ROI needs explicit source quality. | Attribution model, platform data, campaign costs and privacy constraints. |
| AS-013 | Some properties have third-party ownership or JV structures. | Public/industry context; validate per asset | Ownership and operating scope may differ. | Actual entity, fund, lender, investor and manager relationships. |
| AS-014 | University/P3 agreements create partner commitments and reporting needs. | Public company business-line signal; validate per agreement | Supports partner dashboards and obligation tracking. | Agreements, KPIs, recipients, reporting cadence and disclosure rights. |
| AS-015 | The product will integrate with existing systems rather than replace them initially. | Design proposal | Reduces risk and supports coexistence. | Approved architecture and integration permissions. |
| AS-016 | Role and data scopes may differ by region, property, legal entity, fund, project and partner. | Strong | Prevents overbroad access. | Actual authorization policy and segregation-of-duties requirements. |
| AS-017 | AI assistance should be limited to approved business APIs and documents. | Product/security proposal | Protects financial, personal and contractual information. | Enterprise AI policy, provider, retention and hosting constraints. |
| AS-018 | Forecasts must be explainable and measured against back-tests. | Product proposal | Prevents false confidence in modeled outcomes. | Existing forecasting methods, governance and materiality thresholds. |
| AS-019 | External partner/investor reports require approval and audience control. | Strong | Avoids accidental disclosure. | Contractual reporting rights, approvals, delivery channel and retention. |
| AS-020 | Mobile value is primarily exception handling, quick review and field operations. | Design proposal | Avoids shrinking desktop pages onto phones. | Which tasks are performed away from a desk and device policies. |
| AS-021 | Multiple employees may perform more than one persona role. | Strong | Supports flexible role assignments. | Identity, job codes, delegation and user provisioning. |
| AS-022 | Business metrics may differ between internal management, GAAP/statutory, lender and partner reporting. | Strong | Requires explicit basis labels and mappings. | Approved definitions and reconciliation bridges. |
| AS-023 | External market data may be licensed or subject to terms of use. | Strong | Controls ingestion and redisplay. | Vendor contract, redistribution rights, permitted storage. |
| AS-024 | Retention periods and privacy rules vary by record type and jurisdiction. | Requires validation | No generic retention duration is safe to assume. | Legal, privacy, employment, resident, contractual and tax requirements. |
| AS-025 | The PWA can support workflow coordination without becoming the system of record for leases/payments. | Design proposal | Enables action management while limiting operational risk. | Which write-back workflows are permitted and where. |

No synthetic dataset may be populated with actual resident names, student identifiers, contact details, payment credentials, bank information, employee personal records, non-public company financials or copied internal spreadsheets. Use fictional records and generated facts only.

## 4. Product scope and system boundary

### 4.1 Logical product boundary

The platform comprises: (1) a role-aware experience, (2) a governed analytical and semantic layer, (3) exception/action workflows, (4) reporting and controlled distribution, (5) forecasting and scenario services, (6) AI orchestration, (7) integration/warehouse operations and (8) security/governance administration.

### 4.2 Systems of record versus system of insight

| Information | Likely authoritative source type (validate) | PWA responsibility |
|---|---|---|
| Property/unit/bed inventory | PMS/property inventory | Consolidate, validate and analyze; no inventory write-back by default. |
| Prospects/leads/tours/applications | CRM/leasing system | Funnel analysis; no applicant decisioning. |
| Executed lease and status | Lease/PMS platform | Analyze executed events and status history. |
| Move-in/out / occupancy | PMS/operations system | Date-effective occupancy and trend. |
| GL actuals / AP / AR | Accounting/ERP | Read, map, reconcile, analyze and report. |
| Budget / forecast | FP&A tool or approved planning workbook | Version, compare, scenario and preserve approval. |
| Work orders / turns | Maintenance/PMS platform | Analyze status, SLA and readiness; operational control remains in source. |
| Purchase orders / vendors | Procurement/AP | Analyze commitments and spend; no payment approval by default. |
| Projects / capex | Project controls / finance | Track milestones and forecast; source remains authoritative. |
| Contracts / partner obligations | Contract repository / legal records | Approved metadata and links; legal interpretation remains with counsel. |
| Ownership/investor reporting | Entity/accounting/reporting process | Prepare controlled and approved packages only. |
| Market and campus context | Licensed/public sources | Display provenance, time, methodology and license constraints. |

### 4.3 Read-only-first policy

The initial enterprise product should be read-only against core source systems. Actions created in the PWA are actions/notes/assignments within the PWA, not lease, accounting, payment, vendor or maintenance source changes. Write-back can be considered only where the source system exposes a supported API, the data owner authorizes it, and a separate workflow defines approvals, idempotency, error recovery and audit.


# Part II — Persona and operating model

# 4. Persona Model and Enterprise Roles

## 4.1 Persona design principles

A persona is defined by **accountability and decisions**, not merely by job title. Actual employees may wear multiple hats; one employee may have several workspace roles, and one role may be shared by several people.

The design should support many-to-many user-to-role assignments; multiple property, region, fund, ownership-entity and partner scopes; temporary delegated access with expiry and audit; a configurable role-specific home workspace; shared global search and context; and different levels of detail and action authority for the same underlying metric.

## 4.2 Core and extended personas

The original ten personas remain the foundation. The full product expands the role model to include operating and governance responsibilities common in a vertically integrated real-estate company.

| ID | Persona | Primary accountability | Status |
|---|---|---|---|
| P01 | Executive leadership | Enterprise strategy, outcomes, risk and resource allocation | Core |
| P02 | COO / portfolio operations leader | Consistent execution across regions/properties | Core / expanded |
| P03 | CFO / Controller / FP&A | Financial integrity, planning, close, liquidity and performance | Core |
| P04 | Asset manager / investment management | Asset plans, NOI, valuation drivers and investment outcomes | Core |
| P05 | Regional manager | Performance and execution across assigned properties | Core |
| P06 | Property manager / community leader | Daily property performance, resident service, leasing coordination and cost control | Core |
| P07 | Leasing operations manager | Leasing strategy, pipeline, pricing and renewals | Core |
| P08 | Leasing / business data analyst | Data, analysis, forecasts, reports and insight | Core |
| P09 | Marketing / demand-generation analyst | Demand, channel economics and market positioning | Core |
| P10 | University partnership / P3 manager | Campus relationship, obligations, partner outcomes and project economics | Core |
| P11 | Facilities / maintenance leader | Work orders, turns, safety and asset condition | Extended |
| P12 | Procurement / vendor management | Spend governance, vendor value, contracts and purchasing | Extended |
| P13 | Development / capital projects leader | Project cost, schedule, risk and stabilization | Extended |
| P14 | Investor / ownership reporting | Approved reporting to funds, owners, lenders or JV stakeholders | Extended; sensitive |
| P15 | CIO / data / platform administrator | Data, architecture, security, access and platform operations | Core / expanded |
| P16 | Legal / risk / compliance | Legal exposure, policy controls, contracts and compliance | Extended; restricted |

## 4.3 Role clarity versus actual titles

The public company website lists senior leadership functions that include CEO, President/Chief Investment Officer, COO, CFO, CIO, investment, development, people and legal. Those titles establish plausible functional domains, but these are product roles, not a statement that Campus Apartments uses the exact same reporting structure or job titles. [C1]

## 4.4 The operating cadence model

- **Daily:** identify exceptions, take operational action, clear queues, respond to leads, monitor service and protect near-term revenue.
- **Weekly:** assess pace and trends, compare sites, allocate attention, manage campaigns, review work orders/turns and follow up actions.
- **Monthly:** close and explain financial results, reforecast, review property/region performance, evaluate expense run-rate, assess asset plans and report to partners.
- **Quarterly:** assess strategic performance, investment plans, university-partner outcomes, capital projects, liquidity and risk.
- **Annual / academic cycle:** budgets, rent and renewal strategy, staffing, marketing plans, capital budgets, development/lease-up plans and annual partnership reporting.

The product's recurring value comes from making these cadences easier, faster and more consistent—not just from the occasional executive dashboard.

---

# 5. Persona P01 — Executive Leadership

## 5.1 Business role and responsibilities

Executive leadership is accountable for enterprise direction, sustainable growth, risk appetite, resource allocation and the overall performance of the operating and investment platform. Decisions span revenue growth, expense discipline, capital deployment, portfolio composition, people, technology, partner relationships and reputation.

Typical responsibilities include setting annual and multi-year objectives; reviewing portfolio performance against budget, forecast and investment plan; identifying regions, assets and business lines creating or eroding value; deciding where to invest, intervene, refinance, reposition, develop, acquire or dispose; evaluating operating and capital risk; aligning finance, investment, development and property operations; and reviewing major university, investor and lender relationships.

## 5.2 Job-to-be-done and cadence

| Cadence | Work the product should improve | Desired experience |
|---|---|---|
| Daily | Receive fragmented updates, request explanations and wait for manual reports | Concise enterprise pulse highlighting material deviations, new risks and decisions awaiting attention |
| Weekly | Collect regional and finance commentary for leadership meetings | Consistent portfolio pack with drill-down from enterprise to market, property and driver |
| Monthly | Review results, forecast changes, exceptions and strategic initiatives | Reconciled narrative linking operating causes to revenue, expenses, NOI and forecast impact |
| Quarterly | Review capital allocation, investment priorities, university relationships and enterprise risk | Portfolio strategy and scenario workspace with assumptions, sensitivities and tracked decisions |
| Annual | Approve budgets, strategic targets and capital plan | Integrated annual planning views with traceable assumptions and bottom-up inputs |

## 5.3 Problem / solution pairings

| Priority | Problem statement | Proposed solution | Expected benefit |
|---|---|---|---|
| **Must** | Performance arrives in inconsistent formats and levels of aggregation | Executive cockpit with common definitions, as-of timestamps, budget/forecast comparisons and drill-down | Less reconciliation; more decision time |
| **Must** | Portfolio averages hide material property or market failures | Ranked exception view by financial exposure, occupancy, leasing pace, NOI and risk | Earlier, more targeted intervention |
| **Must** | Operating signals are not visibly connected to financial implications | Connect leasing, occupancy, rent, concessions, expenses and operations to revenue and NOI bridges | Understand the drivers behind financial outcomes |
| **Must** | Temporary variance and structural trend are hard to distinguish | Historical trend, seasonality, cohort and variance attribution | Better judgment about urgency and intervention |
| **Should** | Strategic choices lack a consistent scenario model | Scenario planning for rent, occupancy, concessions, expense inflation, capex and delivery timing | More disciplined strategic choices |
| **Should** | Meeting commitments are difficult to track | Decision register with owner, due date, expected outcome and follow-up result | Stronger execution accountability |
| **Should** | Leadership reporting is manually assembled | Scheduled executive packs with controlled commentary and source links | Reduced preparation and consistent communication |
| **Bonus** | Leaders lack a concise briefing before meetings | AI briefing grounded in approved data and linked source metrics | Faster orientation and more productive meetings |
| **Bonus** | External market changes are not translated into portfolio exposure | Market context overlay for supply, enrollment, competitor and rent indicators | Earlier strategic response |

## 5.4 Key executive workspace

Portfolio health and trend; revenue, NOI and margin versus budget/forecast; occupancy, leasing pace, renewals and rent realization; largest positive and negative contributors; regions/properties with deteriorating trajectories; forecast confidence and assumptions; capital project and development exposure; asset-plan status; open enterprise actions and unresolved risks; data freshness and reliability.

## 5.5 Success measures

Time to prepare monthly/quarterly executive reviews; percentage of material variances with named owner and response; time from first signal to executive awareness and decision; forecast error at portfolio/property level; percentage of decisions tracked to outcome; user trust in metrics and commentary.

---

# 6. Persona P02 — COO / Portfolio Operations Leader

## 6.1 Business role and responsibilities

The COO translates enterprise goals into repeatable property and regional execution. The role balances consistency with local market conditions and may oversee regional operations, property management practices, leasing execution, maintenance/service performance, operating procedures and staffing capacity.

## 6.2 Cadence and desired experience

| Cadence | Role activity | Product support |
|---|---|---|
| Daily | Scan critical property exceptions, service disruptions, readiness issues and staffing blockers | Operations command view with severity, impact, owner and age |
| Weekly | Review regional execution, leasing pace, turns, work-order backlogs and overdue actions | Cross-property performance review and exception trends |
| Monthly | Review operational cost, labor, service and property performance against plan | Operating scorecard, variance drivers and run-rate view |
| Quarterly | Standardize practices, allocate resources and prioritize improvement programs | Comparative analysis, playbook adoption and initiative tracking |
| Annual | Set operating standards, staffing assumptions and property priorities | Integrated operating plan with resource needs and outcomes |

## 6.3 Problem / solution pairings

| Priority | Problem | Solution | Benefit |
|---|---|---|---|
| **Must** | Operational performance is difficult to compare consistently | Common scorecard with configurable property cohorts and transparent definitions | Identify repeatable high/low performance |
| **Must** | Risks are escalated through email or meetings without a unified queue | Cross-functional exception register with severity, owner, due date and escalation | Clearer accountability and faster resolution |
| **Must** | Leasing, turns, maintenance and finance are reviewed separately | Integrated property view showing how service and readiness affect leasing, occupancy and cost | Earlier root-cause identification |
| **Must** | Recurring problems are not analyzed for recurrence | Root-cause categories, recurrence indicators and action-effectiveness tracking | Shift from firefighting to prevention |
| **Should** | Best practices at strong properties are not visible to peers | Peer comparison, practice library and controlled playbook distribution | Spread effective methods |
| **Should** | Staffing and service coverage are not forecast against demand | Workload, seasonal calendar and staffing capacity views | Better peak-period allocation |
| **Should** | Operating initiatives are hard to measure after launch | Baselines, targets, milestones and benefits realization | Evidence-based continuous improvement |
| **Bonus** | Daily synthesis across domains is manual | AI operations brief prioritizing high-value exceptions | Faster morning triage |

## 6.4 Key workspace and KPIs

Property operating scorecard; service and maintenance SLA; work-order backlog by age/severity; turn readiness; days-to-ready; vacancy days; leasing pace; resident service trends; controllable OpEx per bed; labor/service spend; overdue actions; recurring issues; operating initiative progress.

---

# 7. Persona P03 — CFO / Controller / FP&A

## 7.1 Business role and responsibilities

This persona protects financial integrity and translates operations into financial performance and forecasts. It may include distinct controller, accounting, treasury and FP&A responsibilities, but all need consistent definitions, reconciled data and visibility into drivers.

Responsibilities may include GL close and reporting; budget creation and consolidation; actual-versus-budget analysis; revenue, receivables, collections, bad debt and cash-flow visibility; expense classification, accruals, commitments and variance analysis; property/entity/portfolio reporting; forecasting and sensitivity analysis; capital spending; and lender/covenant reporting where applicable.

## 7.2 Cadence and desired experience

| Cadence | Role activity | Product support |
|---|---|---|
| Daily | Monitor material cash/AR issues, unusual postings, expense exceptions and data-load failures | Finance alert queue with drill-down and materiality controls |
| Weekly | Review collections, unusual spend, commitments and forecast changes | Weekly financial control view with trend, owner and transaction context |
| Monthly | Close, reconcile, explain actual-versus-budget and update forecast | Close cockpit, variance bridges and reusable commentary |
| Quarterly | Update outlook, capital/liquidity exposure and stakeholder reporting | Scenario and reporting workbench with controlled versions |
| Annual | Consolidate budget, assumptions and financial targets | Driver-based budget model with property inputs and approval status |

## 7.3 Problem / solution pairings

| Priority | Problem | Solution | Benefit |
|---|---|---|---|
| **Must** | Financial reporting definitions differ across teams and workbooks | Governed account mappings, property/entity dimensions and certified measures | One reconciled reporting basis |
| **Must** | Manual report preparation and commentary consume close/FP&A capacity | Automated close packs, variance bridges, drill-through and reusable commentary templates | Shorter cycle and more analysis time |
| **Must** | Expense overruns are noticed after month-end | Near-period spend and commitment monitoring with materiality thresholds | Earlier cost intervention |
| **Must** | Operating results are not easily explained from financial totals | Link variance to leasing, occupancy, rates, service, work orders and vendor spend where available | Actionable explanations |
| **Must** | Budget, actual, forecast and prior year are inconsistently compared | Versioned scenario/period model with explicit basis, currency, accrual/cash treatment and source | Fewer comparison errors |
| **Should** | Forecast revisions require manual consolidation | Driver-based rolling forecast for rent, occupancy, concessions, collections, payroll, utilities, repairs and capex | Faster repeatable forecast |
| **Should** | Invoice and spend patterns are difficult to benchmark | Vendor, account, property, unit/bed and cost-per-occupied-bed analysis | Identify outliers and savings |
| **Should** | Financial analysis does not incorporate seasonality | Academic-cycle-aware cash and NOI views including turn/move-in periods | More realistic planning |
| **Bonus** | Commentary drafting is repetitive | AI drafts variance explanations from approved facts for finance approval | Less narrative effort |
| **Bonus** | Multiple forecast scenarios are difficult to compare | Sensitivity workbench with controlled scenario versions | Better planning decisions |

## 7.4 Key financial workspace

Actual vs budget vs latest forecast vs prior year; revenue, rental income, concessions, other income and bad debt; controllable and non-controllable expenses; property/region/entity P&L where permitted; NOI bridge; receivables and aging; cash flow and commitments where available; GL drill-down; close checklist and reconciliation status; budget/forecast versions and assumptions.

## 7.5 Finance-specific governance

Distinguish operational analytics from official financial statements. Each measure must state whether it is GL-derived, operationally estimated, accrual-adjusted, cash-based, management-defined or externally reported. A dashboard NOI should not be represented as official NOI until Finance approves the mapping and accounting treatment.

---

# 8. Persona P04 — Asset Manager / Investment Management

## 8.1 Business role and responsibilities

The asset manager maximizes assigned asset performance over an investment horizon, connecting property execution to ownership economics and investment strategy. Responsibilities may include property business plans; revenue, NOI, occupancy, rent, concessions and expense monitoring; capital and maintenance review; actual-versus-underwriting comparison; repositioning/renovation decisions; valuation, refinancing, acquisition/disposition and hold/sell analysis; coordination with property/regional teams; and authorized ownership or investment committee reporting.

## 8.2 Cadence and desired experience

| Cadence | Role activity | Product support |
|---|---|---|
| Daily | Monitor high-exposure asset exceptions and trajectory changes | Asset watchlist sorted by impact and urgency |
| Weekly | Discuss business-plan actions with property/regional teams | Property deep-dive, root-cause notes and action status |
| Monthly | Review NOI, budget, forecast, capex and assumptions | Asset package with variance and forecast bridge |
| Quarterly | Update asset strategy, capital priorities and valuation sensitivities | Scenario analysis and investment committee pack |
| Annual | Refresh hold/sell, renovation, capital and operating assumptions | Multi-year asset plan with milestones and return sensitivities |

## 8.3 Problem / solution pairings

| Priority | Problem | Solution | Benefit |
|---|---|---|---|
| **Must** | Actual operations are not consistently compared with underwriting and the current business plan | Underwriting-to-actual bridge with version control | Identify performance gaps early |
| **Must** | NOI movement is visible but operating drivers are fragmented | Revenue/expense driver decomposition by property and period | Better asset-plan intervention |
| **Must** | Capex and maintenance decisions are detached from financial and occupancy implications | Asset condition/capex/work-order context linked to vacancy, service and NOI | Better prioritization |
| **Must** | Portfolio rankings lack asset context | Peer groups based on market, type, age, proximity and stabilization | Fairer comparison |
| **Should** | Rent/concession actions are not assessed on net revenue | Effective-rent and concession trade-off scenarios | Improve revenue quality |
| **Should** | Asset plans are not consistently tracked | Multi-year business plan with goals, owners, milestones and realized outcome | Stronger execution |
| **Should** | Investment decisions lack a common scenario model | NOI, cap-rate, capital, timing and financing sensitivities | Better investment discussions |
| **Should** | Capital improvements are not linked to post-completion performance | Before/after evaluation against approved business case | Learn what creates value |
| **Bonus** | Emerging risks appear only after performance deteriorates | Early-warning model using leasing pace, expenses, demand and market indicators | More proactive oversight |
| **Bonus** | Asset review preparation is manual | AI asset narrative linked to source metrics and actions | Less preparation time |

## 8.4 Key asset metrics

NOI and margin; same-store NOI growth; budget and underwriting variance; rent/bed; effective rent; occupancy and renewal; concessions; expense/bed; capex/bed; return on capex; stabilized versus lease-up status; valuation assumptions; cap-rate sensitivity; forecast NOI; business-plan completion; unresolved risks.

Valuation calculations must be labeled scenario analysis unless an approved valuation process and authorized assumptions are supplied. AI-generated values are not appraisals or investment recommendations.

---

# 9. Persona P05 — Regional Manager

## 9.1 Business role and responsibilities

The regional manager coordinates execution across assigned properties and translates corporate goals into localized plans. Responsibilities may include leasing, occupancy, financial and service target attainment; coaching property managers and leasing teams; identifying underperforming sites; reviewing staffing capacity, demand, pricing, concessions and renewals; monitoring readiness and operating standards; explaining results; and ensuring actions are implemented and sustained.

## 9.2 Cadence and desired experience

| Cadence | Role activity | Product support |
|---|---|---|
| Daily | Identify urgent property exceptions and staff blockers | Regional action board with severity and drill-down |
| Weekly | Compare leasing pace, leads, turns, renewals, maintenance and service | Weekly property comparison and review pack |
| Monthly | Review property financial outcomes, budgets and forecast changes | Regional P&L and operating variance review |
| Quarterly | Assess manager performance, recurring issues and resource allocation | Regional trends, benchmarks and improvement plan |
| Annual | Support property budgets, leasing plans and capacity planning | Bottom-up regional plan and target alignment |

## 9.3 Problem / solution pairings

| Priority | Problem | Solution | Benefit |
|---|---|---|---|
| **Must** | Time is spent collecting reports from individual properties | Regional dashboard with common definitions, refresh status and drill-down | Faster weekly review |
| **Must** | A weak property's problem is not visible until severe | Early warnings based on pace, conversion, renewals, expenses, turns and service | Earlier coaching/intervention |
| **Must** | Property comparisons are misleading when assets, markets or stages differ | Configurable peer cohorts and normalization | Fairer comparisons and better attention allocation |
| **Must** | Follow-up is scattered across email and meetings | Action ownership, due dates, notes, escalation and evidence | Better execution discipline |
| **Should** | Best practices are not readily identifiable | Peer benchmarking and intervention outcome tracking | Cross-property learning |
| **Should** | Resource constraints are not tied to demand | Staffing, leasing workload, maintenance volume and seasonal forecast | Better coverage |
| **Should** | Financial and operating data are reviewed separately | Regional P&L linked to leasing, turns, staffing, work orders and concessions | Better root-cause diagnosis |
| **Bonus** | Weekly review preparation is manual | AI-generated regional briefing with change drivers and open actions | More time for coaching |

---

# 10. Persona P06 — Property Manager / Community Leader

## 10.1 Business role and responsibilities

The property manager is responsible for the daily health of an individual community. It is a highly operational role at the intersection of prospects, leases, residents, inventory, physical condition, service delivery, staff and property economics.

Responsibilities may include maintaining occupancy and leasing performance; coordinating marketing, tours, applications, leases, renewals and move-ins; managing available beds, rooms, units and readiness; coordinating move-outs, inspections, turns and maintenance; monitoring collections and resident issues; managing operating expenses and vendors within authority; supporting service, safety and compliance; and providing accurate updates to regional/corporate teams.

## 10.2 Cadence and desired experience

| Cadence | Role activity | Product support |
|---|---|---|
| Daily | Check occupancy, arrivals/departures, available beds, leads, delinquency, work orders and urgent issues | Mobile property home with prioritized queues and status-at-a-glance |
| Daily | Coordinate leasing, service and make-ready work | Shared task/status view showing dependencies and owners |
| Weekly | Review pace, renewals, lead conversion, upcoming move-outs, turns and expenses | Weekly property performance pack and forward calendar |
| Monthly | Explain income, expenses, NOI, collections, service and budget variances | Property business review with transaction and operational drill-down |
| Academic-cycle | Manage preleasing, move-in, move-out and turn periods | Calendar-based workload and readiness control tower |
| Annual | Build operating plan, staffing and local leasing assumptions | Property budget and leasing-plan workspace |

## 10.3 Problem / solution pairings

| Priority | Problem | Solution | Benefit |
|---|---|---|---|
| **Must** | Daily information is spread across systems and manual lists | Property cockpit with source freshness and links to authorized source actions | Faster start-of-day prioritization |
| **Must** | Bed/unit status is unclear when lease, vacancy, maintenance and readiness differ | Inventory lifecycle: occupied, leased future, notice, vacant, make-ready, ready, held, offline | Fewer availability/move-in errors |
| **Must** | Upcoming move-outs and unready beds create potential revenue loss | Forward vacancy/turn calendar with risk dates, owners and days-to-ready | Reduce avoidable vacancy days |
| **Must** | Leasing and service teams work from conflicting priorities | Shared queue for leads, lease milestones, resident issues and turns | Better coordination |
| **Must** | Overspending is discovered after month-end | Current spend, commitments and budget run-rate view | Earlier cost control |
| **Must** | Delinquency is not connected to lease/occupancy context | Restricted receivables view with aging, trend and source-system path | Better prioritization without unnecessary data exposure |
| **Should** | Resident-service problems recur without links to property performance | Service categories, recurrence, SLA and feedback overlay | Better service and prevention |
| **Should** | Staff lack a single workload view | Calendar for tours, expirations, renewals, move-ins/outs, turns and inspections | Better staffing/planning |
| **Should** | Expense/vendor performance is difficult to compare | Local spend by account/vendor/category and service performance | Better purchasing decisions |
| **Bonus** | Property health summaries are manually prepared | AI-generated property brief grounded in approved metrics and actions | Less administration |
| **Bonus** | Field work needs rapid access to selected information | Secure mobile/offline access to approved task and reference data | Better on-site experience |

## 10.4 Property manager home workspace

Critical exceptions and open actions; current/projected occupancy and availability; leasing pace versus target; leads/tours/applications/pending lease actions; upcoming move-ins/outs and renewals; vacant/make-ready/ready inventory and vacancy risk; work-order backlog and safety issues; restricted delinquency indicators; month-to-date income and expense versus budget; team tasks and deadlines.

The phone experience should prioritize task lists, status changes, alerts and quick drill-down. Large trend charts and complex financial models should be available but should not dominate the mobile home screen.

---

# 11. Persona P07 — Leasing Operations Manager

## 11.1 Business role and responsibilities

The leasing operations manager owns leasing process performance: pipeline health, staffing, follow-up discipline, conversion, pricing/concessions, leasing calendar, renewal activity and coordination with marketing and property management.

## 11.2 Cadence and desired experience

| Cadence | Role activity | Product support |
|---|---|---|
| Daily | Review new leads, pending applications, follow-up aging and conversion blockers | Pipeline queue and SLA alerts |
| Weekly | Compare leasing pace with target, plan, prior year and market conditions | Scorecard by property, channel, floor plan and lease type |
| Monthly | Review campaigns, pricing, concessions, renewal and forecast assumptions | Leasing performance and yield workspace |
| Academic-cycle | Adjust tactics as demand and remaining inventory evolve | Milestone dashboard and scenario analysis |
| Annual | Set staffing, leasing strategy, rent/renewal and marketing assumptions | Integrated leasing plan |

## 11.3 Problem / solution pairings

| Priority | Problem | Solution | Benefit |
|---|---|---|---|
| **Must** | Leasing progress uses inconsistent denominators or timing | Standardized pace and preleasing metrics with snapshot date and bed/lease basis | Reliable comparison |
| **Must** | Funnel bottlenecks are not visible | Funnel from lead to tour, application, approval, lease and move-in | Identify conversion losses |
| **Must** | Follow-up delays reduce conversion | Lead aging and response SLA monitoring integrated with CRM where authorized | Better follow-up discipline |
| **Must** | Remaining inventory is not connected to pricing/availability decisions | Available inventory by bed type, floor plan, date, rent and term | Focus effort where needed |
| **Must** | Gross rent is mistaken for realized revenue | Effective rent, concessions and net rent analytics | Protect revenue quality |
| **Should** | Renewal activity is addressed too late | Expiration cohorts, offers, response and retention dashboard | Improve retention/planning |
| **Should** | Targets do not reflect current pace or market condition | Lease-up scenarios with assumptions and confidence range | Earlier action before target miss |
| **Should** | Team productivity lacks context | Workload and conversion analysis normalized for lead mix/property demand | Better coaching and resource allocation |
| **Bonus** | Leasing tactics are not evaluated systematically | Controlled experiments for follow-up cadence, incentives and offers | Learn what works |
| **Bonus** | Teams need quick multi-property explanations | AI leasing copilot over approved aggregate analytics | Faster analysis, not automated leasing decisions |

---

# 12. Persona P08 — Leasing / Business Data Analyst

## 12.1 Business role and responsibilities

This persona is particularly important to the initial product story because it is closest to the Excel-reporting workflow described by the user's daughter. The analyst turns raw data into useful operational and financial information for leasing, property, regional, finance and leadership users.

Responsibilities may include obtaining, reconciling and validating data; maintaining report logic and schedules; producing recurring performance reports; analyzing pace, conversion, renewals, occupancy, rent and concessions; explaining variances; creating forecasts and scenarios; responding to ad hoc questions; distributing data with appropriate access; and identifying data-quality problems.

## 12.2 Cadence and desired experience

| Cadence | Role activity | Product support |
|---|---|---|
| Daily | Validate refreshes, review exceptions and answer questions | Data-quality monitor, certified metric catalog and self-service drill-down |
| Weekly | Publish leasing/occupancy reports, compare properties and identify risk | Saved analyses, scheduled report packs and reusable commentary |
| Monthly | Produce financial-operational reporting and forecast updates | Governed month-end package and variance bridge |
| Quarterly | Evaluate trends, cohorts and performance drivers | Cohort analysis, peer comparisons and analytical workbench |
| Annual | Support budget assumptions and historical baselines | Academic-year trend explorer and exportable assumptions |

## 12.3 Problem / solution pairings

| Priority | Problem | Solution | Benefit |
|---|---|---|---|
| **Must** | Repeated Excel compilation and formatting consumes time | Reusable dashboards, templates, saved filters and scheduled exports | Reduce repetitive production |
| **Must** | Reports use different metric definitions or data cut-offs | Certified semantic layer, timestamps, versioned formulas and metadata | Improve trust and reduce reconciliation |
| **Must** | Simple ad hoc requests require analyst intervention | Self-service filters, drill-down and report builder | Free analyst time for higher-value work |
| **Must** | Manual comparisons of current, budget, forecast and prior year | Standard variance and trend functions | Faster, consistent analysis |
| **Must** | Data errors are found by report consumers | Data-quality rules, anomaly flags and issue routing | Find problems closer to source |
| **Should** | One-off analysis cannot be reused | Saved workspaces, documented assumptions and shareable view definitions | Reduce duplicated work |
| **Should** | Forecasts are difficult to back-test | Forecast versioning, actual comparison and error metrics | Improve forecast quality |
| **Should** | Reports lack explanatory narrative | Human-editable templates and AI draft commentary linked to metrics | Better communication |
| **Bonus** | Vague questions require manual translation into report logic | Natural-language query-to-approved-analysis workflow | Faster exploration with analyst verification |
| **Bonus** | Useful analysis is not discoverable by other teams | Curated analytics catalog with owner, audience and refresh | Spread analytical capability |

## 12.4 The analyst's future role

The desired outcome is not to eliminate the analyst. It is to shift effort from repetitive report production toward business analysis, forecasting, data quality, metric governance and decision support. The analyst remains central to metric design, validation, identification of hidden drivers and limitations, forecast construction, hypothesis testing, explanation and prevention of misinterpretation.

---

# 13. Persona P09 — Marketing / Demand-Generation Analyst

## 13.1 Business role and responsibilities

The marketing persona is accountable for generating qualified demand and maximizing return on marketing expenditure. Student housing demand is local and seasonal; channel performance changes by property, campus, product type and point in the leasing cycle.

Responsibilities may include managing paid search, social, listing services, web, events, referral and campus channels; monitoring lead volume, cost, quality, conversion and speed-to-contact; comparing campaigns across properties and markets; aligning marketing spend with remaining inventory and leasing targets; evaluating brand, reputation, competition and positioning; and recommending channel/budget changes.

## 13.2 Cadence and desired experience

| Cadence | Role activity | Product support |
|---|---|---|
| Daily | Monitor spend, lead volume, lead quality and response | Campaign pulse and channel exceptions |
| Weekly | Review lead-to-lease conversion, cost per qualified lead and property yield | Channel/campaign scorecard tied to lease outcomes |
| Monthly | Reallocate budget and evaluate campaign effectiveness | Marketing ROI, cost per lease and cohort comparisons |
| Quarterly | Refresh channel mix and market positioning | Market demand and competitor context |
| Annual | Build marketing budget and leasing-season strategy | Demand forecast aligned to inventory and leasing plan |

## 13.3 Problem / solution pairings

| Priority | Problem | Solution | Benefit |
|---|---|---|---|
| **Must** | Reporting focuses on clicks/leads without lease outcomes | Attribute leads, tours, applications and leases to campaign/channel where data permit | Understand economic contribution |
| **Must** | Spend is not compared with remaining inventory and urgency | Inventory-aware marketing view showing need by property/bed type and time to target | Direct spend to higher-value needs |
| **Must** | Lead quality differs by source but is not measured consistently | Conversion and lease yield by channel, market and property | Improve budget allocation |
| **Should** | Causes of low conversion are hard to isolate | Join source, response timing, tour/application milestones and leasing outcome | Find channel/process bottlenecks |
| **Should** | Competitor changes and new supply are not integrated into campaigns | Local market intelligence, competitor rent/offers and supply pipeline | Better positioning |
| **Should** | Campaign outcomes are not compared across seasons | Academic-year campaign cohorts and seasonality benchmarks | Better planning |
| **Bonus** | Campaign messages are not tested systematically | Controlled A/B test management and outcome attribution | Improve campaign effectiveness |
| **Bonus** | Turning market signals into briefs is time-consuming | AI-drafted insights and campaign hypotheses from approved data | Faster planning with human approval |

---

# 14. Persona P10 — University Partnership / P3 Manager

## 14.1 Business role and responsibilities

University partnership management is strategically relevant for a company that publicly promotes university partnerships and P3 development. Campus Apartments' public site describes partnership projects and publishes project attributes such as campus location, beds/units, completion date, financing and development cost. [C2]

This persona may maintain university relationships and governance routines; track contractual deliverables and reporting obligations; coordinate information across operator, owner, lender and university; monitor outcomes against the partnership business case; manage service-level, availability, occupancy, maintenance and student-experience commitments where agreements include them; prepare operating, financial and capital reports; and coordinate renewals, amendments or new opportunities.

## 14.2 Cadence and desired experience

| Cadence | Role activity | Product support |
|---|---|---|
| Daily | Resolve partner-impacting issues and information requests | Partner issue/commitment tracker with access-controlled details |
| Weekly | Coordinate actions with property, development, finance and university counterparts | Internal action view and milestone status |
| Monthly | Prepare operational and financial reporting | Partner-specific performance pack mapped to agreement requirements |
| Quarterly | Review relationship health, commitments, projects and stakeholder satisfaction | Partnership scorecard and governance pack |
| Annual | Review obligations, budgets, capital requirements and opportunities | Contract calendar, annual report and multi-year outlook |

## 14.3 Problem / solution pairings

| Priority | Problem | Solution | Benefit |
|---|---|---|---|
| **Must** | Partner reporting varies by agreement and is hard to consolidate | Partner profile with calendar, required metrics and approved templates | Consistent, timely reporting |
| **Must** | Contractual obligations are tracked separately from operating outcomes | Commitment register linked to property, project, service measure, owner and evidence | Better obligation visibility |
| **Must** | Partnership performance is not explained consistently | Partner scorecard with agreed measures, period definitions and commentary | Transparency and trust |
| **Should** | Partner priorities may differ from ownership/operator goals | Multi-stakeholder scenarios with explicit assumptions and decision rights | Better alignment |
| **Should** | Project financial/operating performance is isolated from relationship management | Project/asset performance linked to partnership outcomes | Lifecycle visibility |
| **Should** | Campus context is hard to assemble | Campus profile with enrollment, housing supply and public data | Better planning discussions |
| **Bonus** | Repeated partner questions require manual report creation | Controlled partner reporting workspace, subject to legal/security approval | Less reporting friction |
| **Bonus** | Relationship risks are hard to see early | Partnership health indicators and unresolved commitment trends | Earlier engagement |

## 14.4 Critical design consideration

A university partner is not automatically entitled to every property, investor or resident metric. Partner views must follow explicit contract terms, data rights and approvals. The model must separate property manager, owner, fund, lender and university access scopes.

---

---

# 15. Persona P11 — Facilities / Maintenance Leader

## 15.1 Business role and responsibilities

Facilities leadership protects physical asset condition, resident safety, service quality and operational readiness of units/beds. Maintenance performance can directly affect move-in readiness, vacancy duration, resident satisfaction and long-term capital requirements.

Responsibilities may include work-order operations, preventive maintenance, inspections, contractor management, unit turns, safety systems, asset-condition planning, service-level performance and maintenance budgeting.

## 15.2 Cadence and desired experience

| Cadence | Role activity | Product support |
|---|---|---|
| Daily | Triage urgent work orders, safety concerns, failed inspections and turn blockers | Severity-based maintenance command queue |
| Weekly | Review backlog age, response/resolution, parts/vendor constraints and upcoming turns | Workload, SLA and make-ready report |
| Monthly | Review spend, recurring failures, vendor performance and preventive maintenance completion | Maintenance cost and asset-condition scorecard |
| Quarterly | Prioritize lifecycle replacements and service-contract improvements | Condition/risk/capex analysis |
| Annual | Build maintenance, replacement and capital plan | Multi-year lifecycle and budget model |

## 15.3 Problem / solution pairings

| Priority | Problem | Solution | Benefit |
|---|---|---|---|
| **Must** | Backlog is difficult to prioritize by business impact | Work-order queue with safety, service, move-in, vacancy and financial impact | Focus labor on highest-impact work |
| **Must** | Make-ready status is disconnected from expected lease/move-in dates | Turn board linking inspection, repair, cleaning, furnishing and readiness milestones | Reduce delayed occupancy |
| **Must** | Repeat issues are hard to identify by asset/system/vendor | Recurrence analytics by component, location, issue and resolution | Prevent repeat failures |
| **Must** | Maintenance cost is not comparable to property/bed or condition | Spend, labor, work-order and cost-per-bed analysis with cohorts | Better cost control |
| **Should** | Preventive work competes with urgent reactive work | Preventive maintenance calendar and compliance dashboard | Reduce avoidable breakdowns |
| **Should** | Vendor service quality is not joined to cost | Vendor response, quality, completion and spend scorecard | Better vendor management |
| **Should** | Capex decisions lack lifecycle evidence | Asset condition, maintenance history and replacement-cost signals | Better capital prioritization |
| **Bonus** | Work-order descriptions are difficult to classify | AI-assisted issue categorization and summaries, with human review | Better consistency and reporting |

---

# 16. Persona P12 — Procurement / Vendor Management

## 16.1 Business role and responsibilities

This role governs how the company buys goods and services, controls vendor relationships and manages contractual value. It may include corporate procurement, property-level buying, facilities contracts and AP coordination.

Responsibilities may include vendor onboarding, purchasing policy, competitive bids, purchase approvals, contract renewals, spend analysis, vendor performance, insurance/compliance documentation and savings initiatives.

## 16.2 Cadence and desired experience

| Cadence | Role activity | Product support |
|---|---|---|
| Daily | Review approval queues, urgent needs, contract expiries and vendor exceptions | Procurement work queue and alerts |
| Weekly | Review spend commitments, unusual purchasing and vendor performance | Spend and commitment analysis |
| Monthly | Compare spend against budgets, contracts and supplier performance | Vendor/category/property scorecards |
| Quarterly | Review sourcing opportunities and concentration risks | Consolidated spend and sourcing analysis |
| Annual | Renew contracts, negotiate terms and set category budgets | Contract calendar, supplier review and savings tracking |

## 16.3 Problem / solution pairings

| Priority | Problem | Solution | Benefit |
|---|---|---|---|
| **Must** | Spend is fragmented across properties, vendors and categories | Common vendor/category dimensions and consolidated spend analytics | Better purchasing visibility |
| **Must** | Budget overruns are seen after commitments are made | Actual plus committed spend against approved budget | Earlier control |
| **Must** | Contract dates, terms and performance are not visible together | Contract register with renewal alert, owner, obligations and vendor scorecard | Fewer missed renewals and unmanaged risks |
| **Should** | Similar goods/services are purchased at inconsistent rates | Price and supplier comparison by category, property and market | Identify sourcing opportunities |
| **Should** | Vendor reliability is evaluated informally | SLA, response, quality, cost and issue recurrence metrics | More objective reviews |
| **Should** | Property purchases may bypass policy | Exception reporting for spend thresholds, duplicate vendors and policy deviations | Stronger governance |
| **Bonus** | Savings opportunities require manual analysis | Statistical detection and AI-generated sourcing brief | Faster opportunity discovery |

---

# 17. Persona P13 — Development / Capital Projects Leader

## 17.1 Business role and responsibilities

Development manages a pipeline from opportunity and feasibility through design, financing, construction, delivery, lease-up and stabilization. The platform should treat development as a lifecycle that eventually becomes an operating asset, not an isolated project dashboard.

Responsibilities may include feasibility, underwriting, schedules, design/program scope, capital budgets, financing milestones, approvals, procurement, construction progress, change orders, contingency, delivery, occupancy ramp-up and post-completion performance.

## 17.2 Cadence and desired experience

| Cadence | Role activity | Product support |
|---|---|---|
| Daily | Monitor critical schedule, safety, cost and decision blockers | Project risk and milestone board |
| Weekly | Review contractor progress, procurement, change orders and delivery readiness | Schedule/cost/commitment dashboard |
| Monthly | Update cost-to-complete, contingency and delivery/lease-up forecast | Capital project financial pack |
| Quarterly | Review pipeline, approvals, financing and strategic fit | Development pipeline and stage-gate reporting |
| Annual | Set development/capex strategy and underwriting assumptions | Portfolio capital plan and scenario comparison |

## 17.3 Problem / solution pairings

| Priority | Problem | Solution | Benefit |
|---|---|---|---|
| **Must** | Approved budget and current cost-to-complete are not visible together | Budget, committed, actual, forecast-at-completion and contingency dashboard | Earlier overrun warning |
| **Must** | Schedule slippage is not translated into financial impact | Milestone variance linked to financing, delivery and lease-up assumptions | Better escalation and mitigation |
| **Must** | Changes and approvals are separate from forecast | Change-order register, approval status and forecast impact | Better cost governance |
| **Should** | Underwriting is not compared with stabilized outcome | Underwriting-to-actual lifecycle bridge | Improve future underwriting |
| **Should** | Lease-up assumptions are not connected to current market performance | Pre-opening marketing, leasing and stabilization forecast | Better operations handoff |
| **Should** | Capital allocation is difficult to compare across projects | Stage-gate ranking and scenario analysis | Better capital prioritization |
| **Bonus** | Risk signals are scattered across schedule, cost and procurement | Early-warning model and generated project brief | Earlier intervention |

---

# 18. Persona P14 — Investor / Ownership Reporting

## 18.1 Business role and responsibilities

This persona prepares and distributes information to authorized funds, ownership entities, joint-venture partners, lenders or other external stakeholders. It is highly access-sensitive and may overlap with finance, asset management or investor relations.

Responsibilities may include periodic reporting, financial package preparation, distribution of approved performance information, capital-call/distribution support, variance commentary, covenant/lender packages, ownership-level analysis and inquiry response.

## 18.2 Cadence and desired experience

| Cadence | Role activity | Product support |
|---|---|---|
| Monthly / quarterly | Assemble property, ownership and financial information | Approved entity-level package and reconciliation checks |
| Quarterly | Explain results and forecast changes | Versioned commentary and supporting evidence |
| Annual | Prepare annual statements or partner-review materials | Controlled annual reporting and audit trail |
| Ad hoc | Respond to authorized stakeholder questions | Searchable archive and permission-aware retrieval |

## 18.3 Problem / solution pairings

| Priority | Problem | Solution | Benefit |
|---|---|---|---|
| **Must** | Reporting requires manual assembly from multiple sources | Approved entity/portfolio templates with lineage and sign-off | More reliable reporting cycle |
| **Must** | Stakeholders have different information rights | Entity/fund/JV/partner scopes and publication approval | Reduce disclosure risk |
| **Must** | Published results may change after source updates | Immutable report snapshots, version history and restatement workflow | Preserve reporting integrity |
| **Should** | Stakeholders ask repeated questions answered in previous packages | Authorized archive, structured Q&A and indexed source material | Faster response |
| **Should** | Narratives vary by preparer | Standard commentary framework linked to certified metrics | Greater consistency |
| **Bonus** | Stakeholders need secure self-service access | External stakeholder portal with strict approval, retention and audit | Less manual distribution if appropriate |

---

# 19. Persona P15 — CIO / Data / Platform Administrator

## 19.1 Business role and responsibilities

This persona ensures that the platform is secure, available, maintainable and trusted. It may include enterprise architecture, data engineering, analytics engineering, application administration, identity/access management, security operations and vendor integration responsibilities.

## 19.2 Cadence and desired experience

| Cadence | Role activity | Product support |
|---|---|---|
| Daily | Monitor pipelines, API availability, access failures and security signals | Operations dashboard and incident queue |
| Weekly | Review data quality, pipeline failures, access changes and technical debt | Data observability and release health |
| Monthly | Review usage, performance, cost and controls | Service review and adoption metrics |
| Quarterly | Review architecture, vendor integration, access certification and AI governance | Architecture/security review evidence |
| Annual | Plan capacity, resilience, security roadmap and lifecycle | Technology roadmap and lifecycle plan |

## 19.3 Problem / solution pairings

| Priority | Problem | Solution | Benefit |
|---|---|---|---|
| **Must** | Users cannot distinguish stale from current data | Pipeline status, source timestamps, completeness and freshness SLAs | Fewer decisions on stale data |
| **Must** | Access policy becomes difficult as roles/scopes grow | Central identity, role, attribute and row-level authorization | Scalable access control |
| **Must** | Metric definitions drift across applications | Versioned semantic catalog and certified ownership | Consistent analytics |
| **Must** | Users discover failures before monitoring does | End-to-end observability, reconciliation, alerts and incident workflow | Higher reliability |
| **Should** | Integrations require bespoke application changes | Adapter-based ingestion, canonical model and contracts | Faster integration delivery |
| **Should** | Changes risk breaking reports and integrations | Automated contract, data, regression and security tests | Safer releases |
| **Should** | Access is not periodically reviewed | Role certification, dormant-account review and access audit | Reduced privilege risk |
| **Bonus** | Platform cost/usage is hard to optimize | Cost telemetry for compute, storage, reports and AI | Better total cost of ownership |

---

# 20. Persona P16 — Legal / Risk / Compliance

## 20.1 Business role and responsibilities

This restricted persona supports enterprise risk, contract obligations, regulatory compliance, resident/employee privacy, insurance, safety, fair housing, records and disputes. Exact scope depends on applicable law, agreements and company policy and must be validated by counsel.

## 20.2 Problem / solution pairings

| Priority | Problem | Solution | Benefit |
|---|---|---|---|
| **Must** | Risk and obligations are scattered across contracts and processes | Restricted obligation/risk register with owner, due date, evidence and escalation | Improved visibility |
| **Must** | Access to personal data can exceed business need | Data classification, least privilege, purpose controls and audit | Reduced privacy exposure |
| **Must** | Compliance deadlines may be missed | Configurable obligation calendar and escalation | Better control execution |
| **Should** | Claims, incidents and repeat issues are difficult to trend | Restricted incident analytics with appropriate de-identification | Better risk management |
| **Should** | Contract terms are not translated into operational obligations | Contract metadata and structured obligation mapping | More practical compliance oversight |
| **Bonus** | Contract/document volumes are difficult to review | AI-assisted extraction and obligation suggestions with citations and legal review | Faster support, never automated legal conclusions |

---

---

## 5. Persona-to-workflow traceability summary

| Persona | Daily job improvement | Weekly job improvement | Monthly / quarterly improvement | Principal business outcome |
|---|---|---|---|---|
| P01 Executive leadership | Surface material deviations and decision requests | Review portfolio risks, owners and trend changes | Reconcile results, forecasts and strategic options | Faster decisions and allocation of attention/capital |
| P02 COO / operations | Triage critical site/service issues | Compare property execution and remove blockers | Standardize operations, cost and staffing | More consistent operating performance |
| P03 CFO / Controller / FP&A | Monitor data/financial exceptions | Review collections, spend and forecast movement | Close, explain, reforecast and plan | Financial control, forecast quality and margin |
| P04 Asset manager / investment | Watch asset trajectory and plan milestones | Follow NOI drivers and asset actions | Review plan, capex, valuation inputs and outcomes | Better asset-plan execution and capital productivity |
| P05 Regional manager | Prioritize weak properties | Coach property managers and compare peers | Explain regional financial/operating outcome | Earlier intervention and repeatable practices |
| P06 Property manager | Run property operations and urgent exceptions | Plan leasing, renewals, turns and staff/vendor work | Explain property performance and budget | Higher occupancy/readiness/service with cost discipline |
| P07 Leasing operations manager | Clear lead/lease bottlenecks | Adjust tactics, follow-up and coaching | Reforecast demand, pricing and renewals | Conversion, rent realization and retention |
| P08 Leasing/business analyst | Validate data and answer ad hoc questions | Publish trusted analysis and reusable views | Variance, forecast, planning and insight | Time returned and analytical quality |
| P09 Marketing analyst | Monitor lead volume/channel changes | Compare campaign quality and funnel outcomes | Reallocate budget and plan campaigns | Qualified demand at lower acquisition cost |
| P10 University partnership/P3 | Track urgent partner commitments | Review issues and project progress | Report partner outcomes and contract obligations | Partner confidence and obligation completion |
| P11 Facilities/maintenance | Triage safety, urgent work and readiness | Manage backlog, turns and vendor SLA | Review cost, condition and lifecycle need | Service quality and lower avoidable vacancy |
| P12 Procurement/vendor management | Clear urgent contract/approval blockers | Monitor vendor commitments and performance | Category spend, renewals and sourcing | Spend control and vendor value |
| P13 Development/capital projects | Detect schedule/cost risk | Resolve milestones, change orders and blockers | Cost-to-complete, capex forecast and delivery | On-time/on-budget delivery and stabilization |
| P14 Investor/ownership reporting | Track requests and package issues | Reconcile input readiness | Publish approved period reports | Accurate, timely and controlled disclosure |
| P15 CIO/data/platform administration | Monitor feeds, incidents, access and platform health | Resolve quality and integration issues | Adoption, security, availability and roadmap | Reliable, secure and supportable platform |
| P16 Legal/risk/compliance | Monitor critical obligations/incidents | Follow remediation and deadlines | Review contract/control evidence | Lower compliance risk and demonstrable control |

### 5.1 Persona design acceptance

- A user can hold multiple assigned persona roles without receiving unintended data-scope expansion.
- Each persona has a documented home workspace, core KPI set, permitted drill-down and action authority.
- A role can be renamed, merged, split or removed without changing business metric definitions.
- Temporary delegation has expiry and audit history.
- Persona access is tested by role and organizational scope, not merely by screen visibility.


# Part III — Enterprise functional capability catalogue

The following catalogue preserves the domain-level functional scope from the full product vision. The table following it converts the catalogue into a traceable implementation register. The detailed cards further expand the most cross-cutting/high-risk capabilities. Requirement IDs are stable references; changes should be versioned, not silently renumbered.

# 22. Full Functional Capability Catalogue

This section defines the long-term modules. Requirements are grouped by business capability, not persona, because each module serves several roles.

Priority definitions:
- **Must:** required for a dependable enterprise operating platform or a high-value role workflow.
- **Should:** strong value that materially improves effectiveness, depth or scale after the core foundation exists.
- **Bonus:** differentiated, advanced or optional; valuable but dependent on data maturity, adoption or additional integration.

These priorities are not a committed release schedule. A Must requirement may still arrive in a later phase if it depends on source-system integration or governance.

## 22.1 Enterprise workspace and navigation

| ID | Priority | Requirement |
|---|---|---|
| ENT-001 | Must | Provide a role-aware home workspace assembled from active roles and authorized data scopes. |
| ENT-002 | Must | Provide global context for portfolio, region, property, ownership entity, academic year, date range and comparison basis. |
| ENT-003 | Must | Preserve context when navigating from summary metrics to detail and back. |
| ENT-004 | Must | Support saved personal and shared views with owners and visibility scope. |
| ENT-005 | Must | Display data freshness, source and metric definition for material metrics. |
| ENT-006 | Must | Support responsive desktop, tablet and phone layouts with task-appropriate hierarchy. |
| ENT-007 | Should | Offer configurable widgets and role-based dashboard composition. |
| ENT-008 | Should | Provide cross-domain search over accessible properties, reports, metrics, actions and projects. |
| ENT-009 | Should | Support user annotations and commentary attached to a period or metric. |
| ENT-010 | Bonus | Offer personalized daily/weekly briefing based on role, scope, open actions and material change. |

## 22.2 Portfolio, property and ownership structure

| ID | Priority | Requirement |
|---|---|---|
| POR-001 | Must | Maintain canonical property identifiers and effective-dated attributes. |
| POR-002 | Must | Model property, phase, building, unit, room, bed and rentable inventory relationships. |
| POR-003 | Must | Separate property operation, legal ownership entity, fund/JV, manager and university partner. |
| POR-004 | Must | Support portfolio and region hierarchies with effective dates. |
| POR-005 | Must | Support asset class, property type, stabilization status, ownership/management status and campus proximity. |
| POR-006 | Must | Support on-campus, off-campus, mixed-use and scattered-site configurations where applicable. |
| POR-007 | Should | Maintain property business plan, underwriting baseline and approved annual targets. |
| POR-008 | Should | Maintain lifecycle state: acquisition, development, lease-up, stabilized, repositioning, disposition or other configured state. |
| POR-009 | Should | Provide a property profile with contacts, documents, market, campus, services and project relationships. |
| POR-010 | Bonus | Provide geographic portfolio map with market, campus, competition and performance overlays. |

## 22.3 Leasing and demand intelligence

| ID | Priority | Requirement |
|---|---|---|
| LEA-001 | Must | Report leads, inquiries, tours, applications, approvals, executed leases, cancellations and move-ins where sourced. |
| LEA-002 | Must | Define and display funnel conversion rates with stage, cohort and date basis. |
| LEA-003 | Must | Analyze leasing pace against target, budget, prior year and prior academic cycle. |
| LEA-004 | Must | Support bed-based, unit-based and lease-based denominators, clearly labeled. |
| LEA-005 | Must | Analyze leasing by property, floor plan, bed type, lease term, source, channel and cohort. |
| LEA-006 | Must | Show available inventory and remaining lease-up need by relevant move-in/lease term. |
| LEA-007 | Must | Show executed rent, asking rent, effective rent and concessions separately. |
| LEA-008 | Must | Show lead aging, follow-up response and funnel-stage aging where CRM data permit. |
| LEA-009 | Must | Identify cancellation, denial, approval and fall-through trends using agreed definitions. |
| LEA-010 | Should | Support lease velocity and demand forecast with uncertainty bands. |
| LEA-011 | Should | Compare pricing and concession scenarios against expected net rent and occupancy. |
| LEA-012 | Should | Support team productivity analysis with context for lead mix and property demand. |
| LEA-013 | Should | Detect unusual changes in conversion, cancellation or response time. |
| LEA-014 | Bonus | Support controlled offer, pricing, channel or follow-up experiments with outcome measurement. |
| LEA-015 | Bonus | Provide AI leasing brief with source metrics and caveats. |

## 22.4 Inventory, occupancy and availability

| ID | Priority | Requirement |
|---|---|---|
| OCC-001 | Must | Distinguish physical occupancy, leased occupancy, preleasing, economic occupancy and available inventory. |
| OCC-002 | Must | Report bed, room, unit and property counts with explicit denominator and effective date. |
| OCC-003 | Must | Show occupancy by current date and future move-in/lease periods. |
| OCC-004 | Must | Track inventory states: vacant, leased future, notice, make-ready, ready, held and offline. |
| OCC-005 | Must | Forecast future vacancy and availability using lease dates, notice and status rules. |
| OCC-006 | Must | Identify inventory not rentable for physical, legal, operational or planned reasons where data permit. |
| OCC-007 | Should | Compare occupancy trajectory against target, seasonality and peer cohort. |
| OCC-008 | Should | Quantify vacancy days and estimated revenue exposure using approved rent assumptions. |
| OCC-009 | Should | Forecast occupancy at key academic-cycle milestones. |
| OCC-010 | Bonus | Run what-if scenarios for availability, lease-up, rent and unit downtime. |

## 22.5 Renewal, retention and resident economics

| ID | Priority | Requirement |
|---|---|---|
| REN-001 | Must | Track expiration cohorts, renewal offers, responses, signed renewals, declines and move-outs. |
| REN-002 | Must | Define renewal rate with explicit eligible denominator and measurement window. |
| REN-003 | Must | Compare renewals by property, floor plan, rent change, cohort and permitted attributes. |
| REN-004 | Must | Show renewal pipeline and overdue offer/response milestones. |
| REN-005 | Should | Compare retention economics with replacement acquisition, turn cost and vacancy risk. |
| REN-006 | Should | Model renewal offer/rent-change scenarios with explicit assumptions. |
| REN-007 | Should | Detect unusual churn or renewal decline by cohort. |
| REN-008 | Bonus | Provide explainable propensity indicators from permitted data; require human review and prohibit unlawful discriminatory use. |

## 22.6 Revenue, receivables and collections

| ID | Priority | Requirement |
|---|---|---|
| REV-001 | Must | Separate gross potential rent, contracted rent, concessions, net/effective rent and recognized revenue. |
| REV-002 | Must | Track receivables, collections, delinquency and aging at authorized aggregate/detail levels. |
| REV-003 | Must | Compare collection performance with budget, prior period and trend. |
| REV-004 | Must | Link revenue variance to occupancy, rate, concessions, bad debt and timing where available. |
| REV-005 | Should | Forecast cash collections using approved history and source status. |
| REV-006 | Should | Identify unusual write-offs, credits, discounts or revenue adjustments for review. |
| REV-007 | Should | Track other property income and ancillary revenue where relevant. |
| REV-008 | Bonus | Rank potential revenue leakage anomalies for source transaction review. |

## 22.7 Financial performance, close and planning

| ID | Priority | Requirement |
|---|---|---|
| FIN-001 | Must | Support actual, budget, forecast, prior-year and underwriting comparison bases. |
| FIN-002 | Must | Maintain approved account-to-management-report mappings. |
| FIN-003 | Must | Report property, region, entity and consolidated P&L at authorized levels. |
| FIN-004 | Must | Provide revenue, expense, NOI and margin bridges with drill-down. |
| FIN-005 | Must | Distinguish posted actuals, accruals, commitments, estimates and forecast amounts. |
| FIN-006 | Must | Support monthly close workflow status, reconciliation exceptions and report sign-off. |
| FIN-007 | Must | Retain versioned budgets and forecasts with owner, timestamp and assumptions. |
| FIN-008 | Must | Support controlled financial exports with period, filters, version and source metadata. |
| FIN-009 | Should | Support rolling forecasts by revenue and cost driver. |
| FIN-010 | Should | Support scenario comparison across rent, occupancy, concessions, payroll, utilities, taxes, insurance, repairs and capex. |
| FIN-011 | Should | Forecast financial outcomes based on approved operational assumptions. |
| FIN-012 | Should | Provide cash flow, working capital and commitment visibility where source data permit. |
| FIN-013 | Should | Track forecast accuracy and variance by property, account and horizon. |
| FIN-014 | Bonus | AI-assisted commentary drafting and variance triage, with finance validation. |

## 22.8 Expense, cost and procurement analytics

| ID | Priority | Requirement |
|---|---|---|
| EXP-001 | Must | Report spend by property, account, category, vendor, period and budget. |
| EXP-002 | Must | Distinguish actual spend, open commitments, approved purchase orders and forecast. |
| EXP-003 | Must | Identify material and unusual variances using policy thresholds. |
| EXP-004 | Must | Provide unit/bed/occupied-bed denominators for relevant expenses. |
| EXP-005 | Should | Benchmark cost by property cohort and normalized characteristics. |
| EXP-006 | Should | Monitor vendor concentration, contract expiries and service performance. |
| EXP-007 | Should | Identify duplicate, split or off-contract spend patterns for review. |
| EXP-008 | Should | Analyze utilities by consumption, occupancy, weather and property characteristics. |
| EXP-009 | Should | Track cost-savings initiatives and realized results. |
| EXP-010 | Bonus | AI-assisted invoice/description categorization and spend anomaly explanation with review controls. |

## 22.9 Maintenance, turns and asset condition

| ID | Priority | Requirement |
|---|---|---|
| MNT-001 | Must | Report work orders by age, category, priority, property and status. |
| MNT-002 | Must | Measure response and resolution times against configured SLAs. |
| MNT-003 | Must | Track preventive maintenance completion and overdue work. |
| MNT-004 | Must | Link make-ready milestones to expected availability and move-in dates. |
| MNT-005 | Must | Identify safety-critical or resident-impacting work separately. |
| MNT-006 | Should | Track repeat failures by asset, system, room type and vendor. |
| MNT-007 | Should | Analyze maintenance cost, labor, materials and vendor spend per bed/property. |
| MNT-008 | Should | Maintain asset condition and lifecycle replacement indicators. |
| MNT-009 | Should | Link maintenance/turn outcomes to vacancy days and service metrics. |
| MNT-010 | Bonus | Predict likely repair demand or turn bottlenecks from permitted historical data. |

## 22.10 Marketing and market intelligence

| ID | Priority | Requirement |
|---|---|---|
| MKT-001 | Must | Capture or ingest spend, leads and source/channel attribution where available. |
| MKT-002 | Must | Calculate cost per lead, qualified lead, tour, application and lease with explicit definitions. |
| MKT-003 | Must | Link campaign outcomes to property inventory and leasing targets. |
| MKT-004 | Should | Compare campaign/cohort performance across academic cycles. |
| MKT-005 | Should | Maintain local competitor inventory, pricing and concession observations from permitted sources. |
| MKT-006 | Should | Integrate university enrollment, housing and local supply indicators where available and licensed. |
| MKT-007 | Should | Track reputation/review themes only from approved sources with privacy controls. |
| MKT-008 | Bonus | Build market demand scenarios from external indicators and company leasing history. |

## 22.11 Asset, investment and ownership analysis

| ID | Priority | Requirement |
|---|---|---|
| AST-001 | Must | Maintain property business plan, approved target and investment baseline. |
| AST-002 | Must | Compare actual and forecast performance with approved plan and underwriting. |
| AST-003 | Must | Provide NOI driver bridge and multi-period trend. |
| AST-004 | Should | Maintain approved asset strategies, initiatives, milestones and expected outcomes. |
| AST-005 | Should | Support capex evaluation, payback/return scenarios and post-investment review. |
| AST-006 | Should | Support valuation sensitivity using authorized assumptions and explicit limitations. |
| AST-007 | Should | Support hold/sell/refinance scenario data preparation where permitted. |
| AST-008 | Bonus | Portfolio optimization and asset-priority ranking under user-configured constraints. |

## 22.12 Development and capital project controls

| ID | Priority | Requirement |
|---|---|---|
| DEV-001 | Must | Maintain project pipeline, stage, milestone, scope, owner and status. |
| DEV-002 | Must | Track approved budget, actual cost, commitments, change orders, contingency and forecast-at-completion. |
| DEV-003 | Must | Report schedule variance, critical milestones and delivery risk. |
| DEV-004 | Must | Link expected delivery to marketing, preleasing, occupancy and stabilization assumptions. |
| DEV-005 | Should | Compare project underwriting with actual results and updated forecast. |
| DEV-006 | Should | Support stage-gate approvals and evidence links. |
| DEV-007 | Should | Compare cost, schedule and operating outcomes across completed projects. |
| DEV-008 | Bonus | Forecast schedule/cost risk from approved historical project data. |

## 22.13 University partnership and P3 management

| ID | Priority | Requirement |
|---|---|---|
| P3-001 | Must | Model university partner, agreement, project, property, ownership, operator and reporting relationship separately. |
| P3-002 | Must | Maintain reporting obligations, due dates, responsible owners and approval status. |
| P3-003 | Must | Map agreed partner KPIs to certified measures and data sources. |
| P3-004 | Must | Maintain obligation/milestone/action evidence and historical status. |
| P3-005 | Should | Provide partner-specific reporting packs and archive. |
| P3-006 | Should | Track partner service issues, commitments and satisfaction themes. |
| P3-007 | Should | Link partnership performance to project and asset financial outcomes. |
| P3-008 | Bonus | Provide secure partner workspace after legal, commercial and security review. |

## 22.14 Reporting, subscriptions and collaboration

| ID | Priority | Requirement |
|---|---|---|
| REP-001 | Must | Support standard report templates for each core persona. |
| REP-002 | Must | Support filters, saved views, period comparison and secure exports. |
| REP-003 | Must | Include metric definition, source timestamp, filter context and version in reports. |
| REP-004 | Must | Support scheduled report delivery to approved internal recipients. |
| REP-005 | Must | Audit report creation, export, distribution and approval where applicable. |
| REP-006 | Should | Support report commentary and annotation with author/time. |
| REP-007 | Should | Support recurring meeting packs and agenda-linked performance views. |
| REP-008 | Should | Support approved action follow-up from report findings. |
| REP-009 | Bonus | Enable secure partner/owner report portal under strict authorization. |

## 22.15 Exception, action and initiative management

| ID | Priority | Requirement |
|---|---|---|
| ACT-001 | Must | Create exceptions from configured business rules and thresholds. |
| ACT-002 | Must | Assign exception owner, severity, due date, scope and status. |
| ACT-003 | Must | Link exception to source metrics, property, period and business domain. |
| ACT-004 | Must | Support comments, evidence, escalation, resolution reason and close date. |
| ACT-005 | Must | Suppress duplicate/noisy alerts and allow controlled acknowledgement. |
| ACT-006 | Should | Link actions to initiatives, business-plan goals and expected financial outcome. |
| ACT-007 | Should | Measure time-to-acknowledge, time-to-resolve, recurrence and realized outcome. |
| ACT-008 | Bonus | Suggest likely action owner or playbook based on previously resolved cases. |

---



## 8.1 Additional enterprise and cross-cutting requirements

The additional requirements below extend the original business-domain catalogue into identity, data governance, integration, controlled AI, university partnerships, investor disclosure, legal/risk and platform operations. They are included because these controls are necessary to turn an attractive analytics product into an enterprise-capable platform.

### IAM — Cross-cutting requirements

| ID | Priority | Requirement |
|---|---|---|
| IAM-001 | Must | Support enterprise single sign-on with approved MFA and session policy. |
| IAM-002 | Must | Support multiple assigned roles per user with explicit active-role selection and least-privilege resolution. |
| IAM-003 | Must | Enforce property, region, entity, fund, project and partner scope server-side on every request. |
| IAM-004 | Must | Support temporary delegated access with approver, reason, constrained scope and expiry. |
| IAM-005 | Must | Separate employee, investor, university-partner and platform-administrator access domains. |
| IAM-006 | Should | Provide periodic access certification and stale-grant review. |
| IAM-007 | Should | Enforce separation of duties for financial, vendor, report and controlled approval actions. |
| IAM-008 | Bonus | Require step-up authentication for sensitive exports and restricted investment/partner views. |

### DAT — Cross-cutting requirements

| ID | Priority | Requirement |
|---|---|---|
| DAT-001 | Must | Maintain source-to-target lineage for every certified KPI and report dataset. |
| DAT-002 | Must | Track source timestamp, load timestamp, batch ID, counts and quality status. |
| DAT-003 | Must | Provide a governed metric registry with owner, definition, formula, grain, status and version. |
| DAT-004 | Must | Maintain historical snapshots and effective-dated hierarchy/status changes. |
| DAT-005 | Must | Quarantine unknown, duplicate, malformed or unmapped source records rather than silently discard them. |
| DAT-006 | Must | Publish dataset certification state and known caveats to consumers. |
| DAT-007 | Should | Reconcile warehouse aggregates to source-system control totals. |
| DAT-008 | Should | Maintain effective-dated mappings for accounts, properties, campaigns, vendors and statuses. |
| DAT-009 | Should | Provide data-quality scorecards by domain/source/property/period. |
| DAT-010 | Bonus | Provide impact analysis of dashboards, KPIs and reports affected by schema or metric changes. |

### INT — Cross-cutting requirements

| ID | Priority | Requirement |
|---|---|---|
| INT-001 | Must | Define source integration contracts for identity, property/inventory, leasing, finance and planning data. |
| INT-002 | Must | Support idempotent batch ingestion and deterministic reprocessing. |
| INT-003 | Must | Support controlled file imports for approved spreadsheet-origin datasets during transition. |
| INT-004 | Should | Support API, CDC or event ingestion where approved source capability permits. |
| INT-005 | Should | Detect schema drift and quarantine incompatible feeds. |
| INT-006 | Bonus | Provide reusable connector patterns for additional PMS/ERP/CRM providers. |

### GOV — Cross-cutting requirements

| ID | Priority | Requirement |
|---|---|---|
| GOV-001 | Must | Assign business owner, data steward and technical custodian to every certified metric and dataset. |
| GOV-002 | Must | Version KPI definitions and prevent silent changes to historical reporting. |
| GOV-003 | Must | Maintain an assumption register for non-verified business rules and synthetic defaults. |
| GOV-004 | Should | Operate a recurring metric certification/review calendar. |
| GOV-005 | Should | Maintain a business glossary and approved synonym set. |
| GOV-006 | Bonus | Support cross-company benchmark definitions with cohort and source disclosure. |

### AI — Cross-cutting requirements

| ID | Priority | Requirement |
|---|---|---|
| AI-001 | Must | Route AI requests only through allow-listed, typed and permission-aware tools. |
| AI-002 | Must | Separate deterministic metric results from model-generated interpretation. |
| AI-003 | Must | Show scope, period, as-of timestamp, metric definition and limitations in analytical answers. |
| AI-004 | Must | Require explicit confirmation before AI creates, assigns, publishes or distributes anything. |
| AI-005 | Must | Apply token/request budgets, rate limits, output limits and per-user/team cost controls. |
| AI-006 | Should | Summarize selected dashboards, reports and exception queues using current filtered data. |
| AI-007 | Should | Explain KPI changes using API-calculated contributors, not model-invented calculations. |
| AI-008 | Should | Retrieve approved policy/metric/agreement documents with citations and ACL enforcement. |
| AI-009 | Bonus | Generate role-aware cached briefings with materiality thresholds and opt-in controls. |

### P3 — Cross-cutting requirements

| ID | Priority | Requirement |
|---|---|---|
| P3-001 | Must | Model university partner, agreement, property/project relationship and reporting obligations separately. |
| P3-002 | Must | Track obligation owner, deadline, evidence, approval and completion status. |
| P3-003 | Must | Generate partner-approved KPI packs with agreement version and reporting period. |
| P3-004 | Should | Track partner issues, decisions, meeting commitments and correspondence references. |
| P3-005 | Should | Compare P3 project delivery, operating outcomes and approved financial commitments. |
| P3-006 | Bonus | Provide a secure partner-facing report portal with tenant isolation. |

### INV — Cross-cutting requirements

| ID | Priority | Requirement |
|---|---|---|
| INV-001 | Must | Separate internal asset analysis from investor/owner-facing approved disclosures. |
| INV-002 | Must | Record report period, data cut-off, metric version, preparer, reviewer, approver and recipient list. |
| INV-003 | Should | Support ownership-specific performance schedules and commentary templates. |
| INV-004 | Bonus | Provide secure, expiring data-room links with approved watermark/download controls. |

### LEG — Cross-cutting requirements

| ID | Priority | Requirement |
|---|---|---|
| LEG-001 | Must | Maintain a restricted register of approved material obligations, dates, owners and evidence references. |
| LEG-002 | Must | Prevent AI/document extraction from presenting legal interpretations as authoritative advice. |
| LEG-003 | Should | Track policy exceptions, remediation plans and control evidence. |

### OPS — Cross-cutting requirements

| ID | Priority | Requirement |
|---|---|---|
| OPS-001 | Must | Provide platform and source-status monitoring showing availability, refresh and incident state. |
| OPS-002 | Must | Support configurable freshness classes and critical-metric staleness thresholds. |
| OPS-003 | Should | Provide incident communication, service status banners and runbook references. |

# Part IV — Master traceability register

## 9. How to read the register

Each row is a unique, traceable requirement. The role and source fields are proposed defaults, not confirmed Campus Apartments ownership. Where a requirement spans roles, the API must return the same governed facts while the caller receives only their permitted scope and level of detail. The acceptance statement is a baseline intent; the detailed acceptance cards in Section 10 show the precision expected for high-value requirements.

**Priority definitions:** Must = foundational, risk/control-critical or necessary for a credible enterprise workflow; Should = material value after the foundation is reliable; Bonus = differentiated or advanced capability with greater dependencies. These are product priorities, not a promised release date.

**Evidence/confidence:** The requirements are design assumptions or product opportunities. The register does not imply that an existing Campus Apartments process is deficient. Each source, owner, KPI and permission mapping requires confirmation during authorized discovery.

| ID | Priority | Requirement statement | Personas | Decision supported | Problem / outcome | Source data | Proposed owner | KPI / measure | API / service | Permission rule | Freshness | Stale / failure behavior | Audit / retention | Verification | Product telemetry |
|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|
| ENT-001 | Must | Provide a role-aware home workspace assembled from active roles and authorized data scopes. | P01–P16 | Role workspaces, common context, drilldown and reporting | Fragmented workspaces force users to reconstruct context; deliver a consistent role-aware view and faster navigation. | Curated semantic layer and application profile/context store | Product owner + data governance lead (proposed) | Adoption, task completion, time-to-insight, certified KPI coverage | Workspace/context/saved-view services | Active role plus server-side data scope | Metric-level freshness; cached workspace config is not data freshness | Retain last valid view with stale label; fail independently by widget; never broaden scope | View/save/share/context/export events; retention per approved schedule | Persona snapshots, responsive tests, context E2E, scope negative tests | workspace_opened, context_changed, saved_view_used, drilldown_started |
| ENT-002 | Must | Provide global context for portfolio, region, property, ownership entity, academic year, date range and comparison basis. | P01–P16 | Role workspaces, common context, drilldown and reporting | Fragmented workspaces force users to reconstruct context; deliver a consistent role-aware view and faster navigation. | Curated semantic layer and application profile/context store | Product owner + data governance lead (proposed) | Adoption, task completion, time-to-insight, certified KPI coverage | Workspace/context/saved-view services | Active role plus server-side data scope | Metric-level freshness; cached workspace config is not data freshness | Retain last valid view with stale label; fail independently by widget; never broaden scope | View/save/share/context/export events; retention per approved schedule | Persona snapshots, responsive tests, context E2E, scope negative tests | workspace_opened, context_changed, saved_view_used, drilldown_started |
| ENT-003 | Must | Preserve context when navigating from summary metrics to detail and back. | P01–P16 | Role workspaces, common context, drilldown and reporting | Fragmented workspaces force users to reconstruct context; deliver a consistent role-aware view and faster navigation. | Curated semantic layer and application profile/context store | Product owner + data governance lead (proposed) | Adoption, task completion, time-to-insight, certified KPI coverage | Workspace/context/saved-view services | Active role plus server-side data scope | Metric-level freshness; cached workspace config is not data freshness | Retain last valid view with stale label; fail independently by widget; never broaden scope | View/save/share/context/export events; retention per approved schedule | Persona snapshots, responsive tests, context E2E, scope negative tests | workspace_opened, context_changed, saved_view_used, drilldown_started |
| ENT-004 | Must | Support saved personal and shared views with owners and visibility scope. | P01–P16 | Role workspaces, common context, drilldown and reporting | Fragmented workspaces force users to reconstruct context; deliver a consistent role-aware view and faster navigation. | Curated semantic layer and application profile/context store | Product owner + data governance lead (proposed) | Adoption, task completion, time-to-insight, certified KPI coverage | Workspace/context/saved-view services | Active role plus server-side data scope | Metric-level freshness; cached workspace config is not data freshness | Retain last valid view with stale label; fail independently by widget; never broaden scope | View/save/share/context/export events; retention per approved schedule | Persona snapshots, responsive tests, context E2E, scope negative tests | workspace_opened, context_changed, saved_view_used, drilldown_started |
| ENT-005 | Must | Display data freshness, source and metric definition for material metrics. | P01–P16 | Role workspaces, common context, drilldown and reporting | Fragmented workspaces force users to reconstruct context; deliver a consistent role-aware view and faster navigation. | Curated semantic layer and application profile/context store | Product owner + data governance lead (proposed) | Adoption, task completion, time-to-insight, certified KPI coverage | Workspace/context/saved-view services | Active role plus server-side data scope | Metric-level freshness; cached workspace config is not data freshness | Retain last valid view with stale label; fail independently by widget; never broaden scope | View/save/share/context/export events; retention per approved schedule | Persona snapshots, responsive tests, context E2E, scope negative tests | workspace_opened, context_changed, saved_view_used, drilldown_started |
| ENT-006 | Must | Support responsive desktop, tablet and phone layouts with task-appropriate hierarchy. | P01–P16 | Role workspaces, common context, drilldown and reporting | Fragmented workspaces force users to reconstruct context; deliver a consistent role-aware view and faster navigation. | Curated semantic layer and application profile/context store | Product owner + data governance lead (proposed) | Adoption, task completion, time-to-insight, certified KPI coverage | Workspace/context/saved-view services | Active role plus server-side data scope | Metric-level freshness; cached workspace config is not data freshness | Retain last valid view with stale label; fail independently by widget; never broaden scope | View/save/share/context/export events; retention per approved schedule | Persona snapshots, responsive tests, context E2E, scope negative tests | workspace_opened, context_changed, saved_view_used, drilldown_started |
| ENT-007 | Should | Offer configurable widgets and role-based dashboard composition. | P01–P16 | Role workspaces, common context, drilldown and reporting | Fragmented workspaces force users to reconstruct context; deliver a consistent role-aware view and faster navigation. | Curated semantic layer and application profile/context store | Product owner + data governance lead (proposed) | Adoption, task completion, time-to-insight, certified KPI coverage | Workspace/context/saved-view services | Active role plus server-side data scope | Metric-level freshness; cached workspace config is not data freshness | Retain last valid view with stale label; fail independently by widget; never broaden scope | View/save/share/context/export events; retention per approved schedule | Persona snapshots, responsive tests, context E2E, scope negative tests | workspace_opened, context_changed, saved_view_used, drilldown_started |
| ENT-008 | Should | Provide cross-domain search over accessible properties, reports, metrics, actions and projects. | P01–P16 | Role workspaces, common context, drilldown and reporting | Fragmented workspaces force users to reconstruct context; deliver a consistent role-aware view and faster navigation. | Curated semantic layer and application profile/context store | Product owner + data governance lead (proposed) | Adoption, task completion, time-to-insight, certified KPI coverage | Workspace/context/saved-view services | Active role plus server-side data scope | Metric-level freshness; cached workspace config is not data freshness | Retain last valid view with stale label; fail independently by widget; never broaden scope | View/save/share/context/export events; retention per approved schedule | Persona snapshots, responsive tests, context E2E, scope negative tests | workspace_opened, context_changed, saved_view_used, drilldown_started |
| ENT-009 | Should | Support user annotations and commentary attached to a period or metric. | P01–P16 | Role workspaces, common context, drilldown and reporting | Fragmented workspaces force users to reconstruct context; deliver a consistent role-aware view and faster navigation. | Curated semantic layer and application profile/context store | Product owner + data governance lead (proposed) | Adoption, task completion, time-to-insight, certified KPI coverage | Workspace/context/saved-view services | Active role plus server-side data scope | Metric-level freshness; cached workspace config is not data freshness | Retain last valid view with stale label; fail independently by widget; never broaden scope | View/save/share/context/export events; retention per approved schedule | Persona snapshots, responsive tests, context E2E, scope negative tests | workspace_opened, context_changed, saved_view_used, drilldown_started |
| ENT-010 | Bonus | Offer personalized daily/weekly briefing based on role, scope, open actions and material change. | P01–P16 | Role workspaces, common context, drilldown and reporting | Fragmented workspaces force users to reconstruct context; deliver a consistent role-aware view and faster navigation. | Curated semantic layer and application profile/context store | Product owner + data governance lead (proposed) | Adoption, task completion, time-to-insight, certified KPI coverage | Workspace/context/saved-view services | Active role plus server-side data scope | Metric-level freshness; cached workspace config is not data freshness | Retain last valid view with stale label; fail independently by widget; never broaden scope | View/save/share/context/export events; retention per approved schedule | Persona snapshots, responsive tests, context E2E, scope negative tests | workspace_opened, context_changed, saved_view_used, drilldown_started |
| POR-001 | Must | Maintain canonical property identifiers and effective-dated attributes. | P01–P16 as scoped | Property/entity/ownership/partner hierarchy resolution | Inconsistent property/entity mappings distort roll-ups; establish a canonical, historically correct hierarchy. | PMS/property master, asset register, legal entity/fund reference | Operations + Finance + Asset Management stewards (proposed) | Hierarchy accuracy, unmatched keys, portfolio coverage | Portfolio/property/hierarchy services | Property, region, entity, fund, partner and project scopes | Reference data on governed change schedule; effective dates preserved | Quarantine unknown mappings; never assign to a default entity/property | Master-data/hierarchy changes and scope updates; effective history | Referential integrity, hierarchy rollup and as-of tests | property_profile_opened, hierarchy_filter_applied |
| POR-002 | Must | Model property, phase, building, unit, room, bed and rentable inventory relationships. | P01–P16 as scoped | Property/entity/ownership/partner hierarchy resolution | Inconsistent property/entity mappings distort roll-ups; establish a canonical, historically correct hierarchy. | PMS/property master, asset register, legal entity/fund reference | Operations + Finance + Asset Management stewards (proposed) | Hierarchy accuracy, unmatched keys, portfolio coverage | Portfolio/property/hierarchy services | Property, region, entity, fund, partner and project scopes | Reference data on governed change schedule; effective dates preserved | Quarantine unknown mappings; never assign to a default entity/property | Master-data/hierarchy changes and scope updates; effective history | Referential integrity, hierarchy rollup and as-of tests | property_profile_opened, hierarchy_filter_applied |
| POR-003 | Must | Separate property operation, legal ownership entity, fund/JV, manager and university partner. | P01–P16 as scoped | Property/entity/ownership/partner hierarchy resolution | Inconsistent property/entity mappings distort roll-ups; establish a canonical, historically correct hierarchy. | PMS/property master, asset register, legal entity/fund reference | Operations + Finance + Asset Management stewards (proposed) | Hierarchy accuracy, unmatched keys, portfolio coverage | Portfolio/property/hierarchy services | Property, region, entity, fund, partner and project scopes | Reference data on governed change schedule; effective dates preserved | Quarantine unknown mappings; never assign to a default entity/property | Master-data/hierarchy changes and scope updates; effective history | Referential integrity, hierarchy rollup and as-of tests | property_profile_opened, hierarchy_filter_applied |
| POR-004 | Must | Support portfolio and region hierarchies with effective dates. | P01–P16 as scoped | Property/entity/ownership/partner hierarchy resolution | Inconsistent property/entity mappings distort roll-ups; establish a canonical, historically correct hierarchy. | PMS/property master, asset register, legal entity/fund reference | Operations + Finance + Asset Management stewards (proposed) | Hierarchy accuracy, unmatched keys, portfolio coverage | Portfolio/property/hierarchy services | Property, region, entity, fund, partner and project scopes | Reference data on governed change schedule; effective dates preserved | Quarantine unknown mappings; never assign to a default entity/property | Master-data/hierarchy changes and scope updates; effective history | Referential integrity, hierarchy rollup and as-of tests | property_profile_opened, hierarchy_filter_applied |
| POR-005 | Must | Support asset class, property type, stabilization status, ownership/management status and campus proximity. | P01–P16 as scoped | Property/entity/ownership/partner hierarchy resolution | Inconsistent property/entity mappings distort roll-ups; establish a canonical, historically correct hierarchy. | PMS/property master, asset register, legal entity/fund reference | Operations + Finance + Asset Management stewards (proposed) | Hierarchy accuracy, unmatched keys, portfolio coverage | Portfolio/property/hierarchy services | Property, region, entity, fund, partner and project scopes | Reference data on governed change schedule; effective dates preserved | Quarantine unknown mappings; never assign to a default entity/property | Master-data/hierarchy changes and scope updates; effective history | Referential integrity, hierarchy rollup and as-of tests | property_profile_opened, hierarchy_filter_applied |
| POR-006 | Must | Support on-campus, off-campus, mixed-use and scattered-site configurations where applicable. | P01–P16 as scoped | Property/entity/ownership/partner hierarchy resolution | Inconsistent property/entity mappings distort roll-ups; establish a canonical, historically correct hierarchy. | PMS/property master, asset register, legal entity/fund reference | Operations + Finance + Asset Management stewards (proposed) | Hierarchy accuracy, unmatched keys, portfolio coverage | Portfolio/property/hierarchy services | Property, region, entity, fund, partner and project scopes | Reference data on governed change schedule; effective dates preserved | Quarantine unknown mappings; never assign to a default entity/property | Master-data/hierarchy changes and scope updates; effective history | Referential integrity, hierarchy rollup and as-of tests | property_profile_opened, hierarchy_filter_applied |
| POR-007 | Should | Maintain property business plan, underwriting baseline and approved annual targets. | P01–P16 as scoped | Property/entity/ownership/partner hierarchy resolution | Inconsistent property/entity mappings distort roll-ups; establish a canonical, historically correct hierarchy. | PMS/property master, asset register, legal entity/fund reference | Operations + Finance + Asset Management stewards (proposed) | Hierarchy accuracy, unmatched keys, portfolio coverage | Portfolio/property/hierarchy services | Property, region, entity, fund, partner and project scopes | Reference data on governed change schedule; effective dates preserved | Quarantine unknown mappings; never assign to a default entity/property | Master-data/hierarchy changes and scope updates; effective history | Referential integrity, hierarchy rollup and as-of tests | property_profile_opened, hierarchy_filter_applied |
| POR-008 | Should | Maintain lifecycle state: acquisition, development, lease-up, stabilized, repositioning, disposition or other configured state. | P01–P16 as scoped | Property/entity/ownership/partner hierarchy resolution | Inconsistent property/entity mappings distort roll-ups; establish a canonical, historically correct hierarchy. | PMS/property master, asset register, legal entity/fund reference | Operations + Finance + Asset Management stewards (proposed) | Hierarchy accuracy, unmatched keys, portfolio coverage | Portfolio/property/hierarchy services | Property, region, entity, fund, partner and project scopes | Reference data on governed change schedule; effective dates preserved | Quarantine unknown mappings; never assign to a default entity/property | Master-data/hierarchy changes and scope updates; effective history | Referential integrity, hierarchy rollup and as-of tests | property_profile_opened, hierarchy_filter_applied |
| POR-009 | Should | Provide a property profile with contacts, documents, market, campus, services and project relationships. | P01–P16 as scoped | Property/entity/ownership/partner hierarchy resolution | Inconsistent property/entity mappings distort roll-ups; establish a canonical, historically correct hierarchy. | PMS/property master, asset register, legal entity/fund reference | Operations + Finance + Asset Management stewards (proposed) | Hierarchy accuracy, unmatched keys, portfolio coverage | Portfolio/property/hierarchy services | Property, region, entity, fund, partner and project scopes | Reference data on governed change schedule; effective dates preserved | Quarantine unknown mappings; never assign to a default entity/property | Master-data/hierarchy changes and scope updates; effective history | Referential integrity, hierarchy rollup and as-of tests | property_profile_opened, hierarchy_filter_applied |
| POR-010 | Bonus | Provide geographic portfolio map with market, campus, competition and performance overlays. | P01–P16 as scoped | Property/entity/ownership/partner hierarchy resolution | Inconsistent property/entity mappings distort roll-ups; establish a canonical, historically correct hierarchy. | PMS/property master, asset register, legal entity/fund reference | Operations + Finance + Asset Management stewards (proposed) | Hierarchy accuracy, unmatched keys, portfolio coverage | Portfolio/property/hierarchy services | Property, region, entity, fund, partner and project scopes | Reference data on governed change schedule; effective dates preserved | Quarantine unknown mappings; never assign to a default entity/property | Master-data/hierarchy changes and scope updates; effective history | Referential integrity, hierarchy rollup and as-of tests | property_profile_opened, hierarchy_filter_applied |
| LEA-001 | Must | Report leads, inquiries, tours, applications, approvals, executed leases, cancellations and move-ins where sourced. | P05–P09; rollups P01–P04 | Generate, convert and execute leases at target pace and economics | Funnel and pace are hard to compare across terms and properties; expose actionable leasing drivers and rent outcomes. | Leasing CRM, PMS lease records, marketing sources, approved targets | Leasing operations + Marketing; Finance for rent economics (proposed) | Funnel conversion, pace, executed/net leased beds, rent, cancellation, stage aging | Leasing funnel/pace/rent/cohort services | Property/region scope; prospect detail restricted; aggregate metrics by role | Operational source cadence; cohorts and targets carry as-of/version | Show missing stages and provisional cohorts; suppress misleading ratios | Prospect detail access, exports, cohort overrides | Cohort attribution, duplicates, reversals, bed/unit denominator tests | leasing_view_opened, funnel_filter_used, pace_comparison_selected |
| LEA-002 | Must | Define and display funnel conversion rates with stage, cohort and date basis. | P05–P09; rollups P01–P04 | Generate, convert and execute leases at target pace and economics | Funnel and pace are hard to compare across terms and properties; expose actionable leasing drivers and rent outcomes. | Leasing CRM, PMS lease records, marketing sources, approved targets | Leasing operations + Marketing; Finance for rent economics (proposed) | Funnel conversion, pace, executed/net leased beds, rent, cancellation, stage aging | Leasing funnel/pace/rent/cohort services | Property/region scope; prospect detail restricted; aggregate metrics by role | Operational source cadence; cohorts and targets carry as-of/version | Show missing stages and provisional cohorts; suppress misleading ratios | Prospect detail access, exports, cohort overrides | Cohort attribution, duplicates, reversals, bed/unit denominator tests | leasing_view_opened, funnel_filter_used, pace_comparison_selected |
| LEA-003 | Must | Analyze leasing pace against target, budget, prior year and prior academic cycle. | P05–P09; rollups P01–P04 | Generate, convert and execute leases at target pace and economics | Funnel and pace are hard to compare across terms and properties; expose actionable leasing drivers and rent outcomes. | Leasing CRM, PMS lease records, marketing sources, approved targets | Leasing operations + Marketing; Finance for rent economics (proposed) | Funnel conversion, pace, executed/net leased beds, rent, cancellation, stage aging | Leasing funnel/pace/rent/cohort services | Property/region scope; prospect detail restricted; aggregate metrics by role | Operational source cadence; cohorts and targets carry as-of/version | Show missing stages and provisional cohorts; suppress misleading ratios | Prospect detail access, exports, cohort overrides | Cohort attribution, duplicates, reversals, bed/unit denominator tests | leasing_view_opened, funnel_filter_used, pace_comparison_selected |
| LEA-004 | Must | Support bed-based, unit-based and lease-based denominators, clearly labeled. | P05–P09; rollups P01–P04 | Generate, convert and execute leases at target pace and economics | Funnel and pace are hard to compare across terms and properties; expose actionable leasing drivers and rent outcomes. | Leasing CRM, PMS lease records, marketing sources, approved targets | Leasing operations + Marketing; Finance for rent economics (proposed) | Funnel conversion, pace, executed/net leased beds, rent, cancellation, stage aging | Leasing funnel/pace/rent/cohort services | Property/region scope; prospect detail restricted; aggregate metrics by role | Operational source cadence; cohorts and targets carry as-of/version | Show missing stages and provisional cohorts; suppress misleading ratios | Prospect detail access, exports, cohort overrides | Cohort attribution, duplicates, reversals, bed/unit denominator tests | leasing_view_opened, funnel_filter_used, pace_comparison_selected |
| LEA-005 | Must | Analyze leasing by property, floor plan, bed type, lease term, source, channel and cohort. | P05–P09; rollups P01–P04 | Generate, convert and execute leases at target pace and economics | Funnel and pace are hard to compare across terms and properties; expose actionable leasing drivers and rent outcomes. | Leasing CRM, PMS lease records, marketing sources, approved targets | Leasing operations + Marketing; Finance for rent economics (proposed) | Funnel conversion, pace, executed/net leased beds, rent, cancellation, stage aging | Leasing funnel/pace/rent/cohort services | Property/region scope; prospect detail restricted; aggregate metrics by role | Operational source cadence; cohorts and targets carry as-of/version | Show missing stages and provisional cohorts; suppress misleading ratios | Prospect detail access, exports, cohort overrides | Cohort attribution, duplicates, reversals, bed/unit denominator tests | leasing_view_opened, funnel_filter_used, pace_comparison_selected |
| LEA-006 | Must | Show available inventory and remaining lease-up need by relevant move-in/lease term. | P05–P09; rollups P01–P04 | Generate, convert and execute leases at target pace and economics | Funnel and pace are hard to compare across terms and properties; expose actionable leasing drivers and rent outcomes. | Leasing CRM, PMS lease records, marketing sources, approved targets | Leasing operations + Marketing; Finance for rent economics (proposed) | Funnel conversion, pace, executed/net leased beds, rent, cancellation, stage aging | Leasing funnel/pace/rent/cohort services | Property/region scope; prospect detail restricted; aggregate metrics by role | Operational source cadence; cohorts and targets carry as-of/version | Show missing stages and provisional cohorts; suppress misleading ratios | Prospect detail access, exports, cohort overrides | Cohort attribution, duplicates, reversals, bed/unit denominator tests | leasing_view_opened, funnel_filter_used, pace_comparison_selected |
| LEA-007 | Must | Show executed rent, asking rent, effective rent and concessions separately. | P05–P09; rollups P01–P04 | Generate, convert and execute leases at target pace and economics | Funnel and pace are hard to compare across terms and properties; expose actionable leasing drivers and rent outcomes. | Leasing CRM, PMS lease records, marketing sources, approved targets | Leasing operations + Marketing; Finance for rent economics (proposed) | Funnel conversion, pace, executed/net leased beds, rent, cancellation, stage aging | Leasing funnel/pace/rent/cohort services | Property/region scope; prospect detail restricted; aggregate metrics by role | Operational source cadence; cohorts and targets carry as-of/version | Show missing stages and provisional cohorts; suppress misleading ratios | Prospect detail access, exports, cohort overrides | Cohort attribution, duplicates, reversals, bed/unit denominator tests | leasing_view_opened, funnel_filter_used, pace_comparison_selected |
| LEA-008 | Must | Show lead aging, follow-up response and funnel-stage aging where CRM data permit. | P05–P09; rollups P01–P04 | Generate, convert and execute leases at target pace and economics | Funnel and pace are hard to compare across terms and properties; expose actionable leasing drivers and rent outcomes. | Leasing CRM, PMS lease records, marketing sources, approved targets | Leasing operations + Marketing; Finance for rent economics (proposed) | Funnel conversion, pace, executed/net leased beds, rent, cancellation, stage aging | Leasing funnel/pace/rent/cohort services | Property/region scope; prospect detail restricted; aggregate metrics by role | Operational source cadence; cohorts and targets carry as-of/version | Show missing stages and provisional cohorts; suppress misleading ratios | Prospect detail access, exports, cohort overrides | Cohort attribution, duplicates, reversals, bed/unit denominator tests | leasing_view_opened, funnel_filter_used, pace_comparison_selected |
| LEA-009 | Must | Identify cancellation, denial, approval and fall-through trends using agreed definitions. | P05–P09; rollups P01–P04 | Generate, convert and execute leases at target pace and economics | Funnel and pace are hard to compare across terms and properties; expose actionable leasing drivers and rent outcomes. | Leasing CRM, PMS lease records, marketing sources, approved targets | Leasing operations + Marketing; Finance for rent economics (proposed) | Funnel conversion, pace, executed/net leased beds, rent, cancellation, stage aging | Leasing funnel/pace/rent/cohort services | Property/region scope; prospect detail restricted; aggregate metrics by role | Operational source cadence; cohorts and targets carry as-of/version | Show missing stages and provisional cohorts; suppress misleading ratios | Prospect detail access, exports, cohort overrides | Cohort attribution, duplicates, reversals, bed/unit denominator tests | leasing_view_opened, funnel_filter_used, pace_comparison_selected |
| LEA-010 | Should | Support lease velocity and demand forecast with uncertainty bands. | P05–P09; rollups P01–P04 | Generate, convert and execute leases at target pace and economics | Funnel and pace are hard to compare across terms and properties; expose actionable leasing drivers and rent outcomes. | Leasing CRM, PMS lease records, marketing sources, approved targets | Leasing operations + Marketing; Finance for rent economics (proposed) | Funnel conversion, pace, executed/net leased beds, rent, cancellation, stage aging | Leasing funnel/pace/rent/cohort services | Property/region scope; prospect detail restricted; aggregate metrics by role | Operational source cadence; cohorts and targets carry as-of/version | Show missing stages and provisional cohorts; suppress misleading ratios | Prospect detail access, exports, cohort overrides | Cohort attribution, duplicates, reversals, bed/unit denominator tests | leasing_view_opened, funnel_filter_used, pace_comparison_selected |
| LEA-011 | Should | Compare pricing and concession scenarios against expected net rent and occupancy. | P05–P09; rollups P01–P04 | Generate, convert and execute leases at target pace and economics | Funnel and pace are hard to compare across terms and properties; expose actionable leasing drivers and rent outcomes. | Leasing CRM, PMS lease records, marketing sources, approved targets | Leasing operations + Marketing; Finance for rent economics (proposed) | Funnel conversion, pace, executed/net leased beds, rent, cancellation, stage aging | Leasing funnel/pace/rent/cohort services | Property/region scope; prospect detail restricted; aggregate metrics by role | Operational source cadence; cohorts and targets carry as-of/version | Show missing stages and provisional cohorts; suppress misleading ratios | Prospect detail access, exports, cohort overrides | Cohort attribution, duplicates, reversals, bed/unit denominator tests | leasing_view_opened, funnel_filter_used, pace_comparison_selected |
| LEA-012 | Should | Support team productivity analysis with context for lead mix and property demand. | P05–P09; rollups P01–P04 | Generate, convert and execute leases at target pace and economics | Funnel and pace are hard to compare across terms and properties; expose actionable leasing drivers and rent outcomes. | Leasing CRM, PMS lease records, marketing sources, approved targets | Leasing operations + Marketing; Finance for rent economics (proposed) | Funnel conversion, pace, executed/net leased beds, rent, cancellation, stage aging | Leasing funnel/pace/rent/cohort services | Property/region scope; prospect detail restricted; aggregate metrics by role | Operational source cadence; cohorts and targets carry as-of/version | Show missing stages and provisional cohorts; suppress misleading ratios | Prospect detail access, exports, cohort overrides | Cohort attribution, duplicates, reversals, bed/unit denominator tests | leasing_view_opened, funnel_filter_used, pace_comparison_selected |
| LEA-013 | Should | Detect unusual changes in conversion, cancellation or response time. | P05–P09; rollups P01–P04 | Generate, convert and execute leases at target pace and economics | Funnel and pace are hard to compare across terms and properties; expose actionable leasing drivers and rent outcomes. | Leasing CRM, PMS lease records, marketing sources, approved targets | Leasing operations + Marketing; Finance for rent economics (proposed) | Funnel conversion, pace, executed/net leased beds, rent, cancellation, stage aging | Leasing funnel/pace/rent/cohort services | Property/region scope; prospect detail restricted; aggregate metrics by role | Operational source cadence; cohorts and targets carry as-of/version | Show missing stages and provisional cohorts; suppress misleading ratios | Prospect detail access, exports, cohort overrides | Cohort attribution, duplicates, reversals, bed/unit denominator tests | leasing_view_opened, funnel_filter_used, pace_comparison_selected |
| LEA-014 | Bonus | Support controlled offer, pricing, channel or follow-up experiments with outcome measurement. | P05–P09; rollups P01–P04 | Generate, convert and execute leases at target pace and economics | Funnel and pace are hard to compare across terms and properties; expose actionable leasing drivers and rent outcomes. | Leasing CRM, PMS lease records, marketing sources, approved targets | Leasing operations + Marketing; Finance for rent economics (proposed) | Funnel conversion, pace, executed/net leased beds, rent, cancellation, stage aging | Leasing funnel/pace/rent/cohort services | Property/region scope; prospect detail restricted; aggregate metrics by role | Operational source cadence; cohorts and targets carry as-of/version | Show missing stages and provisional cohorts; suppress misleading ratios | Prospect detail access, exports, cohort overrides | Cohort attribution, duplicates, reversals, bed/unit denominator tests | leasing_view_opened, funnel_filter_used, pace_comparison_selected |
| LEA-015 | Bonus | Provide AI leasing brief with source metrics and caveats. | P05–P09; rollups P01–P04 | Generate, convert and execute leases at target pace and economics | Funnel and pace are hard to compare across terms and properties; expose actionable leasing drivers and rent outcomes. | Leasing CRM, PMS lease records, marketing sources, approved targets | Leasing operations + Marketing; Finance for rent economics (proposed) | Funnel conversion, pace, executed/net leased beds, rent, cancellation, stage aging | Leasing funnel/pace/rent/cohort services | Property/region scope; prospect detail restricted; aggregate metrics by role | Operational source cadence; cohorts and targets carry as-of/version | Show missing stages and provisional cohorts; suppress misleading ratios | Prospect detail access, exports, cohort overrides | Cohort attribution, duplicates, reversals, bed/unit denominator tests | leasing_view_opened, funnel_filter_used, pace_comparison_selected |
| OCC-001 | Must | Distinguish physical occupancy, leased occupancy, preleasing, economic occupancy and available inventory. | P05–P08, P11; rollups P01–P04 | Know occupied, leased, available, offline and future vacant inventory | Inventory states and denominator differences obscure availability; provide date-effective occupancy clarity. | PMS inventory/bed/unit, lease status, move-in/out, maintenance readiness | Property operations + Leasing data steward (proposed) | Rentable beds, physical/leased/prelease occupancy, vacancy days, offline and turn time | Inventory/occupancy/availability services | Property/region; bed-level detail limited to assigned operations roles | Daily snapshot minimum; event-driven only where source supports | Unknown/stale distinct from zero; no false availability if status feed absent | Manual status overrides and availability adjustments | Bed/unit allocation, overlapping lease, offline denominator, effective-date tests | occupancy_view_opened, inventory_drilldown |
| OCC-002 | Must | Report bed, room, unit and property counts with explicit denominator and effective date. | P05–P08, P11; rollups P01–P04 | Know occupied, leased, available, offline and future vacant inventory | Inventory states and denominator differences obscure availability; provide date-effective occupancy clarity. | PMS inventory/bed/unit, lease status, move-in/out, maintenance readiness | Property operations + Leasing data steward (proposed) | Rentable beds, physical/leased/prelease occupancy, vacancy days, offline and turn time | Inventory/occupancy/availability services | Property/region; bed-level detail limited to assigned operations roles | Daily snapshot minimum; event-driven only where source supports | Unknown/stale distinct from zero; no false availability if status feed absent | Manual status overrides and availability adjustments | Bed/unit allocation, overlapping lease, offline denominator, effective-date tests | occupancy_view_opened, inventory_drilldown |
| OCC-003 | Must | Show occupancy by current date and future move-in/lease periods. | P05–P08, P11; rollups P01–P04 | Know occupied, leased, available, offline and future vacant inventory | Inventory states and denominator differences obscure availability; provide date-effective occupancy clarity. | PMS inventory/bed/unit, lease status, move-in/out, maintenance readiness | Property operations + Leasing data steward (proposed) | Rentable beds, physical/leased/prelease occupancy, vacancy days, offline and turn time | Inventory/occupancy/availability services | Property/region; bed-level detail limited to assigned operations roles | Daily snapshot minimum; event-driven only where source supports | Unknown/stale distinct from zero; no false availability if status feed absent | Manual status overrides and availability adjustments | Bed/unit allocation, overlapping lease, offline denominator, effective-date tests | occupancy_view_opened, inventory_drilldown |
| OCC-004 | Must | Track inventory states: vacant, leased future, notice, make-ready, ready, held and offline. | P05–P08, P11; rollups P01–P04 | Know occupied, leased, available, offline and future vacant inventory | Inventory states and denominator differences obscure availability; provide date-effective occupancy clarity. | PMS inventory/bed/unit, lease status, move-in/out, maintenance readiness | Property operations + Leasing data steward (proposed) | Rentable beds, physical/leased/prelease occupancy, vacancy days, offline and turn time | Inventory/occupancy/availability services | Property/region; bed-level detail limited to assigned operations roles | Daily snapshot minimum; event-driven only where source supports | Unknown/stale distinct from zero; no false availability if status feed absent | Manual status overrides and availability adjustments | Bed/unit allocation, overlapping lease, offline denominator, effective-date tests | occupancy_view_opened, inventory_drilldown |
| OCC-005 | Must | Forecast future vacancy and availability using lease dates, notice and status rules. | P05–P08, P11; rollups P01–P04 | Know occupied, leased, available, offline and future vacant inventory | Inventory states and denominator differences obscure availability; provide date-effective occupancy clarity. | PMS inventory/bed/unit, lease status, move-in/out, maintenance readiness | Property operations + Leasing data steward (proposed) | Rentable beds, physical/leased/prelease occupancy, vacancy days, offline and turn time | Inventory/occupancy/availability services | Property/region; bed-level detail limited to assigned operations roles | Daily snapshot minimum; event-driven only where source supports | Unknown/stale distinct from zero; no false availability if status feed absent | Manual status overrides and availability adjustments | Bed/unit allocation, overlapping lease, offline denominator, effective-date tests | occupancy_view_opened, inventory_drilldown |
| OCC-006 | Must | Identify inventory not rentable for physical, legal, operational or planned reasons where data permit. | P05–P08, P11; rollups P01–P04 | Know occupied, leased, available, offline and future vacant inventory | Inventory states and denominator differences obscure availability; provide date-effective occupancy clarity. | PMS inventory/bed/unit, lease status, move-in/out, maintenance readiness | Property operations + Leasing data steward (proposed) | Rentable beds, physical/leased/prelease occupancy, vacancy days, offline and turn time | Inventory/occupancy/availability services | Property/region; bed-level detail limited to assigned operations roles | Daily snapshot minimum; event-driven only where source supports | Unknown/stale distinct from zero; no false availability if status feed absent | Manual status overrides and availability adjustments | Bed/unit allocation, overlapping lease, offline denominator, effective-date tests | occupancy_view_opened, inventory_drilldown |
| OCC-007 | Should | Compare occupancy trajectory against target, seasonality and peer cohort. | P05–P08, P11; rollups P01–P04 | Know occupied, leased, available, offline and future vacant inventory | Inventory states and denominator differences obscure availability; provide date-effective occupancy clarity. | PMS inventory/bed/unit, lease status, move-in/out, maintenance readiness | Property operations + Leasing data steward (proposed) | Rentable beds, physical/leased/prelease occupancy, vacancy days, offline and turn time | Inventory/occupancy/availability services | Property/region; bed-level detail limited to assigned operations roles | Daily snapshot minimum; event-driven only where source supports | Unknown/stale distinct from zero; no false availability if status feed absent | Manual status overrides and availability adjustments | Bed/unit allocation, overlapping lease, offline denominator, effective-date tests | occupancy_view_opened, inventory_drilldown |
| OCC-008 | Should | Quantify vacancy days and estimated revenue exposure using approved rent assumptions. | P05–P08, P11; rollups P01–P04 | Know occupied, leased, available, offline and future vacant inventory | Inventory states and denominator differences obscure availability; provide date-effective occupancy clarity. | PMS inventory/bed/unit, lease status, move-in/out, maintenance readiness | Property operations + Leasing data steward (proposed) | Rentable beds, physical/leased/prelease occupancy, vacancy days, offline and turn time | Inventory/occupancy/availability services | Property/region; bed-level detail limited to assigned operations roles | Daily snapshot minimum; event-driven only where source supports | Unknown/stale distinct from zero; no false availability if status feed absent | Manual status overrides and availability adjustments | Bed/unit allocation, overlapping lease, offline denominator, effective-date tests | occupancy_view_opened, inventory_drilldown |
| OCC-009 | Should | Forecast occupancy at key academic-cycle milestones. | P05–P08, P11; rollups P01–P04 | Know occupied, leased, available, offline and future vacant inventory | Inventory states and denominator differences obscure availability; provide date-effective occupancy clarity. | PMS inventory/bed/unit, lease status, move-in/out, maintenance readiness | Property operations + Leasing data steward (proposed) | Rentable beds, physical/leased/prelease occupancy, vacancy days, offline and turn time | Inventory/occupancy/availability services | Property/region; bed-level detail limited to assigned operations roles | Daily snapshot minimum; event-driven only where source supports | Unknown/stale distinct from zero; no false availability if status feed absent | Manual status overrides and availability adjustments | Bed/unit allocation, overlapping lease, offline denominator, effective-date tests | occupancy_view_opened, inventory_drilldown |
| OCC-010 | Bonus | Run what-if scenarios for availability, lease-up, rent and unit downtime. | P05–P08, P11; rollups P01–P04 | Know occupied, leased, available, offline and future vacant inventory | Inventory states and denominator differences obscure availability; provide date-effective occupancy clarity. | PMS inventory/bed/unit, lease status, move-in/out, maintenance readiness | Property operations + Leasing data steward (proposed) | Rentable beds, physical/leased/prelease occupancy, vacancy days, offline and turn time | Inventory/occupancy/availability services | Property/region; bed-level detail limited to assigned operations roles | Daily snapshot minimum; event-driven only where source supports | Unknown/stale distinct from zero; no false availability if status feed absent | Manual status overrides and availability adjustments | Bed/unit allocation, overlapping lease, offline denominator, effective-date tests | occupancy_view_opened, inventory_drilldown |
| REN-001 | Must | Track expiration cohorts, renewal offers, responses, signed renewals, declines and move-outs. | P05–P08; rollups P01–P04 | Manage expiring cohorts and retention economics | Renewal cohorts and pending decisions are easy to misread; expose eligibility, pipeline and retention economics. | Lease expirations, renewal offers/responses, executed renewal and move-out | Leasing operations + Property operations; Finance validates economics | Eligible beds, offers, response, renewal conversion and retention yield | Renewal cohort/pipeline/retention service | Property/region; identity minimized and restricted | Daily or source-supported; cohort maturity visible | Pending is not declined; immature cohort is provisional | Offer overrides, definitions, exports and personal-data access | Eligibility, transfer, cohort maturity and late-event tests | renewal_cohort_opened, renewal_exception_reviewed |
| REN-002 | Must | Define renewal rate with explicit eligible denominator and measurement window. | P05–P08; rollups P01–P04 | Manage expiring cohorts and retention economics | Renewal cohorts and pending decisions are easy to misread; expose eligibility, pipeline and retention economics. | Lease expirations, renewal offers/responses, executed renewal and move-out | Leasing operations + Property operations; Finance validates economics | Eligible beds, offers, response, renewal conversion and retention yield | Renewal cohort/pipeline/retention service | Property/region; identity minimized and restricted | Daily or source-supported; cohort maturity visible | Pending is not declined; immature cohort is provisional | Offer overrides, definitions, exports and personal-data access | Eligibility, transfer, cohort maturity and late-event tests | renewal_cohort_opened, renewal_exception_reviewed |
| REN-003 | Must | Compare renewals by property, floor plan, rent change, cohort and permitted attributes. | P05–P08; rollups P01–P04 | Manage expiring cohorts and retention economics | Renewal cohorts and pending decisions are easy to misread; expose eligibility, pipeline and retention economics. | Lease expirations, renewal offers/responses, executed renewal and move-out | Leasing operations + Property operations; Finance validates economics | Eligible beds, offers, response, renewal conversion and retention yield | Renewal cohort/pipeline/retention service | Property/region; identity minimized and restricted | Daily or source-supported; cohort maturity visible | Pending is not declined; immature cohort is provisional | Offer overrides, definitions, exports and personal-data access | Eligibility, transfer, cohort maturity and late-event tests | renewal_cohort_opened, renewal_exception_reviewed |
| REN-004 | Must | Show renewal pipeline and overdue offer/response milestones. | P05–P08; rollups P01–P04 | Manage expiring cohorts and retention economics | Renewal cohorts and pending decisions are easy to misread; expose eligibility, pipeline and retention economics. | Lease expirations, renewal offers/responses, executed renewal and move-out | Leasing operations + Property operations; Finance validates economics | Eligible beds, offers, response, renewal conversion and retention yield | Renewal cohort/pipeline/retention service | Property/region; identity minimized and restricted | Daily or source-supported; cohort maturity visible | Pending is not declined; immature cohort is provisional | Offer overrides, definitions, exports and personal-data access | Eligibility, transfer, cohort maturity and late-event tests | renewal_cohort_opened, renewal_exception_reviewed |
| REN-005 | Should | Compare retention economics with replacement acquisition, turn cost and vacancy risk. | P05–P08; rollups P01–P04 | Manage expiring cohorts and retention economics | Renewal cohorts and pending decisions are easy to misread; expose eligibility, pipeline and retention economics. | Lease expirations, renewal offers/responses, executed renewal and move-out | Leasing operations + Property operations; Finance validates economics | Eligible beds, offers, response, renewal conversion and retention yield | Renewal cohort/pipeline/retention service | Property/region; identity minimized and restricted | Daily or source-supported; cohort maturity visible | Pending is not declined; immature cohort is provisional | Offer overrides, definitions, exports and personal-data access | Eligibility, transfer, cohort maturity and late-event tests | renewal_cohort_opened, renewal_exception_reviewed |
| REN-006 | Should | Model renewal offer/rent-change scenarios with explicit assumptions. | P05–P08; rollups P01–P04 | Manage expiring cohorts and retention economics | Renewal cohorts and pending decisions are easy to misread; expose eligibility, pipeline and retention economics. | Lease expirations, renewal offers/responses, executed renewal and move-out | Leasing operations + Property operations; Finance validates economics | Eligible beds, offers, response, renewal conversion and retention yield | Renewal cohort/pipeline/retention service | Property/region; identity minimized and restricted | Daily or source-supported; cohort maturity visible | Pending is not declined; immature cohort is provisional | Offer overrides, definitions, exports and personal-data access | Eligibility, transfer, cohort maturity and late-event tests | renewal_cohort_opened, renewal_exception_reviewed |
| REN-007 | Should | Detect unusual churn or renewal decline by cohort. | P05–P08; rollups P01–P04 | Manage expiring cohorts and retention economics | Renewal cohorts and pending decisions are easy to misread; expose eligibility, pipeline and retention economics. | Lease expirations, renewal offers/responses, executed renewal and move-out | Leasing operations + Property operations; Finance validates economics | Eligible beds, offers, response, renewal conversion and retention yield | Renewal cohort/pipeline/retention service | Property/region; identity minimized and restricted | Daily or source-supported; cohort maturity visible | Pending is not declined; immature cohort is provisional | Offer overrides, definitions, exports and personal-data access | Eligibility, transfer, cohort maturity and late-event tests | renewal_cohort_opened, renewal_exception_reviewed |
| REN-008 | Bonus | Provide explainable propensity indicators from permitted data; require human review and prohibit unlawful discriminatory use. | P05–P08; rollups P01–P04 | Manage expiring cohorts and retention economics | Renewal cohorts and pending decisions are easy to misread; expose eligibility, pipeline and retention economics. | Lease expirations, renewal offers/responses, executed renewal and move-out | Leasing operations + Property operations; Finance validates economics | Eligible beds, offers, response, renewal conversion and retention yield | Renewal cohort/pipeline/retention service | Property/region; identity minimized and restricted | Daily or source-supported; cohort maturity visible | Pending is not declined; immature cohort is provisional | Offer overrides, definitions, exports and personal-data access | Eligibility, transfer, cohort maturity and late-event tests | renewal_cohort_opened, renewal_exception_reviewed |
| REV-001 | Must | Separate gross potential rent, contracted rent, concessions, net/effective rent and recognized revenue. | P03–P06, P08; summaries P01/P04/P05 | Connect contracted/recognized revenue to collectible cash | Contracted rent, revenue and cash are conflated; separate revenue lifecycle stages and expose collection risk. | GL/ERP, AR subledger, PMS charges/credits and collection status | Controller/AR + Property Finance (proposed) | Effective rent, recognized revenue, AR aging, collections, bad debt | Revenue/receivable/collection services | Finance scope; personal account detail only for authorized roles | GL/AR posting and close cadence; source timestamp shown | Separate posted/pending/estimated/missing; never infer cash received | AR detail, exports, write-offs and adjustments | GL reconciliation, sign conventions, aging and cut-off tests | revenue_view_opened, aging_bucket_selected, transaction_drilldown |
| REV-002 | Must | Track receivables, collections, delinquency and aging at authorized aggregate/detail levels. | P03–P06, P08; summaries P01/P04/P05 | Connect contracted/recognized revenue to collectible cash | Contracted rent, revenue and cash are conflated; separate revenue lifecycle stages and expose collection risk. | GL/ERP, AR subledger, PMS charges/credits and collection status | Controller/AR + Property Finance (proposed) | Effective rent, recognized revenue, AR aging, collections, bad debt | Revenue/receivable/collection services | Finance scope; personal account detail only for authorized roles | GL/AR posting and close cadence; source timestamp shown | Separate posted/pending/estimated/missing; never infer cash received | AR detail, exports, write-offs and adjustments | GL reconciliation, sign conventions, aging and cut-off tests | revenue_view_opened, aging_bucket_selected, transaction_drilldown |
| REV-003 | Must | Compare collection performance with budget, prior period and trend. | P03–P06, P08; summaries P01/P04/P05 | Connect contracted/recognized revenue to collectible cash | Contracted rent, revenue and cash are conflated; separate revenue lifecycle stages and expose collection risk. | GL/ERP, AR subledger, PMS charges/credits and collection status | Controller/AR + Property Finance (proposed) | Effective rent, recognized revenue, AR aging, collections, bad debt | Revenue/receivable/collection services | Finance scope; personal account detail only for authorized roles | GL/AR posting and close cadence; source timestamp shown | Separate posted/pending/estimated/missing; never infer cash received | AR detail, exports, write-offs and adjustments | GL reconciliation, sign conventions, aging and cut-off tests | revenue_view_opened, aging_bucket_selected, transaction_drilldown |
| REV-004 | Must | Link revenue variance to occupancy, rate, concessions, bad debt and timing where available. | P03–P06, P08; summaries P01/P04/P05 | Connect contracted/recognized revenue to collectible cash | Contracted rent, revenue and cash are conflated; separate revenue lifecycle stages and expose collection risk. | GL/ERP, AR subledger, PMS charges/credits and collection status | Controller/AR + Property Finance (proposed) | Effective rent, recognized revenue, AR aging, collections, bad debt | Revenue/receivable/collection services | Finance scope; personal account detail only for authorized roles | GL/AR posting and close cadence; source timestamp shown | Separate posted/pending/estimated/missing; never infer cash received | AR detail, exports, write-offs and adjustments | GL reconciliation, sign conventions, aging and cut-off tests | revenue_view_opened, aging_bucket_selected, transaction_drilldown |
| REV-005 | Should | Forecast cash collections using approved history and source status. | P03–P06, P08; summaries P01/P04/P05 | Connect contracted/recognized revenue to collectible cash | Contracted rent, revenue and cash are conflated; separate revenue lifecycle stages and expose collection risk. | GL/ERP, AR subledger, PMS charges/credits and collection status | Controller/AR + Property Finance (proposed) | Effective rent, recognized revenue, AR aging, collections, bad debt | Revenue/receivable/collection services | Finance scope; personal account detail only for authorized roles | GL/AR posting and close cadence; source timestamp shown | Separate posted/pending/estimated/missing; never infer cash received | AR detail, exports, write-offs and adjustments | GL reconciliation, sign conventions, aging and cut-off tests | revenue_view_opened, aging_bucket_selected, transaction_drilldown |
| REV-006 | Should | Identify unusual write-offs, credits, discounts or revenue adjustments for review. | P03–P06, P08; summaries P01/P04/P05 | Connect contracted/recognized revenue to collectible cash | Contracted rent, revenue and cash are conflated; separate revenue lifecycle stages and expose collection risk. | GL/ERP, AR subledger, PMS charges/credits and collection status | Controller/AR + Property Finance (proposed) | Effective rent, recognized revenue, AR aging, collections, bad debt | Revenue/receivable/collection services | Finance scope; personal account detail only for authorized roles | GL/AR posting and close cadence; source timestamp shown | Separate posted/pending/estimated/missing; never infer cash received | AR detail, exports, write-offs and adjustments | GL reconciliation, sign conventions, aging and cut-off tests | revenue_view_opened, aging_bucket_selected, transaction_drilldown |
| REV-007 | Should | Track other property income and ancillary revenue where relevant. | P03–P06, P08; summaries P01/P04/P05 | Connect contracted/recognized revenue to collectible cash | Contracted rent, revenue and cash are conflated; separate revenue lifecycle stages and expose collection risk. | GL/ERP, AR subledger, PMS charges/credits and collection status | Controller/AR + Property Finance (proposed) | Effective rent, recognized revenue, AR aging, collections, bad debt | Revenue/receivable/collection services | Finance scope; personal account detail only for authorized roles | GL/AR posting and close cadence; source timestamp shown | Separate posted/pending/estimated/missing; never infer cash received | AR detail, exports, write-offs and adjustments | GL reconciliation, sign conventions, aging and cut-off tests | revenue_view_opened, aging_bucket_selected, transaction_drilldown |
| REV-008 | Bonus | Rank potential revenue leakage anomalies for source transaction review. | P03–P06, P08; summaries P01/P04/P05 | Connect contracted/recognized revenue to collectible cash | Contracted rent, revenue and cash are conflated; separate revenue lifecycle stages and expose collection risk. | GL/ERP, AR subledger, PMS charges/credits and collection status | Controller/AR + Property Finance (proposed) | Effective rent, recognized revenue, AR aging, collections, bad debt | Revenue/receivable/collection services | Finance scope; personal account detail only for authorized roles | GL/AR posting and close cadence; source timestamp shown | Separate posted/pending/estimated/missing; never infer cash received | AR detail, exports, write-offs and adjustments | GL reconciliation, sign conventions, aging and cut-off tests | revenue_view_opened, aging_bucket_selected, transaction_drilldown |
| FIN-001 | Must | Support actual, budget, forecast, prior-year and underwriting comparison bases. | P01–P05, P13/P14 selectively | Explain actual/budget/forecast/committed and material variances | Finance data are manually reconciled and variances unexplained; create controlled, versioned statements and driver bridges. | GL/ERP, approved budgets, forecast versions, AP/AR, mappings | CFO/Controller/FP&A (proposed) | Revenue, OpEx, NOI, margin, variance, forecast error, close status | P&L/variance/budget/forecast/close services | Property/entity/fund; transaction detail restricted to finance roles | Actuals show posting/close status; budget/forecast versioned | Never blend posted/unposted or actual/commitments without labels | Mapping, budget, forecast, close, export and approval events | Debit/credit, cross-foot, entity consolidation, restatement tests | financial_view_opened, variance_drilldown, forecast_version_selected |
| FIN-002 | Must | Maintain approved account-to-management-report mappings. | P01–P05, P13/P14 selectively | Explain actual/budget/forecast/committed and material variances | Finance data are manually reconciled and variances unexplained; create controlled, versioned statements and driver bridges. | GL/ERP, approved budgets, forecast versions, AP/AR, mappings | CFO/Controller/FP&A (proposed) | Revenue, OpEx, NOI, margin, variance, forecast error, close status | P&L/variance/budget/forecast/close services | Property/entity/fund; transaction detail restricted to finance roles | Actuals show posting/close status; budget/forecast versioned | Never blend posted/unposted or actual/commitments without labels | Mapping, budget, forecast, close, export and approval events | Debit/credit, cross-foot, entity consolidation, restatement tests | financial_view_opened, variance_drilldown, forecast_version_selected |
| FIN-003 | Must | Report property, region, entity and consolidated P&L at authorized levels. | P01–P05, P13/P14 selectively | Explain actual/budget/forecast/committed and material variances | Finance data are manually reconciled and variances unexplained; create controlled, versioned statements and driver bridges. | GL/ERP, approved budgets, forecast versions, AP/AR, mappings | CFO/Controller/FP&A (proposed) | Revenue, OpEx, NOI, margin, variance, forecast error, close status | P&L/variance/budget/forecast/close services | Property/entity/fund; transaction detail restricted to finance roles | Actuals show posting/close status; budget/forecast versioned | Never blend posted/unposted or actual/commitments without labels | Mapping, budget, forecast, close, export and approval events | Debit/credit, cross-foot, entity consolidation, restatement tests | financial_view_opened, variance_drilldown, forecast_version_selected |
| FIN-004 | Must | Provide revenue, expense, NOI and margin bridges with drill-down. | P01–P05, P13/P14 selectively | Explain actual/budget/forecast/committed and material variances | Finance data are manually reconciled and variances unexplained; create controlled, versioned statements and driver bridges. | GL/ERP, approved budgets, forecast versions, AP/AR, mappings | CFO/Controller/FP&A (proposed) | Revenue, OpEx, NOI, margin, variance, forecast error, close status | P&L/variance/budget/forecast/close services | Property/entity/fund; transaction detail restricted to finance roles | Actuals show posting/close status; budget/forecast versioned | Never blend posted/unposted or actual/commitments without labels | Mapping, budget, forecast, close, export and approval events | Debit/credit, cross-foot, entity consolidation, restatement tests | financial_view_opened, variance_drilldown, forecast_version_selected |
| FIN-005 | Must | Distinguish posted actuals, accruals, commitments, estimates and forecast amounts. | P01–P05, P13/P14 selectively | Explain actual/budget/forecast/committed and material variances | Finance data are manually reconciled and variances unexplained; create controlled, versioned statements and driver bridges. | GL/ERP, approved budgets, forecast versions, AP/AR, mappings | CFO/Controller/FP&A (proposed) | Revenue, OpEx, NOI, margin, variance, forecast error, close status | P&L/variance/budget/forecast/close services | Property/entity/fund; transaction detail restricted to finance roles | Actuals show posting/close status; budget/forecast versioned | Never blend posted/unposted or actual/commitments without labels | Mapping, budget, forecast, close, export and approval events | Debit/credit, cross-foot, entity consolidation, restatement tests | financial_view_opened, variance_drilldown, forecast_version_selected |
| FIN-006 | Must | Support monthly close workflow status, reconciliation exceptions and report sign-off. | P01–P05, P13/P14 selectively | Explain actual/budget/forecast/committed and material variances | Finance data are manually reconciled and variances unexplained; create controlled, versioned statements and driver bridges. | GL/ERP, approved budgets, forecast versions, AP/AR, mappings | CFO/Controller/FP&A (proposed) | Revenue, OpEx, NOI, margin, variance, forecast error, close status | P&L/variance/budget/forecast/close services | Property/entity/fund; transaction detail restricted to finance roles | Actuals show posting/close status; budget/forecast versioned | Never blend posted/unposted or actual/commitments without labels | Mapping, budget, forecast, close, export and approval events | Debit/credit, cross-foot, entity consolidation, restatement tests | financial_view_opened, variance_drilldown, forecast_version_selected |
| FIN-007 | Must | Retain versioned budgets and forecasts with owner, timestamp and assumptions. | P01–P05, P13/P14 selectively | Explain actual/budget/forecast/committed and material variances | Finance data are manually reconciled and variances unexplained; create controlled, versioned statements and driver bridges. | GL/ERP, approved budgets, forecast versions, AP/AR, mappings | CFO/Controller/FP&A (proposed) | Revenue, OpEx, NOI, margin, variance, forecast error, close status | P&L/variance/budget/forecast/close services | Property/entity/fund; transaction detail restricted to finance roles | Actuals show posting/close status; budget/forecast versioned | Never blend posted/unposted or actual/commitments without labels | Mapping, budget, forecast, close, export and approval events | Debit/credit, cross-foot, entity consolidation, restatement tests | financial_view_opened, variance_drilldown, forecast_version_selected |
| FIN-008 | Must | Support controlled financial exports with period, filters, version and source metadata. | P01–P05, P13/P14 selectively | Explain actual/budget/forecast/committed and material variances | Finance data are manually reconciled and variances unexplained; create controlled, versioned statements and driver bridges. | GL/ERP, approved budgets, forecast versions, AP/AR, mappings | CFO/Controller/FP&A (proposed) | Revenue, OpEx, NOI, margin, variance, forecast error, close status | P&L/variance/budget/forecast/close services | Property/entity/fund; transaction detail restricted to finance roles | Actuals show posting/close status; budget/forecast versioned | Never blend posted/unposted or actual/commitments without labels | Mapping, budget, forecast, close, export and approval events | Debit/credit, cross-foot, entity consolidation, restatement tests | financial_view_opened, variance_drilldown, forecast_version_selected |
| FIN-009 | Should | Support rolling forecasts by revenue and cost driver. | P01–P05, P13/P14 selectively | Explain actual/budget/forecast/committed and material variances | Finance data are manually reconciled and variances unexplained; create controlled, versioned statements and driver bridges. | GL/ERP, approved budgets, forecast versions, AP/AR, mappings | CFO/Controller/FP&A (proposed) | Revenue, OpEx, NOI, margin, variance, forecast error, close status | P&L/variance/budget/forecast/close services | Property/entity/fund; transaction detail restricted to finance roles | Actuals show posting/close status; budget/forecast versioned | Never blend posted/unposted or actual/commitments without labels | Mapping, budget, forecast, close, export and approval events | Debit/credit, cross-foot, entity consolidation, restatement tests | financial_view_opened, variance_drilldown, forecast_version_selected |
| FIN-010 | Should | Support scenario comparison across rent, occupancy, concessions, payroll, utilities, taxes, insurance, repairs and capex. | P01–P05, P13/P14 selectively | Explain actual/budget/forecast/committed and material variances | Finance data are manually reconciled and variances unexplained; create controlled, versioned statements and driver bridges. | GL/ERP, approved budgets, forecast versions, AP/AR, mappings | CFO/Controller/FP&A (proposed) | Revenue, OpEx, NOI, margin, variance, forecast error, close status | P&L/variance/budget/forecast/close services | Property/entity/fund; transaction detail restricted to finance roles | Actuals show posting/close status; budget/forecast versioned | Never blend posted/unposted or actual/commitments without labels | Mapping, budget, forecast, close, export and approval events | Debit/credit, cross-foot, entity consolidation, restatement tests | financial_view_opened, variance_drilldown, forecast_version_selected |
| FIN-011 | Should | Forecast financial outcomes based on approved operational assumptions. | P01–P05, P13/P14 selectively | Explain actual/budget/forecast/committed and material variances | Finance data are manually reconciled and variances unexplained; create controlled, versioned statements and driver bridges. | GL/ERP, approved budgets, forecast versions, AP/AR, mappings | CFO/Controller/FP&A (proposed) | Revenue, OpEx, NOI, margin, variance, forecast error, close status | P&L/variance/budget/forecast/close services | Property/entity/fund; transaction detail restricted to finance roles | Actuals show posting/close status; budget/forecast versioned | Never blend posted/unposted or actual/commitments without labels | Mapping, budget, forecast, close, export and approval events | Debit/credit, cross-foot, entity consolidation, restatement tests | financial_view_opened, variance_drilldown, forecast_version_selected |
| FIN-012 | Should | Provide cash flow, working capital and commitment visibility where source data permit. | P01–P05, P13/P14 selectively | Explain actual/budget/forecast/committed and material variances | Finance data are manually reconciled and variances unexplained; create controlled, versioned statements and driver bridges. | GL/ERP, approved budgets, forecast versions, AP/AR, mappings | CFO/Controller/FP&A (proposed) | Revenue, OpEx, NOI, margin, variance, forecast error, close status | P&L/variance/budget/forecast/close services | Property/entity/fund; transaction detail restricted to finance roles | Actuals show posting/close status; budget/forecast versioned | Never blend posted/unposted or actual/commitments without labels | Mapping, budget, forecast, close, export and approval events | Debit/credit, cross-foot, entity consolidation, restatement tests | financial_view_opened, variance_drilldown, forecast_version_selected |
| FIN-013 | Should | Track forecast accuracy and variance by property, account and horizon. | P01–P05, P13/P14 selectively | Explain actual/budget/forecast/committed and material variances | Finance data are manually reconciled and variances unexplained; create controlled, versioned statements and driver bridges. | GL/ERP, approved budgets, forecast versions, AP/AR, mappings | CFO/Controller/FP&A (proposed) | Revenue, OpEx, NOI, margin, variance, forecast error, close status | P&L/variance/budget/forecast/close services | Property/entity/fund; transaction detail restricted to finance roles | Actuals show posting/close status; budget/forecast versioned | Never blend posted/unposted or actual/commitments without labels | Mapping, budget, forecast, close, export and approval events | Debit/credit, cross-foot, entity consolidation, restatement tests | financial_view_opened, variance_drilldown, forecast_version_selected |
| FIN-014 | Bonus | AI-assisted commentary drafting and variance triage, with finance validation. | P01–P05, P13/P14 selectively | Explain actual/budget/forecast/committed and material variances | Finance data are manually reconciled and variances unexplained; create controlled, versioned statements and driver bridges. | GL/ERP, approved budgets, forecast versions, AP/AR, mappings | CFO/Controller/FP&A (proposed) | Revenue, OpEx, NOI, margin, variance, forecast error, close status | P&L/variance/budget/forecast/close services | Property/entity/fund; transaction detail restricted to finance roles | Actuals show posting/close status; budget/forecast versioned | Never blend posted/unposted or actual/commitments without labels | Mapping, budget, forecast, close, export and approval events | Debit/credit, cross-foot, entity consolidation, restatement tests | financial_view_opened, variance_drilldown, forecast_version_selected |
| EXP-001 | Must | Report spend by property, account, category, vendor, period and budget. | P03–P06, P11–P13 | Identify overspend, controllable cost and vendor risk | Actual, committed and forecast spend are fragmented; identify controllable cost variance and normalized drivers. | GL/AP, purchase orders, commitments, vendor and utility sources | Finance + Procurement + budget owner (proposed) | Actual spend, open commitments, forecast, cost/bed, vendor concentration | Expense/vendor/commitment services | Property/entity scope; invoice/contract detail by role; exclude bank details | Actuals follow AP/GL; commitments follow procurement cadence | Keep actual/commitment separate; unmapped categories quarantined | Vendor/invoice/PO drilldown and classification changes | AP/GL reconciliation, commitment overlap, normalization tests | expense_view_opened, vendor_drilldown, spend_anomaly_reviewed |
| EXP-002 | Must | Distinguish actual spend, open commitments, approved purchase orders and forecast. | P03–P06, P11–P13 | Identify overspend, controllable cost and vendor risk | Actual, committed and forecast spend are fragmented; identify controllable cost variance and normalized drivers. | GL/AP, purchase orders, commitments, vendor and utility sources | Finance + Procurement + budget owner (proposed) | Actual spend, open commitments, forecast, cost/bed, vendor concentration | Expense/vendor/commitment services | Property/entity scope; invoice/contract detail by role; exclude bank details | Actuals follow AP/GL; commitments follow procurement cadence | Keep actual/commitment separate; unmapped categories quarantined | Vendor/invoice/PO drilldown and classification changes | AP/GL reconciliation, commitment overlap, normalization tests | expense_view_opened, vendor_drilldown, spend_anomaly_reviewed |
| EXP-003 | Must | Identify material and unusual variances using policy thresholds. | P03–P06, P11–P13 | Identify overspend, controllable cost and vendor risk | Actual, committed and forecast spend are fragmented; identify controllable cost variance and normalized drivers. | GL/AP, purchase orders, commitments, vendor and utility sources | Finance + Procurement + budget owner (proposed) | Actual spend, open commitments, forecast, cost/bed, vendor concentration | Expense/vendor/commitment services | Property/entity scope; invoice/contract detail by role; exclude bank details | Actuals follow AP/GL; commitments follow procurement cadence | Keep actual/commitment separate; unmapped categories quarantined | Vendor/invoice/PO drilldown and classification changes | AP/GL reconciliation, commitment overlap, normalization tests | expense_view_opened, vendor_drilldown, spend_anomaly_reviewed |
| EXP-004 | Must | Provide unit/bed/occupied-bed denominators for relevant expenses. | P03–P06, P11–P13 | Identify overspend, controllable cost and vendor risk | Actual, committed and forecast spend are fragmented; identify controllable cost variance and normalized drivers. | GL/AP, purchase orders, commitments, vendor and utility sources | Finance + Procurement + budget owner (proposed) | Actual spend, open commitments, forecast, cost/bed, vendor concentration | Expense/vendor/commitment services | Property/entity scope; invoice/contract detail by role; exclude bank details | Actuals follow AP/GL; commitments follow procurement cadence | Keep actual/commitment separate; unmapped categories quarantined | Vendor/invoice/PO drilldown and classification changes | AP/GL reconciliation, commitment overlap, normalization tests | expense_view_opened, vendor_drilldown, spend_anomaly_reviewed |
| EXP-005 | Should | Benchmark cost by property cohort and normalized characteristics. | P03–P06, P11–P13 | Identify overspend, controllable cost and vendor risk | Actual, committed and forecast spend are fragmented; identify controllable cost variance and normalized drivers. | GL/AP, purchase orders, commitments, vendor and utility sources | Finance + Procurement + budget owner (proposed) | Actual spend, open commitments, forecast, cost/bed, vendor concentration | Expense/vendor/commitment services | Property/entity scope; invoice/contract detail by role; exclude bank details | Actuals follow AP/GL; commitments follow procurement cadence | Keep actual/commitment separate; unmapped categories quarantined | Vendor/invoice/PO drilldown and classification changes | AP/GL reconciliation, commitment overlap, normalization tests | expense_view_opened, vendor_drilldown, spend_anomaly_reviewed |
| EXP-006 | Should | Monitor vendor concentration, contract expiries and service performance. | P03–P06, P11–P13 | Identify overspend, controllable cost and vendor risk | Actual, committed and forecast spend are fragmented; identify controllable cost variance and normalized drivers. | GL/AP, purchase orders, commitments, vendor and utility sources | Finance + Procurement + budget owner (proposed) | Actual spend, open commitments, forecast, cost/bed, vendor concentration | Expense/vendor/commitment services | Property/entity scope; invoice/contract detail by role; exclude bank details | Actuals follow AP/GL; commitments follow procurement cadence | Keep actual/commitment separate; unmapped categories quarantined | Vendor/invoice/PO drilldown and classification changes | AP/GL reconciliation, commitment overlap, normalization tests | expense_view_opened, vendor_drilldown, spend_anomaly_reviewed |
| EXP-007 | Should | Identify duplicate, split or off-contract spend patterns for review. | P03–P06, P11–P13 | Identify overspend, controllable cost and vendor risk | Actual, committed and forecast spend are fragmented; identify controllable cost variance and normalized drivers. | GL/AP, purchase orders, commitments, vendor and utility sources | Finance + Procurement + budget owner (proposed) | Actual spend, open commitments, forecast, cost/bed, vendor concentration | Expense/vendor/commitment services | Property/entity scope; invoice/contract detail by role; exclude bank details | Actuals follow AP/GL; commitments follow procurement cadence | Keep actual/commitment separate; unmapped categories quarantined | Vendor/invoice/PO drilldown and classification changes | AP/GL reconciliation, commitment overlap, normalization tests | expense_view_opened, vendor_drilldown, spend_anomaly_reviewed |
| EXP-008 | Should | Analyze utilities by consumption, occupancy, weather and property characteristics. | P03–P06, P11–P13 | Identify overspend, controllable cost and vendor risk | Actual, committed and forecast spend are fragmented; identify controllable cost variance and normalized drivers. | GL/AP, purchase orders, commitments, vendor and utility sources | Finance + Procurement + budget owner (proposed) | Actual spend, open commitments, forecast, cost/bed, vendor concentration | Expense/vendor/commitment services | Property/entity scope; invoice/contract detail by role; exclude bank details | Actuals follow AP/GL; commitments follow procurement cadence | Keep actual/commitment separate; unmapped categories quarantined | Vendor/invoice/PO drilldown and classification changes | AP/GL reconciliation, commitment overlap, normalization tests | expense_view_opened, vendor_drilldown, spend_anomaly_reviewed |
| EXP-009 | Should | Track cost-savings initiatives and realized results. | P03–P06, P11–P13 | Identify overspend, controllable cost and vendor risk | Actual, committed and forecast spend are fragmented; identify controllable cost variance and normalized drivers. | GL/AP, purchase orders, commitments, vendor and utility sources | Finance + Procurement + budget owner (proposed) | Actual spend, open commitments, forecast, cost/bed, vendor concentration | Expense/vendor/commitment services | Property/entity scope; invoice/contract detail by role; exclude bank details | Actuals follow AP/GL; commitments follow procurement cadence | Keep actual/commitment separate; unmapped categories quarantined | Vendor/invoice/PO drilldown and classification changes | AP/GL reconciliation, commitment overlap, normalization tests | expense_view_opened, vendor_drilldown, spend_anomaly_reviewed |
| EXP-010 | Bonus | AI-assisted invoice/description categorization and spend anomaly explanation with review controls. | P03–P06, P11–P13 | Identify overspend, controllable cost and vendor risk | Actual, committed and forecast spend are fragmented; identify controllable cost variance and normalized drivers. | GL/AP, purchase orders, commitments, vendor and utility sources | Finance + Procurement + budget owner (proposed) | Actual spend, open commitments, forecast, cost/bed, vendor concentration | Expense/vendor/commitment services | Property/entity scope; invoice/contract detail by role; exclude bank details | Actuals follow AP/GL; commitments follow procurement cadence | Keep actual/commitment separate; unmapped categories quarantined | Vendor/invoice/PO drilldown and classification changes | AP/GL reconciliation, commitment overlap, normalization tests | expense_view_opened, vendor_drilldown, spend_anomaly_reviewed |
| MNT-001 | Must | Report work orders by age, category, priority, property and status. | P06, P11, P02/P05; selected P04 | Protect safety, service, turn readiness and occupancy | Maintenance backlog and readiness are disconnected from leasing/occupancy; prioritize safety, service and turns. | Maintenance platform, PMS turn/move-out, inspections and vendor tasks | Facilities + Property operations (proposed) | Backlog age, response/resolution SLA, preventive completion, make-ready days | Work-order/turn/asset condition services | Assigned property/region; incident details restricted | Daily/event-driven if source supports; last sync shown | Safety critical never hidden; stale queue directs to source system | Priority/status/closure/reassignment and incident access | SLA clock, paused time, duplicate order and criticality tests | maintenance_queue_opened, turn_delay_reviewed, action_assigned |
| MNT-002 | Must | Measure response and resolution times against configured SLAs. | P06, P11, P02/P05; selected P04 | Protect safety, service, turn readiness and occupancy | Maintenance backlog and readiness are disconnected from leasing/occupancy; prioritize safety, service and turns. | Maintenance platform, PMS turn/move-out, inspections and vendor tasks | Facilities + Property operations (proposed) | Backlog age, response/resolution SLA, preventive completion, make-ready days | Work-order/turn/asset condition services | Assigned property/region; incident details restricted | Daily/event-driven if source supports; last sync shown | Safety critical never hidden; stale queue directs to source system | Priority/status/closure/reassignment and incident access | SLA clock, paused time, duplicate order and criticality tests | maintenance_queue_opened, turn_delay_reviewed, action_assigned |
| MNT-003 | Must | Track preventive maintenance completion and overdue work. | P06, P11, P02/P05; selected P04 | Protect safety, service, turn readiness and occupancy | Maintenance backlog and readiness are disconnected from leasing/occupancy; prioritize safety, service and turns. | Maintenance platform, PMS turn/move-out, inspections and vendor tasks | Facilities + Property operations (proposed) | Backlog age, response/resolution SLA, preventive completion, make-ready days | Work-order/turn/asset condition services | Assigned property/region; incident details restricted | Daily/event-driven if source supports; last sync shown | Safety critical never hidden; stale queue directs to source system | Priority/status/closure/reassignment and incident access | SLA clock, paused time, duplicate order and criticality tests | maintenance_queue_opened, turn_delay_reviewed, action_assigned |
| MNT-004 | Must | Link make-ready milestones to expected availability and move-in dates. | P06, P11, P02/P05; selected P04 | Protect safety, service, turn readiness and occupancy | Maintenance backlog and readiness are disconnected from leasing/occupancy; prioritize safety, service and turns. | Maintenance platform, PMS turn/move-out, inspections and vendor tasks | Facilities + Property operations (proposed) | Backlog age, response/resolution SLA, preventive completion, make-ready days | Work-order/turn/asset condition services | Assigned property/region; incident details restricted | Daily/event-driven if source supports; last sync shown | Safety critical never hidden; stale queue directs to source system | Priority/status/closure/reassignment and incident access | SLA clock, paused time, duplicate order and criticality tests | maintenance_queue_opened, turn_delay_reviewed, action_assigned |
| MNT-005 | Must | Identify safety-critical or resident-impacting work separately. | P06, P11, P02/P05; selected P04 | Protect safety, service, turn readiness and occupancy | Maintenance backlog and readiness are disconnected from leasing/occupancy; prioritize safety, service and turns. | Maintenance platform, PMS turn/move-out, inspections and vendor tasks | Facilities + Property operations (proposed) | Backlog age, response/resolution SLA, preventive completion, make-ready days | Work-order/turn/asset condition services | Assigned property/region; incident details restricted | Daily/event-driven if source supports; last sync shown | Safety critical never hidden; stale queue directs to source system | Priority/status/closure/reassignment and incident access | SLA clock, paused time, duplicate order and criticality tests | maintenance_queue_opened, turn_delay_reviewed, action_assigned |
| MNT-006 | Should | Track repeat failures by asset, system, room type and vendor. | P06, P11, P02/P05; selected P04 | Protect safety, service, turn readiness and occupancy | Maintenance backlog and readiness are disconnected from leasing/occupancy; prioritize safety, service and turns. | Maintenance platform, PMS turn/move-out, inspections and vendor tasks | Facilities + Property operations (proposed) | Backlog age, response/resolution SLA, preventive completion, make-ready days | Work-order/turn/asset condition services | Assigned property/region; incident details restricted | Daily/event-driven if source supports; last sync shown | Safety critical never hidden; stale queue directs to source system | Priority/status/closure/reassignment and incident access | SLA clock, paused time, duplicate order and criticality tests | maintenance_queue_opened, turn_delay_reviewed, action_assigned |
| MNT-007 | Should | Analyze maintenance cost, labor, materials and vendor spend per bed/property. | P06, P11, P02/P05; selected P04 | Protect safety, service, turn readiness and occupancy | Maintenance backlog and readiness are disconnected from leasing/occupancy; prioritize safety, service and turns. | Maintenance platform, PMS turn/move-out, inspections and vendor tasks | Facilities + Property operations (proposed) | Backlog age, response/resolution SLA, preventive completion, make-ready days | Work-order/turn/asset condition services | Assigned property/region; incident details restricted | Daily/event-driven if source supports; last sync shown | Safety critical never hidden; stale queue directs to source system | Priority/status/closure/reassignment and incident access | SLA clock, paused time, duplicate order and criticality tests | maintenance_queue_opened, turn_delay_reviewed, action_assigned |
| MNT-008 | Should | Maintain asset condition and lifecycle replacement indicators. | P06, P11, P02/P05; selected P04 | Protect safety, service, turn readiness and occupancy | Maintenance backlog and readiness are disconnected from leasing/occupancy; prioritize safety, service and turns. | Maintenance platform, PMS turn/move-out, inspections and vendor tasks | Facilities + Property operations (proposed) | Backlog age, response/resolution SLA, preventive completion, make-ready days | Work-order/turn/asset condition services | Assigned property/region; incident details restricted | Daily/event-driven if source supports; last sync shown | Safety critical never hidden; stale queue directs to source system | Priority/status/closure/reassignment and incident access | SLA clock, paused time, duplicate order and criticality tests | maintenance_queue_opened, turn_delay_reviewed, action_assigned |
| MNT-009 | Should | Link maintenance/turn outcomes to vacancy days and service metrics. | P06, P11, P02/P05; selected P04 | Protect safety, service, turn readiness and occupancy | Maintenance backlog and readiness are disconnected from leasing/occupancy; prioritize safety, service and turns. | Maintenance platform, PMS turn/move-out, inspections and vendor tasks | Facilities + Property operations (proposed) | Backlog age, response/resolution SLA, preventive completion, make-ready days | Work-order/turn/asset condition services | Assigned property/region; incident details restricted | Daily/event-driven if source supports; last sync shown | Safety critical never hidden; stale queue directs to source system | Priority/status/closure/reassignment and incident access | SLA clock, paused time, duplicate order and criticality tests | maintenance_queue_opened, turn_delay_reviewed, action_assigned |
| MNT-010 | Bonus | Predict likely repair demand or turn bottlenecks from permitted historical data. | P06, P11, P02/P05; selected P04 | Protect safety, service, turn readiness and occupancy | Maintenance backlog and readiness are disconnected from leasing/occupancy; prioritize safety, service and turns. | Maintenance platform, PMS turn/move-out, inspections and vendor tasks | Facilities + Property operations (proposed) | Backlog age, response/resolution SLA, preventive completion, make-ready days | Work-order/turn/asset condition services | Assigned property/region; incident details restricted | Daily/event-driven if source supports; last sync shown | Safety critical never hidden; stale queue directs to source system | Priority/status/closure/reassignment and incident access | SLA clock, paused time, duplicate order and criticality tests | maintenance_queue_opened, turn_delay_reviewed, action_assigned |
| MKT-001 | Must | Capture or ingest spend, leads and source/channel attribution where available. | P09, P07, P05, P04, P01 | Connect channel spend and market conditions to qualified leases | Spend and leads are weakly connected to signed leases; evaluate channel quality and local demand with attribution caveats. | Marketing/ad platforms, CRM attribution and licensed market data | Marketing + Leasing; external data/license steward (proposed) | Cost per lead/tour/application/lease, attribution, campaign return proxy | Campaign/attribution/market context services | Property/region; licensed datasets purpose-restricted | Source cadence; third-party capture date and license displayed | Unattributed data shown separately; no silent extrapolation | Campaign changes, attribution model and external data imports | Attribution windows, dedupe, cost allocation, license controls | marketing_view_opened, channel_comparison_used |
| MKT-002 | Must | Calculate cost per lead, qualified lead, tour, application and lease with explicit definitions. | P09, P07, P05, P04, P01 | Connect channel spend and market conditions to qualified leases | Spend and leads are weakly connected to signed leases; evaluate channel quality and local demand with attribution caveats. | Marketing/ad platforms, CRM attribution and licensed market data | Marketing + Leasing; external data/license steward (proposed) | Cost per lead/tour/application/lease, attribution, campaign return proxy | Campaign/attribution/market context services | Property/region; licensed datasets purpose-restricted | Source cadence; third-party capture date and license displayed | Unattributed data shown separately; no silent extrapolation | Campaign changes, attribution model and external data imports | Attribution windows, dedupe, cost allocation, license controls | marketing_view_opened, channel_comparison_used |
| MKT-003 | Must | Link campaign outcomes to property inventory and leasing targets. | P09, P07, P05, P04, P01 | Connect channel spend and market conditions to qualified leases | Spend and leads are weakly connected to signed leases; evaluate channel quality and local demand with attribution caveats. | Marketing/ad platforms, CRM attribution and licensed market data | Marketing + Leasing; external data/license steward (proposed) | Cost per lead/tour/application/lease, attribution, campaign return proxy | Campaign/attribution/market context services | Property/region; licensed datasets purpose-restricted | Source cadence; third-party capture date and license displayed | Unattributed data shown separately; no silent extrapolation | Campaign changes, attribution model and external data imports | Attribution windows, dedupe, cost allocation, license controls | marketing_view_opened, channel_comparison_used |
| MKT-004 | Should | Compare campaign/cohort performance across academic cycles. | P09, P07, P05, P04, P01 | Connect channel spend and market conditions to qualified leases | Spend and leads are weakly connected to signed leases; evaluate channel quality and local demand with attribution caveats. | Marketing/ad platforms, CRM attribution and licensed market data | Marketing + Leasing; external data/license steward (proposed) | Cost per lead/tour/application/lease, attribution, campaign return proxy | Campaign/attribution/market context services | Property/region; licensed datasets purpose-restricted | Source cadence; third-party capture date and license displayed | Unattributed data shown separately; no silent extrapolation | Campaign changes, attribution model and external data imports | Attribution windows, dedupe, cost allocation, license controls | marketing_view_opened, channel_comparison_used |
| MKT-005 | Should | Maintain local competitor inventory, pricing and concession observations from permitted sources. | P09, P07, P05, P04, P01 | Connect channel spend and market conditions to qualified leases | Spend and leads are weakly connected to signed leases; evaluate channel quality and local demand with attribution caveats. | Marketing/ad platforms, CRM attribution and licensed market data | Marketing + Leasing; external data/license steward (proposed) | Cost per lead/tour/application/lease, attribution, campaign return proxy | Campaign/attribution/market context services | Property/region; licensed datasets purpose-restricted | Source cadence; third-party capture date and license displayed | Unattributed data shown separately; no silent extrapolation | Campaign changes, attribution model and external data imports | Attribution windows, dedupe, cost allocation, license controls | marketing_view_opened, channel_comparison_used |
| MKT-006 | Should | Integrate university enrollment, housing and local supply indicators where available and licensed. | P09, P07, P05, P04, P01 | Connect channel spend and market conditions to qualified leases | Spend and leads are weakly connected to signed leases; evaluate channel quality and local demand with attribution caveats. | Marketing/ad platforms, CRM attribution and licensed market data | Marketing + Leasing; external data/license steward (proposed) | Cost per lead/tour/application/lease, attribution, campaign return proxy | Campaign/attribution/market context services | Property/region; licensed datasets purpose-restricted | Source cadence; third-party capture date and license displayed | Unattributed data shown separately; no silent extrapolation | Campaign changes, attribution model and external data imports | Attribution windows, dedupe, cost allocation, license controls | marketing_view_opened, channel_comparison_used |
| MKT-007 | Should | Track reputation/review themes only from approved sources with privacy controls. | P09, P07, P05, P04, P01 | Connect channel spend and market conditions to qualified leases | Spend and leads are weakly connected to signed leases; evaluate channel quality and local demand with attribution caveats. | Marketing/ad platforms, CRM attribution and licensed market data | Marketing + Leasing; external data/license steward (proposed) | Cost per lead/tour/application/lease, attribution, campaign return proxy | Campaign/attribution/market context services | Property/region; licensed datasets purpose-restricted | Source cadence; third-party capture date and license displayed | Unattributed data shown separately; no silent extrapolation | Campaign changes, attribution model and external data imports | Attribution windows, dedupe, cost allocation, license controls | marketing_view_opened, channel_comparison_used |
| MKT-008 | Bonus | Build market demand scenarios from external indicators and company leasing history. | P09, P07, P05, P04, P01 | Connect channel spend and market conditions to qualified leases | Spend and leads are weakly connected to signed leases; evaluate channel quality and local demand with attribution caveats. | Marketing/ad platforms, CRM attribution and licensed market data | Marketing + Leasing; external data/license steward (proposed) | Cost per lead/tour/application/lease, attribution, campaign return proxy | Campaign/attribution/market context services | Property/region; licensed datasets purpose-restricted | Source cadence; third-party capture date and license displayed | Unattributed data shown separately; no silent extrapolation | Campaign changes, attribution model and external data imports | Attribution windows, dedupe, cost allocation, license controls | marketing_view_opened, channel_comparison_used |
| AST-001 | Must | Maintain property business plan, approved target and investment baseline. | P01, P03, P04, P13, P14 | Assess asset plan, NOI trajectory and investment assumptions | Operating results are detached from business plan; connect performance, asset strategy and investment assumptions. | Approved underwriting, property P&L, capex, entity and market context | Asset Management + Investment + Finance (proposed) | NOI vs plan, margin, capex outcomes, milestones, valuation inputs | Asset plan/underwriting/scenario services | Asset/fund/entity; investment assumptions highly restricted | Actuals follow close; underwriting and strategy versioned | No output presented as appraisal; stale inputs flagged | Assumption, scenario, plan version and restricted export | Plan baseline, cash flow, sensitivity and entity scope tests | asset_plan_opened, scenario_created, noi_bridge_viewed |
| AST-002 | Must | Compare actual and forecast performance with approved plan and underwriting. | P01, P03, P04, P13, P14 | Assess asset plan, NOI trajectory and investment assumptions | Operating results are detached from business plan; connect performance, asset strategy and investment assumptions. | Approved underwriting, property P&L, capex, entity and market context | Asset Management + Investment + Finance (proposed) | NOI vs plan, margin, capex outcomes, milestones, valuation inputs | Asset plan/underwriting/scenario services | Asset/fund/entity; investment assumptions highly restricted | Actuals follow close; underwriting and strategy versioned | No output presented as appraisal; stale inputs flagged | Assumption, scenario, plan version and restricted export | Plan baseline, cash flow, sensitivity and entity scope tests | asset_plan_opened, scenario_created, noi_bridge_viewed |
| AST-003 | Must | Provide NOI driver bridge and multi-period trend. | P01, P03, P04, P13, P14 | Assess asset plan, NOI trajectory and investment assumptions | Operating results are detached from business plan; connect performance, asset strategy and investment assumptions. | Approved underwriting, property P&L, capex, entity and market context | Asset Management + Investment + Finance (proposed) | NOI vs plan, margin, capex outcomes, milestones, valuation inputs | Asset plan/underwriting/scenario services | Asset/fund/entity; investment assumptions highly restricted | Actuals follow close; underwriting and strategy versioned | No output presented as appraisal; stale inputs flagged | Assumption, scenario, plan version and restricted export | Plan baseline, cash flow, sensitivity and entity scope tests | asset_plan_opened, scenario_created, noi_bridge_viewed |
| AST-004 | Should | Maintain approved asset strategies, initiatives, milestones and expected outcomes. | P01, P03, P04, P13, P14 | Assess asset plan, NOI trajectory and investment assumptions | Operating results are detached from business plan; connect performance, asset strategy and investment assumptions. | Approved underwriting, property P&L, capex, entity and market context | Asset Management + Investment + Finance (proposed) | NOI vs plan, margin, capex outcomes, milestones, valuation inputs | Asset plan/underwriting/scenario services | Asset/fund/entity; investment assumptions highly restricted | Actuals follow close; underwriting and strategy versioned | No output presented as appraisal; stale inputs flagged | Assumption, scenario, plan version and restricted export | Plan baseline, cash flow, sensitivity and entity scope tests | asset_plan_opened, scenario_created, noi_bridge_viewed |
| AST-005 | Should | Support capex evaluation, payback/return scenarios and post-investment review. | P01, P03, P04, P13, P14 | Assess asset plan, NOI trajectory and investment assumptions | Operating results are detached from business plan; connect performance, asset strategy and investment assumptions. | Approved underwriting, property P&L, capex, entity and market context | Asset Management + Investment + Finance (proposed) | NOI vs plan, margin, capex outcomes, milestones, valuation inputs | Asset plan/underwriting/scenario services | Asset/fund/entity; investment assumptions highly restricted | Actuals follow close; underwriting and strategy versioned | No output presented as appraisal; stale inputs flagged | Assumption, scenario, plan version and restricted export | Plan baseline, cash flow, sensitivity and entity scope tests | asset_plan_opened, scenario_created, noi_bridge_viewed |
| AST-006 | Should | Support valuation sensitivity using authorized assumptions and explicit limitations. | P01, P03, P04, P13, P14 | Assess asset plan, NOI trajectory and investment assumptions | Operating results are detached from business plan; connect performance, asset strategy and investment assumptions. | Approved underwriting, property P&L, capex, entity and market context | Asset Management + Investment + Finance (proposed) | NOI vs plan, margin, capex outcomes, milestones, valuation inputs | Asset plan/underwriting/scenario services | Asset/fund/entity; investment assumptions highly restricted | Actuals follow close; underwriting and strategy versioned | No output presented as appraisal; stale inputs flagged | Assumption, scenario, plan version and restricted export | Plan baseline, cash flow, sensitivity and entity scope tests | asset_plan_opened, scenario_created, noi_bridge_viewed |
| AST-007 | Should | Support hold/sell/refinance scenario data preparation where permitted. | P01, P03, P04, P13, P14 | Assess asset plan, NOI trajectory and investment assumptions | Operating results are detached from business plan; connect performance, asset strategy and investment assumptions. | Approved underwriting, property P&L, capex, entity and market context | Asset Management + Investment + Finance (proposed) | NOI vs plan, margin, capex outcomes, milestones, valuation inputs | Asset plan/underwriting/scenario services | Asset/fund/entity; investment assumptions highly restricted | Actuals follow close; underwriting and strategy versioned | No output presented as appraisal; stale inputs flagged | Assumption, scenario, plan version and restricted export | Plan baseline, cash flow, sensitivity and entity scope tests | asset_plan_opened, scenario_created, noi_bridge_viewed |
| AST-008 | Bonus | Portfolio optimization and asset-priority ranking under user-configured constraints. | P01, P03, P04, P13, P14 | Assess asset plan, NOI trajectory and investment assumptions | Operating results are detached from business plan; connect performance, asset strategy and investment assumptions. | Approved underwriting, property P&L, capex, entity and market context | Asset Management + Investment + Finance (proposed) | NOI vs plan, margin, capex outcomes, milestones, valuation inputs | Asset plan/underwriting/scenario services | Asset/fund/entity; investment assumptions highly restricted | Actuals follow close; underwriting and strategy versioned | No output presented as appraisal; stale inputs flagged | Assumption, scenario, plan version and restricted export | Plan baseline, cash flow, sensitivity and entity scope tests | asset_plan_opened, scenario_created, noi_bridge_viewed |
| DEV-001 | Must | Maintain project pipeline, stage, milestone, scope, owner and status. | P01, P03, P04, P10, P13 | Control project scope, delivery, cost and stabilization readiness | Project cost/schedule is separated from lease-up and stabilization; connect delivery risk to operating and financial outcomes. | Project controls, budgets, change orders, draws, lease-up plans | Development/project controls + Finance (proposed) | Actual/commitment, contingency, cost-to-complete, milestone risk | Project pipeline/cost/schedule/risk services | Project/entity scope; lender/JV documents restricted | As-of project-control update, age of manual status visible | Separate actual, committed and estimate; stale status flagged | Budget baseline, change orders, risk overrides and approvals | Cost-to-complete, contingency and milestone dependency tests | project_dashboard_opened, milestone_risk_reviewed |
| DEV-002 | Must | Track approved budget, actual cost, commitments, change orders, contingency and forecast-at-completion. | P01, P03, P04, P10, P13 | Control project scope, delivery, cost and stabilization readiness | Project cost/schedule is separated from lease-up and stabilization; connect delivery risk to operating and financial outcomes. | Project controls, budgets, change orders, draws, lease-up plans | Development/project controls + Finance (proposed) | Actual/commitment, contingency, cost-to-complete, milestone risk | Project pipeline/cost/schedule/risk services | Project/entity scope; lender/JV documents restricted | As-of project-control update, age of manual status visible | Separate actual, committed and estimate; stale status flagged | Budget baseline, change orders, risk overrides and approvals | Cost-to-complete, contingency and milestone dependency tests | project_dashboard_opened, milestone_risk_reviewed |
| DEV-003 | Must | Report schedule variance, critical milestones and delivery risk. | P01, P03, P04, P10, P13 | Control project scope, delivery, cost and stabilization readiness | Project cost/schedule is separated from lease-up and stabilization; connect delivery risk to operating and financial outcomes. | Project controls, budgets, change orders, draws, lease-up plans | Development/project controls + Finance (proposed) | Actual/commitment, contingency, cost-to-complete, milestone risk | Project pipeline/cost/schedule/risk services | Project/entity scope; lender/JV documents restricted | As-of project-control update, age of manual status visible | Separate actual, committed and estimate; stale status flagged | Budget baseline, change orders, risk overrides and approvals | Cost-to-complete, contingency and milestone dependency tests | project_dashboard_opened, milestone_risk_reviewed |
| DEV-004 | Must | Link expected delivery to marketing, preleasing, occupancy and stabilization assumptions. | P01, P03, P04, P10, P13 | Control project scope, delivery, cost and stabilization readiness | Project cost/schedule is separated from lease-up and stabilization; connect delivery risk to operating and financial outcomes. | Project controls, budgets, change orders, draws, lease-up plans | Development/project controls + Finance (proposed) | Actual/commitment, contingency, cost-to-complete, milestone risk | Project pipeline/cost/schedule/risk services | Project/entity scope; lender/JV documents restricted | As-of project-control update, age of manual status visible | Separate actual, committed and estimate; stale status flagged | Budget baseline, change orders, risk overrides and approvals | Cost-to-complete, contingency and milestone dependency tests | project_dashboard_opened, milestone_risk_reviewed |
| DEV-005 | Should | Compare project underwriting with actual results and updated forecast. | P01, P03, P04, P10, P13 | Control project scope, delivery, cost and stabilization readiness | Project cost/schedule is separated from lease-up and stabilization; connect delivery risk to operating and financial outcomes. | Project controls, budgets, change orders, draws, lease-up plans | Development/project controls + Finance (proposed) | Actual/commitment, contingency, cost-to-complete, milestone risk | Project pipeline/cost/schedule/risk services | Project/entity scope; lender/JV documents restricted | As-of project-control update, age of manual status visible | Separate actual, committed and estimate; stale status flagged | Budget baseline, change orders, risk overrides and approvals | Cost-to-complete, contingency and milestone dependency tests | project_dashboard_opened, milestone_risk_reviewed |
| DEV-006 | Should | Support stage-gate approvals and evidence links. | P01, P03, P04, P10, P13 | Control project scope, delivery, cost and stabilization readiness | Project cost/schedule is separated from lease-up and stabilization; connect delivery risk to operating and financial outcomes. | Project controls, budgets, change orders, draws, lease-up plans | Development/project controls + Finance (proposed) | Actual/commitment, contingency, cost-to-complete, milestone risk | Project pipeline/cost/schedule/risk services | Project/entity scope; lender/JV documents restricted | As-of project-control update, age of manual status visible | Separate actual, committed and estimate; stale status flagged | Budget baseline, change orders, risk overrides and approvals | Cost-to-complete, contingency and milestone dependency tests | project_dashboard_opened, milestone_risk_reviewed |
| DEV-007 | Should | Compare cost, schedule and operating outcomes across completed projects. | P01, P03, P04, P10, P13 | Control project scope, delivery, cost and stabilization readiness | Project cost/schedule is separated from lease-up and stabilization; connect delivery risk to operating and financial outcomes. | Project controls, budgets, change orders, draws, lease-up plans | Development/project controls + Finance (proposed) | Actual/commitment, contingency, cost-to-complete, milestone risk | Project pipeline/cost/schedule/risk services | Project/entity scope; lender/JV documents restricted | As-of project-control update, age of manual status visible | Separate actual, committed and estimate; stale status flagged | Budget baseline, change orders, risk overrides and approvals | Cost-to-complete, contingency and milestone dependency tests | project_dashboard_opened, milestone_risk_reviewed |
| DEV-008 | Bonus | Forecast schedule/cost risk from approved historical project data. | P01, P03, P04, P10, P13 | Control project scope, delivery, cost and stabilization readiness | Project cost/schedule is separated from lease-up and stabilization; connect delivery risk to operating and financial outcomes. | Project controls, budgets, change orders, draws, lease-up plans | Development/project controls + Finance (proposed) | Actual/commitment, contingency, cost-to-complete, milestone risk | Project pipeline/cost/schedule/risk services | Project/entity scope; lender/JV documents restricted | As-of project-control update, age of manual status visible | Separate actual, committed and estimate; stale status flagged | Budget baseline, change orders, risk overrides and approvals | Cost-to-complete, contingency and milestone dependency tests | project_dashboard_opened, milestone_risk_reviewed |
| REP-001 | Must | Support standard report templates for each core persona. | All roles as authorized; P14 external packages | Reuse and distribute accurate, reproducible information | Reports are manually assembled without consistent context; generate governed, reproducible outputs. | Certified semantic layer, reports, saved views and approved commentary | Report owner + data owner; Finance for financial outputs (proposed) | Timeliness, corrections, usage, export volume, audience accuracy | Report/export/schedule/distribution services | Reauthorize at generation and delivery; explicit audience allowlist | Per-metric as-of; fail closed when critical sources stale | No incomplete package sent; retain source and approval details | Create/approve/export/distribute/recipient/version audit | Scope leak, filter-preserving export, formula injection tests | report_created, report_exported, report_approved |
| REP-002 | Must | Support filters, saved views, period comparison and secure exports. | All roles as authorized; P14 external packages | Reuse and distribute accurate, reproducible information | Reports are manually assembled without consistent context; generate governed, reproducible outputs. | Certified semantic layer, reports, saved views and approved commentary | Report owner + data owner; Finance for financial outputs (proposed) | Timeliness, corrections, usage, export volume, audience accuracy | Report/export/schedule/distribution services | Reauthorize at generation and delivery; explicit audience allowlist | Per-metric as-of; fail closed when critical sources stale | No incomplete package sent; retain source and approval details | Create/approve/export/distribute/recipient/version audit | Scope leak, filter-preserving export, formula injection tests | report_created, report_exported, report_approved |
| REP-003 | Must | Include metric definition, source timestamp, filter context and version in reports. | All roles as authorized; P14 external packages | Reuse and distribute accurate, reproducible information | Reports are manually assembled without consistent context; generate governed, reproducible outputs. | Certified semantic layer, reports, saved views and approved commentary | Report owner + data owner; Finance for financial outputs (proposed) | Timeliness, corrections, usage, export volume, audience accuracy | Report/export/schedule/distribution services | Reauthorize at generation and delivery; explicit audience allowlist | Per-metric as-of; fail closed when critical sources stale | No incomplete package sent; retain source and approval details | Create/approve/export/distribute/recipient/version audit | Scope leak, filter-preserving export, formula injection tests | report_created, report_exported, report_approved |
| REP-004 | Must | Support scheduled report delivery to approved internal recipients. | All roles as authorized; P14 external packages | Reuse and distribute accurate, reproducible information | Reports are manually assembled without consistent context; generate governed, reproducible outputs. | Certified semantic layer, reports, saved views and approved commentary | Report owner + data owner; Finance for financial outputs (proposed) | Timeliness, corrections, usage, export volume, audience accuracy | Report/export/schedule/distribution services | Reauthorize at generation and delivery; explicit audience allowlist | Per-metric as-of; fail closed when critical sources stale | No incomplete package sent; retain source and approval details | Create/approve/export/distribute/recipient/version audit | Scope leak, filter-preserving export, formula injection tests | report_created, report_exported, report_approved |
| REP-005 | Must | Audit report creation, export, distribution and approval where applicable. | All roles as authorized; P14 external packages | Reuse and distribute accurate, reproducible information | Reports are manually assembled without consistent context; generate governed, reproducible outputs. | Certified semantic layer, reports, saved views and approved commentary | Report owner + data owner; Finance for financial outputs (proposed) | Timeliness, corrections, usage, export volume, audience accuracy | Report/export/schedule/distribution services | Reauthorize at generation and delivery; explicit audience allowlist | Per-metric as-of; fail closed when critical sources stale | No incomplete package sent; retain source and approval details | Create/approve/export/distribute/recipient/version audit | Scope leak, filter-preserving export, formula injection tests | report_created, report_exported, report_approved |
| REP-006 | Should | Support report commentary and annotation with author/time. | All roles as authorized; P14 external packages | Reuse and distribute accurate, reproducible information | Reports are manually assembled without consistent context; generate governed, reproducible outputs. | Certified semantic layer, reports, saved views and approved commentary | Report owner + data owner; Finance for financial outputs (proposed) | Timeliness, corrections, usage, export volume, audience accuracy | Report/export/schedule/distribution services | Reauthorize at generation and delivery; explicit audience allowlist | Per-metric as-of; fail closed when critical sources stale | No incomplete package sent; retain source and approval details | Create/approve/export/distribute/recipient/version audit | Scope leak, filter-preserving export, formula injection tests | report_created, report_exported, report_approved |
| REP-007 | Should | Support recurring meeting packs and agenda-linked performance views. | All roles as authorized; P14 external packages | Reuse and distribute accurate, reproducible information | Reports are manually assembled without consistent context; generate governed, reproducible outputs. | Certified semantic layer, reports, saved views and approved commentary | Report owner + data owner; Finance for financial outputs (proposed) | Timeliness, corrections, usage, export volume, audience accuracy | Report/export/schedule/distribution services | Reauthorize at generation and delivery; explicit audience allowlist | Per-metric as-of; fail closed when critical sources stale | No incomplete package sent; retain source and approval details | Create/approve/export/distribute/recipient/version audit | Scope leak, filter-preserving export, formula injection tests | report_created, report_exported, report_approved |
| REP-008 | Should | Support approved action follow-up from report findings. | All roles as authorized; P14 external packages | Reuse and distribute accurate, reproducible information | Reports are manually assembled without consistent context; generate governed, reproducible outputs. | Certified semantic layer, reports, saved views and approved commentary | Report owner + data owner; Finance for financial outputs (proposed) | Timeliness, corrections, usage, export volume, audience accuracy | Report/export/schedule/distribution services | Reauthorize at generation and delivery; explicit audience allowlist | Per-metric as-of; fail closed when critical sources stale | No incomplete package sent; retain source and approval details | Create/approve/export/distribute/recipient/version audit | Scope leak, filter-preserving export, formula injection tests | report_created, report_exported, report_approved |
| REP-009 | Bonus | Enable secure partner/owner report portal under strict authorization. | All roles as authorized; P14 external packages | Reuse and distribute accurate, reproducible information | Reports are manually assembled without consistent context; generate governed, reproducible outputs. | Certified semantic layer, reports, saved views and approved commentary | Report owner + data owner; Finance for financial outputs (proposed) | Timeliness, corrections, usage, export volume, audience accuracy | Report/export/schedule/distribution services | Reauthorize at generation and delivery; explicit audience allowlist | Per-metric as-of; fail closed when critical sources stale | No incomplete package sent; retain source and approval details | Create/approve/export/distribute/recipient/version audit | Scope leak, filter-preserving export, formula injection tests | report_created, report_exported, report_approved |
| ACT-001 | Must | Create exceptions from configured business rules and thresholds. | All roles by assignment and domain | Assign, resolve and learn from material exceptions | Issues are discussed without ownership or outcome tracking; make exceptions actionable and measurable. | KPI rules, exception register, work orders, milestones and notes | Business domain owner; Product Operations maintains workflow (proposed) | Open/overdue items, acknowledgement/resolution time, recurrence | Exception/action/assignment/escalation services | Linked object scope; assigned role controls update; notes restricted | Rule schedule and source freshness visible | Deduplicate noise; preserve history; do not evaluate stale rules as current | All transitions, assignment, evidence, close reason and escalation | State machine, dedupe, reassignment and authorization tests | exception_opened, action_assigned, action_resolved |
| ACT-002 | Must | Assign exception owner, severity, due date, scope and status. | All roles by assignment and domain | Assign, resolve and learn from material exceptions | Issues are discussed without ownership or outcome tracking; make exceptions actionable and measurable. | KPI rules, exception register, work orders, milestones and notes | Business domain owner; Product Operations maintains workflow (proposed) | Open/overdue items, acknowledgement/resolution time, recurrence | Exception/action/assignment/escalation services | Linked object scope; assigned role controls update; notes restricted | Rule schedule and source freshness visible | Deduplicate noise; preserve history; do not evaluate stale rules as current | All transitions, assignment, evidence, close reason and escalation | State machine, dedupe, reassignment and authorization tests | exception_opened, action_assigned, action_resolved |
| ACT-003 | Must | Link exception to source metrics, property, period and business domain. | All roles by assignment and domain | Assign, resolve and learn from material exceptions | Issues are discussed without ownership or outcome tracking; make exceptions actionable and measurable. | KPI rules, exception register, work orders, milestones and notes | Business domain owner; Product Operations maintains workflow (proposed) | Open/overdue items, acknowledgement/resolution time, recurrence | Exception/action/assignment/escalation services | Linked object scope; assigned role controls update; notes restricted | Rule schedule and source freshness visible | Deduplicate noise; preserve history; do not evaluate stale rules as current | All transitions, assignment, evidence, close reason and escalation | State machine, dedupe, reassignment and authorization tests | exception_opened, action_assigned, action_resolved |
| ACT-004 | Must | Support comments, evidence, escalation, resolution reason and close date. | All roles by assignment and domain | Assign, resolve and learn from material exceptions | Issues are discussed without ownership or outcome tracking; make exceptions actionable and measurable. | KPI rules, exception register, work orders, milestones and notes | Business domain owner; Product Operations maintains workflow (proposed) | Open/overdue items, acknowledgement/resolution time, recurrence | Exception/action/assignment/escalation services | Linked object scope; assigned role controls update; notes restricted | Rule schedule and source freshness visible | Deduplicate noise; preserve history; do not evaluate stale rules as current | All transitions, assignment, evidence, close reason and escalation | State machine, dedupe, reassignment and authorization tests | exception_opened, action_assigned, action_resolved |
| ACT-005 | Must | Suppress duplicate/noisy alerts and allow controlled acknowledgement. | All roles by assignment and domain | Assign, resolve and learn from material exceptions | Issues are discussed without ownership or outcome tracking; make exceptions actionable and measurable. | KPI rules, exception register, work orders, milestones and notes | Business domain owner; Product Operations maintains workflow (proposed) | Open/overdue items, acknowledgement/resolution time, recurrence | Exception/action/assignment/escalation services | Linked object scope; assigned role controls update; notes restricted | Rule schedule and source freshness visible | Deduplicate noise; preserve history; do not evaluate stale rules as current | All transitions, assignment, evidence, close reason and escalation | State machine, dedupe, reassignment and authorization tests | exception_opened, action_assigned, action_resolved |
| ACT-006 | Should | Link actions to initiatives, business-plan goals and expected financial outcome. | All roles by assignment and domain | Assign, resolve and learn from material exceptions | Issues are discussed without ownership or outcome tracking; make exceptions actionable and measurable. | KPI rules, exception register, work orders, milestones and notes | Business domain owner; Product Operations maintains workflow (proposed) | Open/overdue items, acknowledgement/resolution time, recurrence | Exception/action/assignment/escalation services | Linked object scope; assigned role controls update; notes restricted | Rule schedule and source freshness visible | Deduplicate noise; preserve history; do not evaluate stale rules as current | All transitions, assignment, evidence, close reason and escalation | State machine, dedupe, reassignment and authorization tests | exception_opened, action_assigned, action_resolved |
| ACT-007 | Should | Measure time-to-acknowledge, time-to-resolve, recurrence and realized outcome. | All roles by assignment and domain | Assign, resolve and learn from material exceptions | Issues are discussed without ownership or outcome tracking; make exceptions actionable and measurable. | KPI rules, exception register, work orders, milestones and notes | Business domain owner; Product Operations maintains workflow (proposed) | Open/overdue items, acknowledgement/resolution time, recurrence | Exception/action/assignment/escalation services | Linked object scope; assigned role controls update; notes restricted | Rule schedule and source freshness visible | Deduplicate noise; preserve history; do not evaluate stale rules as current | All transitions, assignment, evidence, close reason and escalation | State machine, dedupe, reassignment and authorization tests | exception_opened, action_assigned, action_resolved |
| ACT-008 | Bonus | Suggest likely action owner or playbook based on previously resolved cases. | All roles by assignment and domain | Assign, resolve and learn from material exceptions | Issues are discussed without ownership or outcome tracking; make exceptions actionable and measurable. | KPI rules, exception register, work orders, milestones and notes | Business domain owner; Product Operations maintains workflow (proposed) | Open/overdue items, acknowledgement/resolution time, recurrence | Exception/action/assignment/escalation services | Linked object scope; assigned role controls update; notes restricted | Rule schedule and source freshness visible | Deduplicate noise; preserve history; do not evaluate stale rules as current | All transitions, assignment, evidence, close reason and escalation | State machine, dedupe, reassignment and authorization tests | exception_opened, action_assigned, action_resolved |
| IAM-001 | Must | Support enterprise single sign-on with approved MFA and session policy. | All roles; P15/P16 govern | Grant the right action to the right person for the right scope | Identity and data scopes are complex; provide least-privilege and auditable access. | Enterprise identity provider, role/scope registry and org hierarchy | IAM/Security (proposed) | Access certification, denied attempts, stale grants | Identity/authorization/delegation services | Default deny; server-side RBAC + scope/attribute controls | Identity/session state event-driven; role changes promptly invalidated | Fail closed; session expiry requires re-authentication | Login, denial, role/scope changes, delegated use | SSO/MFA, cross-scope, revoked user, expiry and SoD tests | login_succeeded, authorization_denied, active_role_changed |
| IAM-002 | Must | Support multiple assigned roles per user with explicit active-role selection and least-privilege resolution. | All roles; P15/P16 govern | Grant the right action to the right person for the right scope | Identity and data scopes are complex; provide least-privilege and auditable access. | Enterprise identity provider, role/scope registry and org hierarchy | IAM/Security (proposed) | Access certification, denied attempts, stale grants | Identity/authorization/delegation services | Default deny; server-side RBAC + scope/attribute controls | Identity/session state event-driven; role changes promptly invalidated | Fail closed; session expiry requires re-authentication | Login, denial, role/scope changes, delegated use | SSO/MFA, cross-scope, revoked user, expiry and SoD tests | login_succeeded, authorization_denied, active_role_changed |
| IAM-003 | Must | Enforce property, region, entity, fund, project and partner scope server-side on every request. | All roles; P15/P16 govern | Grant the right action to the right person for the right scope | Identity and data scopes are complex; provide least-privilege and auditable access. | Enterprise identity provider, role/scope registry and org hierarchy | IAM/Security (proposed) | Access certification, denied attempts, stale grants | Identity/authorization/delegation services | Default deny; server-side RBAC + scope/attribute controls | Identity/session state event-driven; role changes promptly invalidated | Fail closed; session expiry requires re-authentication | Login, denial, role/scope changes, delegated use | SSO/MFA, cross-scope, revoked user, expiry and SoD tests | login_succeeded, authorization_denied, active_role_changed |
| IAM-004 | Must | Support temporary delegated access with approver, reason, constrained scope and expiry. | All roles; P15/P16 govern | Grant the right action to the right person for the right scope | Identity and data scopes are complex; provide least-privilege and auditable access. | Enterprise identity provider, role/scope registry and org hierarchy | IAM/Security (proposed) | Access certification, denied attempts, stale grants | Identity/authorization/delegation services | Default deny; server-side RBAC + scope/attribute controls | Identity/session state event-driven; role changes promptly invalidated | Fail closed; session expiry requires re-authentication | Login, denial, role/scope changes, delegated use | SSO/MFA, cross-scope, revoked user, expiry and SoD tests | login_succeeded, authorization_denied, active_role_changed |
| IAM-005 | Must | Separate employee, investor, university-partner and platform-administrator access domains. | All roles; P15/P16 govern | Grant the right action to the right person for the right scope | Identity and data scopes are complex; provide least-privilege and auditable access. | Enterprise identity provider, role/scope registry and org hierarchy | IAM/Security (proposed) | Access certification, denied attempts, stale grants | Identity/authorization/delegation services | Default deny; server-side RBAC + scope/attribute controls | Identity/session state event-driven; role changes promptly invalidated | Fail closed; session expiry requires re-authentication | Login, denial, role/scope changes, delegated use | SSO/MFA, cross-scope, revoked user, expiry and SoD tests | login_succeeded, authorization_denied, active_role_changed |
| IAM-006 | Should | Provide periodic access certification and stale-grant review. | All roles; P15/P16 govern | Grant the right action to the right person for the right scope | Identity and data scopes are complex; provide least-privilege and auditable access. | Enterprise identity provider, role/scope registry and org hierarchy | IAM/Security (proposed) | Access certification, denied attempts, stale grants | Identity/authorization/delegation services | Default deny; server-side RBAC + scope/attribute controls | Identity/session state event-driven; role changes promptly invalidated | Fail closed; session expiry requires re-authentication | Login, denial, role/scope changes, delegated use | SSO/MFA, cross-scope, revoked user, expiry and SoD tests | login_succeeded, authorization_denied, active_role_changed |
| IAM-007 | Should | Enforce separation of duties for financial, vendor, report and controlled approval actions. | All roles; P15/P16 govern | Grant the right action to the right person for the right scope | Identity and data scopes are complex; provide least-privilege and auditable access. | Enterprise identity provider, role/scope registry and org hierarchy | IAM/Security (proposed) | Access certification, denied attempts, stale grants | Identity/authorization/delegation services | Default deny; server-side RBAC + scope/attribute controls | Identity/session state event-driven; role changes promptly invalidated | Fail closed; session expiry requires re-authentication | Login, denial, role/scope changes, delegated use | SSO/MFA, cross-scope, revoked user, expiry and SoD tests | login_succeeded, authorization_denied, active_role_changed |
| IAM-008 | Bonus | Require step-up authentication for sensitive exports and restricted investment/partner views. | All roles; P15/P16 govern | Grant the right action to the right person for the right scope | Identity and data scopes are complex; provide least-privilege and auditable access. | Enterprise identity provider, role/scope registry and org hierarchy | IAM/Security (proposed) | Access certification, denied attempts, stale grants | Identity/authorization/delegation services | Default deny; server-side RBAC + scope/attribute controls | Identity/session state event-driven; role changes promptly invalidated | Fail closed; session expiry requires re-authentication | Login, denial, role/scope changes, delegated use | SSO/MFA, cross-scope, revoked user, expiry and SoD tests | login_succeeded, authorization_denied, active_role_changed |
| DAT-001 | Must | Maintain source-to-target lineage for every certified KPI and report dataset. | P03/P08/P15; all consumers need trust metadata | Make KPI and source-data trust visible and testable | Source freshness, lineage and KPI definitions are opaque; make data trust explicit and testable. | Warehouse, source adapters, metric registry and lineage metadata | Data Governance + domain stewards (proposed) | Freshness SLA, lineage coverage, reconciliation, certification | Metadata/lineage/quality/metric registry services | Metadata follows source classification; steward-only controls | Track source timestamp, load timestamp and certification | Quarantine unknown records; dependent metrics marked partial/stale | Load, mapping, certification, override, reconciliation events | Lineage trace, replay, quality, historical and restatement tests | data_refresh_failed, data_quality_failed, metric_version_published |
| DAT-002 | Must | Track source timestamp, load timestamp, batch ID, counts and quality status. | P03/P08/P15; all consumers need trust metadata | Make KPI and source-data trust visible and testable | Source freshness, lineage and KPI definitions are opaque; make data trust explicit and testable. | Warehouse, source adapters, metric registry and lineage metadata | Data Governance + domain stewards (proposed) | Freshness SLA, lineage coverage, reconciliation, certification | Metadata/lineage/quality/metric registry services | Metadata follows source classification; steward-only controls | Track source timestamp, load timestamp and certification | Quarantine unknown records; dependent metrics marked partial/stale | Load, mapping, certification, override, reconciliation events | Lineage trace, replay, quality, historical and restatement tests | data_refresh_failed, data_quality_failed, metric_version_published |
| DAT-003 | Must | Provide a governed metric registry with owner, definition, formula, grain, status and version. | P03/P08/P15; all consumers need trust metadata | Make KPI and source-data trust visible and testable | Source freshness, lineage and KPI definitions are opaque; make data trust explicit and testable. | Warehouse, source adapters, metric registry and lineage metadata | Data Governance + domain stewards (proposed) | Freshness SLA, lineage coverage, reconciliation, certification | Metadata/lineage/quality/metric registry services | Metadata follows source classification; steward-only controls | Track source timestamp, load timestamp and certification | Quarantine unknown records; dependent metrics marked partial/stale | Load, mapping, certification, override, reconciliation events | Lineage trace, replay, quality, historical and restatement tests | data_refresh_failed, data_quality_failed, metric_version_published |
| DAT-004 | Must | Maintain historical snapshots and effective-dated hierarchy/status changes. | P03/P08/P15; all consumers need trust metadata | Make KPI and source-data trust visible and testable | Source freshness, lineage and KPI definitions are opaque; make data trust explicit and testable. | Warehouse, source adapters, metric registry and lineage metadata | Data Governance + domain stewards (proposed) | Freshness SLA, lineage coverage, reconciliation, certification | Metadata/lineage/quality/metric registry services | Metadata follows source classification; steward-only controls | Track source timestamp, load timestamp and certification | Quarantine unknown records; dependent metrics marked partial/stale | Load, mapping, certification, override, reconciliation events | Lineage trace, replay, quality, historical and restatement tests | data_refresh_failed, data_quality_failed, metric_version_published |
| DAT-005 | Must | Quarantine unknown, duplicate, malformed or unmapped source records rather than silently discard them. | P03/P08/P15; all consumers need trust metadata | Make KPI and source-data trust visible and testable | Source freshness, lineage and KPI definitions are opaque; make data trust explicit and testable. | Warehouse, source adapters, metric registry and lineage metadata | Data Governance + domain stewards (proposed) | Freshness SLA, lineage coverage, reconciliation, certification | Metadata/lineage/quality/metric registry services | Metadata follows source classification; steward-only controls | Track source timestamp, load timestamp and certification | Quarantine unknown records; dependent metrics marked partial/stale | Load, mapping, certification, override, reconciliation events | Lineage trace, replay, quality, historical and restatement tests | data_refresh_failed, data_quality_failed, metric_version_published |
| DAT-006 | Must | Publish dataset certification state and known caveats to consumers. | P03/P08/P15; all consumers need trust metadata | Make KPI and source-data trust visible and testable | Source freshness, lineage and KPI definitions are opaque; make data trust explicit and testable. | Warehouse, source adapters, metric registry and lineage metadata | Data Governance + domain stewards (proposed) | Freshness SLA, lineage coverage, reconciliation, certification | Metadata/lineage/quality/metric registry services | Metadata follows source classification; steward-only controls | Track source timestamp, load timestamp and certification | Quarantine unknown records; dependent metrics marked partial/stale | Load, mapping, certification, override, reconciliation events | Lineage trace, replay, quality, historical and restatement tests | data_refresh_failed, data_quality_failed, metric_version_published |
| DAT-007 | Should | Reconcile warehouse aggregates to source-system control totals. | P03/P08/P15; all consumers need trust metadata | Make KPI and source-data trust visible and testable | Source freshness, lineage and KPI definitions are opaque; make data trust explicit and testable. | Warehouse, source adapters, metric registry and lineage metadata | Data Governance + domain stewards (proposed) | Freshness SLA, lineage coverage, reconciliation, certification | Metadata/lineage/quality/metric registry services | Metadata follows source classification; steward-only controls | Track source timestamp, load timestamp and certification | Quarantine unknown records; dependent metrics marked partial/stale | Load, mapping, certification, override, reconciliation events | Lineage trace, replay, quality, historical and restatement tests | data_refresh_failed, data_quality_failed, metric_version_published |
| DAT-008 | Should | Maintain effective-dated mappings for accounts, properties, campaigns, vendors and statuses. | P03/P08/P15; all consumers need trust metadata | Make KPI and source-data trust visible and testable | Source freshness, lineage and KPI definitions are opaque; make data trust explicit and testable. | Warehouse, source adapters, metric registry and lineage metadata | Data Governance + domain stewards (proposed) | Freshness SLA, lineage coverage, reconciliation, certification | Metadata/lineage/quality/metric registry services | Metadata follows source classification; steward-only controls | Track source timestamp, load timestamp and certification | Quarantine unknown records; dependent metrics marked partial/stale | Load, mapping, certification, override, reconciliation events | Lineage trace, replay, quality, historical and restatement tests | data_refresh_failed, data_quality_failed, metric_version_published |
| DAT-009 | Should | Provide data-quality scorecards by domain/source/property/period. | P03/P08/P15; all consumers need trust metadata | Make KPI and source-data trust visible and testable | Source freshness, lineage and KPI definitions are opaque; make data trust explicit and testable. | Warehouse, source adapters, metric registry and lineage metadata | Data Governance + domain stewards (proposed) | Freshness SLA, lineage coverage, reconciliation, certification | Metadata/lineage/quality/metric registry services | Metadata follows source classification; steward-only controls | Track source timestamp, load timestamp and certification | Quarantine unknown records; dependent metrics marked partial/stale | Load, mapping, certification, override, reconciliation events | Lineage trace, replay, quality, historical and restatement tests | data_refresh_failed, data_quality_failed, metric_version_published |
| DAT-010 | Bonus | Provide impact analysis of dashboards, KPIs and reports affected by schema or metric changes. | P03/P08/P15; all consumers need trust metadata | Make KPI and source-data trust visible and testable | Source freshness, lineage and KPI definitions are opaque; make data trust explicit and testable. | Warehouse, source adapters, metric registry and lineage metadata | Data Governance + domain stewards (proposed) | Freshness SLA, lineage coverage, reconciliation, certification | Metadata/lineage/quality/metric registry services | Metadata follows source classification; steward-only controls | Track source timestamp, load timestamp and certification | Quarantine unknown records; dependent metrics marked partial/stale | Load, mapping, certification, override, reconciliation events | Lineage trace, replay, quality, historical and restatement tests | data_refresh_failed, data_quality_failed, metric_version_published |
| INT-001 | Must | Define source integration contracts for identity, property/inventory, leasing, finance and planning data. | P08/P15/P03 | Ingest approved sources reliably and repeatably | Source systems and file-based processes vary; ingest safely through repeatable and observable contracts. | Approved source API, CDC, exports and governed file templates | Source owners + Data Engineering (proposed) | Load success, latency, replay recovery, schema drift | Integration adapter/ingestion services | Service credentials least privilege; raw landing restricted | Per-source SLA and batch timestamps | Idempotent replay; quarantine schema drift/partial loads | Connection changes, batches, retries, file import approvals | Contract, replay, schema drift, file validation tests | integration_run_completed, schema_drift_detected |
| INT-002 | Must | Support idempotent batch ingestion and deterministic reprocessing. | P08/P15/P03 | Ingest approved sources reliably and repeatably | Source systems and file-based processes vary; ingest safely through repeatable and observable contracts. | Approved source API, CDC, exports and governed file templates | Source owners + Data Engineering (proposed) | Load success, latency, replay recovery, schema drift | Integration adapter/ingestion services | Service credentials least privilege; raw landing restricted | Per-source SLA and batch timestamps | Idempotent replay; quarantine schema drift/partial loads | Connection changes, batches, retries, file import approvals | Contract, replay, schema drift, file validation tests | integration_run_completed, schema_drift_detected |
| INT-003 | Must | Support controlled file imports for approved spreadsheet-origin datasets during transition. | P08/P15/P03 | Ingest approved sources reliably and repeatably | Source systems and file-based processes vary; ingest safely through repeatable and observable contracts. | Approved source API, CDC, exports and governed file templates | Source owners + Data Engineering (proposed) | Load success, latency, replay recovery, schema drift | Integration adapter/ingestion services | Service credentials least privilege; raw landing restricted | Per-source SLA and batch timestamps | Idempotent replay; quarantine schema drift/partial loads | Connection changes, batches, retries, file import approvals | Contract, replay, schema drift, file validation tests | integration_run_completed, schema_drift_detected |
| INT-004 | Should | Support API, CDC or event ingestion where approved source capability permits. | P08/P15/P03 | Ingest approved sources reliably and repeatably | Source systems and file-based processes vary; ingest safely through repeatable and observable contracts. | Approved source API, CDC, exports and governed file templates | Source owners + Data Engineering (proposed) | Load success, latency, replay recovery, schema drift | Integration adapter/ingestion services | Service credentials least privilege; raw landing restricted | Per-source SLA and batch timestamps | Idempotent replay; quarantine schema drift/partial loads | Connection changes, batches, retries, file import approvals | Contract, replay, schema drift, file validation tests | integration_run_completed, schema_drift_detected |
| INT-005 | Should | Detect schema drift and quarantine incompatible feeds. | P08/P15/P03 | Ingest approved sources reliably and repeatably | Source systems and file-based processes vary; ingest safely through repeatable and observable contracts. | Approved source API, CDC, exports and governed file templates | Source owners + Data Engineering (proposed) | Load success, latency, replay recovery, schema drift | Integration adapter/ingestion services | Service credentials least privilege; raw landing restricted | Per-source SLA and batch timestamps | Idempotent replay; quarantine schema drift/partial loads | Connection changes, batches, retries, file import approvals | Contract, replay, schema drift, file validation tests | integration_run_completed, schema_drift_detected |
| INT-006 | Bonus | Provide reusable connector patterns for additional PMS/ERP/CRM providers. | P08/P15/P03 | Ingest approved sources reliably and repeatably | Source systems and file-based processes vary; ingest safely through repeatable and observable contracts. | Approved source API, CDC, exports and governed file templates | Source owners + Data Engineering (proposed) | Load success, latency, replay recovery, schema drift | Integration adapter/ingestion services | Service credentials least privilege; raw landing restricted | Per-source SLA and batch timestamps | Idempotent replay; quarantine schema drift/partial loads | Connection changes, batches, retries, file import approvals | Contract, replay, schema drift, file validation tests | integration_run_completed, schema_drift_detected |
| GOV-001 | Must | Assign business owner, data steward and technical custodian to every certified metric and dataset. | P03/P08/P15/P16; all metric consumers | Make definitions and ownership explicit | Business terms and ownership are implicit; formalize stewardship, certification and version control. | Metric registry, data catalog, glossary, assumption register | Business KPI owner + Data Governance (proposed) | Owner coverage, certified metric coverage, overdue reviews | Governance/metric certification/glossary services | Only stewards publish certified definitions | Version/effective-date based | Uncertified definitions visibly labelled; no silent formula change | Approvals, version promotion, assumption changes | Orphan metric, version and certification tests | metric_review_completed, assumption_status_changed |
| GOV-002 | Must | Version KPI definitions and prevent silent changes to historical reporting. | P03/P08/P15/P16; all metric consumers | Make definitions and ownership explicit | Business terms and ownership are implicit; formalize stewardship, certification and version control. | Metric registry, data catalog, glossary, assumption register | Business KPI owner + Data Governance (proposed) | Owner coverage, certified metric coverage, overdue reviews | Governance/metric certification/glossary services | Only stewards publish certified definitions | Version/effective-date based | Uncertified definitions visibly labelled; no silent formula change | Approvals, version promotion, assumption changes | Orphan metric, version and certification tests | metric_review_completed, assumption_status_changed |
| GOV-003 | Must | Maintain an assumption register for non-verified business rules and synthetic defaults. | P03/P08/P15/P16; all metric consumers | Make definitions and ownership explicit | Business terms and ownership are implicit; formalize stewardship, certification and version control. | Metric registry, data catalog, glossary, assumption register | Business KPI owner + Data Governance (proposed) | Owner coverage, certified metric coverage, overdue reviews | Governance/metric certification/glossary services | Only stewards publish certified definitions | Version/effective-date based | Uncertified definitions visibly labelled; no silent formula change | Approvals, version promotion, assumption changes | Orphan metric, version and certification tests | metric_review_completed, assumption_status_changed |
| GOV-004 | Should | Operate a recurring metric certification/review calendar. | P03/P08/P15/P16; all metric consumers | Make definitions and ownership explicit | Business terms and ownership are implicit; formalize stewardship, certification and version control. | Metric registry, data catalog, glossary, assumption register | Business KPI owner + Data Governance (proposed) | Owner coverage, certified metric coverage, overdue reviews | Governance/metric certification/glossary services | Only stewards publish certified definitions | Version/effective-date based | Uncertified definitions visibly labelled; no silent formula change | Approvals, version promotion, assumption changes | Orphan metric, version and certification tests | metric_review_completed, assumption_status_changed |
| GOV-005 | Should | Maintain a business glossary and approved synonym set. | P03/P08/P15/P16; all metric consumers | Make definitions and ownership explicit | Business terms and ownership are implicit; formalize stewardship, certification and version control. | Metric registry, data catalog, glossary, assumption register | Business KPI owner + Data Governance (proposed) | Owner coverage, certified metric coverage, overdue reviews | Governance/metric certification/glossary services | Only stewards publish certified definitions | Version/effective-date based | Uncertified definitions visibly labelled; no silent formula change | Approvals, version promotion, assumption changes | Orphan metric, version and certification tests | metric_review_completed, assumption_status_changed |
| GOV-006 | Bonus | Support cross-company benchmark definitions with cohort and source disclosure. | P03/P08/P15/P16; all metric consumers | Make definitions and ownership explicit | Business terms and ownership are implicit; formalize stewardship, certification and version control. | Metric registry, data catalog, glossary, assumption register | Business KPI owner + Data Governance (proposed) | Owner coverage, certified metric coverage, overdue reviews | Governance/metric certification/glossary services | Only stewards publish certified definitions | Version/effective-date based | Uncertified definitions visibly labelled; no silent formula change | Approvals, version promotion, assumption changes | Orphan metric, version and certification tests | metric_review_completed, assumption_status_changed |
| AI-001 | Must | Route AI requests only through allow-listed, typed and permission-aware tools. | All AI-enabled personas | Make AI useful without fabrication or leakage | Natural-language assistance can hallucinate or expose information; make AI grounded, permission-aware and bounded. | Approved semantic APIs and permission-tagged document corpus | AI/Product Governance + Security + business owner (proposed) | Citation/grounding, corrections, cost/task, denied tool calls | AI orchestration and typed tools | Every tool call reauthorized; same scope as user | Context freshness inherited from source API; cache tied to data version and scope | Fallback to non-AI analytics; no side effects before confirmation | Model/version/tool references, redacted use/cost metadata | Prompt injection, ACL, numerical consistency, budget tests | ai_tool_invoked, ai_answer_generated, ai_budget_exhausted |
| AI-002 | Must | Separate deterministic metric results from model-generated interpretation. | All AI-enabled personas | Make AI useful without fabrication or leakage | Natural-language assistance can hallucinate or expose information; make AI grounded, permission-aware and bounded. | Approved semantic APIs and permission-tagged document corpus | AI/Product Governance + Security + business owner (proposed) | Citation/grounding, corrections, cost/task, denied tool calls | AI orchestration and typed tools | Every tool call reauthorized; same scope as user | Context freshness inherited from source API; cache tied to data version and scope | Fallback to non-AI analytics; no side effects before confirmation | Model/version/tool references, redacted use/cost metadata | Prompt injection, ACL, numerical consistency, budget tests | ai_tool_invoked, ai_answer_generated, ai_budget_exhausted |
| AI-003 | Must | Show scope, period, as-of timestamp, metric definition and limitations in analytical answers. | All AI-enabled personas | Make AI useful without fabrication or leakage | Natural-language assistance can hallucinate or expose information; make AI grounded, permission-aware and bounded. | Approved semantic APIs and permission-tagged document corpus | AI/Product Governance + Security + business owner (proposed) | Citation/grounding, corrections, cost/task, denied tool calls | AI orchestration and typed tools | Every tool call reauthorized; same scope as user | Context freshness inherited from source API; cache tied to data version and scope | Fallback to non-AI analytics; no side effects before confirmation | Model/version/tool references, redacted use/cost metadata | Prompt injection, ACL, numerical consistency, budget tests | ai_tool_invoked, ai_answer_generated, ai_budget_exhausted |
| AI-004 | Must | Require explicit confirmation before AI creates, assigns, publishes or distributes anything. | All AI-enabled personas | Make AI useful without fabrication or leakage | Natural-language assistance can hallucinate or expose information; make AI grounded, permission-aware and bounded. | Approved semantic APIs and permission-tagged document corpus | AI/Product Governance + Security + business owner (proposed) | Citation/grounding, corrections, cost/task, denied tool calls | AI orchestration and typed tools | Every tool call reauthorized; same scope as user | Context freshness inherited from source API; cache tied to data version and scope | Fallback to non-AI analytics; no side effects before confirmation | Model/version/tool references, redacted use/cost metadata | Prompt injection, ACL, numerical consistency, budget tests | ai_tool_invoked, ai_answer_generated, ai_budget_exhausted |
| AI-005 | Must | Apply token/request budgets, rate limits, output limits and per-user/team cost controls. | All AI-enabled personas | Make AI useful without fabrication or leakage | Natural-language assistance can hallucinate or expose information; make AI grounded, permission-aware and bounded. | Approved semantic APIs and permission-tagged document corpus | AI/Product Governance + Security + business owner (proposed) | Citation/grounding, corrections, cost/task, denied tool calls | AI orchestration and typed tools | Every tool call reauthorized; same scope as user | Context freshness inherited from source API; cache tied to data version and scope | Fallback to non-AI analytics; no side effects before confirmation | Model/version/tool references, redacted use/cost metadata | Prompt injection, ACL, numerical consistency, budget tests | ai_tool_invoked, ai_answer_generated, ai_budget_exhausted |
| AI-006 | Should | Summarize selected dashboards, reports and exception queues using current filtered data. | All AI-enabled personas | Make AI useful without fabrication or leakage | Natural-language assistance can hallucinate or expose information; make AI grounded, permission-aware and bounded. | Approved semantic APIs and permission-tagged document corpus | AI/Product Governance + Security + business owner (proposed) | Citation/grounding, corrections, cost/task, denied tool calls | AI orchestration and typed tools | Every tool call reauthorized; same scope as user | Context freshness inherited from source API; cache tied to data version and scope | Fallback to non-AI analytics; no side effects before confirmation | Model/version/tool references, redacted use/cost metadata | Prompt injection, ACL, numerical consistency, budget tests | ai_tool_invoked, ai_answer_generated, ai_budget_exhausted |
| AI-007 | Should | Explain KPI changes using API-calculated contributors, not model-invented calculations. | All AI-enabled personas | Make AI useful without fabrication or leakage | Natural-language assistance can hallucinate or expose information; make AI grounded, permission-aware and bounded. | Approved semantic APIs and permission-tagged document corpus | AI/Product Governance + Security + business owner (proposed) | Citation/grounding, corrections, cost/task, denied tool calls | AI orchestration and typed tools | Every tool call reauthorized; same scope as user | Context freshness inherited from source API; cache tied to data version and scope | Fallback to non-AI analytics; no side effects before confirmation | Model/version/tool references, redacted use/cost metadata | Prompt injection, ACL, numerical consistency, budget tests | ai_tool_invoked, ai_answer_generated, ai_budget_exhausted |
| AI-008 | Should | Retrieve approved policy/metric/agreement documents with citations and ACL enforcement. | All AI-enabled personas | Make AI useful without fabrication or leakage | Natural-language assistance can hallucinate or expose information; make AI grounded, permission-aware and bounded. | Approved semantic APIs and permission-tagged document corpus | AI/Product Governance + Security + business owner (proposed) | Citation/grounding, corrections, cost/task, denied tool calls | AI orchestration and typed tools | Every tool call reauthorized; same scope as user | Context freshness inherited from source API; cache tied to data version and scope | Fallback to non-AI analytics; no side effects before confirmation | Model/version/tool references, redacted use/cost metadata | Prompt injection, ACL, numerical consistency, budget tests | ai_tool_invoked, ai_answer_generated, ai_budget_exhausted |
| AI-009 | Bonus | Generate role-aware cached briefings with materiality thresholds and opt-in controls. | All AI-enabled personas | Make AI useful without fabrication or leakage | Natural-language assistance can hallucinate or expose information; make AI grounded, permission-aware and bounded. | Approved semantic APIs and permission-tagged document corpus | AI/Product Governance + Security + business owner (proposed) | Citation/grounding, corrections, cost/task, denied tool calls | AI orchestration and typed tools | Every tool call reauthorized; same scope as user | Context freshness inherited from source API; cache tied to data version and scope | Fallback to non-AI analytics; no side effects before confirmation | Model/version/tool references, redacted use/cost metadata | Prompt injection, ACL, numerical consistency, budget tests | ai_tool_invoked, ai_answer_generated, ai_budget_exhausted |
| P3-001 | Must | Model university partner, agreement, property/project relationship and reporting obligations separately. | P10/P04/P13/P03/P16 | Track partner obligations and contract-aligned operating outcomes | Partner obligations and operating outcomes span documents and systems; manage commitments and contract-aligned reporting. | Approved partner records, contracts, project/property relationships | University partnership + Legal + Finance (proposed) | Obligation completeness/on-time reporting/project outcomes | Partner/agreement/obligation/report services | Partner-specific scope; agreement/financial detail restricted | On agreement change / reporting cadence | Agreement and obligation status unknown must not be treated as compliant | Agreement version, obligation, evidence and distribution audit | Many-to-many partner links, deadline and audience tests | partner_profile_opened, obligation_status_changed |
| P3-002 | Must | Track obligation owner, deadline, evidence, approval and completion status. | P10/P04/P13/P03/P16 | Track partner obligations and contract-aligned operating outcomes | Partner obligations and operating outcomes span documents and systems; manage commitments and contract-aligned reporting. | Approved partner records, contracts, project/property relationships | University partnership + Legal + Finance (proposed) | Obligation completeness/on-time reporting/project outcomes | Partner/agreement/obligation/report services | Partner-specific scope; agreement/financial detail restricted | On agreement change / reporting cadence | Agreement and obligation status unknown must not be treated as compliant | Agreement version, obligation, evidence and distribution audit | Many-to-many partner links, deadline and audience tests | partner_profile_opened, obligation_status_changed |
| P3-003 | Must | Generate partner-approved KPI packs with agreement version and reporting period. | P10/P04/P13/P03/P16 | Track partner obligations and contract-aligned operating outcomes | Partner obligations and operating outcomes span documents and systems; manage commitments and contract-aligned reporting. | Approved partner records, contracts, project/property relationships | University partnership + Legal + Finance (proposed) | Obligation completeness/on-time reporting/project outcomes | Partner/agreement/obligation/report services | Partner-specific scope; agreement/financial detail restricted | On agreement change / reporting cadence | Agreement and obligation status unknown must not be treated as compliant | Agreement version, obligation, evidence and distribution audit | Many-to-many partner links, deadline and audience tests | partner_profile_opened, obligation_status_changed |
| P3-004 | Should | Track partner issues, decisions, meeting commitments and correspondence references. | P10/P04/P13/P03/P16 | Track partner obligations and contract-aligned operating outcomes | Partner obligations and operating outcomes span documents and systems; manage commitments and contract-aligned reporting. | Approved partner records, contracts, project/property relationships | University partnership + Legal + Finance (proposed) | Obligation completeness/on-time reporting/project outcomes | Partner/agreement/obligation/report services | Partner-specific scope; agreement/financial detail restricted | On agreement change / reporting cadence | Agreement and obligation status unknown must not be treated as compliant | Agreement version, obligation, evidence and distribution audit | Many-to-many partner links, deadline and audience tests | partner_profile_opened, obligation_status_changed |
| P3-005 | Should | Compare P3 project delivery, operating outcomes and approved financial commitments. | P10/P04/P13/P03/P16 | Track partner obligations and contract-aligned operating outcomes | Partner obligations and operating outcomes span documents and systems; manage commitments and contract-aligned reporting. | Approved partner records, contracts, project/property relationships | University partnership + Legal + Finance (proposed) | Obligation completeness/on-time reporting/project outcomes | Partner/agreement/obligation/report services | Partner-specific scope; agreement/financial detail restricted | On agreement change / reporting cadence | Agreement and obligation status unknown must not be treated as compliant | Agreement version, obligation, evidence and distribution audit | Many-to-many partner links, deadline and audience tests | partner_profile_opened, obligation_status_changed |
| P3-006 | Bonus | Provide a secure partner-facing report portal with tenant isolation. | P10/P04/P13/P03/P16 | Track partner obligations and contract-aligned operating outcomes | Partner obligations and operating outcomes span documents and systems; manage commitments and contract-aligned reporting. | Approved partner records, contracts, project/property relationships | University partnership + Legal + Finance (proposed) | Obligation completeness/on-time reporting/project outcomes | Partner/agreement/obligation/report services | Partner-specific scope; agreement/financial detail restricted | On agreement change / reporting cadence | Agreement and obligation status unknown must not be treated as compliant | Agreement version, obligation, evidence and distribution audit | Many-to-many partner links, deadline and audience tests | partner_profile_opened, obligation_status_changed |
| INV-001 | Must | Separate internal asset analysis from investor/owner-facing approved disclosures. | P14/P03/P04/P16 | Produce controlled and reproducible ownership disclosures | External reports require reconciliation and controlled disclosure; create reproducible recipient-specific packages. | Approved entity/fund mapping, finance and report registry | Finance / Investor Reporting (proposed) | Timeliness, correction rate, disclosure exceptions | Ownership reporting and report-package services | Fund/entity recipient allowlist; preparer/reviewer separation | Period-close/report schedule | Fail closed on missing approval or scope mismatch | Package version, preparer, reviewer, recipients, distribution | Reproduce package, tenant isolation and SoD tests | investor_package_approved, ownership_report_accessed |
| INV-002 | Must | Record report period, data cut-off, metric version, preparer, reviewer, approver and recipient list. | P14/P03/P04/P16 | Produce controlled and reproducible ownership disclosures | External reports require reconciliation and controlled disclosure; create reproducible recipient-specific packages. | Approved entity/fund mapping, finance and report registry | Finance / Investor Reporting (proposed) | Timeliness, correction rate, disclosure exceptions | Ownership reporting and report-package services | Fund/entity recipient allowlist; preparer/reviewer separation | Period-close/report schedule | Fail closed on missing approval or scope mismatch | Package version, preparer, reviewer, recipients, distribution | Reproduce package, tenant isolation and SoD tests | investor_package_approved, ownership_report_accessed |
| INV-003 | Should | Support ownership-specific performance schedules and commentary templates. | P14/P03/P04/P16 | Produce controlled and reproducible ownership disclosures | External reports require reconciliation and controlled disclosure; create reproducible recipient-specific packages. | Approved entity/fund mapping, finance and report registry | Finance / Investor Reporting (proposed) | Timeliness, correction rate, disclosure exceptions | Ownership reporting and report-package services | Fund/entity recipient allowlist; preparer/reviewer separation | Period-close/report schedule | Fail closed on missing approval or scope mismatch | Package version, preparer, reviewer, recipients, distribution | Reproduce package, tenant isolation and SoD tests | investor_package_approved, ownership_report_accessed |
| INV-004 | Bonus | Provide secure, expiring data-room links with approved watermark/download controls. | P14/P03/P04/P16 | Produce controlled and reproducible ownership disclosures | External reports require reconciliation and controlled disclosure; create reproducible recipient-specific packages. | Approved entity/fund mapping, finance and report registry | Finance / Investor Reporting (proposed) | Timeliness, correction rate, disclosure exceptions | Ownership reporting and report-package services | Fund/entity recipient allowlist; preparer/reviewer separation | Period-close/report schedule | Fail closed on missing approval or scope mismatch | Package version, preparer, reviewer, recipients, distribution | Reproduce package, tenant isolation and SoD tests | investor_package_approved, ownership_report_accessed |
| LEG-001 | Must | Maintain a restricted register of approved material obligations, dates, owners and evidence references. | P16/P10/P13/P14 | Track selected obligations and control evidence without disclosing privileged content | Obligations and risk evidence are sensitive; provide controlled reminders, evidence and review. | Approved contract metadata, risk/control registers | Legal/Risk/Compliance (proposed) | Obligation timeliness, remediation age, evidence completeness | Legal obligation/risk evidence services | Matter-level access; privileged content excluded by default | On source change and agreed review schedule | Do not infer legal meaning; escalate ambiguous extraction to counsel | Access, status, evidence and review history | ACL/matter isolation, overdue and citation tests | legal_obligation_viewed, control_remediation_updated |
| LEG-002 | Must | Prevent AI/document extraction from presenting legal interpretations as authoritative advice. | P16/P10/P13/P14 | Track selected obligations and control evidence without disclosing privileged content | Obligations and risk evidence are sensitive; provide controlled reminders, evidence and review. | Approved contract metadata, risk/control registers | Legal/Risk/Compliance (proposed) | Obligation timeliness, remediation age, evidence completeness | Legal obligation/risk evidence services | Matter-level access; privileged content excluded by default | On source change and agreed review schedule | Do not infer legal meaning; escalate ambiguous extraction to counsel | Access, status, evidence and review history | ACL/matter isolation, overdue and citation tests | legal_obligation_viewed, control_remediation_updated |
| LEG-003 | Should | Track policy exceptions, remediation plans and control evidence. | P16/P10/P13/P14 | Track selected obligations and control evidence without disclosing privileged content | Obligations and risk evidence are sensitive; provide controlled reminders, evidence and review. | Approved contract metadata, risk/control registers | Legal/Risk/Compliance (proposed) | Obligation timeliness, remediation age, evidence completeness | Legal obligation/risk evidence services | Matter-level access; privileged content excluded by default | On source change and agreed review schedule | Do not infer legal meaning; escalate ambiguous extraction to counsel | Access, status, evidence and review history | ACL/matter isolation, overdue and citation tests | legal_obligation_viewed, control_remediation_updated |
| OPS-001 | Must | Provide platform and source-status monitoring showing availability, refresh and incident state. | P15/P08/P02/P03 | Show if the platform and data are safe/current to use | Users cannot distinguish an outage from stale source data; make service and data health visible. | Monitoring, integration runs, quality checks and incident register | IT Operations + Data Operations (proposed) | Availability, latency, refresh SLA, incident MTTR | Platform health/pipeline/freshness services | Admin and read-only operational scopes | Operational monitoring cadence | Expose partial/outage state; never label stale data current | Incident, threshold/config changes and recovery | Outage, stale state and failover tests | platform_health_viewed, freshness_threshold_changed |
| OPS-002 | Must | Support configurable freshness classes and critical-metric staleness thresholds. | P15/P08/P02/P03 | Show if the platform and data are safe/current to use | Users cannot distinguish an outage from stale source data; make service and data health visible. | Monitoring, integration runs, quality checks and incident register | IT Operations + Data Operations (proposed) | Availability, latency, refresh SLA, incident MTTR | Platform health/pipeline/freshness services | Admin and read-only operational scopes | Operational monitoring cadence | Expose partial/outage state; never label stale data current | Incident, threshold/config changes and recovery | Outage, stale state and failover tests | platform_health_viewed, freshness_threshold_changed |
| OPS-003 | Should | Provide incident communication, service status banners and runbook references. | P15/P08/P02/P03 | Show if the platform and data are safe/current to use | Users cannot distinguish an outage from stale source data; make service and data health visible. | Monitoring, integration runs, quality checks and incident register | IT Operations + Data Operations (proposed) | Availability, latency, refresh SLA, incident MTTR | Platform health/pipeline/freshness services | Admin and read-only operational scopes | Operational monitoring cadence | Expose partial/outage state; never label stale data current | Incident, threshold/config changes and recovery | Outage, stale state and failover tests | platform_health_viewed, freshness_threshold_changed |

## 9.1 Requirement coverage summary

| Domain | Requirement count |
|---|---:|
| ACT | 8 |
| AI | 9 |
| AST | 8 |
| DAT | 10 |
| DEV | 8 |
| ENT | 10 |
| EXP | 10 |
| FIN | 14 |
| GOV | 6 |
| IAM | 8 |
| INT | 6 |
| INV | 4 |
| LEA | 15 |
| LEG | 3 |
| MKT | 8 |
| MNT | 10 |
| OCC | 10 |
| OPS | 3 |
| P3 | 6 |
| POR | 10 |
| REN | 8 |
| REP | 9 |
| REV | 8 |
| **Total** | **191** |

The traceability register is a compact index, not a substitute for the domain data dictionary, API schema, detailed test plan or security design. Those artifacts should be linked to these IDs and versioned together.

# Part V — Detailed acceptance specifications for critical requirements

The following requirement cards illustrate the level of definition expected for implementation. They cover enterprise shell, navigation and portfolio context, leasing and occupancy, renewals, financial performance, expense, maintenance, marketing, asset/development, reporting/actions, identity, data, integration, governance, AI, P3/investor, legal and platform operations. Remaining requirements should use the same template before implementation is committed.

## ENT-001 — Provide a role-aware home workspace assembled from active roles and authorized data scopes.

**Priority:** Must  
**Personas:** P01–P16  
**Decision supported:** Role workspaces, common context, drilldown and reporting

### Problem and intended outcome

Fragmented workspaces force users to reconstruct context; deliver a consistent role-aware view and faster navigation. The intended outcome is an observable improvement in decision speed, decision consistency, execution quality or financial/operational performance; validate the baseline and causal contribution before claiming impact.

### Functional behavior

- Provide the capability described by the requirement in the authorized property/region/entity/partner scope.
- Preserve selected property, academic term, reporting period, comparison basis, filter and drill-down context as the user navigates.
- Distinguish actual, target, budget, forecast, commitment, estimate and provisional values wherever relevant.
- Display definition, scope, as-of timestamp, data freshness and known caveats for material figures.
- Provide a clear next step: investigate, compare, export, assign an action or open the authorized source record.
- Do not silently substitute zero for unknown/missing data or change a denominator without indicating it.

### UI acceptance criteria

- The relevant persona can find the capability from its role workspace without requiring a direct URL.
- Desktop supports a useful overview plus table/chart detail; tablet supports touch-friendly filters and drill-down; phone prioritizes summary, exceptions and focused actions.
- Controls have visible selected states, keyboard operation, labels and accessible focus order.
- Empty, loading, stale, partial and failed states are distinct and explain what the user can do next.
- If an export is available, it carries scope, filters, period, as-of date, definition/version and confidentiality marking.
- The UI never exposes a control whose server operation the caller is not authorized to perform.

### Source data and ownership

- **Candidate source:** Curated semantic layer and application profile/context store.
- **Proposed business owner:** Product owner + data governance lead (proposed).
- **Validation required:** confirm authoritative system, source field mapping, update cadence, business steward, reconciliation control and permitted detail.
- **Lineage:** every displayed fact must be traceable to dataset, load batch/source timestamp and approved calculation version.

### KPI / calculation contract

- **Related measures:** Adoption, task completion, time-to-insight, certified KPI coverage.
- The metric registry must define grain, time basis, numerator/denominator, inclusion/exclusion, aggregation, currency/unit, zero/missing behavior, effective date, owner, version and caveats.
- Calculation tests must include normal case, edge case, zero denominator, missing value, late-arriving event, duplicate/reversal and aggregation across properties.
- Percentages and rates must be recomputed from summed components at portfolio/region level, not averaged from property percentages unless the measure is explicitly defined as an unweighted average.

### API / service contract

- **Candidate service:** Workspace/context/saved-view services.
- Read operations use typed query parameters for scope, period, academic term, comparison, filters, sort, page and page size.
- Responses include `data`, `scope`, `period`, `asOf`, `freshness`, `definitionVersion`, `qualityStatus`, `warnings` and pagination metadata where applicable.
- Mutations (if any) are separate endpoints, require authorization, optimistic concurrency/idempotency where appropriate and append-only audit evidence.

### Permission rule

Active role plus server-side data scope. Scope checks are applied in the API and query layer for every request; changing an identifier in the browser must not broaden access. Exports, AI tools, saved views, drill-down and background jobs inherit the same authorization rules.

### Stale-data and failure behavior

- **Expected freshness:** Metric-level freshness; cached workspace config is not data freshness.
- **Failure contract:** Retain last valid view with stale label; fail independently by widget; never broaden scope.
- Surface the last successful load and affected source/domain. Keep unaffected modules available where possible. Never blend incomplete sources into a complete-looking KPI.

### Audit, retention and verification

- **Audit:** View/save/share/context/export events; retention per approved schedule. Record actor, timestamp, action, target, before/after state where applicable, scope, correlation ID and reason for sensitive changes.
- **Retention:** apply an approved schedule by data classification and record type; analytics telemetry should be minimized and should not retain resident-level personal data unless expressly required and approved.
- **Verification:** Persona snapshots, responsive tests, context E2E, scope negative tests. Add positive and negative authorization tests, stale-source tests, export parity tests and UI workflow tests.
- **Product telemetry:** workspace_opened, context_changed, saved_view_used, drilldown_started. Capture adoption and task outcomes using privacy-conscious events, not raw sensitive data.

### Dependencies and release notes

Dependencies normally include a certified data definition, source owner approval, role/scope mapping, API contract, test dataset and support/runbook owner. Where those dependencies are not available, mark the requirement blocked or deliver an explicitly synthetic/non-production version; do not represent a mock integration as a production integration.

---

## ENT-002 — Provide global context for portfolio, region, property, ownership entity, academic year, date range and comparison basis.

**Priority:** Must  
**Personas:** P01–P16  
**Decision supported:** Role workspaces, common context, drilldown and reporting

### Problem and intended outcome

Fragmented workspaces force users to reconstruct context; deliver a consistent role-aware view and faster navigation. The intended outcome is an observable improvement in decision speed, decision consistency, execution quality or financial/operational performance; validate the baseline and causal contribution before claiming impact.

### Functional behavior

- Provide the capability described by the requirement in the authorized property/region/entity/partner scope.
- Preserve selected property, academic term, reporting period, comparison basis, filter and drill-down context as the user navigates.
- Distinguish actual, target, budget, forecast, commitment, estimate and provisional values wherever relevant.
- Display definition, scope, as-of timestamp, data freshness and known caveats for material figures.
- Provide a clear next step: investigate, compare, export, assign an action or open the authorized source record.
- Do not silently substitute zero for unknown/missing data or change a denominator without indicating it.

### UI acceptance criteria

- The relevant persona can find the capability from its role workspace without requiring a direct URL.
- Desktop supports a useful overview plus table/chart detail; tablet supports touch-friendly filters and drill-down; phone prioritizes summary, exceptions and focused actions.
- Controls have visible selected states, keyboard operation, labels and accessible focus order.
- Empty, loading, stale, partial and failed states are distinct and explain what the user can do next.
- If an export is available, it carries scope, filters, period, as-of date, definition/version and confidentiality marking.
- The UI never exposes a control whose server operation the caller is not authorized to perform.

### Source data and ownership

- **Candidate source:** Curated semantic layer and application profile/context store.
- **Proposed business owner:** Product owner + data governance lead (proposed).
- **Validation required:** confirm authoritative system, source field mapping, update cadence, business steward, reconciliation control and permitted detail.
- **Lineage:** every displayed fact must be traceable to dataset, load batch/source timestamp and approved calculation version.

### KPI / calculation contract

- **Related measures:** Adoption, task completion, time-to-insight, certified KPI coverage.
- The metric registry must define grain, time basis, numerator/denominator, inclusion/exclusion, aggregation, currency/unit, zero/missing behavior, effective date, owner, version and caveats.
- Calculation tests must include normal case, edge case, zero denominator, missing value, late-arriving event, duplicate/reversal and aggregation across properties.
- Percentages and rates must be recomputed from summed components at portfolio/region level, not averaged from property percentages unless the measure is explicitly defined as an unweighted average.

### API / service contract

- **Candidate service:** Workspace/context/saved-view services.
- Read operations use typed query parameters for scope, period, academic term, comparison, filters, sort, page and page size.
- Responses include `data`, `scope`, `period`, `asOf`, `freshness`, `definitionVersion`, `qualityStatus`, `warnings` and pagination metadata where applicable.
- Mutations (if any) are separate endpoints, require authorization, optimistic concurrency/idempotency where appropriate and append-only audit evidence.

### Permission rule

Active role plus server-side data scope. Scope checks are applied in the API and query layer for every request; changing an identifier in the browser must not broaden access. Exports, AI tools, saved views, drill-down and background jobs inherit the same authorization rules.

### Stale-data and failure behavior

- **Expected freshness:** Metric-level freshness; cached workspace config is not data freshness.
- **Failure contract:** Retain last valid view with stale label; fail independently by widget; never broaden scope.
- Surface the last successful load and affected source/domain. Keep unaffected modules available where possible. Never blend incomplete sources into a complete-looking KPI.

### Audit, retention and verification

- **Audit:** View/save/share/context/export events; retention per approved schedule. Record actor, timestamp, action, target, before/after state where applicable, scope, correlation ID and reason for sensitive changes.
- **Retention:** apply an approved schedule by data classification and record type; analytics telemetry should be minimized and should not retain resident-level personal data unless expressly required and approved.
- **Verification:** Persona snapshots, responsive tests, context E2E, scope negative tests. Add positive and negative authorization tests, stale-source tests, export parity tests and UI workflow tests.
- **Product telemetry:** workspace_opened, context_changed, saved_view_used, drilldown_started. Capture adoption and task outcomes using privacy-conscious events, not raw sensitive data.

### Dependencies and release notes

Dependencies normally include a certified data definition, source owner approval, role/scope mapping, API contract, test dataset and support/runbook owner. Where those dependencies are not available, mark the requirement blocked or deliver an explicitly synthetic/non-production version; do not represent a mock integration as a production integration.

---

## ENT-005 — Display data freshness, source and metric definition for material metrics.

**Priority:** Must  
**Personas:** P01–P16  
**Decision supported:** Role workspaces, common context, drilldown and reporting

### Problem and intended outcome

Fragmented workspaces force users to reconstruct context; deliver a consistent role-aware view and faster navigation. The intended outcome is an observable improvement in decision speed, decision consistency, execution quality or financial/operational performance; validate the baseline and causal contribution before claiming impact.

### Functional behavior

- Provide the capability described by the requirement in the authorized property/region/entity/partner scope.
- Preserve selected property, academic term, reporting period, comparison basis, filter and drill-down context as the user navigates.
- Distinguish actual, target, budget, forecast, commitment, estimate and provisional values wherever relevant.
- Display definition, scope, as-of timestamp, data freshness and known caveats for material figures.
- Provide a clear next step: investigate, compare, export, assign an action or open the authorized source record.
- Do not silently substitute zero for unknown/missing data or change a denominator without indicating it.

### UI acceptance criteria

- The relevant persona can find the capability from its role workspace without requiring a direct URL.
- Desktop supports a useful overview plus table/chart detail; tablet supports touch-friendly filters and drill-down; phone prioritizes summary, exceptions and focused actions.
- Controls have visible selected states, keyboard operation, labels and accessible focus order.
- Empty, loading, stale, partial and failed states are distinct and explain what the user can do next.
- If an export is available, it carries scope, filters, period, as-of date, definition/version and confidentiality marking.
- The UI never exposes a control whose server operation the caller is not authorized to perform.

### Source data and ownership

- **Candidate source:** Curated semantic layer and application profile/context store.
- **Proposed business owner:** Product owner + data governance lead (proposed).
- **Validation required:** confirm authoritative system, source field mapping, update cadence, business steward, reconciliation control and permitted detail.
- **Lineage:** every displayed fact must be traceable to dataset, load batch/source timestamp and approved calculation version.

### KPI / calculation contract

- **Related measures:** Adoption, task completion, time-to-insight, certified KPI coverage.
- The metric registry must define grain, time basis, numerator/denominator, inclusion/exclusion, aggregation, currency/unit, zero/missing behavior, effective date, owner, version and caveats.
- Calculation tests must include normal case, edge case, zero denominator, missing value, late-arriving event, duplicate/reversal and aggregation across properties.
- Percentages and rates must be recomputed from summed components at portfolio/region level, not averaged from property percentages unless the measure is explicitly defined as an unweighted average.

### API / service contract

- **Candidate service:** Workspace/context/saved-view services.
- Read operations use typed query parameters for scope, period, academic term, comparison, filters, sort, page and page size.
- Responses include `data`, `scope`, `period`, `asOf`, `freshness`, `definitionVersion`, `qualityStatus`, `warnings` and pagination metadata where applicable.
- Mutations (if any) are separate endpoints, require authorization, optimistic concurrency/idempotency where appropriate and append-only audit evidence.

### Permission rule

Active role plus server-side data scope. Scope checks are applied in the API and query layer for every request; changing an identifier in the browser must not broaden access. Exports, AI tools, saved views, drill-down and background jobs inherit the same authorization rules.

### Stale-data and failure behavior

- **Expected freshness:** Metric-level freshness; cached workspace config is not data freshness.
- **Failure contract:** Retain last valid view with stale label; fail independently by widget; never broaden scope.
- Surface the last successful load and affected source/domain. Keep unaffected modules available where possible. Never blend incomplete sources into a complete-looking KPI.

### Audit, retention and verification

- **Audit:** View/save/share/context/export events; retention per approved schedule. Record actor, timestamp, action, target, before/after state where applicable, scope, correlation ID and reason for sensitive changes.
- **Retention:** apply an approved schedule by data classification and record type; analytics telemetry should be minimized and should not retain resident-level personal data unless expressly required and approved.
- **Verification:** Persona snapshots, responsive tests, context E2E, scope negative tests. Add positive and negative authorization tests, stale-source tests, export parity tests and UI workflow tests.
- **Product telemetry:** workspace_opened, context_changed, saved_view_used, drilldown_started. Capture adoption and task outcomes using privacy-conscious events, not raw sensitive data.

### Dependencies and release notes

Dependencies normally include a certified data definition, source owner approval, role/scope mapping, API contract, test dataset and support/runbook owner. Where those dependencies are not available, mark the requirement blocked or deliver an explicitly synthetic/non-production version; do not represent a mock integration as a production integration.

---

## ENT-006 — Support responsive desktop, tablet and phone layouts with task-appropriate hierarchy.

**Priority:** Must  
**Personas:** P01–P16  
**Decision supported:** Role workspaces, common context, drilldown and reporting

### Problem and intended outcome

Fragmented workspaces force users to reconstruct context; deliver a consistent role-aware view and faster navigation. The intended outcome is an observable improvement in decision speed, decision consistency, execution quality or financial/operational performance; validate the baseline and causal contribution before claiming impact.

### Functional behavior

- Provide the capability described by the requirement in the authorized property/region/entity/partner scope.
- Preserve selected property, academic term, reporting period, comparison basis, filter and drill-down context as the user navigates.
- Distinguish actual, target, budget, forecast, commitment, estimate and provisional values wherever relevant.
- Display definition, scope, as-of timestamp, data freshness and known caveats for material figures.
- Provide a clear next step: investigate, compare, export, assign an action or open the authorized source record.
- Do not silently substitute zero for unknown/missing data or change a denominator without indicating it.

### UI acceptance criteria

- The relevant persona can find the capability from its role workspace without requiring a direct URL.
- Desktop supports a useful overview plus table/chart detail; tablet supports touch-friendly filters and drill-down; phone prioritizes summary, exceptions and focused actions.
- Controls have visible selected states, keyboard operation, labels and accessible focus order.
- Empty, loading, stale, partial and failed states are distinct and explain what the user can do next.
- If an export is available, it carries scope, filters, period, as-of date, definition/version and confidentiality marking.
- The UI never exposes a control whose server operation the caller is not authorized to perform.

### Source data and ownership

- **Candidate source:** Curated semantic layer and application profile/context store.
- **Proposed business owner:** Product owner + data governance lead (proposed).
- **Validation required:** confirm authoritative system, source field mapping, update cadence, business steward, reconciliation control and permitted detail.
- **Lineage:** every displayed fact must be traceable to dataset, load batch/source timestamp and approved calculation version.

### KPI / calculation contract

- **Related measures:** Adoption, task completion, time-to-insight, certified KPI coverage.
- The metric registry must define grain, time basis, numerator/denominator, inclusion/exclusion, aggregation, currency/unit, zero/missing behavior, effective date, owner, version and caveats.
- Calculation tests must include normal case, edge case, zero denominator, missing value, late-arriving event, duplicate/reversal and aggregation across properties.
- Percentages and rates must be recomputed from summed components at portfolio/region level, not averaged from property percentages unless the measure is explicitly defined as an unweighted average.

### API / service contract

- **Candidate service:** Workspace/context/saved-view services.
- Read operations use typed query parameters for scope, period, academic term, comparison, filters, sort, page and page size.
- Responses include `data`, `scope`, `period`, `asOf`, `freshness`, `definitionVersion`, `qualityStatus`, `warnings` and pagination metadata where applicable.
- Mutations (if any) are separate endpoints, require authorization, optimistic concurrency/idempotency where appropriate and append-only audit evidence.

### Permission rule

Active role plus server-side data scope. Scope checks are applied in the API and query layer for every request; changing an identifier in the browser must not broaden access. Exports, AI tools, saved views, drill-down and background jobs inherit the same authorization rules.

### Stale-data and failure behavior

- **Expected freshness:** Metric-level freshness; cached workspace config is not data freshness.
- **Failure contract:** Retain last valid view with stale label; fail independently by widget; never broaden scope.
- Surface the last successful load and affected source/domain. Keep unaffected modules available where possible. Never blend incomplete sources into a complete-looking KPI.

### Audit, retention and verification

- **Audit:** View/save/share/context/export events; retention per approved schedule. Record actor, timestamp, action, target, before/after state where applicable, scope, correlation ID and reason for sensitive changes.
- **Retention:** apply an approved schedule by data classification and record type; analytics telemetry should be minimized and should not retain resident-level personal data unless expressly required and approved.
- **Verification:** Persona snapshots, responsive tests, context E2E, scope negative tests. Add positive and negative authorization tests, stale-source tests, export parity tests and UI workflow tests.
- **Product telemetry:** workspace_opened, context_changed, saved_view_used, drilldown_started. Capture adoption and task outcomes using privacy-conscious events, not raw sensitive data.

### Dependencies and release notes

Dependencies normally include a certified data definition, source owner approval, role/scope mapping, API contract, test dataset and support/runbook owner. Where those dependencies are not available, mark the requirement blocked or deliver an explicitly synthetic/non-production version; do not represent a mock integration as a production integration.

---

## POR-002 — Model property, phase, building, unit, room, bed and rentable inventory relationships.

**Priority:** Must  
**Personas:** P01–P16 as scoped  
**Decision supported:** Property/entity/ownership/partner hierarchy resolution

### Problem and intended outcome

Inconsistent property/entity mappings distort roll-ups; establish a canonical, historically correct hierarchy. The intended outcome is an observable improvement in decision speed, decision consistency, execution quality or financial/operational performance; validate the baseline and causal contribution before claiming impact.

### Functional behavior

- Provide the capability described by the requirement in the authorized property/region/entity/partner scope.
- Preserve selected property, academic term, reporting period, comparison basis, filter and drill-down context as the user navigates.
- Distinguish actual, target, budget, forecast, commitment, estimate and provisional values wherever relevant.
- Display definition, scope, as-of timestamp, data freshness and known caveats for material figures.
- Provide a clear next step: investigate, compare, export, assign an action or open the authorized source record.
- Do not silently substitute zero for unknown/missing data or change a denominator without indicating it.

### UI acceptance criteria

- The relevant persona can find the capability from its role workspace without requiring a direct URL.
- Desktop supports a useful overview plus table/chart detail; tablet supports touch-friendly filters and drill-down; phone prioritizes summary, exceptions and focused actions.
- Controls have visible selected states, keyboard operation, labels and accessible focus order.
- Empty, loading, stale, partial and failed states are distinct and explain what the user can do next.
- If an export is available, it carries scope, filters, period, as-of date, definition/version and confidentiality marking.
- The UI never exposes a control whose server operation the caller is not authorized to perform.

### Source data and ownership

- **Candidate source:** PMS/property master, asset register, legal entity/fund reference.
- **Proposed business owner:** Operations + Finance + Asset Management stewards (proposed).
- **Validation required:** confirm authoritative system, source field mapping, update cadence, business steward, reconciliation control and permitted detail.
- **Lineage:** every displayed fact must be traceable to dataset, load batch/source timestamp and approved calculation version.

### KPI / calculation contract

- **Related measures:** Hierarchy accuracy, unmatched keys, portfolio coverage.
- The metric registry must define grain, time basis, numerator/denominator, inclusion/exclusion, aggregation, currency/unit, zero/missing behavior, effective date, owner, version and caveats.
- Calculation tests must include normal case, edge case, zero denominator, missing value, late-arriving event, duplicate/reversal and aggregation across properties.
- Percentages and rates must be recomputed from summed components at portfolio/region level, not averaged from property percentages unless the measure is explicitly defined as an unweighted average.

### API / service contract

- **Candidate service:** Portfolio/property/hierarchy services.
- Read operations use typed query parameters for scope, period, academic term, comparison, filters, sort, page and page size.
- Responses include `data`, `scope`, `period`, `asOf`, `freshness`, `definitionVersion`, `qualityStatus`, `warnings` and pagination metadata where applicable.
- Mutations (if any) are separate endpoints, require authorization, optimistic concurrency/idempotency where appropriate and append-only audit evidence.

### Permission rule

Property, region, entity, fund, partner and project scopes. Scope checks are applied in the API and query layer for every request; changing an identifier in the browser must not broaden access. Exports, AI tools, saved views, drill-down and background jobs inherit the same authorization rules.

### Stale-data and failure behavior

- **Expected freshness:** Reference data on governed change schedule; effective dates preserved.
- **Failure contract:** Quarantine unknown mappings; never assign to a default entity/property.
- Surface the last successful load and affected source/domain. Keep unaffected modules available where possible. Never blend incomplete sources into a complete-looking KPI.

### Audit, retention and verification

- **Audit:** Master-data/hierarchy changes and scope updates; effective history. Record actor, timestamp, action, target, before/after state where applicable, scope, correlation ID and reason for sensitive changes.
- **Retention:** apply an approved schedule by data classification and record type; analytics telemetry should be minimized and should not retain resident-level personal data unless expressly required and approved.
- **Verification:** Referential integrity, hierarchy rollup and as-of tests. Add positive and negative authorization tests, stale-source tests, export parity tests and UI workflow tests.
- **Product telemetry:** property_profile_opened, hierarchy_filter_applied. Capture adoption and task outcomes using privacy-conscious events, not raw sensitive data.

### Dependencies and release notes

Dependencies normally include a certified data definition, source owner approval, role/scope mapping, API contract, test dataset and support/runbook owner. Where those dependencies are not available, mark the requirement blocked or deliver an explicitly synthetic/non-production version; do not represent a mock integration as a production integration.

---

## POR-003 — Separate property operation, legal ownership entity, fund/JV, manager and university partner.

**Priority:** Must  
**Personas:** P01–P16 as scoped  
**Decision supported:** Property/entity/ownership/partner hierarchy resolution

### Problem and intended outcome

Inconsistent property/entity mappings distort roll-ups; establish a canonical, historically correct hierarchy. The intended outcome is an observable improvement in decision speed, decision consistency, execution quality or financial/operational performance; validate the baseline and causal contribution before claiming impact.

### Functional behavior

- Provide the capability described by the requirement in the authorized property/region/entity/partner scope.
- Preserve selected property, academic term, reporting period, comparison basis, filter and drill-down context as the user navigates.
- Distinguish actual, target, budget, forecast, commitment, estimate and provisional values wherever relevant.
- Display definition, scope, as-of timestamp, data freshness and known caveats for material figures.
- Provide a clear next step: investigate, compare, export, assign an action or open the authorized source record.
- Do not silently substitute zero for unknown/missing data or change a denominator without indicating it.

### UI acceptance criteria

- The relevant persona can find the capability from its role workspace without requiring a direct URL.
- Desktop supports a useful overview plus table/chart detail; tablet supports touch-friendly filters and drill-down; phone prioritizes summary, exceptions and focused actions.
- Controls have visible selected states, keyboard operation, labels and accessible focus order.
- Empty, loading, stale, partial and failed states are distinct and explain what the user can do next.
- If an export is available, it carries scope, filters, period, as-of date, definition/version and confidentiality marking.
- The UI never exposes a control whose server operation the caller is not authorized to perform.

### Source data and ownership

- **Candidate source:** PMS/property master, asset register, legal entity/fund reference.
- **Proposed business owner:** Operations + Finance + Asset Management stewards (proposed).
- **Validation required:** confirm authoritative system, source field mapping, update cadence, business steward, reconciliation control and permitted detail.
- **Lineage:** every displayed fact must be traceable to dataset, load batch/source timestamp and approved calculation version.

### KPI / calculation contract

- **Related measures:** Hierarchy accuracy, unmatched keys, portfolio coverage.
- The metric registry must define grain, time basis, numerator/denominator, inclusion/exclusion, aggregation, currency/unit, zero/missing behavior, effective date, owner, version and caveats.
- Calculation tests must include normal case, edge case, zero denominator, missing value, late-arriving event, duplicate/reversal and aggregation across properties.
- Percentages and rates must be recomputed from summed components at portfolio/region level, not averaged from property percentages unless the measure is explicitly defined as an unweighted average.

### API / service contract

- **Candidate service:** Portfolio/property/hierarchy services.
- Read operations use typed query parameters for scope, period, academic term, comparison, filters, sort, page and page size.
- Responses include `data`, `scope`, `period`, `asOf`, `freshness`, `definitionVersion`, `qualityStatus`, `warnings` and pagination metadata where applicable.
- Mutations (if any) are separate endpoints, require authorization, optimistic concurrency/idempotency where appropriate and append-only audit evidence.

### Permission rule

Property, region, entity, fund, partner and project scopes. Scope checks are applied in the API and query layer for every request; changing an identifier in the browser must not broaden access. Exports, AI tools, saved views, drill-down and background jobs inherit the same authorization rules.

### Stale-data and failure behavior

- **Expected freshness:** Reference data on governed change schedule; effective dates preserved.
- **Failure contract:** Quarantine unknown mappings; never assign to a default entity/property.
- Surface the last successful load and affected source/domain. Keep unaffected modules available where possible. Never blend incomplete sources into a complete-looking KPI.

### Audit, retention and verification

- **Audit:** Master-data/hierarchy changes and scope updates; effective history. Record actor, timestamp, action, target, before/after state where applicable, scope, correlation ID and reason for sensitive changes.
- **Retention:** apply an approved schedule by data classification and record type; analytics telemetry should be minimized and should not retain resident-level personal data unless expressly required and approved.
- **Verification:** Referential integrity, hierarchy rollup and as-of tests. Add positive and negative authorization tests, stale-source tests, export parity tests and UI workflow tests.
- **Product telemetry:** property_profile_opened, hierarchy_filter_applied. Capture adoption and task outcomes using privacy-conscious events, not raw sensitive data.

### Dependencies and release notes

Dependencies normally include a certified data definition, source owner approval, role/scope mapping, API contract, test dataset and support/runbook owner. Where those dependencies are not available, mark the requirement blocked or deliver an explicitly synthetic/non-production version; do not represent a mock integration as a production integration.

---

## LEA-002 — Define and display funnel conversion rates with stage, cohort and date basis.

**Priority:** Must  
**Personas:** P05–P09; rollups P01–P04  
**Decision supported:** Generate, convert and execute leases at target pace and economics

### Problem and intended outcome

Funnel and pace are hard to compare across terms and properties; expose actionable leasing drivers and rent outcomes. The intended outcome is an observable improvement in decision speed, decision consistency, execution quality or financial/operational performance; validate the baseline and causal contribution before claiming impact.

### Functional behavior

- Provide the capability described by the requirement in the authorized property/region/entity/partner scope.
- Preserve selected property, academic term, reporting period, comparison basis, filter and drill-down context as the user navigates.
- Distinguish actual, target, budget, forecast, commitment, estimate and provisional values wherever relevant.
- Display definition, scope, as-of timestamp, data freshness and known caveats for material figures.
- Provide a clear next step: investigate, compare, export, assign an action or open the authorized source record.
- Do not silently substitute zero for unknown/missing data or change a denominator without indicating it.

### UI acceptance criteria

- The relevant persona can find the capability from its role workspace without requiring a direct URL.
- Desktop supports a useful overview plus table/chart detail; tablet supports touch-friendly filters and drill-down; phone prioritizes summary, exceptions and focused actions.
- Controls have visible selected states, keyboard operation, labels and accessible focus order.
- Empty, loading, stale, partial and failed states are distinct and explain what the user can do next.
- If an export is available, it carries scope, filters, period, as-of date, definition/version and confidentiality marking.
- The UI never exposes a control whose server operation the caller is not authorized to perform.

### Source data and ownership

- **Candidate source:** Leasing CRM, PMS lease records, marketing sources, approved targets.
- **Proposed business owner:** Leasing operations + Marketing; Finance for rent economics (proposed).
- **Validation required:** confirm authoritative system, source field mapping, update cadence, business steward, reconciliation control and permitted detail.
- **Lineage:** every displayed fact must be traceable to dataset, load batch/source timestamp and approved calculation version.

### KPI / calculation contract

- **Related measures:** Funnel conversion, pace, executed/net leased beds, rent, cancellation, stage aging.
- The metric registry must define grain, time basis, numerator/denominator, inclusion/exclusion, aggregation, currency/unit, zero/missing behavior, effective date, owner, version and caveats.
- Calculation tests must include normal case, edge case, zero denominator, missing value, late-arriving event, duplicate/reversal and aggregation across properties.
- Percentages and rates must be recomputed from summed components at portfolio/region level, not averaged from property percentages unless the measure is explicitly defined as an unweighted average.

### API / service contract

- **Candidate service:** Leasing funnel/pace/rent/cohort services.
- Read operations use typed query parameters for scope, period, academic term, comparison, filters, sort, page and page size.
- Responses include `data`, `scope`, `period`, `asOf`, `freshness`, `definitionVersion`, `qualityStatus`, `warnings` and pagination metadata where applicable.
- Mutations (if any) are separate endpoints, require authorization, optimistic concurrency/idempotency where appropriate and append-only audit evidence.

### Permission rule

Property/region scope; prospect detail restricted; aggregate metrics by role. Scope checks are applied in the API and query layer for every request; changing an identifier in the browser must not broaden access. Exports, AI tools, saved views, drill-down and background jobs inherit the same authorization rules.

### Stale-data and failure behavior

- **Expected freshness:** Operational source cadence; cohorts and targets carry as-of/version.
- **Failure contract:** Show missing stages and provisional cohorts; suppress misleading ratios.
- Surface the last successful load and affected source/domain. Keep unaffected modules available where possible. Never blend incomplete sources into a complete-looking KPI.

### Audit, retention and verification

- **Audit:** Prospect detail access, exports, cohort overrides. Record actor, timestamp, action, target, before/after state where applicable, scope, correlation ID and reason for sensitive changes.
- **Retention:** apply an approved schedule by data classification and record type; analytics telemetry should be minimized and should not retain resident-level personal data unless expressly required and approved.
- **Verification:** Cohort attribution, duplicates, reversals, bed/unit denominator tests. Add positive and negative authorization tests, stale-source tests, export parity tests and UI workflow tests.
- **Product telemetry:** leasing_view_opened, funnel_filter_used, pace_comparison_selected. Capture adoption and task outcomes using privacy-conscious events, not raw sensitive data.

### Dependencies and release notes

Dependencies normally include a certified data definition, source owner approval, role/scope mapping, API contract, test dataset and support/runbook owner. Where those dependencies are not available, mark the requirement blocked or deliver an explicitly synthetic/non-production version; do not represent a mock integration as a production integration.

---

## LEA-003 — Analyze leasing pace against target, budget, prior year and prior academic cycle.

**Priority:** Must  
**Personas:** P05–P09; rollups P01–P04  
**Decision supported:** Generate, convert and execute leases at target pace and economics

### Problem and intended outcome

Funnel and pace are hard to compare across terms and properties; expose actionable leasing drivers and rent outcomes. The intended outcome is an observable improvement in decision speed, decision consistency, execution quality or financial/operational performance; validate the baseline and causal contribution before claiming impact.

### Functional behavior

- Provide the capability described by the requirement in the authorized property/region/entity/partner scope.
- Preserve selected property, academic term, reporting period, comparison basis, filter and drill-down context as the user navigates.
- Distinguish actual, target, budget, forecast, commitment, estimate and provisional values wherever relevant.
- Display definition, scope, as-of timestamp, data freshness and known caveats for material figures.
- Provide a clear next step: investigate, compare, export, assign an action or open the authorized source record.
- Do not silently substitute zero for unknown/missing data or change a denominator without indicating it.

### UI acceptance criteria

- The relevant persona can find the capability from its role workspace without requiring a direct URL.
- Desktop supports a useful overview plus table/chart detail; tablet supports touch-friendly filters and drill-down; phone prioritizes summary, exceptions and focused actions.
- Controls have visible selected states, keyboard operation, labels and accessible focus order.
- Empty, loading, stale, partial and failed states are distinct and explain what the user can do next.
- If an export is available, it carries scope, filters, period, as-of date, definition/version and confidentiality marking.
- The UI never exposes a control whose server operation the caller is not authorized to perform.

### Source data and ownership

- **Candidate source:** Leasing CRM, PMS lease records, marketing sources, approved targets.
- **Proposed business owner:** Leasing operations + Marketing; Finance for rent economics (proposed).
- **Validation required:** confirm authoritative system, source field mapping, update cadence, business steward, reconciliation control and permitted detail.
- **Lineage:** every displayed fact must be traceable to dataset, load batch/source timestamp and approved calculation version.

### KPI / calculation contract

- **Related measures:** Funnel conversion, pace, executed/net leased beds, rent, cancellation, stage aging.
- The metric registry must define grain, time basis, numerator/denominator, inclusion/exclusion, aggregation, currency/unit, zero/missing behavior, effective date, owner, version and caveats.
- Calculation tests must include normal case, edge case, zero denominator, missing value, late-arriving event, duplicate/reversal and aggregation across properties.
- Percentages and rates must be recomputed from summed components at portfolio/region level, not averaged from property percentages unless the measure is explicitly defined as an unweighted average.

### API / service contract

- **Candidate service:** Leasing funnel/pace/rent/cohort services.
- Read operations use typed query parameters for scope, period, academic term, comparison, filters, sort, page and page size.
- Responses include `data`, `scope`, `period`, `asOf`, `freshness`, `definitionVersion`, `qualityStatus`, `warnings` and pagination metadata where applicable.
- Mutations (if any) are separate endpoints, require authorization, optimistic concurrency/idempotency where appropriate and append-only audit evidence.

### Permission rule

Property/region scope; prospect detail restricted; aggregate metrics by role. Scope checks are applied in the API and query layer for every request; changing an identifier in the browser must not broaden access. Exports, AI tools, saved views, drill-down and background jobs inherit the same authorization rules.

### Stale-data and failure behavior

- **Expected freshness:** Operational source cadence; cohorts and targets carry as-of/version.
- **Failure contract:** Show missing stages and provisional cohorts; suppress misleading ratios.
- Surface the last successful load and affected source/domain. Keep unaffected modules available where possible. Never blend incomplete sources into a complete-looking KPI.

### Audit, retention and verification

- **Audit:** Prospect detail access, exports, cohort overrides. Record actor, timestamp, action, target, before/after state where applicable, scope, correlation ID and reason for sensitive changes.
- **Retention:** apply an approved schedule by data classification and record type; analytics telemetry should be minimized and should not retain resident-level personal data unless expressly required and approved.
- **Verification:** Cohort attribution, duplicates, reversals, bed/unit denominator tests. Add positive and negative authorization tests, stale-source tests, export parity tests and UI workflow tests.
- **Product telemetry:** leasing_view_opened, funnel_filter_used, pace_comparison_selected. Capture adoption and task outcomes using privacy-conscious events, not raw sensitive data.

### Dependencies and release notes

Dependencies normally include a certified data definition, source owner approval, role/scope mapping, API contract, test dataset and support/runbook owner. Where those dependencies are not available, mark the requirement blocked or deliver an explicitly synthetic/non-production version; do not represent a mock integration as a production integration.

---

## LEA-007 — Show executed rent, asking rent, effective rent and concessions separately.

**Priority:** Must  
**Personas:** P05–P09; rollups P01–P04  
**Decision supported:** Generate, convert and execute leases at target pace and economics

### Problem and intended outcome

Funnel and pace are hard to compare across terms and properties; expose actionable leasing drivers and rent outcomes. The intended outcome is an observable improvement in decision speed, decision consistency, execution quality or financial/operational performance; validate the baseline and causal contribution before claiming impact.

### Functional behavior

- Provide the capability described by the requirement in the authorized property/region/entity/partner scope.
- Preserve selected property, academic term, reporting period, comparison basis, filter and drill-down context as the user navigates.
- Distinguish actual, target, budget, forecast, commitment, estimate and provisional values wherever relevant.
- Display definition, scope, as-of timestamp, data freshness and known caveats for material figures.
- Provide a clear next step: investigate, compare, export, assign an action or open the authorized source record.
- Do not silently substitute zero for unknown/missing data or change a denominator without indicating it.

### UI acceptance criteria

- The relevant persona can find the capability from its role workspace without requiring a direct URL.
- Desktop supports a useful overview plus table/chart detail; tablet supports touch-friendly filters and drill-down; phone prioritizes summary, exceptions and focused actions.
- Controls have visible selected states, keyboard operation, labels and accessible focus order.
- Empty, loading, stale, partial and failed states are distinct and explain what the user can do next.
- If an export is available, it carries scope, filters, period, as-of date, definition/version and confidentiality marking.
- The UI never exposes a control whose server operation the caller is not authorized to perform.

### Source data and ownership

- **Candidate source:** Leasing CRM, PMS lease records, marketing sources, approved targets.
- **Proposed business owner:** Leasing operations + Marketing; Finance for rent economics (proposed).
- **Validation required:** confirm authoritative system, source field mapping, update cadence, business steward, reconciliation control and permitted detail.
- **Lineage:** every displayed fact must be traceable to dataset, load batch/source timestamp and approved calculation version.

### KPI / calculation contract

- **Related measures:** Funnel conversion, pace, executed/net leased beds, rent, cancellation, stage aging.
- The metric registry must define grain, time basis, numerator/denominator, inclusion/exclusion, aggregation, currency/unit, zero/missing behavior, effective date, owner, version and caveats.
- Calculation tests must include normal case, edge case, zero denominator, missing value, late-arriving event, duplicate/reversal and aggregation across properties.
- Percentages and rates must be recomputed from summed components at portfolio/region level, not averaged from property percentages unless the measure is explicitly defined as an unweighted average.

### API / service contract

- **Candidate service:** Leasing funnel/pace/rent/cohort services.
- Read operations use typed query parameters for scope, period, academic term, comparison, filters, sort, page and page size.
- Responses include `data`, `scope`, `period`, `asOf`, `freshness`, `definitionVersion`, `qualityStatus`, `warnings` and pagination metadata where applicable.
- Mutations (if any) are separate endpoints, require authorization, optimistic concurrency/idempotency where appropriate and append-only audit evidence.

### Permission rule

Property/region scope; prospect detail restricted; aggregate metrics by role. Scope checks are applied in the API and query layer for every request; changing an identifier in the browser must not broaden access. Exports, AI tools, saved views, drill-down and background jobs inherit the same authorization rules.

### Stale-data and failure behavior

- **Expected freshness:** Operational source cadence; cohorts and targets carry as-of/version.
- **Failure contract:** Show missing stages and provisional cohorts; suppress misleading ratios.
- Surface the last successful load and affected source/domain. Keep unaffected modules available where possible. Never blend incomplete sources into a complete-looking KPI.

### Audit, retention and verification

- **Audit:** Prospect detail access, exports, cohort overrides. Record actor, timestamp, action, target, before/after state where applicable, scope, correlation ID and reason for sensitive changes.
- **Retention:** apply an approved schedule by data classification and record type; analytics telemetry should be minimized and should not retain resident-level personal data unless expressly required and approved.
- **Verification:** Cohort attribution, duplicates, reversals, bed/unit denominator tests. Add positive and negative authorization tests, stale-source tests, export parity tests and UI workflow tests.
- **Product telemetry:** leasing_view_opened, funnel_filter_used, pace_comparison_selected. Capture adoption and task outcomes using privacy-conscious events, not raw sensitive data.

### Dependencies and release notes

Dependencies normally include a certified data definition, source owner approval, role/scope mapping, API contract, test dataset and support/runbook owner. Where those dependencies are not available, mark the requirement blocked or deliver an explicitly synthetic/non-production version; do not represent a mock integration as a production integration.

---

## OCC-001 — Distinguish physical occupancy, leased occupancy, preleasing, economic occupancy and available inventory.

**Priority:** Must  
**Personas:** P05–P08, P11; rollups P01–P04  
**Decision supported:** Know occupied, leased, available, offline and future vacant inventory

### Problem and intended outcome

Inventory states and denominator differences obscure availability; provide date-effective occupancy clarity. The intended outcome is an observable improvement in decision speed, decision consistency, execution quality or financial/operational performance; validate the baseline and causal contribution before claiming impact.

### Functional behavior

- Provide the capability described by the requirement in the authorized property/region/entity/partner scope.
- Preserve selected property, academic term, reporting period, comparison basis, filter and drill-down context as the user navigates.
- Distinguish actual, target, budget, forecast, commitment, estimate and provisional values wherever relevant.
- Display definition, scope, as-of timestamp, data freshness and known caveats for material figures.
- Provide a clear next step: investigate, compare, export, assign an action or open the authorized source record.
- Do not silently substitute zero for unknown/missing data or change a denominator without indicating it.

### UI acceptance criteria

- The relevant persona can find the capability from its role workspace without requiring a direct URL.
- Desktop supports a useful overview plus table/chart detail; tablet supports touch-friendly filters and drill-down; phone prioritizes summary, exceptions and focused actions.
- Controls have visible selected states, keyboard operation, labels and accessible focus order.
- Empty, loading, stale, partial and failed states are distinct and explain what the user can do next.
- If an export is available, it carries scope, filters, period, as-of date, definition/version and confidentiality marking.
- The UI never exposes a control whose server operation the caller is not authorized to perform.

### Source data and ownership

- **Candidate source:** PMS inventory/bed/unit, lease status, move-in/out, maintenance readiness.
- **Proposed business owner:** Property operations + Leasing data steward (proposed).
- **Validation required:** confirm authoritative system, source field mapping, update cadence, business steward, reconciliation control and permitted detail.
- **Lineage:** every displayed fact must be traceable to dataset, load batch/source timestamp and approved calculation version.

### KPI / calculation contract

- **Related measures:** Rentable beds, physical/leased/prelease occupancy, vacancy days, offline and turn time.
- The metric registry must define grain, time basis, numerator/denominator, inclusion/exclusion, aggregation, currency/unit, zero/missing behavior, effective date, owner, version and caveats.
- Calculation tests must include normal case, edge case, zero denominator, missing value, late-arriving event, duplicate/reversal and aggregation across properties.
- Percentages and rates must be recomputed from summed components at portfolio/region level, not averaged from property percentages unless the measure is explicitly defined as an unweighted average.

### API / service contract

- **Candidate service:** Inventory/occupancy/availability services.
- Read operations use typed query parameters for scope, period, academic term, comparison, filters, sort, page and page size.
- Responses include `data`, `scope`, `period`, `asOf`, `freshness`, `definitionVersion`, `qualityStatus`, `warnings` and pagination metadata where applicable.
- Mutations (if any) are separate endpoints, require authorization, optimistic concurrency/idempotency where appropriate and append-only audit evidence.

### Permission rule

Property/region; bed-level detail limited to assigned operations roles. Scope checks are applied in the API and query layer for every request; changing an identifier in the browser must not broaden access. Exports, AI tools, saved views, drill-down and background jobs inherit the same authorization rules.

### Stale-data and failure behavior

- **Expected freshness:** Daily snapshot minimum; event-driven only where source supports.
- **Failure contract:** Unknown/stale distinct from zero; no false availability if status feed absent.
- Surface the last successful load and affected source/domain. Keep unaffected modules available where possible. Never blend incomplete sources into a complete-looking KPI.

### Audit, retention and verification

- **Audit:** Manual status overrides and availability adjustments. Record actor, timestamp, action, target, before/after state where applicable, scope, correlation ID and reason for sensitive changes.
- **Retention:** apply an approved schedule by data classification and record type; analytics telemetry should be minimized and should not retain resident-level personal data unless expressly required and approved.
- **Verification:** Bed/unit allocation, overlapping lease, offline denominator, effective-date tests. Add positive and negative authorization tests, stale-source tests, export parity tests and UI workflow tests.
- **Product telemetry:** occupancy_view_opened, inventory_drilldown. Capture adoption and task outcomes using privacy-conscious events, not raw sensitive data.

### Dependencies and release notes

Dependencies normally include a certified data definition, source owner approval, role/scope mapping, API contract, test dataset and support/runbook owner. Where those dependencies are not available, mark the requirement blocked or deliver an explicitly synthetic/non-production version; do not represent a mock integration as a production integration.

---

## OCC-004 — Track inventory states: vacant, leased future, notice, make-ready, ready, held and offline.

**Priority:** Must  
**Personas:** P05–P08, P11; rollups P01–P04  
**Decision supported:** Know occupied, leased, available, offline and future vacant inventory

### Problem and intended outcome

Inventory states and denominator differences obscure availability; provide date-effective occupancy clarity. The intended outcome is an observable improvement in decision speed, decision consistency, execution quality or financial/operational performance; validate the baseline and causal contribution before claiming impact.

### Functional behavior

- Provide the capability described by the requirement in the authorized property/region/entity/partner scope.
- Preserve selected property, academic term, reporting period, comparison basis, filter and drill-down context as the user navigates.
- Distinguish actual, target, budget, forecast, commitment, estimate and provisional values wherever relevant.
- Display definition, scope, as-of timestamp, data freshness and known caveats for material figures.
- Provide a clear next step: investigate, compare, export, assign an action or open the authorized source record.
- Do not silently substitute zero for unknown/missing data or change a denominator without indicating it.

### UI acceptance criteria

- The relevant persona can find the capability from its role workspace without requiring a direct URL.
- Desktop supports a useful overview plus table/chart detail; tablet supports touch-friendly filters and drill-down; phone prioritizes summary, exceptions and focused actions.
- Controls have visible selected states, keyboard operation, labels and accessible focus order.
- Empty, loading, stale, partial and failed states are distinct and explain what the user can do next.
- If an export is available, it carries scope, filters, period, as-of date, definition/version and confidentiality marking.
- The UI never exposes a control whose server operation the caller is not authorized to perform.

### Source data and ownership

- **Candidate source:** PMS inventory/bed/unit, lease status, move-in/out, maintenance readiness.
- **Proposed business owner:** Property operations + Leasing data steward (proposed).
- **Validation required:** confirm authoritative system, source field mapping, update cadence, business steward, reconciliation control and permitted detail.
- **Lineage:** every displayed fact must be traceable to dataset, load batch/source timestamp and approved calculation version.

### KPI / calculation contract

- **Related measures:** Rentable beds, physical/leased/prelease occupancy, vacancy days, offline and turn time.
- The metric registry must define grain, time basis, numerator/denominator, inclusion/exclusion, aggregation, currency/unit, zero/missing behavior, effective date, owner, version and caveats.
- Calculation tests must include normal case, edge case, zero denominator, missing value, late-arriving event, duplicate/reversal and aggregation across properties.
- Percentages and rates must be recomputed from summed components at portfolio/region level, not averaged from property percentages unless the measure is explicitly defined as an unweighted average.

### API / service contract

- **Candidate service:** Inventory/occupancy/availability services.
- Read operations use typed query parameters for scope, period, academic term, comparison, filters, sort, page and page size.
- Responses include `data`, `scope`, `period`, `asOf`, `freshness`, `definitionVersion`, `qualityStatus`, `warnings` and pagination metadata where applicable.
- Mutations (if any) are separate endpoints, require authorization, optimistic concurrency/idempotency where appropriate and append-only audit evidence.

### Permission rule

Property/region; bed-level detail limited to assigned operations roles. Scope checks are applied in the API and query layer for every request; changing an identifier in the browser must not broaden access. Exports, AI tools, saved views, drill-down and background jobs inherit the same authorization rules.

### Stale-data and failure behavior

- **Expected freshness:** Daily snapshot minimum; event-driven only where source supports.
- **Failure contract:** Unknown/stale distinct from zero; no false availability if status feed absent.
- Surface the last successful load and affected source/domain. Keep unaffected modules available where possible. Never blend incomplete sources into a complete-looking KPI.

### Audit, retention and verification

- **Audit:** Manual status overrides and availability adjustments. Record actor, timestamp, action, target, before/after state where applicable, scope, correlation ID and reason for sensitive changes.
- **Retention:** apply an approved schedule by data classification and record type; analytics telemetry should be minimized and should not retain resident-level personal data unless expressly required and approved.
- **Verification:** Bed/unit allocation, overlapping lease, offline denominator, effective-date tests. Add positive and negative authorization tests, stale-source tests, export parity tests and UI workflow tests.
- **Product telemetry:** occupancy_view_opened, inventory_drilldown. Capture adoption and task outcomes using privacy-conscious events, not raw sensitive data.

### Dependencies and release notes

Dependencies normally include a certified data definition, source owner approval, role/scope mapping, API contract, test dataset and support/runbook owner. Where those dependencies are not available, mark the requirement blocked or deliver an explicitly synthetic/non-production version; do not represent a mock integration as a production integration.

---

## OCC-005 — Forecast future vacancy and availability using lease dates, notice and status rules.

**Priority:** Must  
**Personas:** P05–P08, P11; rollups P01–P04  
**Decision supported:** Know occupied, leased, available, offline and future vacant inventory

### Problem and intended outcome

Inventory states and denominator differences obscure availability; provide date-effective occupancy clarity. The intended outcome is an observable improvement in decision speed, decision consistency, execution quality or financial/operational performance; validate the baseline and causal contribution before claiming impact.

### Functional behavior

- Provide the capability described by the requirement in the authorized property/region/entity/partner scope.
- Preserve selected property, academic term, reporting period, comparison basis, filter and drill-down context as the user navigates.
- Distinguish actual, target, budget, forecast, commitment, estimate and provisional values wherever relevant.
- Display definition, scope, as-of timestamp, data freshness and known caveats for material figures.
- Provide a clear next step: investigate, compare, export, assign an action or open the authorized source record.
- Do not silently substitute zero for unknown/missing data or change a denominator without indicating it.

### UI acceptance criteria

- The relevant persona can find the capability from its role workspace without requiring a direct URL.
- Desktop supports a useful overview plus table/chart detail; tablet supports touch-friendly filters and drill-down; phone prioritizes summary, exceptions and focused actions.
- Controls have visible selected states, keyboard operation, labels and accessible focus order.
- Empty, loading, stale, partial and failed states are distinct and explain what the user can do next.
- If an export is available, it carries scope, filters, period, as-of date, definition/version and confidentiality marking.
- The UI never exposes a control whose server operation the caller is not authorized to perform.

### Source data and ownership

- **Candidate source:** PMS inventory/bed/unit, lease status, move-in/out, maintenance readiness.
- **Proposed business owner:** Property operations + Leasing data steward (proposed).
- **Validation required:** confirm authoritative system, source field mapping, update cadence, business steward, reconciliation control and permitted detail.
- **Lineage:** every displayed fact must be traceable to dataset, load batch/source timestamp and approved calculation version.

### KPI / calculation contract

- **Related measures:** Rentable beds, physical/leased/prelease occupancy, vacancy days, offline and turn time.
- The metric registry must define grain, time basis, numerator/denominator, inclusion/exclusion, aggregation, currency/unit, zero/missing behavior, effective date, owner, version and caveats.
- Calculation tests must include normal case, edge case, zero denominator, missing value, late-arriving event, duplicate/reversal and aggregation across properties.
- Percentages and rates must be recomputed from summed components at portfolio/region level, not averaged from property percentages unless the measure is explicitly defined as an unweighted average.

### API / service contract

- **Candidate service:** Inventory/occupancy/availability services.
- Read operations use typed query parameters for scope, period, academic term, comparison, filters, sort, page and page size.
- Responses include `data`, `scope`, `period`, `asOf`, `freshness`, `definitionVersion`, `qualityStatus`, `warnings` and pagination metadata where applicable.
- Mutations (if any) are separate endpoints, require authorization, optimistic concurrency/idempotency where appropriate and append-only audit evidence.

### Permission rule

Property/region; bed-level detail limited to assigned operations roles. Scope checks are applied in the API and query layer for every request; changing an identifier in the browser must not broaden access. Exports, AI tools, saved views, drill-down and background jobs inherit the same authorization rules.

### Stale-data and failure behavior

- **Expected freshness:** Daily snapshot minimum; event-driven only where source supports.
- **Failure contract:** Unknown/stale distinct from zero; no false availability if status feed absent.
- Surface the last successful load and affected source/domain. Keep unaffected modules available where possible. Never blend incomplete sources into a complete-looking KPI.

### Audit, retention and verification

- **Audit:** Manual status overrides and availability adjustments. Record actor, timestamp, action, target, before/after state where applicable, scope, correlation ID and reason for sensitive changes.
- **Retention:** apply an approved schedule by data classification and record type; analytics telemetry should be minimized and should not retain resident-level personal data unless expressly required and approved.
- **Verification:** Bed/unit allocation, overlapping lease, offline denominator, effective-date tests. Add positive and negative authorization tests, stale-source tests, export parity tests and UI workflow tests.
- **Product telemetry:** occupancy_view_opened, inventory_drilldown. Capture adoption and task outcomes using privacy-conscious events, not raw sensitive data.

### Dependencies and release notes

Dependencies normally include a certified data definition, source owner approval, role/scope mapping, API contract, test dataset and support/runbook owner. Where those dependencies are not available, mark the requirement blocked or deliver an explicitly synthetic/non-production version; do not represent a mock integration as a production integration.

---

## REN-002 — Define renewal rate with explicit eligible denominator and measurement window.

**Priority:** Must  
**Personas:** P05–P08; rollups P01–P04  
**Decision supported:** Manage expiring cohorts and retention economics

### Problem and intended outcome

Renewal cohorts and pending decisions are easy to misread; expose eligibility, pipeline and retention economics. The intended outcome is an observable improvement in decision speed, decision consistency, execution quality or financial/operational performance; validate the baseline and causal contribution before claiming impact.

### Functional behavior

- Provide the capability described by the requirement in the authorized property/region/entity/partner scope.
- Preserve selected property, academic term, reporting period, comparison basis, filter and drill-down context as the user navigates.
- Distinguish actual, target, budget, forecast, commitment, estimate and provisional values wherever relevant.
- Display definition, scope, as-of timestamp, data freshness and known caveats for material figures.
- Provide a clear next step: investigate, compare, export, assign an action or open the authorized source record.
- Do not silently substitute zero for unknown/missing data or change a denominator without indicating it.

### UI acceptance criteria

- The relevant persona can find the capability from its role workspace without requiring a direct URL.
- Desktop supports a useful overview plus table/chart detail; tablet supports touch-friendly filters and drill-down; phone prioritizes summary, exceptions and focused actions.
- Controls have visible selected states, keyboard operation, labels and accessible focus order.
- Empty, loading, stale, partial and failed states are distinct and explain what the user can do next.
- If an export is available, it carries scope, filters, period, as-of date, definition/version and confidentiality marking.
- The UI never exposes a control whose server operation the caller is not authorized to perform.

### Source data and ownership

- **Candidate source:** Lease expirations, renewal offers/responses, executed renewal and move-out.
- **Proposed business owner:** Leasing operations + Property operations; Finance validates economics.
- **Validation required:** confirm authoritative system, source field mapping, update cadence, business steward, reconciliation control and permitted detail.
- **Lineage:** every displayed fact must be traceable to dataset, load batch/source timestamp and approved calculation version.

### KPI / calculation contract

- **Related measures:** Eligible beds, offers, response, renewal conversion and retention yield.
- The metric registry must define grain, time basis, numerator/denominator, inclusion/exclusion, aggregation, currency/unit, zero/missing behavior, effective date, owner, version and caveats.
- Calculation tests must include normal case, edge case, zero denominator, missing value, late-arriving event, duplicate/reversal and aggregation across properties.
- Percentages and rates must be recomputed from summed components at portfolio/region level, not averaged from property percentages unless the measure is explicitly defined as an unweighted average.

### API / service contract

- **Candidate service:** Renewal cohort/pipeline/retention service.
- Read operations use typed query parameters for scope, period, academic term, comparison, filters, sort, page and page size.
- Responses include `data`, `scope`, `period`, `asOf`, `freshness`, `definitionVersion`, `qualityStatus`, `warnings` and pagination metadata where applicable.
- Mutations (if any) are separate endpoints, require authorization, optimistic concurrency/idempotency where appropriate and append-only audit evidence.

### Permission rule

Property/region; identity minimized and restricted. Scope checks are applied in the API and query layer for every request; changing an identifier in the browser must not broaden access. Exports, AI tools, saved views, drill-down and background jobs inherit the same authorization rules.

### Stale-data and failure behavior

- **Expected freshness:** Daily or source-supported; cohort maturity visible.
- **Failure contract:** Pending is not declined; immature cohort is provisional.
- Surface the last successful load and affected source/domain. Keep unaffected modules available where possible. Never blend incomplete sources into a complete-looking KPI.

### Audit, retention and verification

- **Audit:** Offer overrides, definitions, exports and personal-data access. Record actor, timestamp, action, target, before/after state where applicable, scope, correlation ID and reason for sensitive changes.
- **Retention:** apply an approved schedule by data classification and record type; analytics telemetry should be minimized and should not retain resident-level personal data unless expressly required and approved.
- **Verification:** Eligibility, transfer, cohort maturity and late-event tests. Add positive and negative authorization tests, stale-source tests, export parity tests and UI workflow tests.
- **Product telemetry:** renewal_cohort_opened, renewal_exception_reviewed. Capture adoption and task outcomes using privacy-conscious events, not raw sensitive data.

### Dependencies and release notes

Dependencies normally include a certified data definition, source owner approval, role/scope mapping, API contract, test dataset and support/runbook owner. Where those dependencies are not available, mark the requirement blocked or deliver an explicitly synthetic/non-production version; do not represent a mock integration as a production integration.

---

## REV-001 — Separate gross potential rent, contracted rent, concessions, net/effective rent and recognized revenue.

**Priority:** Must  
**Personas:** P03–P06, P08; summaries P01/P04/P05  
**Decision supported:** Connect contracted/recognized revenue to collectible cash

### Problem and intended outcome

Contracted rent, revenue and cash are conflated; separate revenue lifecycle stages and expose collection risk. The intended outcome is an observable improvement in decision speed, decision consistency, execution quality or financial/operational performance; validate the baseline and causal contribution before claiming impact.

### Functional behavior

- Provide the capability described by the requirement in the authorized property/region/entity/partner scope.
- Preserve selected property, academic term, reporting period, comparison basis, filter and drill-down context as the user navigates.
- Distinguish actual, target, budget, forecast, commitment, estimate and provisional values wherever relevant.
- Display definition, scope, as-of timestamp, data freshness and known caveats for material figures.
- Provide a clear next step: investigate, compare, export, assign an action or open the authorized source record.
- Do not silently substitute zero for unknown/missing data or change a denominator without indicating it.

### UI acceptance criteria

- The relevant persona can find the capability from its role workspace without requiring a direct URL.
- Desktop supports a useful overview plus table/chart detail; tablet supports touch-friendly filters and drill-down; phone prioritizes summary, exceptions and focused actions.
- Controls have visible selected states, keyboard operation, labels and accessible focus order.
- Empty, loading, stale, partial and failed states are distinct and explain what the user can do next.
- If an export is available, it carries scope, filters, period, as-of date, definition/version and confidentiality marking.
- The UI never exposes a control whose server operation the caller is not authorized to perform.

### Source data and ownership

- **Candidate source:** GL/ERP, AR subledger, PMS charges/credits and collection status.
- **Proposed business owner:** Controller/AR + Property Finance (proposed).
- **Validation required:** confirm authoritative system, source field mapping, update cadence, business steward, reconciliation control and permitted detail.
- **Lineage:** every displayed fact must be traceable to dataset, load batch/source timestamp and approved calculation version.

### KPI / calculation contract

- **Related measures:** Effective rent, recognized revenue, AR aging, collections, bad debt.
- The metric registry must define grain, time basis, numerator/denominator, inclusion/exclusion, aggregation, currency/unit, zero/missing behavior, effective date, owner, version and caveats.
- Calculation tests must include normal case, edge case, zero denominator, missing value, late-arriving event, duplicate/reversal and aggregation across properties.
- Percentages and rates must be recomputed from summed components at portfolio/region level, not averaged from property percentages unless the measure is explicitly defined as an unweighted average.

### API / service contract

- **Candidate service:** Revenue/receivable/collection services.
- Read operations use typed query parameters for scope, period, academic term, comparison, filters, sort, page and page size.
- Responses include `data`, `scope`, `period`, `asOf`, `freshness`, `definitionVersion`, `qualityStatus`, `warnings` and pagination metadata where applicable.
- Mutations (if any) are separate endpoints, require authorization, optimistic concurrency/idempotency where appropriate and append-only audit evidence.

### Permission rule

Finance scope; personal account detail only for authorized roles. Scope checks are applied in the API and query layer for every request; changing an identifier in the browser must not broaden access. Exports, AI tools, saved views, drill-down and background jobs inherit the same authorization rules.

### Stale-data and failure behavior

- **Expected freshness:** GL/AR posting and close cadence; source timestamp shown.
- **Failure contract:** Separate posted/pending/estimated/missing; never infer cash received.
- Surface the last successful load and affected source/domain. Keep unaffected modules available where possible. Never blend incomplete sources into a complete-looking KPI.

### Audit, retention and verification

- **Audit:** AR detail, exports, write-offs and adjustments. Record actor, timestamp, action, target, before/after state where applicable, scope, correlation ID and reason for sensitive changes.
- **Retention:** apply an approved schedule by data classification and record type; analytics telemetry should be minimized and should not retain resident-level personal data unless expressly required and approved.
- **Verification:** GL reconciliation, sign conventions, aging and cut-off tests. Add positive and negative authorization tests, stale-source tests, export parity tests and UI workflow tests.
- **Product telemetry:** revenue_view_opened, aging_bucket_selected, transaction_drilldown. Capture adoption and task outcomes using privacy-conscious events, not raw sensitive data.

### Dependencies and release notes

Dependencies normally include a certified data definition, source owner approval, role/scope mapping, API contract, test dataset and support/runbook owner. Where those dependencies are not available, mark the requirement blocked or deliver an explicitly synthetic/non-production version; do not represent a mock integration as a production integration.

---

## REV-002 — Track receivables, collections, delinquency and aging at authorized aggregate/detail levels.

**Priority:** Must  
**Personas:** P03–P06, P08; summaries P01/P04/P05  
**Decision supported:** Connect contracted/recognized revenue to collectible cash

### Problem and intended outcome

Contracted rent, revenue and cash are conflated; separate revenue lifecycle stages and expose collection risk. The intended outcome is an observable improvement in decision speed, decision consistency, execution quality or financial/operational performance; validate the baseline and causal contribution before claiming impact.

### Functional behavior

- Provide the capability described by the requirement in the authorized property/region/entity/partner scope.
- Preserve selected property, academic term, reporting period, comparison basis, filter and drill-down context as the user navigates.
- Distinguish actual, target, budget, forecast, commitment, estimate and provisional values wherever relevant.
- Display definition, scope, as-of timestamp, data freshness and known caveats for material figures.
- Provide a clear next step: investigate, compare, export, assign an action or open the authorized source record.
- Do not silently substitute zero for unknown/missing data or change a denominator without indicating it.

### UI acceptance criteria

- The relevant persona can find the capability from its role workspace without requiring a direct URL.
- Desktop supports a useful overview plus table/chart detail; tablet supports touch-friendly filters and drill-down; phone prioritizes summary, exceptions and focused actions.
- Controls have visible selected states, keyboard operation, labels and accessible focus order.
- Empty, loading, stale, partial and failed states are distinct and explain what the user can do next.
- If an export is available, it carries scope, filters, period, as-of date, definition/version and confidentiality marking.
- The UI never exposes a control whose server operation the caller is not authorized to perform.

### Source data and ownership

- **Candidate source:** GL/ERP, AR subledger, PMS charges/credits and collection status.
- **Proposed business owner:** Controller/AR + Property Finance (proposed).
- **Validation required:** confirm authoritative system, source field mapping, update cadence, business steward, reconciliation control and permitted detail.
- **Lineage:** every displayed fact must be traceable to dataset, load batch/source timestamp and approved calculation version.

### KPI / calculation contract

- **Related measures:** Effective rent, recognized revenue, AR aging, collections, bad debt.
- The metric registry must define grain, time basis, numerator/denominator, inclusion/exclusion, aggregation, currency/unit, zero/missing behavior, effective date, owner, version and caveats.
- Calculation tests must include normal case, edge case, zero denominator, missing value, late-arriving event, duplicate/reversal and aggregation across properties.
- Percentages and rates must be recomputed from summed components at portfolio/region level, not averaged from property percentages unless the measure is explicitly defined as an unweighted average.

### API / service contract

- **Candidate service:** Revenue/receivable/collection services.
- Read operations use typed query parameters for scope, period, academic term, comparison, filters, sort, page and page size.
- Responses include `data`, `scope`, `period`, `asOf`, `freshness`, `definitionVersion`, `qualityStatus`, `warnings` and pagination metadata where applicable.
- Mutations (if any) are separate endpoints, require authorization, optimistic concurrency/idempotency where appropriate and append-only audit evidence.

### Permission rule

Finance scope; personal account detail only for authorized roles. Scope checks are applied in the API and query layer for every request; changing an identifier in the browser must not broaden access. Exports, AI tools, saved views, drill-down and background jobs inherit the same authorization rules.

### Stale-data and failure behavior

- **Expected freshness:** GL/AR posting and close cadence; source timestamp shown.
- **Failure contract:** Separate posted/pending/estimated/missing; never infer cash received.
- Surface the last successful load and affected source/domain. Keep unaffected modules available where possible. Never blend incomplete sources into a complete-looking KPI.

### Audit, retention and verification

- **Audit:** AR detail, exports, write-offs and adjustments. Record actor, timestamp, action, target, before/after state where applicable, scope, correlation ID and reason for sensitive changes.
- **Retention:** apply an approved schedule by data classification and record type; analytics telemetry should be minimized and should not retain resident-level personal data unless expressly required and approved.
- **Verification:** GL reconciliation, sign conventions, aging and cut-off tests. Add positive and negative authorization tests, stale-source tests, export parity tests and UI workflow tests.
- **Product telemetry:** revenue_view_opened, aging_bucket_selected, transaction_drilldown. Capture adoption and task outcomes using privacy-conscious events, not raw sensitive data.

### Dependencies and release notes

Dependencies normally include a certified data definition, source owner approval, role/scope mapping, API contract, test dataset and support/runbook owner. Where those dependencies are not available, mark the requirement blocked or deliver an explicitly synthetic/non-production version; do not represent a mock integration as a production integration.

---

## FIN-002 — Maintain approved account-to-management-report mappings.

**Priority:** Must  
**Personas:** P01–P05, P13/P14 selectively  
**Decision supported:** Explain actual/budget/forecast/committed and material variances

### Problem and intended outcome

Finance data are manually reconciled and variances unexplained; create controlled, versioned statements and driver bridges. The intended outcome is an observable improvement in decision speed, decision consistency, execution quality or financial/operational performance; validate the baseline and causal contribution before claiming impact.

### Functional behavior

- Provide the capability described by the requirement in the authorized property/region/entity/partner scope.
- Preserve selected property, academic term, reporting period, comparison basis, filter and drill-down context as the user navigates.
- Distinguish actual, target, budget, forecast, commitment, estimate and provisional values wherever relevant.
- Display definition, scope, as-of timestamp, data freshness and known caveats for material figures.
- Provide a clear next step: investigate, compare, export, assign an action or open the authorized source record.
- Do not silently substitute zero for unknown/missing data or change a denominator without indicating it.

### UI acceptance criteria

- The relevant persona can find the capability from its role workspace without requiring a direct URL.
- Desktop supports a useful overview plus table/chart detail; tablet supports touch-friendly filters and drill-down; phone prioritizes summary, exceptions and focused actions.
- Controls have visible selected states, keyboard operation, labels and accessible focus order.
- Empty, loading, stale, partial and failed states are distinct and explain what the user can do next.
- If an export is available, it carries scope, filters, period, as-of date, definition/version and confidentiality marking.
- The UI never exposes a control whose server operation the caller is not authorized to perform.

### Source data and ownership

- **Candidate source:** GL/ERP, approved budgets, forecast versions, AP/AR, mappings.
- **Proposed business owner:** CFO/Controller/FP&A (proposed).
- **Validation required:** confirm authoritative system, source field mapping, update cadence, business steward, reconciliation control and permitted detail.
- **Lineage:** every displayed fact must be traceable to dataset, load batch/source timestamp and approved calculation version.

### KPI / calculation contract

- **Related measures:** Revenue, OpEx, NOI, margin, variance, forecast error, close status.
- The metric registry must define grain, time basis, numerator/denominator, inclusion/exclusion, aggregation, currency/unit, zero/missing behavior, effective date, owner, version and caveats.
- Calculation tests must include normal case, edge case, zero denominator, missing value, late-arriving event, duplicate/reversal and aggregation across properties.
- Percentages and rates must be recomputed from summed components at portfolio/region level, not averaged from property percentages unless the measure is explicitly defined as an unweighted average.

### API / service contract

- **Candidate service:** P&L/variance/budget/forecast/close services.
- Read operations use typed query parameters for scope, period, academic term, comparison, filters, sort, page and page size.
- Responses include `data`, `scope`, `period`, `asOf`, `freshness`, `definitionVersion`, `qualityStatus`, `warnings` and pagination metadata where applicable.
- Mutations (if any) are separate endpoints, require authorization, optimistic concurrency/idempotency where appropriate and append-only audit evidence.

### Permission rule

Property/entity/fund; transaction detail restricted to finance roles. Scope checks are applied in the API and query layer for every request; changing an identifier in the browser must not broaden access. Exports, AI tools, saved views, drill-down and background jobs inherit the same authorization rules.

### Stale-data and failure behavior

- **Expected freshness:** Actuals show posting/close status; budget/forecast versioned.
- **Failure contract:** Never blend posted/unposted or actual/commitments without labels.
- Surface the last successful load and affected source/domain. Keep unaffected modules available where possible. Never blend incomplete sources into a complete-looking KPI.

### Audit, retention and verification

- **Audit:** Mapping, budget, forecast, close, export and approval events. Record actor, timestamp, action, target, before/after state where applicable, scope, correlation ID and reason for sensitive changes.
- **Retention:** apply an approved schedule by data classification and record type; analytics telemetry should be minimized and should not retain resident-level personal data unless expressly required and approved.
- **Verification:** Debit/credit, cross-foot, entity consolidation, restatement tests. Add positive and negative authorization tests, stale-source tests, export parity tests and UI workflow tests.
- **Product telemetry:** financial_view_opened, variance_drilldown, forecast_version_selected. Capture adoption and task outcomes using privacy-conscious events, not raw sensitive data.

### Dependencies and release notes

Dependencies normally include a certified data definition, source owner approval, role/scope mapping, API contract, test dataset and support/runbook owner. Where those dependencies are not available, mark the requirement blocked or deliver an explicitly synthetic/non-production version; do not represent a mock integration as a production integration.

---

## FIN-004 — Provide revenue, expense, NOI and margin bridges with drill-down.

**Priority:** Must  
**Personas:** P01–P05, P13/P14 selectively  
**Decision supported:** Explain actual/budget/forecast/committed and material variances

### Problem and intended outcome

Finance data are manually reconciled and variances unexplained; create controlled, versioned statements and driver bridges. The intended outcome is an observable improvement in decision speed, decision consistency, execution quality or financial/operational performance; validate the baseline and causal contribution before claiming impact.

### Functional behavior

- Provide the capability described by the requirement in the authorized property/region/entity/partner scope.
- Preserve selected property, academic term, reporting period, comparison basis, filter and drill-down context as the user navigates.
- Distinguish actual, target, budget, forecast, commitment, estimate and provisional values wherever relevant.
- Display definition, scope, as-of timestamp, data freshness and known caveats for material figures.
- Provide a clear next step: investigate, compare, export, assign an action or open the authorized source record.
- Do not silently substitute zero for unknown/missing data or change a denominator without indicating it.

### UI acceptance criteria

- The relevant persona can find the capability from its role workspace without requiring a direct URL.
- Desktop supports a useful overview plus table/chart detail; tablet supports touch-friendly filters and drill-down; phone prioritizes summary, exceptions and focused actions.
- Controls have visible selected states, keyboard operation, labels and accessible focus order.
- Empty, loading, stale, partial and failed states are distinct and explain what the user can do next.
- If an export is available, it carries scope, filters, period, as-of date, definition/version and confidentiality marking.
- The UI never exposes a control whose server operation the caller is not authorized to perform.

### Source data and ownership

- **Candidate source:** GL/ERP, approved budgets, forecast versions, AP/AR, mappings.
- **Proposed business owner:** CFO/Controller/FP&A (proposed).
- **Validation required:** confirm authoritative system, source field mapping, update cadence, business steward, reconciliation control and permitted detail.
- **Lineage:** every displayed fact must be traceable to dataset, load batch/source timestamp and approved calculation version.

### KPI / calculation contract

- **Related measures:** Revenue, OpEx, NOI, margin, variance, forecast error, close status.
- The metric registry must define grain, time basis, numerator/denominator, inclusion/exclusion, aggregation, currency/unit, zero/missing behavior, effective date, owner, version and caveats.
- Calculation tests must include normal case, edge case, zero denominator, missing value, late-arriving event, duplicate/reversal and aggregation across properties.
- Percentages and rates must be recomputed from summed components at portfolio/region level, not averaged from property percentages unless the measure is explicitly defined as an unweighted average.

### API / service contract

- **Candidate service:** P&L/variance/budget/forecast/close services.
- Read operations use typed query parameters for scope, period, academic term, comparison, filters, sort, page and page size.
- Responses include `data`, `scope`, `period`, `asOf`, `freshness`, `definitionVersion`, `qualityStatus`, `warnings` and pagination metadata where applicable.
- Mutations (if any) are separate endpoints, require authorization, optimistic concurrency/idempotency where appropriate and append-only audit evidence.

### Permission rule

Property/entity/fund; transaction detail restricted to finance roles. Scope checks are applied in the API and query layer for every request; changing an identifier in the browser must not broaden access. Exports, AI tools, saved views, drill-down and background jobs inherit the same authorization rules.

### Stale-data and failure behavior

- **Expected freshness:** Actuals show posting/close status; budget/forecast versioned.
- **Failure contract:** Never blend posted/unposted or actual/commitments without labels.
- Surface the last successful load and affected source/domain. Keep unaffected modules available where possible. Never blend incomplete sources into a complete-looking KPI.

### Audit, retention and verification

- **Audit:** Mapping, budget, forecast, close, export and approval events. Record actor, timestamp, action, target, before/after state where applicable, scope, correlation ID and reason for sensitive changes.
- **Retention:** apply an approved schedule by data classification and record type; analytics telemetry should be minimized and should not retain resident-level personal data unless expressly required and approved.
- **Verification:** Debit/credit, cross-foot, entity consolidation, restatement tests. Add positive and negative authorization tests, stale-source tests, export parity tests and UI workflow tests.
- **Product telemetry:** financial_view_opened, variance_drilldown, forecast_version_selected. Capture adoption and task outcomes using privacy-conscious events, not raw sensitive data.

### Dependencies and release notes

Dependencies normally include a certified data definition, source owner approval, role/scope mapping, API contract, test dataset and support/runbook owner. Where those dependencies are not available, mark the requirement blocked or deliver an explicitly synthetic/non-production version; do not represent a mock integration as a production integration.

---

## FIN-005 — Distinguish posted actuals, accruals, commitments, estimates and forecast amounts.

**Priority:** Must  
**Personas:** P01–P05, P13/P14 selectively  
**Decision supported:** Explain actual/budget/forecast/committed and material variances

### Problem and intended outcome

Finance data are manually reconciled and variances unexplained; create controlled, versioned statements and driver bridges. The intended outcome is an observable improvement in decision speed, decision consistency, execution quality or financial/operational performance; validate the baseline and causal contribution before claiming impact.

### Functional behavior

- Provide the capability described by the requirement in the authorized property/region/entity/partner scope.
- Preserve selected property, academic term, reporting period, comparison basis, filter and drill-down context as the user navigates.
- Distinguish actual, target, budget, forecast, commitment, estimate and provisional values wherever relevant.
- Display definition, scope, as-of timestamp, data freshness and known caveats for material figures.
- Provide a clear next step: investigate, compare, export, assign an action or open the authorized source record.
- Do not silently substitute zero for unknown/missing data or change a denominator without indicating it.

### UI acceptance criteria

- The relevant persona can find the capability from its role workspace without requiring a direct URL.
- Desktop supports a useful overview plus table/chart detail; tablet supports touch-friendly filters and drill-down; phone prioritizes summary, exceptions and focused actions.
- Controls have visible selected states, keyboard operation, labels and accessible focus order.
- Empty, loading, stale, partial and failed states are distinct and explain what the user can do next.
- If an export is available, it carries scope, filters, period, as-of date, definition/version and confidentiality marking.
- The UI never exposes a control whose server operation the caller is not authorized to perform.

### Source data and ownership

- **Candidate source:** GL/ERP, approved budgets, forecast versions, AP/AR, mappings.
- **Proposed business owner:** CFO/Controller/FP&A (proposed).
- **Validation required:** confirm authoritative system, source field mapping, update cadence, business steward, reconciliation control and permitted detail.
- **Lineage:** every displayed fact must be traceable to dataset, load batch/source timestamp and approved calculation version.

### KPI / calculation contract

- **Related measures:** Revenue, OpEx, NOI, margin, variance, forecast error, close status.
- The metric registry must define grain, time basis, numerator/denominator, inclusion/exclusion, aggregation, currency/unit, zero/missing behavior, effective date, owner, version and caveats.
- Calculation tests must include normal case, edge case, zero denominator, missing value, late-arriving event, duplicate/reversal and aggregation across properties.
- Percentages and rates must be recomputed from summed components at portfolio/region level, not averaged from property percentages unless the measure is explicitly defined as an unweighted average.

### API / service contract

- **Candidate service:** P&L/variance/budget/forecast/close services.
- Read operations use typed query parameters for scope, period, academic term, comparison, filters, sort, page and page size.
- Responses include `data`, `scope`, `period`, `asOf`, `freshness`, `definitionVersion`, `qualityStatus`, `warnings` and pagination metadata where applicable.
- Mutations (if any) are separate endpoints, require authorization, optimistic concurrency/idempotency where appropriate and append-only audit evidence.

### Permission rule

Property/entity/fund; transaction detail restricted to finance roles. Scope checks are applied in the API and query layer for every request; changing an identifier in the browser must not broaden access. Exports, AI tools, saved views, drill-down and background jobs inherit the same authorization rules.

### Stale-data and failure behavior

- **Expected freshness:** Actuals show posting/close status; budget/forecast versioned.
- **Failure contract:** Never blend posted/unposted or actual/commitments without labels.
- Surface the last successful load and affected source/domain. Keep unaffected modules available where possible. Never blend incomplete sources into a complete-looking KPI.

### Audit, retention and verification

- **Audit:** Mapping, budget, forecast, close, export and approval events. Record actor, timestamp, action, target, before/after state where applicable, scope, correlation ID and reason for sensitive changes.
- **Retention:** apply an approved schedule by data classification and record type; analytics telemetry should be minimized and should not retain resident-level personal data unless expressly required and approved.
- **Verification:** Debit/credit, cross-foot, entity consolidation, restatement tests. Add positive and negative authorization tests, stale-source tests, export parity tests and UI workflow tests.
- **Product telemetry:** financial_view_opened, variance_drilldown, forecast_version_selected. Capture adoption and task outcomes using privacy-conscious events, not raw sensitive data.

### Dependencies and release notes

Dependencies normally include a certified data definition, source owner approval, role/scope mapping, API contract, test dataset and support/runbook owner. Where those dependencies are not available, mark the requirement blocked or deliver an explicitly synthetic/non-production version; do not represent a mock integration as a production integration.

---

## FIN-007 — Retain versioned budgets and forecasts with owner, timestamp and assumptions.

**Priority:** Must  
**Personas:** P01–P05, P13/P14 selectively  
**Decision supported:** Explain actual/budget/forecast/committed and material variances

### Problem and intended outcome

Finance data are manually reconciled and variances unexplained; create controlled, versioned statements and driver bridges. The intended outcome is an observable improvement in decision speed, decision consistency, execution quality or financial/operational performance; validate the baseline and causal contribution before claiming impact.

### Functional behavior

- Provide the capability described by the requirement in the authorized property/region/entity/partner scope.
- Preserve selected property, academic term, reporting period, comparison basis, filter and drill-down context as the user navigates.
- Distinguish actual, target, budget, forecast, commitment, estimate and provisional values wherever relevant.
- Display definition, scope, as-of timestamp, data freshness and known caveats for material figures.
- Provide a clear next step: investigate, compare, export, assign an action or open the authorized source record.
- Do not silently substitute zero for unknown/missing data or change a denominator without indicating it.

### UI acceptance criteria

- The relevant persona can find the capability from its role workspace without requiring a direct URL.
- Desktop supports a useful overview plus table/chart detail; tablet supports touch-friendly filters and drill-down; phone prioritizes summary, exceptions and focused actions.
- Controls have visible selected states, keyboard operation, labels and accessible focus order.
- Empty, loading, stale, partial and failed states are distinct and explain what the user can do next.
- If an export is available, it carries scope, filters, period, as-of date, definition/version and confidentiality marking.
- The UI never exposes a control whose server operation the caller is not authorized to perform.

### Source data and ownership

- **Candidate source:** GL/ERP, approved budgets, forecast versions, AP/AR, mappings.
- **Proposed business owner:** CFO/Controller/FP&A (proposed).
- **Validation required:** confirm authoritative system, source field mapping, update cadence, business steward, reconciliation control and permitted detail.
- **Lineage:** every displayed fact must be traceable to dataset, load batch/source timestamp and approved calculation version.

### KPI / calculation contract

- **Related measures:** Revenue, OpEx, NOI, margin, variance, forecast error, close status.
- The metric registry must define grain, time basis, numerator/denominator, inclusion/exclusion, aggregation, currency/unit, zero/missing behavior, effective date, owner, version and caveats.
- Calculation tests must include normal case, edge case, zero denominator, missing value, late-arriving event, duplicate/reversal and aggregation across properties.
- Percentages and rates must be recomputed from summed components at portfolio/region level, not averaged from property percentages unless the measure is explicitly defined as an unweighted average.

### API / service contract

- **Candidate service:** P&L/variance/budget/forecast/close services.
- Read operations use typed query parameters for scope, period, academic term, comparison, filters, sort, page and page size.
- Responses include `data`, `scope`, `period`, `asOf`, `freshness`, `definitionVersion`, `qualityStatus`, `warnings` and pagination metadata where applicable.
- Mutations (if any) are separate endpoints, require authorization, optimistic concurrency/idempotency where appropriate and append-only audit evidence.

### Permission rule

Property/entity/fund; transaction detail restricted to finance roles. Scope checks are applied in the API and query layer for every request; changing an identifier in the browser must not broaden access. Exports, AI tools, saved views, drill-down and background jobs inherit the same authorization rules.

### Stale-data and failure behavior

- **Expected freshness:** Actuals show posting/close status; budget/forecast versioned.
- **Failure contract:** Never blend posted/unposted or actual/commitments without labels.
- Surface the last successful load and affected source/domain. Keep unaffected modules available where possible. Never blend incomplete sources into a complete-looking KPI.

### Audit, retention and verification

- **Audit:** Mapping, budget, forecast, close, export and approval events. Record actor, timestamp, action, target, before/after state where applicable, scope, correlation ID and reason for sensitive changes.
- **Retention:** apply an approved schedule by data classification and record type; analytics telemetry should be minimized and should not retain resident-level personal data unless expressly required and approved.
- **Verification:** Debit/credit, cross-foot, entity consolidation, restatement tests. Add positive and negative authorization tests, stale-source tests, export parity tests and UI workflow tests.
- **Product telemetry:** financial_view_opened, variance_drilldown, forecast_version_selected. Capture adoption and task outcomes using privacy-conscious events, not raw sensitive data.

### Dependencies and release notes

Dependencies normally include a certified data definition, source owner approval, role/scope mapping, API contract, test dataset and support/runbook owner. Where those dependencies are not available, mark the requirement blocked or deliver an explicitly synthetic/non-production version; do not represent a mock integration as a production integration.

---

## EXP-002 — Distinguish actual spend, open commitments, approved purchase orders and forecast.

**Priority:** Must  
**Personas:** P03–P06, P11–P13  
**Decision supported:** Identify overspend, controllable cost and vendor risk

### Problem and intended outcome

Actual, committed and forecast spend are fragmented; identify controllable cost variance and normalized drivers. The intended outcome is an observable improvement in decision speed, decision consistency, execution quality or financial/operational performance; validate the baseline and causal contribution before claiming impact.

### Functional behavior

- Provide the capability described by the requirement in the authorized property/region/entity/partner scope.
- Preserve selected property, academic term, reporting period, comparison basis, filter and drill-down context as the user navigates.
- Distinguish actual, target, budget, forecast, commitment, estimate and provisional values wherever relevant.
- Display definition, scope, as-of timestamp, data freshness and known caveats for material figures.
- Provide a clear next step: investigate, compare, export, assign an action or open the authorized source record.
- Do not silently substitute zero for unknown/missing data or change a denominator without indicating it.

### UI acceptance criteria

- The relevant persona can find the capability from its role workspace without requiring a direct URL.
- Desktop supports a useful overview plus table/chart detail; tablet supports touch-friendly filters and drill-down; phone prioritizes summary, exceptions and focused actions.
- Controls have visible selected states, keyboard operation, labels and accessible focus order.
- Empty, loading, stale, partial and failed states are distinct and explain what the user can do next.
- If an export is available, it carries scope, filters, period, as-of date, definition/version and confidentiality marking.
- The UI never exposes a control whose server operation the caller is not authorized to perform.

### Source data and ownership

- **Candidate source:** GL/AP, purchase orders, commitments, vendor and utility sources.
- **Proposed business owner:** Finance + Procurement + budget owner (proposed).
- **Validation required:** confirm authoritative system, source field mapping, update cadence, business steward, reconciliation control and permitted detail.
- **Lineage:** every displayed fact must be traceable to dataset, load batch/source timestamp and approved calculation version.

### KPI / calculation contract

- **Related measures:** Actual spend, open commitments, forecast, cost/bed, vendor concentration.
- The metric registry must define grain, time basis, numerator/denominator, inclusion/exclusion, aggregation, currency/unit, zero/missing behavior, effective date, owner, version and caveats.
- Calculation tests must include normal case, edge case, zero denominator, missing value, late-arriving event, duplicate/reversal and aggregation across properties.
- Percentages and rates must be recomputed from summed components at portfolio/region level, not averaged from property percentages unless the measure is explicitly defined as an unweighted average.

### API / service contract

- **Candidate service:** Expense/vendor/commitment services.
- Read operations use typed query parameters for scope, period, academic term, comparison, filters, sort, page and page size.
- Responses include `data`, `scope`, `period`, `asOf`, `freshness`, `definitionVersion`, `qualityStatus`, `warnings` and pagination metadata where applicable.
- Mutations (if any) are separate endpoints, require authorization, optimistic concurrency/idempotency where appropriate and append-only audit evidence.

### Permission rule

Property/entity scope; invoice/contract detail by role; exclude bank details. Scope checks are applied in the API and query layer for every request; changing an identifier in the browser must not broaden access. Exports, AI tools, saved views, drill-down and background jobs inherit the same authorization rules.

### Stale-data and failure behavior

- **Expected freshness:** Actuals follow AP/GL; commitments follow procurement cadence.
- **Failure contract:** Keep actual/commitment separate; unmapped categories quarantined.
- Surface the last successful load and affected source/domain. Keep unaffected modules available where possible. Never blend incomplete sources into a complete-looking KPI.

### Audit, retention and verification

- **Audit:** Vendor/invoice/PO drilldown and classification changes. Record actor, timestamp, action, target, before/after state where applicable, scope, correlation ID and reason for sensitive changes.
- **Retention:** apply an approved schedule by data classification and record type; analytics telemetry should be minimized and should not retain resident-level personal data unless expressly required and approved.
- **Verification:** AP/GL reconciliation, commitment overlap, normalization tests. Add positive and negative authorization tests, stale-source tests, export parity tests and UI workflow tests.
- **Product telemetry:** expense_view_opened, vendor_drilldown, spend_anomaly_reviewed. Capture adoption and task outcomes using privacy-conscious events, not raw sensitive data.

### Dependencies and release notes

Dependencies normally include a certified data definition, source owner approval, role/scope mapping, API contract, test dataset and support/runbook owner. Where those dependencies are not available, mark the requirement blocked or deliver an explicitly synthetic/non-production version; do not represent a mock integration as a production integration.

---

## MNT-004 — Link make-ready milestones to expected availability and move-in dates.

**Priority:** Must  
**Personas:** P06, P11, P02/P05; selected P04  
**Decision supported:** Protect safety, service, turn readiness and occupancy

### Problem and intended outcome

Maintenance backlog and readiness are disconnected from leasing/occupancy; prioritize safety, service and turns. The intended outcome is an observable improvement in decision speed, decision consistency, execution quality or financial/operational performance; validate the baseline and causal contribution before claiming impact.

### Functional behavior

- Provide the capability described by the requirement in the authorized property/region/entity/partner scope.
- Preserve selected property, academic term, reporting period, comparison basis, filter and drill-down context as the user navigates.
- Distinguish actual, target, budget, forecast, commitment, estimate and provisional values wherever relevant.
- Display definition, scope, as-of timestamp, data freshness and known caveats for material figures.
- Provide a clear next step: investigate, compare, export, assign an action or open the authorized source record.
- Do not silently substitute zero for unknown/missing data or change a denominator without indicating it.

### UI acceptance criteria

- The relevant persona can find the capability from its role workspace without requiring a direct URL.
- Desktop supports a useful overview plus table/chart detail; tablet supports touch-friendly filters and drill-down; phone prioritizes summary, exceptions and focused actions.
- Controls have visible selected states, keyboard operation, labels and accessible focus order.
- Empty, loading, stale, partial and failed states are distinct and explain what the user can do next.
- If an export is available, it carries scope, filters, period, as-of date, definition/version and confidentiality marking.
- The UI never exposes a control whose server operation the caller is not authorized to perform.

### Source data and ownership

- **Candidate source:** Maintenance platform, PMS turn/move-out, inspections and vendor tasks.
- **Proposed business owner:** Facilities + Property operations (proposed).
- **Validation required:** confirm authoritative system, source field mapping, update cadence, business steward, reconciliation control and permitted detail.
- **Lineage:** every displayed fact must be traceable to dataset, load batch/source timestamp and approved calculation version.

### KPI / calculation contract

- **Related measures:** Backlog age, response/resolution SLA, preventive completion, make-ready days.
- The metric registry must define grain, time basis, numerator/denominator, inclusion/exclusion, aggregation, currency/unit, zero/missing behavior, effective date, owner, version and caveats.
- Calculation tests must include normal case, edge case, zero denominator, missing value, late-arriving event, duplicate/reversal and aggregation across properties.
- Percentages and rates must be recomputed from summed components at portfolio/region level, not averaged from property percentages unless the measure is explicitly defined as an unweighted average.

### API / service contract

- **Candidate service:** Work-order/turn/asset condition services.
- Read operations use typed query parameters for scope, period, academic term, comparison, filters, sort, page and page size.
- Responses include `data`, `scope`, `period`, `asOf`, `freshness`, `definitionVersion`, `qualityStatus`, `warnings` and pagination metadata where applicable.
- Mutations (if any) are separate endpoints, require authorization, optimistic concurrency/idempotency where appropriate and append-only audit evidence.

### Permission rule

Assigned property/region; incident details restricted. Scope checks are applied in the API and query layer for every request; changing an identifier in the browser must not broaden access. Exports, AI tools, saved views, drill-down and background jobs inherit the same authorization rules.

### Stale-data and failure behavior

- **Expected freshness:** Daily/event-driven if source supports; last sync shown.
- **Failure contract:** Safety critical never hidden; stale queue directs to source system.
- Surface the last successful load and affected source/domain. Keep unaffected modules available where possible. Never blend incomplete sources into a complete-looking KPI.

### Audit, retention and verification

- **Audit:** Priority/status/closure/reassignment and incident access. Record actor, timestamp, action, target, before/after state where applicable, scope, correlation ID and reason for sensitive changes.
- **Retention:** apply an approved schedule by data classification and record type; analytics telemetry should be minimized and should not retain resident-level personal data unless expressly required and approved.
- **Verification:** SLA clock, paused time, duplicate order and criticality tests. Add positive and negative authorization tests, stale-source tests, export parity tests and UI workflow tests.
- **Product telemetry:** maintenance_queue_opened, turn_delay_reviewed, action_assigned. Capture adoption and task outcomes using privacy-conscious events, not raw sensitive data.

### Dependencies and release notes

Dependencies normally include a certified data definition, source owner approval, role/scope mapping, API contract, test dataset and support/runbook owner. Where those dependencies are not available, mark the requirement blocked or deliver an explicitly synthetic/non-production version; do not represent a mock integration as a production integration.

---

## MKT-002 — Calculate cost per lead, qualified lead, tour, application and lease with explicit definitions.

**Priority:** Must  
**Personas:** P09, P07, P05, P04, P01  
**Decision supported:** Connect channel spend and market conditions to qualified leases

### Problem and intended outcome

Spend and leads are weakly connected to signed leases; evaluate channel quality and local demand with attribution caveats. The intended outcome is an observable improvement in decision speed, decision consistency, execution quality or financial/operational performance; validate the baseline and causal contribution before claiming impact.

### Functional behavior

- Provide the capability described by the requirement in the authorized property/region/entity/partner scope.
- Preserve selected property, academic term, reporting period, comparison basis, filter and drill-down context as the user navigates.
- Distinguish actual, target, budget, forecast, commitment, estimate and provisional values wherever relevant.
- Display definition, scope, as-of timestamp, data freshness and known caveats for material figures.
- Provide a clear next step: investigate, compare, export, assign an action or open the authorized source record.
- Do not silently substitute zero for unknown/missing data or change a denominator without indicating it.

### UI acceptance criteria

- The relevant persona can find the capability from its role workspace without requiring a direct URL.
- Desktop supports a useful overview plus table/chart detail; tablet supports touch-friendly filters and drill-down; phone prioritizes summary, exceptions and focused actions.
- Controls have visible selected states, keyboard operation, labels and accessible focus order.
- Empty, loading, stale, partial and failed states are distinct and explain what the user can do next.
- If an export is available, it carries scope, filters, period, as-of date, definition/version and confidentiality marking.
- The UI never exposes a control whose server operation the caller is not authorized to perform.

### Source data and ownership

- **Candidate source:** Marketing/ad platforms, CRM attribution and licensed market data.
- **Proposed business owner:** Marketing + Leasing; external data/license steward (proposed).
- **Validation required:** confirm authoritative system, source field mapping, update cadence, business steward, reconciliation control and permitted detail.
- **Lineage:** every displayed fact must be traceable to dataset, load batch/source timestamp and approved calculation version.

### KPI / calculation contract

- **Related measures:** Cost per lead/tour/application/lease, attribution, campaign return proxy.
- The metric registry must define grain, time basis, numerator/denominator, inclusion/exclusion, aggregation, currency/unit, zero/missing behavior, effective date, owner, version and caveats.
- Calculation tests must include normal case, edge case, zero denominator, missing value, late-arriving event, duplicate/reversal and aggregation across properties.
- Percentages and rates must be recomputed from summed components at portfolio/region level, not averaged from property percentages unless the measure is explicitly defined as an unweighted average.

### API / service contract

- **Candidate service:** Campaign/attribution/market context services.
- Read operations use typed query parameters for scope, period, academic term, comparison, filters, sort, page and page size.
- Responses include `data`, `scope`, `period`, `asOf`, `freshness`, `definitionVersion`, `qualityStatus`, `warnings` and pagination metadata where applicable.
- Mutations (if any) are separate endpoints, require authorization, optimistic concurrency/idempotency where appropriate and append-only audit evidence.

### Permission rule

Property/region; licensed datasets purpose-restricted. Scope checks are applied in the API and query layer for every request; changing an identifier in the browser must not broaden access. Exports, AI tools, saved views, drill-down and background jobs inherit the same authorization rules.

### Stale-data and failure behavior

- **Expected freshness:** Source cadence; third-party capture date and license displayed.
- **Failure contract:** Unattributed data shown separately; no silent extrapolation.
- Surface the last successful load and affected source/domain. Keep unaffected modules available where possible. Never blend incomplete sources into a complete-looking KPI.

### Audit, retention and verification

- **Audit:** Campaign changes, attribution model and external data imports. Record actor, timestamp, action, target, before/after state where applicable, scope, correlation ID and reason for sensitive changes.
- **Retention:** apply an approved schedule by data classification and record type; analytics telemetry should be minimized and should not retain resident-level personal data unless expressly required and approved.
- **Verification:** Attribution windows, dedupe, cost allocation, license controls. Add positive and negative authorization tests, stale-source tests, export parity tests and UI workflow tests.
- **Product telemetry:** marketing_view_opened, channel_comparison_used. Capture adoption and task outcomes using privacy-conscious events, not raw sensitive data.

### Dependencies and release notes

Dependencies normally include a certified data definition, source owner approval, role/scope mapping, API contract, test dataset and support/runbook owner. Where those dependencies are not available, mark the requirement blocked or deliver an explicitly synthetic/non-production version; do not represent a mock integration as a production integration.

---

## AST-002 — Compare actual and forecast performance with approved plan and underwriting.

**Priority:** Must  
**Personas:** P01, P03, P04, P13, P14  
**Decision supported:** Assess asset plan, NOI trajectory and investment assumptions

### Problem and intended outcome

Operating results are detached from business plan; connect performance, asset strategy and investment assumptions. The intended outcome is an observable improvement in decision speed, decision consistency, execution quality or financial/operational performance; validate the baseline and causal contribution before claiming impact.

### Functional behavior

- Provide the capability described by the requirement in the authorized property/region/entity/partner scope.
- Preserve selected property, academic term, reporting period, comparison basis, filter and drill-down context as the user navigates.
- Distinguish actual, target, budget, forecast, commitment, estimate and provisional values wherever relevant.
- Display definition, scope, as-of timestamp, data freshness and known caveats for material figures.
- Provide a clear next step: investigate, compare, export, assign an action or open the authorized source record.
- Do not silently substitute zero for unknown/missing data or change a denominator without indicating it.

### UI acceptance criteria

- The relevant persona can find the capability from its role workspace without requiring a direct URL.
- Desktop supports a useful overview plus table/chart detail; tablet supports touch-friendly filters and drill-down; phone prioritizes summary, exceptions and focused actions.
- Controls have visible selected states, keyboard operation, labels and accessible focus order.
- Empty, loading, stale, partial and failed states are distinct and explain what the user can do next.
- If an export is available, it carries scope, filters, period, as-of date, definition/version and confidentiality marking.
- The UI never exposes a control whose server operation the caller is not authorized to perform.

### Source data and ownership

- **Candidate source:** Approved underwriting, property P&L, capex, entity and market context.
- **Proposed business owner:** Asset Management + Investment + Finance (proposed).
- **Validation required:** confirm authoritative system, source field mapping, update cadence, business steward, reconciliation control and permitted detail.
- **Lineage:** every displayed fact must be traceable to dataset, load batch/source timestamp and approved calculation version.

### KPI / calculation contract

- **Related measures:** NOI vs plan, margin, capex outcomes, milestones, valuation inputs.
- The metric registry must define grain, time basis, numerator/denominator, inclusion/exclusion, aggregation, currency/unit, zero/missing behavior, effective date, owner, version and caveats.
- Calculation tests must include normal case, edge case, zero denominator, missing value, late-arriving event, duplicate/reversal and aggregation across properties.
- Percentages and rates must be recomputed from summed components at portfolio/region level, not averaged from property percentages unless the measure is explicitly defined as an unweighted average.

### API / service contract

- **Candidate service:** Asset plan/underwriting/scenario services.
- Read operations use typed query parameters for scope, period, academic term, comparison, filters, sort, page and page size.
- Responses include `data`, `scope`, `period`, `asOf`, `freshness`, `definitionVersion`, `qualityStatus`, `warnings` and pagination metadata where applicable.
- Mutations (if any) are separate endpoints, require authorization, optimistic concurrency/idempotency where appropriate and append-only audit evidence.

### Permission rule

Asset/fund/entity; investment assumptions highly restricted. Scope checks are applied in the API and query layer for every request; changing an identifier in the browser must not broaden access. Exports, AI tools, saved views, drill-down and background jobs inherit the same authorization rules.

### Stale-data and failure behavior

- **Expected freshness:** Actuals follow close; underwriting and strategy versioned.
- **Failure contract:** No output presented as appraisal; stale inputs flagged.
- Surface the last successful load and affected source/domain. Keep unaffected modules available where possible. Never blend incomplete sources into a complete-looking KPI.

### Audit, retention and verification

- **Audit:** Assumption, scenario, plan version and restricted export. Record actor, timestamp, action, target, before/after state where applicable, scope, correlation ID and reason for sensitive changes.
- **Retention:** apply an approved schedule by data classification and record type; analytics telemetry should be minimized and should not retain resident-level personal data unless expressly required and approved.
- **Verification:** Plan baseline, cash flow, sensitivity and entity scope tests. Add positive and negative authorization tests, stale-source tests, export parity tests and UI workflow tests.
- **Product telemetry:** asset_plan_opened, scenario_created, noi_bridge_viewed. Capture adoption and task outcomes using privacy-conscious events, not raw sensitive data.

### Dependencies and release notes

Dependencies normally include a certified data definition, source owner approval, role/scope mapping, API contract, test dataset and support/runbook owner. Where those dependencies are not available, mark the requirement blocked or deliver an explicitly synthetic/non-production version; do not represent a mock integration as a production integration.

---

## DEV-002 — Track approved budget, actual cost, commitments, change orders, contingency and forecast-at-completion.

**Priority:** Must  
**Personas:** P01, P03, P04, P10, P13  
**Decision supported:** Control project scope, delivery, cost and stabilization readiness

### Problem and intended outcome

Project cost/schedule is separated from lease-up and stabilization; connect delivery risk to operating and financial outcomes. The intended outcome is an observable improvement in decision speed, decision consistency, execution quality or financial/operational performance; validate the baseline and causal contribution before claiming impact.

### Functional behavior

- Provide the capability described by the requirement in the authorized property/region/entity/partner scope.
- Preserve selected property, academic term, reporting period, comparison basis, filter and drill-down context as the user navigates.
- Distinguish actual, target, budget, forecast, commitment, estimate and provisional values wherever relevant.
- Display definition, scope, as-of timestamp, data freshness and known caveats for material figures.
- Provide a clear next step: investigate, compare, export, assign an action or open the authorized source record.
- Do not silently substitute zero for unknown/missing data or change a denominator without indicating it.

### UI acceptance criteria

- The relevant persona can find the capability from its role workspace without requiring a direct URL.
- Desktop supports a useful overview plus table/chart detail; tablet supports touch-friendly filters and drill-down; phone prioritizes summary, exceptions and focused actions.
- Controls have visible selected states, keyboard operation, labels and accessible focus order.
- Empty, loading, stale, partial and failed states are distinct and explain what the user can do next.
- If an export is available, it carries scope, filters, period, as-of date, definition/version and confidentiality marking.
- The UI never exposes a control whose server operation the caller is not authorized to perform.

### Source data and ownership

- **Candidate source:** Project controls, budgets, change orders, draws, lease-up plans.
- **Proposed business owner:** Development/project controls + Finance (proposed).
- **Validation required:** confirm authoritative system, source field mapping, update cadence, business steward, reconciliation control and permitted detail.
- **Lineage:** every displayed fact must be traceable to dataset, load batch/source timestamp and approved calculation version.

### KPI / calculation contract

- **Related measures:** Actual/commitment, contingency, cost-to-complete, milestone risk.
- The metric registry must define grain, time basis, numerator/denominator, inclusion/exclusion, aggregation, currency/unit, zero/missing behavior, effective date, owner, version and caveats.
- Calculation tests must include normal case, edge case, zero denominator, missing value, late-arriving event, duplicate/reversal and aggregation across properties.
- Percentages and rates must be recomputed from summed components at portfolio/region level, not averaged from property percentages unless the measure is explicitly defined as an unweighted average.

### API / service contract

- **Candidate service:** Project pipeline/cost/schedule/risk services.
- Read operations use typed query parameters for scope, period, academic term, comparison, filters, sort, page and page size.
- Responses include `data`, `scope`, `period`, `asOf`, `freshness`, `definitionVersion`, `qualityStatus`, `warnings` and pagination metadata where applicable.
- Mutations (if any) are separate endpoints, require authorization, optimistic concurrency/idempotency where appropriate and append-only audit evidence.

### Permission rule

Project/entity scope; lender/JV documents restricted. Scope checks are applied in the API and query layer for every request; changing an identifier in the browser must not broaden access. Exports, AI tools, saved views, drill-down and background jobs inherit the same authorization rules.

### Stale-data and failure behavior

- **Expected freshness:** As-of project-control update, age of manual status visible.
- **Failure contract:** Separate actual, committed and estimate; stale status flagged.
- Surface the last successful load and affected source/domain. Keep unaffected modules available where possible. Never blend incomplete sources into a complete-looking KPI.

### Audit, retention and verification

- **Audit:** Budget baseline, change orders, risk overrides and approvals. Record actor, timestamp, action, target, before/after state where applicable, scope, correlation ID and reason for sensitive changes.
- **Retention:** apply an approved schedule by data classification and record type; analytics telemetry should be minimized and should not retain resident-level personal data unless expressly required and approved.
- **Verification:** Cost-to-complete, contingency and milestone dependency tests. Add positive and negative authorization tests, stale-source tests, export parity tests and UI workflow tests.
- **Product telemetry:** project_dashboard_opened, milestone_risk_reviewed. Capture adoption and task outcomes using privacy-conscious events, not raw sensitive data.

### Dependencies and release notes

Dependencies normally include a certified data definition, source owner approval, role/scope mapping, API contract, test dataset and support/runbook owner. Where those dependencies are not available, mark the requirement blocked or deliver an explicitly synthetic/non-production version; do not represent a mock integration as a production integration.

---

## REP-003 — Include metric definition, source timestamp, filter context and version in reports.

**Priority:** Must  
**Personas:** All roles as authorized; P14 external packages  
**Decision supported:** Reuse and distribute accurate, reproducible information

### Problem and intended outcome

Reports are manually assembled without consistent context; generate governed, reproducible outputs. The intended outcome is an observable improvement in decision speed, decision consistency, execution quality or financial/operational performance; validate the baseline and causal contribution before claiming impact.

### Functional behavior

- Provide the capability described by the requirement in the authorized property/region/entity/partner scope.
- Preserve selected property, academic term, reporting period, comparison basis, filter and drill-down context as the user navigates.
- Distinguish actual, target, budget, forecast, commitment, estimate and provisional values wherever relevant.
- Display definition, scope, as-of timestamp, data freshness and known caveats for material figures.
- Provide a clear next step: investigate, compare, export, assign an action or open the authorized source record.
- Do not silently substitute zero for unknown/missing data or change a denominator without indicating it.

### UI acceptance criteria

- The relevant persona can find the capability from its role workspace without requiring a direct URL.
- Desktop supports a useful overview plus table/chart detail; tablet supports touch-friendly filters and drill-down; phone prioritizes summary, exceptions and focused actions.
- Controls have visible selected states, keyboard operation, labels and accessible focus order.
- Empty, loading, stale, partial and failed states are distinct and explain what the user can do next.
- If an export is available, it carries scope, filters, period, as-of date, definition/version and confidentiality marking.
- The UI never exposes a control whose server operation the caller is not authorized to perform.

### Source data and ownership

- **Candidate source:** Certified semantic layer, reports, saved views and approved commentary.
- **Proposed business owner:** Report owner + data owner; Finance for financial outputs (proposed).
- **Validation required:** confirm authoritative system, source field mapping, update cadence, business steward, reconciliation control and permitted detail.
- **Lineage:** every displayed fact must be traceable to dataset, load batch/source timestamp and approved calculation version.

### KPI / calculation contract

- **Related measures:** Timeliness, corrections, usage, export volume, audience accuracy.
- The metric registry must define grain, time basis, numerator/denominator, inclusion/exclusion, aggregation, currency/unit, zero/missing behavior, effective date, owner, version and caveats.
- Calculation tests must include normal case, edge case, zero denominator, missing value, late-arriving event, duplicate/reversal and aggregation across properties.
- Percentages and rates must be recomputed from summed components at portfolio/region level, not averaged from property percentages unless the measure is explicitly defined as an unweighted average.

### API / service contract

- **Candidate service:** Report/export/schedule/distribution services.
- Read operations use typed query parameters for scope, period, academic term, comparison, filters, sort, page and page size.
- Responses include `data`, `scope`, `period`, `asOf`, `freshness`, `definitionVersion`, `qualityStatus`, `warnings` and pagination metadata where applicable.
- Mutations (if any) are separate endpoints, require authorization, optimistic concurrency/idempotency where appropriate and append-only audit evidence.

### Permission rule

Reauthorize at generation and delivery; explicit audience allowlist. Scope checks are applied in the API and query layer for every request; changing an identifier in the browser must not broaden access. Exports, AI tools, saved views, drill-down and background jobs inherit the same authorization rules.

### Stale-data and failure behavior

- **Expected freshness:** Per-metric as-of; fail closed when critical sources stale.
- **Failure contract:** No incomplete package sent; retain source and approval details.
- Surface the last successful load and affected source/domain. Keep unaffected modules available where possible. Never blend incomplete sources into a complete-looking KPI.

### Audit, retention and verification

- **Audit:** Create/approve/export/distribute/recipient/version audit. Record actor, timestamp, action, target, before/after state where applicable, scope, correlation ID and reason for sensitive changes.
- **Retention:** apply an approved schedule by data classification and record type; analytics telemetry should be minimized and should not retain resident-level personal data unless expressly required and approved.
- **Verification:** Scope leak, filter-preserving export, formula injection tests. Add positive and negative authorization tests, stale-source tests, export parity tests and UI workflow tests.
- **Product telemetry:** report_created, report_exported, report_approved. Capture adoption and task outcomes using privacy-conscious events, not raw sensitive data.

### Dependencies and release notes

Dependencies normally include a certified data definition, source owner approval, role/scope mapping, API contract, test dataset and support/runbook owner. Where those dependencies are not available, mark the requirement blocked or deliver an explicitly synthetic/non-production version; do not represent a mock integration as a production integration.

---

## REP-005 — Audit report creation, export, distribution and approval where applicable.

**Priority:** Must  
**Personas:** All roles as authorized; P14 external packages  
**Decision supported:** Reuse and distribute accurate, reproducible information

### Problem and intended outcome

Reports are manually assembled without consistent context; generate governed, reproducible outputs. The intended outcome is an observable improvement in decision speed, decision consistency, execution quality or financial/operational performance; validate the baseline and causal contribution before claiming impact.

### Functional behavior

- Provide the capability described by the requirement in the authorized property/region/entity/partner scope.
- Preserve selected property, academic term, reporting period, comparison basis, filter and drill-down context as the user navigates.
- Distinguish actual, target, budget, forecast, commitment, estimate and provisional values wherever relevant.
- Display definition, scope, as-of timestamp, data freshness and known caveats for material figures.
- Provide a clear next step: investigate, compare, export, assign an action or open the authorized source record.
- Do not silently substitute zero for unknown/missing data or change a denominator without indicating it.

### UI acceptance criteria

- The relevant persona can find the capability from its role workspace without requiring a direct URL.
- Desktop supports a useful overview plus table/chart detail; tablet supports touch-friendly filters and drill-down; phone prioritizes summary, exceptions and focused actions.
- Controls have visible selected states, keyboard operation, labels and accessible focus order.
- Empty, loading, stale, partial and failed states are distinct and explain what the user can do next.
- If an export is available, it carries scope, filters, period, as-of date, definition/version and confidentiality marking.
- The UI never exposes a control whose server operation the caller is not authorized to perform.

### Source data and ownership

- **Candidate source:** Certified semantic layer, reports, saved views and approved commentary.
- **Proposed business owner:** Report owner + data owner; Finance for financial outputs (proposed).
- **Validation required:** confirm authoritative system, source field mapping, update cadence, business steward, reconciliation control and permitted detail.
- **Lineage:** every displayed fact must be traceable to dataset, load batch/source timestamp and approved calculation version.

### KPI / calculation contract

- **Related measures:** Timeliness, corrections, usage, export volume, audience accuracy.
- The metric registry must define grain, time basis, numerator/denominator, inclusion/exclusion, aggregation, currency/unit, zero/missing behavior, effective date, owner, version and caveats.
- Calculation tests must include normal case, edge case, zero denominator, missing value, late-arriving event, duplicate/reversal and aggregation across properties.
- Percentages and rates must be recomputed from summed components at portfolio/region level, not averaged from property percentages unless the measure is explicitly defined as an unweighted average.

### API / service contract

- **Candidate service:** Report/export/schedule/distribution services.
- Read operations use typed query parameters for scope, period, academic term, comparison, filters, sort, page and page size.
- Responses include `data`, `scope`, `period`, `asOf`, `freshness`, `definitionVersion`, `qualityStatus`, `warnings` and pagination metadata where applicable.
- Mutations (if any) are separate endpoints, require authorization, optimistic concurrency/idempotency where appropriate and append-only audit evidence.

### Permission rule

Reauthorize at generation and delivery; explicit audience allowlist. Scope checks are applied in the API and query layer for every request; changing an identifier in the browser must not broaden access. Exports, AI tools, saved views, drill-down and background jobs inherit the same authorization rules.

### Stale-data and failure behavior

- **Expected freshness:** Per-metric as-of; fail closed when critical sources stale.
- **Failure contract:** No incomplete package sent; retain source and approval details.
- Surface the last successful load and affected source/domain. Keep unaffected modules available where possible. Never blend incomplete sources into a complete-looking KPI.

### Audit, retention and verification

- **Audit:** Create/approve/export/distribute/recipient/version audit. Record actor, timestamp, action, target, before/after state where applicable, scope, correlation ID and reason for sensitive changes.
- **Retention:** apply an approved schedule by data classification and record type; analytics telemetry should be minimized and should not retain resident-level personal data unless expressly required and approved.
- **Verification:** Scope leak, filter-preserving export, formula injection tests. Add positive and negative authorization tests, stale-source tests, export parity tests and UI workflow tests.
- **Product telemetry:** report_created, report_exported, report_approved. Capture adoption and task outcomes using privacy-conscious events, not raw sensitive data.

### Dependencies and release notes

Dependencies normally include a certified data definition, source owner approval, role/scope mapping, API contract, test dataset and support/runbook owner. Where those dependencies are not available, mark the requirement blocked or deliver an explicitly synthetic/non-production version; do not represent a mock integration as a production integration.

---

## ACT-001 — Create exceptions from configured business rules and thresholds.

**Priority:** Must  
**Personas:** All roles by assignment and domain  
**Decision supported:** Assign, resolve and learn from material exceptions

### Problem and intended outcome

Issues are discussed without ownership or outcome tracking; make exceptions actionable and measurable. The intended outcome is an observable improvement in decision speed, decision consistency, execution quality or financial/operational performance; validate the baseline and causal contribution before claiming impact.

### Functional behavior

- Provide the capability described by the requirement in the authorized property/region/entity/partner scope.
- Preserve selected property, academic term, reporting period, comparison basis, filter and drill-down context as the user navigates.
- Distinguish actual, target, budget, forecast, commitment, estimate and provisional values wherever relevant.
- Display definition, scope, as-of timestamp, data freshness and known caveats for material figures.
- Provide a clear next step: investigate, compare, export, assign an action or open the authorized source record.
- Do not silently substitute zero for unknown/missing data or change a denominator without indicating it.

### UI acceptance criteria

- The relevant persona can find the capability from its role workspace without requiring a direct URL.
- Desktop supports a useful overview plus table/chart detail; tablet supports touch-friendly filters and drill-down; phone prioritizes summary, exceptions and focused actions.
- Controls have visible selected states, keyboard operation, labels and accessible focus order.
- Empty, loading, stale, partial and failed states are distinct and explain what the user can do next.
- If an export is available, it carries scope, filters, period, as-of date, definition/version and confidentiality marking.
- The UI never exposes a control whose server operation the caller is not authorized to perform.

### Source data and ownership

- **Candidate source:** KPI rules, exception register, work orders, milestones and notes.
- **Proposed business owner:** Business domain owner; Product Operations maintains workflow (proposed).
- **Validation required:** confirm authoritative system, source field mapping, update cadence, business steward, reconciliation control and permitted detail.
- **Lineage:** every displayed fact must be traceable to dataset, load batch/source timestamp and approved calculation version.

### KPI / calculation contract

- **Related measures:** Open/overdue items, acknowledgement/resolution time, recurrence.
- The metric registry must define grain, time basis, numerator/denominator, inclusion/exclusion, aggregation, currency/unit, zero/missing behavior, effective date, owner, version and caveats.
- Calculation tests must include normal case, edge case, zero denominator, missing value, late-arriving event, duplicate/reversal and aggregation across properties.
- Percentages and rates must be recomputed from summed components at portfolio/region level, not averaged from property percentages unless the measure is explicitly defined as an unweighted average.

### API / service contract

- **Candidate service:** Exception/action/assignment/escalation services.
- Read operations use typed query parameters for scope, period, academic term, comparison, filters, sort, page and page size.
- Responses include `data`, `scope`, `period`, `asOf`, `freshness`, `definitionVersion`, `qualityStatus`, `warnings` and pagination metadata where applicable.
- Mutations (if any) are separate endpoints, require authorization, optimistic concurrency/idempotency where appropriate and append-only audit evidence.

### Permission rule

Linked object scope; assigned role controls update; notes restricted. Scope checks are applied in the API and query layer for every request; changing an identifier in the browser must not broaden access. Exports, AI tools, saved views, drill-down and background jobs inherit the same authorization rules.

### Stale-data and failure behavior

- **Expected freshness:** Rule schedule and source freshness visible.
- **Failure contract:** Deduplicate noise; preserve history; do not evaluate stale rules as current.
- Surface the last successful load and affected source/domain. Keep unaffected modules available where possible. Never blend incomplete sources into a complete-looking KPI.

### Audit, retention and verification

- **Audit:** All transitions, assignment, evidence, close reason and escalation. Record actor, timestamp, action, target, before/after state where applicable, scope, correlation ID and reason for sensitive changes.
- **Retention:** apply an approved schedule by data classification and record type; analytics telemetry should be minimized and should not retain resident-level personal data unless expressly required and approved.
- **Verification:** State machine, dedupe, reassignment and authorization tests. Add positive and negative authorization tests, stale-source tests, export parity tests and UI workflow tests.
- **Product telemetry:** exception_opened, action_assigned, action_resolved. Capture adoption and task outcomes using privacy-conscious events, not raw sensitive data.

### Dependencies and release notes

Dependencies normally include a certified data definition, source owner approval, role/scope mapping, API contract, test dataset and support/runbook owner. Where those dependencies are not available, mark the requirement blocked or deliver an explicitly synthetic/non-production version; do not represent a mock integration as a production integration.

---

## ACT-002 — Assign exception owner, severity, due date, scope and status.

**Priority:** Must  
**Personas:** All roles by assignment and domain  
**Decision supported:** Assign, resolve and learn from material exceptions

### Problem and intended outcome

Issues are discussed without ownership or outcome tracking; make exceptions actionable and measurable. The intended outcome is an observable improvement in decision speed, decision consistency, execution quality or financial/operational performance; validate the baseline and causal contribution before claiming impact.

### Functional behavior

- Provide the capability described by the requirement in the authorized property/region/entity/partner scope.
- Preserve selected property, academic term, reporting period, comparison basis, filter and drill-down context as the user navigates.
- Distinguish actual, target, budget, forecast, commitment, estimate and provisional values wherever relevant.
- Display definition, scope, as-of timestamp, data freshness and known caveats for material figures.
- Provide a clear next step: investigate, compare, export, assign an action or open the authorized source record.
- Do not silently substitute zero for unknown/missing data or change a denominator without indicating it.

### UI acceptance criteria

- The relevant persona can find the capability from its role workspace without requiring a direct URL.
- Desktop supports a useful overview plus table/chart detail; tablet supports touch-friendly filters and drill-down; phone prioritizes summary, exceptions and focused actions.
- Controls have visible selected states, keyboard operation, labels and accessible focus order.
- Empty, loading, stale, partial and failed states are distinct and explain what the user can do next.
- If an export is available, it carries scope, filters, period, as-of date, definition/version and confidentiality marking.
- The UI never exposes a control whose server operation the caller is not authorized to perform.

### Source data and ownership

- **Candidate source:** KPI rules, exception register, work orders, milestones and notes.
- **Proposed business owner:** Business domain owner; Product Operations maintains workflow (proposed).
- **Validation required:** confirm authoritative system, source field mapping, update cadence, business steward, reconciliation control and permitted detail.
- **Lineage:** every displayed fact must be traceable to dataset, load batch/source timestamp and approved calculation version.

### KPI / calculation contract

- **Related measures:** Open/overdue items, acknowledgement/resolution time, recurrence.
- The metric registry must define grain, time basis, numerator/denominator, inclusion/exclusion, aggregation, currency/unit, zero/missing behavior, effective date, owner, version and caveats.
- Calculation tests must include normal case, edge case, zero denominator, missing value, late-arriving event, duplicate/reversal and aggregation across properties.
- Percentages and rates must be recomputed from summed components at portfolio/region level, not averaged from property percentages unless the measure is explicitly defined as an unweighted average.

### API / service contract

- **Candidate service:** Exception/action/assignment/escalation services.
- Read operations use typed query parameters for scope, period, academic term, comparison, filters, sort, page and page size.
- Responses include `data`, `scope`, `period`, `asOf`, `freshness`, `definitionVersion`, `qualityStatus`, `warnings` and pagination metadata where applicable.
- Mutations (if any) are separate endpoints, require authorization, optimistic concurrency/idempotency where appropriate and append-only audit evidence.

### Permission rule

Linked object scope; assigned role controls update; notes restricted. Scope checks are applied in the API and query layer for every request; changing an identifier in the browser must not broaden access. Exports, AI tools, saved views, drill-down and background jobs inherit the same authorization rules.

### Stale-data and failure behavior

- **Expected freshness:** Rule schedule and source freshness visible.
- **Failure contract:** Deduplicate noise; preserve history; do not evaluate stale rules as current.
- Surface the last successful load and affected source/domain. Keep unaffected modules available where possible. Never blend incomplete sources into a complete-looking KPI.

### Audit, retention and verification

- **Audit:** All transitions, assignment, evidence, close reason and escalation. Record actor, timestamp, action, target, before/after state where applicable, scope, correlation ID and reason for sensitive changes.
- **Retention:** apply an approved schedule by data classification and record type; analytics telemetry should be minimized and should not retain resident-level personal data unless expressly required and approved.
- **Verification:** State machine, dedupe, reassignment and authorization tests. Add positive and negative authorization tests, stale-source tests, export parity tests and UI workflow tests.
- **Product telemetry:** exception_opened, action_assigned, action_resolved. Capture adoption and task outcomes using privacy-conscious events, not raw sensitive data.

### Dependencies and release notes

Dependencies normally include a certified data definition, source owner approval, role/scope mapping, API contract, test dataset and support/runbook owner. Where those dependencies are not available, mark the requirement blocked or deliver an explicitly synthetic/non-production version; do not represent a mock integration as a production integration.

---

## IAM-001 — Support enterprise single sign-on with approved MFA and session policy.

**Priority:** Must  
**Personas:** All roles; P15/P16 govern  
**Decision supported:** Grant the right action to the right person for the right scope

### Problem and intended outcome

Identity and data scopes are complex; provide least-privilege and auditable access. The intended outcome is an observable improvement in decision speed, decision consistency, execution quality or financial/operational performance; validate the baseline and causal contribution before claiming impact.

### Functional behavior

- Provide the capability described by the requirement in the authorized property/region/entity/partner scope.
- Preserve selected property, academic term, reporting period, comparison basis, filter and drill-down context as the user navigates.
- Distinguish actual, target, budget, forecast, commitment, estimate and provisional values wherever relevant.
- Display definition, scope, as-of timestamp, data freshness and known caveats for material figures.
- Provide a clear next step: investigate, compare, export, assign an action or open the authorized source record.
- Do not silently substitute zero for unknown/missing data or change a denominator without indicating it.

### UI acceptance criteria

- The relevant persona can find the capability from its role workspace without requiring a direct URL.
- Desktop supports a useful overview plus table/chart detail; tablet supports touch-friendly filters and drill-down; phone prioritizes summary, exceptions and focused actions.
- Controls have visible selected states, keyboard operation, labels and accessible focus order.
- Empty, loading, stale, partial and failed states are distinct and explain what the user can do next.
- If an export is available, it carries scope, filters, period, as-of date, definition/version and confidentiality marking.
- The UI never exposes a control whose server operation the caller is not authorized to perform.

### Source data and ownership

- **Candidate source:** Enterprise identity provider, role/scope registry and org hierarchy.
- **Proposed business owner:** IAM/Security (proposed).
- **Validation required:** confirm authoritative system, source field mapping, update cadence, business steward, reconciliation control and permitted detail.
- **Lineage:** every displayed fact must be traceable to dataset, load batch/source timestamp and approved calculation version.

### KPI / calculation contract

- **Related measures:** Access certification, denied attempts, stale grants.
- The metric registry must define grain, time basis, numerator/denominator, inclusion/exclusion, aggregation, currency/unit, zero/missing behavior, effective date, owner, version and caveats.
- Calculation tests must include normal case, edge case, zero denominator, missing value, late-arriving event, duplicate/reversal and aggregation across properties.
- Percentages and rates must be recomputed from summed components at portfolio/region level, not averaged from property percentages unless the measure is explicitly defined as an unweighted average.

### API / service contract

- **Candidate service:** Identity/authorization/delegation services.
- Read operations use typed query parameters for scope, period, academic term, comparison, filters, sort, page and page size.
- Responses include `data`, `scope`, `period`, `asOf`, `freshness`, `definitionVersion`, `qualityStatus`, `warnings` and pagination metadata where applicable.
- Mutations (if any) are separate endpoints, require authorization, optimistic concurrency/idempotency where appropriate and append-only audit evidence.

### Permission rule

Default deny; server-side RBAC + scope/attribute controls. Scope checks are applied in the API and query layer for every request; changing an identifier in the browser must not broaden access. Exports, AI tools, saved views, drill-down and background jobs inherit the same authorization rules.

### Stale-data and failure behavior

- **Expected freshness:** Identity/session state event-driven; role changes promptly invalidated.
- **Failure contract:** Fail closed; session expiry requires re-authentication.
- Surface the last successful load and affected source/domain. Keep unaffected modules available where possible. Never blend incomplete sources into a complete-looking KPI.

### Audit, retention and verification

- **Audit:** Login, denial, role/scope changes, delegated use. Record actor, timestamp, action, target, before/after state where applicable, scope, correlation ID and reason for sensitive changes.
- **Retention:** apply an approved schedule by data classification and record type; analytics telemetry should be minimized and should not retain resident-level personal data unless expressly required and approved.
- **Verification:** SSO/MFA, cross-scope, revoked user, expiry and SoD tests. Add positive and negative authorization tests, stale-source tests, export parity tests and UI workflow tests.
- **Product telemetry:** login_succeeded, authorization_denied, active_role_changed. Capture adoption and task outcomes using privacy-conscious events, not raw sensitive data.

### Dependencies and release notes

Dependencies normally include a certified data definition, source owner approval, role/scope mapping, API contract, test dataset and support/runbook owner. Where those dependencies are not available, mark the requirement blocked or deliver an explicitly synthetic/non-production version; do not represent a mock integration as a production integration.

---

## IAM-003 — Enforce property, region, entity, fund, project and partner scope server-side on every request.

**Priority:** Must  
**Personas:** All roles; P15/P16 govern  
**Decision supported:** Grant the right action to the right person for the right scope

### Problem and intended outcome

Identity and data scopes are complex; provide least-privilege and auditable access. The intended outcome is an observable improvement in decision speed, decision consistency, execution quality or financial/operational performance; validate the baseline and causal contribution before claiming impact.

### Functional behavior

- Provide the capability described by the requirement in the authorized property/region/entity/partner scope.
- Preserve selected property, academic term, reporting period, comparison basis, filter and drill-down context as the user navigates.
- Distinguish actual, target, budget, forecast, commitment, estimate and provisional values wherever relevant.
- Display definition, scope, as-of timestamp, data freshness and known caveats for material figures.
- Provide a clear next step: investigate, compare, export, assign an action or open the authorized source record.
- Do not silently substitute zero for unknown/missing data or change a denominator without indicating it.

### UI acceptance criteria

- The relevant persona can find the capability from its role workspace without requiring a direct URL.
- Desktop supports a useful overview plus table/chart detail; tablet supports touch-friendly filters and drill-down; phone prioritizes summary, exceptions and focused actions.
- Controls have visible selected states, keyboard operation, labels and accessible focus order.
- Empty, loading, stale, partial and failed states are distinct and explain what the user can do next.
- If an export is available, it carries scope, filters, period, as-of date, definition/version and confidentiality marking.
- The UI never exposes a control whose server operation the caller is not authorized to perform.

### Source data and ownership

- **Candidate source:** Enterprise identity provider, role/scope registry and org hierarchy.
- **Proposed business owner:** IAM/Security (proposed).
- **Validation required:** confirm authoritative system, source field mapping, update cadence, business steward, reconciliation control and permitted detail.
- **Lineage:** every displayed fact must be traceable to dataset, load batch/source timestamp and approved calculation version.

### KPI / calculation contract

- **Related measures:** Access certification, denied attempts, stale grants.
- The metric registry must define grain, time basis, numerator/denominator, inclusion/exclusion, aggregation, currency/unit, zero/missing behavior, effective date, owner, version and caveats.
- Calculation tests must include normal case, edge case, zero denominator, missing value, late-arriving event, duplicate/reversal and aggregation across properties.
- Percentages and rates must be recomputed from summed components at portfolio/region level, not averaged from property percentages unless the measure is explicitly defined as an unweighted average.

### API / service contract

- **Candidate service:** Identity/authorization/delegation services.
- Read operations use typed query parameters for scope, period, academic term, comparison, filters, sort, page and page size.
- Responses include `data`, `scope`, `period`, `asOf`, `freshness`, `definitionVersion`, `qualityStatus`, `warnings` and pagination metadata where applicable.
- Mutations (if any) are separate endpoints, require authorization, optimistic concurrency/idempotency where appropriate and append-only audit evidence.

### Permission rule

Default deny; server-side RBAC + scope/attribute controls. Scope checks are applied in the API and query layer for every request; changing an identifier in the browser must not broaden access. Exports, AI tools, saved views, drill-down and background jobs inherit the same authorization rules.

### Stale-data and failure behavior

- **Expected freshness:** Identity/session state event-driven; role changes promptly invalidated.
- **Failure contract:** Fail closed; session expiry requires re-authentication.
- Surface the last successful load and affected source/domain. Keep unaffected modules available where possible. Never blend incomplete sources into a complete-looking KPI.

### Audit, retention and verification

- **Audit:** Login, denial, role/scope changes, delegated use. Record actor, timestamp, action, target, before/after state where applicable, scope, correlation ID and reason for sensitive changes.
- **Retention:** apply an approved schedule by data classification and record type; analytics telemetry should be minimized and should not retain resident-level personal data unless expressly required and approved.
- **Verification:** SSO/MFA, cross-scope, revoked user, expiry and SoD tests. Add positive and negative authorization tests, stale-source tests, export parity tests and UI workflow tests.
- **Product telemetry:** login_succeeded, authorization_denied, active_role_changed. Capture adoption and task outcomes using privacy-conscious events, not raw sensitive data.

### Dependencies and release notes

Dependencies normally include a certified data definition, source owner approval, role/scope mapping, API contract, test dataset and support/runbook owner. Where those dependencies are not available, mark the requirement blocked or deliver an explicitly synthetic/non-production version; do not represent a mock integration as a production integration.

---

## DAT-001 — Maintain source-to-target lineage for every certified KPI and report dataset.

**Priority:** Must  
**Personas:** P03/P08/P15; all consumers need trust metadata  
**Decision supported:** Make KPI and source-data trust visible and testable

### Problem and intended outcome

Source freshness, lineage and KPI definitions are opaque; make data trust explicit and testable. The intended outcome is an observable improvement in decision speed, decision consistency, execution quality or financial/operational performance; validate the baseline and causal contribution before claiming impact.

### Functional behavior

- Provide the capability described by the requirement in the authorized property/region/entity/partner scope.
- Preserve selected property, academic term, reporting period, comparison basis, filter and drill-down context as the user navigates.
- Distinguish actual, target, budget, forecast, commitment, estimate and provisional values wherever relevant.
- Display definition, scope, as-of timestamp, data freshness and known caveats for material figures.
- Provide a clear next step: investigate, compare, export, assign an action or open the authorized source record.
- Do not silently substitute zero for unknown/missing data or change a denominator without indicating it.

### UI acceptance criteria

- The relevant persona can find the capability from its role workspace without requiring a direct URL.
- Desktop supports a useful overview plus table/chart detail; tablet supports touch-friendly filters and drill-down; phone prioritizes summary, exceptions and focused actions.
- Controls have visible selected states, keyboard operation, labels and accessible focus order.
- Empty, loading, stale, partial and failed states are distinct and explain what the user can do next.
- If an export is available, it carries scope, filters, period, as-of date, definition/version and confidentiality marking.
- The UI never exposes a control whose server operation the caller is not authorized to perform.

### Source data and ownership

- **Candidate source:** Warehouse, source adapters, metric registry and lineage metadata.
- **Proposed business owner:** Data Governance + domain stewards (proposed).
- **Validation required:** confirm authoritative system, source field mapping, update cadence, business steward, reconciliation control and permitted detail.
- **Lineage:** every displayed fact must be traceable to dataset, load batch/source timestamp and approved calculation version.

### KPI / calculation contract

- **Related measures:** Freshness SLA, lineage coverage, reconciliation, certification.
- The metric registry must define grain, time basis, numerator/denominator, inclusion/exclusion, aggregation, currency/unit, zero/missing behavior, effective date, owner, version and caveats.
- Calculation tests must include normal case, edge case, zero denominator, missing value, late-arriving event, duplicate/reversal and aggregation across properties.
- Percentages and rates must be recomputed from summed components at portfolio/region level, not averaged from property percentages unless the measure is explicitly defined as an unweighted average.

### API / service contract

- **Candidate service:** Metadata/lineage/quality/metric registry services.
- Read operations use typed query parameters for scope, period, academic term, comparison, filters, sort, page and page size.
- Responses include `data`, `scope`, `period`, `asOf`, `freshness`, `definitionVersion`, `qualityStatus`, `warnings` and pagination metadata where applicable.
- Mutations (if any) are separate endpoints, require authorization, optimistic concurrency/idempotency where appropriate and append-only audit evidence.

### Permission rule

Metadata follows source classification; steward-only controls. Scope checks are applied in the API and query layer for every request; changing an identifier in the browser must not broaden access. Exports, AI tools, saved views, drill-down and background jobs inherit the same authorization rules.

### Stale-data and failure behavior

- **Expected freshness:** Track source timestamp, load timestamp and certification.
- **Failure contract:** Quarantine unknown records; dependent metrics marked partial/stale.
- Surface the last successful load and affected source/domain. Keep unaffected modules available where possible. Never blend incomplete sources into a complete-looking KPI.

### Audit, retention and verification

- **Audit:** Load, mapping, certification, override, reconciliation events. Record actor, timestamp, action, target, before/after state where applicable, scope, correlation ID and reason for sensitive changes.
- **Retention:** apply an approved schedule by data classification and record type; analytics telemetry should be minimized and should not retain resident-level personal data unless expressly required and approved.
- **Verification:** Lineage trace, replay, quality, historical and restatement tests. Add positive and negative authorization tests, stale-source tests, export parity tests and UI workflow tests.
- **Product telemetry:** data_refresh_failed, data_quality_failed, metric_version_published. Capture adoption and task outcomes using privacy-conscious events, not raw sensitive data.

### Dependencies and release notes

Dependencies normally include a certified data definition, source owner approval, role/scope mapping, API contract, test dataset and support/runbook owner. Where those dependencies are not available, mark the requirement blocked or deliver an explicitly synthetic/non-production version; do not represent a mock integration as a production integration.

---

## DAT-003 — Provide a governed metric registry with owner, definition, formula, grain, status and version.

**Priority:** Must  
**Personas:** P03/P08/P15; all consumers need trust metadata  
**Decision supported:** Make KPI and source-data trust visible and testable

### Problem and intended outcome

Source freshness, lineage and KPI definitions are opaque; make data trust explicit and testable. The intended outcome is an observable improvement in decision speed, decision consistency, execution quality or financial/operational performance; validate the baseline and causal contribution before claiming impact.

### Functional behavior

- Provide the capability described by the requirement in the authorized property/region/entity/partner scope.
- Preserve selected property, academic term, reporting period, comparison basis, filter and drill-down context as the user navigates.
- Distinguish actual, target, budget, forecast, commitment, estimate and provisional values wherever relevant.
- Display definition, scope, as-of timestamp, data freshness and known caveats for material figures.
- Provide a clear next step: investigate, compare, export, assign an action or open the authorized source record.
- Do not silently substitute zero for unknown/missing data or change a denominator without indicating it.

### UI acceptance criteria

- The relevant persona can find the capability from its role workspace without requiring a direct URL.
- Desktop supports a useful overview plus table/chart detail; tablet supports touch-friendly filters and drill-down; phone prioritizes summary, exceptions and focused actions.
- Controls have visible selected states, keyboard operation, labels and accessible focus order.
- Empty, loading, stale, partial and failed states are distinct and explain what the user can do next.
- If an export is available, it carries scope, filters, period, as-of date, definition/version and confidentiality marking.
- The UI never exposes a control whose server operation the caller is not authorized to perform.

### Source data and ownership

- **Candidate source:** Warehouse, source adapters, metric registry and lineage metadata.
- **Proposed business owner:** Data Governance + domain stewards (proposed).
- **Validation required:** confirm authoritative system, source field mapping, update cadence, business steward, reconciliation control and permitted detail.
- **Lineage:** every displayed fact must be traceable to dataset, load batch/source timestamp and approved calculation version.

### KPI / calculation contract

- **Related measures:** Freshness SLA, lineage coverage, reconciliation, certification.
- The metric registry must define grain, time basis, numerator/denominator, inclusion/exclusion, aggregation, currency/unit, zero/missing behavior, effective date, owner, version and caveats.
- Calculation tests must include normal case, edge case, zero denominator, missing value, late-arriving event, duplicate/reversal and aggregation across properties.
- Percentages and rates must be recomputed from summed components at portfolio/region level, not averaged from property percentages unless the measure is explicitly defined as an unweighted average.

### API / service contract

- **Candidate service:** Metadata/lineage/quality/metric registry services.
- Read operations use typed query parameters for scope, period, academic term, comparison, filters, sort, page and page size.
- Responses include `data`, `scope`, `period`, `asOf`, `freshness`, `definitionVersion`, `qualityStatus`, `warnings` and pagination metadata where applicable.
- Mutations (if any) are separate endpoints, require authorization, optimistic concurrency/idempotency where appropriate and append-only audit evidence.

### Permission rule

Metadata follows source classification; steward-only controls. Scope checks are applied in the API and query layer for every request; changing an identifier in the browser must not broaden access. Exports, AI tools, saved views, drill-down and background jobs inherit the same authorization rules.

### Stale-data and failure behavior

- **Expected freshness:** Track source timestamp, load timestamp and certification.
- **Failure contract:** Quarantine unknown records; dependent metrics marked partial/stale.
- Surface the last successful load and affected source/domain. Keep unaffected modules available where possible. Never blend incomplete sources into a complete-looking KPI.

### Audit, retention and verification

- **Audit:** Load, mapping, certification, override, reconciliation events. Record actor, timestamp, action, target, before/after state where applicable, scope, correlation ID and reason for sensitive changes.
- **Retention:** apply an approved schedule by data classification and record type; analytics telemetry should be minimized and should not retain resident-level personal data unless expressly required and approved.
- **Verification:** Lineage trace, replay, quality, historical and restatement tests. Add positive and negative authorization tests, stale-source tests, export parity tests and UI workflow tests.
- **Product telemetry:** data_refresh_failed, data_quality_failed, metric_version_published. Capture adoption and task outcomes using privacy-conscious events, not raw sensitive data.

### Dependencies and release notes

Dependencies normally include a certified data definition, source owner approval, role/scope mapping, API contract, test dataset and support/runbook owner. Where those dependencies are not available, mark the requirement blocked or deliver an explicitly synthetic/non-production version; do not represent a mock integration as a production integration.

---

## INT-003 — Support controlled file imports for approved spreadsheet-origin datasets during transition.

**Priority:** Must  
**Personas:** P08/P15/P03  
**Decision supported:** Ingest approved sources reliably and repeatably

### Problem and intended outcome

Source systems and file-based processes vary; ingest safely through repeatable and observable contracts. The intended outcome is an observable improvement in decision speed, decision consistency, execution quality or financial/operational performance; validate the baseline and causal contribution before claiming impact.

### Functional behavior

- Provide the capability described by the requirement in the authorized property/region/entity/partner scope.
- Preserve selected property, academic term, reporting period, comparison basis, filter and drill-down context as the user navigates.
- Distinguish actual, target, budget, forecast, commitment, estimate and provisional values wherever relevant.
- Display definition, scope, as-of timestamp, data freshness and known caveats for material figures.
- Provide a clear next step: investigate, compare, export, assign an action or open the authorized source record.
- Do not silently substitute zero for unknown/missing data or change a denominator without indicating it.

### UI acceptance criteria

- The relevant persona can find the capability from its role workspace without requiring a direct URL.
- Desktop supports a useful overview plus table/chart detail; tablet supports touch-friendly filters and drill-down; phone prioritizes summary, exceptions and focused actions.
- Controls have visible selected states, keyboard operation, labels and accessible focus order.
- Empty, loading, stale, partial and failed states are distinct and explain what the user can do next.
- If an export is available, it carries scope, filters, period, as-of date, definition/version and confidentiality marking.
- The UI never exposes a control whose server operation the caller is not authorized to perform.

### Source data and ownership

- **Candidate source:** Approved source API, CDC, exports and governed file templates.
- **Proposed business owner:** Source owners + Data Engineering (proposed).
- **Validation required:** confirm authoritative system, source field mapping, update cadence, business steward, reconciliation control and permitted detail.
- **Lineage:** every displayed fact must be traceable to dataset, load batch/source timestamp and approved calculation version.

### KPI / calculation contract

- **Related measures:** Load success, latency, replay recovery, schema drift.
- The metric registry must define grain, time basis, numerator/denominator, inclusion/exclusion, aggregation, currency/unit, zero/missing behavior, effective date, owner, version and caveats.
- Calculation tests must include normal case, edge case, zero denominator, missing value, late-arriving event, duplicate/reversal and aggregation across properties.
- Percentages and rates must be recomputed from summed components at portfolio/region level, not averaged from property percentages unless the measure is explicitly defined as an unweighted average.

### API / service contract

- **Candidate service:** Integration adapter/ingestion services.
- Read operations use typed query parameters for scope, period, academic term, comparison, filters, sort, page and page size.
- Responses include `data`, `scope`, `period`, `asOf`, `freshness`, `definitionVersion`, `qualityStatus`, `warnings` and pagination metadata where applicable.
- Mutations (if any) are separate endpoints, require authorization, optimistic concurrency/idempotency where appropriate and append-only audit evidence.

### Permission rule

Service credentials least privilege; raw landing restricted. Scope checks are applied in the API and query layer for every request; changing an identifier in the browser must not broaden access. Exports, AI tools, saved views, drill-down and background jobs inherit the same authorization rules.

### Stale-data and failure behavior

- **Expected freshness:** Per-source SLA and batch timestamps.
- **Failure contract:** Idempotent replay; quarantine schema drift/partial loads.
- Surface the last successful load and affected source/domain. Keep unaffected modules available where possible. Never blend incomplete sources into a complete-looking KPI.

### Audit, retention and verification

- **Audit:** Connection changes, batches, retries, file import approvals. Record actor, timestamp, action, target, before/after state where applicable, scope, correlation ID and reason for sensitive changes.
- **Retention:** apply an approved schedule by data classification and record type; analytics telemetry should be minimized and should not retain resident-level personal data unless expressly required and approved.
- **Verification:** Contract, replay, schema drift, file validation tests. Add positive and negative authorization tests, stale-source tests, export parity tests and UI workflow tests.
- **Product telemetry:** integration_run_completed, schema_drift_detected. Capture adoption and task outcomes using privacy-conscious events, not raw sensitive data.

### Dependencies and release notes

Dependencies normally include a certified data definition, source owner approval, role/scope mapping, API contract, test dataset and support/runbook owner. Where those dependencies are not available, mark the requirement blocked or deliver an explicitly synthetic/non-production version; do not represent a mock integration as a production integration.

---

## GOV-002 — Version KPI definitions and prevent silent changes to historical reporting.

**Priority:** Must  
**Personas:** P03/P08/P15/P16; all metric consumers  
**Decision supported:** Make definitions and ownership explicit

### Problem and intended outcome

Business terms and ownership are implicit; formalize stewardship, certification and version control. The intended outcome is an observable improvement in decision speed, decision consistency, execution quality or financial/operational performance; validate the baseline and causal contribution before claiming impact.

### Functional behavior

- Provide the capability described by the requirement in the authorized property/region/entity/partner scope.
- Preserve selected property, academic term, reporting period, comparison basis, filter and drill-down context as the user navigates.
- Distinguish actual, target, budget, forecast, commitment, estimate and provisional values wherever relevant.
- Display definition, scope, as-of timestamp, data freshness and known caveats for material figures.
- Provide a clear next step: investigate, compare, export, assign an action or open the authorized source record.
- Do not silently substitute zero for unknown/missing data or change a denominator without indicating it.

### UI acceptance criteria

- The relevant persona can find the capability from its role workspace without requiring a direct URL.
- Desktop supports a useful overview plus table/chart detail; tablet supports touch-friendly filters and drill-down; phone prioritizes summary, exceptions and focused actions.
- Controls have visible selected states, keyboard operation, labels and accessible focus order.
- Empty, loading, stale, partial and failed states are distinct and explain what the user can do next.
- If an export is available, it carries scope, filters, period, as-of date, definition/version and confidentiality marking.
- The UI never exposes a control whose server operation the caller is not authorized to perform.

### Source data and ownership

- **Candidate source:** Metric registry, data catalog, glossary, assumption register.
- **Proposed business owner:** Business KPI owner + Data Governance (proposed).
- **Validation required:** confirm authoritative system, source field mapping, update cadence, business steward, reconciliation control and permitted detail.
- **Lineage:** every displayed fact must be traceable to dataset, load batch/source timestamp and approved calculation version.

### KPI / calculation contract

- **Related measures:** Owner coverage, certified metric coverage, overdue reviews.
- The metric registry must define grain, time basis, numerator/denominator, inclusion/exclusion, aggregation, currency/unit, zero/missing behavior, effective date, owner, version and caveats.
- Calculation tests must include normal case, edge case, zero denominator, missing value, late-arriving event, duplicate/reversal and aggregation across properties.
- Percentages and rates must be recomputed from summed components at portfolio/region level, not averaged from property percentages unless the measure is explicitly defined as an unweighted average.

### API / service contract

- **Candidate service:** Governance/metric certification/glossary services.
- Read operations use typed query parameters for scope, period, academic term, comparison, filters, sort, page and page size.
- Responses include `data`, `scope`, `period`, `asOf`, `freshness`, `definitionVersion`, `qualityStatus`, `warnings` and pagination metadata where applicable.
- Mutations (if any) are separate endpoints, require authorization, optimistic concurrency/idempotency where appropriate and append-only audit evidence.

### Permission rule

Only stewards publish certified definitions. Scope checks are applied in the API and query layer for every request; changing an identifier in the browser must not broaden access. Exports, AI tools, saved views, drill-down and background jobs inherit the same authorization rules.

### Stale-data and failure behavior

- **Expected freshness:** Version/effective-date based.
- **Failure contract:** Uncertified definitions visibly labelled; no silent formula change.
- Surface the last successful load and affected source/domain. Keep unaffected modules available where possible. Never blend incomplete sources into a complete-looking KPI.

### Audit, retention and verification

- **Audit:** Approvals, version promotion, assumption changes. Record actor, timestamp, action, target, before/after state where applicable, scope, correlation ID and reason for sensitive changes.
- **Retention:** apply an approved schedule by data classification and record type; analytics telemetry should be minimized and should not retain resident-level personal data unless expressly required and approved.
- **Verification:** Orphan metric, version and certification tests. Add positive and negative authorization tests, stale-source tests, export parity tests and UI workflow tests.
- **Product telemetry:** metric_review_completed, assumption_status_changed. Capture adoption and task outcomes using privacy-conscious events, not raw sensitive data.

### Dependencies and release notes

Dependencies normally include a certified data definition, source owner approval, role/scope mapping, API contract, test dataset and support/runbook owner. Where those dependencies are not available, mark the requirement blocked or deliver an explicitly synthetic/non-production version; do not represent a mock integration as a production integration.

---

## AI-001 — Route AI requests only through allow-listed, typed and permission-aware tools.

**Priority:** Must  
**Personas:** All AI-enabled personas  
**Decision supported:** Make AI useful without fabrication or leakage

### Problem and intended outcome

Natural-language assistance can hallucinate or expose information; make AI grounded, permission-aware and bounded. The intended outcome is an observable improvement in decision speed, decision consistency, execution quality or financial/operational performance; validate the baseline and causal contribution before claiming impact.

### Functional behavior

- Provide the capability described by the requirement in the authorized property/region/entity/partner scope.
- Preserve selected property, academic term, reporting period, comparison basis, filter and drill-down context as the user navigates.
- Distinguish actual, target, budget, forecast, commitment, estimate and provisional values wherever relevant.
- Display definition, scope, as-of timestamp, data freshness and known caveats for material figures.
- Provide a clear next step: investigate, compare, export, assign an action or open the authorized source record.
- Do not silently substitute zero for unknown/missing data or change a denominator without indicating it.

### UI acceptance criteria

- The relevant persona can find the capability from its role workspace without requiring a direct URL.
- Desktop supports a useful overview plus table/chart detail; tablet supports touch-friendly filters and drill-down; phone prioritizes summary, exceptions and focused actions.
- Controls have visible selected states, keyboard operation, labels and accessible focus order.
- Empty, loading, stale, partial and failed states are distinct and explain what the user can do next.
- If an export is available, it carries scope, filters, period, as-of date, definition/version and confidentiality marking.
- The UI never exposes a control whose server operation the caller is not authorized to perform.

### Source data and ownership

- **Candidate source:** Approved semantic APIs and permission-tagged document corpus.
- **Proposed business owner:** AI/Product Governance + Security + business owner (proposed).
- **Validation required:** confirm authoritative system, source field mapping, update cadence, business steward, reconciliation control and permitted detail.
- **Lineage:** every displayed fact must be traceable to dataset, load batch/source timestamp and approved calculation version.

### KPI / calculation contract

- **Related measures:** Citation/grounding, corrections, cost/task, denied tool calls.
- The metric registry must define grain, time basis, numerator/denominator, inclusion/exclusion, aggregation, currency/unit, zero/missing behavior, effective date, owner, version and caveats.
- Calculation tests must include normal case, edge case, zero denominator, missing value, late-arriving event, duplicate/reversal and aggregation across properties.
- Percentages and rates must be recomputed from summed components at portfolio/region level, not averaged from property percentages unless the measure is explicitly defined as an unweighted average.

### API / service contract

- **Candidate service:** AI orchestration and typed tools.
- Read operations use typed query parameters for scope, period, academic term, comparison, filters, sort, page and page size.
- Responses include `data`, `scope`, `period`, `asOf`, `freshness`, `definitionVersion`, `qualityStatus`, `warnings` and pagination metadata where applicable.
- Mutations (if any) are separate endpoints, require authorization, optimistic concurrency/idempotency where appropriate and append-only audit evidence.

### Permission rule

Every tool call reauthorized; same scope as user. Scope checks are applied in the API and query layer for every request; changing an identifier in the browser must not broaden access. Exports, AI tools, saved views, drill-down and background jobs inherit the same authorization rules.

### Stale-data and failure behavior

- **Expected freshness:** Context freshness inherited from source API; cache tied to data version and scope.
- **Failure contract:** Fallback to non-AI analytics; no side effects before confirmation.
- Surface the last successful load and affected source/domain. Keep unaffected modules available where possible. Never blend incomplete sources into a complete-looking KPI.

### Audit, retention and verification

- **Audit:** Model/version/tool references, redacted use/cost metadata. Record actor, timestamp, action, target, before/after state where applicable, scope, correlation ID and reason for sensitive changes.
- **Retention:** apply an approved schedule by data classification and record type; analytics telemetry should be minimized and should not retain resident-level personal data unless expressly required and approved.
- **Verification:** Prompt injection, ACL, numerical consistency, budget tests. Add positive and negative authorization tests, stale-source tests, export parity tests and UI workflow tests.
- **Product telemetry:** ai_tool_invoked, ai_answer_generated, ai_budget_exhausted. Capture adoption and task outcomes using privacy-conscious events, not raw sensitive data.

### Dependencies and release notes

Dependencies normally include a certified data definition, source owner approval, role/scope mapping, API contract, test dataset and support/runbook owner. Where those dependencies are not available, mark the requirement blocked or deliver an explicitly synthetic/non-production version; do not represent a mock integration as a production integration.

---

## AI-002 — Separate deterministic metric results from model-generated interpretation.

**Priority:** Must  
**Personas:** All AI-enabled personas  
**Decision supported:** Make AI useful without fabrication or leakage

### Problem and intended outcome

Natural-language assistance can hallucinate or expose information; make AI grounded, permission-aware and bounded. The intended outcome is an observable improvement in decision speed, decision consistency, execution quality or financial/operational performance; validate the baseline and causal contribution before claiming impact.

### Functional behavior

- Provide the capability described by the requirement in the authorized property/region/entity/partner scope.
- Preserve selected property, academic term, reporting period, comparison basis, filter and drill-down context as the user navigates.
- Distinguish actual, target, budget, forecast, commitment, estimate and provisional values wherever relevant.
- Display definition, scope, as-of timestamp, data freshness and known caveats for material figures.
- Provide a clear next step: investigate, compare, export, assign an action or open the authorized source record.
- Do not silently substitute zero for unknown/missing data or change a denominator without indicating it.

### UI acceptance criteria

- The relevant persona can find the capability from its role workspace without requiring a direct URL.
- Desktop supports a useful overview plus table/chart detail; tablet supports touch-friendly filters and drill-down; phone prioritizes summary, exceptions and focused actions.
- Controls have visible selected states, keyboard operation, labels and accessible focus order.
- Empty, loading, stale, partial and failed states are distinct and explain what the user can do next.
- If an export is available, it carries scope, filters, period, as-of date, definition/version and confidentiality marking.
- The UI never exposes a control whose server operation the caller is not authorized to perform.

### Source data and ownership

- **Candidate source:** Approved semantic APIs and permission-tagged document corpus.
- **Proposed business owner:** AI/Product Governance + Security + business owner (proposed).
- **Validation required:** confirm authoritative system, source field mapping, update cadence, business steward, reconciliation control and permitted detail.
- **Lineage:** every displayed fact must be traceable to dataset, load batch/source timestamp and approved calculation version.

### KPI / calculation contract

- **Related measures:** Citation/grounding, corrections, cost/task, denied tool calls.
- The metric registry must define grain, time basis, numerator/denominator, inclusion/exclusion, aggregation, currency/unit, zero/missing behavior, effective date, owner, version and caveats.
- Calculation tests must include normal case, edge case, zero denominator, missing value, late-arriving event, duplicate/reversal and aggregation across properties.
- Percentages and rates must be recomputed from summed components at portfolio/region level, not averaged from property percentages unless the measure is explicitly defined as an unweighted average.

### API / service contract

- **Candidate service:** AI orchestration and typed tools.
- Read operations use typed query parameters for scope, period, academic term, comparison, filters, sort, page and page size.
- Responses include `data`, `scope`, `period`, `asOf`, `freshness`, `definitionVersion`, `qualityStatus`, `warnings` and pagination metadata where applicable.
- Mutations (if any) are separate endpoints, require authorization, optimistic concurrency/idempotency where appropriate and append-only audit evidence.

### Permission rule

Every tool call reauthorized; same scope as user. Scope checks are applied in the API and query layer for every request; changing an identifier in the browser must not broaden access. Exports, AI tools, saved views, drill-down and background jobs inherit the same authorization rules.

### Stale-data and failure behavior

- **Expected freshness:** Context freshness inherited from source API; cache tied to data version and scope.
- **Failure contract:** Fallback to non-AI analytics; no side effects before confirmation.
- Surface the last successful load and affected source/domain. Keep unaffected modules available where possible. Never blend incomplete sources into a complete-looking KPI.

### Audit, retention and verification

- **Audit:** Model/version/tool references, redacted use/cost metadata. Record actor, timestamp, action, target, before/after state where applicable, scope, correlation ID and reason for sensitive changes.
- **Retention:** apply an approved schedule by data classification and record type; analytics telemetry should be minimized and should not retain resident-level personal data unless expressly required and approved.
- **Verification:** Prompt injection, ACL, numerical consistency, budget tests. Add positive and negative authorization tests, stale-source tests, export parity tests and UI workflow tests.
- **Product telemetry:** ai_tool_invoked, ai_answer_generated, ai_budget_exhausted. Capture adoption and task outcomes using privacy-conscious events, not raw sensitive data.

### Dependencies and release notes

Dependencies normally include a certified data definition, source owner approval, role/scope mapping, API contract, test dataset and support/runbook owner. Where those dependencies are not available, mark the requirement blocked or deliver an explicitly synthetic/non-production version; do not represent a mock integration as a production integration.

---

## AI-003 — Show scope, period, as-of timestamp, metric definition and limitations in analytical answers.

**Priority:** Must  
**Personas:** All AI-enabled personas  
**Decision supported:** Make AI useful without fabrication or leakage

### Problem and intended outcome

Natural-language assistance can hallucinate or expose information; make AI grounded, permission-aware and bounded. The intended outcome is an observable improvement in decision speed, decision consistency, execution quality or financial/operational performance; validate the baseline and causal contribution before claiming impact.

### Functional behavior

- Provide the capability described by the requirement in the authorized property/region/entity/partner scope.
- Preserve selected property, academic term, reporting period, comparison basis, filter and drill-down context as the user navigates.
- Distinguish actual, target, budget, forecast, commitment, estimate and provisional values wherever relevant.
- Display definition, scope, as-of timestamp, data freshness and known caveats for material figures.
- Provide a clear next step: investigate, compare, export, assign an action or open the authorized source record.
- Do not silently substitute zero for unknown/missing data or change a denominator without indicating it.

### UI acceptance criteria

- The relevant persona can find the capability from its role workspace without requiring a direct URL.
- Desktop supports a useful overview plus table/chart detail; tablet supports touch-friendly filters and drill-down; phone prioritizes summary, exceptions and focused actions.
- Controls have visible selected states, keyboard operation, labels and accessible focus order.
- Empty, loading, stale, partial and failed states are distinct and explain what the user can do next.
- If an export is available, it carries scope, filters, period, as-of date, definition/version and confidentiality marking.
- The UI never exposes a control whose server operation the caller is not authorized to perform.

### Source data and ownership

- **Candidate source:** Approved semantic APIs and permission-tagged document corpus.
- **Proposed business owner:** AI/Product Governance + Security + business owner (proposed).
- **Validation required:** confirm authoritative system, source field mapping, update cadence, business steward, reconciliation control and permitted detail.
- **Lineage:** every displayed fact must be traceable to dataset, load batch/source timestamp and approved calculation version.

### KPI / calculation contract

- **Related measures:** Citation/grounding, corrections, cost/task, denied tool calls.
- The metric registry must define grain, time basis, numerator/denominator, inclusion/exclusion, aggregation, currency/unit, zero/missing behavior, effective date, owner, version and caveats.
- Calculation tests must include normal case, edge case, zero denominator, missing value, late-arriving event, duplicate/reversal and aggregation across properties.
- Percentages and rates must be recomputed from summed components at portfolio/region level, not averaged from property percentages unless the measure is explicitly defined as an unweighted average.

### API / service contract

- **Candidate service:** AI orchestration and typed tools.
- Read operations use typed query parameters for scope, period, academic term, comparison, filters, sort, page and page size.
- Responses include `data`, `scope`, `period`, `asOf`, `freshness`, `definitionVersion`, `qualityStatus`, `warnings` and pagination metadata where applicable.
- Mutations (if any) are separate endpoints, require authorization, optimistic concurrency/idempotency where appropriate and append-only audit evidence.

### Permission rule

Every tool call reauthorized; same scope as user. Scope checks are applied in the API and query layer for every request; changing an identifier in the browser must not broaden access. Exports, AI tools, saved views, drill-down and background jobs inherit the same authorization rules.

### Stale-data and failure behavior

- **Expected freshness:** Context freshness inherited from source API; cache tied to data version and scope.
- **Failure contract:** Fallback to non-AI analytics; no side effects before confirmation.
- Surface the last successful load and affected source/domain. Keep unaffected modules available where possible. Never blend incomplete sources into a complete-looking KPI.

### Audit, retention and verification

- **Audit:** Model/version/tool references, redacted use/cost metadata. Record actor, timestamp, action, target, before/after state where applicable, scope, correlation ID and reason for sensitive changes.
- **Retention:** apply an approved schedule by data classification and record type; analytics telemetry should be minimized and should not retain resident-level personal data unless expressly required and approved.
- **Verification:** Prompt injection, ACL, numerical consistency, budget tests. Add positive and negative authorization tests, stale-source tests, export parity tests and UI workflow tests.
- **Product telemetry:** ai_tool_invoked, ai_answer_generated, ai_budget_exhausted. Capture adoption and task outcomes using privacy-conscious events, not raw sensitive data.

### Dependencies and release notes

Dependencies normally include a certified data definition, source owner approval, role/scope mapping, API contract, test dataset and support/runbook owner. Where those dependencies are not available, mark the requirement blocked or deliver an explicitly synthetic/non-production version; do not represent a mock integration as a production integration.

---

## AI-004 — Require explicit confirmation before AI creates, assigns, publishes or distributes anything.

**Priority:** Must  
**Personas:** All AI-enabled personas  
**Decision supported:** Make AI useful without fabrication or leakage

### Problem and intended outcome

Natural-language assistance can hallucinate or expose information; make AI grounded, permission-aware and bounded. The intended outcome is an observable improvement in decision speed, decision consistency, execution quality or financial/operational performance; validate the baseline and causal contribution before claiming impact.

### Functional behavior

- Provide the capability described by the requirement in the authorized property/region/entity/partner scope.
- Preserve selected property, academic term, reporting period, comparison basis, filter and drill-down context as the user navigates.
- Distinguish actual, target, budget, forecast, commitment, estimate and provisional values wherever relevant.
- Display definition, scope, as-of timestamp, data freshness and known caveats for material figures.
- Provide a clear next step: investigate, compare, export, assign an action or open the authorized source record.
- Do not silently substitute zero for unknown/missing data or change a denominator without indicating it.

### UI acceptance criteria

- The relevant persona can find the capability from its role workspace without requiring a direct URL.
- Desktop supports a useful overview plus table/chart detail; tablet supports touch-friendly filters and drill-down; phone prioritizes summary, exceptions and focused actions.
- Controls have visible selected states, keyboard operation, labels and accessible focus order.
- Empty, loading, stale, partial and failed states are distinct and explain what the user can do next.
- If an export is available, it carries scope, filters, period, as-of date, definition/version and confidentiality marking.
- The UI never exposes a control whose server operation the caller is not authorized to perform.

### Source data and ownership

- **Candidate source:** Approved semantic APIs and permission-tagged document corpus.
- **Proposed business owner:** AI/Product Governance + Security + business owner (proposed).
- **Validation required:** confirm authoritative system, source field mapping, update cadence, business steward, reconciliation control and permitted detail.
- **Lineage:** every displayed fact must be traceable to dataset, load batch/source timestamp and approved calculation version.

### KPI / calculation contract

- **Related measures:** Citation/grounding, corrections, cost/task, denied tool calls.
- The metric registry must define grain, time basis, numerator/denominator, inclusion/exclusion, aggregation, currency/unit, zero/missing behavior, effective date, owner, version and caveats.
- Calculation tests must include normal case, edge case, zero denominator, missing value, late-arriving event, duplicate/reversal and aggregation across properties.
- Percentages and rates must be recomputed from summed components at portfolio/region level, not averaged from property percentages unless the measure is explicitly defined as an unweighted average.

### API / service contract

- **Candidate service:** AI orchestration and typed tools.
- Read operations use typed query parameters for scope, period, academic term, comparison, filters, sort, page and page size.
- Responses include `data`, `scope`, `period`, `asOf`, `freshness`, `definitionVersion`, `qualityStatus`, `warnings` and pagination metadata where applicable.
- Mutations (if any) are separate endpoints, require authorization, optimistic concurrency/idempotency where appropriate and append-only audit evidence.

### Permission rule

Every tool call reauthorized; same scope as user. Scope checks are applied in the API and query layer for every request; changing an identifier in the browser must not broaden access. Exports, AI tools, saved views, drill-down and background jobs inherit the same authorization rules.

### Stale-data and failure behavior

- **Expected freshness:** Context freshness inherited from source API; cache tied to data version and scope.
- **Failure contract:** Fallback to non-AI analytics; no side effects before confirmation.
- Surface the last successful load and affected source/domain. Keep unaffected modules available where possible. Never blend incomplete sources into a complete-looking KPI.

### Audit, retention and verification

- **Audit:** Model/version/tool references, redacted use/cost metadata. Record actor, timestamp, action, target, before/after state where applicable, scope, correlation ID and reason for sensitive changes.
- **Retention:** apply an approved schedule by data classification and record type; analytics telemetry should be minimized and should not retain resident-level personal data unless expressly required and approved.
- **Verification:** Prompt injection, ACL, numerical consistency, budget tests. Add positive and negative authorization tests, stale-source tests, export parity tests and UI workflow tests.
- **Product telemetry:** ai_tool_invoked, ai_answer_generated, ai_budget_exhausted. Capture adoption and task outcomes using privacy-conscious events, not raw sensitive data.

### Dependencies and release notes

Dependencies normally include a certified data definition, source owner approval, role/scope mapping, API contract, test dataset and support/runbook owner. Where those dependencies are not available, mark the requirement blocked or deliver an explicitly synthetic/non-production version; do not represent a mock integration as a production integration.

---

## P3-003 — Generate partner-approved KPI packs with agreement version and reporting period.

**Priority:** Must  
**Personas:** P10/P04/P13/P03/P16  
**Decision supported:** Track partner obligations and contract-aligned operating outcomes

### Problem and intended outcome

Partner obligations and operating outcomes span documents and systems; manage commitments and contract-aligned reporting. The intended outcome is an observable improvement in decision speed, decision consistency, execution quality or financial/operational performance; validate the baseline and causal contribution before claiming impact.

### Functional behavior

- Provide the capability described by the requirement in the authorized property/region/entity/partner scope.
- Preserve selected property, academic term, reporting period, comparison basis, filter and drill-down context as the user navigates.
- Distinguish actual, target, budget, forecast, commitment, estimate and provisional values wherever relevant.
- Display definition, scope, as-of timestamp, data freshness and known caveats for material figures.
- Provide a clear next step: investigate, compare, export, assign an action or open the authorized source record.
- Do not silently substitute zero for unknown/missing data or change a denominator without indicating it.

### UI acceptance criteria

- The relevant persona can find the capability from its role workspace without requiring a direct URL.
- Desktop supports a useful overview plus table/chart detail; tablet supports touch-friendly filters and drill-down; phone prioritizes summary, exceptions and focused actions.
- Controls have visible selected states, keyboard operation, labels and accessible focus order.
- Empty, loading, stale, partial and failed states are distinct and explain what the user can do next.
- If an export is available, it carries scope, filters, period, as-of date, definition/version and confidentiality marking.
- The UI never exposes a control whose server operation the caller is not authorized to perform.

### Source data and ownership

- **Candidate source:** Approved partner records, contracts, project/property relationships.
- **Proposed business owner:** University partnership + Legal + Finance (proposed).
- **Validation required:** confirm authoritative system, source field mapping, update cadence, business steward, reconciliation control and permitted detail.
- **Lineage:** every displayed fact must be traceable to dataset, load batch/source timestamp and approved calculation version.

### KPI / calculation contract

- **Related measures:** Obligation completeness/on-time reporting/project outcomes.
- The metric registry must define grain, time basis, numerator/denominator, inclusion/exclusion, aggregation, currency/unit, zero/missing behavior, effective date, owner, version and caveats.
- Calculation tests must include normal case, edge case, zero denominator, missing value, late-arriving event, duplicate/reversal and aggregation across properties.
- Percentages and rates must be recomputed from summed components at portfolio/region level, not averaged from property percentages unless the measure is explicitly defined as an unweighted average.

### API / service contract

- **Candidate service:** Partner/agreement/obligation/report services.
- Read operations use typed query parameters for scope, period, academic term, comparison, filters, sort, page and page size.
- Responses include `data`, `scope`, `period`, `asOf`, `freshness`, `definitionVersion`, `qualityStatus`, `warnings` and pagination metadata where applicable.
- Mutations (if any) are separate endpoints, require authorization, optimistic concurrency/idempotency where appropriate and append-only audit evidence.

### Permission rule

Partner-specific scope; agreement/financial detail restricted. Scope checks are applied in the API and query layer for every request; changing an identifier in the browser must not broaden access. Exports, AI tools, saved views, drill-down and background jobs inherit the same authorization rules.

### Stale-data and failure behavior

- **Expected freshness:** On agreement change / reporting cadence.
- **Failure contract:** Agreement and obligation status unknown must not be treated as compliant.
- Surface the last successful load and affected source/domain. Keep unaffected modules available where possible. Never blend incomplete sources into a complete-looking KPI.

### Audit, retention and verification

- **Audit:** Agreement version, obligation, evidence and distribution audit. Record actor, timestamp, action, target, before/after state where applicable, scope, correlation ID and reason for sensitive changes.
- **Retention:** apply an approved schedule by data classification and record type; analytics telemetry should be minimized and should not retain resident-level personal data unless expressly required and approved.
- **Verification:** Many-to-many partner links, deadline and audience tests. Add positive and negative authorization tests, stale-source tests, export parity tests and UI workflow tests.
- **Product telemetry:** partner_profile_opened, obligation_status_changed. Capture adoption and task outcomes using privacy-conscious events, not raw sensitive data.

### Dependencies and release notes

Dependencies normally include a certified data definition, source owner approval, role/scope mapping, API contract, test dataset and support/runbook owner. Where those dependencies are not available, mark the requirement blocked or deliver an explicitly synthetic/non-production version; do not represent a mock integration as a production integration.

---

## INV-002 — Record report period, data cut-off, metric version, preparer, reviewer, approver and recipient list.

**Priority:** Must  
**Personas:** P14/P03/P04/P16  
**Decision supported:** Produce controlled and reproducible ownership disclosures

### Problem and intended outcome

External reports require reconciliation and controlled disclosure; create reproducible recipient-specific packages. The intended outcome is an observable improvement in decision speed, decision consistency, execution quality or financial/operational performance; validate the baseline and causal contribution before claiming impact.

### Functional behavior

- Provide the capability described by the requirement in the authorized property/region/entity/partner scope.
- Preserve selected property, academic term, reporting period, comparison basis, filter and drill-down context as the user navigates.
- Distinguish actual, target, budget, forecast, commitment, estimate and provisional values wherever relevant.
- Display definition, scope, as-of timestamp, data freshness and known caveats for material figures.
- Provide a clear next step: investigate, compare, export, assign an action or open the authorized source record.
- Do not silently substitute zero for unknown/missing data or change a denominator without indicating it.

### UI acceptance criteria

- The relevant persona can find the capability from its role workspace without requiring a direct URL.
- Desktop supports a useful overview plus table/chart detail; tablet supports touch-friendly filters and drill-down; phone prioritizes summary, exceptions and focused actions.
- Controls have visible selected states, keyboard operation, labels and accessible focus order.
- Empty, loading, stale, partial and failed states are distinct and explain what the user can do next.
- If an export is available, it carries scope, filters, period, as-of date, definition/version and confidentiality marking.
- The UI never exposes a control whose server operation the caller is not authorized to perform.

### Source data and ownership

- **Candidate source:** Approved entity/fund mapping, finance and report registry.
- **Proposed business owner:** Finance / Investor Reporting (proposed).
- **Validation required:** confirm authoritative system, source field mapping, update cadence, business steward, reconciliation control and permitted detail.
- **Lineage:** every displayed fact must be traceable to dataset, load batch/source timestamp and approved calculation version.

### KPI / calculation contract

- **Related measures:** Timeliness, correction rate, disclosure exceptions.
- The metric registry must define grain, time basis, numerator/denominator, inclusion/exclusion, aggregation, currency/unit, zero/missing behavior, effective date, owner, version and caveats.
- Calculation tests must include normal case, edge case, zero denominator, missing value, late-arriving event, duplicate/reversal and aggregation across properties.
- Percentages and rates must be recomputed from summed components at portfolio/region level, not averaged from property percentages unless the measure is explicitly defined as an unweighted average.

### API / service contract

- **Candidate service:** Ownership reporting and report-package services.
- Read operations use typed query parameters for scope, period, academic term, comparison, filters, sort, page and page size.
- Responses include `data`, `scope`, `period`, `asOf`, `freshness`, `definitionVersion`, `qualityStatus`, `warnings` and pagination metadata where applicable.
- Mutations (if any) are separate endpoints, require authorization, optimistic concurrency/idempotency where appropriate and append-only audit evidence.

### Permission rule

Fund/entity recipient allowlist; preparer/reviewer separation. Scope checks are applied in the API and query layer for every request; changing an identifier in the browser must not broaden access. Exports, AI tools, saved views, drill-down and background jobs inherit the same authorization rules.

### Stale-data and failure behavior

- **Expected freshness:** Period-close/report schedule.
- **Failure contract:** Fail closed on missing approval or scope mismatch.
- Surface the last successful load and affected source/domain. Keep unaffected modules available where possible. Never blend incomplete sources into a complete-looking KPI.

### Audit, retention and verification

- **Audit:** Package version, preparer, reviewer, recipients, distribution. Record actor, timestamp, action, target, before/after state where applicable, scope, correlation ID and reason for sensitive changes.
- **Retention:** apply an approved schedule by data classification and record type; analytics telemetry should be minimized and should not retain resident-level personal data unless expressly required and approved.
- **Verification:** Reproduce package, tenant isolation and SoD tests. Add positive and negative authorization tests, stale-source tests, export parity tests and UI workflow tests.
- **Product telemetry:** investor_package_approved, ownership_report_accessed. Capture adoption and task outcomes using privacy-conscious events, not raw sensitive data.

### Dependencies and release notes

Dependencies normally include a certified data definition, source owner approval, role/scope mapping, API contract, test dataset and support/runbook owner. Where those dependencies are not available, mark the requirement blocked or deliver an explicitly synthetic/non-production version; do not represent a mock integration as a production integration.

---

## LEG-001 — Maintain a restricted register of approved material obligations, dates, owners and evidence references.

**Priority:** Must  
**Personas:** P16/P10/P13/P14  
**Decision supported:** Track selected obligations and control evidence without disclosing privileged content

### Problem and intended outcome

Obligations and risk evidence are sensitive; provide controlled reminders, evidence and review. The intended outcome is an observable improvement in decision speed, decision consistency, execution quality or financial/operational performance; validate the baseline and causal contribution before claiming impact.

### Functional behavior

- Provide the capability described by the requirement in the authorized property/region/entity/partner scope.
- Preserve selected property, academic term, reporting period, comparison basis, filter and drill-down context as the user navigates.
- Distinguish actual, target, budget, forecast, commitment, estimate and provisional values wherever relevant.
- Display definition, scope, as-of timestamp, data freshness and known caveats for material figures.
- Provide a clear next step: investigate, compare, export, assign an action or open the authorized source record.
- Do not silently substitute zero for unknown/missing data or change a denominator without indicating it.

### UI acceptance criteria

- The relevant persona can find the capability from its role workspace without requiring a direct URL.
- Desktop supports a useful overview plus table/chart detail; tablet supports touch-friendly filters and drill-down; phone prioritizes summary, exceptions and focused actions.
- Controls have visible selected states, keyboard operation, labels and accessible focus order.
- Empty, loading, stale, partial and failed states are distinct and explain what the user can do next.
- If an export is available, it carries scope, filters, period, as-of date, definition/version and confidentiality marking.
- The UI never exposes a control whose server operation the caller is not authorized to perform.

### Source data and ownership

- **Candidate source:** Approved contract metadata, risk/control registers.
- **Proposed business owner:** Legal/Risk/Compliance (proposed).
- **Validation required:** confirm authoritative system, source field mapping, update cadence, business steward, reconciliation control and permitted detail.
- **Lineage:** every displayed fact must be traceable to dataset, load batch/source timestamp and approved calculation version.

### KPI / calculation contract

- **Related measures:** Obligation timeliness, remediation age, evidence completeness.
- The metric registry must define grain, time basis, numerator/denominator, inclusion/exclusion, aggregation, currency/unit, zero/missing behavior, effective date, owner, version and caveats.
- Calculation tests must include normal case, edge case, zero denominator, missing value, late-arriving event, duplicate/reversal and aggregation across properties.
- Percentages and rates must be recomputed from summed components at portfolio/region level, not averaged from property percentages unless the measure is explicitly defined as an unweighted average.

### API / service contract

- **Candidate service:** Legal obligation/risk evidence services.
- Read operations use typed query parameters for scope, period, academic term, comparison, filters, sort, page and page size.
- Responses include `data`, `scope`, `period`, `asOf`, `freshness`, `definitionVersion`, `qualityStatus`, `warnings` and pagination metadata where applicable.
- Mutations (if any) are separate endpoints, require authorization, optimistic concurrency/idempotency where appropriate and append-only audit evidence.

### Permission rule

Matter-level access; privileged content excluded by default. Scope checks are applied in the API and query layer for every request; changing an identifier in the browser must not broaden access. Exports, AI tools, saved views, drill-down and background jobs inherit the same authorization rules.

### Stale-data and failure behavior

- **Expected freshness:** On source change and agreed review schedule.
- **Failure contract:** Do not infer legal meaning; escalate ambiguous extraction to counsel.
- Surface the last successful load and affected source/domain. Keep unaffected modules available where possible. Never blend incomplete sources into a complete-looking KPI.

### Audit, retention and verification

- **Audit:** Access, status, evidence and review history. Record actor, timestamp, action, target, before/after state where applicable, scope, correlation ID and reason for sensitive changes.
- **Retention:** apply an approved schedule by data classification and record type; analytics telemetry should be minimized and should not retain resident-level personal data unless expressly required and approved.
- **Verification:** ACL/matter isolation, overdue and citation tests. Add positive and negative authorization tests, stale-source tests, export parity tests and UI workflow tests.
- **Product telemetry:** legal_obligation_viewed, control_remediation_updated. Capture adoption and task outcomes using privacy-conscious events, not raw sensitive data.

### Dependencies and release notes

Dependencies normally include a certified data definition, source owner approval, role/scope mapping, API contract, test dataset and support/runbook owner. Where those dependencies are not available, mark the requirement blocked or deliver an explicitly synthetic/non-production version; do not represent a mock integration as a production integration.

---

## OPS-002 — Support configurable freshness classes and critical-metric staleness thresholds.

**Priority:** Must  
**Personas:** P15/P08/P02/P03  
**Decision supported:** Show if the platform and data are safe/current to use

### Problem and intended outcome

Users cannot distinguish an outage from stale source data; make service and data health visible. The intended outcome is an observable improvement in decision speed, decision consistency, execution quality or financial/operational performance; validate the baseline and causal contribution before claiming impact.

### Functional behavior

- Provide the capability described by the requirement in the authorized property/region/entity/partner scope.
- Preserve selected property, academic term, reporting period, comparison basis, filter and drill-down context as the user navigates.
- Distinguish actual, target, budget, forecast, commitment, estimate and provisional values wherever relevant.
- Display definition, scope, as-of timestamp, data freshness and known caveats for material figures.
- Provide a clear next step: investigate, compare, export, assign an action or open the authorized source record.
- Do not silently substitute zero for unknown/missing data or change a denominator without indicating it.

### UI acceptance criteria

- The relevant persona can find the capability from its role workspace without requiring a direct URL.
- Desktop supports a useful overview plus table/chart detail; tablet supports touch-friendly filters and drill-down; phone prioritizes summary, exceptions and focused actions.
- Controls have visible selected states, keyboard operation, labels and accessible focus order.
- Empty, loading, stale, partial and failed states are distinct and explain what the user can do next.
- If an export is available, it carries scope, filters, period, as-of date, definition/version and confidentiality marking.
- The UI never exposes a control whose server operation the caller is not authorized to perform.

### Source data and ownership

- **Candidate source:** Monitoring, integration runs, quality checks and incident register.
- **Proposed business owner:** IT Operations + Data Operations (proposed).
- **Validation required:** confirm authoritative system, source field mapping, update cadence, business steward, reconciliation control and permitted detail.
- **Lineage:** every displayed fact must be traceable to dataset, load batch/source timestamp and approved calculation version.

### KPI / calculation contract

- **Related measures:** Availability, latency, refresh SLA, incident MTTR.
- The metric registry must define grain, time basis, numerator/denominator, inclusion/exclusion, aggregation, currency/unit, zero/missing behavior, effective date, owner, version and caveats.
- Calculation tests must include normal case, edge case, zero denominator, missing value, late-arriving event, duplicate/reversal and aggregation across properties.
- Percentages and rates must be recomputed from summed components at portfolio/region level, not averaged from property percentages unless the measure is explicitly defined as an unweighted average.

### API / service contract

- **Candidate service:** Platform health/pipeline/freshness services.
- Read operations use typed query parameters for scope, period, academic term, comparison, filters, sort, page and page size.
- Responses include `data`, `scope`, `period`, `asOf`, `freshness`, `definitionVersion`, `qualityStatus`, `warnings` and pagination metadata where applicable.
- Mutations (if any) are separate endpoints, require authorization, optimistic concurrency/idempotency where appropriate and append-only audit evidence.

### Permission rule

Admin and read-only operational scopes. Scope checks are applied in the API and query layer for every request; changing an identifier in the browser must not broaden access. Exports, AI tools, saved views, drill-down and background jobs inherit the same authorization rules.

### Stale-data and failure behavior

- **Expected freshness:** Operational monitoring cadence.
- **Failure contract:** Expose partial/outage state; never label stale data current.
- Surface the last successful load and affected source/domain. Keep unaffected modules available where possible. Never blend incomplete sources into a complete-looking KPI.

### Audit, retention and verification

- **Audit:** Incident, threshold/config changes and recovery. Record actor, timestamp, action, target, before/after state where applicable, scope, correlation ID and reason for sensitive changes.
- **Retention:** apply an approved schedule by data classification and record type; analytics telemetry should be minimized and should not retain resident-level personal data unless expressly required and approved.
- **Verification:** Outage, stale state and failover tests. Add positive and negative authorization tests, stale-source tests, export parity tests and UI workflow tests.
- **Product telemetry:** platform_health_viewed, freshness_threshold_changed. Capture adoption and task outcomes using privacy-conscious events, not raw sensitive data.

### Dependencies and release notes

Dependencies normally include a certified data definition, source owner approval, role/scope mapping, API contract, test dataset and support/runbook owner. Where those dependencies are not available, mark the requirement blocked or deliver an explicitly synthetic/non-production version; do not represent a mock integration as a production integration.

---

# Part VI — Business information, KPI and analytical contracts

## 11. Metric governance rules

A metric is a governed product asset. It must not be defined only in a spreadsheet, copied into multiple endpoints or re-created independently by a language model. A metric cannot be certified until its definition, grain, source mapping, business owner, calculation, aggregation and test cases are approved. Until then it must be marked **provisional**.

Each metric definition must include: stable key; display name and synonyms; business purpose; formula; numerator and denominator; fact grain; eligible population; inclusion/exclusion rules; time basis and timezone; aggregation behavior; currency/unit and rounding; missing/zero/unknown behavior; source table/field; refresh SLA; owner/steward; definition version/effective date; quality rules; permitted persona scopes; test vectors; and known limitations.

### 11.1 Critical distinction: leasing, occupancy and availability

- **Rentable inventory** is the bed/unit inventory eligible for rent on an effective date, not necessarily the physical inventory count.
- **Executed leased inventory** is inventory covered by a qualifying executed lease for a selected term/date, subject to cancellations, transfers, start/end dates and the business definition of executed.
- **Preleasing** is future-term executed lease coverage measured as of a specific snapshot date.
- **Physical occupancy** depends on physical move-in/move-out or occupancy status at a date; it is not automatically equivalent to executed lease coverage.
- **Available inventory** is a derived state whose calculation must account for offline units/beds, reserved inventory, holds, maintenance readiness, future term and qualifying lease status.
- **Economic occupancy** may be defined using collected/recognized rent relative to potential rent, but the definition and denominator must be explicitly approved.

The platform must display these measures separately and label the date/term basis. Never use a generic “occupancy” label where the underlying measure is ambiguous.

### 11.2 Critical distinction: revenue, cash, commitments and NOI

Contractual scheduled rent, recognized revenue, billed charges, cash collections, AR balance, concessions, bad debt, AP expense, purchase commitments, capital expenditure and operating expenses are distinct financial concepts. NOI depends on accounting policy and the company's reporting convention. A prototype may use a simplified illustrative definition, but production certification requires approval from Finance/Controller and reconciliation to the approved financial statements.

### 11.3 Critical distinction: property, ownership and partner dimensions

A physical property, management contract, legal owner, asset-holding entity, fund/JV, investor, lender and university partner may have different relationships. The data model must represent these relationships effective-dated and many-to-many where required. A property roll-up is not automatically a legal entity or investor roll-up.

# 23. Business KPI and Analytical Framework

## 23.1 KPI governance

Every KPI must have a documented contract: name and plain-language definition; business/technical owner; numerator, denominator and exclusions; unit and aggregation behavior; date basis; grain (bed, lease, unit, property, region, entity, portfolio); source and refresh expectation; calculation version and effective date; known limitations and permitted comparisons.

A metric is not certified merely because it can be calculated. It must be approved by its business owner, usually with Finance or the relevant data owner.

## 23.2 Leasing and demand measures

- **Lead volume:** count of unique qualified or raw leads based on approved deduplication.
- **Lead-to-tour conversion:** tours divided by eligible leads for a defined cohort and period.
- **Tour-to-application conversion:** applications divided by tours under approved cohort logic.
- **Application-to-lease conversion:** executed leases divided by eligible applications.
- **Lead-to-lease conversion:** executed leases divided by eligible leads; source attribution and time-window rules must be explicit.
- **Leasing pace:** cumulative executed lease commitments by snapshot date divided by a defined target or comparable inventory denominator.
- **Preleasing percentage:** future-period beds committed by executed leases divided by rentable beds for that period; exclusions and lease-status rules must be explicit.
- **Average contracted rent per bed:** contracted rent divided by the defined rentable/leased bed basis.
- **Effective rent:** contractual rent adjusted for concessions and approved incentives over the relevant term, not simply asking rent.
- **Concession rate:** approved concessions divided by a defined rent basis.
- **Cancellation rate:** canceled leases divided by applicable executed/approved lease cohort, with status/time-window rules.

## 23.3 Occupancy and inventory measures

- **Physical occupancy:** occupied beds at snapshot date divided by rentable beds at that date.
- **Leased occupancy:** beds covered by qualifying executed leases for a future/defined period divided by rentable beds for that period.
- **Economic occupancy:** collected or recognized rental income divided by potential rent using Finance-approved definition; not interchangeable with physical occupancy.
- **Availability:** rentable beds not occupied or committed under applicable date/status logic.
- **Vacancy days:** days an eligible rentable bed is vacant between qualifying occupancy/lease events, excluding approved offline periods.
- **Make-ready days:** time from defined move-out/inspection trigger to ready-for-lease status.
- **Occupied bed-days:** sum of occupied beds across a period; useful for normalizing selected costs and revenue.

## 23.4 Renewal and retention measures

- **Renewal offer rate:** eligible expiring leases with an offer divided by eligible expiring leases.
- **Renewal response rate:** leases with recorded response divided by offers issued or the eligible cohort, as explicitly selected.
- **Renewal rate:** signed renewals divided by approved eligible expiring lease cohort; transfers and roommate changes need explicit treatment.
- **Retention yield:** financial value of retained leases compared with expected replacement economics, using approved assumptions.

## 23.5 Financial and asset measures

- **Potential rental income:** rent expected if all relevant rentable inventory were leased at the defined asking/contractual basis.
- **Net rental revenue:** rent after approved concessions, vacancy loss and accounting adjustments, according to Finance-approved definition.
- **Operating expense per bed:** expense divided by clearly defined bed count (total, rentable, occupied or occupied bed-days equivalent).
- **NOI:** revenue less operating expenses under the approved management definition. Exclusions such as taxes, insurance, capital items or management fees must be explicit and reconciled to official reporting.
- **NOI margin:** NOI divided by specified revenue basis.
- **Budget variance:** actual less budget, with favorable/unfavorable direction defined by metric type.
- **Forecast variance:** actual less approved forecast version, preserving forecast timestamp.
- **Forecast accuracy:** error measured by MAE, WAPE or bias with guardrails for small denominators and seasonal cohorts.
- **Capex variance:** actual/committed/forecast capital cost compared with approved budget.
- **Return on capex:** incremental approved benefit divided by capex under defined period and attribution method; use cautiously where causality is uncertain.
- **DSCR, debt yield, cap rate or return measures:** only where relevant data are authorized and calculations approved by Finance/Investment.

## 23.6 Operations and cost measures

Work-order response and resolution times; SLA compliance by severity; backlog volume and age distribution; repeat issue rate; preventive maintenance completion; unit/bed turn cost and duration; cost per rentable/occupied bed or occupied bed-day; utility consumption per occupied bed-day with weather/property normalization where possible; vendor spend and contract compliance; purchase commitment versus budget.

## 23.7 Market and investment measures

Market preleasing/occupancy/rent growth from licensed sources; new supply under construction/recently delivered/planned; university enrollment and housing-capacity trends from credible public sources; competitor rent and concessions with date/source/confidence; local demand/supply exposure; development lease-up/stabilization trajectory; underwriting-to-actual NOI/capex variance; valuation sensitivity under authorized assumptions.

## 23.8 Aggregation warnings

Not every metric can be averaged. Percentages should normally be recomputed from aggregated numerators and denominators. Per-bed metrics need the appropriate weighted denominator. Lease measures may not map cleanly to bed measures. Averages across stabilized and lease-up assets can mislead. The semantic layer must enforce valid aggregation and warn when comparisons combine incompatible populations.

---

# 24. Analytical Capabilities Beyond Traditional Reporting

## 24.1 Driver-based performance analysis

The platform should move from “what is the variance?” to “which factors account for the variance?” A revenue shortfall may reflect fewer leased beds than plan, lower achieved rent, higher concessions, delayed move-ins, cancellations, vacancy/offline inventory, collection shortfall or timing differences between operational and accounting recognition.

An expense increase may reflect volume/occupancy differences, price/rate changes, utility consumption or weather, repairs and unusual events, vendor pricing/scope, staffing/overtime or accrual/coding changes.

Show a bridge or decomposition where reliable data supports it, and explicitly mark unexplained residuals rather than inventing a causal explanation.

## 24.2 Academic-cycle and seasonal analytics

Student housing has a distinct calendar. Support calendar year, fiscal year, academic year, semester/quarter and custom leasing season; comparable day-/week-of-season analysis; preleasing milestones, move-in, move-out and summer turn cycles; nonstandard lease terms; new delivery/lease-up cohort comparison; and summer/non-academic demand where applicable.

Do not compare “September this year” with “September last year” without checking whether the academic-cycle milestone and reporting basis are comparable.

## 24.3 Forecasting and scenario management

Forecasts should be layered and explainable:

1. **Baseline:** seasonal pace/run-rate with transparent assumptions.
2. **Statistical:** suitable models for seasonality, trend and cohort behavior.
3. **Driver-based:** leasing pace, renewals, rent, concessions, payroll, utilities and turns.
4. **Scenario:** user-controlled changes to selected assumptions.
5. **Management override:** authorized, reason-coded adjustments with version history.

Every forecast should include horizon, model version, data cut-off, assumptions, uncertainty range and back-test performance. Preserve prior versions so actual results can be compared with what management knew at the time.

## 24.4 Pricing and concession optimization

A later capability may analyze the trade-off between rent, concessions, occupancy and lease velocity. Initially this should be decision support rather than autonomous pricing.

Potential functions include asking versus achieved/effective rent by floor plan and term; remaining inventory and days to lease-up; competitor pricing and incentives; historical conversion at different offer levels where sample quality permits; revenue/NOI sensitivities; and human approval/audit of recommendations.

Algorithmic pricing requires legal, fairness, market-conduct, data-suitability and policy review. Do not coordinate prices with competitors or use restricted non-public competitor information improperly.

## 24.5 Performance benchmarking

Benchmark at three levels: **internal** (property/region and same-property trends); **external market** (licensed third-party and reliable public data); and **underwriting/plan** (actual and forecast versus approved business plan).

Peer groups should consider market, campus, asset type, class, age, scale, campus proximity, stabilization, ownership/management structure and lease model where available. Avoid rankings without context.

## 24.6 Action effectiveness and organizational learning

An exception should not simply close when a user marks it complete. Capture what was observed, likely cause, selected action, approver/owner, implementation date, expected outcome, actual outcome and recurrence. This creates a learning loop and distinguishes action completion from real improvement.

---

## 11.4 Calculation validation suite

| Test ID | Scenario | Expected result | Domain |
|---|---|---|---|
| CAL-001 | Portfolio occupancy is weighted | Two properties have 80/100 and 45/50 occupied beds; portfolio physical occupancy must be 125/150 = 83.33%, not the simple mean 85%. | Occupancy aggregation |
| CAL-002 | Zero denominator returns N/A | If rentable beds are zero, occupancy and per-bed rates return a non-numeric state with reason, not 0% or infinity. | Null handling |
| CAL-003 | Offline inventory handled once | Beds offline during the selected effective date are excluded from rentable inventory according to the approved rule and are not subtracted twice. | Inventory |
| CAL-004 | Lease event cancellation not double-counted | An executed lease later cancelled reduces the qualifying cohort once; a duplicate cancellation event does not reduce twice. | Leasing events |
| CAL-005 | Late-arriving lease event | A lease event loaded late updates the affected historical snapshot/restate policy transparently and preserves source/load timestamps. | Temporal data |
| CAL-006 | Preleasing uses snapshot date | Future-term leased beds measured as at a selected date do not include leases executed after that snapshot. | Academic term |
| CAL-007 | Academic pace aligns milestone | Prior-year pace comparison aligns on days-before-term-start or defined milestone, not simply identical calendar date. | Academic calendar |
| CAL-008 | Funnel cohort definition consistent | A prospect is counted once per cohort/stage according to defined deduplication and attribution rules. | Funnel |
| CAL-009 | Pending renewal not decline | Pending/offered renewals remain pending; conversion denominator includes eligible cohort based on approved maturity window. | Renewal |
| CAL-010 | Rent weighted by bed-month | Average rent is weighted by applicable bed-months or unit-months, not a simple average of property averages. | Rent |
| CAL-011 | Concessions applied once | Concession value is attributed to the correct lease/period and is not deducted again if already netted in source revenue. | Effective rent |
| CAL-012 | Revenue versus collections | Billed/recognized revenue and cash collections remain separate measures; payment timing does not rewrite revenue. | Revenue |
| CAL-013 | AR aging uses due date | Aging bucket derives from approved due date and as-of date; credits, disputes and unapplied payments follow defined rules. | Receivables |
| CAL-014 | NOI mapping controlled | Only approved operating income and expense categories contribute to NOI; capital/non-operating items are excluded according to mapping. | NOI |
| CAL-015 | Budget version retained | A revised budget does not silently overwrite the approved original baseline; variance shows selected version. | Budget |
| CAL-016 | Actual/forecast cut-over explicit | A forecast can contain actualized periods and future projected periods, with a clear cut-over date and no double counting. | Forecast |
| CAL-017 | Variance favorable sign is category-aware | Expense below budget may be favorable while revenue below budget is unfavorable; label does not rely on raw sign alone. | Variance |
| CAL-018 | Currency consolidation explicit | Amounts in different currencies are not summed without approved FX rate, date basis and translated/original currency display. | Currency |
| CAL-019 | Average inventory denominator documented | Per-bed measures use an approved average or period-end denominator consistently and disclose which one. | Per-bed metrics |
| CAL-020 | Historical hierarchy as-of | A property’s region/entity assignment for a historical period uses effective-dated mapping, not current mapping applied backwards. | Hierarchy |
| CAL-021 | Restatement is versioned | A corrected source or mapping creates a traceable restatement/data version with impact history. | Restatement |
| CAL-022 | Duplicate source record quarantined | Duplicate natural key/load key is detected and handled by deterministic idempotency rules. | ETL |
| CAL-023 | Missing does not equal zero | A missing source feed or unknown amount is shown as missing/stale, not zero. | Quality |
| CAL-024 | Budget with zero baseline | Variance percent for zero budget displays N/A or defined special case; absolute variance remains available. | Variance |
| CAL-025 | Work order SLA pause policy | SLA elapsed time follows approved business hours, pause statuses and priority policy. | Maintenance |
| CAL-026 | Turn duration uses event boundaries | Make-ready duration uses agreed start/end events and excludes cancelled/reopened duplicates. | Turns |
| CAL-027 | Campaign attribution window | Lead-to-lease attribution applies a versioned attribution window and exposes unattributed/multi-touch outcomes. | Marketing |
| CAL-028 | Vendor spend includes commitments once | Actual invoiced spend and open commitments are distinct and combined only by an explicit forecast view. | Procurement |
| CAL-029 | Capex versus expense classification | Capitalized/project spend is separated from operating expense according to approved accounting classification. | Capex |
| CAL-030 | AI narrative cannot alter metrics | AI-generated commentary reproduces supplied metric values and links to the source view; it cannot calculate or mutate the result. | AI grounding |

# Part VII — Data platform and integration requirements

# 26. Product Data and Technical Architecture

## 26.1 Reference architecture

- **Experience:** React + TypeScript PWA.
- **Backend:** C# / .NET REST APIs, initially a modular monolith or small set of well-bounded services.
- **Data:** SQL Server operational/analytics schemas and warehouse; optional lake/lakehouse when volume and source diversity justify it.
- **Identity:** enterprise identity provider with SSO, MFA and conditional access.
- **Integration:** source adapters, APIs, scheduled ingestion, files/CDC/events as approved.
- **AI:** provider-neutral orchestration service with governed semantic tools and retrieval.
- **Hosting:** enterprise-approved cloud or on-premises, based on security, integration and operating requirements.

## 26.2 Logical data layers

1. **Source systems:** PMS, CRM, GL/ERP, maintenance, procurement, marketing, HR, project controls, market data and document systems.
2. **Landing/raw:** immutable extracts, source metadata, arrival timestamps and load IDs.
3. **Staging/standardization:** type normalization, mapping, deduplication, identity resolution and data-quality checks.
4. **Canonical operational model:** common identifiers for property, unit, bed, lease, vendor, account, entity, partner, project and approved employee/role attributes.
5. **Warehouse/dimensional model:** facts and dimensions at declared grain, with historical snapshots/effective dates.
6. **Semantic layer:** certified metrics, versions, business rules, hierarchy security and aggregation logic.
7. **Application services:** role context, dashboards, reporting, forecasts, alerts, actions and integrations.
8. **Presentation:** persona workspaces, exploration, mobile tasks and approved reports.

## 26.3 Key data domains and likely source integrations

| Domain | Representative data | Likely source type | Priority |
|---|---|---|---|
| Property / inventory | Property, building, unit, room, bed, status, rentable dates | PMS / operations | Highest |
| Leasing / CRM | Lead, source, tour, application, approval, lease, cancellation, renewal | Leasing CRM / PMS | Highest |
| Accounting | GL, AP, AR, journal, account, vendor, cost center, budget | ERP / accounting | Highest |
| Occupancy | Current status, future lease commitments, move-in/out | PMS | Highest |
| Budget / forecast | Approved budgets, versions, assumptions, reforecast | FP&A / spreadsheets / planning tool | Highest |
| Maintenance | Work order, category, severity, SLA, completion, turn | Maintenance platform / PMS | High |
| Marketing | Campaign, source, channel, cost, leads, conversion | Marketing / CRM / ad platforms | High |
| Procurement | Purchase order, commitment, vendor, contract, approval | Procurement / AP | Medium-high |
| Development | Stage, budget, schedule, change order, cost-to-complete | Project controls / spreadsheets | Medium-high |
| University partner | Agreement, reporting obligation, SLA, project commitment | Contract system and partner data | Medium-high |
| Market intelligence | Supply, advertised rent, enrollment, competitor data | Licensed vendors and public data | Medium |
| HR / staffing | Approved staffing levels, labor hours, training | HRIS / timekeeping | Medium; restricted |
| Resident experience | Survey, service issue, review themes, satisfaction | Survey / service tools | Medium; privacy controls |
| Ownership / investor | Fund/entity mapping, capital, distributions, approved reports | Investor/accounting platform | Medium; highly restricted |

## 26.4 Dimensional data model expansion

Recommended dimensions: DimDate, DimAcademicPeriod, DimProperty, DimBuilding, DimUnit, DimRoom, DimBed, DimRegion, DimMarket, DimUniversity, DimCampus, DimOwnershipEntity, DimFund, DimJV, DimPartner, DimManager, DimLeaseType, DimLeaseStatus, DimLeadSource, DimChannel, DimFloorPlan, DimAccount, DimCostCenter, DimRevenueCategory, DimExpenseCategory, DimVendor, DimContract, DimProject, DimAssetComponent, DimScenario, DimForecastVersion, DimBudgetVersion, DimSourceSystem, DimDataQualityStatus and DimApprovalStatus. Employee/team dimensions should be purpose-limited and approved.

Representative fact tables:

- FactLeaseEvent (event grain, not simply one row per lease).
- FactLeaseSnapshot (lease/property/bed as-of date).
- FactLeasingFunnelSnapshot (property/channel/cohort/stage/date).
- FactOccupancySnapshot (bed or inventory grain as-of date).
- FactRenewalCohort and FactRenewalEvent.
- FactLead and FactMarketingSpend.
- FactFinancialTransaction (GL line grain).
- FactBudgetLine and FactForecastLine (scenario/version grain).
- FactReceivableSnapshot / FactCollectionEvent.
- FactWorkOrderEvent and FactWorkOrderSnapshot.
- FactUnitTurnMilestone.
- FactPurchaseCommitment / FactPurchaseOrderLine.
- FactUtilityConsumption.
- FactCapexProjectCost and FactProjectMilestone.
- FactPartnerObligationStatus.
- FactException and FactActionOutcome.

For every fact, document grain, natural key, late-arriving data behavior, effective-date rules and reconciliation method.

## 26.5 Entity and hierarchy modeling

One property may be operated by one manager, owned by a separate legal entity, financed through a fund/JV and subject to a university partnership agreement. Use effective-dated relationship tables rather than assuming one property maps to one owner.

Relationships should include property-to-operational-manager; property-to-legal-owner/entity (effective dates and share where applicable); property-to-fund/JV (effective dates and allocation rules); property-to-university/partner (relationship type and agreement); property-to-region; project-to-property/future asset; and user-to-role-to-data-scope (effective dates, delegation and expiry).

## 26.6 Integration patterns

Support REST APIs for current data and approved actions; scheduled extracts for batch-only systems; CDC where available/approved; event-driven updates for time-sensitive events; secure file ingestion for governed exports during transition; and manual approved uploads only as controlled exceptions with source/date/version metadata.

No browser client should connect directly to the SQL warehouse. All access passes through authenticated APIs and authorization rules.

## 26.7 Data freshness tiers

| Data class | Target freshness (subject to source capability) | Example |
|---|---|---|
| Critical operational status | Near real time to 15 minutes | Urgent work order, lead queue, critical inventory |
| Leasing activity | 15 minutes to several hours | Lead, application, executed lease events |
| Financial actuals | Daily or source close schedule | Posted GL, AP/AR |
| Budget / forecast | Approved version or refresh | Budget and latest forecast |
| Market intelligence | Daily, weekly or monthly as source permits | Competitor rent, supply, enrollment |
| Investor / partner reporting | Controlled reporting cycle | Approved quarterly package |

These are target service levels, not claims about present systems. Each source needs an agreed freshness SLA and late-data behavior.

## 26.8 Application architecture and service boundaries

Start with explicit logical modules: identity/authorization; portfolio/organization; leasing/occupancy; renewal/resident economics; financial performance; forecasting/scenarios; property operations/maintenance; procurement/vendor analytics; asset/investment; development/P3; reporting/distribution; exception/action management; AI orchestration; data administration/observability.

Split into independently deployed microservices only when independent scaling, ownership, release cadence, reliability isolation or integration needs justify the operating cost. Logical boundaries should exist from the beginning even if the first implementation deploys as one service.

## 26.9 API design principles

Versioned REST contracts; consistent paging/filter conventions; server-side filtering, aggregation and authorization; typed DTOs with explicit units, periods and freshness; stable identifiers; idempotency for approved writes; correlation IDs and audit events; standardized errors; rate/query limits; cautious caching; OpenAPI contracts, generated client types and automated contract tests.

## 26.10 PWA and mobile architecture

Use an installable PWA with responsive layouts and app-shell caching. Offline access is limited to approved non-sensitive reference data and low-risk queued actions. Sensitive financial, resident and investor data should not persist in browser cache by default. Purge user-scoped caches on sign-out, permission change and session expiry. Use enterprise-approved token storage. Support accessible forms, charts, tables and touch interactions. Design mobile tasks for property/facilities roles rather than shrinking desktop pages.

---
## 12.1 Candidate source-to-domain map

| Data domain | Candidate source-of-record type | Minimum useful grain | Business steward (proposed) | Refresh target to validate | Control / reconciliation |
|---|---|---|---|---|---|
| Property and inventory | PMS / property master | Property, unit, bed, effective date | Property operations | Daily or on source change | Inventory counts, key uniqueness, effective status |
| Leasing funnel | CRM / leasing platform | Prospect/application/lease event | Leasing operations | Daily; event-based where available | Duplicate prospects, stage completeness, cohort controls |
| Lease agreements | PMS / lease system | Lease header and bed allocation | Leasing / property operations | Daily | Executed lease count and cancellations to source totals |
| Move-in/out | PMS / resident operations | Bed occupancy event/date | Property operations | Daily | Overlaps, gap detection, physical occupancy tie-out |
| Renewal | PMS / leasing | Expiring lease cohort/event | Leasing operations | Daily/weekly | Eligible cohort and renewal status tie-out |
| GL actuals | ERP/accounting | Journal line / account / entity / period | Controller | Daily during close; finalized close | Trial balance and statement reconciliation |
| AR and cash | ERP/PMS subledger | Invoice/charge/payment/allocation | Controller / AR | Daily | Subledger-to-GL, aging and cash reconciliation |
| AP and commitments | ERP/procurement | Invoice/PO/commitment line | Finance / procurement | Daily/weekly | Open PO and AP reconciliation |
| Budget / forecast | FP&A / approved workbook initially | Account/property/period/scenario/version | FP&A | Approved submission cycle | Version, approval and cross-foot controls |
| Work orders / turns | Maintenance system | Work order / turn milestone | Facilities | Daily or event-based | Status history, SLA and backlog reconciliation |
| Marketing | Ad platforms / CRM | Campaign/channel/day/property | Marketing | Daily/weekly | Spend totals, attribution and source coverage |
| Development/capex | Project controls / ERP | Project/WBS/commitment/milestone | Development | Weekly/monthly | Approved budget, change orders and cost-to-complete |
| Contracts/obligations | Contract repository | Agreement/obligation/deadline | Legal / partnership owner | On change / periodic | Approved version and evidence reference |
| Market/campus | Licensed/public providers | Market/campus/date/methodology | Market intelligence owner | Provider cadence | Provenance, license, date and coverage |

The refresh targets are proposed service objectives, not knowledge of actual source latency. Each source integration requires a signed-off data contract and runbook before production use.

## 12.2 Spreadsheet transition policy

Spreadsheets should be treated as potential source inputs, report outputs, working models or analytical artifacts—not presumed to be obsolete or authoritative. For each workbook/process discovered in authorized workshops, inventory its owner, purpose, audience, inputs, formulas, refresh, approval, distribution, version history, controls, personal/confidential fields and business criticality. Classify it as: (a) retain as controlled source, (b) ingest to warehouse, (c) replace with application view, (d) convert into planning input, (e) archive after validation, or (f) retain as analyst sandbox.

For approved workbook ingestion: preserve original file and checksum; validate template version; map column headers to canonical fields; reject unknown columns or invalid types; show row-level validation errors; prevent duplicate batch loads; require submitter and period; record approver where the data affects official planning; and maintain import history. Never scrape employee drives or ingest workbooks without authorization.

## 12.3 Data contract minimum

Each inbound feed must document: source owner and technical contact; business purpose; legal/contractual right to process; allowed fields; natural key; grain; schema/version; extraction method; expected cadence; event/period time semantics; timezone; currency; null/enum rules; late-arriving/correction policy; deletion/retention; control totals; reconciliation; quality thresholds; failure/retry; security classification; and change notification procedure.

## 12.4 Data quality dimensions

- Completeness: expected records/fields present.
- Validity: domain, format, range and enum constraints.
- Uniqueness: natural key duplicates and idempotent ingestion.
- Referential integrity: valid property, bed, entity, account, term and vendor keys.
- Timeliness: source age and load latency against domain-specific SLA.
- Consistency: cross-system agreement and internal arithmetic.
- Reconciliation: source control totals to curated warehouse totals.
- Fitness: whether coverage/grain is adequate for a particular KPI or workflow.

A data quality score must not mask a critical failed check by averaging it with many passing checks. Critical controls should block certification of affected metrics.

## 12.5 Historical data and snapshots

Preserve both business-effective time and system-observed/load time where late events or restatements matter. Support effective-dated property hierarchy, bed availability, ownership, management, account mapping, target and budget version. Retain periodic snapshots needed for leasing pace, inventory, renewal cohorts, financial close and forecast accuracy. Do not overwrite historical state merely because the current source row changed.

## 12.6 Integration orchestration

Ingestion should be idempotent, retryable, observable and recoverable. Each batch has a unique batch ID, source timestamp, extraction time, row counts, rejected rows, checksum, schema version, processing state and reconciliation status. Reprocessing a batch must not double-count events. Poison records should be quarantined with actionable diagnostics. Rejected records must remain recoverable subject to approved retention.

# Part VIII — API and application-service contracts

## 13. API design principles

The REST API is a versioned application contract, not a thin pass-through to warehouse tables. API operations should represent business questions and authorized user workflows. Use ASP.NET Core with OpenAPI, typed request/response DTOs, centralized validation, authorization policies, structured logging and correlation IDs. The API should call domain/query services; query services call curated semantic views or stored procedures with parameterized inputs. Do not expose raw SQL, table names or arbitrary user-supplied expressions.

### 13.1 Common request context

A query may accept only the relevant subset of:

- `propertyIds`, `regionIds`, `entityIds`, `fundIds`, `projectIds`, `partnerIds` — identifiers are still validated against server-side grants.
- `academicYearId`, `termId`, `startDate`, `endDate`, `asOfDate` — mutually consistent period selectors.
- `comparison` — prior year, prior term, budget, forecast, target, peer group or custom approved comparison.
- `filters` — allow-listed field/operator/value objects; no raw SQL or dynamic identifiers.
- `groupBy` — allow-listed dimensions.
- `sort`, `page`, `pageSize` — bounded, stable pagination with deterministic tie-breakers.
- `include` — explicit expansions; restricted by role and query-cost policy.

The API must derive the caller identity, role assignments and permitted scopes from trusted server-side claims/grants. Client-supplied organization IDs are requests, not proof of authorization.

### 13.2 Standard response envelope

```json
{
  "data": [],
  "meta": {
    "requestId": "correlation-id",
    "scope": { "propertyIds": [], "regionIds": [] },
    "period": { "type": "academicTerm", "id": "AY27-FALL" },
    "asOf": "2026-12-06T12:00:00Z",
    "freshness": { "status": "current", "sourceTimestamp": "2026-12-06T10:00:00Z", "loadedAt": "2026-12-06T10:10:00Z" },
    "definitionVersion": "leasing.pace.v2",
    "qualityStatus": "certified",
    "warnings": [],
    "pagination": { "page": 1, "pageSize": 50, "totalItems": 235 }
  }
}
```

The envelope is illustrative. For each endpoint, define which metadata fields are mandatory. Avoid returning sensitive scope metadata to callers if it exposes entities they are not authorized to know exist.

### 13.3 Standard errors

Use consistent problem-details responses with stable error codes. Recommended classes:

| HTTP | Code example | Meaning | UI behavior |
|---|---|---|---|
| 400 | `INVALID_FILTER` | Invalid or contradictory query | Inline field error; preserve entered values |
| 401 | `AUTHENTICATION_REQUIRED` | Missing/expired authentication | Re-authenticate; do not retry indefinitely |
| 403 | `SCOPE_NOT_AUTHORIZED` | Requested scope not permitted | Show access explanation without leaking record existence |
| 404 | `RESOURCE_NOT_FOUND` | Authorized resource absent | Safe empty/not-found state |
| 409 | `VERSION_CONFLICT` | Concurrent update / stale version | Refresh and ask user to reconcile |
| 422 | `BUSINESS_RULE_FAILED` | Domain validation failed | Explain rule and remediation |
| 429 | `RATE_LIMITED` | Rate/cost limit reached | Backoff; preserve user state |
| 503 | `SOURCE_UNAVAILABLE` | Source/domain service unavailable | Show last-good timestamp and stale status |
| 500 | `UNEXPECTED_ERROR` | Unhandled failure | Friendly message and correlation ID |

Never return stack traces, SQL, connection strings, raw provider errors or internal record details to end users.

## 13.4 Candidate API catalogue

Routes are illustrative and should be versioned under `/api/v1`. They are candidate contracts, not a final service decomposition.

| API group | Example route | Purpose | Typical consumers |
|---|---|---|---|
| Session/workspace | `GET /api/v1/me/workspace` | Resolve allowed roles, home workspace, scope and preferences | All |
| Portfolio | `GET /api/v1/portfolio/summary` | Portfolio scorecard and KPI context | Executive, COO, finance, asset |
| Properties | `GET /api/v1/properties` | Scoped property list and filter metadata | Most roles |
| Property detail | `GET /api/v1/properties/{id}/summary` | Property operating/financial snapshot | Property, regional, asset |
| Leasing pace | `GET /api/v1/leasing/pace` | Current versus target/prior pace by term | Leasing, analyst, regional |
| Leasing funnel | `GET /api/v1/leasing/funnel` | Stage counts, conversion and aging | Leasing, analyst, marketing |
| Leasing cohorts | `GET /api/v1/leasing/cohorts` | Executed, cancelled, net lease cohorts | Leasing, analyst |
| Inventory | `GET /api/v1/inventory/status` | Rentable, occupied, leased, available and offline inventory | Property, facilities, leasing |
| Occupancy | `GET /api/v1/occupancy/trend` | Physical/leased/prelease trend | All with appropriate aggregation |
| Renewals | `GET /api/v1/renewals/cohorts` | Renewal eligibility, progress and outcome | Leasing, property, regional |
| Revenue | `GET /api/v1/finance/revenue` | Contractual/recognized/billed/collected metrics | Finance, asset |
| Financial statement | `GET /api/v1/finance/pnl` | Actual/budget/forecast P&L | Finance, asset, executive summaries |
| Variance bridge | `GET /api/v1/finance/variance-bridge` | Quantified drivers of variance | Finance, asset, regional summary |
| Expenses | `GET /api/v1/finance/expenses` | Expense detail and normalization | Finance, procurement, property |
| Commitments | `GET /api/v1/procurement/commitments` | PO/commitment versus actual view | Finance, procurement |
| Work orders | `GET /api/v1/operations/work-orders` | Backlog, priority, age and SLA | Property, facilities, COO |
| Turns | `GET /api/v1/operations/turns` | Move-out to make-ready milestones | Property, facilities, leasing |
| Marketing | `GET /api/v1/marketing/performance` | Campaign spend and funnel quality | Marketing, leasing |
| Asset plans | `GET /api/v1/assets/{id}/plan-performance` | Actual versus approved asset plan | Asset, finance, investment |
| Development | `GET /api/v1/projects/{id}/performance` | Schedule, budget, change, forecast | Development, asset, finance |
| Partner obligations | `GET /api/v1/partners/{id}/obligations` | Authorized agreement obligations and evidence | P3, legal, partnership |
| Reports | `POST /api/v1/reports` | Create report definition/output | Analysts, finance, managers |
| Saved views | `GET /api/v1/saved-views` | Retrieve scoped saved views | All |
| Exceptions | `GET /api/v1/exceptions` | Retrieve filtered actionable exceptions | Managers, executives |
| Actions | `POST /api/v1/actions` | Create an action with scope and owner | Authorized users |
| Action update | `PATCH /api/v1/actions/{id}` | Update permitted status/comment/due date | Authorized assignees/managers |
| AI query | `POST /api/v1/ai/queries` | Submit bounded natural-language analytical question | Enabled roles |
| AI feedback | `POST /api/v1/ai/feedback` | Record answer usefulness/correction | Enabled roles |
| Admin freshness | `GET /api/v1/admin/data-health` | Show feed freshness/quality by source | Data/platform admin |
| Audit search | `GET /api/v1/admin/audit-events` | Search permitted audit records | Security/audit roles |

### 13.5 Query and service contracts

For each route, document request schema, allowed filters/sorts/groups, paging maximums, default time range, supported comparison, scope enforcement, query budget, response schema, source timestamp, definition version, warning codes, cache policy, failure states and associated requirement IDs. Reports and AI tool calls must use the same endpoints/semantic services as interactive views wherever feasible.

### 13.6 Mutation and workflow contract

Any create/update operation requires: authorized action; server-side business validation; reason/comment where material; idempotency key for retriable create operations; optimistic concurrency/version token for updates; audit event; resulting state; and clear conflict handling. A mutation in the PWA action tracker must not be presented as a mutation in the source PMS/ERP. Write-back to a source system is a separate integration capability requiring explicit data-owner approval and end-to-end design.

# Part IX — Permissions, security, privacy and governance requirements

# 27. Security, Privacy, Compliance and Governance

## 27.1 Security principles

- SSO and MFA through an approved identity provider.
- Least privilege and separation of duties.
- Role-based access combined with attribute/row-level scope.
- Property, region, entity, fund, project and partner scope enforced server-side.
- Data classification and purpose limitation.
- Encryption in transit and at rest.
- Centralized secret and key management.
- Audit of sensitive access, exports, role changes, approvals and AI tool calls.
- Secure SDLC, vulnerability management, dependency scanning and penetration testing.
- Backup, disaster recovery and incident response.

## 27.2 Data classification

Suggested levels:

1. Public market/reference information.
2. Internal business performance.
3. Confidential financial, contract, investor or commercial data.
4. Restricted personal, resident, guarantor, employee or legally sensitive information.

Minimize category 4. Most persona dashboards should rely on aggregates or pseudonymous operational keys rather than expose personal details.

## 27.3 Privacy and fairness

Do not use protected or sensitive characteristics to rank residents, applicants, employees or communities. Do not build automated applicant screening or eligibility decisions into this analytics platform. Restrict resident-level financial status to roles with a legitimate need. Retain personal data only for approved purposes and according to policy/law. Apply minimum cohort sizes where re-identification risk exists. Review AI prompts, logs and vendor retention before sensitive data use. External partner reports must use the contractually approved scope.

## 27.4 Metric governance

Each certified KPI needs a named business owner, data owner, approved definition/formula, source lineage and reconciliation rule, effective date/version, allowed aggregation/exclusions, freshness expectation and known limitations.

## 27.5 Report and model governance

External reports require authorized approval. Forecasts retain model version, feature set, data cut-off and manual overrides. AI commentary is draft until approved. Revisions/restatements are versioned, not silently overwritten. Data corrections and metric changes are traceable.

---
## 14.1 Permission model

Use role-based permissions combined with attribute/scope-based access control. Role determines the action and data categories; scope determines which properties, regions, entities, projects, partners or funds are visible. The effective permission is the intersection of role permission and approved resource scope, further constrained by data classification.

| Role family | Typical permitted information | Typical restrictions |
|---|---|---|
| Executive | Aggregated enterprise/region/property scorecards and approved reports | Restricted transaction, resident and investor-specific data unless separately granted |
| Operations / regional | Assigned properties/regions, operational KPIs and actions | Other regions/entities and confidential ownership data |
| Property manager | Assigned property, inventory, operations and leasing summaries | Other properties and detailed financial/PII where not required |
| Leasing | Assigned property/region funnel, leasing pace, term and rent analytics | Applicant/resident identifiers and protected decision attributes minimized |
| Analyst | Aggregated datasets and approved drill-down based on assigned work | Export restrictions, sensitive rows and role scope remain enforced |
| Finance | Approved entity/property P&L, account and transaction detail | Bank/account secrets, unrelated entities and external investor views |
| Asset/investment | Assigned asset/fund plans, assumptions and performance | Other investment strategies and unauthorized investor disclosure |
| University partnership | Relevant partner agreements, obligations, project and approved performance | Internal margins, other partners and confidential ownership data unless approved |
| Facilities/procurement | Work orders, vendors, contracts and spend within remit | Resident details, payment credentials and unrelated entities |
| Investor/owner | Only approved disclosures for entitled entity and period | Internal working commentary, other owners, unapproved forecasts |
| Legal/risk | Restricted agreements, incidents and controls | Access logged and limited to need-to-know |
| Platform admin | Platform configuration and technical diagnostics | Business content access should be minimized; privileged break-glass is audited |

The matrix is illustrative. Final grants require the actual organization, ownership structure, contracts, employment policy and source-system permissions to be mapped.

## 14.2 Data classification and minimization

Define at least: Public; Internal; Confidential Business; Restricted Financial/Investment; Restricted Personal/Resident; Legal Privileged/Highly Restricted; Security Credential/Secret. Classification controls visibility, export, AI eligibility, telemetry, retention and support access. The POC should use synthetic entities and records only. Production data ingestion should be limited to approved fields necessary for the decision and KPI, not wholesale replica of source systems.

## 14.3 Audit requirements

Audit events should capture actor or service identity, timestamp, tenant/organization scope, action, target type/key, outcome, reason/approval where applicable, correlation/request ID, and before/after values for sensitive configuration or workflow state changes. Avoid copying sensitive content into audit descriptions. Audit reads and exports should themselves be logged for restricted datasets. Audit storage must be tamper-resistant in the production design and subject to approved retention/legal hold policies.

## 14.4 Retention and deletion

No fixed retention period should be invented before legal/compliance validation. Create a record-class retention schedule for raw staging, curated warehouse, snapshots, exports, saved reports, action notes, AI prompts/responses, usage telemetry, audit and backups. Apply purpose limitation, documented retention owner, deletion/archival process, legal-hold handling and evidence. Synthetic POC data can use a short, explicit project schedule and be regenerated.

## 14.5 AI-specific security

AI tools inherit the caller’s scopes. Do not place raw unrestricted data in prompts. Minimize/rescope data, redact identifiers, apply prompt injection defenses to retrieved text, prevent tool-call escalation, do not allow model-generated SQL, keep external disclosure disabled by default, record model/provider/version and token counts, and require human confirmation for any action or publication. The system must provide a non-AI fallback.

# Part X — UX, responsive behavior and PWA requirements

## 15. Experience architecture

The PWA should use a consistent enterprise shell with persona-configurable workspaces. The shared shell provides identity/context, global navigation, property/region/term or reporting-period selection, freshness status, notifications/exception inbox, search/help and user preferences. The role workspace determines the initial information hierarchy, not a separate application codebase.

### 15.1 Workspace composition

Each persona home should include:

1. A small set of role-relevant headline KPIs with clear definition and as-of context.
2. Material movement versus an appropriate target/budget/prior period.
3. Exceptions ranked by financial, operational, safety or contractual materiality.
4. One or more relevant trends or peer comparisons.
5. Assigned actions and due items.
6. Direct paths to deeper analysis, reports and approved AI assistance.

Avoid filling every screen with identical KPI cards. Show only metrics the role can interpret and act upon. Provide a discoverable path to the wider product without overwhelming the daily workspace.

### 15.2 Responsive behavior

- **Desktop:** support dense analysis, multi-column comparisons, wide tables, bulk selection where authorized, keyboard workflows and report composition.
- **Tablet:** support touch-sized filters, side panels/drawers, comparison charts and field-ready review workflows.
- **Phone:** prioritize exceptions, core KPIs, property lookup, action updates and short trend summaries; avoid forcing wide data grids into tiny screens.
- The same requirement should have equivalent business capability across sizes, while interaction patterns may differ.

### 15.3 Data visualization standards

Every chart/table should show title, scope, period, comparison basis, units, legend, last update, definition/help and an accessible data alternative. Use consistent positive/negative/favorable semantics; do not use color alone to convey status. Display numerator/denominator and period when a ratio is material. Tooltips should clarify source and caveat. Drill-down should preserve filters and authorization. Tables need stable sorting, pagination, empty states, export parity and appropriate column density.

### 15.4 Navigation and context

Global context filters should be visible and explicit. Changing academic term should not silently change financial reporting period; the app may maintain separate contexts for academic and fiscal calendars. Deep links must validate authorization on open. Back navigation should preserve filters and selected context. A context breadcrumb should identify property, region, term, owner/entity or partner when relevant.

### 15.5 Accessibility and usability

Target WCAG 2.2 AA as the product goal, subject to independent verification. Support keyboard navigation, meaningful focus, screen-reader names, semantic headings, high contrast, text resizing, non-color status, accessible chart summaries, form error association and reduced motion. Validate with automated tooling plus manual keyboard and assistive-technology testing.

## 16. PWA capabilities and offline design

PWA installability, service worker updates, secure HTTPS, responsive manifest and app-shell caching are baseline. Offline support should be intentionally constrained because financial and operational data freshness and authorization matter.

**Offline-eligible by default:** static app assets, navigation shell, glossary/help content, synthetic demo content, and explicitly approved low-sensitivity snapshots with a visible capture time and expiry.

**Offline restricted by default:** transaction detail, resident/applicant data, investor/ownership data, legal documents, sensitive exports, role/permission changes and any data requiring immediate revocation. Do not persist these in browser storage unless a separate security review approves it.

Queued offline mutations should initially be limited to low-risk PWA-native action notes or acknowledgements, with actor/time captured, idempotency keys and clear pending/synced/conflict status. Do not queue source-system financial or lease modifications. On re-connection, revalidate authorization; discard or quarantine data no longer permitted; surface conflict instead of overwriting newer changes.

## 17. Non-functional requirements

| ID | Requirement | Target / acceptance direction |
|---|---|---|
| NFR-001 | Responsive usability | Primary workflows usable at phone, tablet and desktop breakpoints; no critical action requires hover. |
| NFR-002 | Availability | Define production SLO with business owners; provisional target 99.9% monthly for core read functions excluding planned maintenance and upstream source outages. |
| NFR-003 | API latency | Provisional p95 under 2 seconds for cached/simple summary calls and under 5 seconds for common analytical queries at agreed load; complex reports async. |
| NFR-004 | First render | Provisional useful dashboard content within 3 seconds on representative broadband and reasonable cellular conditions. |
| NFR-005 | Scalability | Scale by tenant/property/region and concurrent interactive query workload; test realistic portfolio and user volume after discovery. |
| NFR-006 | Security | MFA/SSO, least privilege, encryption in transit/at rest, secret management, dependency scanning and pen testing before production. |
| NFR-007 | Resilience | Isolate source failures; last-good data with explicit stale labels; retry/backoff; recoverable ETL; documented RTO/RPO. |
| NFR-008 | Observability | Structured logs, metrics, traces, correlation IDs, source freshness, API latency and quality alerts. |
| NFR-009 | Maintainability | Modular domain boundaries, documented API contracts, automated tests, CI/CD and supported dependency lifecycle. |
| NFR-010 | Accessibility | WCAG 2.2 AA target and tested keyboard/screen-reader interactions. |
| NFR-011 | Privacy | Data minimization, approved purpose, access logging, retention and no unnecessary PII in telemetry/AI. |
| NFR-012 | Export safety | Permission-preserving, watermark/classification where appropriate, formula-injection protections and export audit. |
| NFR-013 | Localization | Configurable currency, date, number, timezone and academic calendar; do not assume all assets use one locale. |
| NFR-014 | Browser support | Define supported evergreen browsers/devices after user environment discovery; graceful fallback for unsupported features. |
| NFR-015 | Upgrade safety | Service worker update strategy avoids mixed API/app versions and supports rollback. |
| NFR-016 | Cost control | Query budgets, cache strategy, AI token budgets, report scheduling quotas and cloud cost telemetry. |
| NFR-017 | Data correctness | Certified KPI calculation tests and reconciliation gates block publication when critical controls fail. |
| NFR-018 | Auditability | Security, data, report, action and configuration events traceable to user/service and correlation ID. |

Numeric targets above are proposed starting points, not validated SLAs. Establish final targets using workload testing, business criticality, source latency and support budget.

# Part XI — Quality engineering, acceptance and product telemetry

## 18. Test strategy

Testing must validate that the business meaning is correct, not merely that screens render. The testing strategy has several layers:

1. **Metric unit tests:** formulas, edge cases, time basis, denominator and rounding.
2. **Data transformation tests:** schema, idempotency, late arrivals, effective dates, reconciliation and quarantine.
3. **API contract tests:** request validation, response schema, error envelope, pagination and backward compatibility.
4. **Authorization tests:** role × scope × data classification matrix, including negative cases and identifier tampering.
5. **Integration tests:** staging-to-warehouse-to-service path with failed source and recovery scenarios.
6. **UI component tests:** filters, date/term selectors, charts, tables, responsive layout, accessibility states.
7. **End-to-end persona journeys:** complete daily/weekly/monthly workflows from login through action/report.
8. **Performance tests:** realistic row volumes, concurrent users, cache cold/warm, export/report generation.
9. **Resilience tests:** partial outage, stale data, timeout, retry, duplicate load, service worker update and offline reconnection.
10. **Security tests:** dependency/SAST/DAST scanning, penetration test, session handling, CSRF/XSS/injection, export and AI threat testing.
11. **User acceptance tests:** validated with representative actual role holders once authorized; synthetic demos do not substitute for business acceptance.

## 18.1 Acceptance criterion style

Write criteria in observable Given/When/Then form. Example:

```gherkin
Feature: Regional leasing pace comparison
  Scenario: Authorized regional manager views assigned properties
    Given the user has the Regional Manager role for Region North
      And the selected academic term is Fall 2027
      And leasing pace data is certified through the displayed snapshot date
    When the user opens the leasing pace dashboard
    Then only properties in Region North are included
      And pace is calculated using the certified executed-bed definition
      And current pace and comparison pace show their as-of dates
      And selecting a property preserves the term and comparison basis
      And a direct request for a property outside Region North is denied
```

## 18.2 Release gates

A requirement cannot be marked production-ready until: business owner confirmed; source mapping and data rights approved; KPI definition certified (where applicable); API and permission contract reviewed; positive and negative tests pass; stale/failure state demonstrated; audit/retention classification approved; UX/accessibility reviewed; operational owner and runbook assigned; product telemetry defined; documentation and release notes complete.

## 19. Product telemetry and adoption measurement

Telemetry should answer whether the platform helps employees accomplish work, not simply count page views. Events should be privacy-minimizing and should not contain resident identifiers, financial account data, free-text notes, prompts or sensitive payloads unless explicitly approved for a separately governed purpose.

### 19.1 Recommended event taxonomy

| Event | Example properties (non-sensitive) | Business question |
|---|---|---|
| `workspace_opened` | role key, workspace key, device class | Are intended roles using their workspace? |
| `metric_viewed` | metric key, period type, scope level | Which metrics are used in decisions? |
| `drilldown_started` | source metric, target domain | Can users investigate without exporting to Excel? |
| `filter_applied` | filter type, dimension key | Can users find relevant subsets? |
| `comparison_selected` | comparison type, period type | Are comparisons helping analysis? |
| `saved_view_used` | view type, owner/shared | Are repeatable reports replacing manual setup? |
| `report_generated` | report type, output type, role | Is reporting being produced in-platform? |
| `export_completed` | export type, row-count band | What exports remain necessary and safe? |
| `exception_acknowledged` | exception class, severity band | Are material issues noticed? |
| `action_created` | action category, linked domain | Does insight lead to accountable follow-up? |
| `action_resolved` | action category, age band | Are actions completed and how quickly? |
| `ai_query_submitted` | intent class, model tier, token band | Which AI tasks provide value? |
| `ai_answer_feedback` | helpfulness rating, error category | Is AI reliable and worth its cost? |
| `data_quality_failure` | source/domain/rule key | Which feeds threaten trust? |
| `freshness_sla_breached` | source/domain/age band | Are users seeing current information? |

### 19.2 Adoption and outcome metrics

Measure active use by role, repeat usage, task completion time, report preparation time, manual spreadsheet hours, percentage of recurring reports generated from governed views, percentage of core metrics certified, drill-down completion, action follow-up rate, exception age, forecast accuracy, source freshness, failed data quality checks, AI cost per useful answer and user trust score. Business measures such as occupancy, renewal, rent, expenses and NOI must be treated as outcomes influenced by many factors; do not attribute improvement solely to the PWA without a comparison design.

### 19.3 Baseline and evaluation design

Before rollout, document the current process for representative tasks: time spent, data sources used, reconciliation effort, decision delay, error/rework rate, output audience and current business KPI. After release, compare the same tasks and cohorts. Use a phased rollout or matched-property/region comparison when possible, while accounting for market and seasonality. Capture qualitative user feedback as well as quantitative event data.

# Part XII — Value realization and long-term delivery roadmap

# 28. Value Realization: How the Product Makes the Business More Successful

## 28.1 Value categories

| Value category | Mechanism | Candidate measure |
|---|---|---|
| Analyst productivity | Less manual assembly, formatting and reconciliation | Hours per recurring report; manual steps |
| Faster intervention | Earlier detection of leasing, cost, service or forecast risk | Time from signal to detection/acknowledgement/action |
| Revenue protection | Better conversion, retention, rent realization, availability and collection visibility | Lease conversion, renewal, vacancy days, effective rent, collection rate |
| Expense control | Earlier visibility of overspend, vendor variance and recurring costs | Controllable OpEx variance; cost per occupied bed; verified savings |
| Operational readiness | Better turn and maintenance coordination | Make-ready duration; move-in readiness; SLA; avoidable vacancy days |
| Forecast quality | Driver assumptions, back-testing and versioning | Forecast WAPE/MAE/bias by horizon and metric |
| Capital productivity | Better capex priority and post-investment review | Cost-to-complete variance; capex return proxy; project delivery variance |
| Partner confidence | Timely, contract-aligned reporting | Report timeliness, correction rate, open commitments and partner satisfaction |
| Management effectiveness | Shared measures and action tracking | Action closure, recurrence, meeting preparation time, decision cycle time |
| Data trust | Freshness, lineage, reconciliation and certified KPIs | Reconciliation breaks, stale-data incidents, certified metric coverage |

## 28.2 Illustrative benefit formulas

These formulas support business-case development. They are not estimates of Campus Apartments' actual savings or financial performance.

**Analyst time returned**  
`Annual hours returned = reports per period × hours saved per report × periods per year`  
`Productivity value = annual hours returned × loaded hourly labor cost`

**Revenue from reduced avoidable vacancy**  
`Potential revenue protected = avoided vacancy bed-days × approved daily net rent per bed`  
Adjust for collection probability, concessions, seasonality, lease timing and whether the bed could actually have been leased.

**Renewal improvement**  
`Incremental retained leases = eligible expiring leases × renewal-rate improvement`  
Compare retained economics with replacement acquisition, downtime, marketing, concessions and turn costs.

**Expense savings**  
`Verified savings = baseline normalized spend − actual normalized spend`  
Adjust for volume, occupancy, inflation, weather, service scope and one-time events. A favorable variance is not automatically a sustainable saving.

**Reduced close/report effort**  
`Hours returned = baseline recurring hours − post-implementation recurring hours`  
Measure the same process, scope and control requirements before and after.

**Forecast improvement**  
`Forecast improvement = baseline forecast error − post-implementation forecast error`  
Use consistent horizon, cohort and metric definitions.

## 28.3 Benefit realization discipline

Every major initiative needs a business owner, documented problem, baseline period/method, target outcome, capability/adoption measure, post-launch measurement window, controls for confounding changes and a decision to scale/revise/retire. Do not attribute all performance improvement to software: market conditions, staffing, policy, pricing, renovations and external shocks also affect results.

## 28.4 Suggested north-star outcomes

- Percentage of material decisions supported by current certified data.
- Reduction in time to identify and act on a material exception.
- Reduction in recurring spreadsheet/report preparation hours.
- Improvement in forecast accuracy for selected metrics.
- Reduction in avoidable vacancy days for eligible beds.
- Improvement in service and make-ready SLA performance.
- Reduction in recurring unfavorable controllable expense variance.
- Increase in timely partner reporting and obligation completion.
- Increased use of shared certified metrics across functions.

---

# 29. Phased Full-Product Roadmap

This is a long-term capability sequence, not a delivery estimate. Actual sequencing depends on source systems, integration permissions, data maturity, capacity and business value.

## Phase 0 — Validate operating model and data reality

**Purpose:** Replace assumptions with a verified baseline when authorized access is available.

- Interview representatives from all personas.
- Inventory spreadsheets, reports, dashboards, meetings and recurring decisions.
- Map source systems, data owners, refresh cycles and integration permissions.
- Establish KPI definitions and reconciliation differences.
- Confirm ownership, fund, P3 and partner structures.
- Select measurable baseline processes and pain points.
- Confirm privacy, legal, security and procurement requirements.

**Exit criteria:** agreed role map, source inventory, KPI glossary, access plan, prioritized business case and governance owners.

## Phase 1 — Shared analytics foundation

**Purpose:** Establish trust and remove avoidable reporting friction.

- Identity, roles, scopes and audit.
- Portfolio/property/bed/lease/entity master model.
- Core warehouse, ingestion and data-quality controls.
- Certified KPI/semantic layer.
- Enterprise navigation and responsive PWA shell.
- Leasing, occupancy and initial financial views.
- Saved views, exports and recurring report packs.

**Business outcomes:** trusted measures for selected domains; shorter recurring report cycles; shared portfolio/property context.

## Phase 2 — Property and regional execution

**Purpose:** Turn analysis into routine management actions.

- Property and regional workspaces.
- Leasing funnel, renewal and availability analytics.
- Exception management and action follow-up.
- Mobile workflows for property/facilities tasks.
- Make-ready, maintenance and turn visibility.
- Operating scorecards and weekly review packs.

**Business outcomes:** earlier intervention, less coordination effort, improved readiness and clearer accountability.

## Phase 3 — Finance, forecast and expense intelligence

**Purpose:** Connect operating drivers to financial outcomes.

- Financial close and variance workflow.
- Budget and forecast version management.
- Revenue, receivables and collection analytics.
- Expense, vendor and purchase commitment analytics.
- NOI driver bridge.
- Driver-based forecasts and scenario workbench.

**Business outcomes:** stronger forecast discipline, earlier expense signals and more actionable financial reviews.

## Phase 4 — Asset, investment, development and partner intelligence

**Purpose:** Extend the platform to full lifecycle and stakeholder economics.

- Asset business plans and underwriting comparisons.
- Capex evaluation and post-investment review.
- Development pipeline and project cost/schedule views.
- P3/partner obligations and reporting workflows.
- Ownership/entity reporting templates.
- Market supply, enrollment and competitor context.

**Business outcomes:** stronger asset-plan execution, improved capital visibility and consistent partner reporting.

## Phase 5 — Advanced analytics and decision intelligence

**Purpose:** Move from descriptive reporting toward proactive management.

- Forecast back-testing and model governance.
- Anomaly detection and early-warning indicators.
- Rent/concession scenario analysis.
- Renewal and demand cohort models.
- Expense, utility and maintenance opportunity detection.
- Action effectiveness and playbook learning.

**Business outcomes:** forward-looking management and better evidence for decisions.

## Phase 6 — Governed AI and workflow augmentation

**Purpose:** Make the platform easier to use and reduce analytical friction.

- Natural-language analysis over certified metrics.
- Role-specific briefings and report commentary drafts.
- Policy/contract retrieval with citations.
- Exception triage and action preparation.
- AI-assisted issue classification and data quality investigation.
- Usage/cost governance and model evaluation.

**Business outcomes:** faster discovery, less narrative work and greater access to trusted insight.

## Phase 7 — Enterprise optimization and ecosystem expansion

**Purpose:** Mature the platform into a differentiating enterprise capability.

- Broader external market and university data integrations.
- Partner/owner workspaces where authorized.
- Expanded portfolio optimization and capital allocation analysis.
- Advanced workflow orchestration with approvals.
- More integrated planning across leasing, staffing, maintenance, procurement and capital.
- Potential extension to other student-housing operators if commercially pursued.

**Business outcomes:** greater decision consistency, scalable operations and potential product differentiation beyond the original company.

---

## 20. Product benefit hypotheses by persona

These are hypotheses to test, not promised savings or guaranteed financial returns.

| Persona | Daily benefit hypothesis | Weekly benefit hypothesis | Monthly/quarterly benefit hypothesis | Measures to validate |
|---|---|---|---|---|
| Executive | Material risk is surfaced earlier | Leadership attention is directed to largest drivers | Forecast and capital decisions use consistent facts | Time to identify risk, decision cycle time, forecast confidence |
| COO | Service and operating exceptions are visible | Property practices can be compared | Operational standards and resource allocation improve | SLA, aged backlog, turn readiness, controllable expense |
| CFO/FP&A | Close/data exceptions are visible | Budget/forecast movement is understood | Less manual reconciliation, better reforecast | Close cycle, reconciliation effort, forecast error |
| Asset management | Asset-plan milestone and driver visibility | NOI/action progress reviewed | Business plan and capital outcomes evaluated | NOI vs plan, action completion, capex outcome |
| Regional manager | Properties needing intervention are ranked | Peer comparison and coaching become evidence-based | Regional results explained and actions tracked | Exception age, leasing/renewal pace, property variance |
| Property manager | Priorities are clear at property level | Turns, leasing and service blockers coordinated | Property performance reviewed with traceable drivers | Make-ready days, open work orders, lease pace, service level |
| Leasing manager | Funnel bottlenecks are visible | Follow-up, stage aging and tactics managed | Pricing/renewal plan informed by cohort results | Conversion, stage aging, cancellation, effective rent |
| Analyst | Less repetitive data assembly | Reusable views and definitions | More time on causal analysis and forecast | Hours/report, rework rate, certified metric use |
| Marketing | Channel anomalies visible | Spend and lead quality compared | Campaign budget reallocated on downstream quality | Cost/qualified lead, cost/lease, attribution coverage |
| University/P3 | Deadline/commitment awareness | Partner issues and project status tracked | Partner reporting and obligation review repeatable | On-time obligations, issue age, report cycle time |
| Facilities | Urgent and safety-related work prioritized | Backlog/turn blockers coordinated | Lifecycle and preventive plans informed | Response/resolution, preventive completion, turn time |
| Procurement | Urgent vendor/approval blockers visible | Commitments and SLA reviewed | Sourcing and contract decisions evidence-based | Spend variance, vendor performance, renewal lead time |
| Development | Milestone/cost exceptions visible | Change and critical-path issues coordinated | Cost-to-complete and stabilization risk reviewed | Schedule variance, cost variance, forecast-at-completion |
| Investor reporting | Data readiness/issues visible | Inputs reconciled | Packages prepared/reviewed consistently | Package cycle time, correction count, on-time delivery |
| CIO/data | Feed/access incidents visible | Quality and integration issues prioritized | Reliability, adoption and data governance reviewed | Freshness SLA, quality, incidents, availability |
| Legal/risk | Critical deadlines and incidents visible | Remediation owners tracked | Obligation evidence and controls reviewed | Overdue obligations, control exceptions, evidence completeness |

## 21. Long-term release horizons

A release horizon is a planning guide. The actual sequence depends on source-system access, data quality, user validation, budget, compliance and operational readiness.

### Horizon 0 — Product definition and authorized discovery

Confirm actual personas, key decisions, Excel/report inventory, source systems, data owners, definitions, security boundaries, priority property/region cohort and success baselines. Deliver a validated product backlog, data contract register and release plan.

### Horizon 1 — Trusted enterprise foundation

Identity, role/scope model, property/entity hierarchy, warehouse ingestion, data quality, metric registry, freshness, audit, core navigation and basic reporting. Establish a reliable common context before broad dashboards.

### Horizon 2 — Commercial and property performance

Leasing, inventory, occupancy, renewals, funnel, property and region workspaces, exception/action management, saved views and controlled exports. Deliver operational value to analysts, leasing teams, property managers and regional leaders.

### Horizon 3 — Finance and asset intelligence

P&L, actual/budget/forecast, NOI, expense drivers, commitments, receivables, forecast versions, variance bridges and monthly management packs. Reconcile with Finance before certification.

### Horizon 4 — Operating efficiency and market intelligence

Maintenance/turn readiness, vendor performance, procurement, marketing attribution, local market/campus context and property benchmarking. Link operational issues to vacancy and financial consequences.

### Horizon 5 — Capital, development and partnership

Asset plans, development project monitoring, capex lifecycle, university/P3 obligations and controlled partner reporting. Implement sensitive scopes and external access only after security/legal validation.

### Horizon 6 — Forecasting and optimization

Leasing and occupancy forecasts, renewal propensity at aggregate/cohort level, financial forecasts, scenario planning, pricing/concession analysis and optimization recommendations. Preserve explainability, human review and model monitoring.

### Horizon 7 — AI-assisted operating intelligence

Grounded AI explanations, report commentary, exception summaries, natural language exploration, approved knowledge retrieval and optional scheduled briefings. Use only after metric/data trust, permissions, telemetry and cost controls are operational.

### Horizon 8 — Ecosystem and productization

Multi-operator tenancy if commercialized, configurable domain models, connector framework, partner portals, external benchmark cohorts and reusable implementation methodology. This requires a separate product/market fit and licensing review.

## 22. Governance and change control

# 30. Product Governance and Operating Model

## 30.1 Product ownership

The mature platform needs a product owner/product management function for vision and roadmap, persona research and prioritization, requirement traceability, release planning and adoption, value measurement, stakeholder governance and change management.

## 30.2 Business data ownership

Each domain should appoint a business owner and data steward: leasing/occupancy; property operations/maintenance; finance/accounting; asset/investment; development/capital projects; university partnerships; marketing/demand; and vendor/procurement.

The technical data team implements pipelines and semantic models; business owners define and approve what the measures mean.

## 30.3 Change management and adoption

Identify persona champions; co-design screens with real users once authorized; retain familiar report outputs during transition; reconcile old and new reports side by side; train by business task rather than generic software tour; measure active usage, saved views, subscriptions and action completion; and retire spreadsheets only after owners approve replacements and controls.

## 30.4 Product operations

Release calendar and change notes; service monitoring and support ownership; data issue intake/severity model; metric certification/change approval; role/access reviews; AI cost/quality monitoring; disaster recovery and business-continuity tests.

---
## 22.1 Requirement lifecycle

Use the states: Proposed → Business-reviewed → Data-reviewed → Security-reviewed → Designed → Ready for implementation → In development → Tested → Accepted → Released → Measured. Requirements may also be Deferred, Rejected or Superseded with a reason and linked successor. No Must requirement should bypass data/security review where it processes sensitive or financial information.

## 22.2 Change control

A change to a requirement must record ID, current version, proposed change, reason, requester, affected personas, linked KPIs/data/API, security/retention effect, cost/schedule effect, decision and effective date. A KPI formula change requires metric-version handling, impact analysis and a policy for historical restatement. Do not silently update the meaning of a metric in a saved report.

## 22.3 Proposed product governance roles

| Governance role | Responsibility |
|---|---|
| Executive sponsor | Funding, strategic alignment, escalation and outcome ownership |
| Product owner | Product vision, roadmap, priorities, cross-domain coherence |
| Persona/business representatives | Validate workflow, acceptance and operating fit |
| Business metric owner | Approve meaning, target, caveat and interpretation of KPI |
| Data steward | Approve field meaning, quality rules, lineage and permissible use |
| Data/platform engineering | Pipeline, data model, reliability and technical controls |
| Security/privacy | Identity, access, classification, threat assessment and privacy review |
| Finance controller / FP&A | Financial definitions, mapping, budget versions and reconciliation |
| Legal/compliance | Contract, retention, disclosure and obligation control |
| Support/operations owner | Monitoring, runbooks, incidents, training and service health |

One employee may hold multiple functions, but critical duties should preserve separation of approval and execution where required.

## 23. Validation questions for Campus Apartments discovery

The following should become a structured interview and evidence-gathering agenda after authorization. Do not seek access to confidential internal materials without permission.

### 23.1 Organization and persona validation

1. Which job functions use leasing, operating and financial reports regularly?
2. What are the actual role names, regions, property assignments and decision authorities?
3. Which employee populations require phone/tablet access versus desktop analysis?
4. Who owns property, finance, operations, marketing, investor and university-partner performance reviews?
5. Are there centralized analysts, regional analysts or property-level analysts?

### 23.2 Current reporting and Excel workflows

1. Which recurring daily, weekly, monthly, quarterly and annual reports exist?
2. What decisions does each report support, who prepares it, who consumes it and how long does it take?
3. Which workbook is a source, which is a calculation model and which is only a distribution artifact?
4. Which definitions/formulas cause repeated reconciliation or disagreement?
5. Which reports are copied, merged, manually edited or distributed through email/Teams/SharePoint?
6. Which reports should remain Excel, and which would benefit from interactive shared analytics?

### 23.3 Source systems and data ownership

1. Which PMS, CRM/leasing, ERP/GL, AP/AR, planning, maintenance, marketing, project and contract systems are authoritative?
2. What data is already in the SQL warehouse and at what grain/history/freshness?
3. What integration mechanisms and licenses are available?
4. Who owns each source field, data contract, mapping and quality threshold?
5. How are academic calendars, lease terms, bed-based leasing, unit-based leases and inventory changes represented?
6. What data can legally/contractually be processed in a company analytics platform?

### 23.4 Financial and operational definitions

1. What is the approved definition of physical, leased, prelease and economic occupancy?
2. How are offline beds, holds, model units, furnished/renovation inventory and unit transfers treated?
3. What is the approved leasing pace, gross/net lease, cancellation, conversion and renewal denominator?
4. What are the definitions and accounting policies behind rental revenue, concessions, bad debt, operating expense and NOI?
5. How are budgets, reforecasts, commitments, accruals and capex reported?
6. How are P3, ownership, management and investor entity relationships represented?

### 23.5 Governance, adoption and value

1. What SSO, MFA, role and property-scope model exists?
2. What are retention, export, audit, disclosure, partner and investor controls?
3. Which outcomes matter most: time saved, report quality, faster intervention, forecast quality, leasing/renewal performance, NOI or partner confidence?
4. What baseline measurements can be captured before rollout?
5. Which region/properties and roles make a viable pilot cohort?
6. Who would own training, support, release communications and continuous improvement?

## 24. Risks and mitigations

# 31. Risks, Dependencies and Product Guardrails

| Risk | Why it matters | Mitigation |
|---|---|---|
| Wrong assumptions about actual processes | Product may solve an imagined rather than material problem | Label assumptions; validate through discovery before production commitments |
| Poor data quality or inconsistent identifiers | Dashboards can amplify errors | Data profiling, reconciliation, data contracts and quality status |
| Metric disputes | Teams may have valid but different definitions | Named owners, definitions, versions and parallel reconciliation during transition |
| Duplicate systems of record | Write-back creates conflicts and control issues | Keep initial product read-oriented; define ownership before write integration |
| Overly broad first release | Delivery complexity and adoption risk | Layered roadmap, vertical slices and value-based prioritization |
| Incumbent platform overlap | Proposed features may already exist in current systems | Position as cross-system enterprise insight; benchmark actual capabilities |
| Unauthorized data exposure | Resident, investor, partner and employee data are sensitive | Least privilege, row-level security, minimization, audit and approval |
| Incorrect forecasts | Decisions may be damaged by overconfident outputs | Back-testing, uncertainty, overrides and model governance |
| AI hallucination or leakage | Incorrect narratives or disclosure | Bounded tools, citations, permission checks and human review |
| Alert fatigue | Noise reduces trust | Materiality, deduplication, expiry and alert-quality measurement |
| Low adoption | Duplicate tooling adds work | Embed in recurring role routines and remove duplicate effort |
| External benchmark mismatch | Markets and property types may not be comparable | Cohorts, source date, licensed data and caveats |
| Ownership/P3 complexity | Property, owner, fund and university rights differ | Effective-dated relationship model and contract validation |
| Unmeasured value claims | Software may be credited for unrelated changes | Baselines, control factors, benefit owners and post-launch measurement |

---
## 24.1 Additional product risks

| Risk | Why it matters | Mitigation |
|---|---|---|
| Unverified persona assumptions | Product may fit an imagined organization rather than real employees | Validate roles and workflows; allow configurable role composition |
| Misleading KPI labels | Decision makers may act on metrics that look familiar but differ | Metric registry, definitions in UI, Finance/Operations certification |
| Source integration false confidence | Synthetic or delayed data may appear real/current | Clear environment/source labels, freshness, test data banner and quality state |
| Excel migration resistance | Employee workflows and nuanced models may be lost | Inventory workbook purposes; migrate progressively; preserve approved exports/sandbox |
| Scope expansion before trust | Advanced AI/forecasting fails when source data is poor | Build data contracts, certified measures and adoption foundations first |
| External disclosure | Investor or partner views may reveal internal confidential data | Separate audiences, approved packages, recipient list and explicit approval |
| Forecast misuse | Point forecasts may be treated as certainty | Scenarios, intervals, assumptions, version and human review |
| Metric drift | Different departments may return to their own spreadsheet definitions | Stewardship, certification, change control and parity tests |
| Underestimated support | Platform requires data operations and business ownership | Assign runbooks, business stewards, support model and funded operations |
| AI cost creep | Excessive tokens and repeated summaries increase costs | Tool-first deterministic analytics, caching, budgets and telemetry |

# Part XIII — Standard requirement card, traceability model and appendices

## 25. Standard requirement card template

Use the following template for every new or materially changed requirement. This is the minimum hand-off between business analysis, product, data, architecture and quality engineering.

```markdown
## [REQ-ID] — [Requirement title]

- Status: Proposed / Validated / Designed / Ready / In development / Accepted / Released
- Priority: Must / Should / Bonus
- Horizon / release:
- Domain / module:
- Persona(s):
- Decision(s) supported:
- Confidence: Industry practice / Strong assumption / Product opportunity / Requires validation
- Dependencies / related requirements:

### Problem statement
[Current difficulty or opportunity; do not claim a company-specific problem without evidence.]

### Desired outcome and value hypothesis
[Employee outcome, operating result and proposed measure.]

### Business behavior
[What the system does, inputs, business rules, boundaries and alternate paths.]

### User workflow / cadence
[Daily / weekly / monthly / quarterly scenario and trigger.]

### UI acceptance criteria
[Given/When/Then for desktop, tablet and phone; filters, states, drill-down, export, accessibility.]

### Source data and lineage
[Source type/system, dataset, fields, grain, source timestamp, batch, owner/steward, mapping.]

### KPI / calculation contract
[Metric keys, formula, numerator/denominator, aggregation, zero/missing, time basis, version, test vectors.]

### API / service contract
[Route/operation, request/response schema, query limits, error contract, caching, performance target.]

### Authorization
[Role/action permission, attribute scopes, data classification, export/AI restrictions, negative cases.]

### Freshness and degraded behavior
[Refresh SLA, stale thresholds, source outage behavior, partial results, last-good data.]

### Audit / retention / privacy
[Events, actor, reason, record class, retention owner, legal hold, data minimization.]

### Test plan
[Unit, data, API, access, integration, UI, E2E, performance, resilience and UAT cases.]

### Product telemetry
[Event names, privacy-safe properties, adoption and outcome measures.]

### Operational readiness
[Runbook, support owner, alert, recovery, release notes and training.]

### Validation questions
[Specific points to confirm with the actual business/data owner.]
```

## 26. Traceability chain

Every capability should be traceable in both directions:

**Persona → responsibility → decision → problem/opportunity → requirement → workflow/UI → source data → metric → API/service → permission → test → telemetry → business outcome.**

The team should maintain a machine-readable register (CSV/Excel/ADO/Jira or equivalent) with the same IDs and links. Suggested fields: ID, title, domain, status, priority, horizon, personas, decision, confidence, acceptance criteria link, source data, owner, KPI keys, API operation, permission policy, freshness SLA, audit class, test case IDs, telemetry event keys, dependency IDs, release, change history.

## 27. Definition of ready and definition of done

### Definition of ready

A requirement is Ready when: problem and persona are understood; intended outcome is measurable; Must/Should/Bonus priority is agreed; assumptions and validation questions are recorded; acceptance criteria are testable; source and owner are identified or explicitly blocked; KPI rules are defined or marked non-metric; permission and data classification are understood; API/service behavior is specified; stale/failure behavior is specified; dependencies and test data exist.

### Definition of done

A requirement is Done when: code and tests are merged; acceptance criteria pass; calculation and reconciliation tests pass; authorization negative tests pass; responsive/accessibility checks pass; stale/outage behavior is demonstrated; audit/retention is implemented; telemetry is validated; documentation/runbook is available; security review is complete for its risk tier; business owner accepts; feature is observable in production and rollback is defined.

## 28. Suggested artefacts maintained alongside this specification

1. Product roadmap and release plan.
2. Persona catalogue and decision inventory.
3. Business process/workflow catalogue.
4. Excel/report inventory and migration decisions.
5. Business glossary and metric registry.
6. Data source inventory and data contract register.
7. Warehouse logical/physical model and lineage diagrams.
8. API OpenAPI specification and service ownership map.
9. Role/action/scope access-control matrix.
10. Threat model, privacy assessment and data retention schedule.
11. UX information architecture, wireframes and design system.
12. Test case catalogue and UAT scripts.
13. Telemetry dictionary and value-realization scorecard.
14. AI use-case register, model evaluation and cost dashboard.
15. Support runbooks, incident process and release communications.

## 29. Related project documents

- *Campus Apartments Enterprise PWA — Research & Proposal*: company/public-market context and product thesis.
- *Campus Apartments Enterprise PWA — Functional Requirements & POC Specification*: initial demonstrator definition and implementation-oriented starting scope.
- *Campus Apartments Enterprise PWA — Full Product Vision & Enterprise Requirements*: long-term domain vision, 16-persona operating model, broad capabilities and roadmap.
- This document: traceable enterprise requirement baseline derived from those artefacts.

The documents are complementary. If there is a conflict, the latest approved requirement register and validated business definitions should govern implementation; the product vision remains strategic context.

## 30. Public sources and research provenance

The following public sources informed the company and industry context of the preceding research and vision documents. They do not validate the proposed internal workflows, role assignments, data systems or requirements in this specification.

# 34. Public Sources and Research Notes

These sources inform public-company context, current market conditions and the competitive technology boundary. They do not substitute for internal discovery or vendor diligence. Reviewed December 6, 2026; publication/update dates are shown where available.

**[C1] Campus Apartments — About / Company Overview and Leadership**  
https://www.campusapartments.com/about  
Company-published history, vertically integrated model, portfolio mix, scale indicators and leadership functions. Figures are self-reported and may change.

**[C2] Campus Apartments — University Partners**  
https://www.campusapartments.com/university-partners  
Company-published P3 and managed-bed indicators, project examples and university-partner value proposition. The page shows separate resident and investor login paths; this is not proof of underlying system architecture.

**[C3] Yardi Matrix — Student Housing Market Report, October 2026**  
https://www.yardimatrix.com/blog/student-housing-market-report/  
The page reviewed is dated September 22, 2026 and reports Yardi 200 2026 market data, including preliminary/revised occupancy methodology, new supply, advertised rent and same-store leasing-season rent growth. This research universe is not Campus Apartments' portfolio.

**[C4] Yardi — Voyager Student Housing**  
https://www.yardi.com/product/voyager-student-housing/  
Vendor-described student-housing capabilities including property operations, leasing, maintenance, accounting, unit/room/bed workflows, move-ins/outs, reporting and mobile access.

**[C5] Yardi — Student Housing Market / Product Suite**  
https://www.yardi.com/market/student-housing/  
Vendor overview of marketing, leasing, resident services, operations, accounting, maintenance, CRM and related products. Used to establish that the proposed PWA must differentiate from—not assume absence of—incumbent analytics/workflows.

## Research limitations

- Campus Apartments' exact internal systems, warehouse design, spreadsheet inventory, processes, KPIs and role responsibilities are not publicly verified.
- Market statistics are third-party snapshots, not forecasts or company benchmarks.
- Vendor pages are vendor descriptions, not independent evaluations of implementations or outcomes.
- No confidential or non-public company data has been used.
- No conclusion is made that Campus Apartments has a specific unmet need until its employees validate it.

---
## 31. Final product recommendation

Treat this specification as a living, assumption-based enterprise baseline. The next work should not be to code all 191 requirements in parallel. First, validate the most material role decisions, source ownership, data grain, KPI definitions, access boundaries and Excel/report workflows with authorized stakeholders. Then sequence the platform around trusted data and common measures, deliver role-specific vertical slices, measure the impact and expand into finance, operations, capital, partnership and optimization capabilities.

The long-term proposition is a shared operating intelligence platform: each employee gets the information and workflow needed to improve their part of the business, while the organization gains a common view of performance and the ability to connect local actions to portfolio-level financial and operational outcomes.

---

**End of document — CA-EIP-MFR-001, Version 1.0**
