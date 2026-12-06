# Campus Insights — Phase 2 Operational UX Wireframes
## Detailed screen flows for P06 Property Manager and P05 Regional Manager

**Status:** Conceptual UX specification  
**Data:** Fictional synthetic demonstration data only  
**Platform:** Responsive React + TypeScript PWA; desktop-first analytical workflows with mobile task/triage support

---

## 1. Design objectives

Phase 2 turns the persona overview into operational screen designs. The first two roles are deliberately paired:

- **P06 Property Manager** is accountable for one property's daily operating rhythm and execution.
- **P05 Regional Manager** is accountable for a portfolio of properties, exception management, coaching and escalation.

The two workspaces should share interaction patterns and metric definitions, but must not simply be the same dashboard with a different filter. The Property Manager needs actionable work detail; the Regional Manager needs comparison, prioritization and delegation across properties.

### Non-negotiable product rules

1. All figures are synthetic and visibly labelled **Illustrative demo data**.
2. Missing, stale, partial, uncertified and unavailable data must not be represented as zero.
3. Every KPI has a definition, period, scope, comparison basis and freshness state.
4. Every drill-down preserves the current authorized context and filter selections.
5. A GUID identifies an API resource but never grants access.
6. BIGINT database keys remain server-side and never appear in URLs, DTOs, client state, exports or user-visible logs.
7. Actions, assignments and approvals are auditable. A user can only act within granted property/region scope and permissions.
8. AI-generated summaries use the same governed semantic metrics and authorization as the UI, cite supporting records/metrics, and identify uncertainty.

---

## 2. Shared application shell

### Desktop shell

- **Top bar:** Campus Insights logo, workspace/persona selector, global search, notifications, help, profile.
- **Context bar:** region/property selector, academic year/term, reporting period, comparison basis, data freshness.
- **Left navigation:** Briefing, Performance, Leasing, Occupancy & Turns, Work Orders, Actions, Reports, Data Definitions (permission-aware).
- **Main canvas:** role-specific page.
- **Right utility rail (optional):** selected item details, recent activity, AI briefing, or action composer.

### Mobile shell

- Compact header with current property/region and notifications.
- Bottom navigation: Home, Work, Search, More.
- Critical alerts and action completion are prioritized.
- Large analytical tables become filterable lists; charts retain accessible text summaries.
- Do not require a user to perform complex portfolio analysis on a phone.

### Trust-state vocabulary

| State | Meaning | UX treatment |
|---|---|---|
| CURRENT | Within configured freshness SLA and certified | Normal display with timestamp |
| STALE | Refresh SLA exceeded | Show last updated time and stale warning |
| PARTIAL | Some required source data missing | Show coverage and affected metrics |
| UNCERTIFIED | Data exists but has not passed certification | Label as provisional |
| UNAVAILABLE | No valid data for the requested scope/period | Explain why; never substitute zero |
| ILLUSTRATIVE | Synthetic demo content | Persistent demo label |

---

# Part A — P06 Property Manager

## 3. P06 role definition and operating goals

**Primary accountability:** deliver the property's daily operating plan and resolve exceptions before they become resident, financial or leasing problems.

### Daily — Operate and respond
- What changed at this property since my last review?
- Which resident, leasing, maintenance or turn issues need attention today?
- Which move-ins, move-outs, inspections or vendor visits are time-sensitive?
- What is blocked, overdue or at risk?
- Which actions are assigned to me and which need delegation?

### Weekly — Manage and improve
- Are occupancy, leasing pace, renewals and turns on plan?
- Which unit-ready delays are affecting leasing or move-ins?
- Are work orders meeting service targets?
- Which recurring issues need a process or vendor intervention?
- Are team commitments being completed?

### Monthly — Explain and plan
- How did the property perform against budget and plan?
- What explains occupancy, revenue, bad debt, concessions or expense variance?
- What is the forward risk to next month's leasing and operating plan?
- What staffing, vendor, capital or regional support is required?
- What should be escalated with evidence?

## 4. P06 information architecture

1. Property Briefing
2. Leasing & Applications
3. Occupancy & Unit Readiness
4. Work Orders
5. Resident / Operational Issues
6. Actions & Follow-ups
7. Performance Review
8. Reports & Definitions

The property selector only offers properties in the user's authorized scope. If a user has multiple assigned properties, changing the property context reloads the workspace and preserves the selected reporting period where valid.

## 5. P06 screen specifications

### P06-S01 — Property Briefing (daily landing page)

**Purpose:** give the manager a prioritized operational picture, not a wall of KPIs.

**Header/context**
- Property name and region
- Current academic term / reporting period
- Data status and last successful refresh
- “As of” time and local property time zone

**KPI strip**
- Physical occupancy
- Pre-leased / leased percentage
- Available-to-lease units
- Units not ready
- Open work orders
- Critical / overdue actions

Each KPI opens a scoped detail view. The card includes value, comparison, trend and trust state. “Unavailable” is a valid display state.

**Main panels**
- **Today's priorities:** ranked list with severity, due time, owner, affected unit (if permitted), and next action.
- **Move-in / move-out calendar:** today's and next seven days, with readiness and inspection status.
- **Leasing pulse:** applications, approvals, leases signed, cancellations and upcoming expirations.
- **Unit readiness:** vacant-not-ready units grouped by blocker (maintenance, cleaning, inspection, parts/vendor, administrative).
- **Work-order pulse:** new, open, overdue and SLA-at-risk work orders.
- **Manager briefing:** concise evidence-linked summary; AI can explain changes but cannot silently create or close actions.

**Primary actions**
- Open priority
- Assign / reassign action (permission-gated)
- Add note
- Escalate to regional manager
- Open relevant operational queue

**Empty/error states**
- No current data: explain source or refresh issue.
- No priorities: “No open priorities in this scope” only when the source is complete and certified.
- Partial unit readiness: display known count and coverage warning.

**API / data mapping**
- Composite: `GET /api/v1/properties/{propertyPublicId}/briefing`
- Context: `/api/v1/me`, `/api/v1/workspace`, `/api/v1/filters/context`
- Supporting semantic measures: occupancy, leasing pace, available units, unit readiness, work-order backlog, action aging.
- Sources: `dw` property/unit/lease/application/work-order facts; `sem` governed views; `app` actions/preferences; `ops` refresh and quality metadata.
- Authorization: property scope + `property.briefing.read`; each drilldown rechecks scope.
- Acceptance: one composite response renders the page; each tile carries period, definition, freshness and status metadata.

### P06-S02 — Leasing & Applications

**Purpose:** understand the funnel and act on applications that may affect near-term occupancy.

**Summary metrics**
- Leads / inquiries
- Applications started
- Applications completed
- Approved / conditionally approved
- Leases signed
- Cancellations / denials
- Conversion rates and median time-in-stage

**Main view**
- Funnel visualization with count and conversion at each stage.
- Application queue with applicant public reference, unit/floorplan, stage, age in stage, next milestone, assigned leasing owner and permitted status.
- Filters: date range, floorplan, leasing owner, application stage, move-in window.
- Risk flags: stalled application, incomplete documentation, pending approval, expiring offer, move-in date at risk.

**Interactions**
- Open application detail using GUID public reference.
- Add internal note or follow-up task.
- Assign owner or due date when authorized.
- View application activity history.
- Drill into source records for audit where permission allows.

**API / data mapping**
- `GET /api/v1/properties/{propertyPublicId}/leasing/summary`
- `GET /api/v1/properties/{propertyPublicId}/applications`
- `GET /api/v1/applications/{applicationPublicId}`
- `POST /api/v1/actions` for follow-up creation; assignment endpoint only with permission.
- Sources: application, lead, lease, unit, calendar and status-history facts in `dw`; semantic conversion measures in `sem`; follow-up records in `app`.
- Authorization: property scope plus `leasing.pipeline.read`; sensitive applicant fields separately permissioned.
- Acceptance: funnel counts reconcile to the filtered application population; stage age uses explicit stage-entry timestamps, not inferred dates.

### P06-S03 — Occupancy & Unit Readiness

**Purpose:** show which units are occupied, leased, available, vacant-not-ready or blocked, and why.

**Main view**
- Occupancy and availability summary.
- Unit status board grouped by status and readiness blocker.
- Move-in / move-out schedule.
- Vacant-not-ready aging list.
- Readiness checklist: maintenance complete, cleaning complete, inspection passed, keys/access ready, leasing/admin complete.

**Interactions**
- Filter by building, floorplan, unit status, readiness blocker and target move-in date.
- Open unit detail.
- Record a readiness update or note (with audit history).
- Create or link a work order/action.
- Escalate a blocked unit.

**Important distinction**
- “Vacant” is not equivalent to “available.”
- “Leased” is not equivalent to “occupied.”
- Readiness is a separate operational state with explicit source coverage.
- If detailed readiness history is not connected in the demo model, show a clearly labelled simplified status and a “Detailed readiness tracking not connected” notice.

**API / data mapping**
- `GET /api/v1/properties/{propertyPublicId}/occupancy/summary`
- `GET /api/v1/properties/{propertyPublicId}/units`
- `GET /api/v1/units/{unitPublicId}`
- `PATCH /api/v1/units/{unitPublicId}/readiness` only if supported and authorized.
- Sources: property/unit dimensions, occupancy and lease facts, unit status snapshots, readiness facts where present.
- Authorization: property scope + `occupancy.read`; mutation requires `unit.readiness.update`.
- Acceptance: status categories are mutually exclusive for a given effective date; occupied and leased measures are defined separately.

### P06-S04 — Work Orders

**Purpose:** manage service delivery and identify work affecting residents or unit readiness.

**Main view**
- Open, overdue, SLA-at-risk and completed counts.
- Queue columns: priority, category, unit/area, opened date, age, SLA due, assigned vendor/technician, status, readiness impact.
- Filters: priority, category, status, assignee/vendor, building, date range.
- Saved views: “Critical today”, “Overdue”, “Blocking move-in”, “Awaiting vendor”.

**Interactions**
- Open work-order detail and history.
- Add note / update status / assign vendor where permitted.
- Link work order to a unit, move-in or action.
- Escalate SLA breach.
- Close only when required completion fields are present.

**API / data mapping**
- `GET /api/v1/properties/{propertyPublicId}/work-orders`
- `GET /api/v1/work-orders/{workOrderPublicId}`
- `POST /api/v1/work-orders/{workOrderPublicId}/notes`
- `PATCH /api/v1/work-orders/{workOrderPublicId}` for permitted state transitions.
- Sources: work-order, status-history, vendor and unit facts; SLA definitions in reference/semantic layer.
- Authorization: property scope + `workorders.read`; state changes require explicit operation permissions.
- Acceptance: overdue and SLA-at-risk use configured business calendars and SLA rules; status transition audit is retained.

### P06-S05 — Actions & Follow-ups

**Purpose:** create a reliable loop from exception to accountable resolution.

**Action fields**
- Title and description
- Source / linked entity (property, unit, work order, application, metric)
- Priority and due date
- Owner and optional collaborator
- Status: Open, In Progress, Blocked, Completed, Cancelled
- Evidence / notes / activity history
- Escalation target and reason

**Views**
- Assigned to me
- My property
- Overdue
- Blocked
- Recently completed
- Escalated

**Interactions**
- Create action from a KPI, exception or source record.
- Assign / reassign within authorized scope.
- Add progress update and evidence.
- Mark blocked with reason.
- Complete with outcome; reopen only with permission and audit trail.

**API / data mapping**
- `GET /api/v1/actions`
- `POST /api/v1/actions`
- `GET /api/v1/actions/{actionPublicId}`
- `PATCH /api/v1/actions/{actionPublicId}`
- `POST /api/v1/actions/{actionPublicId}/comments`
- Sources: `app` action, assignment, comment and audit tables.
- Authorization: action visibility is constrained by scope and assignment rules; creation and reassignment are distinct permissions.
- Acceptance: every action has immutable creator/created timestamp and auditable status/owner changes.

### P06-S06 — Weekly Property Review

**Purpose:** move from daily triage to trend and root-cause management.

**Sections**
1. Weekly scorecard: occupancy, leasing pace, renewals, unit readiness, work-order SLA, action completion.
2. Trend panels: current week vs prior week and plan.
3. Exception review: new, persistent, resolved and worsening.
4. Root-cause notes: manager-selected reason codes plus narrative.
5. Commitments: next week's actions, owners and due dates.

**Interactions**
- Compare week-over-week and plan.
- Drill from a variance into contributing records.
- Create action from a persistent exception.
- Save review notes and commitments.
- Export an authorized review snapshot.

**API / data mapping**
- `GET /api/v1/properties/{propertyPublicId}/performance/weekly`
- `GET /api/v1/properties/{propertyPublicId}/exceptions`
- `POST /api/v1/reviews` and review action linkage where implemented.
- Sources: semantic weekly measures, exception records, action history and calendar.
- Authorization: property scope + `performance.read`; export separately permissioned.
- Acceptance: comparison periods are explicit and aligned to the selected calendar; no mixing of calendar week and operational week without labelling.

### P06-S07 — Monthly Performance Review

**Purpose:** explain results, forecast operating pressure and request help.

**Sections**
- Actual vs budget / plan: revenue, concessions, controllable expenses, NOI (only where definitions and source coverage support it).
- Occupancy and leasing results.
- Receivables / delinquency summary where data is available and authorized.
- Work-order and unit-readiness operational impact.
- Forecast and risks for the next 30–90 days.
- Support requests: staffing, vendor, capital or regional intervention.
- Narrative with linked evidence and actions.

**API / data mapping**
- `GET /api/v1/properties/{propertyPublicId}/performance/monthly`
- Finance detail endpoints for P&L, variance, NOI, AR and forecast only where supported by the current contract.
- Sources: finance and operational facts in `dw`, certified measures in `sem`, review records in `app`.
- Authorization: property scope + finance-specific permissions for financial details.
- Acceptance: budget version, actual period, forecast version and currency are visible; unsupported financial breakdowns show “Not in current data scope”.

---

# Part B — P05 Regional Manager

## 6. P05 role definition and operating goals

**Primary accountability:** improve regional results by identifying where intervention is needed, setting expectations and ensuring property leaders follow through.

### Daily — Operate and respond
- Which properties changed materially overnight?
- Where are critical exceptions, missed commitments or resident-impacting issues?
- Which property managers need immediate support?
- What requires escalation to operations, finance, facilities or leadership?

### Weekly — Manage and improve
- Which properties are ahead or behind plan?
- Are leasing, occupancy, readiness and service trends improving?
- Which issues are recurring across multiple properties?
- Are regional interventions working?
- Where should resources or best practices be redirected?

### Monthly — Explain and plan
- How did the region perform against plan and prior period?
- Which properties explain the variance?
- What is the forward risk by property and in aggregate?
- What support, staffing, vendor or capital decisions are required?
- What should be escalated to executive leadership?

## 7. P05 information architecture

1. Regional Briefing
2. Portfolio Performance
3. Property Comparison
4. Exceptions & Interventions
5. Property Reviews
6. Actions & Commitments
7. Reports

A Regional Manager may see multiple properties, but only those explicitly granted by scope. A region label is not an implicit grant to every property in that geography.

## 8. P05 screen specifications

### P05-S01 — Regional Briefing (daily landing page)

**Purpose:** identify where regional attention is needed today.

**KPI strip**
- Regional occupancy
- Leasing pace
- Vacant-not-ready units
- Work orders at risk
- Critical property exceptions
- Overdue regional commitments

**Main panels**
- **Properties requiring attention:** ranked by severity and impact, with reason, owner, trend and last update.
- **Regional movement:** properties with largest positive/negative change in selected measures.
- **Today's commitments:** actions due, overdue or blocked across the authorized region.
- **Critical event feed:** only events with sufficient source evidence and permission.
- **AI regional briefing:** summarizes notable changes and cites property/metric evidence.

**Interactions**
- Open a property workspace while preserving regional return context.
- Assign a regional intervention.
- Request a property-manager update.
- Escalate to a higher-level role.
- Acknowledge an alert without changing the underlying source status.

**API / data mapping**
- `GET /api/v1/regions/{regionPublicId}/briefing`
- `GET /api/v1/regions/{regionPublicId}/exceptions`
- `GET /api/v1/actions?scope=region` (scope resolved server-side; no client-trusted scope string)
- Sources: semantic regional rollups, property facts, exception/action data and refresh metadata.
- Authorization: explicit region scope + `region.briefing.read`.
- Acceptance: rollups reconcile to the set of properties the user is authorized to see, not the full region if access is restricted.

### P05-S02 — Portfolio Performance

**Purpose:** compare properties consistently and reveal the drivers of regional performance.

**Main view**
- Selectable measures: occupancy, leasing pace, renewals, available units, unit readiness, work-order SLA, revenue/NOI where permitted.
- Property comparison table with actual, plan, variance, trend, status and data coverage.
- Small-multiple trends by property.
- Filters: period, property subset, asset type, campus/partner (only where supported), metric family.
- Sort by variance, risk, trend or property name.

**Interactions**
- Drill into property and preserve measure/period.
- Compare selected properties.
- View metric definition and source coverage.
- Save comparison view.
- Export only when the user has export permission and data distribution is allowed.

**API / data mapping**
- `GET /api/v1/regions/{regionPublicId}/performance`
- `GET /api/v1/metrics`
- `GET /api/v1/metrics/{metricPublicId}/definition`
- Sources: semantic views and governed metric catalogue.
- Authorization: region scope plus metric-family permissions; financial measures may be hidden independently.
- Acceptance: every property row includes status/coverage; aggregation rules are metric-specific (e.g. weighted occupancy, not simple average of property percentages).

### P05-S03 — Property Comparison & Drilldown

**Purpose:** understand why two properties differ and whether the difference is structural or operational.

**Comparison workspace**
- Select 2–5 authorized properties.
- Align reporting period, plan version and metric definitions.
- Compare trend, distribution and driver breakdown.
- Highlight differences in unit mix, leasing funnel, readiness, service and expenses where data supports it.

**Interactions**
- Open a driver (e.g. vacant-not-ready) to contributing records.
- Compare property cohorts only when cohort definitions are explicit.
- Save a comparison.
- Create a cross-property action or intervention.

**API / data mapping**
- `POST /api/v1/analysis/comparisons`
- `GET /api/v1/analysis/comparisons/{comparisonPublicId}`
- Supporting property performance and metric definition endpoints.
- Sources: semantic metric layer; analysis configuration in `app`.
- Authorization: every selected property must pass the same scope check.
- Acceptance: reject comparisons with incompatible metric definitions or periods unless the UI clearly labels the adjustment.

### P05-S04 — Exceptions & Interventions

**Purpose:** turn regional signals into owned interventions.

**Exception queue**
- Severity, property, category, measure, magnitude, duration, trend, owner, last reviewed.
- Categories: leasing, occupancy, unit readiness, work orders, finance, data quality and commitments.
- Group recurring exceptions across properties.
- Distinguish system-generated exceptions from manager-created observations.

**Intervention detail**
- Evidence and contributing records.
- Impact estimate, clearly labelled if modeled.
- Root-cause hypothesis (not asserted fact).
- Assigned property owner and regional sponsor.
- Due date, status, updates and escalation history.

**Interactions**
- Acknowledge / assign / escalate.
- Request explanation from property manager.
- Create intervention plan with milestones.
- Link multiple exceptions to one intervention.
- Close only after resolution evidence is recorded.

**API / data mapping**
- `GET /api/v1/regions/{regionPublicId}/exceptions`
- `POST /api/v1/interventions`
- `GET /api/v1/interventions/{interventionPublicId}`
- `PATCH /api/v1/interventions/{interventionPublicId}`
- Sources: exception rules/results in `ops` or governed application layer; intervention/action records in `app`; semantic metrics in `sem`.
- Authorization: region scope; property-level users see only interventions assigned/shared with them.
- Acceptance: exception rule version and evaluation timestamp are retained; manual overrides are audited.

### P05-S05 — Weekly Regional Review

**Purpose:** assess momentum, recurring problems and intervention effectiveness.

**Sections**
- Regional scorecard vs plan and prior week.
- Property ranking by selected measures.
- New / persistent / resolved exceptions.
- Intervention progress and overdue commitments.
- Cross-property patterns and operational best practices.
- Decisions and next-week priorities.

**Interactions**
- Filter by property cohort and metric.
- Open property review.
- Assign regional action.
- Record review decisions and owner commitments.
- Export authorized review pack.

**API / data mapping**
- `GET /api/v1/regions/{regionPublicId}/performance/weekly`
- `GET /api/v1/regions/{regionPublicId}/exceptions`
- `GET /api/v1/interventions`
- `POST /api/v1/reviews`
- Sources: weekly semantic measures, action/intervention history and calendar.
- Authorization: region scope and report permission.
- Acceptance: week definition, plan version and property coverage appear in the review header.

### P05-S06 — Monthly Regional Performance

**Purpose:** explain regional results and identify decisions required above the property level.

**Sections**
- Actual vs budget / plan with contribution by property.
- Occupancy, leasing, renewals and readiness drivers.
- Expense / NOI variance where certified and authorized.
- Forecast outlook and risk concentration.
- Capital / vendor / staffing requests.
- Properties requiring recovery plans.
- Executive-ready narrative and supporting evidence.

**Interactions**
- Decompose regional variance by property and metric.
- Open a property monthly review.
- Create or escalate a recovery plan.
- Save management commentary with evidence.
- Generate authorized report package.

**API / data mapping**
- `GET /api/v1/regions/{regionPublicId}/performance/monthly`
- Finance endpoints where supported.
- `POST /api/v1/reports` and report status/download endpoints.
- Sources: finance and operating facts, semantic rollups, review/action data.
- Authorization: region scope plus separate financial/report/export permissions.
- Acceptance: regional values use correct weighted/aggregated definitions; unsupported detail is labelled rather than estimated silently.

---

## 9. Cross-persona workflow: exception to resolution

1. A governed metric or operational rule identifies an exception.
2. The system records the rule version, scope, evaluation time and evidence.
3. The Property Manager sees the property exception and can investigate.
4. The manager creates or updates an action with owner and due date.
5. The Regional Manager sees the exception if it meets regional visibility rules or is explicitly escalated.
6. The Regional Manager assigns support or creates an intervention.
7. The Property Manager records progress and evidence.
8. The source condition is re-evaluated; the exception becomes resolved only when its closure rule is satisfied.
9. Both users can see the audit trail appropriate to their permissions.

No AI-generated statement should be treated as an authoritative exception or approval without an explicit user action.

---

## 10. Technical traceability matrix

| UX element | Semantic / source concept | API surface | Authorization | Key test |
|---|---|---|---|---|
| Property / region context | Property, region, user scope | `/me`, `/workspace`, `/filters/context` | Scope grants | User cannot select unauthorized scope |
| Briefing KPI cards | Governed semantic metrics | Property/region briefing | Metric + scope permission | Values reconcile to metric definition |
| Leasing funnel | Application and lease stages | Leasing summary, applications | Leasing read | Funnel stages reconcile and stage age is valid |
| Occupancy | Unit/lease/occupancy facts | Occupancy summary, units | Occupancy read | Vacant, leased and occupied remain distinct |
| Unit readiness | Unit status/readiness | Units, unit detail | Property scope; update permission | Missing readiness never becomes ready by default |
| Work-order queue | Work-order facts and SLA rules | Work orders | Work-order read/update | SLA uses configured calendar and transitions are audited |
| Action queue | Application action records | Actions | Assignment/scope rules | Cross-property access denied without grant |
| Regional comparison | Semantic metric catalogue | Region performance, metrics | Region + metric-family scope | Weighted aggregation and coverage are correct |
| Exception queue | Rule results and source evidence | Exceptions | Scope + exception permissions | Rule version/evaluation timestamp retained |
| Intervention | Action/intervention records | Interventions | Region/property grants | Assignment and closure audit retained |
| Weekly/monthly review | Semantic snapshots and review records | Performance, reviews | Scope + finance/report permissions | Period and plan version explicit |
| Reports/export | Report definitions and jobs | Reports/exports | Report/export permissions | No unauthorized rows or fields in export |
| AI briefing | Governed semantic data + evidence | AI ask/briefing endpoint | Same scope as UI | Prompt cannot bypass scope or expose hidden fields |
| Freshness/trust | Pipeline and quality metadata | Refresh/data quality/metric definitions | Data metadata read | Stale/partial/unavailable state renders correctly |

---

## 11. API contract and implementation guidance

The endpoint names above are proposed route shapes aligned to the existing Campus Insights API package; verify each exact operation against the current OpenAPI file before implementation. Prefer composite briefing endpoints that return page-ready sections and metadata, with focused detail endpoints for drilldown.

A response should include, as applicable:
- Public GUIDs only
- Metric value and unit
- Metric definition/public reference
- Scope and period
- Comparison basis / plan version
- Freshness state and source timestamp
- Coverage / certification state
- Evidence references and permitted drilldown links

Do not return internal BIGINT identifiers, even as hidden JSON properties.

### Example response shape (illustrative only)

```json
{
  "property": {
    "publicId": "a0c7d3f0-4b29-4dcb-8a62-20f48f04c110",
    "name": "Harbour Point Residences"
  },
  "period": {
    "label": "December 2026",
    "startDate": "2026-12-01",
    "endDate": "2026-12-31"
  },
  "metrics": [
    {
      "metricKey": "physical_occupancy",
      "value": 0.942,
      "unit": "percent",
      "status": "ILLUSTRATIVE",
      "definition": "Occupied units divided by rentable units for the selected effective date.",
      "comparison": {
        "label": "Prior month",
        "value": 0.936
      }
    }
  ],
  "dataStatus": {
    "state": "ILLUSTRATIVE",
    "asOf": "2026-12-06T09:00:00-08:00",
    "coverage": "Synthetic demonstration portfolio"
  }
}
```

---

## 12. Security and privacy requirements

- Resolve user identity from validated OIDC/JWT claims; do not accept user identity from request body.
- Resolve scope grants server-side for every request.
- Apply row-level scope filtering before aggregation and before returning drilldown records.
- Recheck authorization on every mutation and report download.
- Use public GUIDs for all resource identifiers; map to BIGINT only inside the service/repository boundary.
- Do not place BIGINT identifiers in telemetry, browser errors, analytics events or AI context.
- Separate permissions for read, update, assign, approve, export and view sensitive applicant/financial fields.
- Keep audit records for status, assignment, approval, export and configuration changes.
- AI tools must call the same authorization-enforcing application services as normal APIs.

---

## 13. Responsive behavior

| Workflow | Desktop | Mobile |
|---|---|---|
| Daily briefing | Multi-panel operational overview | Priorities, alerts and next actions |
| Leasing queue | Dense sortable table + funnel | Filterable application cards |
| Unit readiness | Status board + schedule | Unit list, readiness update |
| Work orders | Table with saved views | Priority queue and quick update |
| Actions | Board/list with filters | Assigned-to-me and due-date focus |
| Regional comparison | Multi-property table and small multiples | Exception-ranked property list |
| Weekly/monthly review | Analysis, commentary and export | Read summary, add notes, complete commitments |

---

## 14. Recommended implementation sequence

1. Shared shell, identity, authorized context and trust-state components.
2. P06 Property Briefing composite endpoint and page.
3. P06 actions and work-order queues.
4. P06 leasing and occupancy/readiness.
5. P05 Regional Briefing and property attention queue.
6. P05 performance comparison and drilldowns.
7. Exception/intervention lifecycle shared by both roles.
8. Weekly and monthly reviews.
9. Reports, export controls and governed AI briefing.

Build the shared semantic and authorization foundations before polishing visual details. A beautiful dashboard built on inconsistent metric definitions or incomplete scope enforcement will undermine trust.
