# Campus Insights --- Persona UX Wireframes & Operating Cadence

**Document ID:** CI-UX-PER-001\
**Version:** 0.1 --- Conceptual UX baseline\
**Date:** December 6, 2026\
**Status:** Proposed design for an independent synthetic demonstration;
not approved or validated by Campus Apartments.

## Purpose

This package translates the 16 responsibility-based personas into daily,
weekly and monthly operating journeys and low-fidelity desktop workspace
wireframes. It closes the loop between user goals, screen components,
API capabilities, semantic metrics, data sources and permissions.

All figures shown in the PNGs are placeholders. No real Campus
Apartments data, employee workflows or internal systems are represented.
Persona responsibilities and cadences are design assumptions to validate
with authorized stakeholders.

## Product design principles

1.  Design around work and decisions, not generic dashboard categories.
2.  Daily = operate/respond; weekly = manage/improve; monthly =
    explain/plan.
3.  One shared application shell, with different workspace priorities
    and scopes.
4.  Every important metric displays period, basis, freshness and
    definition.
5.  Every exception links to an accountable owner, due date, status and
    follow-up.
6.  UI visibility is not authorization: the API enforces role, scope and
    operation permissions.
7.  The PWA coordinates insight and follow-up; source systems remain
    authoritative for leases, accounting, payments, procurement and
    maintenance unless a separately approved write-back workflow exists.
8.  Do not turn missing, stale or uncertified data into zero or silently
    imply completeness.

## Shared application shell

-   **Global header:** Campus Insights identity, workspace/persona
    switcher, global search, notifications, user menu.
-   **Context bar:** authorized
    portfolio/region/property/entity/partner/project scope, academic
    year/term, reporting period, comparison basis.
-   **Primary navigation:** Home, Performance, Work Queue, Analysis,
    Reports, Data/Definitions (permission-aware).
-   **Workspace body:** role-specific KPI strip, cadence task panel,
    exception/action queue, trends and drill-downs.
-   **Trust indicators:** current/stale/partial/uncertified/illustrative
    state, source timestamp, metric definition, scope and period.
-   **Responsive behavior:** desktop for analysis and review; mobile for
    alert triage, field status, quick notes and action updates. Do not
    merely shrink complex tables.

## Cadence model

  -----------------------------------------------------------------------
  Cadence                 User question           Primary experience
  ----------------------- ----------------------- -----------------------
  Daily                   What changed, what      Briefing, exception
                          needs attention, what   queue, task list, quick
                          must I do?              action

  Weekly                  Are we on track, where  Comparison, trend,
                          are trends emerging,    coaching/review, action
                          who needs help?         follow-up

  Monthly                 What happened, why,     Period review, variance
                          what is the forecast,   explanation, forecast,
                          what must be            report and decision
                          planned/reported?       
  -----------------------------------------------------------------------

## Persona wireframe inventory

Each individual PNG is a low-fidelity layout concept for that persona.
The daily/weekly/monthly cards below each persona specify the goals and
typical tasks.

------------------------------------------------------------------------

## P01 --- Executive Leadership

**Accountability:** Enterprise direction, portfolio outcomes, risk and
capital allocation

### Daily goals

-   Review material portfolio movements, critical risks, decisions
    awaiting attention and data freshness.
-   Drill into the few properties or business lines driving material
    deviations; assign executive follow-up.
-   Review urgent escalations and confirm ownership of decisions.

### Weekly goals

-   Review portfolio trajectory against plan, regional/property
    outliers, action completion and emerging exposure.
-   Compare leasing, occupancy, NOI, operating risk and capital-project
    trends.
-   Set priorities and remove cross-functional blockers.

### Monthly goals

-   Review actuals versus budget/forecast, NOI bridges, strategic
    options and capital allocation proposals.
-   Approve management priorities and document decisions, assumptions
    and accountable owners.
-   Review enterprise performance narrative and board/ownership-ready
    reporting.

### Proposed home workspace: Executive cockpit

Portfolio scorecard; material movements; exception/decision queue; trend
and variance drill-down; executive briefing.

**Technical support:** Executive dashboard; portfolio KPI and financial
endpoints; exception/action APIs; governed AI summary.

**Authorization:** PORTFOLIO.READ; FINANCE.READ; scoped executive
actions; sensitive data controls.

**Wireframe:** `PNG/P01_Executive_Leadership.png`

------------------------------------------------------------------------

## P02 --- COO / Portfolio Operations

**Accountability:** Consistent operating execution across regions and
properties

### Daily goals

-   Triage critical site/service issues, readiness risks, escalations
    and overdue operating actions.
-   Review occupancy/availability, turns, maintenance and service
    exceptions.
-   Route blockers to regional or functional owners.

### Weekly goals

-   Compare properties and regions on execution, service, readiness,
    staffing/cost signals and action closure.
-   Identify repeat issues and coach regional leaders.
-   Review operational standards and escalations.

### Monthly goals

-   Lead operating review across properties; assess cost, service,
    occupancy and execution against plan.
-   Agree improvement priorities, resources and accountable owners.
-   Review recurring issue trends and operating effectiveness.

### Proposed home workspace: Operations command center

Cross-property exception queue; regional comparison; readiness/turns;
service and cost trends; action accountability.

**Technical support:** Operations dashboard;
occupancy/facilities/expense endpoints; exceptions and actions.

**Authorization:** OPERATIONS.READ; scoped property/region access;
ACTIONS.WRITE where delegated.

**Wireframe:** `PNG/P02_COO_-_Portfolio_Operations.png`

------------------------------------------------------------------------

## P03 --- CFO / Controller / FP&A

**Accountability:** Financial integrity, close, planning, liquidity and
performance

### Daily goals

-   Monitor close/data exceptions, unusual spend, receivables/cash
    movements and material forecast changes.
-   Check refresh status and reconcile high-impact anomalies.
-   Assign finance review items.

### Weekly goals

-   Review collections, spend run-rate, commitments, forecast movement
    and account/property variances.
-   Investigate drivers and confirm mapping or accrual issues.
-   Prepare forecast updates and close readiness.

### Monthly goals

-   Close and reconcile period results; explain revenue, expense and NOI
    variances.
-   Reforecast, assess liquidity/working capital and review budget
    performance.
-   Publish controlled financial reports and sign-off evidence.

### Proposed home workspace: Finance cockpit

Close status; actual/budget/forecast; NOI and variance bridge;
AR/collections; account drill-down; reconciliation queue.

**Technical support:** Finance summary, P&L, variance, forecast,
receivables and cash application APIs.

**Authorization:** FINANCE.READ; restricted entity/property scope;
REPORTS.EXPORT; approval separation.

**Wireframe:** `PNG/P03_CFO_-_Controller_-_FP&A.png`

------------------------------------------------------------------------

## P04 --- Asset Manager / Investment

**Accountability:** Asset plans, NOI drivers, valuation inputs and
investment outcomes

### Daily goals

-   Watch asset watchlist for plan deviations, leasing/occupancy risk,
    capex milestones and NOI exposure.
-   Review asset actions and upcoming decision gates.
-   Escalate material changes.

### Weekly goals

-   Review NOI drivers, rent/occupancy, expense run-rate, capital
    progress and asset-plan actions.
-   Compare asset performance to underwriting and peer cohorts.
-   Challenge forecast assumptions with operating teams.

### Monthly goals

-   Review asset business plan, forecast, capex, valuation inputs and
    hold/renovate/reposition options.
-   Assess plan variance and investment outcomes.
-   Document recommendations, assumptions and approvals required.

### Proposed home workspace: Asset watchlist

Asset plan scorecard; NOI drivers; underwriting comparison;
capex/project milestones; scenario and decision log.

**Technical support:** Asset performance/scenario and development
project APIs; finance and occupancy analytics.

**Authorization:** PORTFOLIO.READ; FINANCE.READ; scoped asset/ownership
access; scenario permissions.

**Wireframe:** `PNG/P04_Asset_Manager_-_Investment.png`

------------------------------------------------------------------------

## P05 --- Regional Manager

**Accountability:** Performance and execution across assigned properties

### Daily goals

-   Prioritize weak properties, critical exceptions, leasing pace gaps,
    readiness and overdue actions.
-   Review property manager updates and reassign/escalate blockers.
-   Check near-term occupancy and service risks.

### Weekly goals

-   Run property comparison and coaching review; examine leasing funnel,
    renewals, turns, work orders and spend.
-   Agree recovery actions with property managers.
-   Track action completion and repeat performance issues.

### Monthly goals

-   Explain regional financial/operating results, forecast and budget
    variances.
-   Set next-month priorities, staffing/resource requests and property
    improvement plans.
-   Review regional targets and performance trends.

### Proposed home workspace: Regional performance board

Property ranking/outliers; regional KPIs; leasing/occupancy; action
ownership; property drill-down and coaching notes.

**Technical support:** Regional dashboard;
leasing/occupancy/facilities/finance endpoints; action APIs.

**Authorization:** PORTFOLIO.READ; assigned region/property scopes;
ACTIONS.WRITE.

**Wireframe:** `PNG/P05_Regional_Manager.png`

------------------------------------------------------------------------

## P06 --- Property Manager

**Accountability:** Daily property operations, resident service, leasing
coordination and cost control

### Daily goals

-   Start-of-day property pulse: availability, arrivals/move-ins, turns,
    open work orders, lead/lease exceptions and critical actions.
-   Prioritize make-ready blockers and resident-impacting/safety work.
-   Update assigned actions and communicate status.

### Weekly goals

-   Plan upcoming leasing, renewals, turns, vendor work and staffing;
    review property trends and unresolved issues.
-   Review lead conversion, occupancy, work-order SLA and controllable
    expenses.
-   Coordinate follow-ups with regional, leasing and facilities teams.

### Monthly goals

-   Explain property results against budget and operating targets;
    review rent, occupancy, concessions, expenses and NOI drivers.
-   Plan next period staffing, maintenance, leasing and vendor
    priorities.
-   Review recurring service issues and action outcomes.

### Proposed home workspace: Property daily workspace

Today queue; property KPI strip; availability/turn calendar; work
orders; lead/renewal alerts; action list; quick notes.

**Technical support:** Property dashboard; property/inventory, leasing,
occupancy, work-order, turn, expense and action APIs.

**Authorization:** OPERATIONS.READ plus LEASING.READ as granted;
property-scoped; ACTIONS.WRITE.

**Wireframe:** `PNG/P06_Property_Manager.png`

------------------------------------------------------------------------

## P07 --- Leasing Operations Manager

**Accountability:** Leasing strategy, pipeline, pricing/concessions and
renewals

### Daily goals

-   Clear lead/lease bottlenecks, aging pipeline stages, cancellations
    and urgent follow-up exceptions.
-   Monitor pace versus target and near-term inventory exposure.
-   Escalate operational blockers affecting leasing.

### Weekly goals

-   Review pace curves, funnel conversion, stage aging, renewal
    pipeline, rent realization and team/property comparisons.
-   Coach teams and adjust follow-up tactics within approved policy.
-   Track recovery actions.

### Monthly goals

-   Reforecast demand, leasing pace and renewals; review rent/concession
    outcomes and target attainment.
-   Recommend process or pricing review with authorized decision-makers.
-   Publish monthly leasing performance commentary.

### Proposed home workspace: Leasing performance center

Pace and target; funnel conversion; stage aging; cancellations;
renewals; rent/concessions; property/team comparisons.

**Technical support:** Leasing summary, pace, funnel, aging,
cancellation, rent realization and renewal APIs.

**Authorization:** LEASING.READ; scoped properties/regions;
ACTIONS.WRITE where delegated.

**Wireframe:** `PNG/P07_Leasing_Operations_Manager.png`

------------------------------------------------------------------------

## P08 --- Leasing / Business Analyst

**Accountability:** Trusted analysis, data validation, forecasts,
reports and insight

### Daily goals

-   Validate refreshes, investigate data-quality anomalies and answer
    priority business questions.
-   Monitor metric certification and incomplete datasets.
-   Prepare concise analysis with source and caveats.

### Weekly goals

-   Build reusable saved views; compare cohorts, properties, terms and
    channels; reconcile KPI movements.
-   Publish weekly analysis and identify emerging patterns.
-   Support stakeholder review.

### Monthly goals

-   Prepare monthly variance analysis, forecasts, management packs and
    metric reconciliation.
-   Maintain reusable reports and document assumptions/definitions.
-   Review forecast accuracy and data quality.

### Proposed home workspace: Analytics workbench

Query/filter builder; metric glossary; chart/table explorer; cohort
comparison; saved views; export and commentary draft.

**Technical support:** Reference/analytics/report/export APIs; metric
definitions; data-quality endpoints.

**Authorization:** Approved domain READ permissions; REPORTS.EXPORT; no
bypass of row-level scope.

**Wireframe:** `PNG/P08_Leasing_-_Business_Analyst.png`

------------------------------------------------------------------------

## P09 --- Marketing Analyst

**Accountability:** Demand generation, channel economics and market
positioning

### Daily goals

-   Monitor lead volume, source mix, campaign spend anomalies and sudden
    conversion changes.
-   Flag channel or campaign performance requiring attention.
-   Check attribution/data completeness.

### Weekly goals

-   Compare channel quality, campaign cohorts, cost per lead/lease,
    funnel conversion and market context.
-   Recommend campaign allocation changes for approval.
-   Review test results and lead quality.

### Monthly goals

-   Reallocate planned budget based on qualified demand and cost
    outcomes.
-   Prepare campaign plan and monthly ROI commentary.
-   Review seasonality, market positioning and forecast assumptions.

### Proposed home workspace: Demand & channel workspace

Lead/source trend; campaign spend; funnel quality; cost per lead/lease;
market context; attribution confidence.

**Technical support:** Marketing channels and leasing funnel APIs; spend
and property/market dimensions.

**Authorization:** LEASING.READ plus marketing scope; FINANCE.READ for
spend where granted.

**Wireframe:** `PNG/P09_Marketing_Analyst.png`

------------------------------------------------------------------------

## P10 --- University Partnership / P3 Manager

**Accountability:** Campus relationships, obligations, partner outcomes
and project economics

### Daily goals

-   Track critical partner commitments, due dates, issues, project
    milestones and reporting requests.
-   Escalate overdue obligations or partner-impacting exceptions.
-   Record follow-up and evidence references.

### Weekly goals

-   Review partner scorecards, project progress, open issues, milestone
    delivery and upcoming commitments.
-   Coordinate internal owners and prepare partner meeting brief.
-   Track resolution of partner concerns.

### Monthly goals

-   Prepare approved partner performance reports and review agreement
    obligations, project economics and outcomes.
-   Assess upcoming deliverables and relationship priorities.
-   Coordinate controlled disclosure/approval.

### Proposed home workspace: Partnership portfolio

Partner/property map; obligation calendar; milestone tracker; partner
KPI scorecard; issue and report readiness.

**Technical support:** Partnership and obligation APIs;
development/project and report workflow APIs.

**Authorization:** PARTNER.READ; partner-specific scopes; external
disclosure approval; ACTIONS.WRITE.

**Wireframe:** `PNG/P10_University_Partnership_-_P3_Manager.png`

------------------------------------------------------------------------

## P11 --- Facilities / Maintenance Leader

**Accountability:** Work orders, turns, safety, service levels and asset
condition

### Daily goals

-   Triage safety-critical and resident-impacting work, overdue priority
    tickets and move-in readiness blockers.
-   Review technician/vendor assignments and urgent parts/service
    blockers.
-   Update work status and escalate.

### Weekly goals

-   Manage backlog aging, SLA attainment, turns, preventive maintenance
    and repeat failures.
-   Compare property/vendor performance and plan labor/capacity.
-   Coordinate readiness for upcoming move-ins.

### Monthly goals

-   Review maintenance spend, unit-turn cost/time, recurring asset
    failures and lifecycle needs.
-   Plan preventive work and capital recommendations.
-   Report SLA and service outcomes.

### Proposed home workspace: Facilities & readiness board

Priority work queue; SLA/aging; turn board; readiness timeline;
recurring failure and vendor view; cost trends.

**Technical support:** Work orders, turns, maintenance SLA, expense and
vendor analytics APIs.

**Authorization:** OPERATIONS.READ; assigned property scopes;
ACTIONS.WRITE; safety data restricted as required.

**Wireframe:** `PNG/P11_Facilities_-_Maintenance_Leader.png`

------------------------------------------------------------------------

## P12 --- Procurement / Vendor Manager

**Accountability:** Spend governance, vendor value, contracts and
purchasing

### Daily goals

-   Clear urgent vendor/contract/approval blockers and identify unusual
    spend or service issues.
-   Monitor expiring agreements and critical supplier risks.
-   Route issues to authorized approvers.

### Weekly goals

-   Review vendor performance, spend concentration, category trends,
    contract expiries and service commitments.
-   Compare properties and sourcing categories; follow up with owners.
-   Track savings initiatives and vendor remediation.

### Monthly goals

-   Review category spend versus budget, sourcing pipeline, contract
    renewals and vendor scorecards.
-   Prepare sourcing/renewal recommendations and realized-savings
    review.
-   Identify data/control gaps.

### Proposed home workspace: Vendor & spend workspace

Vendor scorecard; spend by category/property; contract calendar;
commitments; performance/SLA; anomaly queue.

**Technical support:** Expense/vendor performance APIs; current
procurement contract/PO detail is a known extension area.

**Authorization:** FINANCE.READ / OPERATIONS.READ as granted;
procurement scope; approval authority separate.

**Wireframe:** `PNG/P12_Procurement_-_Vendor_Manager.png`

------------------------------------------------------------------------

## P13 --- Development / Capital Projects Leader

**Accountability:** Project cost, schedule, risk, change control and
stabilization

### Daily goals

-   Review milestone slippage, cost exposure, overdue decisions, change
    requests and critical path blockers.
-   Update project risk/action status and escalate.
-   Check handoff/stabilization dependencies.

### Weekly goals

-   Review schedule, budget, commitments, change orders,
    forecast-at-completion and risk register.
-   Coordinate vendors, asset management, finance and operations.
-   Resolve blockers and monitor recovery plans.

### Monthly goals

-   Prepare cost-to-complete and capex forecast; explain variance and
    contingency use.
-   Review project gate approvals, delivery and stabilization readiness.
-   Report project portfolio performance.

### Proposed home workspace: Capital project control room

Project portfolio; milestone timeline; budget/actual/commitment;
forecast at completion; change/risk log; handoff readiness.

**Technical support:** Development projects, milestones, capital cost
and finance APIs; richer PO/change-order detail may need extension.

**Authorization:** PORTFOLIO.READ; FINANCE.READ; project scope; approval
permissions separated.

**Wireframe:** `PNG/P13_Development_-_Capital_Projects_Leader.png`

------------------------------------------------------------------------

## P14 --- Investor / Ownership Reporting

**Accountability:** Approved reporting to funds, owners, lenders and JV
stakeholders

### Daily goals

-   Track reporting requests, missing inputs, period status and approval
    blockers.
-   Monitor restricted report packages and distribution deadlines.
-   Keep audience/scope controls visible.

### Weekly goals

-   Reconcile property/entity inputs, reporting basis, exceptions and
    reviewer comments.
-   Coordinate finance/asset owners and approval workflow.
-   Prepare draft package status.

### Monthly goals

-   Produce approved period reports, reconcile definitions and reporting
    basis, obtain sign-off and distribute to authorized recipients.
-   Maintain version, evidence, delivery and retention history.
-   Review reporting calendar.

### Proposed home workspace: Restricted reporting center

Audience-specific package list; entity/vehicle scope; period status;
review/approval steps; delivery log; version history.

**Technical support:** Report definitions/schedules/exports;
finance/asset metrics; controlled approval and distribution services.

**Authorization:** PARTNER.READ or dedicated investor scope; strict
entity/vehicle entitlements; REPORTS.EXPORT; approval audit.

**Wireframe:** `PNG/P14_Investor_-_Ownership_Reporting.png`

------------------------------------------------------------------------

## P15 --- CIO / Data / Platform Administrator

**Accountability:** Data trust, architecture, security, integrations and
platform operations

### Daily goals

-   Monitor pipeline/API health, failed refreshes, access failures,
    security signals and platform incidents.
-   Triage service/data incidents and communicate impact.
-   Check critical dataset freshness.

### Weekly goals

-   Review data quality, reconciliation, pipeline failures, access
    changes, release health and integration backlog.
-   Resolve recurring issues and certify data/metric changes.
-   Review usage and service performance.

### Monthly goals

-   Review adoption, availability, performance, cost, access
    certification and control evidence.
-   Prioritize technical roadmap, resilience and integration work.
-   Review AI/data governance and platform lifecycle.

### Proposed home workspace: Data & platform operations

Service health; refresh monitor; data-quality rules/results; lineage;
access review; metric certification; usage/cost.

**Technical support:** Data health, dataset refresh, data quality,
metric certification and health APIs.

**Authorization:** ADMIN.DATA; privileged admin role; audited
break-glass and separation of duties.

**Wireframe:** `PNG/P15_CIO_-_Data_-_Platform_Administrator.png`

------------------------------------------------------------------------

## P16 --- Legal / Risk / Compliance

**Accountability:** Contract obligations, legal exposure, policy
controls and compliance

### Daily goals

-   Monitor critical obligations, deadlines, incidents and escalations.
-   Review overdue remediation and evidence gaps.
-   Ensure restricted information is only visible to authorized users.

### Weekly goals

-   Follow remediation plans, contract obligation owners, incident
    trends and control exceptions.
-   Review upcoming deadlines and evidence quality.
-   Coordinate with business owners and counsel.

### Monthly goals

-   Review obligation/control evidence, disclosure and privacy issues,
    recurring risk themes and audit readiness.
-   Report compliance status and recommend control improvements.
-   Review retention and access controls.

### Proposed home workspace: Restricted obligations & risk

Obligation register; due-date calendar; control/evidence status;
restricted issue queue; remediation owner and audit trail.

**Technical support:** Partnership/obligation, action, audit and
data-governance APIs; legal evidence repository is a known extension.

**Authorization:** Restricted LEGAL/RISK permissions; least privilege;
purpose limitation; audit and disclosure controls.

**Wireframe:** `PNG/P16_Legal_-_Risk_-_Compliance.png`

------------------------------------------------------------------------

## Shared technical-to-UX traceability

  -----------------------------------------------------------------------------------------------------------------------------------------
  UX capability     Proposed API support  Data/semantic support                UX contract
  ----------------- --------------------- ------------------------------------ ------------------------------------------------------------
  Identity and      `/me`, `/workspace`,  `app.AppUser`, roles, scopes,        Persona is a responsibility profile; multiple roles do not
  workspace         `/navigation`         preferences                          automatically broaden data scope

  Filters and       `/filters/context`,   Region, market, property, entity,    Only authorized filter values are returned; selected context
  context           reference endpoints   academic term dimensions             persists through drill-down

  Dashboard         Persona dashboard     Governed semantic views and metric   Composite response supports first paint; widgets share
  composition       endpoints             definitions                          response metadata

  Leasing and       Leasing summary,      Prospect/application/lease/renewal   Cohort, date basis, denominator and target must be explicit
  renewals          pace, funnel, stage   facts and leasing pace               
                    aging, cancellations,                                      
                    rent realization,                                          
                    renewal endpoints                                          

  Occupancy and     Occupancy summary,    Inventory, lease allocation,         Bed/unit denominator and effective date are explicit
  availability      trend and             operating snapshots, turns           
                    availability                                               
                    endpoints                                                  

  Finance and NOI   Finance summary, P&L, Financial transactions, budget,      Actual, budget, forecast, accrual, commitment and recognized
                    variance, NOI,        forecast, receivables and cash facts revenue remain distinct
                    account detail,                                            
                    forecast,                                                  
                    receivables, cash                                          
                    applications                                               

  Facilities        Work orders, turns    Work orders/events, turns,           Priority, aging, SLA clock and readiness impact are visible
                    and maintenance SLA   property/unit dimensions             
                    endpoints                                                  

  Actions and       Exception/action CRUD `app.Exception`, `app.ActionItem`,   Owner, due date, status, history and permission checks
  exceptions        and comments          comments and audit                   

  Reporting         Report definitions,   Report metadata, approved semantic   Audience, scope, period, approval, version and delivery
                    schedules, export     measures                             audit
                    jobs/downloads                                             

  Data trust        Data health, refresh, `ops` pipeline, refresh, quality and Current/stale/partial/uncertified/unavailable/illustrative
                    quality and metric    metric metadata                      state is visible
                    certification                                              

  Governed AI       AI ask endpoint       Same semantic/API layer and          Answers cite supporting metrics/data and inherit user scope;
                                          authorized documents                 AI cannot grant permissions
  -----------------------------------------------------------------------------------------------------------------------------------------

### Identifier and security invariants

-   Every SQL primary and foreign key remains `BIGINT` internally.
-   Every API-addressable resource uses a distinct `PublicId` GUID.
-   Never expose BIGINT surrogate keys in URLs, DTOs, browser state,
    exports, logs visible to users, AI tools or notifications.
-   GUIDs are identifiers, not authorization tokens.
-   Enforce JWT identity, permission, organizational scope and operation
    authorization in the API/data layer.
-   Investor/partner and legal/risk workspaces require especially strict
    audience and scope controls.

## Known technical coverage gaps to expose in the UX

The wireframes should not disguise incomplete source coverage. The
existing synthetic model is a useful baseline, but deeper production
workflows may require: - Purchase orders, invoices, contract parent/line
structures, sourcing events and approval chains. - Richer vendor
contract obligations and legal evidence/document repository. - Inventory
status event history and more detailed make-ready workflow. - Investor
distributions, ownership waterfalls, lender covenants and disclosure
package controls. - Utility metering, staffing/labor scheduling and more
granular maintenance asset-condition history. - Explicit approval,
delegation, segregation-of-duties and external distribution services.

Where a gap exists, the screen should show a capability state such as
**Not connected**, **Not in current data scope**, **Awaiting approval**,
or **Data incomplete**---not fabricate a value.

## UX acceptance checklist

-   [ ] User sees only authorized personas, scopes, navigation and data.
-   [ ] Multiple personas can be assigned without implicit scope
    expansion.
-   [ ] Global context persists from dashboard to drill-down and back.
-   [ ] Every KPI has a metric definition, period, comparison basis and
    freshness.
-   [ ] Missing data is not rendered as zero.
-   [ ] Stale, partial, uncertified and illustrative data are visibly
    distinguished.
-   [ ] Every exception/action has a clear owner, due date, status and
    history.
-   [ ] Every consequential action is permission-checked and audited.
-   [ ] External reports have audience, scope, approval and delivery
    history.
-   [ ] Desktop and mobile layouts support their intended tasks and
    accessibility.
-   [ ] AI answers use authorized services, show evidence and state
    uncertainty.
-   [ ] Persona workflows pass daily, weekly and monthly scenario
    walkthroughs.

## Recommended design and validation sequence

1.  Finalize shared shell, navigation, global context and trust
    indicators.
2.  Detail P06 Property Manager and P05 Regional Manager as the
    operational reference journeys.
3.  Detail P07 Leasing Operations and P03 Finance to validate high-value
    analytical workflows.
4.  Complete the remaining specialist and executive workspaces.
5.  Run role-by-role daily/weekly/monthly walkthroughs using synthetic
    data.
6.  Trace every displayed metric, action and interaction to API
    operation, semantic definition, source grain, permission and test.
7.  Update OpenAPI, SQL schema and implementation backlog where the UX
    exposes a missing contract.

## Important status

These are **conceptual wireframes and proposed operating journeys**, not
user-tested or stakeholder-approved UX. The next validation step is
structured walkthroughs with representative users and data owners,
followed by iteration.
