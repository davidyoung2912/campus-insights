# Campus Insights — 12 Must-Have Feature Wins for Each of the 16 Personas

**Scope:** 16 personas × 12 capabilities = **192 persona-specific feature wins**  
**Status:** Proposed product feature baseline for refinement and backlog traceability; not approved or validated by Campus Apartments.  
**Product posture:** Entrata remains the system of record in the initial phase. Campus Insights is the cross-system intelligence, decision-support and action-coordination layer.

---

## 1. Executive summary

This catalogue translates the established Campus Insights persona model into twelve concrete capabilities per role. It is intended to bridge the product vision, persona UX, stakeholder sponsorship strategy, Mycroft monitoring, Winston assistance and the engineering backlog.

The design principle is **one shared business information model, sixteen role-specific decision experiences and one common exception/action lifecycle**. Campus Insights should not become sixteen separate mini-applications or sixteen decorative dashboards. Each persona should receive a tailored workspace over shared certified measures, Mycroft findings and Winston capabilities, while authorization remains enforced by the server.

### What “must-have win” means

Each item is a mature-product capability that should exist for Campus Insights to credibly serve that persona. Each feature should:

- support a recurring decision or responsibility in the persona’s daily, weekly, monthly or academic-year cadence;
- produce an observable business or workflow benefit, not merely another screen;
- use governed information with source, period, scope and freshness context;
- provide a path from insight to accountable follow-up where action is appropriate; and
- respect the persona’s access rights and decision authority.

**These 192 capabilities are not all first-release commitments.** Several domains—finance, procurement, development, investor reporting, P3 agreements, marketing spend and legal evidence—may require approved source systems beyond Entrata. Their inclusion means Campus Insights should ultimately support the decision, not that Entrata’s API necessarily provides the required data.

### Data-source notation

- **[E] Entrata candidate:** potentially obtainable through Entrata APIs, data-share or approved event mechanisms, subject to Campus Apartments’ entitlement, endpoint coverage, rate limits, data rights and field validation.
- **[X] Other approved source:** likely requires an accounting, budgeting, CRM/marketing, procurement, project, document, market-data or other source.
- **[CI] Campus Insights-native:** functionality Campus Insights itself must provide, such as its canonical model, workflow, governance, monitoring, reporting, AI orchestration or audit.
- Combined tags mean that a feature joins multiple approved sources and native Campus Insights logic.

These are planning hypotheses, not certified endpoint mappings. Before implementation, validate source, field, entitlement, refresh rate, quality, ownership and contractual permission. When data is unavailable, show an explicit state such as `Not connected`, `Not in current scope`, `Awaiting approval`, `Partial`, `Stale` or `Not supported`.

---

## 2. Stakeholder-to-persona alignment

The following mapping applies the stakeholder sponsorship analysis to the established product personas. It is a recommended pitch map, not a statement of formal reporting lines or actual permission assignments.

| Stakeholder | Primary persona alignment | What the feature set should prove |
|---|---|---|
| David Adelman, CEO | P01 | Proprietary operating advantage, scalable management leverage and disciplined investment gates. |
| Daniel Bernstein, President & Chief Investment Officer | P01, P04 | Portfolio performance, asset strategy, investment-to-operations feedback and capital allocation. |
| Andrew Marshall, EVP & Chief Information Officer | P15, with P01/P02 consumers | Controlled architecture, integration reliability, quota discipline, security and governed AI. |
| Rebecca (Becky) Apriceno, Director of Entrata Systems & Data Migrations | P15, with P06/P07 data domains | Entrata-respectful integration, reliable mappings, migration continuity and less manual reporting friction. |
| Miles H. Orth, EVP & COO | P02 | Cross-property execution, resident service, operating standards and lower frontline friction. |
| Cara Castelli, VP of Operations | P02, P05, P06, P11 | Earlier exception detection, make-ready/turn execution and operating signals connected to asset performance. |
| Scott Caliguire, AVP of Asset Management | P04, P03 | Reconciled KPIs, NOI drivers, asset-plan variance and measurable financial outcomes. |
| James A. Smith III, EVP & CFO | P03, P14 | Financial integrity, close controls, forecast quality and credible ROI. |
| Heather Steinmiller, EVP & Chief Legal Officer | P16, P14, P15 | Data rights, AI governance, privacy, disclosure controls and defensible audit evidence. |
| Mark Schundler, EVP of Investments | P04 | Acquisition/underwriting comparisons and asset performance. |
| Warren Burke, EVP of Development | P13 | Cost/schedule control, governed changes and operations handoff. |
| Regional and property leaders | P05, P06 | Property comparisons, actionable exceptions, recovery plans and practical field workflows. |
| Leasing and marketing leaders | P07, P08, P09 | Leasing pace, conversion, retention, demand economics and source quality. |
| Facilities, procurement, university/P3 and reporting leaders | P10–P14 | Domain-specific obligations, service, spend, project and reporting controls. |

---

## 3. Shared product capabilities every persona depends on

Build these once and reuse them across all sixteen experiences:

1. **Identity and persona assignment:** many-to-many user/persona assignments; changing persona never broadens authorization.
2. **Scope-aware context:** authorized portfolio, fund, legal entity, region, property, project, university partner and reporting period.
3. **Certified metrics:** formulas, denominators, date basis, grain, owner, version and calculation tests.
4. **Visible data trust:** current, stale, partial, unavailable, uncertified and illustrative states are distinct.
5. **Evidence-backed findings:** every Mycroft finding carries source evidence, rule version, scope, materiality, confidence/completeness and recovery logic.
6. **Common action lifecycle:** owner, due date, status, comments, blockers, escalation, evidence and outcome.
7. **Grounded Winston assistance:** explain and investigate authorized facts; never invent official findings, severity or permissions.
8. **Human decision authority:** consequential decisions remain with authorized people; early releases focus on observe, recommend and prepare.
9. **Auditability:** access, approvals, exports, decisions and changes are recorded.
10. **Responsive PWA:** desktop for analysis/review; mobile for triage, field notes, quick updates and approvals.
11. **Controlled reporting:** exports retain audience, scope, period, definitions, freshness and approval history.
12. **Platform observability:** ingestion, API quotas, data freshness, CDC lag, worker failures, notification delivery and AI cost are visible.

---

## 4. Persona feature catalogue

### P01 — Executive Leadership

**Accountability:** Enterprise direction, portfolio outcomes, risk appetite and capital allocation.  
**Stakeholder alignment:** David Adelman (CEO); Daniel Bernstein (President & Chief Investment Officer).  
**Pitch emphasis:** A Campus-specific operating advantage that improves portfolio visibility, growth leverage and the quality and timing of major decisions.

1. **Executive portfolio pulse.** Present a single certified view of revenue, NOI, occupancy, leasing pace, collections, expense, capital exposure and material risk. Show period, scope, comparison basis and freshness. **Win:** Leadership sees the state of the business without waiting for separate departmental summaries. **Sources:** [E+X+CI]
2. **Material movement and exception ranking.** Rank changes by exposure, urgency, persistence, confidence and strategic relevance; consolidate related property signals. **Win:** Executives focus on the few issues requiring intervention, not an alert firehose. **Sources:** [E+X+CI]
3. **NOI and operating-driver bridge.** Decompose NOI movement into rent, occupancy, concessions, collections, expense categories and capital effects with calculation lineage. **Win:** Leadership understands why results moved and which operating levers matter. **Sources:** [E+X]
4. **Leasing and occupancy trajectory.** Compare signed, preleased, occupied, available and forecast inventory against term targets and historical leasing curves. **Win:** Developing occupancy and revenue exposure becomes visible early. **Sources:** [E]
5. **Forecast and scenario studio.** Compare governed base, upside and downside cases for rent, occupancy, concessions, collections, expenses, capital and timing; retain assumptions and versions. **Win:** Strategic choices can be evaluated consistently without confusing model output with approved budgets. **Sources:** [E+X+CI]
6. **Capital allocation decision book.** Present intervention proposals with expected cost, risks, alternatives, accountable owners, decision dates and post-decision outcomes. **Win:** Capital and management attention can be directed to opportunities with the strongest evidence. **Sources:** [X+CI]
7. **Portfolio concentration and risk map.** Visualize exposure by market, university, asset type, ownership vehicle, partner, vendor and operational dependency where modeled. **Win:** Leadership can recognize correlated exposure hidden in property-by-property reports. **Sources:** [E+X]
8. **Strategic initiative scorecard.** Track enterprise initiatives, milestones, owners, baselines, targets and realized outcomes. **Win:** Leadership knows whether strategic programs are being executed and delivering value. **Sources:** [CI+X]
9. **Executive decision and commitment register.** Record decisions, rationale, assumptions, approvals, owners, due dates and expected results; identify overdue commitments. **Win:** Important decisions remain connected to accountable execution. **Sources:** [CI]
10. **Executive briefing and meeting-pack generator.** Prepare daily briefs and weekly/monthly review packs from certified metrics, findings, prior decisions and open actions, with evidence links. **Win:** Preparation effort falls and leadership discussions become more consistent. **Sources:** [E+X+CI]
11. **Cross-domain drill-through.** Navigate from portfolio aggregates to region, property, contributing metrics and permitted source evidence while preserving context. **Win:** Leaders can challenge an explanation without losing the lineage of the number. **Sources:** [E+X+CI]
12. **Data trust and decision-confidence display.** Show freshness, completeness, reconciliation, sample size, metric definition and limitations beside KPIs and AI explanations. **Win:** Leaders know when information is decision-ready and when uncertainty matters. **Sources:** [CI]

**Acceptance test:** An executive can identify a material portfolio movement, drill into its contributing evidence, understand confidence and freshness, record a decision and assign accountable follow-up.

---

### P02 — COO / Portfolio Operations

**Accountability:** Consistent execution across regions and properties, service delivery, operating standards and capacity.  
**Stakeholder alignment:** Miles H. Orth (EVP & COO); Cara Castelli (VP of Operations).  
**Pitch emphasis:** Portfolio-wide operating execution and resident-service consistency, without adding work or another checklist for site teams.

1. **Portfolio operations command center.** Rank property and regional health across leasing, occupancy, readiness, maintenance, resident service, expenses and action closure. **Win:** The COO sees where operating leadership attention is needed across the portfolio. **Sources:** [E+X+CI]
2. **Standardized operating scorecards.** Apply governed definitions and configurable peer cohorts to operating indicators. **Win:** Properties can be compared consistently while respecting differences in asset type and market. **Sources:** [E+X+CI]
3. **Cross-functional exception and escalation queue.** Consolidate related events into parent findings with severity, impact, owner, due date, evidence, escalation and resolution history. **Win:** Fragmented email and meeting follow-ups become accountable work. **Sources:** [E+CI]
4. **Move-in and turn readiness portfolio monitor.** Track expected arrivals, bed/unit readiness, inspections, open work orders, blockers and days-to-ready. **Win:** Readiness issues can be escalated before they affect move-ins or resident experience. **Sources:** [E+CI]
5. **Leasing and renewal execution oversight.** Combine pace, pipeline aging, renewal status, cancellations and occupancy exposure with operating blockers. **Win:** Leaders can distinguish demand challenges from property execution problems. **Sources:** [E]
6. **Resident service trend monitor.** Consolidate approved service requests, repeat issues, response delays and feedback themes by property and issue type. **Win:** Recurring service problems become visible before they become larger portfolio issues. **Sources:** [E+X]
7. **Workload and capacity visibility.** Compare seasonal workload, task volumes, backlogs and staffing coverage where workforce data is approved. **Win:** Regional resources can be allocated against actual demand. **Sources:** [X+CI]
8. **Recurring root-cause analysis.** Identify repeated failures across properties, vendors and workflows; link recurrence to previous actions and outcomes. **Win:** The organization can move from recurring firefighting to measurable process correction. **Sources:** [E+X+CI]
9. **Operating standards and playbook controls.** Maintain approved standards, checkpoints and expected service levels; make deviations visible with documented exceptions. **Win:** Consistency improves without imposing identical processes on unlike properties. **Sources:** [CI+X]
10. **Regional intervention and resource assignment.** Assign support, owners, due dates and recovery actions to properties; track blockers and escalation. **Win:** Intervention becomes specific and measurable rather than informal. **Sources:** [CI]
11. **Operating initiative and benefits tracking.** Baseline initiatives and record targets, milestones and results; distinguish realized savings from redeployed capacity. **Win:** The COO can tell whether process improvements delivered value. **Sources:** [CI+E+X]
12. **Weekly and monthly operating review pack.** Generate a repeatable review of property trends, exceptions, aging actions, repeat causes and recoveries. **Win:** Reviews spend more time on decisions and less on compiling information. **Sources:** [E+X+CI]

**Acceptance test:** The COO can see the most important cross-property issues, understand their operational impact, assign intervention and track resolution without requiring site teams to maintain duplicate records.

---

### P03 — CFO / Controller / FP&A

**Accountability:** Financial integrity, close, budgeting, forecasting, liquidity, collections and performance reporting.  
**Stakeholder alignment:** James A. Smith III (EVP & CFO); controllers and FP&A leaders.  
**Pitch emphasis:** Reconciled financial truth, stronger close controls, better forecasts and credible measurement of financial benefit.

1. **Financial source reconciliation and control totals.** Reconcile imported balances and transactions to approved source reports; track account mapping, period and balance differences. **Win:** Campus Insights does not become a competing or unreconciled financial truth. **Sources:** [X+CI]
2. **Close calendar and period-readiness monitor.** Track close milestones, missing inputs, stale feeds, open reconciliations, review status and sign-offs by entity/property. **Win:** Close blockers become visible before they delay reporting. **Sources:** [X+CI]
3. **Actual, budget and forecast comparison.** Present actuals, approved budget, current forecast and prior forecast using consistent account, property and period mappings. **Win:** Finance sees where performance differs from plan and how expectations have moved. **Sources:** [X]
4. **Property P&L and NOI bridge.** Explain revenue, expense and NOI movement by account/property/period while distinguishing actuals, accruals, commitments and forecasts. **Win:** Operating activity is connected to financially recognized results. **Sources:** [X+E]
5. **Receivables and collections cockpit.** Monitor aging, collection trends, payment-application exceptions and approved risk groupings with restricted resident access. **Win:** Finance can prioritize collection exposure without exposing unnecessary resident data. **Sources:** [E+X]
6. **Lease-to-charge revenue integrity checks.** Compare authorized lease terms, scheduled charges and financial postings to identify potential missing, duplicate or inconsistent revenue. **Win:** Potential revenue leakage can be investigated using record-level evidence. **Sources:** [E+X]
7. **AP, invoices and commitments visibility.** Join approved invoices, purchase orders, commitments and payment status; flag unmatched or unusual items. **Win:** Finance can see obligations before they appear only in period results. **Sources:** [X]
8. **Cash and working-capital view.** Show approved cash, deposits, receivables and near-term obligations with timestamps and reconciliation state. **Win:** Liquidity discussions use current, traceable information. **Sources:** [X]
9. **Versioned forecast assumptions.** Retain forecast versions, assumption owners, changes, scenario comparisons and actual-versus-forecast accuracy. **Win:** Forecast changes become explainable and the forecasting process can improve. **Sources:** [X+CI]
10. **Variance investigation workbench.** Drill from financial variance to accounts, properties, transactions and related operating drivers; separate facts from hypotheses. **Win:** Analysts spend less time searching and more time validating actual drivers. **Sources:** [X+E+CI]
11. **Controlled financial reporting and sign-off.** Create approved report packages with metric versions, preparer/reviewer/approver workflow, export permissions and distribution history. **Win:** Financial reporting becomes repeatable, controlled and auditable. **Sources:** [X+CI]
12. **Financial lineage and data-quality dashboard.** Show source, transformation, account mapping, freshness, missing periods, reconciliation exceptions and certification status. **Win:** Data defects are found before they contaminate management reporting. **Sources:** [X+CI]

**Acceptance test:** Finance can reconcile a material KPI to approved source totals, explain a variance, identify unresolved data issues and produce a controlled report with review history.

---

### P04 — Asset Manager / Investment Management

**Accountability:** Asset plans, NOI drivers, valuation inputs, capital strategy and investment outcomes.  
**Stakeholder alignment:** Scott Caliguire (AVP of Asset Management); Mark Schundler (EVP of Investments); Daniel Bernstein.  
**Pitch emphasis:** Connect operating execution to asset performance, plan variance, intervention and investment outcomes.

1. **Asset business-plan and underwriting baseline.** Store approved assumptions for rent, occupancy, concessions, expenses, capital and timing with version, source and approval. **Win:** Current performance can be compared with the investment thesis and approved asset plan. **Sources:** [X+CI]
2. **NOI driver decomposition.** Break NOI movement into rent, occupancy, concessions, collections, expenses and one-time items using governed calculations. **Win:** Asset managers can identify which levers drive performance. **Sources:** [X+E]
3. **Leasing, rent and occupancy trajectory.** Show signed, preleased, occupied, available and renewal exposure against asset targets and comparable periods. **Win:** Potential underperformance becomes visible before period-end results. **Sources:** [E]
4. **Expense and operating benchmark analysis.** Compare controllable expense per bed/unit, vendor costs and maintenance trends against asset history and valid peer cohorts. **Win:** Expense opportunities can be identified without comparing unlike properties. **Sources:** [X+E]
5. **Capital expenditure and improvement tracking.** Tie approved capital projects, spend, schedule and operating impact to each asset’s plan. **Win:** Asset managers see whether investments are on schedule and whether benefits emerge. **Sources:** [X]
6. **Asset forecast and sensitivity model.** Model rent, occupancy, collections, expenses, capex and timing using explicit, versioned assumptions. **Win:** Options can be tested before asset-plan recommendations are made. **Sources:** [X+E+CI]
7. **Market and peer-cohort comparison.** Compare relevant properties by market, asset class, bed mix, academic calendar and maturity with methodology caveats. **Win:** Performance is interpreted in context instead of misleading raw rankings. **Sources:** [X+E]
8. **Asset watchlist and intervention workflow.** Rank assets by plan variance, NOI exposure, leasing risk, capital risk and unresolved actions; assign owners and dates. **Win:** Asset-management attention is focused where intervention could matter most. **Sources:** [E+X+CI]
9. **Hold, renovate, reposition and refinance scenario support.** Compare alternatives using approved assumptions, capital needs, expected operating changes and sensitivity analysis. **Win:** Investment recommendations become more consistent while humans retain investment authority. **Sources:** [X+CI]
10. **Asset risk and concentration monitoring.** Track market, university, physical-condition, partner, vendor and operating concentrations where data exists. **Win:** Asset-specific and correlated portfolio risks become visible earlier. **Sources:** [E+X]
11. **Investment committee and asset-review briefs.** Prepare decision briefs with thesis, actuals, forecast, alternatives, risks, assumptions and evidence. **Win:** Asset and investment decisions have consistent supporting information. **Sources:** [X+E+CI]
12. **Underwriting-to-outcome learning loop.** Compare approved underwriting and asset plans with realized leasing, expense, capex and NOI over time. **Win:** Campus builds institutional knowledge about assumptions and interventions that perform. **Sources:** [X+E+CI]

**Acceptance test:** An asset manager can compare an asset with its approved plan, identify the operating and financial drivers of variance, prepare an intervention case and later assess the outcome.

---

### P05 — Regional Manager

**Accountability:** Performance and execution across assigned properties, coaching, intervention and regional targets.  
**Stakeholder alignment:** Regional operations leaders; Cara Castelli and Miles Orth as senior sponsors.  
**Pitch emphasis:** Prioritized property intervention, consistent coaching and regional execution accountability.

1. **Regional performance board.** Summarize assigned properties with consistent leasing, occupancy, renewals, service, maintenance, expense and action indicators. **Win:** Regional leaders prioritize their portfolio without manually combining property reports. **Sources:** [E+X+CI]
2. **Daily ranked exception queue.** Prioritize regional issues by urgency, business impact, age, confidence and accountable owner. **Win:** Daily attention is directed to problems requiring intervention. **Sources:** [E+CI]
3. **Leasing pace and occupancy comparison.** Compare property pace curves, signed/preleased inventory, availability and targets by academic term. **Win:** The region can identify properties needing support before targets are missed. **Sources:** [E]
4. **Renewal and retention monitor.** Track expiration cohorts, offer timing, response, renewal conversion and unresolved follow-up. **Win:** Retention work becomes proactive rather than deadline-driven. **Sources:** [E]
5. **Turn and move-in readiness oversight.** Show arrivals, incomplete readiness steps, work-order blockers and properties at risk of missed deadlines. **Win:** Regional leaders can intervene before readiness problems affect residents or leasing. **Sources:** [E]
6. **Collections and receivables exception view.** Surface property collection trends, aged balances and follow-up status within approved access. **Win:** Emerging collections problems can be routed to the right owner. **Sources:** [E+X]
7. **Maintenance and resident-service comparison.** Compare priority work backlog, aging, SLA attainment and recurring service themes across sites. **Win:** Uneven service and repeat issues are easier to detect. **Sources:** [E+X]
8. **Controllable expense variance monitor.** Highlight unusual expense run-rate, vendor costs and budget variance with property/account drill-through. **Win:** Cost concerns can be addressed before month-end reporting. **Sources:** [X+E]
9. **Property visit and coaching workspace.** Capture field observations, commitments, coaching topics and follow-up actions against each property and visit date. **Win:** Field observations connect to subsequent performance and accountability. **Sources:** [CI]
10. **Action ownership and escalation.** Assign owners and due dates, record blockers, escalate overdue work and track closure across the region. **Win:** Regional commitments do not disappear into calls and emails. **Sources:** [CI]
11. **Property recovery plans and peer comparisons.** Create a baseline, target, milestones and valid peer comparison for underperforming properties; track progress. **Win:** Struggling sites receive structured, measurable support. **Sources:** [E+CI]
12. **Mobile field review and weekly briefing.** Provide mobile property summaries, quick notes, key exceptions and an automatically assembled weekly review. **Win:** Campus Insights is useful during property visits and operating reviews. **Sources:** [CI+E]

**Acceptance test:** A regional manager can identify the most important property gaps, inspect the evidence, coach or assign recovery work, and track whether performance improves.

---

### P06 — Property Manager / Community Leader

**Accountability:** Daily property operations, resident service, leasing coordination, inventory and cost control.  
**Stakeholder alignment:** Property managers and site teams; Cara Castelli and Miles Orth as executive sponsors.  
**Pitch emphasis:** A useful daily operating queue with no double entry and no unnecessary tool burden.

1. **Today’s property pulse.** Present arrivals, occupancy, availability, leasing exceptions, turns, priority work orders, resident issues and actions in one start-of-day view. **Win:** The manager knows what needs attention without opening multiple reports. **Sources:** [E+CI]
2. **Bed/unit availability truth.** Show inventory status, lease coverage, availability dates and readiness with source timestamps and clear status definitions. **Win:** Staff avoid acting on stale or contradictory availability information. **Sources:** [E]
3. **Move-in/move-out planner.** Calendar arrivals, departures, deadlines, dependencies and unresolved issues around the academic cycle. **Win:** Property work is organized around move-in and move-out timing. **Sources:** [E+CI]
4. **Turn and make-ready board.** Track units/beds, inspections, related work orders, vendor dependencies, readiness stages, blockers and days-to-ready. **Win:** The team sees exactly what prevents inventory from being ready. **Sources:** [E+CI]
5. **Leasing and renewal follow-up exceptions.** Surface aging leads, applications, lease execution and renewal tasks with an assigned next step within permission boundaries. **Win:** Important follow-up is less likely to fall between teams. **Sources:** [E]
6. **Priority work-order and resident-impact queue.** Highlight safety, habitability, move-in-impacting and overdue work with status, age and owner. **Win:** Work is prioritized by impact rather than ticket count alone. **Sources:** [E]
7. **Resident issue and service-pattern view.** Summarize recurring service concerns and approved feedback themes without exposing unnecessary personal information. **Win:** Service patterns become visible before complaints recur. **Sources:** [E+X]
8. **Vendor and controllable-expense exceptions.** Show unusual property spend, repeat vendor delays, missing approvals or cost/service anomalies where supported. **Win:** Local cost and vendor problems can be addressed with evidence. **Sources:** [X+E]
9. **Staffing and task coverage.** Display planned workload, peak-period demand, task ownership and coverage gaps where workforce data is approved. **Win:** Limited staff can be coordinated against actual operating demand. **Sources:** [X+CI]
10. **Property action and handoff queue.** Maintain tasks, owners, due dates, notes, evidence, blockers and handoffs across leasing, maintenance and regional teams. **Win:** Follow-up is visible without creating duplicate Entrata transactions. **Sources:** [CI]
11. **Mobile field capture and quick update.** Support quick notes, approved evidence/photo references, acknowledgements and escalation from property rounds. **Win:** The application is useful in the field, not only at a desktop. **Sources:** [CI]
12. **Winston daily operating assistant.** Provide an evidence-linked explanation of what changed, why it matters, who owns it and what can wait. **Win:** The manager receives useful prioritization rather than a generic chatbot or alert stream. **Sources:** [E+CI]

**Acceptance test:** A property manager can start the day, identify critical property issues, follow evidence to the source, record permitted follow-up and use the PWA on a phone without duplicating source-system data entry.

---

### P07 — Leasing Operations Manager

**Accountability:** Leasing strategy, funnel performance, team execution, pricing/concessions and renewals.  
**Stakeholder alignment:** Leasing operations leaders; Rebecca Apriceno and Andrew Marshall as technology/data stakeholders.  
**Pitch emphasis:** Leasing velocity, conversion, retention and operational blockers affecting leasing outcomes.

1. **Leasing pace and target curves.** Compare executed leases and preleasing against targets and historical term curves by property, bed type and time to move-in. **Win:** The manager sees whether the portfolio is on pace and where recovery is needed. **Sources:** [E]
2. **End-to-end leasing funnel.** Track leads, contacts, tours, applications, approvals and executed leases with explicit stage definitions and denominators. **Win:** Funnel leakage is visible instead of relying on a single lease count. **Sources:** [E]
3. **Lead response and stage-aging monitor.** Identify uncontacted or aging prospects by age, source, property and required next action. **Win:** Follow-up gaps can be found before demand is lost. **Sources:** [E]
4. **Tour/application/lease conversion analysis.** Compare tour-to-application, application-to-approval and approval-to-execution conversion by property and cohort. **Win:** Teams can target the stage that actually limits conversion. **Sources:** [E]
5. **Application fallout and cancellation analysis.** Track incomplete applications, cancellations and fall-through reasons where collected and permitted. **Win:** Teams can distinguish process friction from demand or pricing issues without unsupported assumptions. **Sources:** [E]
6. **Renewal pipeline and expiration risk.** Monitor upcoming expirations, offer timing, response, conversion and unresolved follow-up cohorts. **Win:** Retention work becomes proactive. **Sources:** [E]
7. **Rent realization and concession analysis.** Compare asking/effective rent, concession types and lease-term outcomes by property and cohort. **Win:** Pricing discussions use actual outcomes and documented policy boundaries. **Sources:** [E+X]
8. **Inventory-to-demand matching.** Link available beds/units, move-in dates, lease terms and expected demand to expose future inventory mismatches. **Win:** The team can understand whether pace aligns with inventory that can actually be leased. **Sources:** [E]
9. **Team and property productivity scorecard.** Compare response, tour, application and lease activity with volume and cohort context; avoid simplistic punitive rankings. **Win:** Managers can coach teams using fair, explainable measures. **Sources:** [E+CI]
10. **Weekly leasing plan and forecast.** Forecast pace using pipeline conversion, renewals, cancellations, inventory and timing; retain versions and assumptions. **Win:** Leasing plans become consistent and reviewable. **Sources:** [E+CI]
11. **Peer property and market benchmark.** Compare similar properties using market, academic calendar, asset and inventory context with clear caveats. **Win:** Local execution issues can be separated from market conditions. **Sources:** [E+X]
12. **Mycroft leasing-risk and Winston coaching.** Detect stalled cohorts and material pace gaps; explain evidence and prepare a human-reviewed recovery checklist. **Win:** Teams can act earlier without autonomously changing rents or making leasing decisions. **Sources:** [E+CI]

**Acceptance test:** The leasing manager can diagnose a pace or conversion gap by stage and property, identify the evidence-backed likely bottleneck and prepare a human-approved recovery plan.

---

### P08 — Leasing / Business Data Analyst

**Accountability:** Trusted analysis, metric validation, forecasting, reporting, cohort analysis and business insight.  
**Stakeholder alignment:** Leasing and business analysts; central reporting and operational decision-makers.  
**Pitch emphasis:** Certified analysis that replaces repeated spreadsheet reconstruction and accelerates business answers.

1. **Certified metric catalogue and glossary.** Define formulas, denominators, date bases, grain, owner, approved uses, tests and version history for each KPI. **Win:** Analysts stop recreating competing calculations in spreadsheets. **Sources:** [CI]
2. **Self-service analysis builder.** Select governed metrics, dimensions, filters, periods and comparisons without unrestricted direct SQL. **Win:** Routine questions can be answered faster while preserving common definitions. **Sources:** [CI]
3. **Cohort and academic-term analysis.** Create repeatable cohorts by market, property type, term, bed mix, lease timing and governed dimensions. **Win:** Comparisons become meaningful and reproducible. **Sources:** [E+CI]
4. **Record drill-through and lineage.** Move from charts/KPIs to permitted source records and show the transformation path and calculation inputs. **Win:** Analysts can validate outliers and explain where a number came from. **Sources:** [E+CI]
5. **Data freshness and quality workbench.** Display refresh, completeness, missing fields, duplicates, late arrivals, reconciliation and certification by dataset. **Win:** Data problems are found before conclusions are published. **Sources:** [CI+X]
6. **Forecasting and accuracy tracker.** Retain forecast versions, assumptions, actual outcomes, error measures and model comparisons by property and term. **Win:** Forecasts can improve and uncertainty remains explicit. **Sources:** [E+X+CI]
7. **Variance and anomaly investigation.** Compare actual movement with prior periods, budget, cohorts and expected ranges; separate observation from hypothesis. **Win:** Unusual changes can be investigated without overstating causation. **Sources:** [E+X+CI]
8. **Reusable saved views and report templates.** Save approved analyses, filters, calculation notes and visualizations for repeat use. **Win:** Recurring reporting effort is reduced. **Sources:** [CI]
9. **Governed export and sharing.** Export authorized reports with scope, definitions, filters, as-of time and classification metadata. **Win:** Analysis can be shared without losing context or bypassing access controls. **Sources:** [CI]
10. **Analyst annotation and commentary.** Attach assumptions, caveats, reviewer comments and approval state to a metric or report period. **Win:** Human explanation travels with the numbers. **Sources:** [CI]
11. **Winston analytical copilot.** Translate natural-language questions into supported analyses, explain calculations and cite approved metrics and records. **Win:** Analysts spend less time building routine views while retaining control over interpretation. **Sources:** [CI+E]
12. **Scheduled report delivery and review.** Schedule recurring report generation, assign reviewers and retain versions, delivery results and failure states. **Win:** Reporting becomes repeatable and auditable. **Sources:** [CI]

**Acceptance test:** An analyst can reproduce a KPI, compare a defensible cohort, drill to source evidence, export within scope and preserve the assumptions behind the result.

---

### P09 — Marketing / Demand-Generation Analyst

**Accountability:** Demand generation, channel economics, campaign performance and market positioning.  
**Stakeholder alignment:** Marketing/demand-generation leaders and analysts; Leasing Operations as a key partner.  
**Pitch emphasis:** Connect marketing spend and source quality to qualified prospects, tours and executed leases.

1. **Demand and source-mix dashboard.** Show leads and inquiries by source, campaign, property, market and period. **Win:** Marketing can see where demand originates and how the mix changes. **Sources:** [E+X]
2. **Campaign spend ingestion and reconciliation.** Bring approved media/agency costs into a consistent property/channel model and reconcile to finance. **Win:** Cost measures use credible spend rather than partial manual copies. **Sources:** [X]
3. **Cost-per-funnel-stage metrics.** Calculate cost per lead, qualified lead, tour, application and executed lease using explicit attribution windows. **Win:** Channel economics can be evaluated beyond raw lead volume. **Sources:** [E+X]
4. **Lead quality and attribution confidence.** Separate raw inquiries from qualified prospects and expose missing or ambiguous attribution. **Win:** Marketing avoids over-crediting channels that generate weak demand. **Sources:** [E+X+CI]
5. **Campaign cohort conversion analysis.** Compare inquiry-to-lease conversion by campaign, channel, property and elapsed time. **Win:** The team can identify channels that produce actual leasing outcomes. **Sources:** [E+X]
6. **Lead-handling speed and handoff analysis.** Measure response time, tour scheduling and leasing-team handoffs where events exist. **Win:** Marketing can identify whether conversion issues originate in lead quality or follow-up friction. **Sources:** [E]
7. **Budget allocation recommendation workspace.** Compare spend, conversion quality, seasonality and available inventory; prepare shifts for human approval. **Win:** Marketing allocation recommendations become evidence-based. **Sources:** [X+E+CI]
8. **Campus and market intelligence overlay.** Combine licensed/public enrollment, supply, competitor and demand indicators with provenance and observation dates. **Win:** Campaign plans are placed into a transparent market context. **Sources:** [X]
9. **Academic-calendar and seasonal demand forecast.** Model campaign timing around lease-up, renewal, move-in and market-specific seasonal windows. **Win:** Demand-generation efforts align with the student-housing cycle. **Sources:** [E+X+CI]
10. **Campaign experiment and test register.** Define hypotheses, audiences, dates, budgets, success measures and outcomes for campaign tests. **Win:** Marketing retains learning instead of repeating untracked experiments. **Sources:** [CI+X]
11. **Source anomaly and lead-quality detection.** Flag sudden volume changes, duplicate leads, broken tracking, implausible conversion or missing campaign costs. **Win:** Measurement problems are corrected before they distort budget decisions. **Sources:** [E+X+CI]
12. **Marketing performance brief.** Summarize spend, lead quality, conversion, lease outcomes and market context with caveats. **Win:** Stakeholders receive a decision narrative instead of isolated charts. **Sources:** [E+X+CI]

**Acceptance test:** A marketing analyst can trace campaign investment through qualified demand to lease outcomes, identify attribution gaps and prepare a documented allocation recommendation.

---

### P10 — University Partnership / P3 Manager

**Accountability:** University relationships, P3 obligations, partner outcomes and project economics.  
**Stakeholder alignment:** University partnership/P3 leaders; Finance, Development and Legal as supporting stakeholders.  
**Pitch emphasis:** Reliable partner commitments, agreed performance measures and controlled external reporting.

1. **Agreement and partnership register.** Maintain parties, properties, agreement terms, key obligations, responsible owners and links to controlled documents. **Win:** Relationship structure and responsibilities are visible in one governed workspace. **Sources:** [X+CI]
2. **Obligation and deliverable calendar.** Track recurring/one-time commitments, due dates, evidence requirements, notice windows and responsible teams. **Win:** Partner commitments are less likely to be missed. **Sources:** [X+CI]
3. **University-specific performance scorecard.** Present approved operating, financial, occupancy, service and project measures using agreement-specific definitions. **Win:** Partner conversations are grounded in agreed measures. **Sources:** [E+X+CI]
4. **P3 ownership and economic model.** Represent ownership, funding, fee structures and cost/revenue allocations where permitted. **Win:** Users understand partnership economics without conflating property-wide and partner-specific results. **Sources:** [X]
5. **Project milestone and commitment tracking.** Connect development/capital milestones, delivery commitments, approvals and partner-facing dates to partnership records. **Win:** Operating and development commitments can be coordinated in context. **Sources:** [X+CI]
6. **Partner issue and escalation register.** Log partner concerns, incidents, decisions, owners, deadlines, evidence and resolution under appropriate access controls. **Win:** Partner issues are managed consistently and resolution history is preserved. **Sources:** [CI+X]
7. **Approved partner report builder.** Generate audience-specific reports from approved metrics, partner scope and disclosure rules with review workflow. **Win:** Recurring partner reporting requires less manual assembly and carries less disclosure risk. **Sources:** [CI+X]
8. **Evidence room and source traceability.** Link report values, milestones and compliance evidence to source records and approved documents. **Win:** Partner discussions have a defensible evidence trail. **Sources:** [X+CI]
9. **Partner/property/project relationship map.** Navigate university, agreement, ownership vehicle, property, project and operating obligation relationships. **Win:** Complex partnership structures can be understood without stitching files together. **Sources:** [X+CI]
10. **Partner meeting brief and action follow-up.** Assemble scorecards, open obligations, project changes, unresolved issues and prior decisions. **Win:** Meetings stay focused and commitments carry forward. **Sources:** [E+X+CI]
11. **Data coverage and disclosure readiness.** Show requested measures as available, certified, incomplete, restricted or not approved for disclosure. **Win:** Unsupported or unauthorized information is not presented as complete. **Sources:** [CI]
12. **Notice, renewal and relationship-risk monitor.** Track agreement expirations, option windows, notice periods, reporting deadlines and unresolved issues. **Win:** Important contractual and relationship decisions can be prepared in time. **Sources:** [X+CI]

**Acceptance test:** The partnership manager can identify upcoming obligations, assemble an approved partner scorecard, prove the provenance of reported measures and track commitments to completion.

---

### P11 — Facilities / Maintenance Leader

**Accountability:** Work orders, turns, safety, service levels, preventive maintenance and asset condition.  
**Stakeholder alignment:** Facilities/maintenance leaders; Miles Orth and Cara Castelli as operating sponsors.  
**Pitch emphasis:** Prioritize work by resident and move-in impact, then reduce repeat failures and avoidable cost.

1. **Prioritized work-order command queue.** Rank work by safety/criticality, resident impact, age, move-in effect, SLA and assigned owner. **Win:** Work is prioritized by business and resident impact, not ticket count alone. **Sources:** [E]
2. **SLA clock and backlog aging monitor.** Track response/completion clocks, overdue work, aging bands, reopened tickets and backlog by property/vendor. **Win:** Service deterioration becomes visible and measurable. **Sources:** [E]
3. **Turn and make-ready readiness board.** Show readiness stages, inspection outcomes, linked work orders, dependencies and deadlines. **Win:** Turn blockers are visible before they affect move-ins. **Sources:** [E]
4. **Move-in readiness coordination.** Connect expected arrivals with outstanding work, inspection and readiness steps. **Win:** Maintenance work can be prioritized against the academic move-in calendar. **Sources:** [E+CI]
5. **Repeat failure and asset-defect analysis.** Identify recurring work by unit, asset, system and issue type; distinguish repeat defects from unrelated tickets. **Win:** Teams address underlying defects instead of repeatedly fixing symptoms. **Sources:** [E+X]
6. **Preventive maintenance calendar.** Plan recurring work, due dates, completion evidence and overdue exceptions for applicable assets. **Win:** Preventive work is managed rather than relying only on reactive tickets. **Sources:** [X+CI]
7. **Vendor and technician service scorecards.** Compare timeliness, reopens, quality and cost while accounting for workload and job mix. **Win:** Leaders identify vendor or capacity issues without simplistic rankings. **Sources:** [E+X]
8. **Technician and workload capacity planner.** Compare backlog, due work, skills/coverage and seasonal demand by property and period. **Win:** Maintenance resources align with expected work volume. **Sources:** [X+CI]
9. **Parts, access and dependency blockers.** Record material, access, approval and vendor dependencies that prevent work from progressing. **Win:** Managers can identify why work is stuck and who can unblock it. **Sources:** [CI+X]
10. **Maintenance and turn cost analytics.** Compare work-order cost, turn cost, time-to-ready and cost per bed/property using consistent definitions. **Win:** Maintenance efficiency and cost opportunities become visible. **Sources:** [E+X]
11. **Asset-condition and capital-planning signals.** Aggregate recurring failures, severity and repair cost to prepare evidence for replacement or capital review. **Win:** Maintenance history informs capital planning. **Sources:** [E+X]
12. **Safety and critical-incident evidence workflow.** Restrict and track safety issues, required approvals, corrective actions and closure evidence. **Win:** Critical issues have clear accountability and auditable resolution. **Sources:** [CI+X]

**Acceptance test:** A maintenance leader can identify the highest-impact work, coordinate readiness dependencies, investigate recurrence and prove that critical work was resolved.

---

### P12 — Procurement / Vendor Management

**Accountability:** Spend governance, vendor value, contracts, sourcing, purchasing and supplier risk.  
**Stakeholder alignment:** Procurement/vendor leaders; Finance, Operations and Legal as control partners.  
**Pitch emphasis:** Cost transparency, measurable vendor performance and contract controls; do not assume procurement data is all inside Entrata.

1. **Vendor master and eligibility profile.** Maintain vendor identity, service categories, approved properties, status, contacts and eligibility evidence with duplicate resolution. **Win:** Procurement and operations use a consistent vendor reference. **Sources:** [X+CI]
2. **Contract and renewal calendar.** Track terms, renewals, notice periods, pricing schedules, service obligations, insurance and required reviews. **Win:** The company can act before renewals, lapses or missed obligations. **Sources:** [X+CI]
3. **Spend analytics by property and category.** Aggregate approved invoices, GL spend, purchase orders and commitments by vendor, category, property, region and project. **Win:** Leaders can see spend concentration and variance across the portfolio. **Sources:** [X]
4. **PO, invoice and receipt matching.** Compare purchase orders, invoices, receipt/service completion and payment status; flag mismatches. **Win:** Exceptions are found before they create avoidable payment or reconciliation problems. **Sources:** [X]
5. **Budget and commitment controls.** Show budget, approved commitments, actual spend and remaining capacity with authorization-aware thresholds. **Win:** Users understand remaining capacity before additional commitments are made. **Sources:** [X]
6. **Vendor performance and SLA scorecards.** Track cost, timeliness, quality, rework, responsiveness and compliance by category and property. **Win:** Vendor decisions reflect actual performance, not just quoted price. **Sources:** [X+E]
7. **Sourcing and bid comparison.** Compare scope, pricing, terms, coverage and assumptions with documented evaluation criteria and approvals. **Win:** Sourcing choices become transparent and defensible. **Sources:** [X+CI]
8. **Price variance and duplicate-invoice detection.** Identify duplicate invoice candidates, unusual unit prices, rate changes and charges outside contract/history. **Win:** Potential overbilling and spend leakage can be investigated early. **Sources:** [X]
9. **Savings pipeline and realized-benefit tracking.** Record baseline spend, opportunity, negotiated savings, implementation date and realized outcome. **Win:** Planned savings are distinguished from verified savings. **Sources:** [X+CI]
10. **Approval matrix and segregation of duties.** Route purchasing/contract actions by amount, entity, category and delegated authority; retain approval history. **Win:** Controls are supported without granting unauthorized approval powers. **Sources:** [CI+X]
11. **Vendor insurance and compliance expiry.** Track certificates, licenses and supplier documents with expiration dates and restricted evidence access. **Win:** Missing or expired credentials are visible before work is assigned. **Sources:** [X+CI]
12. **Supplier concentration and continuity risk.** Show reliance on single vendors, geographic coverage, critical categories and unresolved risks. **Win:** The company can identify operational dependencies and plan alternatives. **Sources:** [X]

**Acceptance test:** Procurement can trace spend to a vendor, property and contract, identify a performance or compliance issue, and route a controlled sourcing or remediation action.

---

### P13 — Development / Capital Projects Leader

**Accountability:** Project cost, schedule, commitments, change control, risk, delivery and stabilization.  
**Stakeholder alignment:** Warren Burke (EVP of Development); project and development leaders.  
**Pitch emphasis:** Project cost/schedule control, governed changes and a clean handoff from development into operations.

1. **Capital-project portfolio cockpit.** Present project stage, budget, forecast, schedule, risks, owners, approvals and next milestone. **Win:** Leaders understand project status without assembling separate reports. **Sources:** [X+CI]
2. **Milestone and critical-path tracker.** Maintain baseline/current dates, dependencies, critical-path tasks, slippage and recovery actions. **Win:** Schedule risks become visible while there is time to intervene. **Sources:** [X+CI]
3. **Budget, commitment and actual-cost control.** Compare approved budget, contracts/commitments, change orders, invoices and actual costs by project and cost code. **Win:** Full cost exposure is visible, not only actual spend. **Sources:** [X]
4. **Forecast-at-completion and cost-to-complete.** Calculate remaining commitments, forecast costs, contingency use and estimated final cost with versioned assumptions. **Win:** Decision-makers understand likely final cost before project closeout. **Sources:** [X+CI]
5. **Change-order and contingency governance.** Register scope/schedule/cost impact, funding source, approvers and disposition. **Win:** Scope changes remain traceable rather than becoming informal commitments. **Sources:** [X+CI]
6. **Risk, issue and dependency register.** Record probability/impact, mitigation owner, due date, dependencies and escalation status. **Win:** Cross-functional blockers become explicit and manageable. **Sources:** [CI+X]
7. **Approval gates and decision history.** Track design, budget, procurement, change and delivery approvals with authority, evidence and timestamp. **Win:** The team can demonstrate that required decisions had proper approval. **Sources:** [CI+X]
8. **Contractor and consultant performance.** Compare schedule adherence, change frequency, quality issues, safety observations and commercial performance. **Win:** Project results inform vendor intervention and future sourcing. **Sources:** [X]
9. **Commissioning and operations handoff.** Track inspections, certificates, training, warranties, asset registers, punch-list items and property-team readiness. **Win:** New developments transfer to operations with fewer unresolved dependencies. **Sources:** [X+CI]
10. **Lease-up and stabilization forecast.** Connect delivery timing, available beds, leasing pace, rent assumptions and operating-cost absorption. **Win:** Development delivery can be aligned with revenue stabilization. **Sources:** [E+X+CI]
11. **Project document and evidence register.** Maintain controlled links to approved plans, contracts, change orders, permits, inspections and closeout documents. **Win:** Project decisions and deliverables remain traceable. **Sources:** [X+CI]
12. **Post-completion performance versus underwriting.** Compare delivered cost/schedule, operating results, lease-up and stabilized NOI against approved assumptions. **Win:** Campus learns from projects and improves future development decisions. **Sources:** [X+E]

**Acceptance test:** A project leader can identify cost/schedule exposure, trace a change to its approval, prepare a recovery decision and verify handoff readiness.

---

### P14 — Investor / Ownership Reporting

**Accountability:** Approved reporting to funds, owners, lenders and joint-venture stakeholders.  
**Stakeholder alignment:** Investor/ownership reporting roles; James Smith and Heather Steinmiller as finance/legal control partners.  
**Pitch emphasis:** Accurate, reconciled, audience-specific reporting with strict disclosure controls.

1. **Investor reporting calendar and obligations.** Track periods, due dates, deliverables, recipients, review windows and contractual reporting requirements. **Win:** The reporting team anticipates deadlines and missing inputs. **Sources:** [X+CI]
2. **Ownership, fund and entity relationship model.** Map properties, legal entities, funds, ownership percentages, lenders and joint ventures with effective dates. **Win:** Reports use the correct entity and ownership basis. **Sources:** [X+CI]
3. **Audience-specific report templates.** Define distinct approved layouts and KPI sets for each fund, owner, lender or JV audience. **Win:** Each recipient receives information they are entitled and expected to receive. **Sources:** [CI]
4. **Certified metric and data-lineage package.** Attach definitions, reporting basis, source references, calculation versions and as-of dates to report values. **Win:** External numbers are traceable and consistently prepared. **Sources:** [X+E+CI]
5. **Financial and operational reconciliation.** Reconcile approved report values to finance and asset-management control totals; document exceptions. **Win:** Discrepancies can be identified before distribution. **Sources:** [X+E]
6. **Variance commentary workflow.** Prepare draft explanations of material movements with evidence links, reviewer edits and unresolved questions. **Win:** Reports are clearer without allowing AI to invent explanations. **Sources:** [CI+X]
7. **Review, approval and segregation workflow.** Require authorized preparer, reviewer and approver steps based on entity and report type. **Win:** Sensitive reporting has a defensible approval chain. **Sources:** [CI]
8. **Version control and report history.** Preserve draft, approved and delivered versions, changes, reviewers, timestamps and reasons. **Win:** The company can reconstruct exactly what was issued and when. **Sources:** [CI]
9. **Secure distribution and recipient entitlements.** Deliver reports through authorized channels with recipient access, expiry, revocation and download controls. **Win:** Confidential information is less likely to be distributed improperly. **Sources:** [CI]
10. **Evidence retention and delivery audit.** Record package contents, source snapshots, approval evidence, recipient list, delivery results and retention status. **Win:** The organization can demonstrate reporting completeness and delivery. **Sources:** [CI+X]
11. **Covenant and special-deliverable monitor.** Track applicable lender/JV obligations, financial tests, notices and supplemental deliverables where modeled. **Win:** Special reporting obligations are less likely to be missed. **Sources:** [X+CI]
12. **Winston restricted-reporting assistant.** Answer approved questions from certified data/documents, draft commentary and identify missing evidence within audience permissions. **Win:** Reporting work speeds up without exposing internal or unauthorized information. **Sources:** [CI+X]

**Acceptance test:** A reporting user can prepare an audience-specific package, reconcile its contents, obtain required approvals and prove what was delivered to whom and when.

---

### P15 — CIO / Data / Platform Administrator

**Accountability:** Data trust, architecture, identity, integrations, security, platform reliability and governance.  
**Stakeholder alignment:** Andrew Marshall (EVP & CIO); Rebecca Apriceno (Director of Entrata Systems & Data Migrations).  
**Pitch emphasis:** A controlled, supportable integration that respects Entrata, API quotas, security and approved AI boundaries.

1. **Source connector and integration registry.** Configure source, environment, credential reference, supported domains, owner, contract status, refresh method and approved scope. **Win:** IT can see exactly what Campus Insights connects to and under whose authority. **Sources:** [CI]
2. **API quota and extraction budget manager.** Track service limits, response headers, usage, throttling, retries and reserved capacity; prevent unsafe polling. **Win:** Entrata integrations remain within agreed limits and existing workloads are protected. **Sources:** [E+CI]
3. **Ingestion orchestration and recovery.** Schedule incremental jobs; manage idempotency, retries, checkpoints, dead letters, replay and backfill windows. **Win:** Data extraction becomes predictable and supportable. **Sources:** [E+X+CI]
4. **Staging and local CDC pipeline.** Maintain raw/staged snapshots, hash-based no-op suppression, local CDC for changes observed by the mirror and normalized event checkpoints. **Win:** Mycroft receives a dependable local change feed without falsely claiming source-side CDC. **Sources:** [CI]
5. **Freshness, completeness and SLO dashboard.** Monitor last extract, source lag, missing partitions, failed jobs, completeness and downstream availability per dataset. **Win:** Users and operators know when analytics may be stale or incomplete. **Sources:** [CI]
6. **Source mapping and lineage workbench.** Map source fields/identifiers to canonical entities and retain transformation versions and lineage into metrics/findings. **Win:** Source changes and property migrations can be handled without losing traceability. **Sources:** [E+X+CI]
7. **Semantic metric certification and change control.** Govern KPI formulas, owners, versions, approvals, tests and downstream impact before publication. **Win:** Trusted calculations do not change silently. **Sources:** [CI]
8. **Identity, RBAC and scope administration.** Manage roles, property/region/entity/partner/project scopes, delegation, privileged operations and periodic reviews. **Win:** People see and do only what they are authorized to do. **Sources:** [CI]
9. **Schema drift, data quality and monitor coverage.** Detect unexpected fields/values, failed mappings, missing source coverage and monitors blocked by unavailable data. **Win:** Integration changes are found before they corrupt insight or trigger false findings. **Sources:** [E+X+CI]
10. **AI model, prompt, tool and autonomy governance.** Inventory approved models/tools, data boundaries, cost budgets, retention, evaluation, prompt versions and autonomy permissions. **Win:** AI innovation remains controlled and auditable. **Sources:** [CI]
11. **Platform health, incident and replay console.** Show API health, worker lag, CDC latency, notification delivery, errors, incidents, recovery and replay status. **Win:** The platform can be supported without ad hoc database investigation. **Sources:** [CI]
12. **Usage, performance, cost and release governance.** Monitor adoption, feature use, latency, capacity, AI/API spend, deployed versions and change impact. **Win:** Reliability and total cost can be managed as the product scales. **Sources:** [CI]

**Acceptance test:** The platform administrator can explain what sources are connected, how much each integration consumes, whether data is fresh, who can access it, how changes are monitored and how failures are recovered.

---

### P16 — Legal / Risk / Compliance

**Accountability:** Contract obligations, legal exposure, policy controls, privacy, evidence, disclosure and compliance.  
**Stakeholder alignment:** Heather Steinmiller (EVP & Chief Legal Officer); designated risk/compliance owners.  
**Pitch emphasis:** Contractual clarity, data minimization, AI accountability, access control and defensible evidence.

1. **Contract and obligation register.** Track agreements, parties, effective dates, obligations, owners, evidence, notice windows and approved source documents. **Win:** Organizational commitments and responsible owners are visible. **Sources:** [X+CI]
2. **Compliance and deadline calendar.** Monitor regulatory, contractual, policy and internal-control deadlines with reminders, escalation and completion evidence. **Win:** Deadlines and completion are less likely to be missed or undocumented. **Sources:** [X+CI]
3. **Evidence provenance and audit trail.** Preserve source, creator, timestamp, version, approval and change history for important actions, reports and compliance evidence. **Win:** The organization can reconstruct what happened and what supported a decision. **Sources:** [CI+X]
4. **Access-policy exception review.** Report unusual access, privileged-role changes, scope violations, delegation expiry and overdue access recertification. **Win:** Permission-control exceptions become visible early. **Sources:** [CI]
5. **Privacy, minimization and retention controls.** Classify data, document purpose, restrict sensitive fields, apply approved retention/deletion and record exceptions. **Win:** Campus Insights uses only information required for an approved purpose. **Sources:** [CI+X]
6. **AI use and model-risk register.** Inventory AI purpose, source-data categories, provider, model version, human controls, evaluation, retention and approvals. **Win:** AI use can be reviewed systematically rather than by informal exception. **Sources:** [CI]
7. **Third-party contract review workflow.** Track security, privacy, AI, subcontractor, data-use, renewal and termination terms for suppliers. **Win:** Supplier and technology-contract risks become visible to reviewers. **Sources:** [X+CI]
8. **Incident, complaint and remediation management.** Record incidents, allegations, remediation, owners, due dates, approvals and closure evidence under restricted access. **Win:** Sensitive matters are managed through a controlled workflow. **Sources:** [CI+X]
9. **External disclosure and report approval.** Review investor, lender, university and other external reports against audience permissions and agreement rules. **Win:** Disclosure follows approved rights and processes. **Sources:** [CI+X]
10. **Legal hold and preservation workflow.** Track preservation scope and authorized instructions; prevent unauthorized deletion under approved legal direction. **Win:** The system supports preservation obligations without making legal decisions itself. **Sources:** [CI+X]
11. **Control testing and audit-readiness package.** Assemble evidence for access review, approvals, retention, obligations, AI governance and remediation. **Win:** The company can demonstrate that controls operated as designed. **Sources:** [CI+X]
12. **Restricted Winston legal/policy assistant.** Search approved contracts/policies, summarize clauses with citations, identify missing evidence and route questions to counsel. **Win:** Legal users find information faster while counsel retains authority over legal interpretation. **Sources:** [CI+X]

**Acceptance test:** A legal/risk user can locate a relevant obligation or control, inspect its evidence, identify the accountable owner, review disclosure/AI permissions and preserve an auditable history without the assistant making legal conclusions.

---

## 5. Recommended delivery sequence

All 192 features are mature-product must-haves. Delivery should follow dependency and proof-of-value rather than implying that some personas matter more than others.

| Wave | Product focus | Persona emphasis | Rationale |
|---|---|---|---|
| **W0 — Trust and platform foundation** | Identity, role/scope, source registry, canonical entities, metric definitions, freshness/quality, audit and shared action lifecycle | P15 foundation for all; P16 governance | Every persona requires trusted data, access controls and traceability. |
| **W1 — First operating vertical slice** | Leasing/occupancy, property daily pulse, turn/readiness findings, regional comparison and action workflow | P06, P05, P07, P08, P11 | Proves an end-to-end outcome using likely Entrata candidate domains. |
| **W2 — Portfolio operating intelligence** | Cross-property exceptions, COO command center, executive pulse and operating review packs | P02, P01 | Extends the same trusted measures and finding lifecycle to leadership. |
| **W3 — Financial and asset intelligence** | Finance ingestion, reconciliation, NOI bridges, budgets/forecasts and asset plans | P03, P04 | Connects operations to credible financial outcomes; requires approved finance sources. |
| **W4 — Facilities and commercial operations** | Maintenance analytics, vendor scorecards, procurement and contract workflows | P11, P12 | Adds vendor, PO, invoice and contract data only where available and approved. |
| **W5 — Partnerships and external reporting** | Agreement obligations, P3 scorecards, investor packages and disclosure controls | P10, P14, P16 | Requires legal-entity, agreement, ownership and external-audience controls. |
| **W6 — Development and investment lifecycle** | Project controls, commitments, handoff and post-completion learning | P13, P04, P01 | Requires project, contract and cost sources; a long-term differentiator. |
| **W7 — Advanced forecasting and agentic workflows** | Predictive risk, scenarios, specialist agents, action preparation and narrowly approved execution | All; governed by P15/P16 | Add autonomy only after source quality, user trust and controls are proven. |

### Recommended first vertical slice: move-in readiness risk

1. Receive approved Entrata-derived lease/move-in and readiness data through a quota-aware source path.
2. Stage and reconcile the extracted information; local SQL CDC records changes **observed by the Campus Insights mirror**.
3. Mycroft consolidates related changes into one finding—for example, an upcoming move-in is at risk because readiness blockers remain unresolved.
4. Winston explains the risk, shows the evidence and suggests a next step.
5. An authorized property or regional user assigns/follows up the action in Campus Insights; Entrata remains authoritative for the source workflow.
6. Mycroft tracks whether readiness recovered before the required date.

This demonstrates value to P06, P05, P11, P02 and P01 while giving P15 and the Entrata integration owner a concrete technical validation target.

---

## 6. The first twelve product wins to protect

Across the persona catalogue, these are the cross-cutting must-haves I would protect from scope reduction:

1. Trusted metric definitions and visible data freshness.
2. A prioritized exception/action loop: what changed, why it matters, who owns it and whether it cleared.
3. Property/region/portfolio drill-down with source evidence and server-enforced permissions.
4. Leasing, occupancy and renewal intelligence as the initial operating foundation.
5. Turn and move-in readiness visibility linking maintenance execution to resident/occupancy impact.
6. Financial reconciliation and variance explanation connecting operations to credible NOI outcomes.
7. Role-specific workspaces over one shared semantic model.
8. No double entry and explicit respect for Entrata as the system of record in the initial phase.
9. Evidence-grounded Mycroft detection and Winston explanation, with human approval for consequential actions.
10. Least-privilege access, particularly for finance, investor, partner and legal information.
11. Auditability and reproducibility for findings, reports, exports and approvals.
12. Source extensibility beyond Entrata so API coverage does not define Campus Insights’ long-term product ceiling.

---

## 7. Turning these features into a traceable backlog

Each feature should become one or more backlog stories with:

- Feature ID, e.g. `CI-P06-04` for the fourth feature in P06.
- Persona and decision supported.
- User problem and measurable outcome.
- Source system, fields, extraction method, owner and contractual approval.
- KPI definition and calculation tests.
- API contract and authorization rule.
- Freshness, completeness, stale/partial and failure behavior.
- Mycroft monitor/finding requirement, if applicable.
- Winston explanation or action-preparation behavior, if applicable.
- Audit, retention and privacy requirements.
- Acceptance tests, telemetry, dependencies and delivery wave.

A screen alone does not make a feature complete. The source must be validated, the metric governed, authorization enforced, missing/stale behavior implemented and the expected user decision supported end-to-end.

---

## 8. Technical and product guardrails

### Entrata coverage and throttling
Treat Entrata as a candidate source for leasing, inventory, resident, renewal and maintenance data only when the actual Campus Apartments entitlement exposes the required fields. Respect service-specific quotas and prioritize approved incremental, data-share or push mechanisms. Do not assume every item can be continuously polled.

### Data outside Entrata
GL, budgets, forecasts, procurement contracts, invoices, project controls, investor entities, partnership agreements, marketing spend, legal evidence and market intelligence may live elsewhere. They require additional approved integrations or governed Campus Insights records.

### Mycroft and Winston
Mycroft owns deterministic detection, event correlation, severity, evidence, audience resolution and finding lifecycle. Winston explains, investigates and prepares permitted actions. It must not manufacture official findings or override security.

### Human authority
Material decisions—lease terms, charges, payments, accounting changes, vendor commitments, contracts, budgets, investments and external disclosures—remain with authorized humans. Autonomous execution is a later, separately approved capability.

### No false completeness
Where required information is unavailable, show explicit states such as `Not connected`, `Not in current data scope`, `Awaiting approval`, `Partial`, `Stale` or `Not supported`. Never fabricate a value or present an uncovered condition as monitored.

### Multiple personas per user
Persona selection changes workspace and task priorities, not authorization. A user with multiple roles still receives only their approved property, region, entity, partner and project scope.

---

## 9. Source documents and design basis

This catalogue is derived from the established Campus Insights project artefacts:

- `Campus_Apartments_Enterprise_PWA_Full_Product_Vision_and_Enterprise_Requirements.md` — canonical persona definitions, responsibilities and problem/solution pairings.
- `CampusInsights_Persona_UX_Wireframes_and_Cadence.md` — daily, weekly and monthly journeys and persona workspace concepts.
- `CampusInsights_Mycroft_Functional_Requirements_v1.2_Expanded_Persona_Event_Catalogue.md` — persona-specific monitoring, event conditions, Winston support and cross-persona handoffs.
- `CampusInsights_Mycroft_Implementation_Blueprint_v1.3.md` — event pipeline, evidence, data-trust, audience resolution and autonomy boundaries.
- `CampusApartments_Stakeholder_Sponsorship_and_Concept_Presentation_Strategy.md` — stakeholder backgrounds, likely priorities, discovery questions and tailored pitch themes.

All personas are product-design responsibilities, not a claim that Campus Apartments has exactly these job titles or reporting lines. All features are proposals to validate against authorized workflows, systems, contracts and user feedback.

---

**End of document.**
