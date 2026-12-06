# Campus Apartments Enterprise PWA
## Full Product Vision, Persona Operating Model & Enterprise Functional Requirements

**Document type:** Long-term product definition and enterprise requirements analysis  
**Version:** 2.0 — Full Product Vision  
**Prepared:** December 6, 2026  
**Status:** Industry-assumption product blueprint; not an authorized Campus Apartments requirements document  
**Relationship to earlier documents:** Extends the *Enterprise PWA Research & Proposal* and the *Functional Requirements & Proof-of-Concept Specification*. It broadens the product from a demonstrator into a multi-year enterprise operating-intelligence platform.  
**Technology direction:** SQL data platform / warehouse, C# and .NET REST APIs, React + TypeScript responsive PWA, with AI-assisted analytics under governed cost and security controls.

---

# 1. Executive Summary

## 1.1 The product opportunity

The proposed product is a role-based **Student Housing Enterprise Operating Intelligence Platform**: a common financial, leasing, asset and operational analytics environment that gives each employee a workspace aligned to the decisions they are accountable for.

It is not simply a collection of dashboards, a spreadsheet replacement, or a new property-management system. It is a connected decision-support and performance-management layer that:

1. Consolidates governed information from property-management, leasing, accounting, maintenance, procurement, marketing, development and other approved systems.
2. Defines common measures once and reuses them consistently across the organization.
3. Gives each persona a focused view of the information and work queues relevant to their responsibilities.
4. Connects an operating outcome to its likely drivers, financial consequences, owner and follow-up action.
5. Supports decisions from daily property execution through monthly financial review, annual planning, investment evaluation and university-partner reporting.
6. Uses forecasting, rules, statistics and AI to help staff understand what is happening, what may happen next and where to investigate.

The product thesis is that better decisions at the property level compound across the portfolio. Faster identification of a leasing shortfall, better renewal retention, earlier expense intervention, more effective unit turns, accurate forecasts and more disciplined capital allocation can improve revenue, operating margin, service quality, asset value and partner confidence.

The platform should support the current business before attempting to transform it. Existing spreadsheets, reports and processes are valuable evidence of work being done. They should be inventoried, understood, reconciled and progressively replaced only where a governed application workflow is demonstrably better.

## 1.2 Why a full product vision is justified

Campus Apartments publicly describes itself as a vertically integrated student-housing company operating across acquisitions, development, management and on-/off-campus housing. Its website reports more than $2.0 billion in assets under management, activity across 50+ colleges and universities, 500+ employees and 15+ states. Its university-partner page reports $650 million+ of P3 development, 6,000+ P3 beds delivered and 20,000+ student beds managed. These are company-published public figures and should be treated as directional snapshots, not independently reconciled operating data. [C1][C2]

The company's public leadership roster also identifies executive responsibilities for operations, finance, information technology, investments, development, people and legal. This does not prove the exact internal organization chart or workflows, but it is a strong signal that a comprehensive product vision should extend beyond leasing analysis. [C1]

The wider market reinforces the value of granular property- and campus-level intelligence. Yardi Matrix's October 2026 student-housing report describes a market with uneven performance: more than 31,000 dedicated off-campus beds delivered during 2026, 20% above 2025; estimated occupancy of 92.1% under its revised methodology; 1.6% year-over-year advertised rent growth; and 0.5% average same-store leasing-season rent growth. It reports materially different outcomes between markets and between properties, and notes that new supply weighed on occupancy in some university markets. Those data are for the Yardi 200 research universe and must not be applied directly to Campus Apartments. They illustrate why a company-wide average alone can conceal local risks and opportunities. [C3]

## 1.3 Product vision statement

> Give every employee—from the property team to the executive team—one trusted, timely and actionable view of the business, built from common data and adapted to the decisions they make.

## 1.4 Long-term product outcomes

- **Revenue performance:** improve lease conversion, renewal retention, rent realization, occupancy, availability management and collections.
- **Cost performance:** improve control of controllable expenses, utilities, service contracts, maintenance, turns, procurement and staffing productivity.
- **Forecast quality:** improve forward visibility of leasing, occupancy, cash flow, NOI, capex and risk.
- **Capital productivity:** strengthen acquisition underwriting, development monitoring, capex prioritization and asset-plan execution.
- **Operational consistency:** align property, regional and corporate teams around common definitions, thresholds, routines and follow-up actions.
- **Time returned to employees:** reduce manual spreadsheet assembly, repeated data reconciliation, report formatting and narrative preparation.
- **Partner confidence:** provide more timely, consistent and auditable information to university partners, ownership entities and authorized investors.
- **Organizational learning:** create a record of decisions, assumptions, interventions and outcomes so that effective practices can be repeated.

## 1.5 Non-negotiable product principles

1. **System of insight, not necessarily system of record.** Complement and integrate with approved operational systems; do not assume the PWA replaces the PMS, GL, CRM, maintenance platform, procurement tool or investor portal.
2. **One semantic definition per KPI.** Roles must not receive different calculations of occupancy, renewal rate, NOI or leasing pace because different spreadsheets were used.
3. **Traceability to source.** Every material metric should expose source, period, last refresh, calculation version and permitted drill-down.
4. **Persona-led, not persona-siloed.** Workspaces are tailored, but the underlying facts, definitions and actions are shared.
5. **Exception-first, not chart-first.** Help users notice material changes and decide what to do, rather than forcing them to hunt through charts.
6. **Human accountability.** Forecasts, alerts and AI explanations support decisions; they do not silently make material financial, legal, leasing or employment decisions.
7. **Configurable ownership and contract structures.** Property, ownership entity, manager, campus partner and contractual obligations are not interchangeable concepts.
8. **Progressive adoption.** Employees gain value without requiring every report, system or process to change at once.

---

# 2. Evidence, Assumptions and Validation Boundaries

## 2.1 What is publicly supportable

- Campus Apartments describes itself as vertically integrated and publicly identifies acquisitions, development and management as business activities. [C1]
- The public company overview describes garden-style, mid-rise, high-rise, mixed-use and urban scattered-site assets, and reports portfolio and employee scale. [C1]
- Its university-partnership page describes P3 activity and publishes development and managed-bed figures. It also shows project-level attributes such as location, on-campus status, units/beds, completion, financing and development cost. [C2]
- The public leadership list identifies executive functions covering operations, finance, technology, investments, development, people and legal. [C1]
- The website exposes separate resident and investor login journeys. This demonstrates distinct external stakeholder journeys, but does not establish the underlying system architecture or data ownership. [C2]

## 2.2 What must remain an assumption

No internal access has been granted. This document does **not** claim to know:

- The exact current organization chart, reporting lines, job titles, spans of control or delegated authority.
- The property-management, CRM, ERP, accounting, maintenance, procurement, budgeting, HR, data warehouse or investor-reporting systems in use.
- Whether data are integrated, timely, reconciled or available at bed, unit, lease, property, fund or ownership-entity level.
- The Excel report inventory, report owners, refresh processes, definitions, approval routines or pain points.
- Actual property economics, budgets, leasing targets, occupancy, delinquency, expense ratios, NOI, cap rates, debt terms or investor returns.
- Company-specific data retention, access, privacy, security, regulatory or contractual obligations.

All persona definitions are **role hypotheses**. During authorized discovery, each role should be validated, renamed, merged or split to reflect the actual organization.

## 2.3 Evidence labels

| Label | Definition | Use |
|---|---|---|
| Public fact | Explicitly reported by Campus Apartments or a named public source | May be cited with date and context |
| Industry signal | Published market or software-industry observation | Explains why a capability may matter; not proof of company need |
| Design assumption | Reasonable operating hypothesis | Suitable for synthetic data and proposed workflows |
| Validation required | Depends on internal data, policy, system, contract or role details | Must not be represented as established fact |
| Product opportunity | Proposed capability or potential competitive advantage | Must be tested through user value and outcomes |

## 2.4 Market pressure as a product design input

The October 2026 Yardi Matrix report is a useful current industry signal. Its reported 2026 conditions—higher delivery volume, varied university-market occupancy, modest same-store rent growth and market-specific softness—support local-market segmentation, new-supply exposure, pricing and concession analysis, leasing pace, forward occupancy and scenario planning. The platform should explain *why* two otherwise similar properties have different trajectories. [C3]

Do not hard-code national averages as company targets. Support property-specific underwriting and budgets; university-specific seasonality; campus proximity, competing supply and product class as optional attributes; separate same-store and total-portfolio views; new deliveries and lease-up assets separately from stabilized assets; and local enrollment/housing-supply context where credible data are available.

## 2.5 Competitive technology boundary

Commercial student-housing systems already describe leasing, resident communications, maintenance, unit/room/bed management, accounting, move-in/move-out workflows, reporting and mobile access. Yardi's public student-housing materials describe a connected platform for property operations, leasing, maintenance, accounting and units/rooms/beds; its broader student-housing suite includes marketing, CRM, payment and resident services. [C4][C5]

Therefore, the proposed product should **not** claim that dashboards, mobile access, leasing reports or AI are inherently absent from incumbent platforms. The opportunity to validate is whether a cross-system decision layer can provide superior role-specific synthesis, common financial-operational analysis, enterprise comparison, forecasting, workflow accountability, partner reporting and management insight across the actual systems in use.

---

# 3. Product Scope: From Reporting Layer to Enterprise Operating Intelligence

## 3.1 Full product boundary

The product can mature through four levels:

1. **Visibility:** consolidate approved data and make performance visible.
2. **Diagnosis:** explain what changed, where it changed and which drivers appear responsible.
3. **Management:** assign, track and resolve actions against performance issues.
4. **Optimization:** forecast outcomes, compare scenarios, recommend areas to investigate and measure the results of interventions.

These are layers of capability across the same data and workflow foundation, not separate applications.

## 3.2 Business domains in the long-term vision

| Domain | Core question answered | Principal roles |
|---|---|---|
| Enterprise performance | Is the portfolio on plan, and what needs leadership attention? | Executive, COO, CFO |
| Leasing and demand | Are we acquiring and converting enough qualified demand at appropriate economics? | Leasing, marketing, analyst, regional, property |
| Occupancy and inventory | What is occupied, committed, available, at risk or not ready? | Property, regional, leasing |
| Renewals and retention | Which residents are likely to renew, and where are retention actions needed? | Property, leasing, regional |
| Revenue and receivables | Are contracted rents converting into realized cash and revenue? | Finance, property, asset |
| Property operations | Are service, work orders, turns, safety and readiness supporting occupancy and resident experience? | Property, facilities, COO |
| Expenses and procurement | Where is spend diverging, leaking or failing to deliver value? | Finance, property, procurement, asset |
| Budgeting and forecasting | What is the expected financial and operational outcome from here? | FP&A, asset, regional, executive |
| Asset and investment management | Are assets meeting business plans and investment expectations? | Asset, investment, CFO, executive |
| University partnerships and P3 | Are contractual obligations, partner outcomes and long-term economics being met? | University partnership, asset, legal, finance |
| Development and capital projects | Are capital projects on scope, budget, time and expected lease-up trajectory? | Development, asset, finance, COO |
| Investor / ownership reporting | Are authorized ownership stakeholders receiving accurate, timely reporting? | Finance, investor relations, asset |
| Market intelligence | How are market, university, supply and competitor changes affecting the business? | Investment, marketing, asset, regional |
| Data and governance | Can users trust the data, access and calculations? | CIO, data administrator, finance, all roles |

## 3.3 In-scope capabilities over the product life

Enterprise data integration and semantic metrics; role-based dashboards and mobile workflows; historical trends, peer comparisons, budgets, forecasts and scenarios; leasing, occupancy, renewal, revenue, cost and operational analysis; exception detection and actions; report creation and controlled distribution; market/campus/competition context; capital, development, ownership and partner reporting; AI-assisted explanation; administration, data quality, governance, audit, security and adoption.

## 3.4 Out of scope by default

Unless explicitly authorized and separately designed, the product should not execute leases or modify resident records; approve concessions, pricing, vendor payments, journal entries, budgets or capex; make tenant-screening, eligibility, credit, legal or employment decisions; replace GL/AP/AR/lease accounting/PMS workflows; provide legal, tax, investment or valuation opinions; publish confidential ownership data without approval; or store sensitive resident, guarantor, payment-card, bank-account or identity data simply because a source system contains it.

The product may later orchestrate approved actions through integrations, but every write action needs a defined system of record, delegated authority, approval flow, idempotency, audit trail, rollback/compensation strategy and owner.

---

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

# 21. Persona Interaction Model: The Shared Capability Intersection

## 21.1 The “Venn diagram” idea

The personas are not separate product silos. They are different lenses over one common business. The strongest product value comes from the overlap between their needs.

The proposed platform has one central intersection and several domain overlays:

- **Shared enterprise core:** identity, data, business definitions, filters, drill-down, reporting, exceptions, actions, history and audit.
- **Commercial / leasing overlay:** demand, funnel, conversion, pricing, renewals, occupancy and rent realization.
- **Property operations overlay:** inventory readiness, turns, work orders, service, safety, staffing and vendor activity.
- **Finance / asset overlay:** GL, budgets, actuals, forecasts, revenue, OpEx, NOI, capex and investment outcomes.
- **Institutional / capital overlay:** development, P3 agreements, ownership entities, project milestones, partner obligations and investor reporting.
- **Technology / governance overlay:** data quality, metric certification, authorization, lineage, privacy, observability and audit.

Each user sees the relevant combination through role and scope. The product does not duplicate metrics or create parallel data stores for each persona.

## 21.2 Cross-persona capability matrix

Legend: **● primary need** · **○ supporting need** · blank = not normally central, though access may still exist.

| Shared capability | Exec | COO | CFO | Asset | Regional | Property | Leasing | Analyst | Marketing | University | Facilities | Procurement | Development | Investor | CIO | Legal |
|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|
| Certified KPIs / semantic layer | ● | ● | ● | ● | ● | ● | ● | ● | ○ | ○ | ○ | ○ | ○ | ● | ● | ○ |
| Role-based dashboards | ● | ● | ● | ● | ● | ● | ● | ● | ● | ● | ● | ● | ● | ● | ● | ● |
| Drill-down / filters | ● | ● | ● | ● | ● | ● | ● | ● | ● | ○ | ● | ○ | ● | ● | ○ | ○ |
| Leasing and occupancy | ● | ● | ○ | ● | ● | ● | ● | ● | ● | ○ | ○ | ○ | ○ | ○ | ○ | ○ |
| Financial / NOI analysis | ● | ○ | ● | ● | ● | ○ | ○ | ● | ○ | ● | ○ | ○ | ● | ● | ○ | ○ |
| Maintenance / turn readiness | ○ | ● | ○ | ● | ● | ● | ○ | ○ |  | ○ | ● | ○ | ● | ○ | ○ | ○ |
| Budget / forecast / scenario | ● | ● | ● | ● | ● | ○ | ● | ● | ● | ○ | ● | ● | ● | ● | ○ | ○ |
| Exceptions and actions | ● | ● | ● | ● | ● | ● | ● | ● | ● | ● | ● | ● | ● | ○ | ● | ● |
| Partner / investor reporting | ● | ○ | ● | ● |  |  |  | ○ |  | ● |  |  | ● | ● | ○ | ○ |
| Development / capital projects | ● | ● | ● | ● | ○ | ○ |  | ○ |  | ● | ● | ● | ● | ○ | ○ | ○ |
| AI-assisted explanation | ● | ● | ● | ● | ● | ● | ● | ● | ● | ○ | ● | ○ | ● | ○ | ○ | ○ |
| Data governance / audit | ○ | ○ | ● | ○ | ○ | ○ | ○ | ● | ○ | ○ | ○ | ○ | ○ | ● | ● | ● |

## 21.3 The central shared feature set

These capabilities have unusually high reuse across personas and deserve early architectural investment:

1. **Business context selector:** portfolio, region, property, academic year/term, period, ownership entity and partner context.
2. **Certified metric catalog:** common definitions, owners, calculation versions, units, denominators and caveats.
3. **Analytical navigation:** drill from portfolio to region, property, unit/bed cohort, account, lease cohort or project, according to permission.
4. **Comparison engine:** current versus target, budget, forecast, prior year, prior academic cycle and peer group.
5. **Exception engine:** configurable thresholds, statistical signals, materiality, severity, ownership and expiry.
6. **Action workflow:** assignment, due dates, comments, evidence, dependencies, escalation and closure outcome.
7. **Saved views and report builder:** role-specific reuse without each employee rebuilding spreadsheets.
8. **Narrative and collaboration:** annotated metric views, approved commentary, discussion context and decision history.
9. **Audit and lineage:** who viewed, exported, changed assumptions, approved a report or completed an action.
10. **Secure multi-device experience:** one responsive application with appropriate mobile task flows.

## 21.4 The most valuable cross-domain synergies

| Connected insight | Roles that benefit | Why the connection matters |
|---|---|---|
| Lead conversion + available bed inventory + marketing spend | Marketing, leasing, regional, property, finance | Direct demand generation toward specific inventory and measure cost per executed lease |
| Leasing pace + projected occupancy + rent/concession + NOI | Leasing, regional, asset, finance, executive | Convert a leasing shortfall into financial exposure and an action plan |
| Renewal propensity + rent change + turn cost + vacancy risk | Leasing, property, regional, asset | Assess retention economics beyond renewal rate alone |
| Work-order backlog + move-in date + make-ready status + vacancy days | Facilities, property, regional, COO | Connect service operations to lost or protected rent |
| Purchase commitments + GL actuals + vendor contracts + property budget | Procurement, property, finance, asset | Reveal overruns before invoices are fully posted |
| Utility consumption + occupancy + weather + property characteristics | Facilities, property, finance, asset | Normalize consumption and identify outliers |
| Development delivery timing + local supply + preleasing + stabilization | Development, asset, investment, leasing, finance | Improve lease-up and capital planning |
| University obligations + property KPIs + capital work + service performance | University partnership, property, legal, asset | Make partnership reporting evidence-based and auditable |
| Property budget + forecast + actual + action status | Property, regional, CFO, COO, asset | Create one operating review language across management levels |

---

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

# 25. AI Product Vision and Responsible Adoption

## 25.1 AI should amplify the analytics platform, not replace it

The reliable architecture is deterministic business calculation plus AI-assisted interpretation. SQL and approved services calculate measures. Forecasting services produce statistical outputs. AI explains, summarizes, helps users navigate and drafts content using governed results.

The AI assistant must not be an authoritative financial calculator or unrestricted database operator.

## 25.2 High-value AI use cases by persona

| Persona | AI opportunity | Example |
|---|---|---|
| Executive | Portfolio briefing and risk synthesis | “Summarize the five most material changes since the last review.” |
| COO | Operational exception triage | “Which unresolved issues affect move-in readiness across my regions?” |
| CFO / FP&A | Draft variance commentary | “Explain the largest unfavorable controllable expense variances using approved data.” |
| Asset manager | Business-plan analysis | “Which assets have a deteriorating NOI trajectory, and what are the measured drivers?” |
| Regional manager | Weekly property briefing | “Summarize properties behind leasing pace, including overdue actions.” |
| Property manager | Task and metric explanation | “Why is available-bed count different from the leasing report?” |
| Leasing manager | Funnel diagnosis | “Where did conversion weaken this week compared with the same week last year?” |
| Analyst | Natural-language analytics and reporting | “Compare renewal rates by academic term and property cohort.” |
| Marketing | Campaign insight | “Which channels produced executed leases at the lowest cost in this region?” |
| University partnership | Partner report draft | “Prepare the monthly operating summary using this agreement's approved measures.” |
| Facilities | Work-order classification and summary | “Summarize recurring HVAC issues by property and open duration.” |
| Procurement | Spend anomaly narrative | “Which vendor categories have the largest increases against budget?” |
| Development | Project risk briefing | “Summarize projects with forecast cost or delivery slippage.” |
| Investor reporting | Draft approved commentary | “Prepare a first draft of the quarter's variance narrative for this entity.” |
| CIO / data admin | Data incident explanation | “Summarize failed pipelines and identify affected reports.” |
| Legal / risk | Obligation extraction support | “List contract clauses that appear to include reporting deadlines for legal review.” |

## 25.3 AI interaction modes

- **Ask the business:** natural-language questions answered through approved semantic analytics APIs.
- **Explain this metric:** context on a measure, definition and drivers.
- **Summarize this view:** narrative for the filters, period and data currently shown.
- **Prepare a report:** draft commentary/report outline; user approves distribution.
- **Find an exception:** retrieve and prioritize existing rule/statistical exceptions.
- **Policy/document assistant:** retrieve approved procedures and contract excerpts with source citations.
- **Workflow assistant:** prepare an action/task suggestion; user confirms before creation.

## 25.4 Cost and token discipline

- Do not call an LLM for chart rendering, filtering, sorting, KPI calculation or routine threshold alerts.
- Use deterministic APIs and SQL for standard questions.
- Cache summaries by data version, role scope and filter context.
- Send compact structured context, not raw tables or entire reports.
- Use smaller/lower-cost models for classification, extraction and short summaries when quality is sufficient.
- Reserve larger models for complex synthesis.
- Enforce input/output token limits, rate limits and per-user/per-tenant budgets.
- Retrieve only approved data and documentation relevant to the request.
- Avoid sending resident-level personal information unless strictly necessary, authorized and protected; aggregate or redact first.
- Log model/version, prompt template, tool calls, tokens, estimated cost and user feedback.
- Make provider pricing configurable, not hard-coded.

A simple usage-cost model is:

`Estimated AI cost = (input tokens / 1,000,000 × input price per million) + (output tokens / 1,000,000 × output price per million)`

Actual cost depends on the provider's current schedule, tool costs, caching and volume discounts. Budgets should be calibrated using measured pilot usage, not assumed vendor prices.

## 25.5 AI data access and answer quality

AI calls must inherit the same role and row-level permissions as the UI. The model must not see data the user cannot access. Provide only the approved result set required. Cite the metric, period, filter and data timestamp. State when data are stale, incomplete or incomparable.

The assistant must distinguish fact, calculation, forecast, inference and recommendation; state uncertainty; avoid unsupported causality; refuse unauthorized access; avoid hidden-data leakage through summaries; avoid autonomous writes to financial, lease, pricing, personnel or legal systems; and require human approval for external reports, material forecasts and high-impact recommendations.

## 25.6 AI maturity roadmap

1. **Phase A:** metric explanations, view summaries and curated FAQs.
2. **Phase B:** natural-language queries over certified metrics and bounded analytics APIs.
3. **Phase C:** persona briefs, exception triage and narrative drafting.
4. **Phase D:** document retrieval and contract/policy assistance with citations.
5. **Phase E:** guarded scenario assistance and action preparation.
6. **Phase F:** predictive recommendations after sufficient data, proven value and governance.

---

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

# 32. Requirements Traceability and Validation Plan

## 32.1 How to use this document

This is a long-term product blueprint, intentionally broader than a first release. Each requirement should become a traceable specification containing persona(s)/decision, problem/outcome, functional behavior and UI acceptance criteria, source data and owner, KPI definitions and calculation tests, API/service contract, permission rule, stale-data/failure behavior, audit/retention requirements, tests and product telemetry.

## 32.2 Discovery questions by domain

**Leasing / occupancy**
- Is the principal leasing unit a bed, unit, room, lease or a mixture?
- How are waitlists, roommate placements, joint leases, guarantors, cancellations and transfers treated?
- What is the official preleasing snapshot date and denominator?
- How are academic years, semesters, summer leases and non-student tenants handled?
- Which CRM/leasing stages are available and timestamped?

**Finance**
- Which financial system is authoritative?
- What are the chart-of-accounts structure and management P&L mappings?
- How are property, owner, fund, JV and management fees represented?
- What is the approved NOI definition for each reporting purpose?
- How are accruals, budgets, reforecasts, commitments and capital items treated?

**Operations**
- Which system tracks inventory state, work orders, turns and inspections?
- How are readiness and SLAs defined?
- Which tasks are managed in spreadsheets, email or third-party tools?
- What issues most frequently cause delayed move-ins or resident complaints?

**Asset / investment**
- Are business plans and underwriting assumptions stored structurally?
- How are asset plans reviewed and updated?
- Which valuation, capex and return models are approved for management use?
- Which entity/fund measures need restricted access?

**Development / P3**
- How are project budgets, commitments, change orders and cost-to-complete tracked?
- Which contractual obligations/reporting calendars vary by university?
- Who owns source agreements and amendments?

**Data / technology**
- Which warehouse is being introduced and what are its source/target schemas?
- What interfaces, API credentials and refresh schedules are approved?
- What identity provider, authorization model and cloud standards apply?
- Which data may leave company infrastructure for an AI provider, and under what controls?

## 32.3 Suggested requirement lifecycle

1. **Proposed:** inferred from industry or stakeholder input.
2. **Validated:** confirmed by role owners.
3. **Specified:** behavior, data, acceptance criteria and permissions documented.
4. **Designed:** UX, API, model and security decisions approved.
5. **Built:** implementation completed.
6. **Verified:** acceptance, reconciliation, security and performance tests passed.
7. **Adopted:** real users use it in a recurring workflow.
8. **Measured:** value and quality outcomes reviewed.
9. **Optimized / retired:** capability improved, replaced or removed based on evidence.

---

# 33. Recommended Product Definition Decision

The recommended definition is:

> **A Student Housing Enterprise Operating Intelligence Platform that unifies leasing, occupancy, finance, property operations, asset management, development and institutional partnership information into a governed, role-specific decision environment.**

The defensible proposition is not merely “dashboards” or “AI.” These are widely available. It is the combination of a student-housing-specific enterprise model; common financial and operating measures; role-based experiences designed around daily/weekly/monthly/annual decisions; cross-domain analysis linking frontline signals to NOI, capital and partner outcomes; exception/action management; student-housing seasonality, per-bed economics, academic calendars, P3 and ownership structures; and a progressive route from reporting automation to predictive, explainable and AI-assisted decision support.

For a company with a publicly described vertically integrated model, multiple property types and university-partner activity, this broader scope is more compelling than a leasing-only application—provided each capability is validated against actual workflows and systems before being presented as a confirmed company requirement.

Start with the highest-frequency, highest-friction workflows and expand only when the data foundation, user adoption and measurable benefits justify the next layer.

---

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

# Appendix A — Daily / Weekly / Monthly Value Summary by Persona

| Persona | Daily value | Weekly value | Monthly / quarterly value |
|---|---|---|---|
| Executive | See material enterprise changes and decisions | Review portfolio risks and accountable owners | Evaluate results, forecasts and strategy |
| COO | Triage serious operating exceptions | Compare sites and unblock execution | Standardize processes and allocate resources |
| CFO / FP&A | Monitor critical finance/data exceptions | Review spend, cash and forecast movements | Close, explain, reforecast and plan |
| Asset manager | Watch asset risks | Follow asset plans and property actions | Review NOI, capex, underwriting and drivers |
| Regional manager | Prioritize weak properties | Coach managers and compare peers | Explain regional P&L and operating trends |
| Property manager | Run the property day and urgent issues | Plan leasing, turns, renewals and staffing | Explain property performance and budget |
| Leasing manager | Clear lead and lease bottlenecks | Adjust tactics and coach teams | Reforecast demand, renewal and pricing |
| Analyst | Validate data and answer questions | Publish trusted analysis | Deliver variance analysis, forecasts and planning support |
| Marketing analyst | Monitor spend and leads | Evaluate channel quality and conversion | Reallocate budget and plan campaigns |
| University partnership | Resolve urgent partner issues | Follow commitments | Report partner outcomes and relationship health |
| Facilities leader | Triage safety and readiness work | Manage backlog, turns and vendors | Review cost, condition and capital plan |
| Procurement | Clear approvals and contract issues | Monitor commitments and suppliers | Review category spend, sourcing and renewals |
| Development | Monitor project risk | Resolve schedule/cost blockers | Update cost-to-complete and capital forecast |
| Investor reporting | Answer authorized requests | Reconcile package inputs | Publish controlled period reports |
| CIO / data admin | Monitor service and pipelines | Resolve quality/access issues | Review adoption, cost, security and roadmap |
| Legal / risk | Monitor critical obligations | Follow incidents and deadlines | Review risk, compliance and contract status |

# Appendix B — Priority Semantics

- **Must:** Essential to a coherent, dependable product for the persona/domain. Missing it leaves a fundamental problem unaddressed or creates unacceptable risk.
- **Should:** Significant improvement to quality, speed, control, insight or adoption. Include in the long-term plan after prerequisites are met.
- **Bonus:** Differentiator or advanced capability that may generate value but should follow data maturity, governance and adoption.

Re-evaluate priorities through user research, business case, source-data feasibility, legal/security review and dependency analysis.

# Appendix C — Suggested First Full-Product Discovery Workshop Agenda

1. Confirm company and property/ownership hierarchy.
2. Confirm role and decision-owner map.
3. Inventory recurring reports, spreadsheets and management meetings.
4. Select three high-friction recurring workflows per persona.
5. Define current process, source data, hand-offs and failure points.
6. Agree definitions for core leasing, occupancy and financial KPIs.
7. Map source systems, warehouse tables and data freshness.
8. Identify sensitive data, access boundaries and external reporting obligations.
9. Rank problems by frequency, financial/operating impact, effort and feasibility.
10. Establish baselines and choose first release outcomes.

---

**End of document.**
