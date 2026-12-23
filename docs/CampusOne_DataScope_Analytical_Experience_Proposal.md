# Campus One — DataScope Analytical Experience Proposal

**A shared, governed self-service analytics capability across all 11 Campus One applications**  
**Document type:** Product strategy, functional proposal and showcase implementation catalogue  
**Status:** Strategic proposal for discovery, demonstration and investment planning  
**Scope:** U.S. Campus One operating model and constituent experiences  
**Version:** 1.0 — December 22, 2026

---

## Executive Summary

### DataScope is the exploration experience—not a synonym for pivot tables

**DataScope** is the shared, governed analytical exploration experience within Campus One. It gives an authorized user a structured way to move from a business question to an evidence-backed analysis, change the analytical lens, examine contributing factors, compare relevant groups or periods, and follow the result into an approved decision or workflow.

A **pivot table is one tool inside DataScope**, not the product itself. Pivot tables are an excellent starting point because they make multidimensional summarization intuitive: a user can place dimensions on rows and columns, select measures, filter the population, expand hierarchies and drill into permitted records. But many important questions require a different analytical technique. A user may need to understand how residents who moved in during one term behave over time (cohort analysis), how properties differ after accounting for size and market (comparative analysis), where a financial variance came from (waterfall/bridge analysis), how leads progress through a leasing journey (funnel analysis), or what might happen under a changed assumption (scenario analysis).

DataScope should support those jobs through a coherent family of analytical tools that share the same datasets, semantic definitions, permissions, saved-analysis model, query service, freshness indicators and evidence trail. The user should not need to leave DataScope, learn a new product name or rebuild the same filters simply because the question changes from a cross-tab to a cohort curve or forecast.

### What the experience should make possible

A Campus Insights user should be able to start with a question such as:

- Which properties explain the current portfolio NOI variance, and is the issue concentrated in a specific expense category or period?
- Are leads from one channel converting less effectively after controlling for property, academic term and lead-to-contact time?
- Do residents who submit a particular kind of service request experience slower resolution or a higher reopen rate?
- Which move-in cohorts have the strongest renewal outcomes, and how do those patterns vary by property type?
- Which projects are likely to miss a milestone because of linked predecessor delays, change orders or resource constraints?
- What happens to a property's forecast if occupancy, rent growth, payroll cost or maintenance spend changes within an approved range?
- Are corrective actions closing on time, and do repeat hazards occur in the same location or category?

The right tool depends on the question. DataScope should guide the user toward an appropriate analytical method and make the chosen method inspectable: what population was selected, what period and comparison were used, how the measures are defined, what is observed versus estimated, and which source data is current or delayed.

### Campus One-wide value

Campus One connects 11 proposed application experiences: Campus Insights, Campus Leasing, Campus Living, Campus Family, Campus Crew, Campus Connect, Campus Capital, Campus Projects, Campus Talent, Campus Marketplace and Campus Safety. They share a business context—properties, units, leases, residents, employees, work orders, vendors, projects, partners, services, transactions, obligations, risks and outcomes—but not a common entitlement to all underlying information.

DataScope should therefore be a **shared analytical capability with different app-specific surfaces and permission boundaries**. Campus Insights is its flagship home and should host the broadest internal analytical workbench. Other applications should expose smaller, task-specific analytical views appropriate to their audiences. A vendor should see its own assigned work and permitted performance measures, not portfolio-wide vendor or resident records. A guarantor should see only information within an active, explicit delegation. A university partner should see only approved measures within the scope of its agreement. A resident should see their own service history and, where approved, suitably aggregated community information—not internal performance data that could expose another resident.

### Product and brand hierarchy

The recommended hierarchy is:

- **Campus One** — the connected student-housing platform and audience experiences.
- **Campus Insights** — the internal intelligence, analytics and decision application.
- **InsightCharts** — the broader analytics and decision environment, including curated visualizations and interactive analysis.
- **DataScope** — the self-service exploration experience inside InsightCharts.
- **Mycroft** — deterministic monitoring, detection, event correlation and finding lifecycle.
- **Winston** — the employee-facing AI companion that helps users frame questions, investigate evidence and prepare authorized next steps.

DataScope is not a competing analytics brand beside InsightCharts. It is the exploratory workspace that can open, create or refine analyses within the InsightCharts environment. A chart can lead into DataScope; a DataScope result can become a chart, a saved briefing or a Mycroft monitoring candidate. Winston can help compose and explain an analysis, but the governed DataScope query service performs the calculations.

### Strategic recommendation

Build DataScope as a modular analytical workbench over a governed semantic layer—not as 11 separate report builders, not as a spreadsheet clone, and not as a browser interface to unrestricted SQL. Start with the existing 27 pivot showcases because they establish useful, cross-app business questions and validate the shared data foundation. Extend the same capability with cohort, segmentation, comparative, variance, funnel, time-series, distribution, relationship, contribution, spatial, scenario, forecasting, anomaly, process-flow, capacity, scorecard and qualitative-theme tools.

The delivery sequence should be disciplined:

1. Establish common datasets, metric definitions, authorization, lineage and query controls.
2. Deliver the pivot/cross-tab workspace and the first Campus Insights showcase analyses.
3. Add the analytical tools that solve the most frequent follow-up questions—especially comparisons, variance bridges, funnels, time-series and cohort analysis.
4. Add advanced diagnostics, scenario/forecasting and cross-app analysis only when data quality, history, ownership and validation are adequate.
5. Surface app-specific, audience-appropriate subsets in the remaining applications.

The product promise remains: **See More. Understand More. Do More.** DataScope should make the transition from data to discovery repeatable—and help the user reach a responsible decision without confusing a statistical signal, a forecast or an AI-generated hypothesis with verified fact.

---

# 1. Product Vision and Goals

## 1.1 Vision

Make governed analytical exploration accessible to the people who need it, without requiring every question to become a custom report, spreadsheet request or engineering ticket. DataScope should provide a consistent family of analytical tools across Campus One while respecting the separate audiences, data rights and business responsibilities of each app.

## 1.2 Goals

1. **Reduce report friction.** Let authorized users answer common follow-up questions without waiting for a new static report.
2. **Standardize business measures.** Ensure that occupancy, leasing conversion, NOI, work-order age and other measures have one documented definition within each approved context.
3. **Improve decision quality.** Make it easier to locate variance drivers, compare cohorts and trace summary values to source evidence.
4. **Support all 11 apps.** Reuse the same analytical engine while providing app-specific datasets and templates.
5. **Support the Excel-to-platform transition.** Preserve familiar analytical flexibility while adding versioned definitions, access controls, lineage and repeatability.
6. **Connect analysis to action.** Link an unusual result to the relevant operational workflow, Mycroft finding, InsightCharts analysis or Winston investigation.
7. **Provide a compelling demonstration story.** Show a set of immediately understandable pivots that demonstrate business value before every integration is production-ready.

## 1.3 Non-goals

DataScope is not intended to:

- Replace the financial accounting ledger, property management system, HRIS, learning platform, project controls system, payment processor, safety response systems or other designated systems of record.
- Provide unrestricted ad hoc SQL access to employees or external constituents.
- Become a full spreadsheet editor, arbitrary data preparation environment, statistical programming notebook or ETL authoring environment.
- Let AI invent or silently alter metric definitions.
- Expose row-level resident, employee, investor, incident or payment data simply because a user can see an aggregate.
- Turn statistical correlation into causal explanation, a model score into a decision, or a forecast into a commitment.
- Allow external partners to create queries that cross their contractual, property, entity or organizational boundaries.

## 1.4 Design principles

**Governed freedom.** Users can change the analytical view, but only within approved datasets, dimensions and measures.

**One metric definition.** A measure has a named owner, formula, grain, aggregation rule, inclusion/exclusion logic and effective version.

**Scope follows the user.** Every request is authorized server-side using identity, role, relationship, delegated grant, organization, property, project, legal entity and purpose as applicable.

**Summary first, detail by permission.** Aggregates can still reveal sensitive information. Apply minimum group-size thresholds or suppression where appropriate, and enforce authorization again on drill-through.

**Freshness is visible.** A user should know when the dataset was last refreshed, which sources contributed and whether the result is partial or delayed.

**Deterministic calculations.** Financial and operational calculations come from the metric/query service, not generated prose or an LLM.

**Evidence before explanation.** AI can describe what the data shows, but should cite the selected measures, filters, comparison period and source freshness.

**Responsive by design.** A pivot should remain useful on a phone, even when full authoring is better suited to a larger screen.

---

# 2. How Pivot Tables Work in Campus One

## 2.1 The five pivot building blocks

A pivot is the first DataScope tool, not the full DataScope product. This section explains the pivot workspace specifically; the broader analytical toolbox and design recommendations are defined in Section 7. A saved DataScope analysis may use a pivot, cohort, comparison, funnel, forecast or another supported method.

| Pivot area | Meaning | Campus One example |
|---|---|---|
| Dataset | The approved collection of records being analyzed | Property-period financials, leasing funnel events, work orders or project milestones |
| Rows | Categories displayed vertically | Region → Property → Unit type |
| Columns | Categories displayed horizontally | Month, fiscal quarter, academic year or status |
| Values | Calculated measures in the cells | Revenue, lease count, conversion rate, average days open, forecast variance |
| Filters | Scope and selection applied to the whole view | Portfolio, property, period, ownership entity, work category, channel |

Dimensions can also be nested. For example, rows might be Region → Property → Floorplan, while columns are Academic Year → Month. A value can be a count, sum, average, median, percentage, ratio, distinct count, balance at period end or other approved calculation.

## 2.2 Example: from a flat dataset to a useful analysis

Imagine a curated table containing one row per property and accounting period, with revenue, expenses, occupancy and NOI measures. A static export might contain hundreds or thousands of rows. A pivot view can summarize that data:

| Region / Property | September | October | November | Quarter total / average |
|---|---:|---:|---:|---:|
| Northeast |  |  |  |  |
| Property A | Revenue, NOI, occupancy | Revenue, NOI, occupancy | Revenue, NOI, occupancy | Summary |
| Property B | Revenue, NOI, occupancy | Revenue, NOI, occupancy | Revenue, NOI, occupancy | Summary |
| Southeast |  |  |  |  |
| Property C | Revenue, NOI, occupancy | Revenue, NOI, occupancy | Revenue, NOI, occupancy | Summary |

The user can move Month from columns to filters and put Expense Category on columns to investigate cost composition. The source records have not changed; only the grouping and summary have changed.

## 2.3 What makes this different from a fixed dashboard

A dashboard answers a set of questions selected by its designer. A pivot view lets the user ask the next question. A well-designed Campus One experience should use both:

- Dashboards and InsightCharts provide a curated overview and point to material changes.
- DataScope lets the user choose an analytical method—pivot, cohort, funnel, comparison, variance bridge, forecast or another supported tool—and investigate the pattern with approved definitions.
- Drill-through exposes the permitted underlying records.
- Workflow links let the user navigate to the record or process that owns the next step.

A pivot table is therefore a bridge between a high-level KPI and the underlying business activity.

## 2.4 Personas and analytical maturity

Not every persona needs the same analytical freedom. Campus One should support three levels:

**Level 1 — Consumer.** Opens a curated pivot, changes filters and period, sorts, expands groups and follows permitted detail links. Appropriate for most external users and occasional internal users.

**Level 2 — Analyst / manager.** Adds and removes approved rows, columns and values, creates comparisons, saves personal views and exports within policy. Appropriate for regional managers, functional leaders, finance analysts, project managers and selected university relationship owners.

**Level 3 — Dataset author / administrator.** Defines or publishes a governed template, selects from approved semantic fields, sets default layout and validates the intended audience. Does not write arbitrary production SQL. Appropriate for analytics product owners and data stewards.

---

# 3. Campus One App and Persona Coverage

The following describes the intended analytical audience and the pivot role in each application. Persona labels are role families for proposal and discovery; actual job titles, access grants and business ownership must be validated.

| Application | Primary persona groups | What pivots should help them understand | Analytical posture |
|---|---|---|---|
| **Campus Insights** | Executives, finance, investments/asset management, regional and property leaders, leasing leadership, operations, maintenance, analysts | Portfolio performance, leasing pace, revenue, expenses, collections, service, workforce and risk drivers | Deepest authoring and broadest governed dataset catalogue |
| **Campus Leasing** | Leasing associates, property leasing managers, regional leasing leaders, marketing, prospects/applicants where a limited summary is appropriate | Funnel volume, lead sources, tour activity, application and lease conversion, inventory readiness | Internal manager/analyst pivots; prospect-facing users get personalized progress, not enterprise analytics |
| **Campus Living** | Residents, resident-service teams, maintenance coordinators, property managers, community teams | Service responsiveness, work-order categories, amenity usage, resident feedback and recurring service themes | Residents see personal history and carefully aggregated community insights; staff see scoped operations |
| **Campus Family** | Parents, guarantors, authorized supporters, family support coordinators | Delegated payment/account status, authorized tasks, support requests and service status | Narrow, relationship-specific summaries; never a general resident or property dataset |
| **Campus Crew** | Vendors, contractors, turn crews, maintenance/facilities coordinators, vendor managers | Assigned work volume, completion, rework, inspection results, response times and evidence quality | Vendor sees only its organization and assignments; internal staff can compare approved suppliers |
| **Campus Connect** | University relationship managers, P3 partners, university administrators and approved internal stakeholders | Contracted obligations, shared service levels, readiness milestones and agreed outcomes | Agreement- and institution-scoped reporting with explicit publication controls |
| **Campus Capital** | Investors, JV partners, lenders, investment managers, asset managers, finance and reporting teams | Approved investment performance, capital activity, reporting timeliness and obligations | Strict entity, fund, investment and publication scope; only approved financial snapshots |
| **Campus Projects** | Development executives, project managers, project controls, construction coordinators, contractors, inspectors and operations handover teams | Budget, schedule, change, risk, quality, deficiency and operational readiness | Rich project views; external contractors see assigned packages and permitted contract scope |
| **Campus Talent** | Employees, managers, HR, trainers, workforce planners and learning administrators | Onboarding, role readiness, learning completion, certification currency and staffing coverage | Employee privacy and HR rules; use aggregation for management views and prohibit sensitive profiling |
| **Campus Marketplace** | Residents, approved providers, marketplace operators, service/category managers, finance and authorized supporters | Bookings, fulfilment, cancellations, provider quality, resident satisfaction and transaction economics | Providers see own organization; residents see their own transactions and approved aggregate information |
| **Campus Safety** | Residents, employees, safety/property teams, facilities, designated response coordinators and authorized university partners | Preparedness, report routing, response milestones, corrective-action closure and recurring hazards | Governance-first; aggregated, privacy-protected reporting; case details strictly restricted |

### Cross-app persona examples

- A regional operations leader may use Campus Insights to compare maintenance performance across properties, then open Campus Crew to review a specific vendor's assigned work.
- A project manager may use Campus Projects to identify schedule and deficiency trends, then use Campus Insights to see whether delayed handover is affecting leasing readiness.
- A university partner may use Campus Connect to review agreed commitments, while Campus Insights retains the broader internal portfolio view.
- A parent or guarantor may receive a narrow Campus Family status view only where the resident has granted the relevant permission; that grant does not confer access to resident analytics or unrelated account details.
- Campus Safety trends can inform portfolio prevention planning, but identifiable case details must not be repurposed as a general operations dataset.

---

# 4. Proposed Pivot Catalogue — Executive Overview

This proposal identifies **27 pivot-table concepts** across the 11 apps. The first 15 are recommended as the primary investment and demonstration portfolio, with Campus Insights receiving the largest share. The remaining pivots broaden the roadmap and give each application a visible analytical direction.

**Priority terminology**

- **Showcase A:** Strong candidate for a demonstrable first release. Can use curated sample or synthetic data while source mappings are being validated.
- **Showcase B:** Valuable next build after the shared analytical query and visualization engine and first semantic datasets are established.
- **What's Next:** Good roadmap / about-page concept. Requires more source validation, partner permissions, governance or workflow maturity before implementation.

| ID | Application | Proposed pivot | Priority | Primary persona |
|---|---|---|---|---|
| CI-01 | Campus Insights | Portfolio Operating Performance | Showcase A | Executive, finance, regional leader |
| CI-02 | Campus Insights | Leasing Funnel & Conversion | Showcase A | Leasing leader, regional manager |
| CI-03 | Campus Insights | Rent Roll, Delinquency & Collections | Showcase A | Finance, property manager |
| CI-04 | Campus Insights | Budget vs Actual vs Forecast | Showcase A | Finance, regional / department leader |
| CI-05 | Campus Insights | Maintenance Cost, Volume & SLA | Showcase A | Operations, maintenance leader |
| CI-06 | Campus Insights | Occupancy, Leasing Pace & Revenue Outlook | Showcase A | Executive, asset manager, leasing leader |
| CI-07 | Campus Insights | Turn / Make-Ready Readiness | Showcase B | Operations, leasing, maintenance |
| CI-08 | Campus Insights | Operating Expense Driver Analysis | Showcase B | Finance, regional leader |
| CI-09 | Campus Insights | Resident Service & Experience Trends | Showcase B | Resident experience, operations |
| CI-10 | Campus Insights | Portfolio Workforce Coverage & Readiness | What's Next | Operations, HR, regional leader |
| CL-01 | Campus Leasing | Lead Source & Funnel Yield | Showcase A | Leasing manager, marketing |
| CL-02 | Campus Leasing | Tour-to-Lease Conversion & Availability | Showcase B | Leasing manager, leasing associate |
| LV-01 | Campus Living | Maintenance Service Experience | Showcase B | Resident services, property manager |
| LV-02 | Campus Living | Amenity / Community Participation | What's Next | Community manager, resident experience |
| FM-01 | Campus Family | Delegated Support & Account Task Status | What's Next | Authorized supporter, family coordinator |
| CR-01 | Campus Crew | Vendor / Crew Work Execution Scorecard | Showcase B | Vendor manager, maintenance coordinator |
| CR-02 | Campus Crew | Turn Quality, Inspections & Rework | Showcase B | Turn manager, property operations |
| CN-01 | Campus Connect | University / P3 Commitment Scorecard | What's Next | University relationship manager |
| CA-01 | Campus Capital | Investment Performance & Reporting Snapshot | What's Next | Investment manager, finance, approved partner |
| CA-02 | Campus Capital | Capital Activity & Obligation Calendar | What's Next | Finance, fund / entity manager |
| PJ-01 | Campus Projects | Project Cost, Commitment & Forecast | Showcase B | Project manager, development executive |
| PJ-02 | Campus Projects | Milestone, Change & Handover Readiness | Showcase B | Project controls, operations |
| TA-01 | Campus Talent | Role Readiness & Learning Completion | What's Next | HR, manager, trainer |
| TA-02 | Campus Talent | Staffing Coverage & Seasonal Readiness | What's Next | Operations, workforce planner |
| MP-01 | Campus Marketplace | Booking / Fulfilment & Service Economics | What's Next | Marketplace manager, finance |
| MP-02 | Campus Marketplace | Provider Quality & Resident Demand | What's Next | Category manager, provider manager |
| SA-01 | Campus Safety | Safety Trends & Corrective Action | What's Next | Safety lead, risk, operations |

---

# 5. Detailed Showcase Pivot Specifications

## Campus Insights — Portfolio and enterprise analytics

Campus Insights should be the flagship environment. It can demonstrate how a single governed analytical layer supports executive, finance, leasing, operations and regional personas without creating separate spreadsheet definitions for every department.

### CI-01 — Portfolio Operating Performance

**Priority:** Showcase A  
**Primary personas:** CEO / executive team, COO, CFO, investments and asset management, regional leaders, property managers, finance analysts.

**Short description**  
A portfolio-wide pivot that compares revenue, operating expense, NOI, margin and occupancy across regions, properties and periods.

**Long description**  
This is the signature Campus Insights pivot. It gives leadership and operating teams one consistent view of the economic and operating performance of the property portfolio. A user can start with total portfolio NOI, expand into regions and properties, then change the view to compare financial periods, property types, ownership groups or operating status. The same table can reveal which properties contribute most to revenue, where expenses are rising faster than revenue, and whether occupancy changes are moving with financial performance.

**Source data and required grain**

- Curated property-period financial fact, ideally at property × accounting period × account/category (or a governed summary derived from that grain).
- Revenue and expense ledger lines or finance-approved summarized account balances from the designated accounting/ERP source.
- Property master and hierarchy: property, region, market, portfolio, ownership entity, property type and operational status.
- Unit inventory and occupancy snapshots: rentable units/beds, occupied units/beds, offline inventory and effective snapshot date.
- Approved budget and forecast snapshots where the user selects those scenarios.
- Source mapping and reconciliation status so the pivot can distinguish posted actuals from forecast or provisional data.

The exact source system, account mapping and reporting grain must be confirmed. Entrata may provide some property and operating data, but it should not be assumed to be the authoritative accounting ledger for every financial measure.

**Rows / columns / values**

- **Rows:** Portfolio → Region → Market → Property; optionally Ownership Entity or Property Type.
- **Columns:** Fiscal Year → Fiscal Quarter → Period/Month; alternatively Scenario (Actual / Budget / Forecast).
- **Values:** Gross potential rent (where defined), rental revenue, other income, total revenue, controllable expense, non-controllable expense, total operating expense, NOI, NOI margin, occupied units/beds, rentable units/beds, physical occupancy, economic occupancy (only if consistently defined), revenue per occupied unit/bed.
- **Filters:** Reporting period, portfolio, region, market, property, ownership entity, property type, active/closed/development status, scenario, accounting basis, data freshness.

**Calculated measures**

- NOI = approved operating revenue less approved operating expenses under the selected reporting policy.
- NOI margin = NOI ÷ total revenue, with null/zero handling explicitly defined.
- Physical occupancy = occupied rentable inventory ÷ available rentable inventory for the selected snapshot.
- Period variance = actual less budget/forecast; variance percentage = variance ÷ comparison baseline where non-zero.

**Drill-through**

Property-period detail → financial statement categories → approved ledger summary or transaction detail (only for authorized Finance users); occupancy detail → unit-status snapshot; property profile → operational context. Never expose accounting transaction details to a persona who only has summary access.

**Demonstration narrative**

Start with a portfolio summary. Expand a region, identify a property with declining NOI margin, pivot columns from period to expense category, and show that a specific cost category explains most of the change. Then open the linked InsightCharts view to visualize the trend and ask Winston to summarize the evidence. The demo should use clearly labeled synthetic or approved sample data.

**Acceptance criteria**

- Totals reconcile to a finance-approved control total for the same scope and period.
- Actual, budget and forecast are clearly distinguished.
- Occupancy values display the source snapshot date and inventory denominator.
- Every drill-through repeats server-side access checks.
- Users can save a view with the selected rows, columns, measures and filters.

### CI-02 — Leasing Funnel & Conversion

**Priority:** Showcase A  
**Primary personas:** Leasing leadership, regional and property managers, marketing, finance and analysts.

**Short description**  
Shows how prospects move through the leasing funnel, from inquiry to tour, application, approval, signed lease and move-in.

**Long description**  
This pivot helps Campus One distinguish volume from conversion quality. A property may generate many inquiries but few completed tours; another may generate fewer leads but convert more effectively. By pivoting the funnel across property, academic year, channel and lead source, managers can identify where the process loses prospects and whether the pattern is seasonal, geographic or channel-specific. The view should support both event counts and cohort conversion rates, so users do not mistake a larger number of leases for a better conversion rate.

**Source data and required grain**

- Prospect / lead reference with created date, property of interest and consent/communication status as permitted.
- Funnel event history: inquiry received, first response, tour scheduled, tour completed, application started/submitted, screening completed, approval/denial, lease offered/signed, cancellation and move-in.
- Lead source, campaign, channel, referral classification and attribution rule.
- Property, region, unit type, academic year, leasing season and target move-in period.
- Funnel stage timestamps and event identifiers to deduplicate repeated events.

**Rows / columns / values**

- **Rows:** Region → Property; alternatively Lead Source → Campaign or Leasing Team.
- **Columns:** Funnel Stage; or Academic Year → Month; or Channel.
- **Values:** Unique prospects, inquiries, tours scheduled, tours completed, applications submitted, approvals, signed leases, cancellations, move-ins, stage-to-stage conversion rate, inquiry-to-lease conversion, median time between stages, response-time SLA attainment.
- **Filters:** Lead-created period, target move-in term, property, region, lead source, campaign, channel, unit type, prospect status, new vs returning lead.

**Metric rules**

- Distinct prospects must be deduplicated by a canonical prospect key, not event-row count.
- Conversion denominator must identify a defined cohort, such as prospects first entering the funnel during the selected period.
- Stage conversion must use consistent cohort or event-based logic; the pivot should label which method is selected.
- Cancellations and rescissions should be separate from leases signed and move-ins.

**Drill-through**

Property/source/stage → authorized lead cohort or event timeline; response-time exceptions → assigned work queue. Do not expose prospect personally identifiable information in broad portfolio pivots.

**Demonstration narrative**

Show total inquiries by source, add signed leases and conversion rate, then pivot by region and month. Highlight a high-volume/low-conversion channel and drill into the stage where prospects drop out.

### CI-03 — Rent Roll, Delinquency & Collections

**Priority:** Showcase A  
**Primary personas:** Finance, property managers, regional operations, collections and authorized leadership.

**Short description**  
Summarizes scheduled rent, billed charges, payments, outstanding balances and aging buckets by property and period.

**Long description**  
This view helps finance and property operations understand the composition and age of receivables, rather than viewing only a single delinquency percentage. Users can determine whether past-due balances are concentrated in a region, property, charge category or aging band; whether collections are improving; and how much of the reported balance is current versus older. The design must carefully distinguish rent charges, fees, credits, deposits, concessions, payment arrangements and disputed balances according to finance-approved policy.

**Source data and required grain**

- Charge / receivable fact at resident-account × charge line × posting/effective date.
- Payment and allocation fact at payment × allocation × posting date.
- Credit, adjustment, write-off and reversal events.
- Period-end open-balance snapshot or reproducible balance calculation.
- Charge type, due date, aging bucket, property, unit, lease term and account status.
- Collections activity events, promise-to-pay dates and arrangement status only for authorized collections users.

**Rows / columns / values**

- **Rows:** Region → Property → Aging Bucket; alternatively Property → Charge Category.
- **Columns:** Accounting period, Aging Bucket (Current, 1–30, 31–60, 61–90, 90+ days) or Account Status.
- **Values:** Charges billed, payments received, credits/adjustments, write-offs, ending receivable balance, past-due balance, past-due share, payment realization rate, count of delinquent accounts, median days past due.
- **Filters:** As-of date, posting period, property, ownership entity, charge category, aging method, lease status, account status, exclude/include disputed balances, exclude/include payment arrangements.

**Drill-through and privacy**

Property and aging bucket → account-level records only for authorized Finance/collections personnel. General executives and regional leaders may receive aggregates. Small-cell suppression may be necessary for sensitive views.

**Demonstration narrative**

Pivot ending receivables by property and aging band. Change columns to charge category to identify whether past-due exposure is concentrated in rent or other charges. Compare two month-end snapshots to show movement.

### CI-04 — Budget vs Actual vs Forecast

**Priority:** Showcase A  
**Primary personas:** CFO, finance analysts, regional leaders, department heads and property managers with budget responsibility.

**Short description**  
Compares actual financial results with approved budget and current forecast by property, account, department and period.

**Long description**  
This pivot turns a traditional budget variance report into an interactive investigation tool. Users can locate unfavorable variances, pivot into the responsible expense category or department, and compare the current forecast with the original budget. It should support multiple scenario versions and preserve the exact snapshot that was approved or submitted, rather than silently overwriting forecast history.

**Source data and required grain**

- Actual financial fact by property × account × period, with posting and close status.
- Budget fact by property × account × fiscal period × budget version.
- Forecast fact by property × account × fiscal period × forecast version and snapshot date.
- Chart of accounts and roll-up hierarchy; department/cost center; property/region/ownership dimensions.
- Approved assumptions or driver metadata, where available.

**Rows / columns / values**

- **Rows:** Region → Property → Department → Account Category → Account.
- **Columns:** Period; Scenario; or Scenario → Period.
- **Values:** Actual, budget, forecast, actual-vs-budget variance, actual-vs-forecast variance, variance %, full-year projected variance, remaining budget, run-rate estimate (only where approved).
- **Filters:** Fiscal year, period, scenario version, property, region, department, account category, controllable flag, close status, ownership entity.

**Calculation rules**

- Variance favorable/unfavorable must be account-aware; a positive variance is not always favorable.
- Forecast snapshots are immutable versions with published-at metadata.
- Partial period actuals must be visibly labeled and not compared as if a full period were closed.
- Run-rate projections must be identified as estimates and never mixed with approved forecast values.

**Drill-through**

Variance cell → account-period summary → approved ledger detail or supporting comments; optionally open a variance explanation workflow.

**Demonstration narrative**

Show current quarter actual vs budget by region. Expand a property and pivot to account category; filter controllable expenses; open an unfavorable variance and show its underlying account-period rows.

### CI-05 — Maintenance Cost, Volume & SLA

**Priority:** Showcase A  
**Primary personas:** COO, regional operations, property managers, maintenance directors, facilities and finance.

**Short description**  
Compares work-order demand, response, resolution, repeat work and associated cost by property, category, priority and time.

**Long description**  
This pivot gives operations a way to understand both service quality and the cost of delivering it. It can show where work-order demand is concentrated, whether priority work is being handled within target, which categories generate repeat visits, and how parts, labor and vendor costs relate to resolution outcomes. It should not reward faster closure if quality or resident outcomes deteriorate.

**Source data and required grain**

- Work-order fact at work order, with created, acknowledged, assigned, scheduled, started, completed and closed timestamps.
- Work-order status history and priority changes.
- Category, subcategory, asset/system, property, unit (where allowed), request channel and cause classification.
- Labor entries, parts usage, vendor invoice/charge references and cost allocations.
- Reopen/repeat-work relationships and resident feedback, if collected and appropriately scoped.
- SLA policy version and target applicable at the time of the work order.

**Rows / columns / values**

- **Rows:** Region → Property → Work Category; alternatively Vendor / Internal Team.
- **Columns:** Month, Priority, Status or SLA result.
- **Values:** Work orders created, completed, open at period end, average/median age, acknowledgement time, time to completion, SLA attainment, repeat/reopen rate, labor hours, parts cost, vendor cost, cost per completed work order.
- **Filters:** Date basis (created/completed), property, region, category, subcategory, priority, source channel, assigned team, vendor, emergency flag, exclude cancelled/duplicate.

**Drill-through**

Summary cell → work-order list → authorized work-order detail, completion evidence and cost lines. Vendor access is restricted to the vendor's own organization and assigned work.

**Demonstration narrative**

Compare work-order counts and median resolution time by category. Add repeat rate and cost per order. Pivot by property to identify locations with high volume and high rework, then open a sample order's evidence timeline.

### CI-06 — Occupancy, Leasing Pace & Revenue Outlook

**Priority:** Showcase A  
**Primary personas:** Executive leadership, asset management, leasing leaders, regional managers and property managers.

**Short description**  
Combines occupancy snapshots, leasing activity, available inventory and approved forward assumptions to compare leasing pace with expected revenue readiness.

**Long description**  
This is a forward-looking operating pivot. It lets leaders compare occupancy and signed leases with target, prior-year pace and expected move-in periods. Users can identify properties that are behind leasing pace, determine whether the issue is lead volume, conversion, inventory readiness or timing, and assess the potential impact on revenue outlook. The pivot should make actual values, signed-but-not-yet-moved-in leases, forecast assumptions and scenario outputs visually distinct.

**Source data and required grain**

- Daily or weekly inventory and occupancy snapshots at property × unit/bed type × snapshot date.
- Lease events including signed, cancelled, start/end, unit assignment and expected move-in dates.
- Available / offline / make-ready inventory status and effective availability dates.
- Leasing targets, prior-year comparable cohorts and approved forecast snapshots.
- Rent schedule / contractual rent or approved revenue assumptions at a suitable aggregate grain.

**Rows / columns / values**

- **Rows:** Region → Property → Unit Type / Floorplan.
- **Columns:** Week or Month to target move-in; alternatively Academic Year → Leasing Month.
- **Values:** Rentable inventory, occupied inventory, available inventory, signed leases, scheduled move-ins, net leasing, occupancy %, leased-not-moved-in count, leasing pace vs target, projected occupied inventory, projected rental revenue (scenario-based).
- **Filters:** Target term, as-of date, property, region, unit type, lease status, inventory status, scenario, prior-year cohort definition.

**Important rules**

- Keep physical occupancy, leased percentage and forecast occupancy separate.
- Avoid double-counting a unit/bed across overlapping lease records.
- Show denominator changes where offline inventory is excluded.
- Revenue outlook is a forecast, not recognized revenue; display its assumption set and snapshot timestamp.

**Drill-through**

Property/unit-type variance → availability and make-ready pipeline; leasing pace variance → funnel analysis; forecast variance → approved assumptions and scenario explanation.

**Demonstration narrative**

Show occupancy and signed leases by property over the next several months. Filter to one academic term, sort by gap to target, and link a lagging property's result to turn readiness and leasing funnel pivots.

### CI-07 — Turn / Make-Ready Readiness

**Priority:** Showcase B  
**Primary personas:** Property managers, maintenance leaders, regional operations, leasing managers, turn coordinators.

**Short description**  
Tracks move-out, inspection, work assignment, make-ready completion and ready-for-leasing milestones.

**Long description**  
The turn process is a cross-functional sequence involving resident move-out, inspection, scope definition, work assignment, parts/vendor availability, quality check and release to leasing. This pivot helps leaders see where time is being lost and which properties, unit types or work categories are driving late readiness. It should distinguish cycle time caused by operational work from delay caused by scheduling, access, missing materials, vendor availability or unresolved inspection issues when those reason codes exist.

**Source data and required grain**

- Turn episode fact at unit × lease turnover event.
- Move-out date, inspection timestamps, scope approval, assigned tasks, work-order completion, quality inspection, ready-to-lease timestamp.
- Turn task categories, responsible team/vendor and delay reason codes.
- Unit inventory and future lease start / target-ready dates.

**Rows / columns / values**

- **Rows:** Region → Property → Turn Category / Delay Reason.
- **Columns:** Turn Stage, Week of target-ready date or Unit Type.
- **Values:** Turns started, turns completed, units not ready, on-time ready %, average/median turn cycle days, days by stage, rework count, tasks overdue, units at risk of missing lease start.
- **Filters:** Move-out period, target-ready period, property, region, unit type, team/vendor, delay reason, priority, leased/unleased unit.

**Drill-through**

Late unit cohort → turn episode → task/work-order details and inspection evidence; leasing link reveals whether the unit has a pending lease start.

**Demonstration narrative**

Show late-ready units by property and stage. Pivot the columns to delay reason, identify the dominant bottleneck and open a sample turn record.

### CI-08 — Operating Expense Driver Analysis

**Priority:** Showcase B  
**Primary personas:** Finance, asset management, regional leaders and department heads.

**Short description**  
Breaks operating expenses into controllable categories, cost centers and operating drivers to identify where spend is concentrated or changing.

**Long description**  
This pivot helps users move beyond “expenses are up” to “which categories, properties and drivers are contributing to the increase?” It can compare cost per occupied unit, cost per rentable unit, cost per work order or other approved normalized measures. The view is intended for investigation, not automated blame assignment. A high cost-per-unit result may reflect property age, service mix, occupancy, contract timing or data-quality differences.

**Source data and required grain**

- Posted or finance-approved expense fact by property × period × account/category × department/cost center.
- Approved cost allocation mapping and controllable/non-controllable classification.
- Occupancy / rentable inventory denominator snapshots.
- Operational drivers such as work-order counts, labor hours, utility consumption or contract volume where available and quality-controlled.

**Rows / columns / values**

- **Rows:** Expense Category → Account → Property; or Region → Property → Cost Center.
- **Columns:** Period, Year-over-Year comparison or Controllable flag.
- **Values:** Expense amount, variance, expense per occupied unit, expense per rentable unit, expense per work order, share of property expense, year-over-year change.
- **Filters:** Fiscal period, portfolio, region, property type, account, department, controllable flag, source close status.

**Drill-through**

Expense cell → account-period summary → authorized transaction detail and vendor/contract reference where appropriate.

**Demonstration narrative**

Sort expense categories by year-over-year change, filter to controllable expenses, then pivot to region/property and show normalized expense per occupied unit alongside total spend.

### CI-09 — Resident Service & Experience Trends

**Priority:** Showcase B  
**Primary personas:** COO, resident experience leaders, property managers, service managers and operations analysts.

**Short description**  
Summarizes resident service requests, feedback, satisfaction signals and resolution outcomes by property and service category.

**Long description**  
This pivot connects service delivery to the resident experience. It can show request volume, acknowledgement and resolution times, repeat requests, escalation rates and structured feedback themes. It should help leaders detect service patterns, not expose personal resident narratives in broad views. Free-text feedback requires controlled classification and careful aggregation; sentiment labels must not be presented as objective fact without an explainable method and quality review.

**Source data and required grain**

- Resident service request / case fact with category, created date, assignment, status, resolution and escalation events.
- Structured satisfaction response and survey metadata, including response rate and sample count.
- Service recovery / follow-up records and resolution quality where available.
- Property, service area, channel and time dimensions.

**Rows / columns / values**

- **Rows:** Region → Property → Service Category; optionally Channel.
- **Columns:** Month, Priority, Resolution Status or Feedback Rating Band.
- **Values:** Requests, resolved requests, open cases, median first-response time, median resolution time, reopen rate, escalation rate, satisfaction score, survey response rate, verified service-recovery completion.
- **Filters:** Date, property, region, service category, channel, case priority, resident lifecycle phase, survey type.

**Drill-through**

Authorized staff may open service case details according to role and purpose. Broad management pivots should suppress or exclude personal comments and low-volume cohorts.

**Demonstration narrative**

Compare service request volume and median resolution time by property. Add satisfaction score and response rate, then pivot by service category to reveal where service delay and lower ratings coincide.

### CI-10 — Portfolio Workforce Coverage & Readiness

**Priority:** What's Next  
**Primary personas:** COO, regional leaders, operations, HR and workforce planners.

**Short description**  
Shows aggregate staffing coverage and role readiness against property operating demand, without creating employee surveillance or automated employment scoring.

**Long description**  
This future pivot connects workforce readiness to operational capacity. It can compare planned coverage, filled shifts, required certifications, onboarding completion and seasonal staffing needs by property and role family. It should be designed with HR and Legal review, using aggregate coverage indicators rather than individual performance rankings. Employee-level details are available only to managers with an established business need and appropriate access.

**Source data and required grain**

- HRIS employee/role references and current employment status from the authoritative HR source.
- Staffing schedules / coverage plans and shift assignments.
- Campus Talent onboarding and learning/certification evidence where approved.
- Property operating calendar, service demand and seasonal staffing requirements.
- Role and competency requirements, with effective dates.

**Rows / columns / values**

- **Rows:** Region → Property → Role Family.
- **Columns:** Week, Month, Shift or Readiness Status.
- **Values:** Planned headcount, scheduled coverage hours, coverage gap hours, roles filled, onboarding completion %, required certification currency %, open shift count, time-to-role-readiness aggregate.
- **Filters:** Time window, property, region, role family, shift, seasonal period, status, employee type where legally and operationally appropriate.

**Governance**

Do not display sensitive employee attributes or infer protected characteristics. Avoid small-cell disclosure. No automated performance ratings, compensation, promotion or termination recommendations. HR and managers retain all employment decisions.

---

## Campus Leasing — prospect journey analytics

### CL-01 — Lead Source & Funnel Yield

**Priority:** Showcase A  
**Primary personas:** Leasing managers, marketing, regional leasing leaders and analysts.

**Short description**  
Compares lead sources and marketing channels by volume, response, tour, application and signed-lease yield.

**Long description**  
This pivot helps the leasing team understand which channels produce viable prospects and signed leases, rather than relying only on lead volume or marketing spend. It can compare inquiry volume and conversion by campaign, referral, channel, property and term. Attribution must be transparent: first touch, last touch and multi-touch attribution can produce different answers and should be labeled as separate models rather than mixed.

**Source data and required grain**

- Lead/prospect records and deduplicated identity key.
- Source, campaign, referral code, channel and attribution history.
- Funnel event history shared with Campus Insights CI-02.
- Campaign spend or marketing cost from the designated marketing/finance source, if available.
- Property, region, term and target move-in period.

**Rows / columns / values**

- **Rows:** Lead Source → Campaign → Channel; optionally Property.
- **Columns:** Funnel Stage, Month or Academic Term.
- **Values:** Unique leads, contacted leads, tours completed, applications, leases, conversion rates, cost per lead, cost per completed tour and cost per signed lease (only when cost data is reconciled).
- **Filters:** Date, property, region, target term, channel, campaign, attribution model, prospect status.

**Drill-through**

Campaign/source → aggregate cohort → authorized lead activity list. Campaign effectiveness should not be interpreted as causal lift without a suitable test design.

### CL-02 — Tour-to-Lease Conversion & Availability

**Priority:** Showcase B  
**Primary personas:** Leasing associates, property leasing managers and regional leaders.

**Short description**  
Compares tour volume and outcomes against unit availability, pricing/offer context and follow-up timing.

**Long description**  
This pivot focuses on the quality and timing of the tour experience. It can reveal whether tours convert differently by unit type, tour format, day/time, property, availability window or follow-up interval. It should also show whether the unit shown was actually available for the prospect's target move-in period, to avoid attributing an inventory mismatch to the leasing associate or channel.

**Source data and required grain**

- Tour appointment and completion events, including tour format and cancellation/no-show outcome.
- Prospect-to-tour association and subsequent application / signed lease events.
- Unit availability snapshots, floorplan, target term and scheduled move-in.
- Approved offer or pricing context and follow-up communication timestamps.

**Rows / columns / values**

- **Rows:** Property → Unit Type; or Leasing Team → Tour Format.
- **Columns:** Tour Outcome, Month, Day-of-week or Follow-up interval.
- **Values:** Tours scheduled/completed, no-show rate, application-after-tour rate, signed-lease-after-tour rate, median follow-up time, available options at tour time.
- **Filters:** Property, region, target term, tour format, unit type, availability status, staff/team (authorized access).

**Drill-through**

Tour cohort → permitted tour event and follow-up timeline; unit availability snapshot can be opened to explain whether suitable inventory existed.

---

## Campus Living — resident service and community analytics

### LV-01 — Maintenance Service Experience

**Priority:** Showcase B  
**Primary personas:** Resident service teams, maintenance coordinators, property managers; residents see only their own service history.

**Short description**  
Shows service request volume, acknowledgement, resolution and repeat-work outcomes by property and category.

**Long description**  
This is the resident-facing and employee-facing companion to CI-05. Staff can examine service patterns across a property; a resident can see a personal timeline such as requests by category and status without being exposed to another resident's data. Where community aggregates are shown to residents, the sample size and wording should avoid implying that a small group represents the whole property.

**Source data and required grain**

- Resident-created service requests and maintenance work-order links.
- Status history, acknowledgement, scheduling, completion and resident confirmation.
- Category, property, unit reference and communication channel.
- Survey/feedback records only where explicitly collected for that purpose.

**Rows / columns / values**

- **Staff rows:** Property → Service Category; resident rows: Service Request → Status.
- **Columns:** Month, Status, Priority or Service Category.
- **Values:** Request count, open count, median acknowledgement time, median completion time, reopen rate, resident-confirmed completion rate.
- **Filters:** Date, property, category, status, priority, current resident context.

**Privacy and drill-through**

Residents see only their own requests and any approved community-level aggregate. Staff detail is governed by assignment and property scope.

### LV-02 — Amenity & Community Participation

**Priority:** What's Next  
**Primary personas:** Community managers, resident experience leaders and property operations.

**Short description**  
Summarizes amenity reservations, event attendance and optional community-program participation to help teams plan services and space.

**Long description**  
This future pivot can show which amenities and events are used, when demand peaks, how frequently reservations are cancelled or unused, and whether capacity is aligned to resident interest. It can guide programming and staffing without turning participation into resident profiling. Participation should be analyzed in aggregate and only for records collected with an appropriate purpose and notice.

**Source data and required grain**

- Amenity reservation and check-in events.
- Event registration, attendance and cancellation.
- Amenity capacity, hours, property, type and operating rules.
- Optional structured satisfaction responses.

**Rows / columns / values**

- **Rows:** Property → Amenity / Event Type.
- **Columns:** Day-of-week, Hour band, Month or Event Category.
- **Values:** Reservations, check-ins, attendance rate, cancellation/no-show rate, utilization per capacity-hour, satisfaction response count/score.
- **Filters:** Property, amenity, time window, event type, resident audience segment only if approved and non-sensitive.

**Governance**

Do not infer personal interests or sensitive attributes from amenity use. Do not show named resident participation in general operational pivots.

---

## Campus Family — delegated support analytics

### FM-01 — Delegated Support & Account Task Status

**Priority:** What's Next  
**Primary personas:** Parents, guarantors and authorized supporters; family support coordinators.

**Short description**  
Provides a narrow status summary of actions and account items a supporter is explicitly authorized to view or complete.

**Long description**  
Campus Family should not become a parent-facing version of the employee analytics platform. Its pivot-style experience should be deliberately small and relationship-specific. An authorized supporter might review the status of delegated payment obligations, guarantor documents, approved move-in tasks or support requests across a defined student/lease relationship. The purpose is to make permitted tasks understandable and actionable, not to expose the resident's broader activity, service history, location, communications or unrelated financial records.

**Source data and required grain**

- Delegated relationship and permission grant, including scope, purpose, expiration and revocation state.
- Approved guarantor / co-signer workflow tasks and document statuses.
- Payment obligation references and payment processor status only where the supporter has the relevant financial authorization.
- Support requests created by or explicitly shared with the supporter.
- Lease/move-in task status where sharing is specifically authorized.

**Rows / columns / values**

- **Rows:** Student/Lease relationship → Task Category; or Obligation → Status.
- **Columns:** Status, Due Month or Task Type.
- **Values:** Open delegated tasks, completed tasks, due soon, overdue, amount due only where authorized, submitted document count, support requests awaiting response.
- **Filters:** Current authorized relationship, date range, task category, status.

**Access model**

Every row must be filtered by a current delegated grant. The resident can revoke access; revocation takes effect immediately for future requests and cached exports according to policy. Do not infer that a parent or payer automatically has access to all resident data. Avoid revealing private resident account details not specifically included in the grant.

**Demonstration narrative**

Use a synthetic relationship with a deliberately narrow scope: a guarantor can see the guarantor document task and a payment item for which the payer authorization is active, but cannot see unrelated resident service requests or academic/community information.

---

## Campus Crew — vendor and field execution analytics

### CR-01 — Vendor / Crew Work Execution Scorecard

**Priority:** Showcase B  
**Primary personas:** Vendor managers, maintenance coordinators, property operations, assigned vendors and turn crews.

**Short description**  
Compares assigned work volume, completion timeliness, SLA attainment, rework and evidence quality by vendor or crew.

**Long description**  
This pivot gives internal operations a consistent way to evaluate work execution across vendors and teams. It can compare completed jobs, overdue assignments, average time to completion, returned work, inspection pass rate and documentation completeness. It must account for differences in work type, priority and assignment complexity. A vendor should see only its own organization and assigned portfolio, not competitor data or other vendors' prices and performance.

**Source data and required grain**

- Work assignment and dispatch history.
- Work order and task status events.
- Vendor/crew organization and approved assignment scope.
- Completion evidence, checklist results, inspection outcomes and rework links.
- SLA target/policy version and work priority/category.
- Invoice/cost reference when Finance has validated the allocation.

**Rows / columns / values**

- **Internal rows:** Region → Property → Vendor → Work Category.
- **Vendor rows:** Assigned Property → Work Category → Status.
- **Columns:** Month, Priority, SLA Result or Completion Status.
- **Values:** Assigned jobs, completed jobs, overdue jobs, median completion time, SLA attainment, first-pass acceptance, rework rate, evidence completeness, cost per completed job.
- **Filters:** Assignment period, property, vendor, category, priority, SLA class, contract, job status.

**Drill-through**

Summary → assigned job list → work-order detail, completion evidence, inspection and invoice reference (separate permissions for each data class).

### CR-02 — Turn Quality, Inspections & Rework

**Priority:** Showcase B  
**Primary personas:** Turn managers, property managers, maintenance coordinators, quality inspectors and approved contractors.

**Short description**  
Tracks turn inspections, deficiencies, first-pass acceptance and rework by property, unit type, task category and vendor.

**Long description**  
This pivot focuses on quality, not merely completion speed. It helps teams identify repeat deficiencies, work packages that frequently fail inspection, and vendors or internal crews that need clearer scopes or better materials. It can connect inspection outcomes to the turn-readiness view in Campus Insights CI-07.

**Source data and required grain**

- Inspection event and checklist item fact.
- Deficiency record with category, severity, owner, created date, verified date and reopen history.
- Turn episode, work order, vendor/crew, property, unit type and work package.
- Quality acceptance and reinspection outcome.

**Rows / columns / values**

- **Rows:** Property → Inspection Category → Deficiency Type; alternatively Vendor/Crew.
- **Columns:** Month, Inspection Outcome or Severity.
- **Values:** Inspections, first-pass pass rate, deficiency count, open deficiencies, median days to close, reinspection count, rework jobs, repeat-defect rate.
- **Filters:** Inspection date, property, unit type, work package, vendor, severity, turn cohort, defect category.

**Drill-through**

Deficiency cell → authorized deficiency list → evidence and verification record. External vendors see only assigned deficiencies.

---

## Campus Connect — university and P3 partnership analytics

### CN-01 — University / P3 Commitment Scorecard

**Priority:** What's Next  
**Primary personas:** University relationship managers, P3 partners, approved university administrators and internal executives.

**Short description**  
Tracks agreed commitments, reporting obligations, service measures, milestone completion and unresolved partner actions.

**Long description**  
This pivot is a shared-outcome view, not a general Campus Apartments dashboard. It should be configurable to the scope of a particular agreement and publication audience. A university may see agreed occupancy, availability, service-level or project-readiness measures if the contract authorizes them. Internal users may see more detail, but publication to a partner should follow an explicit review and approval process.

**Source data and required grain**

- Partner agreement and obligation register.
- Commitment / milestone and due-date history.
- Approved performance measures and reporting-period snapshots.
- Service-level data and evidence references where the agreement includes them.
- University, partner organization, property, project and contract scope.
- Exception, inquiry and resolution workflow events.

**Rows / columns / values**

- **Rows:** University / Partner → Agreement → Commitment Category; or Property.
- **Columns:** Reporting Period, Due Month or Status.
- **Values:** Commitments due, completed, overdue, on-time completion %, open exceptions, inquiry turnaround time, approved service metrics, evidence completeness.
- **Filters:** Partner, agreement, covered property, commitment owner, reporting period, publication status.

**Governance and drill-through**

Partner views are contract-scoped and use approved snapshots. Draft values must not be mistaken for published reporting. Drill-through to confidential internal notes, resident data or other partner records is prohibited.

---

## Campus Capital — investment stewardship analytics

### CA-01 — Investment Performance & Reporting Snapshot

**Priority:** What's Next  
**Primary personas:** Investment managers, asset managers, finance, authorized investors, JV partners and lenders.

**Short description**  
Presents approved investment and asset performance measures by investment, legal entity, reporting period and ownership relationship.

**Long description**  
This pivot is intended for controlled investment reporting and internal portfolio oversight. It can show the connection between approved operating results, investment-level reporting measures and published partner packages. It must not calculate or publish investment returns from incomplete or non-authoritative data. Measures such as cash flow, distributions, valuation, return metrics and covenant ratios require Finance/Investments ownership, approved formulae and clear as-of dates.

**Source data and required grain**

- Investment, fund, joint-venture and legal-entity hierarchy.
- Ownership interest and effective-dated partner entitlements.
- Finance-approved investment reporting snapshot.
- Capital account balances and approved capital activity references.
- Asset / property operating performance from Campus Insights, mapped to the correct investment/entity.
- Valuation and return data only from designated authorized sources.
- Report package version, approval and publication status.

**Rows / columns / values**

- **Rows:** Fund → Investment → Legal Entity → Property/Asset (where disclosure is allowed).
- **Columns:** Reporting Period, Scenario or Measure Category.
- **Values:** Approved revenue/NOI, budget variance, capital deployed, approved distributions, approved valuation, investment return measures, covenant measure/status, reporting package completion.
- **Filters:** Fund, investment, entity, partner relationship, reporting period, publication status, valuation date, approved metric set.

**Access and calculation policy**

An investor/JV partner sees only the entity and reporting package it is entitled to. Internal users may see a broader view according to role. Return and valuation formulas must be Finance/Investments-approved. AI may explain approved measures but cannot create new financial truth or issue unapproved partner communications.

### CA-02 — Capital Activity & Obligation Calendar

**Priority:** What's Next  
**Primary personas:** Finance, investment operations, entity managers, authorized lenders and partners.

**Short description**  
Summarizes capital events, reporting deadlines, covenant and contractual obligations, and their status across authorized entities.

**Long description**  
This pivot helps teams coordinate capital-related obligations and identify upcoming or overdue deliverables. It may include capital call/distribution milestones, lender reporting dates, covenant testing, insurance/document requirements and partner reporting packages, depending on the approved scope. It is a coordination and visibility feature, not an accounting transaction engine or legal interpretation tool.

**Source data and required grain**

- Capital event and approved transaction reference.
- Fund/entity/investment hierarchy and partner entitlement.
- Covenant and obligation register, source document reference and responsible owner.
- Due dates, completed dates, evidence records and approval state.
- Reporting package and submission history.

**Rows / columns / values**

- **Rows:** Entity → Obligation Type → Responsible Team; optionally Investment.
- **Columns:** Due Month, Status or Obligation Category.
- **Values:** Obligations due, completed on time, overdue count, days to due, open exceptions, reporting package completion %, capital activity totals from approved snapshots.
- **Filters:** Entity, investment, partner, obligation owner, due period, status, obligation category.

**Governance**

Covenant status should distinguish “approaching threshold,” “requires review,” “potential exception” and “confirmed breach” as defined by the accountable Finance/Legal owners. The pivot must not make a legal determination.

---

## Campus Projects — development and capital delivery analytics

### PJ-01 — Project Cost, Commitment & Forecast

**Priority:** Showcase B  
**Primary personas:** Project managers, development executives, project controls, finance and authorized contractors.

**Short description**  
Compares approved project budget, commitments, actual costs, change requests, contingency and estimate-at-completion.

**Long description**  
This pivot provides a consistent cost-control view across projects. A project manager can see where budget has been allocated, committed and spent; which change requests are pending; and whether the projected final cost is moving beyond the approved baseline. It should preserve the difference between approved budget, proposed change, committed amount, paid/posted actual and forecast estimate.

**Source data and required grain**

- Project and phase register.
- Approved budget baseline at project × cost code × phase.
- Contract/commitment records, approved change orders and pending change requests.
- Actual cost transactions or finance-approved cost snapshots.
- Forecast / estimate-at-completion snapshots and contingency.
- Cost code, vendor/contract, property, project type and stage gate.

**Rows / columns / values**

- **Rows:** Project → Phase → Cost Code → Contract / Vendor.
- **Columns:** Period, Cost Status or Scenario.
- **Values:** Original budget, approved budget, committed amount, pending change amount, actual cost, estimate to complete, estimate at completion, variance to budget, contingency remaining, paid amount.
- **Filters:** Project, region, property, project type, phase, vendor, cost code, approval status, snapshot date.

**Drill-through**

Cost variance → commitments / change requests / actual transactions and approval evidence. Contractors see only their own contract or work package details.

### PJ-02 — Milestone, Change & Handover Readiness

**Priority:** Showcase B  
**Primary personas:** Development executives, project managers, project controls, operations acceptance teams and approved partners.

**Short description**  
Shows milestone progress, schedule variance, critical dependencies, change activity, deficiencies and readiness for operational handover.

**Long description**  
A project is not complete merely because construction activity is winding down. This pivot connects schedule status and change control to the quality of the handover package. It helps identify projects that are at risk of missing opening dates, projects with unresolved critical deficiencies, and handover packages that lack required asset information, warranties, commissioning evidence or operating documentation.

**Source data and required grain**

- Project schedule baseline and current forecast milestone history.
- Stage-gate and approval records.
- RFI, submittal, inspection, deficiency and change request records.
- Commissioning test and handover checklist/evidence.
- Asset register and operational acceptance status.
- Project-to-property mapping and leasing opening / availability milestone where approved.

**Rows / columns / values**

- **Rows:** Project → Phase → Milestone Category; alternatively Deficiency Category.
- **Columns:** Reporting Month, Milestone Status or Handover Gate.
- **Values:** Milestones due/completed/late, schedule variance days, open critical dependencies, pending change requests, approved change count/value, open deficiencies, handover completeness %, assets accepted.
- **Filters:** Project, region, project type, phase, responsible team, status, target completion window.

**Drill-through**

Schedule variance → milestone history and dependency records; handover readiness → missing checklist items and evidence; opening readiness → approved handoff to Campus Insights / Leasing.

---

## Campus Talent — workforce capability analytics

### TA-01 — Role Readiness & Learning Completion

**Priority:** What's Next  
**Primary personas:** HR, learning administrators, managers, trainers and employees.

**Short description**  
Tracks onboarding milestones, role-specific learning, required certifications and aggregate readiness status by role and property.

**Long description**  
This pivot helps HR and operations understand whether teams have the required preparation for their assigned work. It can compare completion of onboarding steps and required training by role family, property and cohort. Employee-facing views should show the individual's own progress. Manager views should be scoped to direct reports or authorized teams. Executive views should use aggregate counts and avoid small-cell disclosure.

**Source data and required grain**

- HRIS reference for employee status, role and effective-dated assignment.
- Onboarding path and task completion.
- LMS course completion and certification evidence.
- Role-to-requirement / competency mapping.
- Campus Talent knowledge or practical readiness verification, where established.

**Rows / columns / values**

- **Rows:** Region → Property → Role Family → Learning Path.
- **Columns:** Cohort Month, Requirement Status or Learning Category.
- **Values:** Assigned employees (authorized aggregate), tasks complete, completion %, certifications current/expiring/expired, days to role readiness, overdue required learning.
- **Filters:** Role family, property, manager scope, onboarding cohort, requirement, due date, employment status as permitted.

**Governance**

No automated employment decisions, sensitive-attribute inference, or generalized employee ranking. HR and managers remain accountable for employment and performance decisions.

### TA-02 — Staffing Coverage & Seasonal Readiness

**Priority:** What's Next  
**Primary personas:** COO, regional operations, property managers, HR and workforce planners.

**Short description**  
Compares planned staffing coverage with operational demand and seasonal requirements by property, role, shift and time window.

**Long description**  
This pivot supports staffing preparation for leasing season, move-in, turn periods and other predictable peaks. It can show planned hours, filled shifts, open coverage, role qualification and demand indicators such as work orders or resident service requests. It should be used to plan coverage, not to score individual employees.

**Source data and required grain**

- Workforce schedule and shift assignment.
- Approved staffing plan and role requirements.
- HRIS/role data at permitted grain.
- Campus Talent readiness and certification status.
- Property operating calendar and workload demand indicators.

**Rows / columns / values**

- **Rows:** Region → Property → Role Family.
- **Columns:** Week → Shift; or Season / Operating Event.
- **Values:** Planned hours, scheduled hours, open shifts, coverage gap hours, qualified coverage %, workload per planned hour (aggregate and carefully interpreted).
- **Filters:** Property, region, role, week, shift, peak period, qualification requirement.

---

## Campus Marketplace — service and commerce analytics

### MP-01 — Booking, Fulfilment & Service Economics

**Priority:** What's Next  
**Primary personas:** Marketplace operators, finance, category managers, resident experience teams and approved providers.

**Short description**  
Summarizes bookings and orders from creation through fulfilment, cancellation, refund and net contribution.

**Long description**  
This pivot provides operational and economic visibility into approved services. It can identify which categories are used, where fulfilment delays occur, how often bookings are cancelled or refunded, and what contribution remains after approved costs and fees. Net contribution must use an explicit merchant/referral model and reconciled financial data; gross booking value is not revenue by default.

**Source data and required grain**

- Listing/catalog and provider reference.
- Booking/order event history.
- Fulfilment status, scheduled/actual service timestamps and cancellation reason.
- Payment processor references, settlement, refund and dispute status.
- Fees, commission, provider payout and support cost according to the approved commercial model.
- Property, service category and customer/resident reference with privacy controls.

**Rows / columns / values**

- **Rows:** Service Category → Provider → Property.
- **Columns:** Month, Fulfilment Status or Booking Channel.
- **Values:** Bookings, fulfilled bookings, cancellation rate, refund rate, median fulfilment time, gross booking value, approved platform fee, payout, support cost, net contribution.
- **Filters:** Date, property, category, provider, booking status, merchant model, channel, settlement status.

**Governance**

Make the merchant of record, payment responsibilities, refund owner and accounting treatment explicit before exposing financial measures. Providers see only their own transactions and approved benchmarks.

### MP-02 — Provider Quality & Resident Demand

**Priority:** What's Next  
**Primary personas:** Marketplace category managers, provider managers, resident experience and approved providers.

**Short description**  
Compares demand, fulfilment reliability, feedback and repeat use across categories and providers.

**Long description**  
This pivot helps determine which services meet resident needs and which providers consistently fulfil their obligations. It should balance demand and quality rather than simply ranking providers by sales. Reviews and feedback must be moderated and presented with sample counts; low-volume ratings should not be treated as stable performance evidence.

**Source data and required grain**

- Catalog impressions or discovery events, where collected appropriately.
- Booking and fulfilment records.
- Structured reviews and satisfaction responses.
- Provider credential / approval status and service area.
- Repeat booking indicator and support/dispute events.

**Rows / columns / values**

- **Rows:** Category → Provider → Property/Service Area.
- **Columns:** Month, Service Type or Provider Approval Status.
- **Values:** Bookings, fulfilment %, repeat booking %, cancellation %, dispute rate, average rating, response count, median provider response time.
- **Filters:** Date, service category, property, provider status, service area, minimum review count.

---

## Campus Safety — prevention and corrective-action analytics

### SA-01 — Safety Trends & Corrective Action

**Priority:** What's Next  
**Primary personas:** Designated safety leads, risk/legal, property operations, facilities and authorized university partners.

**Short description**  
Provides privacy-protected aggregate views of reported hazard categories, routing milestones, corrective actions and repeat patterns.

**Long description**  
This pivot supports prevention and organizational learning. It should focus on categories of reported conditions, acknowledgement and routing quality, corrective-action completion, repeat hazards and preparedness activity. It must not become a named-person risk score, a general surveillance tool or a replacement for emergency response. Case details remain restricted to people with an approved role and purpose. Aggregated trends should distinguish report volume from underlying incidence and account for changes in reporting access or awareness.

**Source data and required grain**

- Non-emergency report and case metadata.
- Approved incident category and location zone, with exact location hidden or generalized as appropriate.
- Assignment, acknowledgement, routing and resolution milestones.
- Corrective action, owner, due date and verified closure.
- Drill / preparedness events and completion.
- After-action review outcomes and hazard recurrence links.

**Rows / columns / values**

- **Rows:** Region → Property → Hazard Category; alternatively Corrective Action Type.
- **Columns:** Month, Response Milestone or Corrective Action Status.
- **Values:** Reports received, routed within target, acknowledgement time, corrective actions opened/closed, overdue actions, days to verified closure, repeat hazard count, drills completed.
- **Filters:** Reporting period, property, hazard category, response protocol, corrective action owner, status.

**Privacy and safety guardrails**

- Use only approved non-emergency and preparedness datasets for general pivots.
- Apply suppression and location generalization to reduce re-identification risk.
- Never create dangerousness predictions about named individuals.
- Never use pivots to suppress, de-prioritize or automatically dispatch an emergency report.
- Do not expose case narratives or personally identifiable details in broad reporting.
- Campus Safety does not replace 911, emergency dispatch, law enforcement, fire/EMS, alarms, access-control systems or established responders.
- Any urgent-response workflow requires a validated 24/7 operating model, escalation runbooks, fallback channels and tested communications.

---

# 6. How the 27 Pivots Fit Together

The showcase value increases when a user can move between related pivots instead of treating each as an isolated report. The following cross-pivot journeys demonstrate the connected Campus One proposition.

## 6.1 Financial performance investigation

1. Open **CI-01 Portfolio Operating Performance** and identify a property with declining NOI margin.
2. Move Expense Category to columns and use **CI-08 Operating Expense Driver Analysis** to isolate the expense increase.
3. Open **CI-05 Maintenance Cost, Volume & SLA** to determine whether work-order demand, repeat work or vendor costs changed.
4. Use **CR-01 Vendor / Crew Work Execution Scorecard** to examine authorized supplier execution.
5. Use InsightCharts to visualize the trend and Winston to summarize the evidence and propose a human-reviewed next step.

## 6.2 Leasing performance investigation

1. Start with **CI-02 Leasing Funnel & Conversion** to locate a property or region with weak lease conversion.
2. Open **CL-01 Lead Source & Funnel Yield** to compare channel quality.
3. Open **CL-02 Tour-to-Lease Conversion & Availability** to examine tour outcomes and inventory fit.
4. Open **CI-07 Turn / Make-Ready Readiness** to determine whether units were not ready when prospects needed them.
5. Return to **CI-06 Occupancy, Leasing Pace & Revenue Outlook** to understand the potential operating impact.

## 6.3 Capital project to operating performance

1. Use **CA-01 Investment Performance & Reporting Snapshot** for the approved investment context.
2. Use **PJ-01 Project Cost, Commitment & Forecast** to review capital deployment and projected cost.
3. Use **PJ-02 Milestone, Change & Handover Readiness** to understand delivery risk.
4. After approved handover, review **CI-01 Portfolio Operating Performance**, **CI-06 Occupancy, Leasing Pace & Revenue Outlook** and **CI-05 Maintenance Cost, Volume & SLA** to measure operating outcomes.
5. Use **CN-01 University / P3 Commitment Scorecard** to review only the shared obligations and outcomes covered by the relevant agreement.

## 6.4 Workforce readiness to resident service

1. Use **TA-01 Role Readiness & Learning Completion** and **TA-02 Staffing Coverage & Seasonal Readiness** to assess aggregate readiness.
2. Review **CI-05 Maintenance Cost, Volume & SLA** and **LV-01 Maintenance Service Experience** to assess service outcomes.
3. Use **CR-01 Vendor / Crew Work Execution Scorecard** where external crews perform the work.
4. Use **CI-09 Resident Service & Experience Trends** to connect service quality with feedback while retaining privacy protections.

## 6.5 Marketplace service quality

1. Start with **MP-01 Booking, Fulfilment & Service Economics** to understand category performance.
2. Use **MP-02 Provider Quality & Resident Demand** to compare service quality and demand.
3. Where a physical service requires field execution, connect the authorized work to Campus Crew.
4. Show the resident only their own booking and approved status in Campus Living or Campus Marketplace.
5. Measure overall resident experience and net contribution in Campus Insights after Finance validation.

---


# 7. DataScope Analytical Toolbox — Design Recommendations

## 7.1 A family of tools behind one exploration experience

DataScope should not present users with a long, undifferentiated list of chart types. It should organize tools around the analytical job the user is trying to complete. The initial home should be question-led, with a catalogue of available tools for experienced analysts.

Recommended entry paths:

| User intent | Recommended DataScope tool family | Typical question |
|---|---|---|
| Summarize across categories | Pivot and cross-tabulation | How does NOI, occupancy or work volume vary by property and period? |
| Understand a group over time | Cohort and lifecycle analysis | What happens to residents, leases, vendors or projects that started in the same period? |
| Find meaningful groups | Segmentation and profiling | Which properties, leads, residents or work orders share a useful pattern? |
| Compare performance | Comparative and benchmark analysis | Which properties are ahead or behind comparable peers? |
| Explain a change | Variance bridge and contribution analysis | What drove the change from budget to actual or prior forecast to current forecast? |
| Understand progression | Funnel and journey analysis | Where are prospects, work orders or projects getting stuck? |
| Understand movement over time | Time-series, pacing and seasonality | Is leasing pace on track relative to the academic calendar? |
| Understand spread and risk | Distribution and statistical profiling | Is the average hiding a long tail of slow turns or unresolved requests? |
| Explore relationships | Correlation and driver exploration | Which measurable conditions move with a cost or service outcome? |
| Understand location | Geospatial and spatial analysis | Where are recurring maintenance, safety or readiness issues concentrated? |
| Test assumptions | Scenario and sensitivity analysis | What happens if occupancy, rent, payroll or costs change? |
| Estimate what may happen | Forecasting and simulation | What is the plausible range of future occupancy, cost or readiness? |
| Detect unusual behavior | Anomaly and exception investigation | Which metrics or entities have departed from their expected pattern? |
| Trace sequences | Process-flow and Sankey analysis | What paths do leads, work orders or project changes take? |
| Balance work and resources | Capacity and resource analysis | Do we have sufficient staff, vendors, materials and time for the upcoming turn? |
| Monitor outcomes | KPI scorecards, trees and goal tracking | Which goals are on track, and which component measures explain the status? |
| Learn from feedback | Qualitative theme and feedback analysis | What topics recur in approved resident or partner feedback? |

The tool picker should recommend a method based on the selected dataset, the user's question and the available fields. It should explain why a method is suitable, what it can and cannot show, and whether the required data is available. It should never silently substitute a weaker analysis while preserving the impression that the original question was answered.

## 7.2 Shared interaction model

Every tool should follow a common interaction grammar so users do not have to relearn navigation and evidence handling.

1. **Choose the question or starting point.** Begin from a natural-language question, a curated analysis, an InsightCharts visualization, a Mycroft finding, a dataset or a saved view.
2. **Confirm scope.** Show app, property/portfolio/entity/project/organization scope, period, population and permission context before computing.
3. **Select the method.** Use an appropriate tool with visible defaults. For advanced users, allow switching methods while preserving compatible dimensions, measures and filters.
4. **Inspect definitions.** Every measure exposes its definition, numerator/denominator where relevant, aggregation behavior, time basis, units, owner, version and freshness.
5. **Refine interactively.** Filters, selections, brushing, sorting, grouping and comparison should update the analysis without losing its provenance.
6. **Move between summary and evidence.** A user can drill down within an aggregate, drill through to authorized records, or navigate to the owning workflow. These are distinct operations and require separate authorization.
7. **Explain and act.** Winston can summarize evidence and prepare a next step. It cannot create authority or independently change consequential records.
8. **Save and reuse.** Save the analysis definition, not a hidden copy of data. A recipient must resolve the view using their own access rights.

All views should display dataset refresh time, source status, applied filters, selected measure definitions, comparison baseline, analysis version and relevant limitations. Tool-specific assumptions—cohort anchor, forecast horizon, peer group, statistical method or scenario inputs—must remain visible and export with the analysis.

## 7.3 Tool 1 — Pivot tables and cross-tabulation

**Purpose.** Summarize a population across one or more dimensions, with measures in the cells. This remains the foundational self-service tool and the first major DataScope release.

**Recommended design.** Retain the familiar field-well metaphor: rows, columns, values and filters. Add a searchable semantic field catalogue grouped by business concept. Support nested hierarchies, expand/collapse, subtotals, grand totals, sorting, conditional formatting, period comparisons, percentage-of-total, rank, running totals and supported derived measures. Provide a compact matrix mode and a chart-linked mode. Users should be able to change a row dimension into a filter or move a period from columns to a slicer without rebuilding the view.

**Analytical contract.** Dataset grain must be explicit, and measures must declare whether they are additive, semi-additive or non-additive. Ratios such as NOI margin and occupancy must be recomputed from approved numerators and denominators, not averaged naïvely. Balances require snapshot semantics. Distinct entities require correct deduplication. Invalid dimension/measure combinations must be rejected with a plain-language explanation.

**Interaction and evidence.** Selecting a cell opens a context panel that shows the dimension values, effective filters, measure formula, contribution count where safe, source freshness and available drill-down/drill-through actions. Drill-through resolves an authorized detail query; it must not expose a hidden list of source IDs in the browser. Users can pivot to a cohort, comparison or chart analysis while preserving compatible filters.

**Best initial use cases.** Portfolio operating performance, leasing funnel by property/source, collections by aging band, budget vs actual by account, maintenance by category/vendor, project cost by phase, staffing by role/property, marketplace fulfilment and safety corrective actions. The existing 27 showcase specifications remain the starting catalogue.

**Release recommendation.** MVP / first release. It validates the semantic layer and creates the interaction foundation for all other tools.

## 7.4 Tool 2 — Cohort and lifecycle analysis

**Purpose.** Compare groups that entered a lifecycle or process at the same anchor point and observe their outcomes over elapsed time. Cohort analysis is different from simply filtering by calendar month: it aligns groups by a meaningful start event.

**Recommended design.** Provide a cohort heatmap with cohort rows and relative periods as columns, plus retention/conversion curves and a detail table. Let the user select a cohort anchor such as lease execution, move-in date, application start, first payment obligation, first maintenance request, vendor onboarding, employee start date or project kickoff. The interface must label the cohort rule and the elapsed-time basis clearly.

**Data and calculations.** Use a stable entity key and an event history with event type, event time, effective time and source provenance. A resident renewal cohort might calculate the percentage of eligible leases renewed at 30/60/90/120 days before expiration. A collections cohort might measure the share of balances recovered at 7/30/60 days after becoming delinquent. An employee cohort might measure role readiness at 30/60/90 days after start. Use eligible population as the denominator for each relative period, and handle right-censoring: newer cohorts have not had the same observation window as older cohorts.

**Interactions.** Click a heatmap cell to inspect the included cohort definition, numerator, denominator and permitted records. Toggle between count, rate and cumulative outcome. Compare cohorts by property type, market, lease type or other approved dimension. Offer survival-style curves only when event timing and censoring rules are robust; name the method and avoid implying a causal effect.

**Campus One applications.** Campus Insights (renewal, collections, lead cohorts), Campus Leasing (lead-to-lease cohorts), Campus Living (resident service repeat patterns), Campus Crew (vendor onboarding and rework cohorts), Campus Talent (new-hire readiness), Campus Marketplace (repeat purchase/booking cohorts), Campus Projects (project start-to-milestone cohorts).

**Guardrails.** Do not use cohort comparisons to infer sensitive personal characteristics. Suppress small cohorts; prevent overlapping or changing eligibility definitions from being compared without an explicit warning. Cohort membership should be reproducible as of the analysis snapshot.

**Release recommendation.** Early expansion after pivots, beginning with leasing and renewal lifecycle cohorts where events and dates are sufficiently reliable.

## 7.5 Tool 3 — Segmentation and population profiling

**Purpose.** Divide a population into interpretable groups so users can understand mix, differences and operational needs. Segmentation answers “what kinds of entities do we have?” rather than “what happened to a group over elapsed time?”

**Recommended design.** Offer rule-based segmentation first. Users choose a population, select approved attributes, define readable conditions and preview group sizes before running. Provide a segment profile card, distribution chart, comparison table and optional two-dimensional segment matrix. Examples include property profiles by size/age/market, leads by source and engagement state, work orders by type/priority/asset, projects by phase/risk profile, and providers by category/fulfilment quality.

**Data and calculations.** Support explicit, deterministic segment definitions such as “properties with more than 500 beds and occupancy below the portfolio threshold” or “work orders with priority high and age greater than the SLA.” Each segment definition needs stable ID, version, inclusion rules, time basis, owner and effective period. Report segment size, share of population, key measure distributions and changes over time. Where users need quantiles or bands, expose the cut points and preserve them in the saved analysis.

**Interactions.** Let users compare segment profiles, include/exclude groups, rename display labels without changing the underlying rule, inspect overlaps and identify records eligible for an authorized workflow. Make overlap behavior explicit: mutually exclusive segments and overlapping tags are different models. Allow a segment to become a reusable audience or monitoring scope only after an authorized owner approves it.

**Campus One applications.** Property/asset archetypes in Campus Insights; lead profiles in Campus Leasing; service-request types in Campus Living; vendor capability profiles in Campus Crew; partner profiles in Campus Connect; investment/project portfolios in Campus Capital and Projects; training/readiness groups in Campus Talent; service-category demand in Marketplace; hazard categories in Campus Safety.

**Guardrails.** Do not offer unconstrained personal profiling or segments based on protected/sensitive attributes. Do not let external users infer another organization's membership. Small-group suppression and scope enforcement apply before counts are displayed.

**Release recommendation.** Early/medium. Rule-based grouping is practical; unsupervised clustering should be a later, separately governed capability.

## 7.6 Tool 4 — Comparative analysis and peer benchmarking

**Purpose.** Compare entities, teams, periods or portfolios on a like-for-like basis, and determine which differences are meaningful enough to investigate.

**Recommended design.** Provide a comparison workspace with selectable entities, peer-group builder, normalized measures, indexed trends, ranking table and small multiples. A user should be able to compare actual-to-budget, current-to-prior-period, property-to-property, region-to-region, vendor-to-vendor or project-to-project. Let the user choose raw totals, per-bed/per-unit/per-occupied-bed rates, percentages, indexed values or a standardized time basis. Show the peer definition prominently.

**Data and calculations.** Require comparable period definitions and normalization choices. Property comparisons may need bed count, unit mix, age, market, lease type and operating model. Financial comparisons must use consistent account mappings and accounting periods. Use weighted portfolio totals where the business definition requires them; do not compare unweighted averages with portfolio-weighted results without labeling. For external benchmarks, store source, collection date, sample, methodology, coverage and licensing rights.

**Interactions.** A user selects a focal entity and peer group, chooses measures, applies a period alignment, then views rank, gap, trend and variance. Provide “why is this not comparable?” warnings where source coverage, operating status or property mix differs. Users can pin a group as a reusable comparison set, subject to ownership and scope policy.

**Campus One applications.** Campus Insights portfolio/region/property performance; Campus Capital investment comparisons; Campus Projects cost and schedule comparisons; Campus Talent role coverage across properties; Campus Crew supplier execution; Campus Marketplace provider quality; Campus Safety preparedness by property. External Campus Connect and Capital comparisons must be constrained to approved agreement or entity groups.

**Guardrails.** Benchmarking must not imply that peers are equivalent merely because they share a label. Show cohort construction and exclusions. Do not expose named peer performance to external parties unless disclosure is authorized.

**Release recommendation.** Early. Prior-period and budget comparisons first; matched peer benchmarking when data coverage and property attributes are trustworthy.

## 7.7 Tool 5 — Variance bridge and waterfall analysis

**Purpose.** Explain how a starting value changed into an ending value through positive and negative contributions. It is especially useful for financial performance, project cost and forecast revisions.

**Recommended design.** Show the opening value, ordered drivers, subtotals and closing value in a waterfall. Include a driver table with amount, direction, percentage of net/gross variance, source and confidence. Allow users to change the base (budget, prior year, prior forecast, underwriting) and the ending point (actual, current forecast, latest estimate). Provide drill-to-account/property/period and a reconciliation indicator showing whether the bridge sums to the total difference.

**Data and calculations.** Variance contributors must reconcile to a stable measure and period. For financial bridges, use approved account mapping and sign conventions; separate volume, rate, mix, timing, accrual, reclassification and one-time effects where data supports the decomposition. For project cost, separate approved change, pending change, committed cost, actual cost and estimate-to-complete. Bridge ordering and classification should be rule-driven and versioned.

**Interactions.** Select a bar to open a contributing cross-tab or detail list; toggle between dollar and percentage contribution; group smaller items into “Other” only with a threshold and transparent rule; compare property and portfolio bridges. A “reconcile bridge” action should identify missing or double-counted contributors rather than silently forcing the total to balance.

**Campus One applications.** Campus Insights budget/actual/forecast NOI and expense analysis; Campus Capital investment performance; Campus Projects budget-to-forecast-at-completion; Campus Marketplace gross-to-net contribution; Campus Talent labor cost changes.

**Guardrails.** A bridge is explanatory only to the extent the component classification is complete. Unreconciled or residual variance must remain visible. Do not label an inferred driver as a confirmed cause.

**Release recommendation.** Early after semantic measures and accounting mappings are validated. High demonstration value.

## 7.8 Tool 6 — Funnel and journey conversion analysis

**Purpose.** Measure progression through an ordered journey, identify drop-off, understand time between stages and compare conversion by a valid entry population.

**Recommended design.** Offer a funnel chart, stage conversion table, time-to-next-stage distribution and journey detail. Users can choose the entry event, stage sequence, completion event, eligible population and observation window. Support fixed-window and rolling-window conversion with clear labels. Allow a stage transition matrix when users can skip or repeat steps.

**Data and calculations.** Each journey requires an entity/case key, event type, event timestamp, stage ordering, source system, status and valid transition rules. Leasing funnel examples: inquiry → contact → tour → application → approval → executed lease. Work execution examples: opened → triaged → assigned → in progress → completed → inspected/verified. Project examples: submitted → reviewed → approved → procured → completed → handed over. Calculate conversion using unique entities, not raw event counts. Define treatment of reopened, cancelled, duplicate and out-of-order events.

**Interactions.** Click a stage to inspect eligible cases and time in stage; click a transition to reveal where exits, delays or loops occur. Compare funnels by source, property, lease type, work category, vendor or project type. Add elapsed-time bands and service-level thresholds. Let the user open a saved segment of stuck cases only through a permissioned workflow.

**Campus One applications.** Campus Leasing (primary), Campus Living service lifecycle, Campus Crew execution, Campus Projects stage gates, Campus Capital report approval/publication, Campus Talent onboarding and Campus Marketplace booking-to-fulfilment.

**Guardrails.** The denominator and observation window must be visible. A lower conversion rate can reflect different mix or a shorter follow-up window. Do not compare raw conversion across differently aged populations without adjustment or warning.

**Release recommendation.** Early. Leasing and work-order journeys are strong initial demonstrations.

## 7.9 Tool 7 — Time-series, pacing and seasonality analysis

**Purpose.** Show how a measure changes over time, whether it is on pace against a target or reference curve, and whether a pattern repeats by season or operating cycle.

**Recommended design.** Use line charts for trends, cumulative pace curves for leasing/turn progress, area charts for mix over time, calendar heatmaps for daily patterns, and small multiples for property-by-property trends. Provide date grain (day/week/month/fiscal period/academic term), rolling average, target/budget overlay, prior-year or prior-term comparison, annotations and forecast bands when supported.

**Data and calculations.** Every measure needs an explicit time basis: event date, accounting/posting date, effective date, snapshot date or due date. Cumulative metrics must deduplicate events and define late-arriving changes. Seasonal alignment should be by relevant business calendar (academic term, lease cycle, fiscal calendar), not merely calendar date. Show missing periods and partial-period caveats.

**Interactions.** Brush or zoom into a period, select a point to open source evidence, switch between absolute and indexed values, align prior-year periods, compare pace against a target curve and add milestone annotations. Preserve the selected range when changing to a pivot or variance bridge.

**Campus One applications.** All 11 apps can use time-series analysis: leasing pace, occupancy, collections, work-order aging, resident service demand, vendor SLA, partnership commitments, investment metrics, project progress, training coverage, bookings and safety corrective actions.

**Guardrails.** Do not draw through missing data as if it were observed. Distinguish zero from unknown. Show time zone, academic/fiscal calendar and partial-period status where relevant.

**Release recommendation.** MVP alongside pivots. It is a core building block for almost every other tool.

## 7.10 Tool 8 — Distribution and statistical profiling

**Purpose.** Reveal spread, skew, tails, outliers and variability that summary averages conceal.

**Recommended design.** Support histogram, box plot, percentile bands, violin/density plot where appropriate, and summary statistics. A simple default should show median, mean, interquartile range, p90/p95 and sample size. Provide a table of the selected population with distribution bins and an explanation of how outliers are treated.

**Data and calculations.** The data grain and unit must be explicit. Examples include days-to-ready, work-order resolution time, lead response time, project delay days, invoice processing time, vendor rework rate and resident service wait. Use robust statistics for skewed operational durations. Exclude or separately label open/in-progress records rather than treating them as completed duration. Distinguish a percentile from a confidence interval.

**Interactions.** Filter the population, compare distributions across groups, select a bin or percentile range and open authorized records. Toggle mean/median, inclusive/exclusive thresholds and completed/open cases. Allow a user to compare “typical” performance and tail risk side by side.

**Campus One applications.** Campus Insights (expense/turn/service distributions), Campus Crew (vendor response and rework), Campus Projects (delay/cost distributions), Campus Talent (training time and staffing coverage), Campus Marketplace (fulfilment duration) and Campus Safety (time to corrective action, where appropriate).

**Guardrails.** Avoid exposing small groups or extreme records where they can identify a person. A statistically unusual value is not necessarily an error; retain review status and source evidence. Use a documented outlier policy and make it visible.

**Release recommendation.** Early/medium, following reliable event timestamp and duration definitions.

## 7.11 Tool 9 — Correlation and relationship exploration

**Purpose.** Help analysts explore whether two or more measurable variables move together, and identify relationships worth investigating.

**Recommended design.** Provide scatter plots with selectable axes, point sizing/grouping, trend overlays, correlation coefficients, sample count and optional lagged comparisons. Offer a relationship matrix for a small set of approved measures. Users should be able to inspect the underlying population, filter out known confounders, compare segments and save a candidate relationship for formal validation.

**Data and calculations.** Support appropriate statistics such as Pearson or Spearman correlation only where assumptions and data type fit. Show missing-value treatment, sample size, date window, aggregation grain and whether the analysis is cross-sectional or time-series. Consider lagged relationships for operational patterns, but do not present a lag as evidence of causality. High-cardinality or sensitive individual-level relationships should not be available by default.

**Interactions.** Brush a cluster of points, label only permitted entities, filter by property/market/period, inspect residuals and open a linked comparative or cohort analysis. Winston can suggest candidate variables from the semantic catalogue but must disclose that the result is exploratory.

**Campus One applications.** Campus Insights (occupancy vs expense, leasing pace vs staffing, maintenance age vs cost), Campus Projects (change count vs delay), Campus Crew (assignment load vs completion quality), Campus Marketplace (availability vs fulfilment), Campus Talent (training currency vs workflow quality at properly aggregated levels).

**Guardrails.** Correlation is not causation. Do not infer individual employee performance or resident risk from uncontrolled correlations. Any operational model that uses a relationship for prediction requires separate feature review, fairness/privacy assessment, validation, drift monitoring and owner approval.

**Release recommendation.** Medium. Useful for trained analysts; not a default tool for casual users.

## 7.12 Tool 10 — Contribution and mix analysis

**Purpose.** Understand which components make up a total and how that composition changes. This is related to a pivot but optimized for share, contribution and composition questions.

**Recommended design.** Combine 100% stacked bars, treemaps, Pareto charts and ranked contribution tables. Let the user view absolute amount, share of total, change in share and contribution to change. A Pareto mode should show cumulative contribution and the threshold used (for example, the smallest set of categories explaining 80% of the selected total).

**Data and calculations.** Require a stable category hierarchy and a fully defined denominator. For revenue and expense, identify whether categories are mutually exclusive and collectively exhaustive. For project changes or work-order drivers, separate “unknown/unclassified” and do not quietly omit it. Contribution to change must be calculated from aligned baseline and end periods, not from current-period share alone.

**Interactions.** Select a category to filter the rest of the analysis; expand a category hierarchy; compare mix across periods or entities; open a bridge to show contribution to net change; and drill to the underlying approved records.

**Campus One applications.** Campus Insights account/expense and revenue mix; Campus Leasing lead-source mix; Campus Living service category mix; Campus Crew work-category and vendor mix; Campus Projects change-order mix; Campus Marketplace service/category mix; Campus Safety hazard and corrective-action category mix.

**Guardrails.** Denominators, excluded categories and unclassified share remain visible. Treemaps should not be used for precise value comparison where labels/areas become too dense.

**Release recommendation.** Early. Can reuse pivot result sets and existing chart components.

## 7.13 Tool 11 — Geospatial and spatial analysis

**Purpose.** Examine how operating patterns vary by physical location and spatial relationship. In Campus One, location analysis should be property-aware and focused on actionable geography, not decorative maps.

**Recommended design.** Provide property/portfolio maps, site/building/floor overlays where approved, choropleth or proportional symbols for aggregated measures, and hotspot views for repeat events. Support a map/table split so users can compare locations and values. Use clustering at broad scale and floor-plan or asset-location overlays only where source coordinates are accurate and access is appropriate.

**Data and calculations.** Geocode properties through an approved reference table. For interior maps, use governed building/floor/unit/asset location IDs rather than arbitrary user coordinates. Spatial joins and distance calculations must be server-side and versioned. A heatmap should state the denominator and smoothing/binning method.

**Interactions.** Select a region/property, filter the linked charts and table, compare nearby properties where a valid peer set exists, and open the relevant authorized work, project or incident case. A time slider can show how a hotspot evolved. External users see only locations within their assignment or agreement.

**Campus One applications.** Campus Insights (portfolio property distribution), Campus Crew and Campus Living (maintenance/turn hotspots), Campus Projects (site progress), Campus Connect (approved partner geography), Campus Safety (preparedness and hazard patterns with strict controls), Campus Marketplace (service availability by location).

**Guardrails.** Exact resident locations, room-level activity, incident details and other sensitive spatial signals must not be exposed through aggregated maps. Apply minimum-cell thresholds, coarse geographic bins and role-specific suppression. Avoid displaying exact incident points to broad audiences.

**Release recommendation.** Medium. Begin with property-level aggregation; interior maps only after facility data and access controls are validated.

## 7.14 Tool 12 — Scenario and sensitivity analysis

**Purpose.** Let an authorized user change assumptions and understand the mathematical effect on a modelled outcome. This is a controlled “what if” tool, not a mechanism for changing actual books, pricing or operating records.

**Recommended design.** Provide a scenario workspace with baseline, named scenario copies, assumption panels, sensitivity sliders or bounded inputs, output cards, comparison table and tornado chart. Show which assumptions are editable, which are fixed, which are inherited and who approved the model. Support side-by-side scenarios and save/share with explicit scenario labels.

**Data and calculations.** Scenario models must be defined by domain owners, with versioned formulas and permitted input ranges. Examples: occupancy, rent, concessions and expense assumptions feeding a property forecast; project delay and change-order assumptions feeding forecast-at-completion; staffing coverage and vendor capacity feeding service-level expectations. A user should see formula relationships and unit consistency. Store scenario outputs separately from actuals and forecasts; never write scenario values back to an authoritative source automatically.

**Interactions.** Change an input, recompute, compare with baseline, open key driver details and create a draft decision brief. Include reset-to-baseline and validation messages. A scenario can be promoted to an approved forecast only through the existing finance/project governance workflow and approval roles.

**Campus One applications.** Campus Insights (portfolio/property operating plans), Campus Capital (investment sensitivity), Campus Projects (cost/schedule alternatives), Campus Talent (capacity planning), Campus Marketplace (service economics) and Campus Connect (contracted service-level options).

**Guardrails.** Display assumptions, ownership, version, date, units and uncertainty. Scenario outputs are not predictions unless a forecast model is explicitly invoked. Prevent unapproved pricing, screening, payment, investment or employment actions.

**Release recommendation.** Medium/advanced. Begin with transparent deterministic models for finance and project controls.

## 7.15 Tool 13 — Forecasting and simulation

**Purpose.** Estimate a future range or distribution of outcomes from historical patterns, current state and approved assumptions. Forecasting is distinct from scenario analysis: a scenario asks “what if these inputs change?”; a forecast asks “what may happen given the evidence and model?”

**Recommended design.** Show actuals, forecast, prediction interval, baseline and model version on the same time axis. Include forecast accuracy history, backtesting results, horizon, data cut-off and confidence/uncertainty explanation. Offer simple baseline models first (seasonal naïve, moving average, trend/seasonal decomposition) and only add more complex models when they demonstrate out-of-sample improvement. Simulation may sample uncertainty or resource constraints, but inputs and distributions must be explicit.

**Data and calculations.** Each forecast needs a target measure, grain, horizon, training window, data cut-off, features, model version, backtest method, error metrics and fallback rule. Student housing requires academic-term and lease-cycle calendars, not only calendar seasonality. Sparse or newly opened properties may need a pooled or rule-based baseline rather than an overfit local model. Forecast at property/portfolio level may require reconciliation so child forecasts and portfolio totals are consistent.

**Interactions.** Toggle history/forecast, select horizon, compare model versions, inspect backtest error, explore approved scenarios and decompose drivers where valid. A user can save a forecast snapshot for a decision pack, but should not overwrite an approved finance forecast without workflow approval.

**Campus One applications.** Campus Insights (leasing, occupancy, revenue, expense and collections outlook), Campus Projects (cost and milestone outlook), Campus Crew (turn workload), Campus Talent (seasonal coverage), Campus Marketplace (demand/fulfilment) and Campus Safety (preparedness workload, not incident prediction about individuals).

**Guardrails.** Show a range, not false precision. Monitor drift, calibration and segment-level error. Clearly distinguish model estimates from management assumptions. Do not predict sensitive individual behavior or automate consequential decisions from a model score.

**Release recommendation.** Advanced. Requires sufficient clean history, baseline comparison and named model owners.

## 7.16 Tool 14 — Anomaly, exception and driver investigation

**Purpose.** Identify unusual or threshold-breaching patterns and help users investigate potential contributors. The tool should support both deterministic rule exceptions and statistical anomaly candidates, while making their different meanings explicit.

**Recommended design.** Provide an exception queue with severity, affected entity, measure, expected range, observed value, time window, rule/model version, freshness and owner. Clicking an exception opens an investigation canvas: trend, peer comparison, variance bridge, distribution and contributing-dimension breakdown. Users can acknowledge, assign, suppress with reason, create a work item or mark as data quality issue.

**Data and calculations.** Begin with deterministic thresholds, control limits, rate-of-change, peer deviation and stale-data rules. Statistical anomaly detection may use robust z-scores, seasonal residuals or peer-relative outlier methods, but each rule must disclose its baseline and minimum sample. Distinguish unusual value, configured threshold breach, data quality anomaly and confirmed operational issue. Maintain an event lifecycle with deduplication, cooldown, recurrence and resolution.

**Interactions.** The user can compare current to baseline, slice by property/category/vendor/period, see the strongest associated contributors and open source evidence. Winston can draft an investigation summary with observed facts and hypotheses separated. Mycroft owns recurring monitoring and finding lifecycle; DataScope provides the interactive analysis surface.

**Campus One applications.** Campus Insights across financial/operational KPIs; Campus Capital covenant/reporting exceptions; Campus Projects cost/schedule changes; Campus Talent credential/readiness exceptions; Campus Marketplace fulfilment/settlement exceptions; Campus Safety corrective-action and preparedness exceptions.

**Guardrails.** Do not call an anomaly a root cause. Human owners validate operational interpretation. Avoid alerting on sensitive individual-level patterns; use approved aggregates and fair, purpose-limited criteria. Data outages must not be misclassified as business deterioration.

**Release recommendation.** Early deterministic exception analysis; advanced anomaly methods later after backtesting.

## 7.17 Tool 15 — Process-flow and Sankey analysis

**Purpose.** Show how records or cases move through states, paths and handoffs, and where volume or delay accumulates. A Sankey visualization is useful when movement between categories matters more than a simple ordered funnel.

**Recommended design.** Provide an event-path selector, node/edge flow, transition table and time-in-state view. Users can choose start/end events, include repeat loops, collapse rare paths and display volume, value or duration. For large path sets, show the top paths and an “other” bucket with drill-through rather than a hairball diagram.

**Data and calculations.** Requires entity/case ID, ordered events, timestamps, state, actor/role category (where approved) and transition semantics. Examples include prospect journey, maintenance routing, invoice/capital reporting workflow, project change approval, marketplace booking and safety corrective-action workflow. Calculate path counts from unique cases, not event counts; distinguish parallel work from sequential stages.

**Interactions.** Click an edge to filter the cases that followed it, inspect median/p90 dwell time and compare paths by property or category. A selected path can open a funnel, pivot or process-improvement backlog. Provide a clear legend for loops, cancellations and missing events.

**Campus One applications.** Campus Leasing, Campus Crew, Campus Projects, Campus Capital, Campus Talent, Campus Marketplace and Campus Safety.

**Guardrails.** Do not expose named staff productivity paths or sensitive resident/incident journeys to unauthorized audiences. Actor-level detail should be disabled by default. Incomplete event histories must be visible.

**Release recommendation.** Medium/advanced, depending on event history quality.

## 7.18 Tool 16 — Capacity, workload and resource analysis

**Purpose.** Compare expected demand with available capacity across people, vendors, teams, rooms, work windows, inventory or other constrained resources.

**Recommended design.** Provide a demand-versus-capacity chart, time-bucket workload grid, utilization bands, backlog aging, resource heatmap and optional dependency timeline. Let the user change the planning horizon, resource group, skill/category, shift/calendar and scenario assumptions. Support “what is over capacity?” and “what changes if we re-sequence or reassign?” views.

**Data and calculations.** Workload must be expressed in comparable units (hours, jobs, beds, inspections, crew shifts or service slots). Capacity must account for calendar availability, skills/certifications, location, assignment constraints, planned absence and already-booked work. Distinguish theoretical capacity from committed capacity and realistic available capacity. A utilization percentage above 100% is a signal, not an instruction to overbook.

**Interactions.** Select a time bucket to inspect the workload contributing to the shortage, compare staffing or vendor scenarios, identify dependencies and create a proposed reassignment or dispatch draft. Any write action uses the existing scheduling/approval workflow and verifies current source state before committing.

**Campus One applications.** Campus Insights (portfolio staffing/maintenance pressure), Campus Crew (crew/vendor assignment), Campus Projects (trade and inspection capacity), Campus Talent (skills/coverage), Campus Living (service capacity), Campus Marketplace (provider availability) and Campus Safety (training or corrective-action capacity).

**Guardrails.** Do not expose employee availability beyond legitimate operational purpose. Skill eligibility and safety qualifications must come from authoritative records. AI may suggest an assignment but cannot override required certification, labor rules or approval.

**Release recommendation.** Medium, with turn/make-ready and maintenance use cases as the first candidates.

## 7.19 Tool 17 — KPI scorecards, goal tracking and metric trees

**Purpose.** Connect strategic goals to the operational and financial measures that influence them, while preserving the difference between outcome measures, drivers and activity indicators.

**Recommended design.** Provide scorecards with target, actual, trend, status, owner, as-of timestamp and commentary. Offer a metric tree that expands an outcome into its defined component measures—for example, NOI into revenue and operating expense, or lease execution into lead volume, contact, tour, application and approval. Support goal periods, target versions, thresholds, tolerance bands, owner assignments and review cadence.

**Data and calculations.** Each KPI needs a registry entry with formula, unit, polarity (higher/lower/target range is better), owner, target source, period basis, tolerance, aggregation and lineage. Targets should be separate from actuals and forecasts. Metric trees must be mathematically or logically valid; the UI should not imply that a visual parent-child relationship is an algebraic formula unless that relationship is defined.

**Interactions.** Click a KPI status to open its trend, pivot, variance bridge or exception view. Users can add a commentary note linked to the data snapshot, assign an action owner and review progress. Executive scorecards should be concise; analysts can expand into the complete metric tree.

**Campus One applications.** Campus Insights (enterprise and functional scorecards), Campus Capital (investment reporting obligations), Campus Projects (delivery outcomes), Campus Talent (readiness), Campus Connect (contracted commitments), Campus Marketplace (service economics) and Campus Safety (preparedness and corrective-action closure).

**Guardrails.** Avoid red/green status without a disclosed threshold and data timestamp. A missing/late data source must display “unknown/stale,” not “off target.” Do not incentivize a single KPI in a way that creates harmful local optimization; show balancing measures.

**Release recommendation.** MVP/early. Scorecards are a natural home surface and entry point into deeper DataScope investigations.

## 7.20 Tool 18 — Qualitative feedback and theme analysis

**Purpose.** Help approved users understand recurring themes in unstructured feedback, comments, survey responses and service notes. This is a qualitative exploration capability, not a sentiment-based personnel or resident scoring system.

**Recommended design.** Provide a theme trend panel, coded-category distribution, representative approved excerpts, source/time filters and a link to the coding taxonomy. AI may suggest draft themes or summarize a selected, permission-filtered sample. The interface must let a trained owner review, merge, rename or reject themes and preserve the taxonomy version used for published summaries.

**Data and calculations.** Use a controlled ingestion pipeline that records source, collection method, consent/notice basis where relevant, time, language, redaction status and permitted use. Distinguish human-coded categories from AI-suggested labels. Sentiment classifications should not be presented as objective facts; use them only where there is a validated business purpose, evaluation and human review. Show sample size, coverage and selection bias.

**Interactions.** A user filters to an approved service/property/period, reviews theme frequencies and opens only excerpts permitted for their role. Winston can summarize recurring themes from an allowed sample and cite source record references. Feedback can be converted to a service improvement action only through a human-owned workflow.

**Campus One applications.** Campus Living (resident feedback), Campus Leasing (prospect feedback), Campus Family (family support feedback within permitted scope), Campus Crew (vendor service feedback), Campus Connect (partner feedback), Campus Marketplace (service reviews) and Campus Safety (post-event lessons learned with strict case controls).

**Guardrails.** Redact personal identifiers, protect small groups and prohibit sensitive-trait inference. Do not use sentiment or feedback themes to rank individual employees, residents, vendors or students without a separately approved and defensible process. Preserve original text only according to retention policy and access rights.

**Release recommendation.** Later/controlled pilot after privacy, data rights, taxonomy and human-review standards are established.

## 7.21 Cross-app tool fit and access posture

The shared toolset should not imply that every app or persona receives every analytical capability. DataScope uses one engine, but the available tools, measures, population scope, aggregation level and export behavior are controlled by the app, audience, relationship, purpose and data owner.

| Campus One application | Best-fit DataScope tools | Recommended access posture |
|---|---|---|
| **Campus Insights** | Pivot/cross-tab, time-series, variance bridge, comparison, cohort, segmentation, distribution, contribution, scenario, forecasting, anomaly investigation, capacity and KPI trees | Broadest internal workbench for approved executive, finance, asset, regional, property and functional roles; dataset access remains domain-scoped. |
| **Campus Leasing** | Funnel/journey, time-series pacing, cohort, lead-source segmentation, comparison, distribution and approved feedback themes | Internal leasing/marketing teams receive operational analysis; prospects and applicants receive personal journey status, not enterprise funnel data. |
| **Campus Living** | Service time-series, cohort, distribution, category mix, capacity, aggregate spatial patterns and feedback themes | Residents receive their own service and booking history plus carefully aggregated community insights; operations teams receive property-scoped analysis. |
| **Campus Family** | Personal obligation/status timelines, narrow task completion summaries and authorized service status | No general-purpose exploration. Parent, guarantor, payer and emergency-contact roles remain distinct; only the active delegation is visible. |
| **Campus Crew** | Assigned-work pivots, comparative execution, distribution, process-flow, capacity, cohort and approved exception investigation | Vendors see only their organization, contract scope and assigned work. Internal vendor managers may receive broader comparisons under procurement controls. |
| **Campus Connect** | Commitment scorecards, time-series, workflow/process-flow, milestone comparison and selected project outcome views | Institution-, agreement- and purpose-scoped reporting. Resident-level data is excluded unless a specific agreement and legal basis explicitly permit it. |
| **Campus Capital** | Approved financial pivots, variance bridges, comparative investment views, capital obligation calendars, scorecards and controlled scenarios | Strict investment/entity/fund/lender scope. External partners see only approved, versioned publication snapshots and permitted documents. |
| **Campus Projects** | Cost/schedule pivots, variance bridge, milestone funnel, process-flow, distribution, capacity, scenario, forecast and handover scorecards | Project and contract scope. Contractors see their work packages and evidence, not enterprise cost or unrelated project information. |
| **Campus Talent** | Role-readiness scorecards, onboarding cohorts, training time-series, staffing/capacity and aggregate distribution | HR-governed and purpose-limited. Avoid individual ranking and sensitive profiling; employees see their own development information. |
| **Campus Marketplace** | Booking funnel, repeat-use cohorts, demand segmentation, contribution/mix, provider comparison, fulfilment distribution, time-series, spatial availability and feedback themes | Provider scope is organization-specific; residents see their own activity; marketplace operators receive approved commercial and service analytics. |
| **Campus Safety** | Preparedness scorecards, corrective-action time-series, aggregate spatial patterns, corrective-action process-flow, capacity and exception monitoring | Strongest governance and smallest audience. Use aggregate/de-identified reporting; no broad incident narratives, individual risk scoring or automated emergency decisions. |

This matrix is a product design recommendation, not a declaration that the underlying data is already integrated or that each audience has been approved for access. Every row requires named domain ownership, source validation, role and relationship rules, and acceptance testing before activation.

## 7.22 How the tools should work together

DataScope becomes most useful when a user can move from one method to another without losing context. Recommended analysis paths include:

| Starting signal or question | First analytical tool | Follow-on tools | Intended outcome |
|---|---|---|---|
| NOI missed budget | Variance bridge | Pivot, contribution, time-series, comparative, scenario | Identify accountable drivers and prepare a controlled operating response |
| Leasing pace is behind plan | Time-series / pacing | Funnel, cohort, segmentation, comparison, scenario | Determine whether demand, response, tours, conversion or inventory is the constraint |
| Maintenance backlog is rising | Time-series / exception | Distribution, spatial, capacity, process-flow, pivot | Understand where time and work accumulate and propose preventive or capacity action |
| Renewal outcomes differ by property | Cohort | Segmentation, comparison, distribution, feedback themes | Understand lifecycle patterns and identify service or offer questions for human review |
| A project forecast worsened | Variance bridge | Process-flow, capacity, scenario, forecast | Trace cost/schedule contributors and evaluate alternatives |
| Vendor quality is inconsistent | Comparative | Distribution, process-flow, segmentation, cohort | Distinguish mix effects from execution differences and create a review plan |
| Safety corrective actions are overdue | Scorecard / exception | Process-flow, capacity, spatial aggregate, time-series | Improve preparedness and closure without exposing case-level details broadly |

Every transition should preserve filters only when they remain semantically valid for the destination dataset. For example, a property filter may carry across leasing and maintenance; a resident-level filter must not be carried into a dataset or audience that does not authorize it. DataScope should show which filters were preserved, remapped or dropped.

## 7.23 Recommended release tiers

| Release tier | Tools | Rationale |
|---|---|---|
| **Foundation / MVP** | Pivot/cross-tab, time-series, contribution/mix, KPI scorecards, comparative actual-vs-target/prior-period | Reuses semantic measures and provides immediate, broadly applicable value |
| **Early expansion** | Funnel, variance bridge, cohort, distribution, deterministic exception investigation | Solves common operational and financial follow-up questions |
| **Medium expansion** | Segmentation, peer benchmarking, geospatial property views, process-flow, capacity analysis, rule-based scenario models | Requires broader history, comparable peer definitions or resource data |
| **Advanced / gated** | Correlation exploration, statistical anomaly methods, forecasting/simulation, qualitative theme analysis, advanced clustering | Requires stronger validation, specialist ownership, privacy review and model governance |

The order should be adjusted by validated business value and source readiness, not by visual novelty. A simple, reconciled variance bridge is more valuable than an advanced model that cannot be explained or validated.

## 7.24 Tool selection and progressive disclosure

DataScope should present a small number of familiar entry choices to occasional users: **Summarize**, **Compare**, **Track over time**, **Explain a change**, **Follow a journey**, and **Explore what might happen**. Experienced analysts can open the full tool catalogue.

For each method, show:

- The question it answers well.
- The data and minimum history it requires.
- The required measures/dimensions and any assumptions.
- Whether results are descriptive, diagnostic, predictive or scenario-based.
- The limitations and prohibited interpretations.
- A sample view from the user's permitted dataset catalogue.

This prevents DataScope from becoming a confusing collection of chart icons. It also makes the product teach analytical literacy: users learn not only how to operate a tool, but when the method is appropriate.


# 8. Dataset and Semantic-Layer Design

## 8.1 Do not build DataScope analyses directly over operational tables

The pivot UI should not generate unrestricted queries against raw Entrata, accounting, HR, project, payment or safety tables. Operational schemas are optimized for transactions and workflows, not necessarily analytical grouping. They may contain sensitive fields, inconsistent source identifiers, duplicated event history or business rules that are not obvious to a report author.

Instead, establish an approved analytical layer:

```text
Campus One Applications
        |
        v
DataScope UI (React / TypeScript)
        |
        v
Pivot Query API (ASP.NET Core)
        |
        +---- Authorization and scope evaluation
        +---- Semantic dataset / metric registry
        +---- Query validation and resource limits
        +---- Cache and query telemetry
        |
        v
Governed analytical data products
        |
        +---- Campus Insights financial / operating marts
        +---- Leasing funnel mart
        +---- Maintenance / service mart
        +---- Project controls mart
        +---- Capital reporting mart
        +---- Talent readiness mart
        +---- Marketplace transaction mart
        +---- Safety aggregate mart
        |
        v
SQL Server warehouse / approved source snapshots / integration adapters
```

The architecture may begin as modules in the existing Campus One backend. The key requirement is the separation of semantic metrics, authorization and analytical queries from the app-specific UI.

## 8.2 Recommended analytical fact tables

These are logical data products, not assertions about current production table names. Exact source mappings and grains must be validated.

| Logical fact | Suggested grain | Core dimensions | Primary pivots |
|---|---|---|---|
| `FactPropertyFinancialPeriod` | Property × account/category × fiscal period × scenario version | Property, account, department, period, scenario, entity | CI-01, CI-04, CI-08 |
| `FactPropertyOperatingSnapshot` | Property × inventory type × snapshot date | Property, unit type, status, date | CI-01, CI-06 |
| `FactLeasingFunnelEvent` | One deduplicated prospect funnel event | Prospect cohort, property, source, stage, date | CI-02, CL-01, CL-02 |
| `FactLeaseSnapshot` | Lease × effective snapshot date | Property, unit type, term, status, date | CI-03, CI-06 |
| `FactReceivableActivity` | Charge/payment/allocation event | Account, property, charge type, date, aging | CI-03 |
| `FactWorkOrderLifecycle` | Work order × lifecycle/version | Property, category, priority, team/vendor, date | CI-05, LV-01, CR-01 |
| `FactWorkOrderCost` | Work order × cost line | Property, cost type, vendor/team, date | CI-05, CI-08, CR-01 |
| `FactTurnEpisode` | Unit × turnover episode | Property, unit type, stage, delay reason, team | CI-07 |
| `FactResidentServiceCase` | Service request/case | Property, category, channel, status, period | CI-09, LV-01 |
| `FactAmenityParticipation` | Reservation/check-in/attendance event | Property, amenity, event, date/time | LV-02 |
| `FactCrewAssignment` | Work assignment | Vendor, crew, property, task, SLA | CR-01, CR-02 |
| `FactInspectionDeficiency` | Inspection × checklist/deficiency item | Property, project/turn, category, owner, status | CR-02, PJ-02 |
| `FactPartnerCommitment` | Agreement commitment × reporting period | Partner, agreement, property, owner, status | CN-01 |
| `FactCapitalReportingSnapshot` | Investment/entity × reporting period × version | Fund, investment, legal entity, partner | CA-01 |
| `FactCapitalObligation` | Obligation × due-date/version | Entity, investment, type, owner, status | CA-02 |
| `FactProjectCostSnapshot` | Project × cost code × snapshot/scenario | Project, phase, vendor, cost code, period | PJ-01 |
| `FactProjectMilestoneEvent` | Milestone status event | Project, phase, gate, owner, period | PJ-02 |
| `FactTalentReadiness` | Employee/role requirement × effective snapshot | Role, property/team, requirement, cohort | TA-01 |
| `FactStaffingCoverage` | Property × role × shift × interval | Property, role, shift, week, peak event | TA-02 |
| `FactMarketplaceOrderLifecycle` | Booking/order event or order snapshot | Provider, category, property, status, date | MP-01, MP-02 |
| `FactSafetyCorrectiveAction` | Corrective action × lifecycle event | Property, category, owner, status, period | SA-01 |

## 8.3 Shared dimensions

Prioritize conformed dimensions so pivots can compare related datasets consistently:

- **Date / period:** calendar date, fiscal period, academic year, academic term, week, month, quarter, year, as-of date.
- **Property:** property GUID, display name, operating status, property type, market, region, portfolio, ownership entity.
- **Organization:** business unit, department, cost center, internal team, external organization.
- **Person / relationship:** pseudonymous person key, relationship type, role context and current authorization scope. Use only where necessary and permitted.
- **Resident / lease:** resident reference, lease reference, unit, unit type, lease term and status, with limited exposure in aggregates.
- **Unit / inventory:** unit type, floorplan, bed count, availability state, offline reason and effective date.
- **Account / category:** chart-of-accounts hierarchy, revenue/expense classification, controllable flag, charge category.
- **Work:** request type, work category, priority, asset, task, SLA class, completion status and root-cause classification.
- **Partner / vendor:** approved organization, contract, service category, assignment and scope.
- **Project:** project, phase, stage gate, cost code, work package, contract and handover status.
- **Source / lineage:** source system, source snapshot, observed timestamp, refresh timestamp, reconciliation status and data quality state.

## 8.4 Measures need metadata, not just SQL expressions

Every measure should have a registry entry with:

| Metadata | Purpose |
|---|---|
| Stable measure ID | API and saved-view identity that survives label changes |
| Display name and description | Plain-language explanation in the UI |
| Owning domain and approver | Who owns the business definition |
| Dataset and grain | Where the calculation is valid |
| Formula / query expression | Deterministic calculation |
| Aggregation behavior | Sum, count, distinct count, average, weighted average, ratio, end-of-period balance, median, etc. |
| Numerator / denominator | Required for rates and ratios |
| Null / zero policy | Avoid misleading results or divide-by-zero artifacts |
| Inclusion / exclusion rules | E.g. cancelled leases, duplicate work orders, unposted transactions |
| Time semantics | Event date, posting date, snapshot date, effective date or cohort date |
| Currency / unit | Currency, hours, days, count, percentage, per-unit value |
| Security classification | Whether row-level access, suppression or restrictions apply |
| Freshness SLA | Expected refresh and maximum acceptable age |
| Version and effective date | Reproducibility when a definition changes |
| Test cases | Known inputs and expected outputs |

### Aggregation rules that must be explicit

Not every measure should be summed. Occupancy is generally a ratio of occupied inventory to available inventory, not an average of property percentages unless the business explicitly wants an unweighted average. NOI margin is total NOI divided by total revenue, not the arithmetic average of individual property margins. Receivable balance is an as-of balance, not the sum of monthly balances. Distinct prospects should be deduplicated. Median resolution time should not be calculated as an average of averages.

The query service should know whether a measure is additive, semi-additive or non-additive across each dimension. It should reject invalid combinations or calculate them with a supported rule.

## 8.5 Source-system ownership and validation

The analysis catalogue intentionally describes logical sources rather than committing to a specific external schema. A source-of-truth register should be completed during discovery.

| Domain | Likely source category | Campus One / pivot responsibility |
|---|---|---|
| Property, unit, resident, lease and leasing activity | Entrata or designated PMS / leasing sources | Ingest approved data, preserve source IDs in crosswalks and publish validated analytical facts |
| General ledger, budget, forecast and accounting close | Designated accounting / ERP / finance warehouse | Use finance-approved mappings, snapshots and reconciliations |
| Maintenance / work orders | Property-management or facilities/work-order source | Normalize lifecycle events, SLA versions, cost and vendor links |
| Project cost, schedule and documents | Designated project controls, construction accounting and document systems | Coordinate project metrics and preserve approved baselines / snapshots |
| Employee and employment status | HRIS | Use only approved employee references and aggregates |
| Learning / certifications | LMS or designated learning platform | Normalize course and credential evidence with effective dates |
| Payments / settlements | Payment processor and designated merchant/accounting source | Reconcile references; do not infer booked revenue from gross payment volume |
| Capital activity / investor reporting | Accounting, fund administration, treasury or investment reporting sources | Publish approved snapshots and partner-authorized reports |
| Marketplace bookings | Campus Marketplace workflow and payment/provider sources | Track lifecycle, fulfilment, fees, refunds and quality |
| Safety cases / corrective actions | Approved safety/case-management workflows and responder references | Aggregate only permitted information; maintain strict case access |

Entrata should be treated as a key operational integration where applicable, not as the foundational data model or a guarantee that every data domain is available through one API. A canonical Campus One model and source adapters protect the DataScope capability from vendor-specific schema changes and API coverage limits.

---

# 9. DataScope Functional Requirements

## 9.1 Dataset catalogue

The DataScope home should present datasets and analytical starting points in business language rather than table names or database objects. Example categories:

- Financial performance
- Leasing and occupancy
- Receivables and collections
- Maintenance and field operations
- Resident service
- Projects and capital delivery
- Capital reporting
- Workforce readiness
- Marketplace services
- Partner commitments
- Safety and preparedness

Each dataset card should display a concise description, intended audience, available date range, last refresh, source status, data owner and access limitations.

## 9.2 Pivot canvas

The primary canvas should include:

- Dataset selector.
- Rows area.
- Columns area.
- Values area.
- Filters / slicers area.
- Searchable field list grouped into dimensions and measures.
- Clear indication of the selected aggregation and units.
- Expand/collapse hierarchy controls.
- Sort by label or measure.
- Subtotals and grand totals.
- Conditional formatting with accessible non-color cues.
- Period comparison and percent-of-total options where supported.
- Save, duplicate, reset and share-template actions.
- Export only when the user's role and the dataset's export policy allow it.

A field should only be draggable into a compatible area. A measure should not be offered as a row category unless the semantic model explicitly defines that behavior. The UI must not let users create nonsensical calculations simply because a field exists in the source.

## 9.3 Drill-down and drill-through

These are different operations:

- **Drill-down** expands a hierarchy within the aggregate, for example Region → Property → Unit Type.
- **Drill-through** opens the authorized records that contributed to a selected cell.

Drill-through must show the selected pivot filters and metric definition so the user understands what the detail represents. Authorization must be recalculated server-side; the aggregate result is not a permission token for the detail records.

## 9.4 Saved views and sharing

A saved view should store:

- Dataset ID and semantic version.
- Rows, columns, values and aggregation options.
- Filters and default period behavior.
- Sort and display preferences.
- Owner, app context and intended audience.
- Created/updated timestamps and version.
- Whether the view is personal, team-shared or centrally published.

Sharing a view does not grant access to its dataset. A recipient who lacks the scope should see an access explanation or a safe substitute, not a partial data leak. A saved view should resolve to the recipient's authorized scope, not inherit the creator's wider access.

## 9.5 Export and audit

Exports should respect the same row scope, masking and suppression as the UI. Record who exported, which dataset and view version, applied filters, time, row count and policy outcome. Sensitive datasets may disable export or require a reason / elevated permission. Shared external reports should use approved report snapshots rather than ad hoc exports.

## 9.6 Mobile behavior

Desktop is the primary authoring experience. Tablet should support full pivot composition where screen space allows. Phone should prioritize:

- Opening saved views.
- Changing common filters and date ranges.
- Expanding/collapsing row groups.
- Switching between a compact table and summary cards.
- Sorting and searching within permitted results.
- Opening linked records and actions.

Avoid forcing a phone user to drag multiple field wells across a narrow screen. Provide a guided “Edit view” sheet or field selector. For very wide pivots, support horizontal scrolling with sticky row labels and a clear selected-measure context.

## 9.7 Shared analytical workspace requirements

The pivot canvas is one tool-specific composer. The complete DataScope workspace needs a shared shell and method-specific controls so that all tools behave consistently without pretending they have identical configuration needs.

**Shared workspace components**

- Dataset and analysis selector, with authorized scope and app context.
- Common filter rail for date, property, region, legal entity, project, organization or other supported dimensions.
- Analysis method selector, with descriptive language such as Pivot, Cohort, Compare, Funnel, Variance, Forecast or Scenario.
- Measure and dimension catalogue backed by the semantic registry.
- Definition drawer for measure formulas, ownership, units, time basis, aggregation behavior and freshness.
- Result area that supports the correct output for the selected method: table, matrix, chart, curve, map, flow, scorecard or scenario comparison.
- Evidence/context panel showing population, filters, comparison baseline, method settings, source status and limitations.
- Consistent save, duplicate, reset, export, share-template and open-in-InsightCharts actions.
- Optional Winston assistance that can create or refine a draft configuration, explain the result and suggest a next analytical step.

**Method-specific composers** should expose only the settings relevant to that analysis. A cohort composer needs anchor event, cohort interval, observation window and censoring behavior. A funnel composer needs ordered stages, entry population and conversion window. A forecast composer needs target, horizon, model version and prediction interval. A spatial composer needs geographic level and aggregation rules. Do not force each tool into rows/columns/values merely to reuse the pivot UI.

**Saved analysis object.** Store `analysisType`, dataset ID/version, semantic model version, method configuration, selected dimensions/measures, filters, authorized scope reference, comparison/period context, display settings, owner, audience, version, provenance and timestamps. Do not store the creator's raw authorization claims as a transferable entitlement. On open, the service resolves the analysis against the current user's roles and relationships.

**Responsive behavior.** Desktop is the primary authoring environment for complex methods. Tablet should support authoring for common analyses. Phone should prioritize opening saved analyses, selecting common filters, reviewing key findings, switching compact result modes, inspecting evidence and following authorized actions. For advanced settings, use a guided full-screen configuration flow rather than desktop-style drag-and-drop.

**Accessibility and comprehension.** Every chart or visual result must have a keyboard-operable equivalent, a data table or text summary, accessible labels and non-color cues. Important statuses cannot rely only on red/green. Tooltips must not be the only way to discover a value or definition.

---

# 10. DataScope Analysis Configuration and API Contract

The frontend should submit a declarative, typed configuration, not raw SQL. The API resolves dataset, field and measure IDs through the semantic registry, applies authorization and creates a validated query plan. The following is a pivot-specific request inside DataScope; other methods use the same shared envelope with method-specific configuration.

Illustrative pivot request (field identifiers are examples only):

```json
{
  "datasetId": "property-operating-performance",
  "datasetVersion": 1,
  "rows": ["region", "property"],
  "columns": ["fiscalPeriod"],
  "values": [
    { "measureId": "totalRevenue", "aggregation": "default" },
    { "measureId": "totalOperatingExpense", "aggregation": "default" },
    { "measureId": "netOperatingIncome", "aggregation": "default" },
    { "measureId": "noiMargin", "aggregation": "weighted" },
    { "measureId": "physicalOccupancy", "aggregation": "weighted" }
  ],
  "filters": [
    { "fieldId": "fiscalYear", "operator": "equals", "value": "FY2027" },
    { "fieldId": "propertyStatus", "operator": "in", "value": ["Operating"] }
  ],
  "comparison": { "type": "priorPeriod" },
  "options": {
    "subtotals": true,
    "grandTotal": true,
    "includeUnknown": false,
    "pageSize": 100
  }
}
```

The API should return:

- Result cells and hierarchy metadata.
- Measure display metadata, units and aggregation notes.
- Applied filter summary.
- Dataset refresh timestamp and source status.
- Metric definition version.
- Warnings (partial source, suppressed values, invalid comparison, non-additive measure handling).
- Drill-through capability tokens or links that still require normal authorization on the detail endpoint.
- Query ID for audit and performance telemetry.

## 10.1 Suggested API surface

Use a common analysis API for the shared workspace and typed method-specific services behind it. The generic API should be the long-term public contract; method-specific endpoints may remain useful for specialized operations and compatibility.

- `GET /api/analytics/datasets` — datasets visible to the current user and app context.
- `GET /api/analytics/datasets/{datasetGuid}/schema` — approved dimensions, measures, relationships and metadata.
- `GET /api/analytics/tools` — analytical methods available to the current user and selected dataset.
- `POST /api/analytics/analyses/validate` — validate a typed analysis definition without returning business data.
- `POST /api/analytics/analyses/query` — execute a supported analysis and return typed result metadata.
- `GET /api/analytics/analyses/saved` — list saved analyses visible in the current scope.
- `POST /api/analytics/analyses/saved` — save an analysis definition.
- `PUT /api/analytics/analyses/saved/{analysisGuid}` — update a permitted saved definition.
- `POST /api/analytics/analyses/saved/{analysisGuid}/share` — share a template subject to policy; this does not grant data access.
- `POST /api/analytics/analyses/drilldown` — expand an approved hierarchy or analytical grouping.
- `POST /api/analytics/analyses/drillthrough` — resolve a selected result to a separately authorized detail query.
- `POST /api/analytics/analyses/{analysisGuid}/explain-context` — return a permission-filtered evidence package for Winston.
- `POST /api/analytics/analyses/{analysisGuid}/monitoring-candidate` — request Mycroft monitoring review for an eligible measure/rule; requires owner approval.
- `POST /api/analytics/analyses/exports` and `GET /api/analytics/analyses/exports/{exportGuid}` — create and retrieve an authorized export.

Specialized services may expose typed routes such as `/api/analytics/forecasts/backtest`, `/api/analytics/scenarios/validate` or `/api/analytics/cohorts/preview` when the method requires a distinct computation lifecycle. The original pivot-specific route can be retained as an internal adapter or compatibility endpoint: `POST /api/analytics/pivots/query`.

All public route identifiers should be GUIDs. Internal SQL primary and foreign keys may remain BIGINT, but must not appear in routes or DTOs. The API must authorize every dataset, method, field, measure, filter, saved analysis, drill-down, drill-through, export and monitoring-candidate request.

## 10.2 Shared analysis envelope and method-specific configuration

A common request envelope keeps identity, scope, semantic versioning and provenance consistent. The `methodConfig` object is validated against a server-owned schema for the selected `analysisType`; it is never interpreted as executable SQL or arbitrary code.

Illustrative variance-bridge configuration:

```json
{
  "analysisType": "varianceBridge",
  "datasetId": "property-financial-performance",
  "datasetVersion": 3,
  "semanticModelVersion": 5,
  "period": {
    "from": "2026-07-01",
    "to": "2026-11-30",
    "grain": "fiscalPeriod"
  },
  "dimensions": ["region", "property", "accountCategory"],
  "measures": ["netOperatingIncome"],
  "filters": [
    { "fieldId": "propertyStatus", "operator": "equals", "value": "Operating" }
  ],
  "methodConfig": {
    "baseline": "approvedBudget",
    "comparison": "postedActual",
    "decomposition": ["region", "property", "accountCategory"],
    "showResidual": true,
    "requireReconciliation": true
  },
  "display": {
    "showContributionPercent": true,
    "includeSmallContributors": true
  }
}
```

The backend should validate that the selected dataset supports the requested method and dimensions, that baseline and comparison values are available, that the metric is valid at the selected grain, and that the user's scope permits the request. It should return a typed response containing result data, warnings, method metadata, provenance, refresh information, semantic versions and allowed follow-on actions.

The method contract should identify whether output is **descriptive** (what was observed), **diagnostic** (what patterns or contributors are associated), **predictive** (what a model estimates may happen) or **scenario-based** (what the selected assumptions produce). This classification should be explicit in UI labels and export metadata.

## 10.3 Query safety and performance

- Allowlist datasets, dimensions, measures, operators and sort fields.
- Apply tenant / organization / property / entity / partner scope before execution.
- Enforce maximum date range, group cardinality, result size and query duration.
- Reject unsupported high-cardinality dimensions or require narrower filters.
- Use parameterized SQL and query-plan controls.
- Use pre-aggregations/materialized analytical tables for frequently used views.
- Cache only where the cache key includes the complete authorization scope and semantic version.
- Track query duration, scanned rows, result size, cache hit rate and failures.
- Return freshness and partial-source warnings.
- Never permit user-supplied SQL fragments or expression strings from the browser.

---

# 11. AI Integration — Winston, Mycroft and InsightCharts

## 11.1 Winston: natural-language analysis authoring

Winston can help the user translate a question into an appropriate DataScope method and a typed analysis configuration. It should first determine whether the request is descriptive, diagnostic, predictive or scenario-based, then select a supported tool. Examples:

- “Compare maintenance cost per occupied unit by property for the last six months.”
- “Show leasing conversion by source and academic term, and sort by signed leases.”
- “Which properties have the largest unfavorable utilities variance this quarter?”

Winston should resolve the request against the user's available dataset and tool catalogue, propose an appropriate analysis type, and produce a typed configuration using approved fields and measures. The DataScope query service—not the language model—executes the calculations. If the question could reasonably require different methods, if a phrase maps to an ambiguous measure, or if a required time basis is unclear, Winston should state its interpretation and ask a focused clarification before execution.

## 11.2 Evidence-backed explanation

When explaining a DataScope result, Winston should state:

- The dataset and date range.
- The rows, columns, measures and filters used.
- The main observed differences.
- The comparison baseline.
- Any freshness, suppression or data-quality limitation.
- The supporting records or InsightCharts view used for the explanation.

Winston must distinguish observation from inference. For example: “Work-order cost increased 12% in the selected period” is an observation if the metric supports it. “The increase was caused by vendor inefficiency” is an inference that requires additional evidence and human validation.

## 11.3 Mycroft: monitor important DataScope measures and analyses

Mycroft can monitor approved measures, thresholds, derived indicators and eligible saved-analysis definitions on defined cadences. DataScope provides the investigation surface; Mycroft owns detection rules, event correlation, finding lifecycle, cadence, consolidation and acknowledgement. Examples:

- NOI margin changes beyond a region/property-specific tolerance.
- Leasing conversion falls below a target or deviates from expected seasonal pace.
- Work-order reopens or overdue maintenance increases.
- Turn readiness falls behind upcoming lease-start demand.
- Project forecast-at-completion exceeds an approved threshold.
- Corrective actions remain overdue beyond their defined service window.

Mycroft findings should include the metric, threshold/rule version, scope, period, baseline, source freshness, evidence reference, severity rationale and lifecycle state. Do not send repeated alerts for every cell change; consolidate related changes and apply suppression, cooldown and acknowledgement logic.

## 11.4 InsightCharts: connect explorations to decision environments

A DataScope result should be convertible into an InsightCharts decision view without losing its metric definitions, population, filters, comparison baseline or provenance. InsightCharts should host the visual storytelling and decision layout; DataScope should provide interactive exploration behind it. The user should be able to move between a scorecard, pivot, cohort curve, variance bridge, funnel, map, forecast and authorized record details while preserving only semantically compatible filters.

## 11.5 AI guardrails

- AI cannot change an authoritative metric formula.
- AI cannot make investment, accounting, legal, employment, screening, payment, pricing, safety or emergency decisions.
- AI cannot broaden data access or bypass a delegated grant.
- Sensitive records are not automatically sent to the model simply because a user can view them.
- The agent uses narrow typed tools and receives only the minimum information required.
- User-facing recommendations require evidence, confidence/limitation language and human approval where consequential.

---

# 12. Showcase Implementation Plan

## 12.1 Recommended first demonstration set

Implement these six first to tell a connected business story with manageable conceptual complexity:

1. **CI-01 Portfolio Operating Performance** — demonstrates enterprise-level financial and operating analysis.
2. **CI-02 Leasing Funnel & Conversion** — demonstrates leasing pipeline intelligence.
3. **CI-03 Rent Roll, Delinquency & Collections** — demonstrates account/receivable analysis and aging.
4. **CI-04 Budget vs Actual vs Forecast** — demonstrates scenario and variance analysis.
5. **CI-05 Maintenance Cost, Volume & SLA** — demonstrates operational service and cost.
6. **CI-06 Occupancy, Leasing Pace & Revenue Outlook** — connects near-term activity with forward operating performance.

These six show that DataScope is not a collection of unrelated tables. They share property, region and period dimensions and can be linked through the operating lifecycle.

## 12.2 Second demonstration wave

Add:

7. CI-07 Turn / Make-Ready Readiness
8. CI-08 Operating Expense Driver Analysis
9. CI-09 Resident Service & Experience Trends
10. CL-01 Lead Source & Funnel Yield
11. CL-02 Tour-to-Lease Conversion & Availability
12. CR-01 Vendor / Crew Work Execution Scorecard
13. CR-02 Turn Quality, Inspections & Rework
14. PJ-01 Project Cost, Commitment & Forecast
15. PJ-02 Milestone, Change & Handover Readiness
16. LV-01 Maintenance Service Experience

This group broadens the showcase into the operational and project-delivery domains.

## 12.3 Roadmap / What's Next set

The remaining concepts should appear in the DataScope catalogue or app “What's Next” sections as future capabilities, clearly marked as concepts until sources, definitions and owners are validated:

- CI-10 Portfolio Workforce Coverage & Readiness
- LV-02 Amenity & Community Participation
- FM-01 Delegated Support & Account Task Status
- CN-01 University / P3 Commitment Scorecard
- CA-01 Investment Performance & Reporting Snapshot
- CA-02 Capital Activity & Obligation Calendar
- TA-01 Role Readiness & Learning Completion
- TA-02 Staffing Coverage & Seasonal Readiness
- MP-01 Booking, Fulfilment & Service Economics
- MP-02 Provider Quality & Resident Demand
- SA-01 Safety Trends & Corrective Action

For external-facing apps, the “What's Next” description should focus on the value and scope of the potential view, not imply that the underlying data is already connected or available.

## 12.4 Suggested delivery waves

**Wave 0 — Define and prove the engine**

- Confirm user roles, scope model and app contexts.
- Establish dataset and metric registry structure.
- Implement query validation, authorization, audit and freshness metadata.
- Build one dataset and one pivot end-to-end, including drill-through.
- Validate mobile rendering and saved-view behavior.

**Wave 1 — Campus Insights showcase**

- Deliver CI-01 through CI-06 using approved or synthetic demonstration datasets.
- Establish conformed Property, Period, Account, Unit and Region dimensions.
- Add scenario comparison and controlled export.
- Demonstrate Winston pivot authoring and InsightCharts handoff.

**Wave 2 — Operational detail**

- Add CI-07 through CI-09, CL-01, CL-02, CR-01 and CR-02.
- Establish leasing funnel, work-order lifecycle, vendor and service dimensions.
- Link pivots to workflows and Mycroft findings.

**Wave 3 — Project / capital and app-specific datasets**

- Add PJ-01 / PJ-02 and the approved Campus Capital views.
- Add Campus Connect reporting only after agreement-specific publication controls are designed.

**Wave 4 — External audience and sensitive domains**

- Add narrow Campus Family, Campus Talent, Campus Marketplace and Campus Safety views only after privacy, legal, finance and operational governance is approved.

This is a capability sequencing proposal, not a committed delivery schedule. Actual order depends on data availability, source integration rights, sponsor decisions and engineering estimates.

---

# 13. Demonstration Data Strategy

The showcase can be credible before production integrations are complete, provided the demo is transparent about its data status.

## 13.1 Three acceptable data modes

1. **Synthetic demonstration data.** Generated records with no real resident, employee, investor, vendor or property personal information. Clearly label as illustrative.
2. **Approved anonymized / aggregated sample data.** Used only after the data owner approves scope, de-identification and permitted purpose.
3. **Validated production data.** Connected through approved sources, reconciled and governed for the intended audience.

Do not fabricate a production integration or describe synthetic figures as Campus Apartments actuals. A demo banner or dataset metadata should identify “Synthetic demonstration data,” “Approved anonymized sample,” or “Production data” as applicable.

## 13.2 Suggested demo model

A useful synthetic dataset can include:

- 3 regions, 8–12 properties, several property types and operating statuses.
- 12–18 months of fiscal and academic-period data.
- Unit inventory with rentable, occupied, offline and available status.
- Financial period totals and account-category breakdowns.
- Leasing funnel events by channel, source, term and property.
- Work orders with priority, category, timestamps, repeat-work link and cost.
- Budget and forecast snapshots with deliberately varied performance.
- Turns with realistic stages, delay reasons, due dates and quality outcomes.

Synthetic records should be internally consistent. For example, signed leases should not exceed eligible prospect cohorts without an explicit prior-period carry-in; occupied inventory should not exceed available rentable inventory; period-level NOI must reconcile to revenue less included operating expenses; and aging buckets must reconcile to total open receivables.

## 13.3 Demo scenarios worth showing

- A property with strong lead volume but poor conversion.
- A property with solid conversion but insufficient ready inventory.
- A region where expense growth is outpacing revenue.
- A property with a high work-order repeat rate that is also increasing maintenance cost.
- A forecast that changed between snapshots and requires an explanation.
- A project with schedule progress but incomplete operational handover.

These scenarios let the user demonstrate pivot flexibility and cross-app value without making claims about real company performance.

---

# 14. Security, Privacy, Governance and Audit

## 14.1 Authorization model

A pivot request must be authorized using the full context:

- Authenticated identity.
- Current app and role context.
- Relationship to the record or organization.
- Property, region, project, legal entity, investment, agreement or vendor assignment.
- Delegated grant and its purpose, scope, expiration and revocation status.
- Data classification and permitted purpose.
- Field-level and measure-level restrictions.

A single person may have multiple roles; the application must not silently merge them. A user who is an employee and also a resident must explicitly operate in the correct context.

## 14.2 Sensitive dataset controls

| Domain | Required safeguards |
|---|---|
| Resident / lease / collections | Minimize identifiers; aggregate by default; restrict account detail and export; enforce delegated access precisely |
| Employee / talent | HR ownership, team scope, aggregation, no protected-attribute inference or automated employment decisions |
| Capital / investors | Legal-entity and partner entitlements; approved reporting snapshots; publication workflow; confidentiality classification |
| Vendors / contractors | Organization isolation and assignment scope; hide competitor rates and performance |
| University / P3 | Contract-specific field and property scope; approved report publication |
| Marketplace / payment | Payment reference minimization, settlement reconciliation, merchant-model governance and provider isolation |
| Safety | Case confidentiality, location generalization, aggregate suppression, no dangerousness scoring or general surveillance |

## 14.3 Small-cell suppression

An aggregate can still disclose personal information when it covers only one or two people. Sensitive datasets may need a minimum group size, complementary suppression or coarser dimensions. Suppression policy should be established by Legal/Privacy and domain owners rather than hard-coded as a universal number.

## 14.4 Audit events

Record at minimum:

- Dataset, semantic version, pivot configuration and query ID.
- User, app context, role and effective scope identifiers.
- Date/time, selected date range, dimensions, measures and filters.
- Whether results were suppressed or partial.
- Drill-through, save, share and export operations.
- AI-assisted query configuration and explanation references, where AI is used.
- Authorization outcome and policy version.

Do not log sensitive raw result rows unnecessarily. Audit metadata should be useful without becoming a second repository of personal data.

---

# 15. Quality, Testing and Acceptance

## 15.1 Metric correctness tests

For each measure, create small deterministic test fixtures with known expected results. Include:

- Zero denominators and null values.
- Duplicate events and repeated prospect records.
- Reversed / voided / adjusted transactions.
- Late-arriving data and backdated changes.
- Partial periods and closed periods.
- Property hierarchy changes and effective-dated ownership.
- Work orders reopened after closure.
- Lease cancellation and unit reassignment.
- Snapshot measures vs additive transaction measures.
- Currency and unit conversions where relevant.

## 15.2 Pivot behavior tests

- Moving a dimension between rows, columns and filters changes grouping but not source data.
- Subtotals and grand totals follow the measure's aggregation rule.
- Sorting works for both labels and numeric measures.
- Hierarchy expand/collapse preserves selected filters.
- Period comparisons use the documented time semantics.
- Saved views round-trip without losing configuration.
- Shared views do not grant additional dataset access.
- Exported results match the visible, authorized result.
- Drill-through records reconcile to the selected aggregate under the documented metric definition.

## 15.3 Authorization tests

Test positive and negative cases for each persona and domain. Particularly important cases include:

- One vendor cannot view another vendor's jobs or benchmark values unless explicitly authorized.
- One investor cannot view another entity's or fund's results.
- One university partner cannot see another agreement's metrics.
- A guarantor cannot see a resident's unrelated financial or service data.
- A resident cannot see another resident's work orders or activity.
- A manager cannot see employees outside the approved team scope.
- A user with multiple roles does not inherit all permissions simultaneously.
- A revoked delegation blocks saved-view refresh and drill-through.
- A low-volume aggregate does not disclose a restricted record through subtraction or repeated filters.

## 15.4 Analytical-method correctness tests

Every method needs deterministic fixtures and method-specific acceptance criteria in addition to the shared metric tests.

- **Cohorts:** anchor-date membership, eligible denominators, overlapping cohorts, right-censoring and observation-window rules.
- **Segmentation:** rule versioning, mutually exclusive vs overlapping groups, boundary conditions, unknown categories and small-group suppression.
- **Comparisons:** matched period alignment, peer-group reproducibility, normalization, weighting and exclusion transparency.
- **Variance bridges:** opening-to-closing reconciliation, sign conventions, residual treatment, contribution ordering and duplicate-driver prevention.
- **Funnels/process flows:** unique-case counts, repeated events, reopened states, skipped/parallel stages, cancellation and out-of-order event handling.
- **Time-series:** missing periods, partial periods, calendar alignment, late-arriving events and zero-vs-unknown treatment.
- **Distributions:** percentile calculations, open/incomplete cases, outlier flags, sample-size disclosure and aggregation grain.
- **Correlation:** method selection, missing values, sample sufficiency, reproducibility and explicit non-causal labeling.
- **Spatial views:** aggregation level, geocode accuracy, spatial join version, map suppression and unauthorized location inference.
- **Scenarios:** input validation, unit consistency, formula versioning, bounds, baseline comparison and separation from actuals.
- **Forecasts/simulations:** time-based backtesting, baseline comparison, calibration, interval coverage, model drift and reproducibility from a frozen data cut-off.
- **Anomalies:** false-positive/false-negative review, seasonality, cooldown/deduplication, source-outage distinction and explainable baseline.
- **Capacity:** calendar and skill constraints, committed vs available capacity, scheduling conflicts and feasibility of proposed assignments.
- **Qualitative themes:** redaction, taxonomy version, human-review rate, sample bias, language coverage and retention policy.

A method must not be released solely because the visual renders. Its result must be mathematically valid, explainable, permission-safe and tested against known examples.

## 15.5 Operational readiness

Before production release, establish:

- Dataset owners and metric approvers.
- Source refresh SLAs and reconciliation procedures.
- Query SLOs and capacity limits.
- Monitoring for stale or partial sources.
- Data correction and metric-version change procedure.
- Security/privacy review and export policy.
- Support runbooks and user training.
- Backfill/replay procedure for late data.
- Retention and deletion behavior.

---

# 16. Success Measures for DataScope

Measure the value of DataScope by outcomes, not merely by the number of analyses created.

| Measure | What it indicates |
|---|---|
| Time to answer a common business question | Reduced dependence on manual reporting and analyst queues |
| Share of users who successfully refine a saved view | Usability and self-service effectiveness |
| Repeat usage of approved analyses by tool type | Whether the capability supports recurring work |
| Number of decisions/workflows linked from pivots | Whether analysis is connected to action |
| Reconciliation and method-validation pass rate | Trust in metric definitions, method logic and source mappings |
| Analysis query latency / failure rate by tool type | Technical performance and reliability |
| Stale or partial dataset incidents | Data pipeline reliability and transparency |
| Invalid metric/configuration attempts | Semantic-layer clarity and UI quality |
| Export and sharing policy violations | Data governance effectiveness |
| Mycroft finding acknowledgement and verified closure | Whether detected changes lead to useful response |
| User-reported reduction in spreadsheet/report preparation | Practical benefit to analysts and managers |

Targets should be established after baseline discovery and a pilot. Do not claim time savings or business impact without measurement.

---

# 17. Investment Case and Recommendation

## 17.1 Why this is a worthwhile platform investment

A shared DataScope creates leverage across Campus One. The same semantic registry, query service, security model, saved-analysis framework and interaction patterns can support pivots, cohorts, comparisons, forecasts and other analytical methods across all 11 applications. Each new dataset adds value without rebuilding the visualization and interaction engine. Each validated metric improves consistency across reports, dashboards, Mycroft detection and Winston explanations.

The capability also creates a practical bridge for employees who are accustomed to Excel while extending beyond spreadsheet-style pivots into lifecycle, diagnostic and predictive analysis. Instead of asking users to abandon familiar analytical behavior, Campus One provides a more controlled environment with defined calculations, current data, shared templates and traceable drill-through.

## 17.2 Risks of doing it poorly

- Building 11 isolated analytical modules that duplicate logic and drift in metric definition.
- Letting arbitrary SQL or raw source schemas leak into the UI.
- Creating many attractive analyses that do not reconcile to finance or operating control totals or that use statistically invalid methods.
- Treating every measure as additive and producing incorrect totals.
- Exposing external or sensitive data through aggregate filters or exports.
- Using AI to explain results without preserving query context and source freshness.
- Demonstrating fabricated figures as though they were production data.
- Launching sensitive datasets before the domain owner, permission model and audit policy are agreed.

## 17.3 Final recommendation

Approve DataScope as a **shared Campus One analytical exploration experience**, with Campus Insights as the flagship product home. Preserve the 27 cross-app pivot showcases as the initial analytical catalogue, then extend the same governed foundation into the broader toolset described in Section 7. Build the semantic layer, authorization and query controls before expanding the catalogue. Use synthetic or explicitly approved data for early demonstrations, then replace the demo datasets with validated source integrations one domain at a time.

The recommended initial showcase is CI-01 through CI-06, followed by turn readiness, expense drivers, resident service, leasing-channel analysis and vendor execution. Demonstrate at least one linked investigation that moves from a scorecard or Mycroft signal into a time-series, variance bridge, pivot and authorized action; this proves DataScope is an exploration experience rather than a single table feature. The remaining pivots should be retained as a visible roadmap across all 11 apps, but should not be represented as connected or approved until their data sources, metric owners, access boundaries and business processes have been validated.

The strategic outcome is a capability that allows each Campus One persona to ask better questions within their own responsibilities, while giving the enterprise a consistent and traceable view of how capital, leasing, property operations, residents, people, partners, projects, services and safety fit together.

**Campus One — Bringing Campus Life Together**  
**Campus Insights — See More. Understand More. Do More.**  
**From data to discovery. From discovery to decisions. From decisions to results.**

---

# Appendix A — Suggested First Build Backlog

| Epic | Feature | Key acceptance evidence |
|---|---|---|
| Dataset registry | Dataset catalogue and metadata | User sees only authorized datasets, with owner, scope and freshness |
| Semantic model | Dimension and measure registry | Measures carry formula, grain, aggregation, version and test cases |
| Authorization | Scope-aware analytical query policy | Positive/negative access tests pass across app personas |
| Query service | Pivot request validation and execution | No arbitrary SQL; limits and query telemetry enforced |
| Pivot UI | Rows/columns/values/filters canvas | User can build and rearrange an approved pivot |
| Table behavior | Sorting, totals, hierarchy, comparison | Aggregation rules are correct for each measure |
| Drill-through | Authorized detail view | Detail reconciles to aggregate and rechecks permissions |
| Saved views | Personal and published templates | Shared templates never grant access |
| Export | Governed file output | Output matches authorized view; audit event created |
| Mobile | Compact pivot experience | Saved view, filter, expand and action tasks work on phone |
| AI authoring | Winston-to-pivot configuration | Typed configuration uses allowed fields and measures only |
| AI explanation | Evidence-backed summary | Explanation includes filters, metric version and freshness |
| Mycroft integration | Threshold and change monitoring | Findings include evidence, version and lifecycle |
| InsightCharts integration | Pivot-to-chart handoff | Chart retains measure and filter context |

# Appendix B — Sample Persona-to-Pivot Matrix

Legend: **● primary use**, **○ secondary / scoped use**, blank = not a typical audience.

| Persona group | CI-01 | CI-02 | CI-03 | CI-04 | CI-05 | CI-06 | CI-07 | CL-01 | CR-01 | PJ-01 | TA-01 | MP-01 | SA-01 |
|---|:---:|:---:|:---:|:---:|:---:|:---:|:---:|:---:|:---:|:---:|:---:|:---:|:---:|
| Executive leadership | ● | ○ | ○ | ● | ○ | ● | ○ | ○ | ○ | ● | ○ | ○ | ○ |
| Finance / accounting | ● | ○ | ● | ● | ○ | ○ |  |  | ○ | ● |  | ○ |  |
| Asset management | ● | ○ | ○ | ● | ○ | ● | ○ |  |  | ○ |  |  |  |
| Regional operations | ● | ● | ○ | ● | ● | ● | ● | ○ | ● | ○ | ○ | ○ | ○ |
| Property management | ● | ● | ○ | ○ | ● | ● | ● | ○ | ● | ○ | ○ |  | ○ |
| Leasing leadership | ○ | ● |  |  |  | ● | ● | ● |  |  |  |  |  |
| Maintenance / facilities | ○ |  |  |  | ● |  | ● |  | ● | ○ | ○ |  | ○ |
| Marketing |  | ● |  |  |  |  |  | ● |  |  |  | ○ |  |
| Vendor manager |  |  |  |  | ○ |  | ● |  | ● | ○ |  |  |  |
| Project manager | ○ |  |  | ○ | ○ |  | ○ |  | ○ | ● |  |  |  |
| HR / workforce planner |  |  |  |  |  |  |  |  |  |  | ● |  |  |
| Investor / JV partner | ○ |  |  |  |  |  |  |  |  |  |  |  |  |
| University partner | ○ |  |  |  |  |  |  |  |  | ○ |  |  |  |
| Resident |  |  |  |  |  |  |  |  |  |  |  | ○ |  |
| Parent / guarantor |  |  | ○* |  |  |  |  |  |  |  |  | ○* |  |
| Safety lead | ○ |  |  |  | ○ |  |  |  |  |  |  |  | ● |

`*` Only for explicitly delegated account/task or booking information, not general resident analytics.

# Appendix C — Glossary

- **Analytical dataset:** A governed collection of facts and dimensions prepared for a defined analytical purpose.
- **Axis:** The placement of a dimension in rows or columns in the pivot table.
- **Conformed dimension:** A shared dimension, such as Property or Date, that has consistent meaning across multiple datasets.
- **Drill-down:** Expanding a hierarchy to reveal a more detailed grouping.
- **Drill-through:** Opening authorized underlying records represented by an aggregate cell.
- **Fact grain:** What one row in an analytical fact represents.
- **Measure:** A numeric or categorical business value calculated or summarized by the pivot.
- **Non-additive measure:** A measure that cannot be safely summed across one or more dimensions, such as a percentage or ratio.
- **Semantic layer:** The governed business definition of datasets, fields, measures, calculations and access rules.
- **Snapshot measure:** A value representing a point in time, such as an ending receivable balance or occupancy snapshot.
- **Suppression:** Hiding or generalizing results where an aggregate could reveal restricted information.

---

**Document note:** This proposal is aligned to the current 11-app Campus One concept. App scope, personas, source-system coverage, metric definitions, legal permissions and delivery priority remain subject to validation with the relevant Campus Apartments business, finance, technology, privacy and operational owners. The document does not imply that any proposed integration or data access has been approved or implemented.
