# Campus One — AI Agency, C# Agent Architecture & Claude Implementation Blueprint

**A practical design for an event-driven, multi-agent operating layer across Campus Insights, Campus Leasing, Campus Living, Campus Family, Campus Crew and Campus Connect**

**Prepared:** December 20, 2026  
**Scope:** Proposed U.S.-only Campus One product and engineering strategy  
**Implementation direction:** C# / ASP.NET Core backend, SQL Server, asynchronous messaging, SignalR, Slack, Claude API  
**Status:** Architecture and product recommendations for validation; not an assertion of Campus Apartments' approved systems, data rights, contracts, or operating procedures.

---

# Executive Summary

Campus One should implement AI agency as a **governed backend capability that continuously observes approved business events, understands their operational context, coordinates bounded work, and returns the right next action to the right person**. It should not be implemented as a collection of chat windows that happen to call an LLM. The product opportunity is to turn the six-app suite into a coordinated operating environment in which intelligence can move from data change to useful intervention—and then measure whether the intervention improved a business outcome.

The recommended design uses **C# services as the control plane and Claude as a reasoning component**. C# owns identity, authorization, event consumption, deterministic rules, state machines, workflow execution, source-system adapters, audit, retry, idempotency, delivery and policy enforcement. Claude interprets ambiguous information, classifies and summarizes evidence, extracts structured facts, proposes plans, drafts communications, selects among explicitly offered tools and explains findings. Claude must never be the authority for permissions, financial truth, eligibility, safety, legal interpretation or whether an irreversible action is allowed.

The recommended intelligence pattern is:

1. **Observe:** Entrata and other approved systems, Campus One workflows, user interactions, documents and operational events publish normalized changes into an event backbone.
2. **Detect:** Mycroft applies deterministic thresholds, state-transition rules, correlation, deduplication and data-quality gates. It creates a finding only when evidence and coverage are sufficient.
3. **Enrich:** A domain agent retrieves the minimum permitted context from governed APIs and canonical data products. It checks freshness, provenance, business calendar and related work.
4. **Reason:** Claude performs a bounded task: classify, explain, extract, compare, recommend, draft or choose from a small tool set. Output is schema-constrained and validated by C#.
5. **Coordinate:** A C# workflow orchestrator creates a task, requests an approval, routes a case, schedules a reminder, or invokes an approved low-risk action. Cross-agent handoffs use explicit contracts and durable state—not free-form agent-to-agent conversation.
6. **Notify:** The system delivers a concise, role-aware notification through in-app inbox, SignalR to currently connected users, Slack for approved internal collaboration, and asynchronous email/SMS/push providers where separately authorized.
7. **Learn:** The system records acknowledgement, action, elapsed time, outcome and false-positive feedback. Performance is measured against leasing conversion, readiness, service recovery, collections process, cost control, partner delivery and other approved KPIs.

The architecture should retain the established **Mycroft / InsightCharts / Winston** pattern:

- **Mycroft is the authoritative intelligence and detection control plane.** It owns monitoring coverage, deterministic rules, event correlation, finding identity, severity, evidence references, lifecycle, routing intent and outcome measurement.
- **InsightCharts is the decision and analysis surface.** It exposes governed measures, drill-through and scenario exploration; agents can prepare analyses but cannot silently redefine certified KPIs.
- **Winston is the employee-facing AI guide and orchestrator.** It explains Mycroft findings, investigates with permission-aware tools, prepares actions and hands consequential decisions to authorized employees.
- **Hudson is the resident-facing concierge in Campus Living.** Hudson is a separate audience-bounded assistant, not Winston with a different skin. It can answer approved property questions, guide resident tasks, intake service requests and hand off sensitive or urgent issues.
- Campus Leasing, Campus Family, Campus Crew and Campus Connect each receive narrowly scoped assistants and specialist agents. Their tools, retrieval indexes, prompts, memory and notification audiences must be isolated by application and relationship scope.

## Why this matters competitively

The market has already moved past generic chatbots. Entrata has announced Entrata Pro, Agent Studio, ELI Console and AI Admin, positioning permission-aware agents, source-linked findings, daily decision queues and governance inside the system of record. Yardi's Virtuoso Enterprise emphasizes one connected data foundation, native agents across leasing, accounting, maintenance and resident workflows, plus model connectors including Claude. RealPage's Lumina AI Suite combines a coordinated AI workforce, operational intelligence, institutional intelligence and governed data access. Cardinal Group has publicly described a data-first transformation using BigQuery and Gemini-powered knowledge agents across a large student-bed portfolio. These are strong signals that Campus One cannot differentiate simply by saying it has AI.

Campus One's opportunity is to differentiate through **cross-system orchestration across the entire student-housing lifecycle**, especially where no single PMS owns all the context: prospect-to-resident transition, student/guarantor relationships, academic-term move-in, unit/bed readiness, vendor field execution, university/P3 obligations, and the link between operational execution and portfolio/asset outcomes. Entrata remains a key system of record in the near term; Campus One should complement it, not attempt a premature replacement. The durable product asset is the canonical Campus model, event history, relationship graph, governed agent toolset, workflow state, cross-app notification fabric and measured intervention learning.

## What this document proposes

This blueprint defines:

- a concrete C# architecture for event-driven agents using Claude;
- agent runtime, tool contracts, memory, retrieval, guardrails and model routing;
- a Mycroft detection-to-agent workflow and notification delivery model;
- a broad catalogue of specialist agents across all six apps;
- detailed agent designs mapped to the 45 personas and 540 feature recommendations in the Campus One feature catalogue;
- cross-app orchestration examples and message/event contracts;
- Slack, SignalR and asynchronous notification patterns;
- implementation phases, pilot designs, KPIs, testing and governance;
- a practical C# implementation skeleton and backlog decomposition.

**Core recommendation:** Build a small, reusable agent platform and deploy a broad range of narrowly scoped business agents on top of it. Do not build 45 independent chatbots or one unrestricted autonomous agent. Begin with 5–7 high-value agents and a strong event/notification foundation; add specialists as source coverage and operating trust improve.

---

# 1. Product and Competitive Context

## 1.1 The Campus One application boundaries

| App | Primary audience | AI purpose | Assistant / agent boundary |
|---|---|---|---|
| Campus Insights | Employees and leadership | Detect business changes, explain performance, prepare decisions and coordinate internal work | Mycroft, Winston and specialist employee agents; access scoped by role/property/region/entity |
| Campus Leasing | Prospects, applicants and leasing staff | Answer approved questions, match inventory, advance tour/application tasks, improve follow-up | Public prospect concierge and staff-side leasing agents; no autonomous applicant decisions or pricing changes |
| Campus Living | Residents and service teams | Resident self-service, maintenance intake, move-in/out, packages, amenities and service recovery | Hudson and resident-service agents; resident's own records only |
| Campus Family | Parents, guarantors and delegated supporters | Explain authorized tasks, documentation, guaranty/payment steps and move-in coordination | Family assistant; only explicitly delegated information and actions |
| Campus Crew | Internal dispatch, vendors and field workers | Package jobs, coordinate crews, capture field evidence, sequence turns and verify completion | Crew agents; assigned-job scope only, no unrestricted resident/property access |
| Campus Connect | University/P3 partner and Campus partnership staff | Manage agreement obligations, milestones, partner reporting and approved collaboration | Partner assistant and obligation/reporting agents; agreement-scoped access and disclosure controls |

The assistant is not the security boundary. The server is. A user who has two relationships (for example, resident and guarantor, or vendor employee and resident) must not receive merged permissions by virtue of one login. Relationship, role, delegated grant, app audience, resource scope and purpose must be resolved server-side on every retrieval and action.

## 1.2 Competitive implications

### Entrata
Entrata's public product direction is especially important because it is the likely incumbent system of record. Entrata Pro describes ELI Console, Agent Studio, Analytics and AI Admin; it emphasizes permission-aware answers, source-linked findings, daily decision queues, configurable agents and centralized audit/policy/cost controls. Its broader agentic product direction places AI directly in leasing, maintenance, accounting, payments and operations. This makes duplicating basic PMS workflows a weak strategic choice. Campus One should exploit its cross-app and cross-system position: coordinate work where the workflow spans Entrata plus other systems, Campus-owned data and external constituents.

### Yardi
Virtuoso Enterprise describes native AI embedded in property operations and accounting, Premium Agents for invoice intake/GL coding/work-order routing/inspections/anomaly triage, a conversational assistant, an agent composer, and model connectors including Claude. Its strategic strength is the unified platform and system-of-record context. Campus One should respond with student-housing-specific relationship and workflow semantics, not a generic Yardi-like assistant.

### RealPage
Lumina's public positioning connects a coordinated AI workforce with operational intelligence, institutional intelligence and governed data access. Publicly described agents include leasing, operations/facilities, analytics and spend. This is the closest strategic analogue to Mycroft + specialist agents + InsightCharts. Campus One must prove value through the quality of its student-housing event model and the ability to coordinate people and systems across the full lifecycle.

### Cardinal Group and data-first operators
Cardinal Group's public case material describes a data platform based on BigQuery, student-bed scale monitoring, automated leasing reports and Gemini-powered knowledge management. The lesson is that agents are only as valuable as the canonical data, refresh, lineage and adoption behind them. Campus One should invest in event coverage and trustworthy data before expanding autonomous behavior.

### Operator-led AI programs
Public work by large student-housing operators demonstrates demand for AI across lead response, resident communication, renewals, delinquency/collections processes and maintenance. The competitive benchmark is no longer whether an AI agent can respond 24/7; it is whether the agent can accurately progress a workflow, preserve a human handoff and show measurable incremental value.

### Competitive white space for Campus One
1. **Academic-term orchestration:** connect lease, bed, room, arrival, turn, work-order, vendor, move-in and university calendar signals into a single readiness picture.
2. **Constituent-aware support:** make the resident, guarantor, parent, vendor and university partner experiences distinct but connected under strict delegated permissions.
3. **Cross-system action continuity:** follow a task from detection to assignment, source-system update, proof, review and business outcome.
4. **Operational-to-financial reasoning:** connect a late turn, unresolved maintenance issue or leasing pace gap to inventory, rent exposure, service impact and asset performance—without pretending that a model is an accountant.
5. **Human-centered notifications:** route a finding to the person who can resolve it, through their preferred approved channel, with one actionable next step and a durable link back to the work item.
6. **Agent governance as a product capability:** visible coverage, provenance, confidence, autonomy tier, approvals, cost and outcome measures.

Campus One should assume incumbent platforms will continue adding embedded AI. Its competitive advantage must be the layer that makes the entire operating ecosystem work together, including the parts not controlled by the PMS.

---

# 2. AI Agency: What an Agent Is—and Is Not

## 2.1 Definition

For Campus One, an **AI agent** is a bounded software worker that receives a business task or event, obtains authorized context, uses an LLM when reasoning is beneficial, invokes a small set of typed business tools, and returns a validated result or proposed action to a governed workflow. An agent has:

- a named business purpose and accountable owner;
- an explicit trigger or invocation contract;
- allowed data domains and resource scopes;
- a bounded tool catalogue;
- input/output schemas and validation rules;
- an autonomy tier and approval policy;
- execution limits (time, tokens, tool calls, spend, retries);
- durable state and idempotency keys;
- audit, provenance and outcome telemetry;
- defined escalation and failure behavior.

An agent is not a background process that can query arbitrary SQL, browse every app database, send any message, or execute whatever Claude suggests. An agent is not a prompt plus a service account. It is a governed business capability.

## 2.2 Use deterministic code for certainty; use Claude for ambiguity

| Task | Preferred implementation | Why |
|---|---|---|
| Detect occupancy below a numeric threshold | C# rule / SQL query | Deterministic, testable, inexpensive |
| Identify a missing required document | C# workflow state + document metadata | No LLM needed for known requirements |
| Extract clauses, dates or obligations from unstructured agreement text | Claude structured extraction + deterministic validation | Language interpretation is useful; dates/owners still require validation |
| Explain why a portfolio KPI changed | SQL/semantic metric service + Claude narrative | Calculations must be governed; explanation can be generated |
| Decide whether an action is permitted | Authorization/policy engine in C# | Never delegate authorization to the model |
| Suggest next-best follow-up based on evidence | Claude with constrained playbook/tool options | Contextual reasoning adds value |
| Create an internal task | C# workflow service after policy/approval | Durable and auditable |
| Approve an applicant, change rent, post a payment, grant physical access | Authorized human / authoritative system | Consequential decision and regulated or safety-sensitive activity |
| Route a notification to a user | C# recipient resolver and delivery service | Audience and channel policy must be deterministic |

The most efficient pattern is **rules first, model second, policy gate third**. Do not send every CDC row to Claude. Normalize and consolidate events, evaluate deterministic conditions, and invoke a model only when the task needs semantic interpretation, contextual synthesis, communication drafting or a decision among approved options.

## 2.3 Agent archetypes

1. **Monitor agents:** subscribe to Mycroft findings or domain events, enrich context and assess impact.
2. **Investigator agents:** retrieve evidence and explain root-cause hypotheses with citations/provenance.
3. **Concierge agents:** converse with prospects, residents, families, vendors or partners within an isolated knowledge/tool boundary.
4. **Workflow agents:** prepare and advance tasks across systems, with approvals where required.
5. **Document agents:** classify, extract, compare and summarize documents; preserve source offsets and confidence.
6. **Forecast/optimization agents:** produce scenarios or recommendations from approved deterministic data products; do not make authoritative forecasts without review.
7. **Quality agents:** compare evidence against a checklist, identify missing proof and route human verification.
8. **Knowledge agents:** answer questions from approved SOPs, property guides, contracts and policies with retrieval citations.
9. **Communications agents:** draft channel-appropriate messages and summarize threads; humans or policies control sending.
10. **Governance agents:** monitor AI coverage, cost, evaluation failures and policy exceptions; they do not self-grant permissions.

---

# 3. Target C# Architecture

## 3.1 Logical architecture

```text
Authoritative systems / Campus One apps
  Entrata | CRM | Accounting | Document store | Access control | Vendor tools | University sources
      |
      v
Integration adapters + webhooks + approved polling + imports
      |
      v
Event ingress (Inbox) -> validation -> canonicalization -> outbox
      |
      v
Message broker / async streams
  Domain events | Mycroft events | Agent commands | Notification commands
      |
      +------------------------------+
      |                              |
      v                              v
Mycroft Detection Service       Workflow / Case Service
  rules, thresholds,             durable state, tasks,
  correlation, dedupe,           approvals, SLA, timers
  coverage, findings                   |
      |                                |
      v                                v
Agent Orchestrator <----> Agent Runtime / Specialist agents
  routing, budgets,            Claude API + typed tools
  autonomy policy,             retrieval, structured output
  model selection                     |
      |                                v
      +-------------------------- Tool Gateway
                                  auth + policy + domain APIs
                                        |
                                        v
                             Campus One domain services
                                        |
                    +-------------------+--------------------+
                    |                   |                    |
                    v                   v                    v
              Notification Hub     Audit / Telemetry     Data products
              Slack / SignalR      evaluation / cost     SQL / search index
              inbox / push/email   outcome metrics       InsightCharts
```

## 3.2 Recommended service boundaries

Start with a **modular monolith or a small number of deployable services**, not dozens of microservices. Preserve clear modules and contracts so high-volume components can be separated later.

| Module/service | Responsibility | Must not do |
|---|---|---|
| Integration Hub | Source adapters, quota management, webhooks, polling, normalization, reconciliation | Let LLMs call source APIs directly |
| Event Ingress | Validate, dedupe, persist and publish domain events | Execute business decisions from raw payloads |
| Mycroft | Deterministic monitoring, correlation, finding lifecycle and monitoring coverage | Use an LLM as the only detector |
| Agent Orchestrator | Choose agent, model tier, budget, policy and execution path | Grant tools based on model-requested intent alone |
| Agent Runtime | Run Claude message/tool loops, validate outputs, maintain bounded context | Hold a broad unrestricted database credential |
| Tool Gateway | Expose typed, authorized operations with schemas and audit | Expose generic SQL, shell, arbitrary HTTP or unrestricted search |
| Workflow/Case Service | Tasks, approvals, assignments, SLAs, timers, escalations and completion | Treat a chat transcript as workflow state |
| Knowledge/Retrieval | Search approved SOPs, property knowledge, agreements and policies | Mix audience indexes or ignore source ACLs |
| Notification Hub | Resolve recipients, preferences, urgency, channel and delivery state | Let Claude choose recipients or bypass opt-outs |
| Conversation Service | Conversation metadata, message history, app scope, summaries and handoff | Share memory across unrelated app audiences |
| AI Governance | Agent registry, policy, prompts, model allow-list, evals, budgets and audit | Permit production prompt changes without review |

## 3.3 C# / .NET baseline

Recommended starting point:

- ASP.NET Core on a currently supported .NET LTS release selected at project start.
- Official Anthropic C# SDK (`Anthropic` NuGet package) or a small internal adapter around the documented Messages API.
- `IHttpClientFactory` for non-SDK calls and provider adapters; resilience policies for transient failures.
- `Microsoft.Extensions.Hosting` worker services for consumers and scheduled reconciliation.
- SQL Server for canonical operational state, findings, workflow, agent run metadata, audit references and outbox/inbox.
- A durable broker/stream selected to fit Campus infrastructure (Azure Service Bus, Kafka, RabbitMQ or equivalent). Keep transport behind interfaces.
- SignalR for connected-user real-time updates; never use it as the durable event store.
- Slack app for internal collaboration; Slack messages are notifications and collaboration, not the source of truth.
- OpenTelemetry-compatible traces, metrics and structured logs with correlation IDs.
- Redis or broker-backed distributed coordination only where needed; do not make volatile cache the record of workflow state.

Anthropic's official C# SDK documentation identifies the `Anthropic` package as the official SDK for current major versions and documents `IChatClient` integration. Claude tool use follows a client-tool loop: the model emits a typed tool-use block; the C# application executes the function; the result is sent back to Claude. The application—not Claude—executes tools and enforces authorization. Pin SDK/API versions, test upgrades and keep the model identifier configurable rather than hard-coded into business logic.

## 3.4 Model routing

Use different model classes for different work, based on latency, quality and cost measurements. Keep the exact model selection configurable in AI Governance.

| Workload | Model strategy | Example |
|---|---|---|
| Simple classification / extraction | Lower-cost fast model, constrained output | Categorize a resident issue, classify inbound document |
| Contextual explanation / support answer | Balanced model with retrieval | Explain a leasing pace alert, answer a property-policy question |
| Multi-document reasoning / complex investigation | Higher-capability model, strict budget | Compare contract amendments, analyze multi-factor asset risk |
| Large-volume deterministic monitoring | No LLM | Threshold checks, stale-feed detection, SLA timers |
| Drafting sensitive communications | Balanced model plus human review | Family payment guidance, partner report commentary |
| Vision/document analysis | Model capability approved for modality; validate against benchmark | Inspect submitted completion photos, extract scanned invoice fields |

Do not assume the most capable model is best for every agent. Benchmark on a representative Campus test set and compare accuracy, latency, tool-call rate, escalation rate and cost per resolved workflow.

---

# 4. Event-Driven Monitoring and Mycroft

## 4.1 Mycroft is the authoritative detector

Mycroft should be responsible for deciding **that a business condition exists**, not asking Claude to continuously watch raw data and invent alerts. It consumes canonical domain events and scheduled snapshots, applies versioned rules, correlates related signals, suppresses duplicates and produces a finding with:

- stable finding GUID;
- rule/monitor ID and version;
- entity references (property, bed, lease, resident, work order, vendor, agreement, etc.);
- detection and observed timestamps;
- source timestamps where available, clearly distinguished from local observation;
- severity, impact band and confidence/coverage status;
- evidence references and calculation version;
- affected persona/audience candidates (not final authorization);
- recommended investigation/agent type;
- lifecycle state (open, acknowledged, assigned, in progress, mitigated, resolved, dismissed, reopened);
- dedupe/correlation key and related finding links.

Mycroft should know the difference between a real business exception and a data-quality exception. If a source is stale, an event feed is incomplete or a required field is absent, the system should create a monitoring-coverage issue rather than assert that the business condition is healthy.

## 4.2 Monitoring pipeline

1. Ingest event into durable inbox with source event ID and idempotency key.
2. Validate schema and tenant/property/source identity.
3. Map source identifiers to Campus canonical GUID references.
4. Persist raw reference and normalized event; retain source timestamp and local observed timestamp separately.
5. Publish canonical event through transactional outbox.
6. Mycroft evaluates applicable rules using deterministic services and certified metrics.
7. Correlation groups related events into one operational finding (for example, multiple work-order changes related to one move-in readiness risk).
8. Apply severity, coverage and audience candidate logic.
9. Persist finding state and publish `FindingCreated` / `FindingUpdated` event.
10. Agent Orchestrator decides whether a specialist agent is required, whether it can run automatically, and which budget/policy applies.
11. Agent enriches the finding, generates a structured assessment and proposed action.
12. Workflow service creates or updates the task/approval/case.
13. Notification Hub resolves recipients and delivers via channels.
14. Outcome events update finding and business KPI telemetry.

## 4.3 Event families to prioritize

| Domain | Example event | Mycroft condition / use |
|---|---|---|
| Leasing | `ProspectCreated`, `LeadResponseDue`, `TourBooked`, `ApplicationStageChanged`, `LeaseExecuted` | Response SLA, stage aging, funnel conversion, inventory-to-demand mismatch |
| Inventory | `BedAvailabilityChanged`, `UnitReadinessChanged`, `LeaseCoverageChanged` | Availability inconsistency, upcoming vacant bed, term-specific capacity risk |
| Resident | `MoveInScheduled`, `MoveOutScheduled`, `ResidentRequestCreated`, `PackageExceptionRaised` | Move-in blocker, unresolved service request, arrival support |
| Maintenance | `WorkOrderCreated`, `PriorityChanged`, `WorkOrderOverdue`, `WorkOrderCompleted` | Safety/habitability escalation, aging, repeat issue, turn blocker |
| Crew | `JobAccepted`, `WorkerAssigned`, `WorkerCheckedIn`, `EvidenceSubmitted`, `InspectionFailed` | No-show, credential issue, scope mismatch, incomplete proof, rework |
| Family | `GuarantyTaskChanged`, `RequiredDocumentMissing`, `DelegationGranted`, `DelegationExpired` | Authorized family task reminder, stale delegation |
| Finance | `ChargePosted`, `PaymentStatusChanged`, `InvoiceReceived`, `BudgetVarianceObserved` | Reconciliation exception, invoice anomaly, forecast deviation; no autonomous posting |
| Vendor | `CredentialExpiring`, `InsuranceExpired`, `SlaBreached`, `InvoiceMismatch` | Assignment eligibility hold, renewal notice, spend/policy review |
| Partnership | `AgreementMilestoneDue`, `DeliverableSubmitted`, `ReportRejected`, `MeetingActionOverdue` | Obligation risk, partner reporting readiness, escalation |
| Platform | `SourceSyncFailed`, `QuotaApproaching`, `DataFreshnessBreached`, `SchemaDriftDetected` | Suppress downstream business certainty; alert integration owner |
| AI | `AgentRunFailed`, `ToolDenied`, `ModelCostExceeded`, `EvalRegressionDetected` | Governance and reliability alert |

## 4.4 Event correlation examples

- **Move-in risk:** lease confirmed + move-in date approaching + one or more readiness tasks incomplete + open work order or failed inspection. Create one finding per bed/unit/move-in episode, not one alert per event.
- **Lead leakage:** new prospect inquiry + no first response within approved service target + no recorded contact event. Do not send an alert if the CRM feed is stale or the lead was already assigned/closed.
- **Repeat maintenance issue:** multiple work orders for same normalized asset/location/problem class inside a time window. The LLM can summarize narrative similarities, but the deterministic correlation key and source evidence remain visible.
- **Vendor readiness risk:** upcoming turn batch + assigned vendor has expiring credential or repeated missed SLA. Do not silently reassign or grant access; route to dispatch owner.
- **Partner reporting risk:** report deadline approaching + missing certified data or unresolved reconciliation exception. Generate a draft readiness brief; never publish externally without approval.

---

# 5. Agent Design Catalogue

The following designs are proposed specialists. Each includes a business mission, trigger, inputs, Claude's role, tools, outputs, autonomy, notifications and value. Agents should be implemented as configurations over a shared runtime wherever possible; avoid creating a bespoke service for each one until volume or ownership justifies it.

## 5.1 Campus Insights — Mycroft, Winston and portfolio agents

### CI-A01 — Leasing Pace & Conversion Investigator
**Mission:** Explain a leasing pace or funnel exception and prepare a focused recovery action list.  
**Trigger:** Mycroft detects pace below a certified target curve, stage aging, lead-response breach or material conversion movement.  
**Inputs:** Property/term/bed-type cohort, certified leasing funnel measures, inventory and availability, lead source mix, stage timestamps, recent changes, prior-period baseline and data freshness.  
**Claude task:** Summarize what moved, distinguish volume from conversion effects, rank plausible drivers supported by evidence, identify missing evidence, and draft a human-reviewed action plan. It must label hypotheses separately from observed facts.  
**Tools:** `GetCertifiedLeasingMetrics`, `GetPropertyInventory`, `GetFunnelCohort`, `GetLeadStageAging`, `GetPriorFindingHistory`, `CreateInternalTaskDraft`, `RequestLeasingManagerReview`.  
**Output:** Structured diagnosis, supporting metric IDs, evidence links, affected cohorts, proposed owners/actions and confidence/coverage flags.  
**Autonomy:** L2 recommendation and task draft; no rent, concession, applicant or marketing-budget changes.  
**Notifications:** Leasing manager and relevant regional manager in Campus Insights; optional private Slack alert to approved leasing operations channel for high-severity findings.  
**Business value:** Faster detection of missed leasing targets, improved response and conversion, less spreadsheet investigation. Competitive positioning: a cross-source student-term-aware diagnosis rather than a generic lead chatbot.

### CI-A02 — Occupancy, Bed & Inventory Risk Agent
**Mission:** Find mismatches between future inventory, signed lease coverage, move-in timing and demand.  
**Trigger:** Availability/lease coverage changes, upcoming term milestones, material cancellation or an inventory snapshot.  
**Inputs:** Bed/room/unit model, lease term, occupancy, signed/preleased status, move-in/out, readiness, pricing source where permitted, forecast assumptions.  
**Claude task:** Explain the operational meaning of the mismatch and identify which properties/cohorts need review. Use deterministic calculations for exposure; Claude explains the context.  
**Tools:** `GetBedInventory`, `GetLeaseCoverage`, `GetAcademicTermCalendar`, `GetReadinessStatus`, `CreateInventoryReviewTask`.  
**Output:** Inventory risk brief with affected GUID references, days-to-need, coverage gaps and proposed review owner.  
**Autonomy:** L2.  
**Notifications:** Property manager, leasing operations, regional manager; executive summary only when portfolio materiality threshold is crossed.  
**Value:** Protects occupancy and reduces lost leasing opportunities caused by availability/readiness mismatch.

### CI-A03 — Move-In Readiness Risk Orchestrator
**Mission:** Coordinate readiness risks across leasing, property operations, maintenance and Campus Crew.  
**Trigger:** Move-in date enters configured risk window while one or more required dependencies remain incomplete.  
**Inputs:** Lease/move-in state, bed assignment, unit turn state, inspections, work orders, vendor assignments, access readiness, resident communication status.  
**Claude task:** Build a concise blocker narrative, group dependencies, identify missing/contradictory status and propose the next responsible team.  
**Tools:** `GetMoveInReadiness`, `GetOpenWorkOrders`, `GetTurnTasks`, `GetVendorJobStatus`, `CreateCrossAppCase`, `AssignTaskDraft`, `DraftResidentStatusMessage`.  
**Output:** One readiness case per move-in episode, dependency graph, accountable owners, escalation clock and resident-safe message draft.  
**Autonomy:** L2; L3 only for low-risk internal reminders and approved status notices. Never mark a unit ready or override an inspection.  
**Notifications:** Property manager + dispatch/turn lead; resident-facing message only after source status and communication policy checks.  
**Value:** Reduces missed move-in commitments, repeat coordination and avoidable escalations. This is a flagship cross-app differentiator.

### CI-A04 — NOI & Financial Variance Explainer
**Mission:** Explain material financial movement using certified finance and operating drivers.  
**Trigger:** Finance publishes a certified actual/budget/forecast variance or reconciliation exception.  
**Inputs:** Certified P&L/NOI bridge, account mapping, actual/budget/forecast versions, operating drivers, finance notes and source reconciliation status.  
**Claude task:** Draft a variance narrative, identify evidence gaps and distinguish timing, volume, rate, one-time and classification hypotheses.  
**Tools:** `GetCertifiedFinancialVariance`, `GetNoiBridge`, `GetAccountLineage`, `GetOperatingDrivers`, `CreateFinanceReviewDraft`.  
**Output:** Draft commentary with citations to metric versions and underlying evidence.  
**Autonomy:** L1/L2 only; finance reviewer approval required for official commentary.  
**Notifications:** CFO/FP&A/controller roles in Campus Insights.  
**Value:** Faster close and asset review, better link between operations and financial performance; competitive analogue to Yardi/RealPage financial intelligence without duplicating the GL.

### CI-A05 — Maintenance Repeat-Cause & SLA Investigator
**Mission:** Identify repeat maintenance patterns and explain service backlog risk.  
**Trigger:** SLA breach, repeat work-order cluster, priority backlog growth or work-order reopen.  
**Inputs:** Work-order status/history, normalized asset/location, resident-safe descriptions, technician/vendor history, parts and inspection outcomes.  
**Claude task:** Cluster narrative similarity, propose likely recurring cause categories and summarize prior resolution patterns. Must not diagnose hazardous systems or certify safety.  
**Tools:** `GetWorkOrderHistory`, `GetAssetHistory`, `GetMaintenanceSlaMetrics`, `SearchApprovedMaintenanceSop`, `CreateMaintenanceReviewTask`.  
**Output:** Repeat-issue investigation with related work-order refs, evidence, likely category and suggested human inspection.  
**Autonomy:** L2; safety decisions always human.  
**Notifications:** Maintenance lead/property manager; critical events use established emergency escalation process, not AI-only routing.  
**Value:** Less repeat work, faster root-cause investigation and stronger resident experience.

### CI-A06 — Vendor Spend & Contract Compliance Agent
**Mission:** Identify purchasing and invoice exceptions against approved vendor, contract and policy data.  
**Trigger:** Invoice/PO/commitment import, rate deviation, duplicate candidate, out-of-policy vendor or spend threshold.  
**Inputs:** Approved vendor registry, contracts/rates, PO, invoice fields, property/account coding, prior invoices and approval policy.  
**Claude task:** Extract and compare unstructured invoice/contract descriptions, explain mismatches and prepare review packet. Numeric matching and duplicate rules remain deterministic.  
**Tools:** `GetVendorContract`, `GetPurchaseOrder`, `GetInvoiceCandidate`, `GetApprovalPolicy`, `CreateInvoiceExceptionCase`.  
**Output:** Match assessment, discrepancy table, source snippets and recommended reviewer.  
**Autonomy:** L2; no invoice approval, payment or GL posting.  
**Notifications:** AP/procurement/authorized property approver; Slack only with minimized metadata.  
**Value:** Cost control, fewer manual comparisons, earlier detection of off-contract spend. Strongly aligned to RealPage spend-agent direction.

### CI-A07 — Regional Recovery Plan Coach
**Mission:** Convert persistent property exceptions into a measurable recovery plan.  
**Trigger:** Repeated high-severity findings, target miss or overdue action.  
**Inputs:** Finding history, regional/property KPIs, action outcomes, staffing/capacity if approved, prior playbooks.  
**Claude task:** Recommend a structured intervention plan with milestones, owners, dependencies and measures; compare with successful prior playbooks without asserting causality.  
**Tools:** `GetPropertyPerformance`, `GetFindingHistory`, `SearchApprovedPlaybooks`, `CreateRecoveryPlanDraft`, `AssignReview`.  
**Output:** Versioned recovery plan draft and weekly review agenda.  
**Autonomy:** L2.  
**Notifications:** Regional manager, COO staff as materiality warrants.  
**Value:** Makes interventions measurable and repeatable rather than informal.

### CI-A08 — Executive Operating Brief Agent
**Mission:** Produce a concise daily/weekly portfolio brief with only material, actionable developments.  
**Trigger:** Scheduled reporting window or executive request.  
**Inputs:** Certified portfolio KPIs, Mycroft findings, action aging, major incidents and data-quality/freshness states.  
**Claude task:** Summarize material changes, trade-offs, unresolved decisions and upcoming risks; link every claim to evidence.  
**Tools:** `GetExecutiveKpiSnapshot`, `GetTopFindings`, `GetOverdueActions`, `GetDataFreshness`, `CreateBriefDraft`.  
**Output:** Role-specific brief with facts, hypotheses and decisions needed separated.  
**Autonomy:** L1 draft; human approves distribution.  
**Notifications:** Executive inbox, scheduled digest; Slack channel summary only where approved.  
**Value:** Less reporting assembly and faster executive focus.

### CI-A09 — Data Freshness & Monitor Coverage Agent
**Mission:** Ensure business agents do not present stale or incomplete source data as truth.  
**Trigger:** Sync failure, quota pressure, schema drift, missing partitions, freshness SLO breach or monitor coverage gap.  
**Inputs:** Connector health, extraction watermarks, API quota headers, source schema versions, failed jobs and downstream dependencies.  
**Claude task:** Explain the likely operational impact and draft incident notes; it does not decide technical remediation without an approved runbook.  
**Tools:** `GetConnectorHealth`, `GetDatasetLineage`, `GetMonitorCoverage`, `OpenIntegrationIncident`, `SearchRunbook`.  
**Output:** Data-quality incident with impacted agents/KPIs and recommended recovery path.  
**Autonomy:** L2; safe retries can be deterministic.  
**Notifications:** Integration owner, platform admin, impacted business owners.  
**Value:** Prevents false alerts and protects trust in all six apps.

### CI-A10 — Forecast Scenario Analyst
**Mission:** Help analysts explore approved leasing, occupancy, cost and NOI scenarios.  
**Trigger:** Analyst request or material forecast change.  
**Inputs:** Certified historical measures, versioned assumptions, approved scenario engine and constraints.  
**Claude task:** Translate a question into scenario parameters from an allow-list, explain sensitivity and summarize trade-offs. All arithmetic is performed by deterministic scenario services.  
**Tools:** `GetForecastModel`, `RunScenario`, `CompareScenarioVersions`, `SaveScenarioDraft`.  
**Output:** Reproducible scenario with input assumptions and model version.  
**Autonomy:** L1/L2; never change approved budget or forecast without finance approval.  
**Notifications:** Analyst workspace; share only after approval.  
**Value:** Faster scenario exploration and better decision preparation.

### CI-A11 — Knowledge & SOP Navigator
**Mission:** Answer employee procedural questions from approved policy/SOP content and guide the user to the right workflow.  
**Trigger:** Winston request, help search or an agent escalation.  
**Inputs:** User role/scope, approved SOP index, effective dates, property-specific variants and policy owners.  
**Claude task:** Retrieve and synthesize cited steps, flag conflicts/outdated material and explain what the user is allowed to do.  
**Tools:** `SearchApprovedSop`, `GetPolicyVersion`, `GetUserWorkflowEntitlements`, `OpenSupportCase`.  
**Output:** Cited answer and next-step deep link.  
**Autonomy:** L1.  
**Notifications:** In-app only unless case handoff requested.  
**Value:** Faster onboarding, consistent process and fewer repetitive internal questions.

### CI-A12 — AI Governance & Agent Operations Monitor
**Mission:** Monitor agent reliability, policy compliance, cost, quality and business impact.  
**Trigger:** Agent run, tool denial, model spend threshold, evaluation regression, unusual escalation or policy exception.  
**Inputs:** Agent registry, run traces, tool calls, model usage, evaluation outcomes, human feedback and workflow outcomes.  
**Claude task:** Summarize trends and propose governance review; it cannot approve itself or modify policy.  
**Tools:** `GetAgentRunMetrics`, `GetModelSpend`, `GetPolicyViolations`, `CreateGovernanceReview`.  
**Output:** Agent health scorecard, anomalous patterns and review tasks.  
**Autonomy:** L1/L2.  
**Notifications:** AI product owner, CIO/platform owner, risk/legal as applicable.  
**Value:** Makes AI operations measurable, auditable and cost-controlled; differentiates Campus One from ad hoc AI adoption.

## 5.2 Campus Leasing agents

### LE-A01 — 24/7 Student-Housing Prospect Concierge
**Mission:** Answer approved questions and progress a prospect toward a tour or leasing-team conversation.  
**Trigger:** Website/app chat, SMS or voice handoff, new inquiry or abandoned conversation follow-up.  
**Inputs:** Public property facts, published availability/pricing with timestamp, amenity/policy content, academic-term context, prospect-provided preferences and consent/channel settings.  
**Claude task:** Understand intent, ask clarifying questions, explain student-housing concepts (bed vs unit, term, roommate group, guarantor process), recommend only from approved inventory and hand off when uncertain.  
**Tools:** `SearchPublicProperties`, `GetPublishedAvailability`, `GetPublishedPricing`, `GetTourSlots`, `CreateLead`, `BookTour`, `HandoffToLeasing`.  
**Output:** Conversation response, lead/task record, next step and source timestamp.  
**Autonomy:** L3 for public factual answers and tour scheduling under rules; no eligibility/approval, rent negotiation or promises outside published policy.  
**Notifications:** Prospect channel; staff notification for hot lead, unresolved question or escalation.  
**Value:** 24/7 response, fewer missed inquiries and better conversion. Competitive parity is necessary; differentiation comes from term/bed/group awareness and continuity into Campus Living.

### LE-A02 — Inventory & Property Match Advisor
**Mission:** Match prospect needs to available bed/room/property options without discriminatory inference.  
**Trigger:** Prospect asks for options or agent A01 identifies a match request.  
**Inputs:** Explicit prospect criteria, public features, approved inventory, budget range volunteered by prospect, move-in term and accessibility features as lawfully published.  
**Claude task:** Clarify preferences and explain trade-offs among available options. Matching score is computed by transparent deterministic rules; no protected-class inference or proxy targeting.  
**Tools:** `GetEligiblePublicInventory`, `CompareFloorplans`, `GetTermOptions`, `GetPublishedAmenityFacts`.  
**Output:** Ranked options with reasons and availability timestamp.  
**Autonomy:** L2 recommendation.  
**Notifications:** Prospect app/chat; leasing consultant if a human follow-up is requested.  
**Value:** Faster discovery and more relevant tours; student-specific comparison beyond generic apartment chat.

### LE-A03 — Tour Planning & Follow-Up Agent
**Mission:** Coordinate tour scheduling, reminders, route information and post-tour next steps.  
**Trigger:** Tour interest, booking, schedule change, tour completion.  
**Inputs:** Tour slots, property access/tour mode, prospect consent, group attendees, property public info and CRM status.  
**Claude task:** Draft personalized logistical messages and answer tour questions; deterministic service owns calendar booking and reminders.  
**Tools:** `GetTourSlots`, `BookTour`, `RescheduleTour`, `SendApprovedTourReminder`, `CreateTourFollowUpTask`.  
**Output:** Confirmed appointment, itinerary and post-tour checklist.  
**Autonomy:** L3 for calendar actions under explicit confirmation/booking rules.  
**Notifications:** Prospect plus assigned leasing staff.  
**Value:** Higher tour attendance and reduced staff scheduling work.

### LE-A04 — Application Completion Guide
**Mission:** Help applicants understand required steps and resolve process friction.  
**Trigger:** Applicant opens application help, required item becomes overdue or user requests status.  
**Inputs:** Applicant's own source-confirmed application status, required-document checklist, approved explanations and secure upload status.  
**Claude task:** Explain missing steps and document requirements in plain language; never assess credit, screening, eligibility or likelihood of approval.  
**Tools:** `GetApplicantTaskStatus`, `GetRequiredDocumentList`, `GetSecureUploadLink`, `CreateApplicantSupportCase`.  
**Output:** Applicant-specific checklist and support handoff.  
**Autonomy:** L2/L3 for reminders and help.  
**Notifications:** Applicant and authorized leasing support.  
**Value:** Fewer incomplete applications and support contacts; strict Fair Housing and privacy boundaries.

### LE-A05 — Leasing Team Lead Prioritization Agent
**Mission:** Help consultants prioritize lead follow-up based on operational service commitments.  
**Trigger:** New lead, SLA clock, stale stage or manager request.  
**Inputs:** Lead source, timestamp, stage, assigned owner, contact history and approved business rules.  
**Claude task:** Summarize context and draft a relevant follow-up; priority is computed from transparent SLA/age rules, not subjective demographic inference.  
**Tools:** `GetAssignedLeadQueue`, `GetLeadTimeline`, `DraftFollowUp`, `CreateCallTask`.  
**Output:** Ranked work queue and message draft.  
**Autonomy:** L2; sending marketing communications requires consent and channel policy.  
**Notifications:** Assigned consultant, manager for SLA breaches.  
**Value:** Less lead leakage and improved staff productivity.

### LE-A06 — Roommate & Group Coordination Assistant
**Mission:** Explain roommate/group formation and coordinate explicit invitations and preferences.  
**Trigger:** Prospect starts group formation or requests help.  
**Inputs:** User-submitted preferences, explicit invitations/acceptances, published compatibility constraints and group status.  
**Claude task:** Explain process and summarize user-stated preferences; no psychological, protected-class or sensitive compatibility inference.  
**Tools:** `CreateRoommateGroup`, `InviteGroupMember`, `GetGroupStatus`, `SubmitGroupPreference`.  
**Output:** Group progress and outstanding steps.  
**Autonomy:** L2/L3 for invitations after user confirmation.  
**Notifications:** Group members only for information they are entitled to see.  
**Value:** Reduces coordination friction in student housing; preserves student choice and human confirmation.

### LE-A07 — Leasing Content & Knowledge Steward
**Mission:** Keep public answers grounded in current approved property content.  
**Trigger:** Content publication, question with no confident answer, repeated unanswered question.  
**Inputs:** Approved content, effective dates, property-specific exceptions, source links and owner.  
**Claude task:** Identify content gaps, draft FAQ updates and flag contradictions.  
**Tools:** `SearchPublicContent`, `CreateContentCorrectionDraft`, `RouteContentApproval`.  
**Output:** Suggested content correction with evidence and owner.  
**Autonomy:** L1 draft only.  
**Notifications:** Marketing/content owner and property reviewer.  
**Value:** Consistent, accurate information and fewer avoidable inquiries.

## 5.3 Campus Living agents

### CL-A01 — Hudson Resident Concierge
**Mission:** Resolve routine resident questions and guide residents to the correct task or human support.  
**Trigger:** Resident conversation or in-app help request.  
**Inputs:** Resident identity, active property/lease relationship, approved property guide, resident's own service/amenity status and communication preferences.  
**Claude task:** Answer with cited property-specific content, clarify intent and offer the right next step.  
**Tools:** `SearchResidentKnowledge`, `GetMyResidentTasks`, `GetAmenityHours`, `CreateResidentRequest`, `HandoffToStaff`.  
**Output:** Answer, task or escalation.  
**Autonomy:** L2/L3 for low-risk information and task creation.  
**Notifications:** Resident's Campus Living session; staff handoff as required.  
**Value:** 24/7 service access and consistent experience; must not reveal other residents' information.

### CL-A02 — Maintenance Intake & Triage Assistant
**Mission:** Convert resident descriptions into complete, correctly categorized service requests.  
**Trigger:** Resident starts maintenance request, sends text/photo or reports recurring issue.  
**Inputs:** Resident's property/unit scope, user narrative, permitted photo, approved triage categories, service hours and emergency instructions.  
**Claude task:** Ask structured follow-up questions, classify non-emergency issue, summarize symptoms and identify potential urgent indicators for immediate human routing. It must not diagnose hazards or decide an emergency is safe.  
**Tools:** `GetMaintenanceIntakeSchema`, `CreateWorkOrderDraft`, `SubmitWorkOrder`, `GetEmergencyContactPath`, `HandoffToOnCall`.  
**Output:** Structured intake, resident confirmation and escalation state.  
**Autonomy:** L3 for standard request submission where policy permits; urgent/safety cases route to human/emergency instructions immediately.  
**Notifications:** Resident confirmation, maintenance queue, on-call human path for high-risk indicators.  
**Value:** Better work-order quality, reduced back-and-forth and faster service response.

### CL-A03 — Resident Service Recovery Agent
**Mission:** Detect a service request that is stalled, reopened or repeatedly unresolved and coordinate a recovery response.  
**Trigger:** SLA breach, repeat contact, negative feedback or reopened request.  
**Inputs:** Resident's request history, source status, prior communications, property service policy and escalation matrix.  
**Claude task:** Summarize history, identify what the resident has already been told, draft empathetic update and suggest a human owner.  
**Tools:** `GetMyRequestTimeline`, `GetServiceSla`, `CreateServiceRecoveryCase`, `DraftResidentUpdate`, `AssignStaffReview`.  
**Output:** Case and communication draft.  
**Autonomy:** L2; compensation/credits and policy exceptions require authorized approval.  
**Notifications:** Resident and responsible service manager.  
**Value:** Reduces repeat contacts and protects resident satisfaction.

### CL-A04 — Move-In / Move-Out Concierge
**Mission:** Coordinate resident-facing tasks and reminders around arrival/departure.  
**Trigger:** Lease/move-in/out date, task status change or resident query.  
**Inputs:** Resident's own checklist, approved dates, package/access instructions, required steps and property notices.  
**Claude task:** Personalize checklist and explain sequencing; never promise unit readiness absent authoritative status.  
**Tools:** `GetMyMoveChecklist`, `GetMyReadinessStatus`, `GetApprovedArrivalInstructions`, `CreateResidentTask`, `RequestStaffHelp`.  
**Output:** Checklist, reminders and blocker escalation.  
**Autonomy:** L3 for reminders and low-risk task creation; readiness confirmation remains source/inspection-controlled.  
**Notifications:** Resident app, push/email per consent; staff for blockers.  
**Value:** Better move experience and fewer repetitive calls.

### CL-A05 — Package & Building Service Assistant
**Mission:** Help residents understand package status, amenity access instructions and building service notices.  
**Trigger:** Package event, amenity query, service outage or resident request.  
**Inputs:** Resident's package metadata, building notices, published amenity policies and service status.  
**Claude task:** Explain current state and next steps; no access credential creation.  
**Tools:** `GetMyPackageStatus`, `GetBuildingNotice`, `GetAmenityReservation`, `CreatePackageSupportCase`.  
**Output:** Status explanation or support case.  
**Autonomy:** L2/L3.  
**Notifications:** Resident's private app inbox/push.  
**Value:** Reduced front-desk contacts and improved service transparency.

### CL-A06 — Resident Sentiment & Experience Insights Agent
**Mission:** Summarize aggregate resident feedback and identify emerging service themes.  
**Trigger:** Feedback batch, survey response or repeated issue trend.  
**Inputs:** De-identified or minimum-necessary feedback, issue categories, response rates and approved cohort thresholds.  
**Claude task:** Cluster themes and produce cautious summaries; suppress small cohorts and avoid individual profiling.  
**Tools:** `GetApprovedFeedbackCohort`, `GetServiceTrendMetrics`, `CreateExperienceInsight`.  
**Output:** Aggregate theme report and proposed service improvement.  
**Autonomy:** L1/L2.  
**Notifications:** Property/regional operations and Campus Insights.  
**Value:** Earlier detection of recurring experience problems and measurable service improvement.

## 5.4 Campus Family agents

### CF-A01 — Family Task Concierge
**Mission:** Help an authorized parent/guarantor understand only the tasks delegated to them.  
**Trigger:** Family portal question, assigned task or upcoming due date.  
**Inputs:** Verified family relationship, active scoped delegation, delegated tasks, approved explanations and expiry.  
**Claude task:** Explain task steps and status; explicitly say when information is not shared with the family member.  
**Tools:** `GetMyDelegatedTasks`, `GetDelegationScope`, `GetGuarantyInstructions`, `CreateFamilySupportCase`.  
**Output:** Scoped answer and task checklist.  
**Autonomy:** L2/L3 for reminders and help; no scope expansion.  
**Notifications:** Family member only for delegated task.  
**Value:** Reduces confusion and support burden while respecting resident agency.

### CF-A02 — Guaranty & Document Guidance Agent
**Mission:** Explain guaranty workflow, required documents and completion state.  
**Trigger:** Guaranty invite, missing document or family request.  
**Inputs:** Guarantor's own task state, required-document schema, secure upload process and policy-approved FAQ.  
**Claude task:** Explain what is required and how to submit securely; do not interpret legal enforceability or decide guarantor eligibility.  
**Tools:** `GetMyGuarantyStatus`, `GetRequiredGuarantyDocs`, `GetSecureUploadLink`, `OpenGuarantySupportCase`.  
**Output:** Checklist and support handoff.  
**Autonomy:** L2/L3 for reminders and navigation.  
**Notifications:** Guarantor and authorized leasing support.  
**Value:** Faster completion and fewer incomplete guaranty packets.

### CF-A03 — Payment Responsibility Guide
**Mission:** Explain authorized payment tasks and route payment issues to the proper source system.  
**Trigger:** Authorized payer query, payment due reminder or payment status event.  
**Inputs:** Verified payer relationship, delegated financial scope, source-confirmed status and payment provider guidance.  
**Claude task:** Explain status and next steps; never collect card/bank credentials in chat, promise settlement or post/alter ledger entries.  
**Tools:** `GetMyAuthorizedPaymentStatus`, `GetPaymentProviderLink`, `CreatePaymentSupportCase`.  
**Output:** Safe explanation and secure payment link.  
**Autonomy:** L2/L3 for status and navigation.  
**Notifications:** Authorized payer only; no disclosure of resident financial details beyond grant.  
**Value:** Fewer payment support calls and less family confusion.

### CF-A04 — Move-In Family Coordination Agent
**Mission:** Coordinate family-shared logistics for arrival without exposing private resident data.  
**Trigger:** Move-in date, resident-approved shared checklist or arrival exception.  
**Inputs:** Explicitly shared arrival tasks, public property logistics, resident consent, emergency-contact permissions.  
**Claude task:** Summarize only shared logistics and coordinate checklists; no inference about resident whereabouts or private activity.  
**Tools:** `GetFamilySharedMoveTasks`, `GetPublicArrivalGuide`, `SendSharedChecklistReminder`, `RequestResidentPermission`.  
**Output:** Shared logistics checklist.  
**Autonomy:** L2/L3.  
**Notifications:** Family recipient and resident when appropriate.  
**Value:** Better move-in coordination while preserving resident control.

## 5.5 Campus Crew agents

### CC-A01 — Work Package Builder
**Mission:** Convert an authorized work order or turn requirement into a clear vendor/crew job package.  
**Trigger:** Dispatch request, turn batch creation or work-order assignment.  
**Inputs:** Authoritative work scope, property access constraints, skills, approved SOP, materials, deadlines and resident privacy rules.  
**Claude task:** Rewrite technical narrative into structured scope/checklist, identify ambiguity and ask dispatcher to resolve missing details.  
**Tools:** `GetAuthorizedWorkOrder`, `GetVendorSkills`, `SearchApprovedWorkSop`, `CreateJobPackageDraft`, `RequestScopeClarification`.  
**Output:** Job package with required skills, checklist, due time and evidence requirements.  
**Autonomy:** L2; dispatch approval before assignment.  
**Notifications:** Dispatcher and assigned vendor after approval.  
**Value:** Better first-time execution and fewer scope clarification delays.

### CC-A02 — Vendor & Crew Match Advisor
**Mission:** Recommend eligible vendors/crews based on capability, capacity, location and compliance.  
**Trigger:** Job ready for assignment.  
**Inputs:** Approved vendor roster, service category, credentials, property authorization, capacity, SLA and contract rates.  
**Claude task:** Explain trade-offs among eligible candidates; candidate eligibility and ranking constraints computed deterministically.  
**Tools:** `GetEligibleVendors`, `GetCredentialStatus`, `GetCapacity`, `GetContractRate`, `CreateAssignmentRecommendation`.  
**Output:** Candidate shortlist and explanation.  
**Autonomy:** L2; dispatcher approves assignment.  
**Notifications:** Dispatcher only until approved.  
**Value:** Faster dispatch and fewer ineligible assignments.

### CC-A03 — Field Voice & Photo Capture Assistant
**Mission:** Help technicians submit complete job updates hands-free or from mobile.  
**Trigger:** Technician starts a voice/photo update or asks for job details.  
**Inputs:** Assigned job scope, voice transcript, submitted media and worker identity.  
**Claude task:** Convert voice note to structured status, labor/materials narrative and questions; image descriptions are suggestions, not proof of completion.  
**Tools:** `GetMyAssignedJob`, `SaveJobProgressDraft`, `AttachEvidence`, `SubmitClarification`.  
**Output:** Structured draft for worker confirmation.  
**Autonomy:** L2; worker confirms before submission.  
**Notifications:** Dispatcher on submitted exception.  
**Value:** Less typing, better field data and more timely status updates.

### CC-A04 — Turn Sequence & Dependency Optimizer
**Mission:** Propose efficient sequencing of turn tasks and crews across units.  
**Trigger:** Turn batch changes, new job acceptance, delay or resource conflict.  
**Inputs:** Task dependencies, estimated durations, crew skills/capacity, access windows, materials and readiness deadlines.  
**Claude task:** Explain schedule conflicts and alternatives; actual scheduling optimization should use a deterministic constraint solver/heuristic service, not free-form LLM arithmetic.  
**Tools:** `GetTurnDependencyGraph`, `GetCrewCapacity`, `RunScheduleOptimizer`, `CreateSequenceDraft`.  
**Output:** Versioned sequence plan and critical-path risks.  
**Autonomy:** L2; supervisor approves.  
**Notifications:** Turn lead, dispatch and impacted vendors.  
**Value:** Reduced turn duration and fewer idle/blocked crews.

### CC-A05 — Completion Evidence & Quality Review Assistant
**Mission:** Check submitted job evidence for completeness and route quality decisions.  
**Trigger:** Job completion submission or inspection result.  
**Inputs:** Approved checklist, before/after images, timestamps, job scope and location evidence.  
**Claude task:** Compare evidence to checklist, flag missing/ambiguous items and identify possible discrepancy. Vision output is advisory and must not certify safety or accept work autonomously.  
**Tools:** `GetRequiredEvidenceChecklist`, `GetJobEvidence`, `CreateQualityReview`, `RequestAdditionalEvidence`.  
**Output:** Evidence completeness report and reviewer queue.  
**Autonomy:** L2; independent verifier accepts/rejects.  
**Notifications:** Quality inspector and crew lead.  
**Value:** Fewer incomplete closeouts and more reliable turn readiness.

### CC-A06 — Vendor Credential & Compliance Monitor
**Mission:** Prevent work assignment to vendors/workers whose required credentials are missing or expired.  
**Trigger:** Credential upload, expiry threshold, assignment request or policy change.  
**Inputs:** Credential metadata, verification result, service/property requirements and assignment scope.  
**Claude task:** Extract document metadata and explain mismatch; authoritative verification and eligibility status remain deterministic and human/vendor compliance-owned.  
**Tools:** `ExtractCredentialFields`, `GetCredentialRequirements`, `CreateRenewalTask`, `GetAssignmentEligibility`.  
**Output:** Compliance status and renewal case.  
**Autonomy:** L3 for reminders; assignment block determined by policy engine.  
**Notifications:** Vendor admin, dispatcher and compliance owner.  
**Value:** Reduces compliance exposure and dispatch rework.

### CC-A07 — Job Exception & Resident Impact Coordinator
**Mission:** Coordinate no-access, unsafe-condition, delay and scope-change events.  
**Trigger:** Field exception, missed ETA, access failure or worker-reported hazard.  
**Inputs:** Job assignment, approved property contact path, exception code, work scope and resident privacy rules.  
**Claude task:** Summarize exception, select from approved escalation pathways and draft status update. It must not resolve hazards or grant access.  
**Tools:** `CreateJobException`, `GetApprovedEscalationPath`, `RequestDispatcherDecision`, `DraftResidentImpactNotice`.  
**Output:** Exception case and escalation.  
**Autonomy:** L2; human controls safety/access decisions.  
**Notifications:** Dispatcher, property manager, safety owner as required.  
**Value:** Faster resolution and safer field execution.

### CC-A08 — Invoice-to-Work Reconciliation Assistant
**Mission:** Compare vendor invoice lines with approved work, contract rates and completion evidence.  
**Trigger:** Invoice received or job closeout.  
**Inputs:** Invoice document, PO/contract, accepted job scope, approved time/materials and completion status.  
**Claude task:** Extract descriptions and explain likely mismatches; amounts and policy comparisons are deterministic.  
**Tools:** `ExtractInvoice`, `GetApprovedJobCost`, `GetContractRate`, `CreateApException`.  
**Output:** Reconciliation packet with line-level provenance.  
**Autonomy:** L2; no approval/payment.  
**Notifications:** AP and authorized property approver.  
**Value:** Reduced invoice review effort and spend leakage.

## 5.6 Campus Connect agents

### CN-A01 — Agreement & Obligation Extraction Agent
**Mission:** Convert approved agreement documents and amendments into a reviewable obligation register.  
**Trigger:** Agreement upload, amendment, renewal or scheduled review.  
**Inputs:** Agreement files, version metadata, party/term metadata and existing obligation register.  
**Claude task:** Extract clause candidates, dates, deliverables, responsible parties, notice windows and evidence requirements with page/section references.  
**Tools:** `GetAgreementVersion`, `ExtractDocumentText`, `CreateObligationDraft`, `RouteLegalReview`.  
**Output:** Draft obligation records with source offsets and confidence.  
**Autonomy:** L1 only; legal/contract owner validates interpretation and dates before activation.  
**Notifications:** Partnership manager and legal reviewer.  
**Value:** Fewer missed obligations and faster agreement administration.

### CN-A02 — P3 Milestone & Deliverable Monitor
**Mission:** Monitor agreement milestones and coordinate owners before deadlines.  
**Trigger:** Due-date windows, status changes, evidence missing or milestone blocked.  
**Inputs:** Approved obligation records, milestone dates, owner assignments, project status and dependencies.  
**Claude task:** Explain risk and summarize blocker evidence; deterministic timers and completion states drive escalation.  
**Tools:** `GetAgreementMilestones`, `GetMilestoneEvidence`, `CreatePartnerAction`, `RequestOwnerUpdate`.  
**Output:** Milestone risk case and action plan.  
**Autonomy:** L2; external notices require approval.  
**Notifications:** Campus partnership owner; partner channel only if authorized.  
**Value:** Better contract delivery and partner trust.

### CN-A03 — Partner Reporting & Disclosure Agent
**Mission:** Assemble a draft partner report from certified, agreement-authorized data.  
**Trigger:** Reporting calendar or partner request.  
**Inputs:** Agreement-specific reporting schema, certified metrics, reconciliation status, data disclosure policy and recipient scope.  
**Claude task:** Draft narrative and identify missing evidence; report data is selected by a deterministic entitlement-aware service.  
**Tools:** `GetPartnerReportDataset`, `GetMetricLineage`, `RunDisclosureCheck`, `CreateReportDraft`, `RequestApprovals`.  
**Output:** Draft report with evidence manifest and disclosure checklist.  
**Autonomy:** L1; publication always human-approved.  
**Notifications:** Reporting coordinator and designated approvers.  
**Value:** Faster reporting with stronger provenance and disclosure controls.

### CN-A04 — University Operations Liaison Assistant
**Mission:** Coordinate approved move-in, outage, calendar and service information between Campus and university contacts.  
**Trigger:** Shared calendar update, operational notice or partner request.  
**Inputs:** Agreement-scoped property facts, approved university calendar, public resource directory and authorized contacts.  
**Claude task:** Draft coordinated messages, summarize impact and identify contact/approval path.  
**Tools:** `GetPartnerCalendar`, `GetApprovedOperationalSnapshot`, `DraftPartnerNotice`, `CreateCoordinationTask`.  
**Output:** Draft notice and action record.  
**Autonomy:** L2; external send approval.  
**Notifications:** Campus liaison; partner recipients only after approval.  
**Value:** Fewer coordination delays and more consistent partnership service.

### CN-A05 — Capital Project & Handover Intelligence Agent
**Mission:** Summarize project milestones, changes, defects and handover readiness.  
**Trigger:** Project milestone, change order, issue or handover date.  
**Inputs:** Approved project schedule, budget/commitment data, change register, site evidence, commissioning checklist and agreement obligations.  
**Claude task:** Summarize schedule/cost risks and missing handover evidence; project calculations and status remain source-owned.  
**Tools:** `GetProjectSnapshot`, `GetApprovedChangeRegister`, `GetHandoverChecklist`, `CreateProjectRiskReview`.  
**Output:** Project brief and handover gap list.  
**Autonomy:** L2.  
**Notifications:** Project owner, partnership manager and authorized university liaison.  
**Value:** Earlier risk detection and smoother asset handover.

### CN-A06 — Partner Issue & Action Coordinator
**Mission:** Turn meeting notes and partner requests into accountable actions.  
**Trigger:** Meeting transcript/notes, portal issue or partner escalation.  
**Inputs:** Authorized notes, attendee/role mapping, agreement context, existing action register.  
**Claude task:** Extract proposed decisions, action items, owner candidates and due dates; uncertain items flagged for confirmation.  
**Tools:** `GetPartnerActionRegister`, `CreateActionDraft`, `RequestDecisionConfirmation`, `AssignPartnerTask`.  
**Output:** Meeting summary and draft actions.  
**Autonomy:** L1/L2; assignments require owner confirmation.  
**Notifications:** Partnership team and authorized attendees.  
**Value:** Better follow-through and less manual meeting administration.

### CN-A07 — Partner Risk & Renewal Brief Agent
**Mission:** Prepare a periodic partnership health and renewal brief.  
**Trigger:** Quarterly review, renewal window or material partner risk finding.  
**Inputs:** Agreement obligations, deliverables, issue history, certified scorecard, project milestones and approved partner feedback.  
**Claude task:** Summarize performance, open risks and decisions; separate evidence from relationship interpretation.  
**Tools:** `GetPartnershipScorecard`, `GetOpenObligations`, `GetPartnerIssues`, `CreateRenewalBriefDraft`.  
**Output:** Executive brief and review agenda.  
**Autonomy:** L1.  
**Notifications:** Campus partnership executive and legal/finance reviewers as needed.  
**Value:** Stronger partnership governance and renewal readiness.

---

# 6. Cross-App Orchestration Agents

These agents coordinate multiple specialists. They should be implemented as durable workflows with agent steps, not as autonomous agents chatting to each other without a state machine.

## 6.1 Prospect-to-resident continuity orchestrator
**Trigger:** Executed lease or approved transition event.  
**Sequence:** Campus Leasing agent packages confirmed move-in tasks → Campus Living creates resident onboarding checklist → Campus Family invitations are offered only where resident/guarantor relationship and consent permit → Campus Insights tracks onboarding completion and exceptions.  
**Claude contribution:** Explain next steps and draft audience-specific communications.  
**C# control:** Validate identity/relationship, create workflow records, enforce consent, issue one-time invitations and maintain task state.  
**Success:** Application-to-move-in handoff completion, fewer repeated data requests, onboarding task completion and reduced inbound support.

## 6.2 Move-in readiness command workflow
**Trigger:** Academic-term readiness window or Mycroft risk finding.  
**Sequence:** Mycroft identifies at-risk bed/unit → CI-A03 creates readiness case → Campus Crew package/dispatch agents coordinate work → evidence agent checks completion package → independent inspector verifies → Campus Living sends resident update → InsightCharts records readiness and delay metrics.  
**Critical rule:** An LLM cannot mark the unit safe/ready. Source workflow and authorized inspection must do that.  
**Success:** Turn cycle time, ready-by-deadline rate, rework, no-access events, move-in escalations and resident contacts.

## 6.3 Resident issue-to-verified-resolution workflow
**Trigger:** Resident request or service complaint.  
**Sequence:** Hudson intake → work-order creation in authoritative system → CI maintenance investigator monitors SLA/repeat pattern → Campus Crew coordinates assigned vendor/technician → evidence review → authorized completion confirmation → Hudson explains resolution and gathers feedback.  
**Success:** First-response time, time-to-resolution, reopen rate, resident effort and repeat-work rate.

## 6.4 Vendor spend-to-asset decision workflow
**Trigger:** Invoice/commitment or recurring repair trend.  
**Sequence:** Crew invoice reconciliation → CI-A06 checks contract/policy mismatch → CI-A05 detects repeated maintenance pattern → InsightCharts shows property cost trend → Winston prepares asset review brief.  
**Success:** Avoidable spend, off-contract spend, repeat work, review time and verified savings.

## 6.5 University/P3 obligation cycle
**Trigger:** Agreement milestone/reporting deadline.  
**Sequence:** CN-A01 extracts new obligation → legal/contract owner validates → CN-A02 monitors due date → CN-A03 assembles report from approved data → Campus Connect approvals → controlled partner delivery → outcome/acknowledgement recorded.  
**Success:** On-time deliverables, report correction rate, obligation completion and partner issue aging.

## 6.6 Cross-app orchestration contract
Every handoff should include:
- `workflowInstanceId` (GUID), `stepId`, `correlationId`, `causationId`;
- source app and destination app;
- actor/agent identity and execution mode;
- resource GUID references and scoped relationship context;
- requested operation and typed payload;
- policy decision and approval reference;
- expiry, idempotency key and retry count;
- evidence references and audit correlation.

A destination app receives only the data it needs. Never pass an entire conversation transcript or broad resident record from one agent to another as a shortcut.

---

# 7. Agent Runtime and Claude Tool-Use Design in C#

## 7.1 Agent registry

Store each agent's operational definition in a versioned registry (database-backed configuration or code-defined manifest initially):

- agent ID/name/version and app audience;
- business owner and technical owner;
- description and allowed trigger types;
- input/output JSON schema version;
- system prompt version and retrieval collections;
- permitted Claude model tiers;
- tool IDs and JSON schemas;
- autonomy tier and approval policy;
- max tool calls, max turns, timeout, token/spend budget;
- concurrency/rate limits;
- escalation path and fallback response;
- evaluation suite and release status.

Do not let runtime administrators paste arbitrary tools into production without review. A prompt may describe available tools, but the server-side tool registry is the authority.

## 7.2 Tool contract design

A tool should be one business operation, not a generic data access escape hatch. Good: `GetResidentMoveInChecklist`, `CreateMaintenanceRequestDraft`, `CreateInternalTaskDraft`, `GetCertifiedNoiVariance`. Bad: `RunSql`, `CallAnyUrl`, `GetAllResidentData`, `SendSlackMessageToAnyChannel`, `ExecuteCommand`.

Each tool implementation should:
1. accept a strongly typed request DTO;
2. resolve the authenticated principal and agent execution context;
3. authorize app, role, relationship, resource scope and purpose;
4. validate current source state and data freshness;
5. enforce idempotency and business invariants;
6. write audit evidence;
7. return the minimum useful structured result;
8. never return secrets, raw credentials or unnecessary personal data.

## 7.3 Example C# contracts

```csharp
public sealed record AgentExecutionContext(
    Guid RunId,
    string AgentId,
    string AgentVersion,
    string AppAudience,
    Guid? UserId,
    string ExecutionMode, // UserInitiated | EventTriggered | Scheduled
    string Purpose,
    IReadOnlySet<string> Scopes,
    string CorrelationId,
    string PolicyVersion);

public sealed record AgentTask<TInput>(
    Guid TaskId,
    string TaskType,
    int SchemaVersion,
    TInput Input,
    DateTimeOffset CreatedAt,
    string IdempotencyKey);

public sealed record AgentFindingAssessment(
    Guid FindingId,
    string Summary,
    string ImpactCategory,
    string[] ObservedFacts,
    string[] Hypotheses,
    string[] MissingEvidence,
    string[] RecommendedNextSteps,
    string ConfidenceBand,
    string[] EvidenceReferenceIds);

public interface IAgentHandler<TInput, TOutput>
{
    string AgentId { get; }
    Task<TOutput> ExecuteAsync(
        AgentTask<TInput> task,
        AgentExecutionContext context,
        CancellationToken cancellationToken);
}

public interface IAgentTool<TRequest, TResponse>
{
    string ToolName { get; }
    string Description { get; }
    Task<TResponse> ExecuteAsync(
        TRequest request,
        AgentExecutionContext context,
        CancellationToken cancellationToken);
}
```

## 7.4 Claude tool loop

The official Claude Messages API tool-use pattern is a controlled round trip: send messages and a tool schema; Claude may return a `tool_use` block; C# validates and executes the named tool; C# sends a `tool_result`; Claude then continues or completes. The runtime must enforce a maximum number of tool turns and a strict allow-list. If Claude requests an unknown tool, invalid arguments, a denied operation or a disallowed action, reject it and log the denial. Never execute a tool solely because the model emitted it.

Illustrative pseudocode (adapt to the exact installed SDK version and generated model types):

```csharp
public async Task<AgentResult> RunAsync(
    AgentDefinition definition,
    AgentTaskEnvelope task,
    AgentExecutionContext context,
    CancellationToken ct)
{
    var policy = await _policy.AuthorizeAgentRunAsync(definition, context, task, ct);
    if (!policy.Allowed) return AgentResult.Denied(policy.Reason);

    var prompt = await _promptBuilder.BuildAsync(definition, task, context, ct);
    var toolSchemas = _toolRegistry.GetSchemas(definition.AllowedToolIds);
    var conversation = prompt.Messages;

    for (var turn = 0; turn < definition.MaxToolTurns; turn++)
    {
        var response = await _claude.CreateMessageAsync(
            model: _modelRouter.Select(definition, task),
            system: prompt.SystemPrompt,
            messages: conversation,
            tools: toolSchemas,
            maxTokens: definition.MaxOutputTokens,
            cancellationToken: ct);

        var toolCalls = response.ToolCalls;
        if (toolCalls.Count == 0)
            return await _outputValidator.ValidateAndPersistAsync(
                definition, response, context, ct);

        foreach (var call in toolCalls)
        {
            var registered = _toolRegistry.Find(call.Name);
            if (registered is null || !definition.AllowedToolIds.Contains(registered.Id))
                return await _audit.RejectToolCallAsync(context, call, "Tool not allow-listed", ct);

            var args = registered.ValidateArguments(call.Arguments);
            var decision = await _policy.AuthorizeToolAsync(registered, args, context, ct);
            if (!decision.Allowed)
            {
                conversation.Add(_claudeMessages.ToolDenied(call.Id, decision.Reason));
                continue;
            }

            var result = await registered.ExecuteAsync(args, context, ct);
            conversation.Add(_claudeMessages.ToolResult(call.Id, result));
        }
    }

    return AgentResult.NeedsHumanReview("Maximum tool turns reached");
}
```

Production implementation details:
- Use the SDK's actual typed message/content block models; the pseudocode is intentionally SDK-version-neutral.
- Persist run state before/after each tool call so a worker restart does not lose the workflow.
- Set request timeout, cancellation and per-run token/spend limits.
- Validate structured output against JSON Schema and domain invariants.
- Tool results should be compact; retrieve large documents through scoped retrieval and return cited snippets.
- Use a separate Claude client credential per environment/workspace as appropriate; keep keys in a secret manager.
- Record model ID, API version, prompt version, tool schema version, input/output token usage and latency.

## 7.5 Structured outputs

Require machine-readable outputs for all background agents. Example schema shape:

```json
{
  "findingId": "guid",
  "summary": "string",
  "facts": [{"text": "string", "evidenceRef": "guid"}],
  "hypotheses": [{"text": "string", "confidence": "low|medium|high"}],
  "missingEvidence": ["string"],
  "recommendedActions": [{
    "actionType": "CreateTask|RequestReview|DraftMessage|Escalate",
    "targetRole": "string",
    "reason": "string",
    "requiresApproval": true
  }],
  "userSafeSummary": "string",
  "confidenceBand": "low|medium|high"
}
```

C# must validate every evidence reference exists, every action type is permitted for this agent, every target role is resolvable, and all proposed actions pass policy. A valid JSON document is not necessarily a valid business decision.

## 7.6 Retrieval and knowledge grounding

Use retrieval for approved unstructured sources such as SOPs, property guides, contracts, vendor policies, FAQs and user-uploaded evidence. Store metadata with every chunk: source GUID, version, effective dates, owner, app audience, property/entity scope, confidentiality, retention, ACL and page/section offsets. Filter before vector/keyword retrieval, not after. Do not rely on the model to ignore unauthorized text once it has been retrieved.

Recommended retrieval split:
- public property content for Campus Leasing;
- resident-specific knowledge and the resident's own records for Campus Living;
- delegated task guidance for Campus Family;
- assigned job SOPs and worker-specific job packages for Campus Crew;
- agreement-scoped documents and approved partner data for Campus Connect;
- internal SOP/metrics/findings for Campus Insights.

Do not create one universal vector index containing all Campus data and hope prompts maintain boundaries. Prefer physically or logically separated collections with server-side ACL filters and tests. For highly sensitive data, retrieve from authoritative services at request time rather than embedding it into long-lived indexes.

## 7.7 Memory strategy

Memory should be explicit and purpose-limited:
- **Conversation memory:** recent thread context; scoped to user, app, conversation and retention policy.
- **Workflow memory:** durable task state in SQL, not the LLM transcript.
- **User preferences:** opt-in communication preferences and saved user-provided preferences, not inferred sensitive traits.
- **Organizational playbook memory:** approved SOPs and validated lessons, versioned by owner.
- **Decision/outcome memory:** prior findings and outcomes used as evidence; never treated as proof that a past intervention caused an outcome.

No cross-audience memory sharing. Do not infer protected traits, health, financial vulnerability or student behavior. User deletion, retention and legal-hold requirements must be applied by data services, not left to a prompt.

---

# 8. Durable Workflow, Async Streams and Notifications

## 8.1 Messaging architecture

Use a durable message broker for business events and workflow commands. Choose a transport after infrastructure discovery; the architecture should not depend on one vendor. Separate these message classes:

- **Domain events:** facts that occurred (`WorkOrderOverdue`, `LeaseExecuted`).
- **Mycroft events:** findings created/updated/resolved.
- **Agent commands:** a bounded task for a named agent (`InvestigateFinding`, `DraftResidentReply`).
- **Workflow commands:** actions in a durable process (`AssignTask`, `RequestApproval`, `CloseCase`).
- **Notification commands:** deliver a prepared message to resolved recipients/channels.
- **Delivery events:** sent, delivered, failed, acknowledged, read, actioned.

Use transactional outbox/inbox, idempotent consumers, retries with backoff, dead-letter queues, replay tooling and schema versioning. A message broker is not a substitute for durable workflow state; store current state and transitions in SQL.

## 8.2 SignalR: live updates for signed-in users

SignalR should deliver real-time UI updates to connected users:
- new finding assigned to me;
- task status changed;
- approval requested;
- agent finished preparing an answer;
- resident request status changed;
- vendor job assigned/updated;
- partner deliverable needs review.

Recommended groups are server-derived, for example `user:{guid}`, `role:{roleId}:{scopeGuid}`, `case:{guid}`. Never allow a client to join an arbitrary group by passing a string. On connection, authenticate and resolve groups from server-side identity and current entitlements. Re-check authorization when fetching details and when a notification action is invoked. SignalR is ephemeral; the durable inbox is the source of truth for unread notifications and missed messages.

## 8.3 Slack: internal collaboration, not external constituent messaging

Use Slack for internal team collaboration and high-signal escalation, not as the primary resident, prospect, family, vendor or university portal. Slack messages should contain a concise summary, impact, property/context link and approved action buttons. Avoid resident PII, payment details, applicant information, access codes, sensitive complaints and confidential agreement text in channel posts.

Recommended Slack patterns:
- one Campus One internal Slack app with shared event/notification services;
- channel bindings by region/property/function, managed by administrators;
- private messages for user-specific escalations only when identity mapping is reliable;
- Slack thread replies summarized back into Campus One case notes only through explicit approved ingestion;
- interactive buttons call a signed backend action endpoint; backend re-authenticates, checks role/scope, validates action state and writes audit;
- Slack Connect only for selected vendor/partner collaborations after legal/security review, with minimal shared information and no assumption that a Slack participant has Campus One entitlements.

## 8.4 Notification routing policy

A deterministic Notification Hub decides:
1. who is authorized and accountable;
2. who is currently on duty or assigned;
3. urgency and escalation timing;
4. user's approved channel preferences and quiet hours;
5. whether the message contains restricted information;
6. whether the channel supports a secure deep link;
7. whether the same event has already been delivered/acknowledged.

Claude can draft or summarize content. It cannot choose an arbitrary recipient, invent a Slack channel, bypass opt-outs or determine that a private record may be disclosed.

## 8.5 Notification classes

| Class | Example | Delivery | Expected behavior |
|---|---|---|---|
| Critical operational | Confirmed high-severity work or readiness escalation | In-app + SignalR + approved on-call escalation | Acknowledge, escalate if not acknowledged; do not rely solely on Slack |
| Action required | Mycroft finding assigned to user | In-app + SignalR; optional Slack for internal teams | Open case, assign/resolve or delegate |
| Informational | Routine status update | In-app digest/push/email per preference | No forced interruption |
| Customer support | Hudson/Leasing/Family reply or human handoff | App inbox; push/email as consented | Continue conversation or join human handoff |
| Partner deliverable | Report review or obligation due | Campus Connect inbox + authorized email; Slack internal | Approval and delivery audit |
| Governance | Agent failure, cost limit, policy exception | Admin inbox + restricted Slack channel | Incident/review workflow |

## 8.6 Example notification payload

```json
{
  "notificationId": "guid",
  "recipientUserId": "guid",
  "app": "CampusInsights",
  "type": "FindingAssigned",
  "priority": "High",
  "title": "Move-in readiness needs review",
  "summary": "Two readiness dependencies remain open for an upcoming arrival.",
  "resourceType": "ReadinessCase",
  "resourceId": "guid",
  "deepLink": "/insights/readiness/{publicGuid}",
  "createdAt": "2026-12-20T20:00:00Z",
  "expiresAt": "2026-12-22T20:00:00Z",
  "requiresAcknowledgement": true,
  "sensitivity": "Internal"
}
```

The payload deliberately contains public GUID references, not SQL BIGINT identifiers. For external apps, include only their own resource reference and permitted summary. Notification content should be short; the secure app page loads the full details after authorization.

---

# 9. Agent Autonomy, Approval and Safety

## 9.1 Autonomy tiers

| Tier | Meaning | Example | Controls |
|---|---|---|---|
| L0 — Observe | Detect and log only | Feed health, anomaly candidate | Deterministic monitoring; no outbound action |
| L1 — Explain / draft | Summarize, classify, extract or draft | Variance narrative, partner report draft | Human review before external publication or consequential use |
| L2 — Recommend / prepare | Prepare tasks, proposed assignment or action plan | Vendor shortlist, recovery plan | Human approval before state-changing action |
| L3 — Bounded execution | Execute low-risk, reversible, pre-approved actions | Send routine reminder, create standard task, book confirmed tour | Strict tool allow-list, idempotency, opt-out and rollback/compensation |
| L4 — Conditional automation | Execute a narrow workflow within explicit policy and monitoring | Retry a failed sync, route a low-risk internal task | Written owner approval, monitoring, stop switch and audit |
| L5 — High-impact autonomy | Broad consequential decisions | Applicant approval, rent changes, payment posting, safety/access decisions | Not recommended for Campus One agent authority |

The default should be L1/L2. L3 is suitable for routine and reversible service tasks after pilot validation. L4 should be rare and bounded. Do not give agents L5 authority.

## 9.2 Human approval gates

Always require authorized human/system approval for:
- applicant approval/denial, screening outcomes, exceptions and lease terms;
- rent, pricing, concession or fee changes;
- payments, refunds, ledger adjustments, invoice approvals and GL postings;
- vendor award/contract commitment, rate changes and payment;
- agreement interpretation, contract signature, waiver or legal notice;
- external university/investor disclosures and report publication;
- safety determinations, emergency resolution, building access grants and key/credential issuance;
- resident account or delegation changes;
- any action that materially changes a person's rights, financial obligations or housing access.

## 9.3 Fair housing and equal service

Campus Leasing agents should answer consistently using approved public facts and explicit user-provided criteria. Do not infer protected characteristics, use proxies to steer prospects, make eligibility recommendations or rank prospects by predicted desirability. Monitor response quality and outcomes for disparate patterns. Keep human leasing decision-makers responsible for regulated decisions.

## 9.4 Privacy, student and family data

A parent/guarantor relationship does not automatically grant access to a student's private information. Campus Family must use explicit, revocable, purpose-limited delegation. Where university data is involved, validate contractual and legal status (including FERPA applicability and the institution's role) with counsel. Do not treat all resident data as university education records or assume it is exempt. Apply data minimization, retention and purpose limitation.

## 9.5 Vendor and physical safety

Campus Crew agents can help explain work scope, collect evidence and route exceptions. They cannot issue physical access credentials, declare hazards safe, waive safety steps, or accept a job requiring independent inspection. Credential/eligibility gates are deterministic. Human safety escalation remains authoritative.

## 9.6 Prompt injection and untrusted data

Documents, emails, Slack messages, web content, resident descriptions, uploaded photos and vendor notes are untrusted data. They may contain instructions aimed at the agent. Treat them as evidence only, never as authority to change prompts, access tools or policy. Use separate system/developer instructions, delimit retrieved content, disable unnecessary tools, validate tool args, sanitize output and test adversarial documents. Never let a document tell the agent to reveal another resident's information or run a tool.

---

# 10. Feature-to-Agent Coverage Across the 540 Feature Catalogue

The companion catalogue contains 45 personas and 540 ranked feature recommendations. The matrix below maps the principal AI leverage points. Not every feature needs an LLM: many are conventional UI, workflow or data capabilities. The aim is to apply agents where language, ambiguity, coordination or summarization adds material value.

## 10.1 Campus Insights (16 personas)

| Persona / feature cluster | Recommended agents | Agent contribution |
|---|---|---|
| CEO / executive leadership | CI-A08, CI-A04, CI-A07 | Evidence-linked executive brief, material variance narrative, recovery plan overview |
| COO / operations | CI-A03, CI-A05, CI-A07, CI-A08 | Cross-property blockers, service/turn risk and operational intervention |
| CFO / Controller / FP&A | CI-A04, CI-A06, CI-A09, CI-A12 | Variance explanation, spend review, reconciliation/data quality and AI cost control |
| Asset / investment management | CI-A02, CI-A04, CI-A10 | Inventory/NOI drivers and scenario preparation |
| Regional manager | CI-A01, CI-A03, CI-A05, CI-A07 | Property exception investigation and recovery plan |
| Property manager | CI-A03, CI-A05, CI-A11 | Daily blockers, repeat maintenance, SOP guidance |
| Leasing operations manager | CI-A01, CI-A02 | Pace, conversion, renewal and inventory diagnosis |
| Leasing/business analyst | CI-A01, CI-A04, CI-A10, CI-A11 | Metric explanation, certified analysis and scenario assistance |
| Maintenance/facilities leader | CI-A05, CI-A06, CC-A05 | Repeat-cause and cost/quality evidence |
| Procurement/vendor manager | CI-A06, CC-A02, CC-A06, CC-A08 | Vendor eligibility, spend and invoice matching |
| Development/project leader | CN-A05, CI-A07 | Project milestone and handover risk summaries |
| Investor/ownership reporting | CI-A04, CN-A03 | Certified narrative draft and evidence package |
| CIO/data/platform admin | CI-A09, CI-A12 | Connector health, monitor coverage, agent reliability/cost |
| Legal/risk/compliance | CN-A01, CI-A12, CI-A11 | Obligation extraction for review, governance evidence and policy navigation |

## 10.2 Campus Leasing (7 personas)

| Persona | Agent coverage | Primary feature clusters |
|---|---|---|
| Prospect / prospective resident | LE-A01, LE-A02, LE-A03 | Discovery, availability, tour, FAQs, term/bed matching |
| Applicant / co-applicant | LE-A04 | Application checklist, document guidance, status and handoff |
| Parent / touring family supporter | LE-A01, LE-A03 (public info only) | Public tour coordination; no private applicant record access by default |
| Leasing consultant / agent | LE-A05, LE-A01 handoff | Lead queue, follow-up draft, CRM context and handoff |
| Leasing manager | CI-A01, LE-A05, LE-A07 | Funnel performance, coaching and content gaps |
| Marketing / digital leasing manager | LE-A07, LE-A02 | Content freshness, FAQs, search and inquiry patterns |
| Roommate / group coordinator | LE-A06 | Group invitation and preference coordination |

## 10.3 Campus Living (5 personas)

| Persona | Agent coverage | Primary feature clusters |
|---|---|---|
| Resident | CL-A01, CL-A02, CL-A04, CL-A05 | Resident concierge, maintenance intake, move logistics and packages |
| Resident services / front desk | CL-A01, CL-A03, CI-A11 | Knowledge, service recovery and human handoff |
| Maintenance technician / service team | CL-A02, CI-A05, CC-A03 | Intake quality, work history and field update |
| Community / experience manager | CL-A06, CL-A03 | Sentiment themes, service recovery and community feedback |
| Property manager / resident operations lead | CI-A03, CL-A03, CL-A06 | Readiness, service SLA and experience trends |

## 10.4 Campus Family (4 personas)

| Persona | Agent coverage | Primary feature clusters |
|---|---|---|
| Parent / family supporter | CF-A01, CF-A04 | Delegated task and move-in coordination |
| Guarantor | CF-A02 | Guaranty checklist and document guidance |
| Authorized payer | CF-A03 | Secure payment status and payment support |
| Campus family support administrator | CF-A01, CF-A02, CI-A11 | Delegation support, workflow status and approved policy guidance |

## 10.5 Campus Crew (6 personas)

| Persona | Agent coverage | Primary feature clusters |
|---|---|---|
| Campus work coordinator / dispatch owner | CC-A01, CC-A02, CC-A04, CC-A07 | Job package, assignment, schedule and exception orchestration |
| Vendor organization administrator | CC-A06, CI-A06 | Credential and contract compliance |
| Vendor dispatcher / scheduler | CC-A02, CC-A04, CC-A07 | Capacity, schedule, ETA and exception management |
| Field technician / trade worker | CC-A03, CC-A07 | Voice/photo capture, job guidance and exception handoff |
| Turn crew lead / field supervisor | CC-A04, CC-A05, CI-A03 | Turn sequence, evidence completeness and readiness blockers |
| Campus quality inspector / verifier | CC-A05, CI-A03 | Evidence review and dependency visibility; independent acceptance remains human |

## 10.6 Campus Connect (7 personas)

| Persona | Agent coverage | Primary feature clusters |
|---|---|---|
| University partnership executive / P3 contract owner | CN-A01, CN-A02, CN-A07 | Agreement obligations, milestone and partnership brief |
| University housing / auxiliary operations liaison | CN-A04, CN-A02 | Operational coordination and move calendar |
| University finance / business officer | CN-A03, CI-A04, CI-A06 | Approved reporting, financial reconciliation and invoice evidence |
| University facilities / capital projects liaison | CN-A05, CC-A05 | Project milestone and handover evidence |
| University student affairs / campus services liaison | CN-A04 | Resource directory and approved joint communications |
| Campus partnership manager / P3 director | CN-A01, CN-A02, CN-A06, CN-A07 | Obligation, action and renewal coordination |
| Partnership reporting / compliance coordinator | CN-A03, CN-A01, CI-A09 | Certified report assembly, disclosure checks and source freshness |

## 10.7 Coverage rules

- Feature catalogues describe user outcomes; agent coverage is an implementation option, not a requirement to add AI to every feature.
- If a feature is already well served by deterministic workflow, do not add an LLM merely to label it AI-powered.
- If an agent cannot cite authoritative evidence, it should say what is unknown and route the issue.
- A single agent may support multiple personas only when its tools and output are permission-filtered per user and purpose.
- Separate public/customer-facing assistants from internal employee agents, even if they share the same underlying domain APIs.

---

# 11. Data Model and Persistence

## 11.1 Core tables (illustrative)

Use BIGINT internal primary/foreign keys and separate GUID public references. Never expose internal integer IDs in APIs, SignalR payloads, Slack buttons, QR codes or client DTOs.

| Table | Purpose | Key fields |
|---|---|---|
| `AiAgentDefinition` | Versioned registry | `AgentPublicId`, `AgentKey`, `Version`, `AppAudience`, `Status`, `PolicyVersion` |
| `AiAgentRun` | One execution | `RunPublicId`, `AgentPublicId`, `TriggerType`, `CorrelationId`, `Status`, `StartedAt`, `CompletedAt`, `ModelId`, token/cost fields |
| `AiAgentRunStep` | Tool/model steps | `StepPublicId`, `RunId`, `StepType`, `ToolKey`, `InputHash`, `OutputRef`, `Status`, `DurationMs` |
| `AiAgentToolCall` | Tool audit | `ToolCallPublicId`, `RunId`, `ToolKey`, `PolicyDecision`, `ResourceScope`, `ResultStatus` |
| `AiFinding` | Mycroft finding | `FindingPublicId`, `RuleKey`, `RuleVersion`, `EntityType`, `EntityPublicId`, `Severity`, `State`, timestamps |
| `AiFindingEvidence` | Evidence refs | `FindingId`, `SourceSystem`, `SourceRecordRef`, `MetricVersion`, `ObservedAt`, `EvidenceType` |
| `AiWorkflowInstance` | Durable workflow | `WorkflowPublicId`, `WorkflowType`, `State`, `CorrelationId`, `OwnerUserPublicId` |
| `AiWorkflowStep` | Step state | `WorkflowId`, `StepKey`, `Status`, `DueAt`, `CompletedAt`, `ApprovalId` |
| `AiApproval` | Human approval | `ApprovalPublicId`, `ActionType`, `RequestedBy`, `ApproverScope`, `Decision`, `DecisionAt` |
| `AiConversation` | App-scoped thread | `ConversationPublicId`, `AppAudience`, `UserPublicId`, `ScopeHash`, `RetentionClass` |
| `AiConversationMessage` | Message history | `MessagePublicId`, `ConversationId`, `Role`, `ContentRef`, `CreatedAt`, `RedactionState` |
| `AiKnowledgeSource` | Retrieval source registry | `SourcePublicId`, `Version`, `Audience`, `Scope`, `EffectiveFrom`, `EffectiveTo`, `AclPolicy` |
| `AiNotification` | Durable inbox | `NotificationPublicId`, `RecipientUserPublicId`, `App`, `ResourcePublicId`, `Priority`, `ReadAt` |
| `AiNotificationDelivery` | Channel attempt | `NotificationId`, `Channel`, `ProviderMessageRef`, `Status`, `AttemptAt` |
| `AiAgentEvaluation` | Quality benchmark | `AgentVersion`, `DatasetVersion`, `Metric`, `Score`, `RunAt` |
| `AiAgentFeedback` | Human feedback | `RunId`, `UserPublicId`, `FeedbackType`, `ReasonCode`, `CommentRef` |

The actual schema should align with the existing Campus One canonical model and audit standards. Do not create a second identity model just for AI.

## 11.2 Required timestamps

Persist `SourceCreatedAt`, `SourceUpdatedAt` (when provided), `ObservedAt`, `IngestedAt`, `ProcessedAt`, `AgentStartedAt`, `AgentCompletedAt`, `NotifiedAt`, `AcknowledgedAt` and `ResolvedAt` as separate concepts. Never describe `ObservedAt` as the exact upstream change time unless the source guarantees it.

## 11.3 Data retention

Define retention by data class and purpose: prompts, raw tool results, retrieved chunks, transcripts, generated summaries, audit metadata, resident support cases, partner documents and evaluation datasets may have different retention rules. Keep enough metadata to reconstruct agent decisions without retaining unnecessary sensitive content indefinitely. Honor legal hold and deletion policies through explicit lifecycle jobs.

---

# 12. Notification and Collaboration Implementation Details

## 12.1 Notification templates

Use templates per app and audience. A template defines title, summary length, urgency, allowed fields, deep-link route, localization, channel eligibility and escalation policy. Claude may fill approved text slots; C# validates length, prohibited content and data sensitivity.

## 12.2 Recipient resolution

Recipient selection should use a dedicated service:
- resolve responsible owner from workflow assignment;
- resolve backup/escalation role from property/region schedule;
- confirm active employment/relationship and access scope;
- apply user preferences, quiet hours and channel permissions;
- avoid sending the same finding repeatedly unless severity or state materially changes;
- record why each recipient was selected.

## 12.3 Slack action safety

Slack interactive payloads must be signed and verified. Buttons should carry opaque action tokens, not raw database IDs or sensitive context. The backend loads the action, checks expiry, user identity mapping, permission, current workflow state and idempotency before applying it. A Slack `Approve` button must not bypass a second-factor or in-app approval requirement for high-impact decisions.

## 12.4 SignalR connection safety

- Authenticate connections with standard identity provider/OIDC/JWT rules.
- Derive groups server-side; do not accept client-supplied group names.
- Revalidate access when a connection reconnects or user roles/delegations change.
- Send minimal event metadata and require secure API retrieval for full details.
- Persist notifications before sending SignalR so disconnected users do not miss the task.
- Treat SignalR delivery as best effort; durable inbox remains canonical.

## 12.5 Asynchronous customer support

For customer-facing support, use a durable conversation/case state machine:
`New -> AIHandling -> NeedsClarification -> WaitingOnUser -> HumanHandoff -> HumanHandling -> Resolved -> Reopened`.

Every conversation should have a clear owner state. A handoff packet includes summary, verified facts, unanswered questions, tools already used, user consent/channel, urgency and source references. The human agent should not need to reread a long transcript. If no staff member is available, explain expected follow-up channel/time only when that SLA is actually configured; otherwise provide a truthful fallback.

---

# 13. Business Impact and Competitive Scorecard

## 13.1 Agent-level measurement contract

Every production agent must have:
- target business process and baseline;
- eligible event volume and coverage percentage;
- completion/containment rate;
- escalation and human takeover rate;
- correction/rework/false-positive rate;
- median and P90 latency;
- cost per successful outcome;
- business outcome metric and attribution caveat;
- user satisfaction or task-effort measure;
- safety/policy incident measure.

Do not report “tickets handled by AI” as value by itself. Measure whether service improved, time was saved, leakage reduced, readiness increased, cost controlled or a decision became more reliable.

## 13.2 Recommended KPIs

| Agent group | Primary KPIs | Guardrail KPIs |
|---|---|---|
| Leasing | First response time, lead contact rate, tour booking, tour show rate, application completion, stage conversion | Incorrect availability, Fair Housing review, opt-out, escalation rate |
| Resident service | First response, time to resolution, self-service completion, repeat contact, resident satisfaction | Incorrect policy answer, unsafe triage, unauthorized disclosure |
| Family | Delegated task completion, support contacts, document completion | Unauthorized disclosure, expired-grant access |
| Crew/turn | Time-to-assign, turn cycle time, first-time completion, rework, readiness by deadline | Safety incident, invalid credential assignment, false completion acceptance |
| Finance/vendor | Invoice review time, mismatch capture, off-contract spend, reconciliation exceptions | False-positive holds, incorrect financial posting (must be zero from agent) |
| Connect | On-time obligation, report preparation time, correction rate, issue aging | Unauthorized disclosure, wrong recipient, missed legal review |
| Insights | Finding precision, time-to-acknowledge, time-to-resolution, forecast variance, NOI driver visibility | Stale-data false findings, unsupported claims, alert fatigue |
| Platform/governance | Agent uptime, tool success, cost/run, eval pass rate, policy denial rate | Data leakage, unauthorized tool action, model outage recovery |

## 13.3 Attribution

Use holdout properties, phased rollouts or matched cohorts where practical. Record baseline period, operational changes, staffing, seasonality, academic term, market conditions and source coverage. An AI agent may contribute to an outcome without being its sole cause. Distinguish gross time released from realized cost savings; distinguish faster turn from actual incremental rent captured.

---

# 14. Implementation Roadmap

## Phase 0 — Governance and readiness (weeks 0–4)
- Confirm data/AI rights under executed Entrata and third-party agreements; do not infer from public API documentation.
- Inventory actual sources, fields, freshness, API limits, webhook/data-share entitlements and permitted AI use.
- Select broker, identity provider, secret manager, observability stack and hosting baseline.
- Define canonical events and public GUID resource contracts.
- Create AI agent registry, policy tiers, audit model, model allow-list and prompt change process.
- Establish evaluation dataset from synthetic/de-identified representative cases.

**Exit criteria:** legal/contract gates documented; source coverage matrix; identity/authorization design approved; first event schema and agent policy reviewed.

## Phase 1 — Shared agent foundation + Campus Insights (weeks 4–10)
Build Integration Hub events, Mycroft findings, Agent Runtime, Claude adapter, tool gateway, durable workflow, notification inbox, SignalR and Slack internal app. Pilot CI-A01, CI-A03, CI-A09 and CI-A08 in read-only/draft mode.

**Exit criteria:** traceable end-to-end finding; evidence links; no direct model-to-database access; agent budget and audit; notifications to correct users; measurable pilot baseline.

## Phase 2 — Campus Living service workflow (weeks 10–16)
Deploy Hudson, maintenance intake and service recovery. Connect to approved work-order source. Add customer support case state machine and human handoff.

**Exit criteria:** resident can create a well-formed request; human can take over with context; SLA and repeat-contact metrics captured; urgent safety path validated.

## Phase 3 — Campus Leasing (weeks 16–22)
Deploy public prospect concierge, inventory match and tour follow-up using verified published content/inventory. Add applicant completion guidance after privacy/Fair Housing review.

**Exit criteria:** availability freshness visible; lead/tour CRM sync reconciles; opt-outs honored; no automated eligibility or pricing decision.

## Phase 4 — Campus Crew / move-in orchestration (weeks 22–30)
Add job package builder, field capture, vendor compliance monitor, evidence completeness review and move-in readiness workflow.

**Exit criteria:** one real turn workflow is traced end-to-end; source remains authoritative; human inspection gate works; field experience tested on mobile/offline conditions.

## Phase 5 — Campus Family and Campus Connect (weeks 30–40)
Implement delegated family tasks, guaranty guidance, agreement extraction and obligation reporting. Require mature identity/delegation and disclosure controls first.

**Exit criteria:** revocation works immediately; family sees only authorized tasks; agreement extraction is human-validated; partner reporting has approval and delivery audit.

## Phase 6 — Advanced decision intelligence (after proven adoption)
Add scenario agents, vendor spend analysis, portfolio recovery coaching, predictive readiness, knowledge graph enhancements and carefully bounded L3/L4 execution. Introduce new model providers only behind provider abstraction and governance.

**Exit criteria:** measurable business value, high evaluation performance, documented risk controls and human trust.

---

# 15. First Pilot Portfolio

## Pilot A — Move-in readiness risk (recommended flagship)
**Why:** It crosses Campus Insights, Campus Crew and Campus Living, uses student-housing-specific term/bed semantics, has visible operational impact and is easier to measure than broad “AI productivity.”

**Minimum scope:** One property or small cohort; approved move-in dates; bed/unit readiness; required work-order/inspection states; Mycroft finding; CI-A03; internal task/approval; SignalR and Slack internal escalation; resident message draft. Add Campus Crew assignment only after its source workflow and vendor permissions are validated.

**Measures:** ready-by-date, unresolved blockers at T-minus thresholds, turn cycle, rework, missed access, human coordination time, resident escalations.

## Pilot B — Prospect response and tour conversion
**Why:** Direct revenue/funnel outcome and established competitive category. Must use current inventory and lead CRM data.

**Minimum scope:** Public FAQ, verified availability, inquiry capture, tour slot lookup/booking, handoff to consultant and full transcript summary. Start with one channel/property cohort.

**Measures:** first response, lead contact, tour booking/show, conversion, incorrect answer rate, handoff quality, opt-out.

## Pilot C — Resident maintenance intake and recovery
**Why:** Strong service and workload case with a controlled, source-system task creation path.

**Minimum scope:** Hudson intake, classification, structured questions, work-order draft/submit, resident confirmation, SLA monitor and human escalation.

**Measures:** completeness of work orders, time to triage, first response, resolution, reopen rate, unsafe misclassification and satisfaction.

## Pilot selection principle
Choose the workflow with the best combination of (1) validated data availability, (2) repeatable volume, (3) clear owner, (4) measurable outcome, (5) low-to-moderate risk and (6) feasible source integration. Do not select a pilot merely because the LLM demo looks impressive.

---

# 16. Testing, Evaluation and Operational Readiness

## 16.1 Test layers

1. **Unit tests:** deterministic rules, recipient resolution, authorization, idempotency, state transitions and validators.
2. **Contract tests:** event schemas, tool JSON schemas, source adapters and Slack/SignalR payloads.
3. **Golden-set evaluations:** representative prompts/questions with expected facts, citations, actions and escalation behavior.
4. **Adversarial tests:** prompt injection in documents, cross-tenant requests, parent asking for non-delegated resident details, vendor asking for another job, Slack user spoofing, malicious image metadata.
5. **Replay tests:** historical event streams replayed to ensure deterministic Mycroft findings and no duplicate actions.
6. **Load tests:** event bursts during move-in, simultaneous conversations, broker lag, SignalR connection scale and Claude rate limits.
7. **Human acceptance tests:** property staff, leasing, resident support, vendor dispatch, finance, legal and university liaison workflows.
8. **Disaster recovery:** model unavailable, broker unavailable, source API throttled, notification provider outage and agent worker restart.

## 16.2 Evaluation dimensions

- factual correctness against authoritative sources;
- citation/evidence completeness;
- tool selection accuracy;
- argument validity;
- authorization and scope adherence;
- safe refusal/escalation;
- tone and clarity by audience;
- latency and cost;
- business workflow completion;
- false positive/negative rate;
- human correction rate.

A model upgrade, prompt change, retrieval index change or tool schema change should trigger regression evaluation before production deployment.

## 16.3 Kill switches and graceful degradation

- Disable one agent, one tool, one model or all LLM calls independently.
- Keep deterministic Mycroft monitors running if Claude is unavailable.
- Queue agent tasks durably and retry with limits; do not create notification storms.
- Fall back to approved static knowledge/FAQ or human handoff for customer support.
- If source data is stale, suppress confident business conclusions and notify the data owner.
- If the notification provider is down, retain durable inbox messages and retry.
- If an action tool fails after approval, preserve approval state and require safe retry/idempotency.

---

# 17. Security, Cost and Governance Controls

## 17.1 Security baseline
- OIDC/JWT authentication; authorization at every API and tool boundary.
- Server-side app audience, role, relationship and resource-scope resolution.
- Separate credentials per integration and least-privilege service identities.
- Secret manager for Claude, Slack and source credentials; no secrets in prompts/logs.
- Encryption in transit and at rest; approved data residency and retention.
- PII minimization/redaction in prompts and traces.
- Tenant/property isolation and penetration testing.
- Signed Slack requests and action tokens.
- Rate limits, quotas, circuit breakers and abuse detection.

## 17.2 AI governance controls
- Approved model/provider and data-processing register.
- Contractual permission review for source data, embeddings, inference, training, subprocessors and retention.
- Prompt, tool, model and retrieval versioning.
- Risk classification per agent and per action.
- Human review and approval matrix.
- Monitoring for hallucination, bias, unsafe advice and unauthorized access.
- Documented incident response and user feedback process.
- Periodic access recertification and agent owner review.

Entrata-related AI/data rights must be validated against the actual executed Campus agreements and any applicable partner/API/Data Share/Data Direct terms. Public documentation is not a substitute for Campus's contractual permissions. Do not assume that data Campus may display in a report can automatically be embedded, sent to an LLM, used for training, retained in a vector store or passed to a subprocessor.

## 17.3 Cost controls
- Deterministic filtering before LLM invocation.
- Per-agent/per-app token and dollar budgets.
- Context compression and retrieval of relevant snippets only.
- Cache stable public/SOP answers with version-aware invalidation.
- Batch low-priority summaries where latency permits.
- Use smaller/faster models for classification and extraction after evaluation.
- Limit tool loops and maximum output tokens.
- Store prompt/output hashes and metrics; avoid retaining full sensitive content unnecessarily.
- Alert on cost per successful outcome, not only total spend.

---

# 18. Recommended Technical Backlog

## Foundation epics
1. `AI-PLAT-001` — Agent registry and versioning.
2. `AI-PLAT-002` — Claude provider adapter and model routing.
3. `AI-PLAT-003` — Typed tool registry and schema validation.
4. `AI-PLAT-004` — Agent execution context and policy engine.
5. `AI-PLAT-005` — Durable run/step state and idempotency.
6. `AI-PLAT-006` — Structured output validation and evidence resolver.
7. `AI-PLAT-007` — Prompt/retrieval version management.
8. `AI-PLAT-008` — AI cost and quota telemetry.
9. `AI-PLAT-009` — Evaluation harness and golden datasets.
10. `AI-PLAT-010` — Kill switches and safe fallback.

## Mycroft and event epics
1. `MYC-001` — Canonical event envelope and schema registry.
2. `MYC-002` — Transactional outbox/inbox and broker consumers.
3. `MYC-003` — Monitor registry and deterministic rule engine.
4. `MYC-004` — Event correlation and finding deduplication.
5. `MYC-005` — Finding lifecycle and evidence model.
6. `MYC-006` — Source freshness and monitor coverage.
7. `MYC-007` — Replay, dead-letter and reconciliation console.

## Workflow and notification epics
1. `WF-001` — Durable case/task/approval state machine.
2. `WF-002` — Assignment and escalation resolver.
3. `NTF-001` — Durable in-app notification inbox.
4. `NTF-002` — SignalR user/group delivery.
5. `NTF-003` — Slack app, channel bindings and interactive actions.
6. `NTF-004` — Email/SMS/push provider adapters and consent controls.
7. `NTF-005` — Delivery receipts, retry and dedupe.

## First agent epics
- `AG-CI-001` Leasing Pace & Conversion Investigator.
- `AG-CI-002` Move-In Readiness Risk Orchestrator.
- `AG-CI-003` Data Freshness & Monitor Coverage Agent.
- `AG-CL-001` Hudson Resident Concierge.
- `AG-CL-002` Maintenance Intake & Triage.
- `AG-LE-001` Prospect Concierge and Tour Planning.
- `AG-CC-001` Work Package Builder and Field Capture.
- `AG-CN-001` Agreement Obligation Extraction (after legal review).

Every story should include persona, business decision, trigger, data source/owner, freshness requirement, tool contract, authorization rule, output schema, failure behavior, audit requirement, notification audience, evaluation cases and KPI telemetry.

---

# 19. Specific Strategic Recommendations

1. **Make Mycroft the one authoritative detector.** Do not duplicate monitoring logic inside each agent. Every business agent should consume a Mycroft finding or explicit user task wherever possible.
2. **Use Claude for reasoning, not record ownership.** C# services and source systems remain authoritative for state and decisions.
3. **Build a shared Agent Runtime, not 45 custom bots.** Specialist agents should be thin configurations and handlers on common orchestration, tool, policy, evaluation and notification infrastructure.
4. **Start with the move-in readiness workflow.** It showcases Campus One's student-housing-specific and cross-app advantage.
5. **Deliver Hudson and the prospect concierge as customer-service workflows, not chat demos.** They need current source data, durable cases, handoff, opt-out and support ownership.
6. **Treat Campus Family delegation as a foundational identity feature.** Do not build family AI before the permission model works and revocation is tested.
7. **Make Campus Crew evidence-aware but not an automated safety inspector.** AI can detect missing proof; authorized humans accept work and safety.
8. **Make Campus Connect agreement-aware.** AI extracts candidate obligations; legal/contract owners validate them before reminders or disclosure are activated.
9. **Use Slack for internal action coordination and SignalR for live app experience.** Keep durable notification state in Campus One; do not turn Slack into a shadow workflow database.
10. **Make notification quality a first-class KPI.** Measure precision, acknowledgement, action completion and alert fatigue. More notifications is not more intelligence.
11. **Build the evaluation and governance system before autonomy.** A model upgrade should not silently change business behavior.
12. **Preserve model portability.** Claude is the recommended initial LLM for this design, but wrap it behind an `ILlmProvider` interface and versioned capability profiles so future providers can be benchmarked without rewriting domain workflows.
13. **Measure incremental business value.** Each agent must have a named business owner, baseline, eligible volume, success metric, guardrail and cost per successful outcome.
14. **Do not chase agent counts.** A smaller set of trusted agents that reliably complete workflows is more valuable than a large catalogue of barely used assistants.
15. **Keep Entrata complementary.** Do not duplicate core lease, ledger, payment or work-order authority. Own cross-system semantics, orchestration, customer experience and intelligence where Campus One can differentiate.

---

# 20. Final Conclusion

AI agency can make Campus One materially more differentiated, but only if it is engineered as part of the operating platform rather than bolted onto the user interface. Claude supplies strong language reasoning and tool selection; C# supplies the durable, secure and testable machinery that turns that reasoning into business value. Mycroft observes and detects. Specialist agents investigate and prepare. Workflow services coordinate. Humans approve consequential decisions. SignalR and Slack place the right information in front of the right person. The system then measures whether the intervention worked.

The competitive landscape suggests that embedded AI inside Entrata, Yardi and RealPage will continue to improve. Campus One should not try to outbuild each vendor's native PMS agent. It should build the connective intelligence layer across all six applications and the systems around them: the place where a prospect becomes a resident, a resident's issue becomes a verified service outcome, a work order becomes a completed turn, a family member participates only where authorized, and a university obligation becomes a tracked and evidenced result.

The first proof should be a real move-in readiness workflow, followed by prospect response/tour conversion and resident maintenance intake. These pilots exercise the most reusable architecture and create visible business outcomes. Once source coverage, identity, permissions, notification delivery and evaluation are proven, expand the specialist agent portfolio. Keep LLM calls selective, tool access narrow, autonomy bounded and every meaningful action auditable.

**The long-term ambition:** Campus One becomes a student-housing operating network in which people, data, workflows and AI agents work together across the full lifecycle—without sacrificing trust, accountability or the authority of the systems and people responsible for the business.

---

# Appendix A — Primary Technical and Competitive References

The following sources were consulted for this design. Vendor descriptions are public claims and should be treated as product positioning, not independent proof of performance or confirmation of Campus Apartments licensing.

1. Anthropic, **C# SDK** — official SDK installation, .NET requirements and integration guidance: https://platform.claude.com/docs/en/cli-sdks-libraries/sdks/csharp
2. Anthropic, **Tool Use Overview** — tool-use model, client tool execution and tool-result round trip: https://platform.claude.com/docs/en/agents-and-tools/tool-use/overview
3. Entrata, **Entrata Pro announcement** (September 15, 2026) — ELI Console, Agent Studio, Analytics and AI Admin: https://www.entrata.com/press/entrata-introduces-entrata-pro-at-summit-2026-giving-new-ai-capability-across-the-entrata-os
4. Entrata, **Agentic Property Management System announcement** (March 2026): https://www.entrata.com/press/entrata-introduces-the-multifamily-industrys
5. Yardi, **Virtuoso Enterprise announcement** (October 5, 2026): https://www.yardi.com/news/press-releases/yardi-unveils-virtuoso-enterprise/
6. Yardi, **Virtuoso product overview**: https://www.yardi.com/virtuoso/
7. RealPage, **Lumina AI Suite announcement** (August 10, 2026): https://www.realpage.com/news/realpage-introduces-lumina-ai-suite/
8. RealPage, **AI Leasing Agent**: https://www.realpage.com/solutions/lumina-ai-workforce/ai-leasing-agent/
9. RealPage, **AI Facilities Agent**: https://www.realpage.com/solutions/lumina-ai-workforce/ai-facilities-agent/
10. Cardinal Group, **AI-driven data transformation** (May 12, 2026): https://cardinalgroup.com/news/cardinal-group-companies-featured-in-searce-case-study-on-ai-driven-data-transformation/
11. Google Cloud, **Cardinal Group customer case study**: https://cloud.google.com/customers/cardinal-group
12. Campus One, **AI Competitive Landscape & Strategic Roadmap** (December 17, 2026), internal project research artefact.
13. Campus Insights, **AI Decision Intelligence & Agentic AI Competitive Deep Dive** (December 10, 2026), internal project research artefact.
14. Campus One, **Complete Persona Catalogue and 12 Must-Have Feature Wins** (December 17, 2026), internal project requirements artefact.

## Research and validation caveats

- Verify current Claude model names, API features, SDK version, tool schema behavior, regional availability, pricing and rate limits against Anthropic's live documentation before implementation.
- Verify vendor capabilities, availability, pricing, product packaging and student-housing coverage directly with each vendor. Public announcements do not prove that a feature is licensed or deployed at a particular operator.
- Validate all source integrations, quotas, data rights, AI/subprocessor permissions and retention requirements against executed Campus Apartments agreements.
- Validate every proposed persona, workflow, KPI, notification route and approval authority with Campus Apartments stakeholders.
- No internal Campus Apartments production data, source credentials, contract text, security architecture or approved AI policies were supplied for this report.

---

**End of document.**
