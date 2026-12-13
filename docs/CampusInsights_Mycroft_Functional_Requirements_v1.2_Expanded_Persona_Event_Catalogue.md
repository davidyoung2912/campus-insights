# Campus Insights — Mycroft
## Functional Requirements, Backend Design, Event Intelligence, and Winston Capability Specification

**Document type:** Product and technical functional requirements specification  
**Version:** 1.1 — Expanded persona monitoring and rule playbook  
**Date:** 7 December 2026  
**Status:** Proposed baseline for design and implementation  
**Product:** Campus Insights  
**Backend assistant:** Mycroft  
**UX assistant:** Winston  
**Initial data posture:** Synthetic proof-of-concept data; no production Campus Apartments integration is implied.

---

## Document purpose

This document defines Mycroft as the proactive, backend intelligence capability of Campus Insights. Version 1.1 adds detailed persona-specific monitoring priorities, monitoring cadence and consolidation guidance, event conditions, rule examples, Winston interaction scenarios, monitor-specific functional requirements, and synthetic demonstrations. It describes the architecture, SQL-level change detection, event processing, rule evaluation, findings, notification and action lifecycles, security, operational requirements, and the detailed capabilities Mycroft should make available to Winston.

The intended outcome is a system in which Mycroft continuously monitors business data, identifies meaningful changes and risks, and gives Winston current, evidence-backed context to help users understand and act. Mycroft is not a second chat interface. It is a durable backend service that watches, evaluates, correlates, prioritizes, and tracks business conditions.

The specification is deliberately technology-aware, but it separates the product requirements from implementation choices that depend on the exact SQL Server version, edition, and hosting environment.

---

# 1. Executive summary

Mycroft is the always-on, event-driven intelligence partner behind Winston.

Its core responsibilities are to:

1. Detect relevant changes to Campus Insights data, including changes made by the PWA, ETL processes, imports, administrative SQL operations, and other authorized data writers.
2. Translate low-level row changes into normalized technical and business events.
3. Evaluate those events and current business state against governed rules, thresholds, trends, deadlines, data-quality controls, and known relationships.
4. Recognize when one change is part of a larger business condition, rather than create an alert for every row update.
5. Create durable, evidence-backed findings with severity, priority, scope, confidence/completeness, lifecycle, and resolution conditions.
6. Identify which authorized personas, teams, or users should know about each finding.
7. Present findings to Winston and the PWA through a stable, permission-aware API.
8. Track acknowledgement, ownership, actions, feedback, suppression, recurrence, and verified resolution.
9. Monitor its own capture, processing, rule execution, and notification health.

Winston uses Mycroft to provide proactive context and conversational assistance. Winston explains findings, lets users explore supporting evidence, helps compare alternatives, prepares follow-up actions, and guides the user through the resolution process. Winston must not fabricate official alerts or override the authoritative rule engine.

## 1.1 Fundamental design principle

**Mycroft watches the business. Winston helps the user understand and respond. The user retains decision authority.**

A second principle governs the database integration:

**Use SQL Server-native change capture to detect that data changed; use Mycroft application logic to decide what the change means.**

SQL triggers should not be the default change-detection mechanism where SQL Server Change Data Capture (CDC) is available. CDC reads the transaction log asynchronously and provides a durable, queryable change feed. Change Tracking is an alternative when current-state awareness is sufficient. Application-level domain events add business semantics. SQL Server 2025 Change Event Streaming is a strategic option to evaluate, but current Microsoft documentation still marks it as preview.

## 1.2 Recommended baseline

| Area | Recommended baseline |
|---|---|
| Database change awareness | SQL Server CDC for selected high-value tables, if supported by the deployed edition/platform |
| Express / constrained fallback | SQL Server Change Tracking plus current-row rereads and scheduled reconciliation |
| Business semantics | Application domain events for operations where the application knows the meaning and actor |
| Future streaming option | Evaluate SQL Server 2025 Change Event Streaming (CES) after it reaches GA and operational fit is confirmed |
| Processing | .NET background worker using the existing ASP.NET Core modular-monolith solution and shared domain services |
| Intelligence | Deterministic, versioned rule and correlation engine |
| Persistence | Durable Mycroft events, evaluations, findings, evidence, actions, notifications, and audit records in SQL Server |
| UX integration | Secured Mycroft APIs plus SignalR or equivalent real-time update hints |
| Winston integration | Structured tools/context services; Winston does not query Mycroft tables directly |
| AI use | Optional evidence-constrained explanation and synthesis; not authoritative detection, metric calculation, severity, or authorization |
| First release | Leasing and data-quality monitors, then finance, then operations/capital |

---

# 2. Product vision, goals, and non-goals

## 2.1 Vision

Campus Insights should not require users to discover every important issue by manually navigating dashboards. Mycroft should identify meaningful developments while users are working elsewhere, maintain context about those developments, and ensure Winston can bring the right information into the user's current workflow.

The desired experience is not an alert firehose. It is a continuously maintained, prioritized picture of what has changed, what matters, what needs attention, who should act, and whether the situation is improving.

## 2.2 Product goals

- Provide continuous awareness of relevant data changes across the Campus Insights subject areas.
- Detect changes regardless of whether they originate from the PWA or an external authorized SQL data writer, within the configured capture coverage.
- Identify meaningful business conditions instead of merely reporting database activity.
- Reduce the time between a material change and an authorized user's awareness of it.
- Give Winston reliable, current, permission-aware facts and recommendations.
- Explain every finding with traceable evidence and metric definitions.
- Avoid duplicate, stale, low-value, or misleading notifications.
- Keep findings active until the underlying condition is actually resolved, explicitly dismissed with a reason, or expires under policy.
- Provide a framework for expanding monitors across all 16 Campus Insights personas.
- Keep the architecture compatible with future queue/event-stream technology without requiring microservices now.

## 2.3 Non-goals for the initial release

- Replacing the user's accounting, leasing, maintenance, CRM, ERP, or property-management system.
- Replacing the semantic metric layer or inventing new authoritative financial calculations.
- Providing an unrestricted natural-language-to-SQL alert builder.
- Letting an LLM determine whether a rule has fired or assign an authoritative severity.
- Automatically approving leases, applications, concessions, budgets, invoices, vendor commitments, distributions, or capital expenditures.
- Automatically changing source business data without explicit authorization and policy.
- Sending external messages to residents, applicants, universities, investors, owners, or vendors without an approved workflow and human authorization.
- Guaranteeing zero-latency delivery. SQL change capture and asynchronous workers have measurable processing latency.
- Claiming that every business event can be inferred from a row update. Some business processes require explicit application domain events or additional source data.

---

# 3. Mycroft and Winston: product responsibilities

## 3.1 Mycroft responsibilities

Mycroft is the backend monitoring and intelligence system. It owns:

- Source change ingestion and normalization.
- Event checkpoints, replay, deduplication, and retry.
- Business-context enrichment.
- Rule matching and evaluation.
- Metric threshold, trend, deadline, and anomaly checks.
- Correlation across events and domains.
- Finding identity, lifecycle, severity, priority, and evidence.
- Candidate action and owner policy.
- Audience resolution and notification orchestration.
- Feedback and rule-quality measurement.
- Operational health and monitor-coverage reporting.

Mycroft may be invoked through internal services by Winston, but it has no independent chat persona or conversational UI.

## 3.2 Winston responsibilities

Winston is the visible assistant in the Campus Insights experience. It owns:

- Personalized, persona-aware explanation of Mycroft findings.
- Proactive summaries appropriate to the user's current page, scope, and cadence.
- Conversational exploration of evidence and related records.
- Plain-language explanations of metrics, thresholds, comparisons, and uncertainty.
- Suggested next steps and alternatives grounded in authorized data.
- Preparation of tasks, assignments, review requests, or report drafts.
- Confirmation and handoff for actions requiring user approval.
- Explanation of what would resolve a finding and whether the condition has improved.
- Collection of user feedback about usefulness, false positives, missing context, and action outcomes.

Winston does not:

- Create authoritative findings by assertion alone.
- Reinterpret or silently change a rule threshold.
- Override rule severity or security scopes.
- Convert an analytical hypothesis into a confirmed cause without evidence.
- Execute a material business decision autonomously.
- Query CDC system tables or Mycroft operational tables directly from the model context.

## 3.3 User responsibilities

The user remains responsible for business judgement and authorized decisions. The user may acknowledge findings, assign owners, create actions, snooze or dismiss findings within policy, investigate evidence, approve actions, and provide feedback.

## 3.4 Responsibility matrix

| Capability | Mycroft | Winston | User |
|---|---|---|---|
| Detect raw database changes | Owns | No | No |
| Interpret row changes as events | Owns | Explains | No |
| Evaluate governed rules | Owns | Explains | Authorized admins govern rules |
| Correlate trends/findings | Owns | Explains | Reviews |
| Persist a finding | Owns | No direct creation by narrative | May submit an issue/feedback |
| Explain why it matters | Supplies evidence and reason codes | Owns conversation | Asks questions |
| Recommend a next step | Supplies candidates and policy | Contextualizes choices | Decides |
| Prepare follow-up work | Creates structured draft/candidate | Helps configure it | Confirms as required |
| Execute low-risk action | Only with pre-authorized policy | Initiates with consent | May approve |
| Make material business decision | Never | Never | Authorized human |
| Track resolution | Owns condition monitoring | Explains progress | Performs/approves work |

---

# 4. SQL-level change detection strategy

This section is a key architectural decision. The goal is to detect relevant database changes without placing business logic inside DML triggers.

## 4.1 SQL Server options and their fitness for Mycroft

| Mechanism | What it provides | Strengths | Limitations | Mycroft role |
|---|---|---|---|---|
| SQL Server Change Data Capture (CDC) | Captured insert, update, delete records, selected column values, update before/after images, transaction LSN metadata | Reads transaction log asynchronously; historical change sequence; can observe writes that bypass application code; no custom DML trigger per source table | Edition/platform requirements; capture job and retention must be operated; asynchronous latency; schema/capture-instance management; not a business-event model | **Primary production candidate** where supported |
| SQL Server Change Tracking | Changed row keys, operation metadata, changed-column mask; consumer rereads current row | Lightweight; no table triggers or audit columns; low storage overhead; useful for cache/sync/current-state processing | Does not retain all intermediate values; multiple changes can be coalesced; deletes need handling via keys; retention window/checkpoint validity matters | **Fallback / current-state monitors** |
| SQL Server 2025 Change Event Streaming (CES) | Streams DML changes to Azure Event Hubs or Fabric Eventstream as CloudEvents, with previous/current values | Direct stream integration; decoupled consumers; near-real-time stream architecture | Still preview in current Microsoft docs; destination requirement; preview configuration and evolving contract; do not make a production dependency until GA and fit validated | **Future strategic option / sandbox evaluation** |
| System-versioned temporal tables | Previous row versions and system time intervals | Strong point-in-time history and forensic/audit queries | Not a queue or event delivery mechanism; requires table changes; a row-version history is not semantic eventing | Complementary history for selected entities |
| DML triggers | Custom capture inside the writing transaction | Precise customized synchronous hook; can write a transactional outbox atomically | Adds synchronous work/locking; multi-row correctness; custom code maintenance; bad place for complex logic | Use sparingly if no suitable native mechanism or a strict transactional outbox is needed |
| Query Notifications | Notification that a subscribed query result has changed | Useful for cache invalidation or refreshing dependent query results | Not a durable business event stream; subscription/query restrictions and re-subscription complexity | Not the Mycroft event backbone |
| SQL Server Audit | Audit records for configured database/security actions | Security/compliance auditing | Not a general-purpose row-change business event feed | Security governance only |
| Application domain events | Business event emitted by service when business operation commits | Rich business semantics, actor/correlation, intent and process context | Only covers writes flowing through instrumented application services; must be transactionally reliable | Complement CDC with richer semantics |
| Timestamp/rowversion polling | Periodic discovery using a watermark | Simple to understand | Deletes and intermediate updates can be missed; watermark race conditions; requires schema/application discipline | Not preferred as primary capture |
| Custom transaction-log reader | Direct interpretation of transaction log internals | Could be tailored to a specialized platform | High complexity and maintenance; unsupported internals if not using supported interfaces | Do not build |

### 4.1.1 CDC: preferred default

CDC reads change information from the SQL Server transaction log and materializes it into CDC change tables. The capture process is asynchronous. For updates, CDC can expose a before image and an after image, and metadata such as commit LSN, sequence value, operation, and update mask. A .NET worker can query CDC table-valued functions for an LSN interval and persist its checkpoint after safely processing that range.

For Mycroft this means it can observe changes made by:

- Campus Insights application services.
- Data import and ETL processes.
- Admin tools and approved direct SQL writes.
- Other authorized integration processes that update tracked tables.

CDC does not tell Mycroft what the business operation meant. A changed `FactLeaseAgreement` row is not automatically proof that a lease was signed. Mycroft must interpret the state transition using approved semantics, or receive an explicit application domain event.

**SQL Server edition note:** Microsoft's SQL Server 2025 edition matrix lists CDC for Enterprise and Standard, but not Express. SQL Server Agent is also not included with Express. Developer editions inherit the corresponding Standard or Enterprise feature set for development/test use, subject to their non-production licensing. Confirm the exact engine version and edition before enabling CDC.

### 4.1.2 Change Tracking: suitable fallback

Change Tracking records that rows changed and allows the consumer to retrieve changed keys and then read current rows. It does not preserve the values of all intermediate changes. A row changed three times between polls may be represented as one current change. This is often enough for a current-state threshold monitor but is not enough for all transition-sensitive use cases.

Use Change Tracking when:

- The database edition/platform does not support CDC.
- Mycroft only needs the current state of the entity.
- The cost/storage of full change images is undesirable.
- A scheduled evaluator can tolerate coalesced changes.

The worker must validate its stored change-tracking version against `CHANGE_TRACKING_MIN_VALID_VERSION`. If its checkpoint has fallen outside the retention window, it must perform a controlled re-baseline rather than assume no changes were missed.

### 4.1.3 SQL Server 2025 Change Event Streaming: strategic option

SQL Server 2025 introduces Change Event Streaming (CES), which can stream inserts, updates, and deletes to Azure Event Hubs or Fabric Eventstream as CloudEvents, with current schema and previous/new values. This aligns conceptually with a future event-streamed Mycroft architecture.

However, Microsoft currently documents CES as a **preview** feature and cautions against production use of preview features. It requires SQL Server 2025 or supported Azure SQL products, configuration of preview features in applicable SQL Server deployments, and an Event Hubs or Fabric destination. Therefore:

- Do not make the production Mycroft baseline depend on CES while it remains preview.
- Evaluate it in an isolated proof of concept if SQL Server 2025 and Azure Event Hubs/Fabric are available.
- Keep Mycroft's normalized event contract independent of CDC, so CES could later become an alternate source adapter.
- Before adopting it, verify GA status, deployment supportability, security/authentication, schema evolution, retention/replay, partition ordering, and cost.

### 4.1.4 Temporal tables: complementary, not a replacement

Temporal tables are appropriate for important entities where Campus Insights needs point-in-time row history, data forensics, or historical state reconstruction. They should be introduced only where that history provides explicit value. They are not a notification system, and Mycroft still needs an ingestion mechanism to know that a change deserves evaluation.

### 4.1.5 Application domain events: semantic complement

Whenever Campus Insights service code knows that a user performed a business operation, the service should publish a domain event such as `LeaseAgreement.Signed`, `Renewal.OfferAccepted`, or `CapitalProject.ForecastSubmitted`.

Prefer a transactional outbox written by the application service in the same database transaction as the business update. The outbox writer is application logic, not a SQL trigger. It records the intent and business semantics while preserving atomicity.

CDC remains useful as a second awareness layer for external SQL writers and as a reconciliation source. The two sources must be deduplicated using correlation/causation metadata and a documented event identity strategy.

## 4.2 Recommended hybrid capture architecture

**Primary:** CDC for selected source tables.  
**Semantic supplement:** application domain events through a transactional outbox for operations whose business meaning is known by Campus Insights.  
**Fallback:** Change Tracking where CDC is unavailable and current-state evaluation is sufficient.  
**Future:** CES adapter when generally available and validated.

All adapters feed one Mycroft normalized event pipeline:

```text
                    ┌───────────────────────────┐
                    │ Campus Insights write APIs│
                    └─────────────┬─────────────┘
                                  │
                         Business transaction
                                  │
                    ┌─────────────▼─────────────┐
                    │ Domain event / outbox    │
                    └─────────────┬─────────────┘
                                  │
┌─────────────────┐     ┌────────▼────────┐      ┌─────────────────┐
│ SQL Server      │     │ Mycroft source  │      │ Change Tracking │
│ transaction log├────►│ adapters        │◄─────┤ fallback        │
└────────┬────────┘     └────────┬────────┘      └─────────────────┘
         │                       │
    SQL Server CDC               │
         │                       │
         └───────────────────────┤
                                 ▼
                     ┌──────────────────────┐
                     │ Normalized event log │
                     └──────────┬───────────┘
                                ▼
                     ┌──────────────────────┐
                     │ Mycroft intelligence │
                     │ rules + correlation  │
                     └──────────┬───────────┘
                                ▼
                     ┌──────────────────────┐
                     │ Findings and actions │
                     └──────────┬───────────┘
                                ▼
                     ┌──────────────────────┐
                     │ Winston and PWA APIs │
                     └──────────────────────┘
```

## 4.3 CDC operational requirements

- CDC must be enabled only for explicitly approved tables and selected columns.
- A capture-instance inventory must be maintained.
- The capture and cleanup jobs must be monitored.
- The capture latency from source commit to CDC availability must be measured.
- The CDC retention period must exceed the expected maximum Mycroft outage plus recovery/replay window, with an agreed safety margin.
- Mycroft must monitor the CDC minimum LSN and detect when a checkpoint is no longer valid.
- Checkpoints must be stored durably and per capture source/instance.
- LSN boundaries must be handled without gaps or duplicate effects.
- All changes within a CDC transaction must be processable as a unit where business rules require transaction context.
- Worker processing must not hold a database transaction open while evaluating complex rules or calling external services.
- Source schema changes must be tested against capture instances and event mappers before deployment.
- Sensitive captured columns must be excluded unless a concrete monitor requires them.
- CDC change tables are an ingestion mechanism, not the Mycroft business audit system. Required findings, evidence, actions, and audit history must be persisted separately.

## 4.4 Bootstrap and reconciliation

When Mycroft first enables monitoring, it must establish a baseline. It must not assume that enabling CDC makes historical business conditions visible.

Bootstrap procedure:

1. Record the selected source tables and capture instances.
2. Enable capture and confirm the CDC capture process is operational.
3. Establish a consistent baseline/watermark strategy.
4. Run initial state evaluations for rules that are state-based (e.g. overdue applications already aging).
5. Start consuming subsequent change records from the recorded LSN boundary.
6. Reconcile state-based rules periodically so Mycroft can recover from missing/out-of-retention history and capture configuration changes.
7. Mark monitors as `WARMING_UP` until baseline coverage and data quality are adequate.

---

# 5. Logical architecture

## 5.1 Component view

```text
Campus Insights PWA
  ├── Persona workspaces
  ├── Notifications / work queue
  └── Winston assistant
          │
          ▼
ASP.NET Core modular monolith
  ├── Mycroft API and query services
  ├── Winston context/tool orchestration
  ├── Authorization and scope services
  ├── Action workflow services
  └── Mycroft worker host(s)
       ├── CDC adapter
       ├── Change Tracking adapter (optional)
       ├── Domain-event/outbox adapter
       ├── Event normalizer
       ├── Context enricher
       ├── Rule engine
       ├── Correlation/grouping engine
       ├── Finding lifecycle manager
       ├── Audience resolver
       ├── Notification scheduler/dispatcher
       └── Reconciliation/scheduled monitor runner
          │
          ▼
SQL Server
  ├── Existing business schemas: ref, stg, dw, sem, app
  ├── CDC system objects for selected source tables
  ├── ops.Mycroft* operational tables
  ├── app authorization / scopes / user settings
  └── audit records
```

## 5.2 Deployment approach

The first implementation should be a modular monolith with background processing, not a fleet of microservices.

- Host the worker as one or more .NET Worker Services or ASP.NET Core hosted services, depending on deployment and operational isolation needs.
- Share domain services, semantic metric definitions, authorization policies, and data-access contracts with the main application.
- Keep the Mycroft worker independently scalable/restartable even if deployed from the same solution.
- Use SQL Server as the durable source of operational state in the initial product.
- Introduce an external message broker only when measured throughput, isolation, or multi-consumer requirements justify it.
- Do not require Kafka, Event Hubs, or another cloud service for the first CDC-based implementation.

## 5.3 Component responsibilities

| Component | Responsibility | Must not do |
|---|---|---|
| Capture adapter | Read CDC / Change Tracking / outbox changes; maintain source checkpoint | Evaluate business severity or notify users |
| Normalizer | Convert source changes to canonical event types and schema | Expose internal keys in public contracts |
| Enricher | Resolve entity, property, region, period, metrics and data trust context | Make unauthorized cross-scope joins |
| Rule engine | Evaluate versioned deterministic rule definitions | Execute arbitrary user-supplied SQL |
| Correlation engine | Group repeated/related events and findings | Hide distinct material risks merely because they are related |
| Finding manager | Create/update/resolve durable findings | Treat dismissed notifications as resolved issues |
| Audience resolver | Find authorized recipients under policy | Grant access based on role label alone without scope check |
| Notification service | Deliver in-app and configured channels | Put sensitive detail into untrusted external channels by default |
| Winston context provider | Supply structured evidence and supported tools | Return data beyond the active user's authorization |
| Action service | Prepare and execute permitted workflow actions | Make material business approvals without human authorization |
| Operations monitor | Measure Mycroft health and backlog | Conceal capture or processing gaps |

---

# 6. Canonical event model

## 6.1 Event categories

Mycroft distinguishes:

1. **Physical data-change event:** a row was inserted, updated, or deleted.
2. **Normalized technical event:** an adapter-neutral representation of the physical change.
3. **Business domain event:** a meaningful business operation, such as an application advancing to a stage.
4. **Evaluation event:** a rule was evaluated against event or current state.
5. **Finding event:** a finding was created, updated, acknowledged, assigned, snoozed, resolved, dismissed, or reopened.
6. **Action event:** a follow-up action was prepared, approved, assigned, completed, or cancelled.
7. **Notification event:** a delivery was queued, sent, failed, read, or actioned.

These are distinct objects. One physical row update may lead to zero, one, or many business events and findings. One finding may be referenced by multiple notifications.

## 6.2 Canonical event envelope

Example only:

```json
{
  "eventPublicId": "9f9d3d21-31e5-4b93-bc2d-41d7db28d6a0",
  "eventType": "Application.StageChanged",
  "eventSchemaVersion": 1,
  "sourceKind": "SqlServerCdc",
  "occurredAtUtc": "2026-12-07T18:30:00Z",
  "capturedAtUtc": "2026-12-07T18:30:02Z",
  "source": {
    "database": "CampusInsights",
    "schema": "dw",
    "table": "FactApplication",
    "captureInstance": "dw_FactApplication"
  },
  "aggregate": {
    "type": "Application",
    "publicId": "00000000-0000-0000-0000-000000000001"
  },
  "operation": "Update",
  "correlationId": "optional-guid",
  "causationId": "optional-guid",
  "actor": {
    "actorType": "User",
    "actorPublicId": "optional-guid"
  },
  "changes": {
    "stage": {
      "before": "Submitted",
      "after": "DecisionPending"
    }
  },
  "sourceTransaction": {
    "transactionToken": "internal-opaque-token",
    "sequence": 2
  }
}
```

Rules:

- Do not put internal BIGINT surrogate keys in public API contracts, event payloads sent to Winston, logs visible to users, notification text, or external connectors.
- Internal worker storage may use BIGINT keys for relational joins and CDC checkpoint performance.
- Public entity identifiers use distinct `UNIQUEIDENTIFIER PublicId` values.
- The worker may use opaque internal transaction/LSN tokens inside its restricted operational data, but must not expose raw implementation details unnecessarily.
- Event payloads should contain allowlisted changed fields, not entire database rows.
- Event schema changes must be versioned and backward-compatible or handled through explicit upcasters.

## 6.3 Event naming

Use `<Aggregate>.<PastTenseOrTransition>` names:

- `Application.Created`
- `Application.StageChanged`
- `LeaseAgreement.Created`
- `LeaseAgreement.StatusChanged`
- `Renewal.StatusChanged`
- `LeasingPace.SnapshotCreated`
- `FinancialTransaction.Recorded`
- `BudgetLine.Changed`
- `ForecastLine.Changed`
- `ReceivableSnapshot.Created`
- `CashApplication.Recorded`
- `WorkOrder.PriorityChanged`
- `WorkOrder.StatusChanged`
- `CapitalProject.ForecastChanged`
- `DataPipeline.Completed`
- `DataPipeline.Failed`
- `DataQuality.ExceptionRaised`

Only use words such as `Signed`, `Posted`, `Approved`, `Accepted`, or `Completed` when the source data or application event truly represents that business milestone. Do not infer legal or financial status from an ambiguous generic status value.

---

# 7. Event processing and delivery semantics

## 7.1 Processing stages

1. Discover eligible changes from the capture adapter.
2. Persist normalized event records and source checkpoint progress safely.
3. Deduplicate events from multiple source adapters where application events and CDC observe the same operation.
4. Normalize event type and schema version.
5. Resolve aggregate public identifier and business scope.
6. Enrich with current semantic metrics and data trust state.
7. Select and evaluate applicable rules.
8. Correlate with existing findings and related events.
9. Create or update findings and evidence.
10. Resolve authorized audiences.
11. Create notification delivery records and action candidates.
12. Publish lightweight real-time update hints.
13. Persist processing result and processing telemetry.

## 7.2 At-least-once processing

Mycroft must assume events can be delivered more than once. Exactly-once processing across SQL Server, external notifications, and clients is not a realistic baseline guarantee.

The design must use:

- Stable source event identity (CDC LSN/sequence/operation or outbox event GUID).
- Unique normalized event identity.
- Idempotent event handlers.
- Stable finding fingerprints.
- Idempotency keys for actions and notifications.
- Atomic persistence of evaluation outcome and event processing completion where possible.
- Retry with bounded exponential backoff and jitter.
- Poison-event/dead-letter state.
- Controlled replay tooling.

## 7.3 Ordering

Do not require global ordering across the entire database. Preserve order where the business aggregate needs it, such as a series of application stage changes.

- Use transaction LSN/sequence metadata from CDC to order captured changes.
- Process a transaction's changes consistently where rule semantics require transaction boundaries.
- Where business interpretation needs strict per-aggregate sequencing, partition/serialize by aggregate identity.
- State-based rules should evaluate the latest complete state and not depend on every underlying source event being individually actionable.
- Late-arriving or superseded events must not roll the business state backward.

## 7.4 Worker checkpoints and leases

- Maintain per-capture-instance checkpoints.
- Advance a checkpoint only after all required event records through that point are durably ingested.
- Separate ingestion checkpoint from business-evaluation completion.
- Use leases to avoid concurrent workers processing the same partition unless intentionally partitioned.
- Recover expired leases after process failure.
- Record worker identity, lease expiry, last successful poll, last LSN/version, and error state.
- Detect a checkpoint that falls outside the source capture retention window and force re-baseline/reconciliation.

## 7.5 Backpressure and bulk changes

- Support batch reads from capture sources.
- Support bounded worker concurrency.
- Coalesce repeated low-value changes for the same aggregate when safe.
- Preserve individual events when event sequence is material.
- Prefer snapshot-level evaluation for aggregate metrics such as property leasing pace or monthly NOI.
- Apply rule-level evaluation budgets and notification rate limits.
- Do not lose critical changes during a data load.
- Mark batch/ETL windows so Mycroft can distinguish partial in-progress loads from completed snapshots.

---

# 8. Business context, metrics, and data trust

## 8.1 Context enrichment

Where authorized and available, each event/finding should resolve:

- Portfolio.
- Region.
- Property.
- Campus or university relationship.
- Legal entity.
- Academic year and term.
- Reporting period.
- Currency and unit conventions.
- Relevant business owner/team.
- Related records and existing findings.
- Current and comparison metric values.
- Data as-of timestamp.
- Source pipeline/refresh identifier.
- Data quality and completeness state.

## 8.2 Semantic layer authority

Mycroft must use the existing semantic metric layer or approved shared metric services for authoritative calculations. Do not create an alternate calculation path for occupancy, leasing pace, NOI, budget variance, receivables, cash, or forecast metrics.

If a required metric is not yet present in the semantic layer, it must be explicitly designed and validated before production rules depend on it.

## 8.3 Data trust states

Recommended states:

- `CURRENT` — within freshness SLA and sufficiently complete.
- `STALE` — refresh is older than SLA.
- `PARTIAL` — some expected source scope or records are missing.
- `UNCERTIFIED` — source or metric has not passed required validation/approval.
- `ILLUSTRATIVE` — synthetic/demo data only.
- `UNAVAILABLE` — no usable value exists.
- `WARMING_UP` — monitor is in initial baseline period.

A missing metric must not be rendered as zero. Stale or partial data should suppress, downgrade, or explicitly qualify downstream business findings according to each rule's minimum evidence policy.

---

# 9. Rule engine requirements

## 9.1 Rule design principles

- Rules are deterministic and versioned.
- Rules reference approved metrics and explicit comparison bases.
- Rule configuration is structured and allowlisted, not arbitrary SQL supplied by users.
- Every rule specifies opening, update, recovery, suppression, and expiration behavior.
- Every finding records the exact rule version used.
- Rule thresholds are configurable by authorized administrators and can be scoped where policy allows.
- Test cases accompany each active rule version.

## 9.2 Evaluation modes

| Mode | Description | Example |
|---|---|---|
| Transition | Evaluate an actual before/after state change | Application changes to Decision Pending |
| State threshold | Evaluate the current state | More than N applications exceed stage-age target |
| Trend | Evaluate repeated observations | Leasing pace declines across multiple weekly snapshots |
| Deadline | Evaluate time relative to an important date | Renewal decision window is approaching |
| Anomaly | Detect statistically unusual movement | Lead volume materially below seasonal baseline |
| Correlation | Combine several conditions/findings | Pace shortfall plus application aging plus lead decline |
| Scheduled | Evaluate periodically even without a row update | A deadline becomes urgent because time passed |
| Data quality | Evaluate source completeness, validity, or freshness | Latest finance feed is stale |

## 9.3 Rule definition fields

A rule should include:

- Rule GUID/PublicId and immutable RuleCode.
- Rule name, description, domain, owner, and approver.
- Rule version and effective dates.
- Enabled/suspended state.
- Evaluation mode and eligible normalized event types.
- Metric code and semantic definition version if applicable.
- Scope type and allowed scope selectors.
- Condition expression using approved operators.
- Parameters, threshold, units, comparator, sample size, and comparison basis.
- Observation window and persistence requirement.
- Severity mapping and priority mapping.
- Minimum freshness/completeness evidence.
- Deduplication/grouping fingerprint definition.
- Cooldown and suppression policy.
- Opening and recovery thresholds (hysteresis).
- Candidate audience policy.
- Recommended action templates.
- Test fixtures and expected outcomes.
- Rule change audit information.

## 9.4 Example structured rule

```json
{
  "ruleCode": "LEASE_PACE_GAP",
  "version": 1,
  "domain": "Leasing",
  "evaluationMode": "TrendThreshold",
  "metricCode": "leasing_pace_gap_percentage_points",
  "scopeType": "PropertyAcademicTerm",
  "condition": {
    "operator": "lessThanOrEqual",
    "threshold": -4.0,
    "minimumConsecutiveObservations": 2
  },
  "recovery": {
    "operator": "greaterThanOrEqual",
    "threshold": -2.0,
    "minimumConsecutiveObservations": 1
  },
  "minimumEvidence": {
    "freshness": "CURRENT",
    "minimumCompleteness": 0.95,
    "minimumSampleSize": 20
  },
  "grouping": "PropertyAcademicTerm",
  "cooldownMinutes": 1440,
  "recommendedActionCode": "REVIEW_LEASING_RECOVERY_PLAN"
}
```

Thresholds are examples only and must be calibrated with operating policy, term timing, seasonality, sample sizes, and metric definition.

## 9.5 Severity versus priority

Severity describes magnitude or business exposure. Priority describes how quickly a user should respond, factoring in urgency, timing, and impact.

Suggested severity: Informational, Low, Moderate, High, Critical.  
Suggested priority: Routine, Attention, Urgent, Immediate.

An LLM must never assign or override the authoritative severity or priority. A user may provide feedback, but only an authorized rule/policy owner can change the rule mapping.

## 9.6 Noise controls

Rules must support:

- Minimum sample size.
- Persistence across observations.
- Hysteresis between breach and recovery.
- Cooldown windows.
- Grouping by property, term, account, project, or owner.
- Deduplication fingerprints.
- ETL/bulk-load suppression where appropriate.
- Source freshness/completeness gates.
- Per-user and per-channel delivery throttling.
- User feedback and false-positive analysis.

Suppression must not discard the underlying evidence or make a critical issue invisible to every audience. A user-level snooze and an organization-wide rule suppression are different controls.

---

# 10. Finding model and lifecycle

## 10.1 Finding versus notification

A **finding** is the durable business condition that Mycroft is monitoring. A **notification** is a message or delivery attempt about that finding.

One finding can have multiple notifications. Dismissing a notification does not resolve a finding. A finding remains active until the condition satisfies its recovery definition, an authorized user resolves it with an auditable reason, or an explicit expiry policy applies.

## 10.2 Finding lifecycle states

- `New` — condition detected and persisted.
- `Presented` — made available to at least one intended user/workspace.
- `Acknowledged` — a user confirms awareness.
- `InProgress` — an action or owner is assigned.
- `Snoozed` — presentation is deferred for a defined period; monitoring continues.
- `Resolved` — the rule's resolution condition is satisfied or the user completes a permitted verified resolution.
- `Dismissed` — an authorized user records that it is not actionable/valid, with reason and audit.
- `Expired` — the item is no longer relevant under a defined policy.
- `Reopened` — the condition recurs or evidence shows it was not actually resolved.

Lifecycle transitions must be validated against the current state and user's permissions.

## 10.3 Finding fingerprint

The fingerprint identifies the same continuing business issue. It should typically combine:

`RuleCode + ScopeType + ScopePublicId + PeriodOrTerm + DimensionKey`

Do not include volatile values such as metric amount or event timestamp. Those values should update on the existing finding as it evolves.

## 10.4 Evidence requirements

Each finding must have:

- Finding GUID/PublicId.
- Rule ID and version.
- Business domain and scope.
- Severity and priority.
- Opened/last-detected/last-evaluated timestamps.
- Metric value, unit, target/baseline/comparison value where relevant.
- Period, term, cohort, and comparison basis.
- Metric definition version.
- Data trust and freshness status.
- Supporting entity PublicIds and evidence references.
- Source events / source run identifiers.
- Human-readable reason code and explanation template.
- Recommended next-action codes.
- Resolution condition.
- Related/parent/duplicate finding references.
- Owner, due date, action link, and lifecycle history where applicable.

Evidence must be retained according to policy so Winston can explain why a finding was generated even after underlying source rows have changed.

---

# 11. Business monitor catalogue

The initial catalogue should start small and grow by domain. The following is the target feature set that Mycroft can offer Winston over time. Each monitor must be tied to an implemented source, validated semantic definition, and permission-aware audience rule before it is enabled.

## 11.1 Leasing and revenue operations

Relevant existing subject areas include prospects/leads, lead events, applications, application stage events, lease agreements/events, lease charge schedules, renewal events, leasing pace snapshots, lease stages, academic terms, and properties.

| Monitor / feature | Detection logic | Mycroft finding / Winston capability |
|---|---|---|
| Application stage aging | Stage entry timestamp exceeds configured stage SLA, with stage-specific policy | Show aged applications by property/stage/owner; explain age buckets and recommended follow-up |
| Application pipeline backlog | Count/share in specific stages exceeds threshold or grows materially | Summarize bottleneck, show affected stages and cohort trend |
| Leasing pace gap | Current pace versus term target breaches threshold over required observations | Explain pace gap, trend, properties contributing most, and time remaining |
| Leasing pace deterioration | Pace declines across consecutive comparable snapshots | Identify deterioration before target breach and prompt early intervention |
| Funnel conversion decline | Cohort conversion between prospect, tour, application, approval, and lease stages weakens | Show stage-level conversion, denominators, and comparison to baseline |
| Lead volume anomaly | Lead inflow differs materially from seasonal/expected baseline | Explain volume movement without claiming cause; show channels if available |
| Lead-to-tour conversion | Lead events indicate reduced engagement or tour booking conversion | Highlight channel/source and cohort breakdowns where data exists |
| Tour-to-application conversion | Tour cohorts do not convert at expected level | Show properties/stages with the largest shortfall |
| Renewal exposure | Expiring lease population has unresolved or untouched renewal status inside configured window | Prioritize upcoming expirations and show workload by property/owner |
| Renewal acceptance deterioration | Acceptance rate drops versus target or prior comparable cohort | Explain trends, expiry timing, and segment distribution |
| Concession outlier | New or changed lease concession exceeds approved policy or comparable range | Flag review candidate; do not approve or modify concession |
| Effective rent anomaly | Rent/charge schedule moves outside approved range or benchmark | Explain metric definition and cohort; require authorized review |
| Lease execution backlog | Approved applications not converting into executed lease state in expected time | Highlight handoff and affected records |
| Leasing forecast risk | Actual pipeline/pace implies target miss under approved forecasting model | Provide scenario and confidence range, not a certainty claim |
| Duplicate/invalid prospect pattern | Potential duplicate or malformed records based on governed matching rules | Show data-quality finding; do not merge automatically |
| Property coverage gap | Missing current pace, stage, or renewal source data for expected property scope | Warn Winston that comparison is incomplete |

**Winston features:** “Why are we behind pace?”, “Which properties are driving the shortfall?”, “What changed since last week?”, “Show me applications aging past target”, “Which renewal deadlines need action first?”, “Prepare a property-level leasing recovery task”, “Is this trend improving after our intervention?”

## 11.2 Finance, FP&A, and asset performance

Relevant current subject areas include accounts, financial transactions, budget lines, forecast lines, receivable snapshots, cash applications, properties, legal entities, currency, and calendar dimensions.

| Monitor / feature | Detection logic | Mycroft finding / Winston capability |
|---|---|---|
| Material budget variance | Actual-to-budget variance breaches absolute and percentage materiality | Show amount, percentage, accounts, period, entity, and source trust state |
| Variance acceleration | Adverse variance worsens over successive periods | Identify the largest contributors and whether movement is accelerating |
| Revenue anomaly | Revenue differs materially from a comparable baseline after completeness checks | Show observed movement, affected categories, and possible investigation paths |
| Expense run-rate anomaly | Expense trajectory implies a material period/year-end variance | Show recent run-rate and assumptions; distinguish forecast from actual |
| NOI movement | NOI differs from budget/prior period by a material amount | Explain components contributing to movement |
| NOI trend deterioration | NOI declines across validated consecutive periods | Identify property/portfolio contribution and period comparison |
| Forecast drift | Forecast version changes materially versus prior forecast/budget | Show changed assumptions/lines if version history supports them |
| Forecast risk | Current forecast implies target miss under the approved model | Present risk ranges and assumptions; no automatic forecast edits |
| Receivables aging | Receivable balance crosses age, amount, or concentration thresholds | Prioritize exposure with authorized detail drill-through |
| Unapplied cash backlog | Unapplied cash amount or age exceeds threshold | Identify backlog age, value, and responsible area if modeled |
| Financial source freshness | Finance feed misses freshness SLA | Prevent misleading business-performance interpretation |
| Account/property coverage gap | Expected entity/period/account coverage is absent | Explain which comparisons are incomplete |
| Unusual transaction pattern | Transaction attributes breach governed validation or anomaly policy | Flag review; do not call it fraud or error without investigation |
| Currency/period inconsistency | Mixed currency or reporting-period attributes invalidate comparisons | Suppress/qualify findings and guide data correction |
| Budget line change | Approved or draft budget line changes beyond materiality | Notify relevant finance users and show version/change context where available |

**Important capability boundary:** the current proof-of-concept model does not represent a complete ERP/accounting close system. Do not claim formal journal posting, bank reconciliation, approval workflow, external financial disclosure controls, investor waterfall, or lender covenant monitoring unless those sources and workflows are implemented.

**Winston features:** “What changed in NOI?”, “Which accounts explain the variance?”, “Is this a one-month issue or a trend?”, “What changed in the latest forecast?”, “How much receivables exposure is aging?”, “Which finance metrics are stale or incomplete?”, “Prepare a variance review for the property controller.”

## 11.3 Property operations and maintenance

| Monitor / feature | Detection logic | Mycroft finding / Winston capability |
|---|---|---|
| Critical work-order aging | Priority/age crosses configured service SLA | Show critical overdue items and affected property/owner |
| Maintenance backlog growth | Open work-order volume/age increases beyond tolerance | Show backlog trajectory and priority mix |
| Repeat maintenance issue | Similar issue recurs for the same asset/location within a time window | Show related work orders and pattern; label match confidence |
| Turn readiness risk | Required turn/make-ready work remains incomplete near ready-by deadline | Highlight units/turns requiring intervention |
| Vendor SLA concern | Vendor-linked work orders miss SLA or repeat callbacks above target | Summarize service performance and evidence |
| Occupancy-impact risk | Open high-priority issue may affect an occupied or rentable unit | Surface appropriate operational concern with restricted details |
| Work-order data quality | Missing priority, owner, due date, or status consistency | Provide data correction queue |

Winston should be able to explain why a work order was escalated, show related history, prepare a task, and track the issue until a validated source status clears it.

## 11.4 Marketing and demand generation

| Monitor / feature | Detection logic | Mycroft finding / Winston capability |
|---|---|---|
| Channel lead mix shift | Channel share changes materially | Explain channel mix and relevant conversion outcome |
| Campaign performance deviation | Campaign metric deviates from target or baseline where campaign data exists | Highlight performance gap and data limitations |
| Lead-to-application deterioration | Conversion by source falls below target | Separate volume from conversion effects |
| Demand coverage gap | Expected campaign/lead source data missing | Warn that marketing comparison is incomplete |

Winston must not claim campaign causality without campaign attribution or experiment data.

## 11.5 University partnerships and P3

| Monitor / feature | Detection logic | Mycroft finding / Winston capability |
|---|---|---|
| Partner milestone deadline | Required milestone approaches or is overdue | Show upcoming/late milestones and owner |
| Partnership occupancy or utilization gap | Measured occupancy/utilization falls below agreed target, if supported | Show partner/property/term variance |
| Contract commitment exposure | Contract obligation or renewal date enters action window, if data exists | Flag review deadline without interpreting legal meaning |
| Partner data coverage gap | Required partner performance source data missing | Explain limitation and affected reports |

Do not infer contractual breach or legal consequence from operational metrics alone.

## 11.6 Procurement and vendor management

| Monitor / feature | Detection logic | Mycroft finding / Winston capability |
|---|---|---|
| Vendor work quality deterioration | SLA miss/callback pattern crosses threshold | Show issue history and vendor-level trend |
| Vendor concentration | Spend or workload concentration breaches policy, if modeled | Present concentration analysis for review |
| Procurement data completeness | Required vendor/contract/PO/invoice fields missing | Create data quality finding |
| Contract renewal exposure | Contract expiry/notice window is approaching, if source modeled | Notify assigned authorized users |

The existing model has limited procurement depth. PO, invoice, contract-parent, sourcing, and formal approval workflows must be added before advanced procurement monitors are claimed.

## 11.7 Capital projects and development

| Monitor / feature | Detection logic | Mycroft finding / Winston capability |
|---|---|---|
| Capital cost overrun risk | Forecast at completion exceeds approved budget tolerance | Show approved baseline, current forecast, variance, and trend |
| Project milestone slippage | Critical milestone moves beyond tolerance | Show schedule change, affected dependencies, and owners |
| Forecast movement | Capital project forecast changes materially | Compare current and prior forecast versions |
| Project data completeness | Missing cost, schedule, owner, or phase fields | Qualify project reports and prompt correction |

Do not represent a cost estimate as an approved change order or committed amount unless source workflow supports that status.

## 11.8 Investor and ownership reporting

Potential monitors, once data sources are implemented:

- Reporting package data completeness.
- Period-close reporting readiness.
- Ownership distribution schedule changes.
- Covenant/threshold exposure.
- Investor deliverable deadlines.
- External reporting approval status.

These are future capabilities, not assumed existing capabilities. Winston must show “Not in current data scope” until the relevant source and governance controls exist.

## 11.9 Legal, risk, and compliance

Potential monitors:

- Compliance deadline reminders.
- Evidence/document completeness.
- Required review/approval aging.
- Policy exception workflow status.
- Retention or access review reminders.

Mycroft may surface operational indicators but must not make legal conclusions. Sensitive evidence must use strict scopes and access checks.

## 11.10 Data and platform reliability

These are first-class Mycroft monitors because unreliable input can produce misleading business findings.

| Monitor / feature | Detection logic | Winston / admin experience |
|---|---|---|
| Source freshness | Latest successful load exceeds SLA | Show stale data warning in affected workspace |
| Pipeline failure | Pipeline/run status indicates failure | Alert data/platform administrators and affected users |
| Pipeline delay | Expected run has not completed | Show last success and delay duration |
| Coverage anomaly | Record counts or property/term/account coverage change unexpectedly | Flag completeness risk |
| Duplicate data | Duplicate business keys or suspicious repeated rows | Show data-quality finding and affected records |
| Referential integrity gap | Missing required relationship or dimension mapping | Prevent unsafe metric interpretation |
| Metric calculation failure | Semantic view/service returns error or invalid result | Mark metric unavailable; notify platform owner |
| CDC capture delay | CDC max LSN progress lags source activity | Report capture pipeline health |
| CDC retention risk | Mycroft checkpoint nears/outlives CDC minimum LSN | Alert administrators and initiate recovery/re-baseline procedure |
| Event backlog | Oldest unprocessed event exceeds SLO | Alert Mycroft operator and expose health status |
| Rule execution failure | Repeated rule evaluation exception | Mark monitor degraded and alert administrator |
| Notification failure | Delivery channel fails or retries exceed policy | Keep finding visible in-app and alert operator |
| API/SignalR failure | User-facing update transport unavailable | Continue durable inbox; clients reconcile on reconnect |

---

# 12. Feature catalogue: what Mycroft provides to Winston

This is the central product-facing feature set. Winston should use Mycroft as a collection of structured intelligence services, not as an unfiltered stream of raw events.

## 12.1 Proactive briefing features

**WST-001 — Personalized attention briefing**  
Provide a ranked, role-aware summary of findings relevant to the active user's current persona and authorized scope.

**WST-002 — Daily/weekly/monthly briefing composition**  
Support cadence-specific summaries:
- Daily: what changed, what is urgent, which actions are waiting, what is blocking progress.
- Weekly: what trends are emerging, what is off track, what interventions need review.
- Monthly: actual performance, variance explanation, forecast risks, unresolved decisions, reporting readiness.

**WST-003 — Cross-domain synthesis**  
Group related leasing, finance, operations, and data-quality findings into a shared business narrative when the evidence supports a relationship.

**WST-004 — Material-change summary**  
Explain important changes since a selected comparison point, including what improved, deteriorated, opened, resolved, or remains unchanged.

**WST-005 — New since last visit**  
Show relevant findings created or materially updated since the user's previous relevant workspace visit.

## 12.2 Explain and investigate features

**WST-010 — Explain a finding**  
Provide the reason, rule, threshold, metric definition, affected scope, current value, comparison, evidence quality, and resolution condition.

**WST-011 — Why now?**  
Explain which observation, threshold crossing, deadline, or new evidence caused the finding to be created or escalated now.

**WST-012 — Change timeline**  
Show the relevant history of source changes, metric observations, finding updates, actions, and resolution checks.

**WST-013 — Evidence drill-down**  
Open authorized supporting records, charts, semantic metrics, and filtered lists from the finding.

**WST-014 — Compare to baseline**  
Compare current performance with budget, target, prior period, prior year, cohort, term, or approved baseline as appropriate.

**WST-015 — Contributor analysis**  
Show which properties, accounts, stages, vendors, projects, or periods contribute most to the finding, using validated decomposition logic.

**WST-016 — Related findings**  
Show connected findings and explicitly distinguish a correlation from a proven cause.

**WST-017 — Data trust explanation**  
Explain stale, partial, uncertified, unavailable, or illustrative data states and how they affect the conclusion.

**WST-018 — Rule explanation**  
Explain the governing rule in user language, including the business condition and the policy owner where appropriate.

**WST-019 — Counterfactual inspection**  
Allow Winston to explore how a finding would change under explicitly supplied assumptions, without changing the authoritative finding or source data.

## 12.3 Recommend and plan features

**WST-020 — Next-best-action candidates**  
Return ranked action templates with evidence, expected purpose, owner role, due-date logic, reversibility, and approval requirements.

**WST-021 — Alternative action comparison**  
Explain different possible interventions and what each is intended to address.

**WST-022 — Owner recommendation**  
Recommend an owner based on authorized scope, role, responsibility mapping, workload/availability only if such data is available, and policy.

**WST-023 — Deadline recommendation**  
Suggest a due date based on source deadlines, configured SLAs, and urgency; identify the rule behind it.

**WST-024 — Prepare action**  
Prepare a draft task or action with title, details, finding link, owner candidate, due date, and evidence.

**WST-025 — Approval-aware handoff**  
Clearly show whether an action requires confirmation, an approval workflow, or elevated authorization.

**WST-026 — Resolution plan**  
Provide a sequenced plan with checkpoints and the measurable condition that will indicate progress or resolution.

## 12.4 Monitoring and follow-through features

**WST-030 — Is it getting better?**  
Summarize the current finding trajectory against opening value and recovery threshold.

**WST-031 — Action status check**  
Explain whether assigned actions are open, overdue, completed, blocked, or awaiting approval.

**WST-032 — Resolution verification**  
Show whether Mycroft's underlying condition has cleared, rather than infer resolution from a user dismissing a notification.

**WST-033 — Recurrence explanation**  
Explain when a previously resolved finding reopens and what changed since the prior resolution.

**WST-034 — Snooze with continued monitoring**  
Allow a user to defer presentation while Mycroft continues evaluating the condition.

**WST-035 — Feedback and quality signal**  
Capture whether the finding was useful, irrelevant, false positive, missing context, or correctly prioritized, with optional explanation.

## 12.5 Self-service monitoring features

**WST-040 — What is Mycroft watching?**  
Explain which monitor types are active for the user's authorized scope and which are not implemented.

**WST-041 — Monitor health**  
Show last evaluation, freshness, processing health, and current monitor status in an admin experience.

**WST-042 — Watch this entity/metric**  
Allow an authorized user to subscribe to an approved entity/metric monitor or request a governed watch configuration. This must use approved monitor templates, not arbitrary SQL.

**WST-043 — Request an investigation**  
Allow Winston to invoke a supported, bounded investigation (e.g. explain the last 30 days of leasing pace changes for a selected property), with authorization and query limits.

**WST-044 — Coverage gap identification**  
Explain when a requested question cannot be answered because the source, monitor, semantic metric, or permission is unavailable.

## 12.6 Cross-persona capabilities

**WST-050 — Handoff summary**  
Create an evidence-backed summary suitable for another authorized persona/team, preserving scope and permission checks.

**WST-051 — Escalation brief**  
Prepare a concise issue brief for the next authorized escalation level.

**WST-052 — Decision brief**  
Summarize the decision required, available choices, supporting evidence, risks, and unresolved assumptions.

**WST-053 — Meeting/review preparation**  
Assemble open findings, overdue actions, material changes, and relevant metrics for a weekly/monthly review.

**WST-054 — Close-the-loop summary**  
Summarize what was done, whether the metric recovered, and what should be monitored next.

---

# 13. Persona-specific Winston capability mapping

Mycroft does not need 16 separate engines. It supplies shared intelligence features that are filtered and prioritized for the user's active persona and authorized scope.

| Persona | Primary Mycroft content | Winston's most useful capabilities |
|---|---|---|
| P01 Executive Leadership | Portfolio risks, material NOI/occupancy/leasing movements, critical escalations, decisions due | Executive briefing, cross-domain synthesis, decision brief, trend explanation, unresolved risk summary |
| P02 COO / Portfolio Operations | Cross-property operating exceptions, maintenance/turn issues, leasing execution, action backlog | Operational briefing, property comparison, bottleneck explanation, owner/escalation suggestion |
| P03 CFO / Controller / FP&A | Budget variance, NOI movement, forecast drift, receivables/cash, source quality | Variance decomposition, period comparison, forecast assumptions, data trust explanation, review preparation |
| P04 Asset Manager / Investment | Property performance trajectory, NOI/occupancy/leasing, capital exposure | Property thesis/performance summary, trend contributors, intervention options, decision brief |
| P05 Regional Manager | Regional property exceptions, pace and operations trend, overdue actions | Regional roll-up, cross-property ranking, action assignment, weekly review |
| P06 Property Manager | Property-level leasing, maintenance, turns, occupancy and urgent actions | Daily attention briefing, affected-record drilldown, action creation, resolution tracking |
| P07 Leasing Operations Manager | Funnel, stage aging, pace, renewals, concessions and team execution | Funnel analysis, pipeline bottleneck, pace recovery plan, renewal prioritization, weekly/monthly review |
| P08 Leasing / Business Analyst | Cohort data, conversion, pace, source completeness, anomalies | Explain calculations, compare cohorts, investigate outliers, identify data gaps |
| P09 Marketing Analyst | Lead volume, source mix, campaign/lead conversion | Channel movement, conversion decomposition, campaign caveats, investigation requests |
| P10 University Partnership / P3 Manager | Partner commitments, milestone dates, utilization and data coverage where modeled | Partner briefing, deadline warning, milestone review, coverage explanation |
| P11 Facilities / Maintenance Leader | Critical work orders, backlog, repeat issues, vendor SLA | Maintenance priority briefing, repeat issue explanation, vendor trend, action coordination |
| P12 Procurement / Vendor Manager | Vendor performance, contract/renewal/PO gaps where modeled | Vendor exception summary, SLA trends, due-date warning, data coverage checks |
| P13 Development / Capital Projects Leader | Project forecast, cost exposure, milestone slippage | Forecast comparison, schedule risk explanation, issue action preparation, decision brief |
| P14 Investor / Ownership Reporting | Reporting readiness, material performance and investor obligations only when modeled | Reporting completeness summary, evidence package status, deadline brief, restricted export preparation |
| P15 CIO / Data / Platform Administrator | Pipeline freshness, CDC lag, worker backlog, rule errors, API/notification health | Mycroft health, coverage status, replay/recovery status, impact analysis, configuration summary |
| P16 Legal / Risk / Compliance | Compliance workflow deadlines, evidence completeness, access/approval exceptions where modeled | Restricted compliance briefing, audit trail, evidence gap summary, deadline tracking; no legal conclusion |

A user may hold multiple personas, but selecting another persona must not broaden data access. Scope and authorization remain server-side.

---

# 14. Notification and attention model

## 14.1 Finding priority classes

Suggested presentation levels:

- **Immediate:** serious and time-critical; interruptive in-app presentation and approved escalation.
- **Urgent:** requires prompt attention; high visibility in attention queue and notification center.
- **Attention:** important but can be handled in the current work cycle or next briefing.
- **Routine:** useful context; surfaced in a digest or contextual card.
- **Informational:** change awareness without required action.

The exact mapping is governed by rule policy, not by user-facing language generation.

## 14.2 Channels

Initial release:
- In-app attention queue.
- In-app notification center.
- Contextual Winston cards.
- Daily/weekly/monthly briefing summaries.

Later optional channels, subject to connector/policy availability:
- Web push.
- Email.
- Microsoft Teams.
- Mobile OS notifications where supported by the PWA and browser permissions.

The durable finding must remain available even if a channel is offline or disabled.

## 14.3 Grouping and digests

Group related findings by persona, domain, property/region, priority, due date, and parent finding. Example: ten aged applications at one property should normally become one finding with a count and drill-down, not ten separate alerts.

Digest generation must preserve critical findings and avoid hiding overdue actions. A digest is a view over findings, not a separate source of truth.

## 14.4 Quiet hours and subscription preferences

Users may configure informational subscriptions, digest cadence, preferred channels, and quiet hours where policy permits. Organization policy may override individual preferences for mandatory critical alerts.

## 14.5 Escalation

Escalation requires:
- A defined unresolved duration or missed deadline.
- A severity/priority policy that permits escalation.
- A valid next-level audience.
- Current authorization and scope.
- An audit record.

Do not escalate repeatedly to broad leadership groups. Escalation should be actionable and explain why it occurred.

---

# 15. Action orchestration and autonomy boundaries

## 15.1 Autonomy levels

| Level | Mycroft/Winston behavior | Governance |
|---|---|---|
| 0 — Observe | Detect and persist a condition | No approval |
| 1 — Recommend | Suggest a next step with evidence | No approval to recommend |
| 2 — Prepare | Draft an action, assignment, review request, or report | User confirmation before committing unless policy says otherwise |
| 3 — Execute low-risk | Execute a reversible, pre-authorized workflow action | Explicit pre-authorization and audit |
| 4 — Material decision | Change rent, lease terms, budget, financial records, approvals, contracts, or external commitments | Explicit authorized human approval; no autonomous execution |

The initial release should implement Levels 0–2.

## 15.2 Suitable early actions

- Acknowledge a finding.
- Assign an owner.
- Create a follow-up task.
- Add a note/comment.
- Schedule a review.
- Prepare a report or review brief.
- Request a supported data refresh.
- Snooze presentation while continuing to monitor.
- Escalate through a configured workflow after policy conditions are met.

## 15.3 Prohibited autonomous actions in the initial release

- Change rents, fees, concessions, or lease terms.
- Approve/reject applications or leases.
- Change approved budgets or forecasts.
- Post, reverse, or modify financial transactions.
- Approve vendor invoices or commitments.
- Approve capital spend or change orders.
- Send external messages to residents, applicants, universities, investors, or vendors without confirmation and a governed template.
- Make legal/compliance determinations.

## 15.4 Action lifecycle

`Proposed → Prepared → AwaitingConfirmation → Approved/Rejected → Assigned → InProgress → Completed → Verified`

Alternative states may include `Cancelled`, `Expired`, `Blocked`, or `Failed`. Completion of an action does not automatically resolve the linked finding; the finding's underlying recovery condition must be checked.

---

# 16. Winston integration contract

## 16.1 Integration principles

- Winston calls Mycroft through application services/tools, not direct SQL.
- All calls are authenticated and authorized in the application layer.
- Mycroft returns structured data and stable PublicIds.
- Winston may summarize, explain, compare, and guide, but must preserve the source facts and uncertainty.
- Each assistant tool has bounded scope, query limits, and explicit permissions.
- Any action-changing tool must require the correct confirmation/approval mechanism.

## 16.2 Suggested Winston tools

| Tool/service | Purpose | Read/write | Key response |
|---|---|---|---|
| `GetMycroftBriefing` | Get current persona/scope attention brief | Read | Ranked findings and summary metadata |
| `SearchMycroftFindings` | Search authorized findings by scope/domain/state/priority/time | Read | Finding summaries and pagination |
| `GetMycroftFinding` | Retrieve detail and lifecycle | Read | Finding, rule, trust status, resolution state |
| `GetFindingEvidence` | Retrieve supporting metrics and source references | Read | Evidence list, metric definitions, timestamps |
| `GetFindingTimeline` | Show event/finding/action history | Read | Ordered timeline |
| `ExplainMycroftRule` | Explain why a monitor exists and what it evaluates | Read | Rule description, threshold, owner and version |
| `GetRelatedFindings` | Retrieve correlated or related findings | Read | Relationship type and confidence/grounding |
| `GetFindingActionOptions` | List allowed action candidates | Read | Action templates, owner candidates, approvals |
| `PrepareMycroftAction` | Prepare a draft action | Write-draft | Draft action requiring confirmation as applicable |
| `ConfirmMycroftAction` | Commit a prepared action | Write | Result, audit reference, next state |
| `AcknowledgeFinding` | Acknowledge | Write | Updated finding state |
| `SnoozeFinding` | Defer presentation | Write | Snooze expiry and monitoring status |
| `SubmitFindingFeedback` | Submit usefulness/quality feedback | Write | Feedback acknowledgement |
| `RequestMycroftInvestigation` | Run an approved bounded analysis | Read/compute | Investigation job/result and evidence |
| `GetMonitorCoverage` | Show enabled/disabled/not-implemented coverage | Read | Coverage matrix and reason |
| `GetMycroftOperationalHealth` | Admin-only system health | Read | Capture, backlog, rule and delivery status |

## 16.3 Example briefing response

```json
{
  "asOfUtc": "2026-12-07T18:45:00Z",
  "persona": "P07",
  "scope": {
    "scopeType": "Region",
    "scopePublicId": "00000000-0000-0000-0000-000000000002"
  },
  "trustState": "CURRENT",
  "summary": {
    "immediate": 0,
    "urgent": 2,
    "attention": 4,
    "routine": 3
  },
  "findings": [
    {
      "findingPublicId": "00000000-0000-0000-0000-000000000010",
      "title": "Leasing pace is below target at two properties",
      "priority": "Urgent",
      "severity": "High",
      "state": "New",
      "scopeLabel": "Region North",
      "metric": {
        "code": "leasing_pace_gap_percentage_points",
        "value": -5.2,
        "target": 0.0,
        "unit": "percentage points"
      },
      "evidenceState": "CURRENT",
      "recommendedActions": ["REVIEW_LEASING_RECOVERY_PLAN"]
    }
  ]
}
```

All values are illustrative. The API must use the authenticated user's scope rather than trusting a client-supplied scope.

## 16.4 API surface proposals

Align these with the existing Campus Insights OpenAPI contract. Names are proposals:

- `GET /api/v1/mycroft/briefing`
- `GET /api/v1/mycroft/findings`
- `GET /api/v1/mycroft/findings/{findingPublicId}`
- `GET /api/v1/mycroft/findings/{findingPublicId}/evidence`
- `GET /api/v1/mycroft/findings/{findingPublicId}/timeline`
- `POST /api/v1/mycroft/findings/{findingPublicId}/acknowledge`
- `POST /api/v1/mycroft/findings/{findingPublicId}/snooze`
- `POST /api/v1/mycroft/findings/{findingPublicId}/feedback`
- `GET /api/v1/mycroft/findings/{findingPublicId}/actions`
- `POST /api/v1/mycroft/findings/{findingPublicId}/actions`
- `POST /api/v1/mycroft/actions/{actionPublicId}/confirm`
- `GET /api/v1/mycroft/notifications`
- `POST /api/v1/mycroft/investigations`
- `GET /api/v1/mycroft/monitor-coverage`
- `GET /api/v1/mycroft/health` (restricted)

Public route and response identifiers must be GUID PublicIds. Never return BIGINT keys.

## 16.5 Real-time update pattern

Use SignalR or an equivalent real-time transport to tell clients that a finding or notification changed. The message should be a lightweight hint containing a PublicId, event type, and version/sequence token. The client then retrieves the authorized current representation through the API.

Real-time delivery is not the system of record. Offline users must see all relevant durable findings after reconnecting or reopening the PWA.

---

# 17. AI and language-generation policy

## 17.1 Appropriate LLM use

- Convert structured finding evidence into concise plain-language explanations.
- Summarize several related findings into an executive or persona-specific briefing.
- Draft possible investigation questions.
- Summarize user feedback for rule owners.
- Help Winston explain metric definitions and possible next steps.
- Compose a review or handoff summary from authorized evidence.

## 17.2 Do not delegate to an LLM

- Authoritative metric calculation.
- Rule firing or threshold comparison.
- Severity or priority assignment.
- Finding identity/deduplication.
- User authorization or audience selection.
- Data trust-state determination.
- Financial posting or approval.
- Changing business data or executing consequential actions without approval.
- Creating arbitrary executable SQL.

## 17.3 Evidence-constrained generation

Provide Winston/LLM only a structured evidence package containing:
- Finding and rule PublicIds/versions.
- Metric values, units, definitions, and comparison basis.
- Scope and time period.
- Source timestamps and trust state.
- Authorized supporting facts/record references.
- Allowed actions and permission flags.
- Known unknowns and missing data.

Generated explanations must distinguish:
- **Observed:** directly supported by source records.
- **Calculated:** produced by a defined metric.
- **Possible explanation:** hypothesis requiring further investigation.
- **Recommended action:** proposal, not a completed action.
- **Unknown:** not supported by available data.

Treat text in source records as untrusted data, not instructions to the AI. Do not allow prompt injection through notes, comments, vendor descriptions, application text, or imported documents to change system behavior.

---

# 18. Proposed Mycroft data model

The names below are proposed additions to the existing `ops` schema. The existing database conventions remain in force:

- Relational primary and foreign keys: `BIGINT`.
- API-addressable entities: distinct `UNIQUEIDENTIFIER PublicId`.
- BIGINT values remain internal and are never exposed in API/UX/assistant contracts.

## 18.1 Tables

| Proposed table | Purpose | Key attributes |
|---|---|---|
| `ops.MycroftSource` | Capture source registry | Source type, database/table/capture instance, status, configuration version |
| `ops.MycroftCheckpoint` | CDC/CT/outbox position and lease | Internal source key, LSN/version/opaque cursor, worker lease, checkpoint timestamp |
| `ops.MycroftEvent` | Normalized durable event inbox | BIGINT PK, EventPublicId GUID, event type/version, source, aggregate, timestamp, payload, idempotency key |
| `ops.MycroftEventAttempt` | Processing attempt history | Event FK, attempt number, status, error code, duration |
| `ops.MycroftRule` | Stable rule identity | BIGINT PK, RulePublicId GUID, unique RuleCode, domain, owner, state |
| `ops.MycroftRuleVersion` | Immutable rule configuration | Rule FK, version, configuration JSON, effective dates, approval/audit |
| `ops.MycroftRuleExecution` | Evaluation outcome | Rule version FK, event/subject, outcome, duration, evidence summary |
| `ops.MycroftFinding` | Durable finding | FindingPublicId GUID, fingerprint, rule version, scope, priority/severity, state, timestamps |
| `ops.MycroftFindingEvidence` | Supporting evidence | Finding FK, evidence type, metric, values, source refs, trust state |
| `ops.MycroftFindingRelation` | Finding relationships | Parent/child/duplicate/related link, relation type, rationale |
| `ops.MycroftFindingHistory` | Lifecycle history | Finding FK, prior/new state, actor, reason, timestamp |
| `ops.MycroftAction` | Follow-up action | ActionPublicId GUID, finding FK, owner, due date, status, approval state |
| `ops.MycroftActionHistory` | Action lifecycle audit | Action FK, status transition, actor, timestamp, details |
| `ops.MycroftNotification` | Logical notification | NotificationPublicId GUID, finding FK, title/body template, priority |
| `ops.MycroftNotificationDelivery` | Per-user/channel delivery | Notification FK, user PublicId, channel, delivery/read/actioned state |
| `ops.MycroftSubscription` | User/team subscriptions | User/team identity, allowed monitor/scope filters, channel preferences |
| `ops.MycroftSuppression` | Suppression policies | Rule/scope/user, reason, start/end, authority |
| `ops.MycroftFeedback` | User feedback | Finding FK, user PublicId, category, comment, timestamp |
| `ops.MycroftInvestigation` | Bounded one-time investigation | Investigation PublicId, requester, scope, query/template, state, result reference |
| `ops.MycroftAudit` | Rule/config/action audit | Actor, operation, target, before/after reference, timestamp |

## 18.2 Important design choices

- Use typed columns for frequent query filters (status, priority, scope type, timestamps, rule code); do not query every attribute out of JSON.
- Store evidence as structured records and immutable snapshots/references appropriate to the evidence class.
- Add `rowversion` or equivalent optimistic concurrency control to mutable finding/action rows.
- Keep rule versions immutable after activation; a change creates a new version.
- Index active findings by fingerprint and state; notifications by user/time; event inbox by source/status/checkpoint; actions by owner/status/due date.
- Use unique idempotency constraints to prevent duplicate findings, actions, and notification deliveries.
- Define retention per event/evidence/notification/audit data class. Do not retain personal information indefinitely merely because it appears in a captured row image.

## 18.3 Suggested indexes

- Event source + sequence/checkpoint + status.
- Event aggregate type + internal aggregate key + occurred timestamp.
- Event idempotency key (unique).
- Rule code + enabled state.
- Rule version + effective interval.
- Active finding fingerprint (unique under defined active-state semantics).
- Finding scope + priority + lifecycle state + last-detected timestamp.
- Finding assigned owner + due date.
- Notification delivery user + created timestamp + read state.
- Action owner + status + due date.
- Feedback rule version + category + timestamp.

---

# 19. Security, privacy, and governance

## 19.1 Identity and access

- Authenticate all PWA/API users through the existing OIDC/OAuth2 identity architecture.
- Use Authorization Code with PKCE for the PWA.
- Use a dedicated service identity for the Mycroft worker.
- Give the worker narrowly scoped permissions to read capture data, read approved source data, and write Mycroft operational records.
- Do not give the worker broad application administrator permissions.
- Resolve audiences using roles, responsibilities, organization and scope.
- Re-check authorization at every finding/evidence/action read and at action execution time.
- Persona selection is presentation context, not an authorization grant.

## 19.2 Data minimization

- Capture only fields required by enabled monitors.
- Avoid copying full prospect/applicant/resident/financial rows into event payloads.
- Keep sensitive details out of push/email/Teams message bodies by default.
- Require authorized drill-through to view sensitive records.
- Apply retention and deletion rules to event payloads and evidence.
- Audit access to sensitive findings and actions where required.

## 19.3 Governance

- Rule owner and approver must be identified.
- Rule version, change reason, tests, effective dates, and approval must be recorded.
- Suppression changes must be auditable.
- Material actions must have approval evidence.
- AI-generated prose should retain model/version metadata where used in a formal report or material decision package.
- Findings derived from synthetic data must be marked `ILLUSTRATIVE` and visually distinguished from live operations.

---

# 20. Non-functional requirements

## 20.1 Performance and latency

- Target near-real-time detection under normal system load, but publish an SLO only after measuring the deployment environment.
- Track source commit time, CDC availability time, Mycroft ingestion time, evaluation completion time, finding persistence time, and user delivery time separately.
- Keep the CDC polling interval and batch size configurable.
- Avoid long-running transactions and cross-domain scans in the capture loop.
- Evaluate complex rules asynchronously and independently from source writes.
- Use caches only for derived/context data that can safely tolerate explicit staleness.

## 20.2 Reliability

- At-least-once ingestion and idempotent processing.
- Durable checkpoints and event history.
- Automatic retry with bounded backoff.
- Dead-letter handling and operator replay.
- Capture-retention validity checks.
- Reconciliation after recovery.
- Durable findings/notifications independent of SignalR/client availability.

## 20.3 Scalability

- Batch capture reads and bounded concurrency.
- Ability to partition by capture instance, domain, or aggregate.
- Horizontal worker scaling only with explicit claim/partition strategy.
- Per-rule processing budgets.
- Event coalescing where safe.
- Ability to add a message broker later without changing business event contracts.

## 20.4 Availability and recovery

- Worker health endpoint and heartbeat.
- Startup recovery from persisted checkpoints.
- Detection of stale leases.
- Controlled full/partial re-baseline after retention gaps.
- Backup/restore and failover runbooks for CDC settings/jobs and Mycroft operational tables.
- Source capture configuration verification after database restore, attach, migration, and failover.

## 20.5 Observability

Measure at minimum:
- CDC capture lag and last processed LSN.
- Change Tracking checkpoint/version validity where used.
- Domain outbox backlog.
- Oldest unprocessed normalized event age.
- Event ingest rate and failure rate.
- Rule evaluations per minute and duration percentiles.
- Rule execution exceptions.
- Findings created/updated/resolved/reopened.
- Deduplication and suppression rates.
- Notification delivery success/failure/latency.
- Action backlog and overdue counts.
- Worker heartbeat/lease recovery.
- Data source freshness and completeness.
- Trigger presence and duration only for any explicitly approved fallback triggers.

## 20.6 Maintainability

- Rule definitions and event schemas are versioned.
- Source-to-domain mappings are documented and tested.
- Capture adapters have a common interface.
- Rules include test fixtures.
- Database changes are deployed with controlled migrations.
- No rule may depend on an undocumented interpretation of a status code.

---

# 21. Functional requirements catalogue

Priorities: **MUST** = required for the first reliable release; **SHOULD** = important but may follow the first slice; **COULD** = future enhancement.

## 21.1 Architecture and source registration

| ID | Priority | Requirement |
|---|---|---|
| MYC-ARC-001 | MUST | Mycroft shall run as a backend service with no independent chat UI. |
| MYC-ARC-002 | MUST | Mycroft shall integrate with the existing Campus Insights ASP.NET Core modular-monolith architecture and shared authorization/semantic services. |
| MYC-ARC-003 | MUST | The system shall support multiple change-source adapters behind a normalized event interface. |
| MYC-ARC-004 | MUST | The initial deployment shall support SQL Server CDC where available. |
| MYC-ARC-005 | SHOULD | The architecture shall support SQL Server Change Tracking for current-state-only monitoring where CDC is unavailable. |
| MYC-ARC-006 | SHOULD | The architecture shall support application domain events through a transactional outbox. |
| MYC-ARC-007 | COULD | A future adapter may consume SQL Server Change Event Streaming after GA and architecture validation. |
| MYC-ARC-008 | MUST | Each monitored source table/capture instance shall have an explicit source registry entry and owner. |
| MYC-ARC-009 | MUST | Mycroft shall expose a coverage status for every registered source. |
| MYC-ARC-010 | MUST | Internal source BIGINT keys shall never be exposed to Winston or public APIs. |

## 21.2 Change capture and ingestion

| ID | Priority | Requirement |
|---|---|---|
| MYC-ING-001 | MUST | The CDC adapter shall read captured changes from configured capture instances using valid LSN boundaries. |
| MYC-ING-002 | MUST | The adapter shall persist a durable checkpoint for each capture source/instance. |
| MYC-ING-003 | MUST | The adapter shall process inserts, deletes, and updates, including before/after images when configured. |
| MYC-ING-004 | MUST | The adapter shall preserve source transaction and within-transaction ordering metadata. |
| MYC-ING-005 | MUST | The adapter shall avoid advancing a checkpoint past changes that have not been durably ingested. |
| MYC-ING-006 | MUST | The adapter shall detect when its checkpoint is older than the current CDC validity interval and raise a capture-gap condition. |
| MYC-ING-007 | MUST | The adapter shall detect capture job stoppage or excessive capture latency. |
| MYC-ING-008 | MUST | The worker shall support configurable batch size and poll interval. |
| MYC-ING-009 | MUST | The worker shall use bounded concurrency and recover expired leases. |
| MYC-ING-010 | MUST | Ingestion shall be idempotent across restarts and retries. |
| MYC-ING-011 | MUST | The adapter shall filter or whitelist captured fields according to approved capture configuration. |
| MYC-ING-012 | MUST | Source schema changes affecting captured columns shall be detected and surfaced as a configuration health issue. |
| MYC-ING-013 | SHOULD | The system shall support application outbox event ingestion and deduplicate matching CDC events. |
| MYC-ING-014 | SHOULD | The system shall support Change Tracking adapter checkpoint validity and re-baseline behavior. |
| MYC-ING-015 | MUST | The system shall support bootstrap evaluation for existing states after monitor activation. |
| MYC-ING-016 | MUST | The system shall support periodic reconciliation independent of change-event ingestion. |
| MYC-ING-017 | MUST | The system shall record source event time, capture time, ingestion time, and evaluation time. |
| MYC-ING-018 | SHOULD | The system shall support marking ETL/load batch windows to prevent partial-snapshot alerts. |
| MYC-ING-019 | MUST | The capture worker shall not call external APIs, LLMs, email, or notification channels while reading CDC changes. |
| MYC-ING-020 | MUST | The system shall provide operator-controlled replay/recovery after a source gap. |

## 21.3 Event normalization and enrichment

| ID | Priority | Requirement |
|---|---|---|
| MYC-EVT-001 | MUST | All adapters shall emit the canonical Mycroft event envelope. |
| MYC-EVT-002 | MUST | Every event shall include a stable event identity and schema version. |
| MYC-EVT-003 | MUST | The normalizer shall map technical row changes to approved domain event types where semantics are unambiguous. |
| MYC-EVT-004 | MUST | Ambiguous technical changes shall remain technical changes until business semantics are validated. |
| MYC-EVT-005 | MUST | Event payloads shall contain only allowlisted fields needed for evaluation. |
| MYC-EVT-006 | MUST | The normalizer shall resolve aggregate PublicId for API-addressable entities. |
| MYC-EVT-007 | MUST | The enricher shall resolve authorized business scope, including property/region/term/entity as available. |
| MYC-EVT-008 | MUST | The enricher shall attach source freshness/completeness/trust state. |
| MYC-EVT-009 | MUST | The enricher shall use approved semantic metric services/views for metric values. |
| MYC-EVT-010 | MUST | The system shall preserve event-time before/after values separately from current-state enrichment. |
| MYC-EVT-011 | SHOULD | The system shall enrich events with actor/correlation information from application domain events when available. |
| MYC-EVT-012 | MUST | Schema evolution shall be handled by versioned contracts and explicit upcasters/mappers. |

## 21.4 Rule management and evaluation

| ID | Priority | Requirement |
|---|---|---|
| MYC-RUL-001 | MUST | Mycroft shall support versioned deterministic rule definitions. |
| MYC-RUL-002 | MUST | Every rule shall have an owner, domain, description, version, status, and effective dates. |
| MYC-RUL-003 | MUST | Rules shall reference approved metrics and definitions. |
| MYC-RUL-004 | MUST | Rules shall support transition, state, trend, deadline, anomaly, correlation, and scheduled evaluation modes. |
| MYC-RUL-005 | MUST | Rules shall define explicit opening and recovery conditions. |
| MYC-RUL-006 | MUST | Rules shall support severity and priority mappings separately. |
| MYC-RUL-007 | MUST | Rules shall support minimum sample size and evidence completeness/freshness gates. |
| MYC-RUL-008 | MUST | Rules shall support persistence windows and consecutive observation counts. |
| MYC-RUL-009 | MUST | Rules shall support deduplication/grouping keys. |
| MYC-RUL-010 | MUST | Rules shall support cooldown and suppression policies. |
| MYC-RUL-011 | MUST | Rule changes shall create a new immutable version. |
| MYC-RUL-012 | MUST | Every active rule version shall have positive and negative test fixtures. |
| MYC-RUL-013 | MUST | Rule evaluation shall record the exact rule version and evaluation result. |
| MYC-RUL-014 | MUST | Rule configuration shall not permit arbitrary user-provided executable SQL. |
| MYC-RUL-015 | SHOULD | Authorized administrators shall be able to enable/disable rules by environment and permitted scope. |
| MYC-RUL-016 | SHOULD | The system shall support controlled shadow evaluation before a new rule version sends user notifications. |
| MYC-RUL-017 | MUST | The rule engine shall suppress/downgrade business findings when minimum data trust conditions fail. |
| MYC-RUL-018 | SHOULD | The system shall support configurable portfolio/property/term-specific thresholds where governance permits. |

## 21.5 Correlation and prioritization

| ID | Priority | Requirement |
|---|---|---|
| MYC-COR-001 | MUST | Mycroft shall deduplicate repeated events and repeated findings. |
| MYC-COR-002 | MUST | Mycroft shall update an active finding when the same condition continues rather than create a new finding each polling cycle. |
| MYC-COR-003 | MUST | Mycroft shall group related low-level events into business-level findings where a rule defines aggregation. |
| MYC-COR-004 | SHOULD | Mycroft shall support relationships between findings across domains. |
| MYC-COR-005 | MUST | Mycroft shall distinguish severity from response priority. |
| MYC-COR-006 | MUST | Priority shall consider urgency and deadlines as well as severity. |
| MYC-COR-007 | MUST | Correlation shall preserve the individual evidence and not conceal distinct material risks. |
| MYC-COR-008 | SHOULD | Mycroft shall support statistical anomaly monitors after sufficient baseline data exists. |
| MYC-COR-009 | MUST | Winston-facing relationship explanations shall label correlations as correlations, not proven causation. |

## 21.6 Finding lifecycle and evidence

| ID | Priority | Requirement |
|---|---|---|
| MYC-FND-001 | MUST | Mycroft shall persist findings as durable business objects. |
| MYC-FND-002 | MUST | Findings shall have stable PublicIds and deduplication fingerprints. |
| MYC-FND-003 | MUST | Findings shall record rule/version, scope, severity, priority, timestamps, and lifecycle state. |
| MYC-FND-004 | MUST | Findings shall contain evidence references, values, units, metric definition, period, and trust state. |
| MYC-FND-005 | MUST | Findings shall define a recovery/resolution condition. |
| MYC-FND-006 | MUST | Findings shall support acknowledgement, assignment, snooze, resolve, dismiss, expire, and reopen operations as policy allows. |
| MYC-FND-007 | MUST | Dismissing a notification shall not resolve the underlying finding. |
| MYC-FND-008 | MUST | Snoozing presentation shall not stop underlying monitoring. |
| MYC-FND-009 | MUST | All lifecycle changes shall be auditable with actor, reason, and timestamp. |
| MYC-FND-010 | MUST | Finding detail must be permission-checked every time it is read. |
| MYC-FND-011 | SHOULD | Related findings shall support parent/child/duplicate/contributing relationship types. |
| MYC-FND-012 | MUST | A resolved issue that breaches again shall reopen or create a new finding according to the rule's recurrence policy. |

## 21.7 Notification and audience management

| ID | Priority | Requirement |
|---|---|---|
| MYC-NOT-001 | MUST | Mycroft shall separate finding persistence from notification delivery. |
| MYC-NOT-002 | MUST | Audience resolution shall use role, responsibility, organizational scope, and policy. |
| MYC-NOT-003 | MUST | Notification recipient access shall be re-checked when details are fetched. |
| MYC-NOT-004 | MUST | The initial release shall support an in-app notification center and attention queue. |
| MYC-NOT-005 | MUST | Notifications shall support delivery/read/action states. |
| MYC-NOT-006 | MUST | Notification creation shall be idempotent. |
| MYC-NOT-007 | MUST | Related findings shall be groupable into a digest/briefing. |
| MYC-NOT-008 | SHOULD | Users shall configure informational subscriptions and digest preferences. |
| MYC-NOT-009 | SHOULD | The system shall support quiet hours subject to organizational policy. |
| MYC-NOT-010 | SHOULD | The system shall support approved escalation policies for unresolved urgent findings. |
| MYC-NOT-011 | MUST | Notifications shall minimize sensitive data and provide authorized drill-through. |
| MYC-NOT-012 | MUST | Channel failure shall not remove or hide the durable finding. |

## 21.8 Winston capabilities

| ID | Priority | Requirement |
|---|---|---|
| MYC-WST-001 | MUST | Winston shall be able to request a persona- and scope-aware Mycroft briefing. |
| MYC-WST-002 | MUST | Winston shall be able to search authorized findings. |
| MYC-WST-003 | MUST | Winston shall be able to retrieve a finding's details and lifecycle. |
| MYC-WST-004 | MUST | Winston shall be able to retrieve supporting evidence and metric definitions. |
| MYC-WST-005 | MUST | Winston shall be able to explain why a finding was created and why it is current. |
| MYC-WST-006 | MUST | Winston shall be able to retrieve the finding timeline and related findings. |
| MYC-WST-007 | MUST | Winston shall be able to compare a finding with its approved baseline/target. |
| MYC-WST-008 | MUST | Winston shall be able to explain data freshness/completeness limitations. |
| MYC-WST-009 | MUST | Winston shall distinguish observed facts, calculated metrics, hypotheses, and recommendations. |
| MYC-WST-010 | MUST | Winston shall be able to retrieve next-best-action candidates with approval requirements. |
| MYC-WST-011 | MUST | Winston shall be able to prepare an action draft. |
| MYC-WST-012 | MUST | Winston shall require confirmation for actions requiring user consent. |
| MYC-WST-013 | MUST | Winston shall be able to summarize finding progress and whether the recovery condition is met. |
| MYC-WST-014 | SHOULD | Winston shall support cross-domain synthesis of related findings. |
| MYC-WST-015 | SHOULD | Winston shall support bounded one-time investigations using approved templates. |
| MYC-WST-016 | SHOULD | Winston shall explain what monitor coverage is active and what is not implemented. |
| MYC-WST-017 | SHOULD | Winston shall support a governed request to watch an entity or metric. |
| MYC-WST-018 | MUST | Winston shall not create official findings through unsupported natural-language assertions. |
| MYC-WST-019 | MUST | Winston shall not override rule severity, permissions, or data trust state. |
| MYC-WST-020 | MUST | Winston tools shall return only data authorized for the current user and scope. |

## 21.9 Action orchestration

| ID | Priority | Requirement |
|---|---|---|
| MYC-ACT-001 | MUST | Mycroft shall support recommended action templates linked to rules/findings. |
| MYC-ACT-002 | MUST | Action drafts shall include finding link, description, suggested owner, due date, and evidence references where available. |
| MYC-ACT-003 | MUST | The system shall distinguish proposed, prepared, approved, assigned, in-progress, completed, verified, cancelled, and failed states. |
| MYC-ACT-004 | MUST | Material actions shall require explicit authorized human approval. |
| MYC-ACT-005 | MUST | Every committed action shall be authorized, idempotent, and auditable. |
| MYC-ACT-006 | MUST | Completing an action shall not automatically resolve the finding without checking its recovery condition. |
| MYC-ACT-007 | SHOULD | Owner suggestions shall use governed responsibility/scope mappings. |
| MYC-ACT-008 | SHOULD | Mycroft shall support deadline-aware escalation. |

## 21.10 Admin, health, and governance

| ID | Priority | Requirement |
|---|---|---|
| MYC-ADM-001 | MUST | Authorized administrators shall see source/capture coverage and health. |
| MYC-ADM-002 | MUST | Administrators shall see event backlog, oldest-event age, capture lag, worker heartbeat, and dead-letter counts. |
| MYC-ADM-003 | MUST | Administrators shall see rule execution success/failure and evaluation latency. |
| MYC-ADM-004 | MUST | Administrators shall see findings/notification/action volume and suppression statistics. |
| MYC-ADM-005 | MUST | Rule configuration changes and suppression changes shall be audited. |
| MYC-ADM-006 | MUST | Administrators shall be able to retry/replay eligible events under controlled permissions. |
| MYC-ADM-007 | MUST | The system shall detect CDC capture lag and invalid checkpoint/retention conditions. |
| MYC-ADM-008 | MUST | The system shall identify synthetic/illustrative versus live data sources. |
| MYC-ADM-009 | SHOULD | Administrators shall be able to run rules in shadow mode before activating notifications. |
| MYC-ADM-010 | SHOULD | Administrators shall have a rule quality dashboard showing usefulness and false-positive feedback. |

## 21.11 Security and audit

| ID | Priority | Requirement |
|---|---|---|
| MYC-SEC-001 | MUST | The Mycroft worker shall use a dedicated least-privilege service identity. |
| MYC-SEC-002 | MUST | APIs shall use the existing OIDC/OAuth2 bearer authentication architecture. |
| MYC-SEC-003 | MUST | Public APIs shall expose GUID PublicIds and never BIGINT surrogate keys. |
| MYC-SEC-004 | MUST | Finding, evidence, and action reads shall enforce current scope authorization. |
| MYC-SEC-005 | MUST | Persona selection shall not expand authorization. |
| MYC-SEC-006 | MUST | Captured payloads shall be minimized and classified. |
| MYC-SEC-007 | MUST | Sensitive notification content shall require authorized drill-through. |
| MYC-SEC-008 | MUST | Material action execution shall be audited. |
| MYC-SEC-009 | MUST | Source text shall be treated as untrusted input when passed to Winston/LLM. |
| MYC-SEC-010 | MUST | Retention and deletion rules shall be defined for events, evidence, and delivery records. |

## 21.12 Reliability and performance

| ID | Priority | Requirement |
|---|---|---|
| MYC-REL-001 | MUST | Mycroft shall support at-least-once event processing with idempotent effects. |
| MYC-REL-002 | MUST | Mycroft shall retry transient failures using bounded backoff. |
| MYC-REL-003 | MUST | Repeatedly failing events shall be moved to a dead-letter state with diagnostics. |
| MYC-REL-004 | MUST | Worker restart shall resume from durable checkpoints. |
| MYC-REL-005 | MUST | SignalR/client availability shall not affect durable findings or notifications. |
| MYC-REL-006 | MUST | CDC/Change Tracking source retention gaps shall be detected and handled explicitly. |
| MYC-REL-007 | MUST | The system shall support recovery reconciliation after outages. |
| MYC-REL-008 | SHOULD | Capture and evaluation work shall be partitionable for horizontal scale. |
| MYC-REL-009 | MUST | Event capture/ingestion and evaluation latency shall be measured separately. |
| MYC-REL-010 | MUST | Rule execution shall be bounded and shall not hold source transactions open. |

---

# 22. Representative end-to-end workflows

## 22.1 Application stage aging

1. An application row is updated through the PWA or another authorized data writer.
2. CDC records the change with its operation and transaction metadata.
3. Mycroft ingests and normalizes the change.
4. Mycroft resolves the application PublicId, property, stage, term, and stage-entry timestamp.
5. The transition event itself may not create a finding. It updates the stage-entry state used by scheduled aging evaluation.
6. A scheduled rule detects that the stage age exceeds the configured SLA.
7. Mycroft creates or updates one property/cohort-level finding with evidence and affected application references.
8. Audience resolution determines authorized property/leasing users.
9. Winston presents the finding on the appropriate workspace and explains the stage-aging condition.
10. Winston offers a prepared follow-up action.
11. A user confirms the action and assigns an owner.
12. Mycroft continues monitoring. When the applications advance or the condition falls below the recovery threshold, Mycroft updates/resolves the finding.

## 22.2 Leasing pace deterioration

1. A new leasing pace snapshot is loaded.
2. CDC/domain event alerts Mycroft that the snapshot or underlying metric source has changed.
3. Mycroft waits for the ETL batch to be complete and checks source freshness/completeness.
4. The semantic metric service calculates pace gap using the approved definition.
5. The trend rule evaluates current and prior comparable observations.
6. If breach criteria are met, Mycroft opens or updates the property/term finding.
7. Winston explains the gap, identifies the largest contributors, compares the pace trend, and offers an intervention brief.
8. The user decides which property/team action to take.
9. Mycroft tracks subsequent snapshots and reports whether the pace is recovering.

## 22.3 Finance variance with stale data protection

1. Financial transactions or a new financial snapshot arrive.
2. Mycroft sees source changes but first checks the latest pipeline run and financial source completeness.
3. If data is stale/partial, Mycroft raises a data-quality finding and suppresses or qualifies the performance finding.
4. Once complete/current data is available, the semantic metric service calculates variance.
5. A material variance rule evaluates the amount, percentage, period, account scope, and approved materiality.
6. Mycroft persists a finding and evidence.
7. Winston explains actual, budget, variance, contributors, and the data-as-of timestamp.
8. A user requests a variance review action; Winston prepares it, the user confirms, and Mycroft tracks progress.

## 22.4 Capture outage and recovery

1. The CDC capture job stops or the capture watermark stops advancing.
2. Mycroft's platform-health monitor detects the lag.
3. Mycroft records a technical health finding and notifies platform administrators.
4. Affected business findings are qualified if source data may be incomplete.
5. After capture resumes, the worker checks LSN validity and retention.
6. If the checkpoint remains valid, it resumes incremental processing.
7. If the checkpoint has fallen outside retention, Mycroft executes a controlled re-baseline/reconciliation procedure.
8. The health finding resolves only after capture lag, backlog, and consistency checks return to acceptable state.

## 22.5 Winston investigates an alert

User: “Why is this property showing as at risk?”

Winston should:
1. Retrieve the finding and evidence, with current authorization.
2. Explain the threshold and observed value.
3. Show the trend and comparison baseline.
4. Identify contributing records/entities and related findings.
5. State the data trust/freshness status.
6. Distinguish the proven observation from possible explanations.
7. Offer one or more appropriate next steps.
8. Prepare an action only when the user requests it and confirm when required.

---

# 23. Initial release recommendation and sequence

## Phase 0 — Confirm platform and establish foundations

- Confirm SQL Server version, edition, topology, SQL Agent availability, and hosting model.
- Choose CDC or Change Tracking per environment.
- Define source/capture registry and table coverage.
- Create Mycroft operational schema.
- Define normalized event contract and checkpoint strategy.
- Create worker health, retry, replay, and audit capabilities.
- Implement read-only findings APIs and authorization.

**Exit criteria:** a captured synthetic change is durably ingested and replayable without sending user notifications.

## Phase 1 — Prove the intelligence lifecycle

Initial monitors:
1. Application stage aging.
2. Leasing pace gap/trend.
3. Renewal deadline exposure.
4. Source freshness/completeness.
5. Mycroft event/capture-processing health.

Build Winston tools for briefing, finding detail, evidence, explanation, action options, and feedback.

**Exit criteria:** a synthetic SQL change or scheduled state condition produces one deduplicated evidence-backed finding visible only to authorized users; Winston can explain it; user feedback/action lifecycle is recorded; resolution is verified.

## Phase 2 — Finance

- Budget variance.
- NOI movement.
- Forecast drift.
- Receivables aging.
- Unapplied cash backlog.
- Financial feed freshness and coverage.

**Exit criteria:** metric definitions, materiality rules, comparison bases, and data completeness gates validated.

## Phase 3 — Operations and capital

- Critical work-order aging.
- Maintenance backlog/repeat issue.
- Turn readiness risk.
- Vendor SLA pattern.
- Capital project cost exposure.
- Milestone slippage.

## Phase 4 — Correlation, personalization, and self-service

- Cross-domain finding correlation.
- Persona-aware daily/weekly/monthly briefs.
- User subscriptions and quiet hours.
- Governed watch requests.
- Bounded one-time investigations.
- Rule quality and false-positive dashboards.

## Phase 5 — Controlled action automation

- Approved action templates.
- Owner routing and escalation.
- Reversible low-risk automatic actions under explicit policy.
- Additional channels such as email or Teams where configured.
- Further event streaming technology after platform validation.

---

# 24. Acceptance criteria

A Mycroft release is acceptable only when all applicable criteria are demonstrated with repeatable tests.

## Capture

- Insert, update, and delete changes are detected for each registered source table.
- Update before/after values are available where rule semantics require them.
- CDC capture latency and worker ingestion latency are observable.
- Checkpoint boundaries create no silent gaps.
- Retention expiration is detected.
- A worker restart resumes safely.
- Bulk changes do not overload notifications or corrupt ordering.
- A controlled baseline can detect pre-existing state conditions.

## Intelligence

- Each rule has an owner, version, test fixture, evidence minimum, severity/priority policy, and recovery condition.
- Each finding has traceable evidence and a metric definition.
- Repeated identical events update one finding rather than spam the user.
- Related events can be grouped without hiding separate risks.
- Data-quality failures qualify or suppress affected metrics.
- A finding can be reopened when its underlying condition recurs.

## Winston

- Winston can retrieve the correct authorized briefing for the active persona and scope.
- Winston can answer why/why-now questions using actual finding evidence.
- Winston can show metric definitions, comparison basis, period, and freshness.
- Winston distinguishes observed facts from hypotheses.
- Winston can prepare a valid action draft and require confirmation when appropriate.
- Winston cannot expose another user's or property's restricted data.
- Winston does not present a dismissed notification as proof that a finding is resolved.

## User workflow

- Acknowledge, assign, snooze, dismiss, feedback, and resolve permissions are enforced.
- A snoozed finding continues to be evaluated.
- Completing an action does not automatically close the underlying issue.
- Offline/reconnected clients receive durable findings.

## Operations/security

- Administrators can see capture backlog, event backlog, rule failures, delivery failures, and worker health.
- Replay and suppression changes are audited.
- Internal BIGINT IDs never appear in APIs or Winston messages.
- Public GUIDs do not bypass authorization.
- Synthetic data is clearly marked illustrative.

---

# 25. Risks, dependencies, and open decisions

## 25.1 Platform facts to confirm before implementation

1. Exact SQL Server version and edition for each environment.
2. Whether SQL Server Agent is available and operational.
3. Whether the database is on-premises, in an Azure VM, Azure SQL Managed Instance, or Azure SQL Database.
4. Whether CDC is already enabled or another system consumes transaction log/capture functionality.
5. Database recovery model, HA/DR topology, failover and restore process.
6. Required data-change latency and peak event rate.
7. Source-table write patterns, ETL batch sizes, and table schema volatility.
8. Data classification and retention policy for captured row images.

## 25.2 Product/schema dependencies

- Lease/applications/renewals need reliable status transition timestamps and stable PublicIds.
- Stage-age monitors require authoritative stage-entry timestamps or a reliable stage event history.
- Leasing pace requires validated snapshot cadence, comparison basis, target, and term definition.
- Finance rules require authoritative period, account, legal-entity, currency, actual/budget/forecast semantics, and source freshness.
- Receivables/cash monitors require aging/age dates and status semantics.
- Operations monitors require priority, owner, due date, unit/property, and status history.
- Vendor monitors require vendor identity, contract context, and service-level definitions.
- Capital monitors require approved baseline, current forecast, commitment/actual distinctions, and milestone baseline.
- Audience resolution requires reliable organization/scope-to-user responsibility mappings.

## 25.3 Important model limitations to surface

The proof-of-concept data model has useful leasing, finance, operations, capital, and data-quality areas, but it does not imply complete production workflow coverage. Known gaps include:

- Full omnichannel lead inbox, lead routing, and SLA engine.
- Full application screening provider integration and e-signature lifecycle.
- Rich unit/inventory status history and detailed make-ready workflow.
- Full purchase order, invoice, sourcing, contract parent, and approval chains.
- Formal accounting journal approval/posting and period close certification.
- Bank/account reconciliation and external financial package control.
- Ownership distributions/waterfalls and lender covenant structures.
- Legal document/evidence repository and formal compliance case management.
- Utility metering, labor scheduling, asset condition history.
- Full approval/delegation/segregation-of-duties framework.

Mycroft and Winston must report “Not connected”, “Not in current data scope”, “Awaiting approval”, “Data incomplete”, or “Monitor not implemented” rather than fabricate capabilities.

## 25.4 Principal risks and mitigations

| Risk | Mitigation |
|---|---|
| CDC unavailable in deployed edition | Use Change Tracking for current-state monitors or evaluate edition/platform change; do not silently fall back to triggers |
| CDC capture job stops | Health monitor, lag alert, runbook, checkpoint recovery |
| CDC retention expires during outage | Retention safety margin, lag alerts, validity checks, reconciliation/re-baseline |
| Duplicate source events from CDC and application outbox | Correlation/causation IDs, source identity, deduplication policy |
| Too many alerts | Minimum sample size, persistence, grouping, hysteresis, cooldown, audience routing |
| Incorrect metric interpretation | Shared semantic layer, rule owner, metric definition version, test fixtures |
| Data is stale or partial | Trust state gates and suppression/qualification |
| Security leakage through proactive notification | Audience scope, read-time authorization, minimal payload |
| User dismisses but issue persists | Separate finding from notification; continue monitoring |
| AI overstates likely cause | Evidence-constrained narrative and fact/hypothesis separation |
| Premature complexity | Begin in modular monolith; introduce broker/services only when measured needs justify |
| CES preview risk | Keep out of production baseline until GA and validated |

---

# 26. Final design decisions recommended

1. **Do not use SQL triggers as the default Mycroft change detector.** Prefer SQL Server CDC where the engine edition/platform supports it.
2. **Use Change Tracking as a fallback** when only current state is required or CDC is unavailable.
3. **Add application domain events** for business operations whose intent, actor, and outcome are known at the service layer.
4. **Keep SQL Server 2025 Change Event Streaming on the roadmap** but do not depend on it while Microsoft documents it as preview.
5. **Use one normalized Mycroft event contract** regardless of source adapter.
6. **Keep event capture separate from intelligence evaluation.**
7. **Persist findings, not just notifications.** Findings are the durable business objects; notifications are delivery records.
8. **Use deterministic, versioned rules** for detection, severity, priority, and resolution.
9. **Use semantic metrics and explicit data trust states** so stale/partial values cannot masquerade as business deterioration.
10. **Provide Winston with evidence-backed tools** for briefings, explanations, investigations, actions, feedback, and resolution tracking.
11. **Start with leasing and data quality**, then expand into finance and operations.
12. **Keep humans in control of material business decisions.**

---

# Appendix A — Proposed initial rule catalogue

| Rule code | Domain | Initial condition | Initial audience |
|---|---|---|---|
| `LEASE_APP_AGING` | Leasing | Application exceeds stage-specific age target | Property leasing owner / manager |
| `LEASE_PIPELINE_BACKLOG` | Leasing | Stage backlog exceeds threshold | Leasing manager / regional manager |
| `LEASE_PACE_GAP` | Leasing | Pace below target for required observations | Property / regional leasing leadership |
| `LEASE_PACE_TREND` | Leasing | Pace deteriorates over comparable snapshots | Leasing operations |
| `LEASE_RENEWAL_WINDOW` | Leasing | Renewal remains unresolved near configured deadline | Property manager / leasing |
| `LEASE_CONCESSION_OUTLIER` | Leasing | Concession exceeds governed range | Leasing operations / finance |
| `FIN_BUDGET_VARIANCE` | Finance | Actual-to-budget breaches materiality | Finance owner / FP&A |
| `FIN_NOI_MOVEMENT` | Finance | NOI movement exceeds threshold with current source | CFO / FP&A / asset manager |
| `FIN_AR_AGING` | Finance | Receivable age/exposure crosses policy | Authorized finance owner |
| `FIN_UNAPPLIED_CASH` | Finance | Unapplied balance exceeds amount/age threshold | Finance/cash application owner |
| `DATA_PIPELINE_STALE` | Platform | Expected feed misses freshness SLA | Data/platform; affected domain users |
| `DATA_COVERAGE_GAP` | Platform | Expected property/term/account coverage absent | Data team / domain owner |
| `MYCROFT_CAPTURE_LAG` | Platform | CDC capture lag exceeds threshold | Platform administrator |
| `MYCROFT_EVENT_BACKLOG` | Platform | Oldest pending event exceeds processing SLO | Platform administrator |
| `OPS_CRITICAL_WO` | Operations | Critical work order exceeds SLA | Facilities / property manager |
| `CAPEX_FORECAST_OVERRUN` | Capital | Forecast-at-completion breaches approved tolerance | Project owner / finance / leadership |

All thresholds, priorities, audiences, and recovery conditions must be validated and governed before production activation.

# Appendix B — Change detection decision table

| Environment/need | Preferred mechanism | Notes |
|---|---|---|
| SQL Server Standard/Enterprise, broad row-level awareness | CDC | Best fit when capture agent/jobs and retention can be operated |
| SQL Server Express | Change Tracking | SQL Server 2025 edition matrix lists Change Tracking but not CDC; Express also lacks SQL Server Agent |
| Need only current row state | Change Tracking | Lower historical detail and storage footprint |
| Need every intermediate update/before-after transition | CDC | Validate captured columns and all-changes function configuration |
| Need business intent and actor | Application domain event/outbox | Use alongside CDC for complete DB awareness |
| SQL Server 2025 with Azure Event Hubs/Fabric and willing to test preview | CES sandbox | Do not production-depend while preview |
| Need point-in-time historical reconstruction | Temporal table | Complementary history, not alert feed |
| Need cache/query invalidation only | Query Notifications or app cache events | Not the durable Mycroft event backbone |

# Appendix C — Microsoft reference material

The following official documentation supports the SQL Server change-detection options and caveats described in this specification. Platform support and preview status should be rechecked during implementation.

1. Track data changes (CDC and Change Tracking): https://learn.microsoft.com/en-us/sql/relational-databases/track-changes/track-data-changes-sql-server
2. What is Change Data Capture (CDC)?: https://learn.microsoft.com/en-us/sql/relational-databases/track-changes/about-change-data-capture-sql-server
3. Work with Change Data: https://learn.microsoft.com/en-us/sql/relational-databases/track-changes/work-with-change-data-sql-server
4. About Change Tracking: https://learn.microsoft.com/en-us/sql/relational-databases/track-changes/about-change-tracking-sql-server
5. Change Tracking functions: https://learn.microsoft.com/en-us/sql/relational-databases/system-functions/change-tracking-functions-transact-sql
6. SQL Server 2025 Editions and supported features: https://learn.microsoft.com/en-us/sql/sql-server/editions-and-components-of-sql-server-2025
7. What is Change Event Streaming (preview)?: https://learn.microsoft.com/en-us/sql/relational-databases/track-changes/change-event-streaming/overview
8. SQL Server preview features FAQ: https://learn.microsoft.com/en-us/sql/sql-server/preview-features-faq
9. Temporal tables: https://learn.microsoft.com/en-us/sql/relational-databases/tables/temporal-tables
10. Temporal table considerations and limitations: https://learn.microsoft.com/en-us/sql/relational-databases/tables/temporal-table-considerations-and-limitations
11. Query Notifications: https://learn.microsoft.com/en-us/sql/relational-databases/native-client/features/working-with-query-notifications
12. Administer and monitor CDC: https://learn.microsoft.com/en-us/sql/relational-databases/track-changes/administer-and-monitor-change-data-capture-sql-server
13. CDC known issues and errors: https://learn.microsoft.com/en-us/sql/relational-databases/track-changes/known-issues-and-errors-change-data-capture
14. CDC source table enablement and captured-column selection: https://learn.microsoft.com/en-us/sql/relational-databases/track-changes/enable-and-disable-change-data-capture-sql-server
15. SQL Server transaction-log growth related to CDC: https://learn.microsoft.com/en-us/troubleshoot/sql/database-engine/replication/monitor-long-running-transactions-and-log-growth

---

**End of specification**

---

# 27. Persona-centric monitoring strategy and business interpretation

This section is the operational heart of Mycroft. It expands the general monitor catalogue into a practical monitoring plan: which data matters first, how often it should be examined, how raw changes should be consolidated, what constitutes an actionable business condition, and exactly how Winston should present it.

The intent is not to create 16 independent monitoring systems. Mycroft should maintain a shared set of domain monitors and then create persona-specific **views of the same underlying finding**. One leasing pace finding may be shown to a Property Manager, Leasing Operations Manager, Regional Manager, CFO/FP&A and COO with different scope, detail, language and suggested action. It remains one finding, not five duplicate alerts.

## 27.1 Core monitoring principle: detect often, interpret at the right cadence

Mycroft should monitor at several distinct frequencies. The capture frequency and the business interpretation frequency are not the same thing.

| Monitoring plane | Typical frequency | What it does | Example | User experience |
|---|---|---|---|---|
| **A. Change capture** | Continuous/asynchronous; CDC worker polls frequently (initial target: every 5–15 seconds, configurable) | Detect row-level inserts, updates and deletes from selected tables | Application stage changed; new work order; forecast line changed | Usually invisible; no user notification by itself |
| **B. Immediate transition evaluation** | On each meaningful event or small event batch; target processing within 1 minute for prioritized events under normal load | Evaluate a local transition that is intrinsically important | Critical work order priority raised; renewal accepted; project forecast crosses approved ceiling | Create/update a finding only when policy says the transition matters |
| **C. Micro-batch consolidation** | Every 1–5 minutes, or when a source batch completes | Group multiple row changes into a meaningful aggregate | 70 prospects imported; 22 applications move stages; 180 financial rows loaded | One property/term/source finding or one refreshed KPI, not hundreds of messages |
| **D. Operational state monitors** | Every 15–60 minutes, depending on domain criticality | Evaluate current open workload and SLA state | Work orders aging; applications stuck; unassigned actions | Queue updates, warnings, escalation when thresholds crossed |
| **E. Daily metric consolidation** | After each relevant successful source refresh; normally at least daily | Recalculate complete daily/period metrics | Leasing pace, occupancy, receivables aging, campaign conversion | Daily briefing and material exception findings |
| **F. Weekly trend consolidation** | Weekly, plus event-driven refresh after material changes | Compare like-for-like trends and cohorts | Pace deterioration over three weekly snapshots; vendor SLA trend | Weekly persona review and early-warning findings |
| **G. Monthly close/review consolidation** | After the relevant period is complete/certified; otherwise at a configured monthly snapshot | Explain actual vs budget/forecast and management outcomes | Monthly NOI variance, forecast drift, capital cost exposure | Monthly review, decision brief, report preparation |
| **H. Deadline/time monitors** | Daily for normal deadlines; hourly for imminent critical deadlines; configurable | Detect that time passing has made an item urgent even when no row changed | Renewal action due in 14 days; contract expiry; capital milestone overdue | Upcoming/overdue alert and owner follow-up |
| **I. Data/monitor health** | Heartbeat every 1–5 minutes; completeness check per pipeline; deep reconciliation daily | Verify capture, freshness, completeness, rule execution and delivery | CDC lag, failed import, missing property snapshot | Platform alert and trust-state warning on affected metrics |

The initial polling and cadence values are configuration starting points, not service guarantees. Actual intervals must be load-tested against row volume, CDC capture latency, database configuration, PWA expectations, and source refresh schedules.

### Why this separation matters

A single leasing data load might update 6,000 rows. Mycroft should capture enough information to know what changed, but it should not run a portfolio-wide funnel calculation 6,000 times or notify users 6,000 times. It should:

1. Capture changes with a stable source identity and CDC LSN/batch metadata.
2. Coalesce changes by aggregate (for example, application, property, academic term, account, project, vendor, or source run).
3. Wait for the authoritative load-completion marker when the source is loaded in batches.
4. Refresh the relevant semantic metric once for the impacted scope and period.
5. Evaluate the rules that depend on the refreshed metric.
6. Update existing findings or open new findings only when meaningful conditions are met.

## 27.2 Initial frequency defaults by domain

| Domain | Change capture | Fast reevaluation | Consolidated metrics | Trend / review cadence | Why |
|---|---|---|---|---|---|
| Application and lease status transitions | CDC continuously | Event-driven, 1–5 minute batching | 15–60 minutes for backlog/aging; daily cohort refresh | Daily and weekly | Individual stage changes matter for pipeline state, but users need backlog patterns rather than every status update |
| Leasing pace and funnel | Capture underlying source changes | After relevant source batch completes | Daily snapshot; intraday refresh only when a valid complete input set is available | Weekly and monthly | Pace is a cohort/term metric; repeated partial recalculation is noisy and can mislead |
| Renewals | Capture status and expiry-date changes | Event-driven for acceptance/decline/cancellation | Daily look-ahead by expiry cohort | Daily queue; weekly trend | Deadline risk is time-based and must not wait for another row update |
| Finance transactions | Capture selected record changes | After transaction/source batch commits and is declared complete | Daily actuals; period-to-date; month-end actual vs budget/forecast | Weekly run-rate; monthly review | Individual transactions are not management findings; aggregation by account/entity/period is required |
| Budget / forecast | Capture approved version/line changes | On version publish or approved change | Recalculate impacted account/property/entity | Weekly forecast movement; monthly planning | Draft edits should not be confused with approved baselines |
| Receivables / cash application | Capture snapshot/cash application changes | On source batch completion; immediate for defined large exceptions | Daily aging and unapplied cash totals | Weekly collection trend; monthly exposure | Age and balance aggregation are central; protect against partial snapshots |
| Work orders / maintenance | Capture priority/status/owner/due-date changes | Critical transitions immediately; open work queue every 15 minutes | Hourly/daily backlog by property/category/priority | Weekly SLA and repeat-issue trend | Critical incidents are urgent; backlog is a consolidated operating measure |
| Turns / make-ready | Capture task/status/date transitions | 15–60 minutes near ready-by date; daily otherwise | Daily turn readiness by property and move-in date | Weekly turn performance | Time-to-ready matters in relation to occupancy/lease start |
| Marketing / lead source | Capture lead and event changes | After import/campaign batch completion | Daily source/channel counts and conversion cohorts | Weekly channel performance; monthly campaign review | Avoid treating raw volume changes as campaign effectiveness |
| University partnerships / P3 | Capture modeled milestone/status/terms changes | Daily deadline check; immediate material milestone change | Weekly milestone/occupancy/utilization if source supports | Weekly and monthly partner review | Obligations and deadlines are important, but source coverage may be incomplete |
| Procurement / vendors | Capture only available vendor/work order/project data | Daily SLA/deadline; immediate material vendor status | Weekly vendor scorecards if sufficient sample | Monthly vendor review | Current schema has gaps in PO, invoice, sourcing and contract chain; mark unsupported indicators |
| Capital projects | Capture forecast/cost/milestone updates | On submitted/approved update; daily deadline check | Daily active-project status; weekly forecast roll-up | Weekly project review; monthly portfolio | Forecast changes require version/approval context; raw cost records are not enough |
| Investor / ownership reporting | Capture available reporting data/status | Daily readiness checks near deadlines | Monthly/quarterly package readiness | Reporting-cycle cadence | Several investor accounting/distribution capabilities are not in current model |
| Legal / risk / compliance | Capture modeled policy/obligation/evidence status | Daily deadline and completeness checks; immediate high-risk exception | Weekly open obligations; monthly review | Calendar-driven | Legal event conclusions cannot be inferred where repository/obligation data is absent |
| Data platform / Mycroft itself | CDC/worker telemetry continuously | 1–5 minutes for lag/backlog | 15–60 minutes operational roll-up | Daily platform health and weekly quality trend | Mycroft must know when its own detection path is degraded |

## 27.3 Event importance taxonomy

Every detected change is categorized before it can become a user-facing finding.

| Class | Meaning | Example | Default action |
|---|---|---|---|
| E0 — Technical mutation | A row changed but no known business implication | Prospect phone field corrected | Capture and ignore for user notifications |
| E1 — Business state transition | A meaningful lifecycle transition occurred | Application moved to approved; work order closed | Update the relevant domain state and related monitors |
| E2 — Threshold crossing | A metric or operational condition crossed a governed boundary | Application backlog exceeds stage SLA threshold | Create/update a finding |
| E3 — Trend/change in trajectory | Direction of performance changed materially over multiple observations | Leasing pace deteriorated for three observations | Create an early-warning finding |
| E4 — Deadline/obligation | A time-based condition became due or overdue | Renewal deadline approaching | Create/update an owner-specific finding |
| E5 — Cross-domain impact | Several facts together indicate a larger business risk | Low lead conversion plus pace gap plus rising vacancy exposure | Create a parent/correlated finding with evidence from all contributors |
| E6 — Data trust / monitoring failure | Source data or Mycroft processing is incomplete or stale | Finance feed failed; CDC lag exceeded safe margin | Create platform/data-quality finding and qualify dependent business metrics |

A row-level E0 event must not automatically become an in-app notification. Most events exist to maintain state and allow higher-level monitors to evaluate current conditions.

## 27.4 Rule evaluation result contract

Every rule execution must return a structured outcome, whether or not it creates a finding:

- `NoChange`: no relevant business state change.
- `ConditionNotMet`: valid evaluation, threshold not crossed.
- `ConditionMet`: finding should be opened or updated.
- `ConditionRecovered`: recovery criteria met; update or resolve finding.
- `Suppressed`: condition met but notification/finding policy suppresses it; suppression reason required.
- `InsufficientData`: required data missing, stale, incomplete, or below sample size.
- `NotApplicable`: rule does not apply to this scope/period.
- `EvaluationError`: execution failed; operational health must be updated.

Winston must be able to distinguish “nothing is wrong” from “we do not have enough reliable data to evaluate this.”

---

# 28. Prioritization: what Mycroft should monitor first

A large catalogue is not an implementation priority. Mycroft should start with areas that combine high business impact, useful data coverage, frequent management decisions, and clear resolution paths.

## 28.1 Monitor prioritization score

Each candidate monitor is assessed on:

- **Business impact (1–5):** financial, occupancy, resident/tenant, partner, compliance or operational impact.
- **Time sensitivity (1–5):** how quickly action becomes less effective.
- **Data readiness (1–5):** reliable source fields, history, timestamps, dimensions and freshness.
- **Actionability (1–5):** whether a defined owner can take a practical next step.
- **Noise risk (1–5):** higher score means greater risk of false positives or confusing interpretations.

Suggested initial priority score:

`PriorityScore = (Impact × 0.30) + (TimeSensitivity × 0.20) + (DataReadiness × 0.25) + (Actionability × 0.25) − (NoiseRisk × 0.15)`

Use this as a product-planning aid, not an automated severity formula. A compliance or critical safety obligation may be prioritized by policy regardless of numeric score.

## 28.2 First-release tiers

### Tier 0 — Foundational trust monitors (implement before business alerting)

1. Source pipeline expected/completed/failed and last successful refresh.
2. CDC/Change Tracking capture lag and checkpoint safety.
3. Event backlog and oldest unprocessed event.
4. Rule execution failure and duration.
5. Semantic metric freshness/completeness.
6. API/notification delivery health.
7. Property/term/account/project coverage reconciliation.

Without these, Mycroft can create confident-looking findings from incomplete data.

### Tier 1 — High-value operational and leasing monitors

1. Application stage aging and pipeline backlog.
2. Leasing pace gap and deterioration.
3. Renewal deadline exposure.
4. Lease execution/approval handoff delay, only if lifecycle states support it.
5. Critical work-order aging and priority transitions, once those fields are available.
6. Turn readiness risk, once unit/turn history supports it.
7. Overdue assigned Mycroft actions.

These are frequent, actionable and closely connected to the Property Manager, Leasing Operations Manager and Regional Manager workflows.

### Tier 2 — Finance and portfolio performance monitors

1. Material budget variance with validated actual/budget mapping.
2. NOI movement and contributor decomposition.
3. Forecast drift between governed versions.
4. Receivables aging and cash application backlog.
5. Portfolio occupancy and lease-up risk.
6. Capital project cost-to-complete exposure.
7. Multi-property concentration of adverse trends.

Enable only after semantic definitions, period completeness, currency and approval status are validated.

### Tier 3 — Specialized, cross-domain and governance monitors

1. Vendor SLA/contract/PO/invoice monitors when source support exists.
2. Partnership obligations and university milestone monitors.
3. Investor package readiness, distributions and covenant monitors after data model expansion.
4. Legal/compliance obligation and evidence monitors after a formal obligation/document model exists.
5. Advanced anomaly detection and cross-domain causal hypotheses.
6. Controlled automation and external-channel escalation.

---

# 29. Persona-by-persona monitoring and Winston requirements

## 29.1 P01 — Executive Leadership

**Management question:** What has materially changed across the portfolio, what is at risk, and which decisions need executive attention?

**Primary data:** semantic portfolio rollups from leasing pace/funnel, occupancy, NOI, budget variance, forecast, receivables, work orders, turns, capital projects, data quality, and unresolved actions. P01 should rarely receive raw entity events.

**Monitoring approach:**
- Underlying domain events are captured continuously but consolidated by property, region, and portfolio.
- Refresh executive attention rollup after domain monitor completion; do not calculate an executive KPI on every row mutation.
- Re-evaluate critical findings immediately; refresh material portfolio rollups every 15–60 minutes when underlying data is complete.
- Generate daily executive briefing from the latest complete domain snapshots.
- Run weekly trajectory/concentration checks and monthly actual-versus-plan review after finance period readiness is confirmed.

### P01 working rule examples

| ID | Data/change monitored | Consolidation and evaluation | Example condition | Mycroft → Winston → user |
|---|---|---|---|---|
| P01-01 Portfolio leasing shortfall | `FactLeasingPaceSnapshot`, property/term dimensions | Daily complete property snapshots; roll up region and portfolio | Portfolio pace is below approved target by configured gap for 2 consecutive daily snapshots, or a single high-severity gap inside a deadline window | Mycroft creates one portfolio finding with top contributing properties. Winston opens the executive briefing with size of gap, trend, term remaining and contribution chart. User can request regional drill-down or commission a recovery review. |
| P01-02 NOI deterioration | `FactFinancialTransaction`, `FactBudgetLine`, semantic NOI | After daily financial load; monthly period-close evaluation | Actual NOI is below budget by both an absolute materiality amount and percentage, with completeness above threshold; or NOI trajectory worsens for 2–3 comparable periods | Winston explains actual vs budget, separates revenue and expense contributors, labels period status and offers a decision brief. No “final” claim until period status is certified/complete. |
| P01-03 Multi-domain property risk | Leasing pace + occupancy + open work orders/turns + financial variance | Correlation every 1–4 hours and after complete daily snapshots | At least 2 independently validated risk signals are active for the same property and their combined risk score passes policy | Mycroft creates a parent “Property performance requires attention” finding linked to child findings. Winston explains which signals are facts and which are possible relationships, then offers a property review. |
| P01-04 Critical unresolved exposure | Active High/Critical findings and overdue actions | Event-driven updates; 15-minute escalation scan | Critical finding remains unacknowledged beyond policy SLA, or material action is overdue | Winston presents owner, elapsed time, business exposure, and escalation history; user can open the decision/action log. |
| P01-05 Portfolio concentration | Property metrics and active findings | Weekly | A disproportionate share of adverse metric movement or findings is concentrated in a small property/region subset | Winston identifies concentration rather than merely reporting portfolio average; offers ranked contributors. |
| P01-06 Forecast outlook changed | `FactForecastLine` and approved forecast version metadata | On approved forecast publication; daily summary if forecast refreshes | Current governed forecast changes beyond materiality versus prior approved forecast or budget | Winston explains which assumptions/lines changed and what is not yet approved. User can request scenario comparison. |
| P01-07 Decision backlog | Mycroft actions, workflow approvals if implemented | Daily | Several material decisions are overdue or blocked and belong to executive scope | Winston provides decisions due, accountable owner, impact and missing dependency; user can delegate or schedule review. |
| P01-08 Portfolio data confidence | Pipeline metadata, semantic freshness/completeness, source coverage | Per data batch; executive rollup daily | A key portfolio KPI is stale/partial or more than a defined property share is unavailable | Winston qualifies the executive briefing prominently and separates confirmed performance from data gaps. |

**P01 UX behavior:** show only the few most consequential items; avoid listing individual applications, work orders, or transactions. Every headline must drill to the evidence and contributing properties. Do not collapse multiple domains into one causal claim unless the relationship is validated.

## 29.2 P02 — COO / Portfolio Operations

**Management question:** Which properties or operating teams are not executing to plan, and where should intervention or resources move?

**Primary data:** property/region operational scorecards, leasing pace, application pipeline, occupancy, turns, work orders, vendor service (where available), capital project milestones, and action ownership/completion.

**Monitoring approach:**
- Critical operational state transitions: event-driven.
- Work queues and aging: 15–30 minutes for critical queues, hourly for normal work, daily rollup.
- Property comparisons: daily complete snapshot.
- Operating trends and repeat issues: weekly.
- Monthly performance review: period-complete snapshot.

### P02 working rule examples

| ID | Data/change monitored | Consolidation and evaluation | Example condition | Mycroft → Winston → user |
|---|---|---|---|---|
| P02-01 Regional operating exception concentration | Active property findings across operations, leasing and turns | Hourly and daily region rollup | A region exceeds configured count/weighted severity of active findings, or one property's critical issue threatens a regional target | Winston groups exceptions by property and domain, ranks by severity and overdue duration, and offers intervention assignment. |
| P02-02 Turn readiness backlog | Turn/make-ready records and status history (schema enhancement may be needed) | Hourly near start dates; daily all turns | Units with move-in/ready dates inside 7/3/1 days have incomplete required tasks above tolerance | Winston shows affected units through authorized property drilldown, blocker category, due date and assigned team. If detailed unit readiness is unavailable, show “monitor not supported by current data”. |
| P02-03 Critical work-order exposure | Work-order status/priority/created/due/closed timestamps | 5–15-minute scan for critical, hourly for noncritical | Critical priority item exceeds response or resolution SLA, or multiple critical items arise at one property | Winston summarizes criticality, age, location and owner; suggests escalation or reassignment, not an automatic work-order priority change. |
| P02-04 Leasing execution underperformance | Property-level leasing pace, applications aging, lease conversion | Daily; weekly trend | Property misses pace target and also has stage backlog or conversion decline | Winston separates demand, pipeline and conversion signals, then prepares a structured operating review with Property Manager and Leasing Operations. |
| P02-05 Maintenance backlog acceleration | Work-order open count/age distribution | Hourly aggregate, weekly trend | Open backlog or aged share grows beyond tolerance for 2+ observations | Winston shows whether backlog is driven by volume, slow closure, priority mix or repeat work. |
| P02-06 Capital/operations dependency risk | Project milestone forecast and operations/turn/occupancy dates, if linked | Daily near milestone; weekly portfolio rollup | A delayed project milestone threatens a property opening, ready date or operating obligation | Winston presents the dependency only when the relationship is explicitly modeled; otherwise labels it as a possible impact for review. |
| P02-07 Overdue operational actions | `ops` action/work-queue records | 15–60 minutes based on priority | Action past due, owner missing, or blocked beyond policy | Winston groups by region/property and offers reassignment or escalation. |
| P02-08 Property performance recovery not progressing | Existing findings, action history, relevant metric snapshots | Weekly | A property has an active risk finding and its metric has not improved after action due date / expected response window | Winston summarizes intervention, elapsed time, outcome and whether a different response is warranted. |

**P02 UX behavior:** emphasize comparative operational control, bottlenecks and ownership. The COO should be able to ask “What is getting worse?”, “Where is the team stuck?”, “Which intervention is overdue?” and “Did last week's action work?”

## 29.3 P03 — CFO / Controller / FP&A

**Management question:** What changed financially, whether it is material, what explains the variance, and how does it affect the outlook?

**Primary data:** `DimAccount`, `FactFinancialTransaction`, `FactBudgetLine`, `FactForecastLine`, `FactReceivableSnapshot`, `FactCashApplication`, property/legal entity/currency/calendar dimensions, semantic finance metrics, pipeline and data-quality metadata.

**Monitoring approach:**
- Capture finance row changes continuously, but do not alert on every transaction.
- Reconcile source batch completion and period coverage first.
- Refresh account/property/legal-entity actuals after a complete financial load, typically daily or at the source's supported cadence.
- Evaluate major transaction exceptions only when reliable transaction status, source and approval semantics exist.
- Run run-rate/forecast checks weekly, and actual-vs-budget/NOI review after period close or period certification.
- Run receivables/cash aging daily; hourly only if source data is sufficiently current and the operational use case requires it.

### P03 working rule examples

| ID | Data/change monitored | Consolidation and evaluation | Example condition | Mycroft → Winston → user |
|---|---|---|---|---|
| P03-01 Material actual-to-budget variance | `FactFinancialTransaction` + `FactBudgetLine` + account/property/entity/period | After complete actuals load; by account, property, entity and period | Absolute variance exceeds material dollar threshold AND percentage exceeds tolerance, with minimum budget denominator and complete period data | Winston gives actual, budget, variance dollars/percent, account hierarchy, top contributors, source freshness and drilldowns. User assigns variance investigation. |
| P03-02 Adverse expense run-rate | Actual transactions over recent periods + calendar + budget | Daily data update; 3-month/rolling run-rate weekly | Annualized/periodized run rate projects expense over budget by materiality, using a valid seasonal method | Winston labels this as a projection, shows assumptions and confidence/coverage; user requests forecast review. |
| P03-03 NOI deterioration | Semantic NOI from validated revenue/expense inputs | Daily provisional; monthly final after period completion | NOI below budget or prior comparable period by amount and percentage; repeat/persistence threshold for warning | Winston decomposes revenue and operating expense contributions and distinguishes provisional from closed period data. |
| P03-04 Forecast version drift | `FactForecastLine` and version/effective/approval metadata | On forecast publish/change; compare latest approved version | Material change versus prior approved forecast at property/account/portfolio level | Winston shows line-level deltas, reason/owner if captured, and whether the forecast is draft or approved. If no version approval model exists, monitor only data changes, not “approved forecast drift”. |
| P03-05 Revenue anomaly | Financial actuals by account/property/period | Daily complete load; compare to seasonal/contractual baseline where available | Revenue falls/spikes beyond statistical and materiality threshold with minimum volume and data quality | Winston shows affected accounts and whether movement is explained by known seasonal/calendar differences; does not claim fraud or error. |
| P03-06 Receivables aging exposure | `FactReceivableSnapshot` and applicable aging fields | Daily snapshot after source completion; weekly trend | Balance in defined aging bucket or total overdue balance exceeds amount/share threshold; concentration at entity/property also considered | Winston shows aging buckets, trend, top authorized exposures and next collection follow-up. Do not infer delinquency status if aging basis is missing. |
| P03-07 Unapplied cash backlog | `FactCashApplication` and unapplied amount/status/date | Daily; hourly only where source updates support it | Unapplied balance exceeds value threshold or oldest item exceeds age target | Winston explains value, age, count and source; prepares cash application review task. |
| P03-08 Finance feed incomplete/stale | Pipeline runs, semantic freshness, period/account/property coverage | Per load; 5–15-minute failed/stale heartbeat | Load failed, expected completion missed, coverage below threshold or period incomplete | Winston flags impacted metrics as STALE/PARTIAL/UNAVAILABLE, suppresses false business variance alerts, and gives data owner/ETA only if known. |
| P03-09 Transaction concentration/outlier | `FactFinancialTransaction` attributes and account mappings | After source batch complete; daily outlier rollup | Single transaction or clustered entries exceed policy amount, unusual account/property combination, or duplicates based on governed rules | Winston labels as “requires review”, shows evidence and source details. It must not allege fraud, misstatement or policy violation without an investigation. |
| P03-10 Budget baseline changed | `FactBudgetLine` changes plus status/version semantics | Event on approved baseline change; daily summary | A material budget line changes after approval or a new baseline is published | Winston shows old/new budget, who/when if captured, affected reports and downstream KPI impacts. If approval state is absent, phrase neutrally as “budget data changed”. |
| P03-11 Period close readiness gap | Calendar period and completeness metadata (formal close workflow may not exist) | Daily near period end; event when source load completes | Required source categories or entities missing for period review | Winston provides close-readiness-style data checklist but labels it as data completeness, not formal accounting close certification. |
| P03-12 Cross-property variance concentration | Variance results across portfolio | Weekly and month-end | Small subset of properties/account groups explains most adverse variance | Winston supplies ranked contributors and avoids hiding local risk inside a favorable portfolio average. |

**P03 UX behavior:** expose calculation basis, currency, accounting period, data freshness, budget version, actual/forecast status, and drill-through. No alert should imply certified financial results unless the source model supports formal certification.

## 29.4 P04 — Asset Manager / Investment

**Management question:** Which asset is diverging from its investment thesis, what is driving performance, and what intervention or capital decision is warranted?

**Primary data:** property-level occupancy, leasing pace, NOI, revenue/expense, budget/forecast, receivables, projects/capital exposure and historical trends.

**Monitoring approach:** daily property performance snapshots, event-driven material project/forecast changes, weekly asset trajectory and monthly financial review. Asset-level alerts should favor trend and contribution signals over individual operational events.

### P04 working rule examples

| ID | Data/change monitored | Consolidation and evaluation | Example condition | Mycroft → Winston → user |
|---|---|---|---|---|
| P04-01 Asset thesis performance divergence | Property occupancy, leasing pace, NOI, budget/forecast | Daily provisional; weekly trajectory; monthly final | Two or more core metrics materially diverge from approved asset plan for sustained observations | Winston creates one asset-level finding with each contributing metric, baseline and trend; user requests asset review. |
| P04-02 Lease-up trajectory at risk | Leasing pace snapshots + term/remaining time + occupancy | Daily complete pace; weekly projected trajectory | Current pace and remaining time imply target/occupancy milestone miss under approved forecast logic | Winston shows required pace from now, current pace, gap and scenario assumptions. |
| P04-03 NOI erosion with operating cause candidates | NOI/revenue/expense semantic breakdown | Daily/monthly | NOI deteriorates and one or more expense/revenue components explain measurable share | Winston distinguishes direct accounting contributors from hypotheses needing operating validation. |
| P04-04 Capital forecast threatens asset return | Capital project forecast/budget plus property finance | On forecast update; daily portfolio consolidation | Project forecast exceeds approved tolerance or material project slippage affects asset plan | Winston explains amount, variance, schedule and linked asset metrics if relationship is modeled. |
| P04-05 Property recovery effectiveness | Active findings/actions and later property metrics | Weekly | Following intervention, target metric has not recovered by expected checkpoint | Winston compares pre/post trend, checks data completeness, and suggests review rather than declaring the intervention failed without enough sample. |
| P04-06 Revenue or occupancy concentration | Property and submarket/segment dimensions where available | Weekly/monthly | A property relies on unusually concentrated revenue, occupancy or lease cohort, if attributes support it | Winston surfaces concentration and evidence; no inference if tenant/segment data not modeled. |
| P04-07 Asset reporting evidence gap | Relevant data availability and metric completeness | Monthly | Key asset review metrics lack required source coverage or definitions | Winston marks asset thesis evaluation incomplete and identifies missing inputs. |

**P04 UX behavior:** show property narrative, trend, target, risk drivers and intervention history. The same finding can be summarized at the investment portfolio level for P01 and COO without exposing unnecessary property-level details.

## 29.5 P05 — Regional Manager

**Management question:** Which properties need coaching or intervention this week, what is changing within the region, and which actions are overdue?

**Primary data:** region/property dimensions, leasing pace/funnel, renewals, occupancy, property operations, work orders/turns where available, actions and property-level finance rollups within authorization.

**Monitoring approach:** event-driven for critical property issues; daily property snapshot; 15–60-minute action/critical queue checks; weekly regional trend and ranking; monthly property review.

### P05 working rule examples

| ID | Data/change monitored | Consolidation and evaluation | Example condition | Mycroft → Winston → user |
|---|---|---|---|---|
| P05-01 Property exception ranking | Active findings across properties in region | Hourly update; daily stable ranking | Property crosses high-priority threshold or worsens rank due to new material findings | Winston presents a short ranked “where to focus” list, explaining each rank and change since previous briefing. |
| P05-02 Leasing pace gap by property | `FactLeasingPaceSnapshot`, property/term | Daily complete snapshots; weekly trend | Property pace below target by configured gap for 2 consecutive observations; escalates if deadline is near | Winston offers pace/remaining-time view and a recovery action template. |
| P05-03 Application bottleneck spread | Application stage events and current application state | 15–60-minute operational aggregation; daily trend | One stage backlog breaches count/age threshold at multiple properties or one property materially exceeds peer range | Winston separates local outlier from regional systemic issue and offers property drilldowns. |
| P05-04 Renewal deadline concentration | `FactRenewalEvent`, lease expiry/term | Daily look-ahead; hourly within critical window | High count/share of expiring leases have no current action/decision state within configured window | Winston gives property-level owner workload and deadlines; assignments require authorization. |
| P05-05 Property actions overdue | Action/task records | 15–60-minute | Several overdue actions at same property or critical action overdue | Winston gives owner, due date, finding context and escalation choices. |
| P05-06 Property data missing | Pipeline/snapshot coverage | Per pipeline; daily region summary | One or more properties lack expected snapshots, breaking peer comparison | Winston labels rank as incomplete and distinguishes low performance from missing data. |
| P05-07 Operational issue recurrence | Work-order/turn records if modeled | Daily aggregation; weekly trend | Similar high-priority problem repeats at same property inside a period | Winston surfaces repeat pattern and history for coaching/escalation. |
| P05-08 Regional improvement signal | Resolved findings + metric improvement | Weekly | Multiple properties recover from target gap or action backlog falls materially | Winston proactively reports positive outcomes and what intervention coincided with improvement, without asserting causality. |

**P05 UX behavior:** prioritize comparisons, coaching actions and follow-through. Include regional rollup and property drill-down, with filters for term and data confidence.

## 29.6 P06 — Property Manager

**Management question:** What needs attention today at my property, what is urgent, what is blocked, and what can I resolve locally?

**Primary data:** property-scoped leasing, applications, lease agreements, renewals, occupancy, turn/work-order data, open actions, source quality.

**Monitoring approach:** immediate critical transitions; 15-minute critical queue; hourly application/work queue aging; daily property briefing; weekly trend. Use property-local time for deadlines where available, but store timestamps in UTC.

### P06 working rule examples

| ID | Data/change monitored | Consolidation and evaluation | Example condition | Mycroft → Winston → user |
|---|---|---|---|---|
| P06-01 Daily property attention digest | Active findings for the property, relevant operational queues | On login and daily refresh; dynamic during day | Any new High/Urgent findings, overdue actions, or material changed metrics exist | Winston leads with “Since your last visit” and the 3–5 most relevant tasks; no repeated digest for unchanged low-priority items. |
| P06-02 Applications waiting too long | `FactApplication`, `FactApplicationStageEvent`, `DimLeaseStage` | Every 15–60 minutes; daily age buckets | Application exceeds stage-specific target and remains in a stage requiring property action | Winston lists authorized application references, stage, days waiting and next process step; sensitive applicant details are permission-gated. |
| P06-03 Lease handoff delay | Application/lease agreement state transitions | Event-driven; 15-minute aggregation | Approved/accepted application has not progressed to required lease preparation/execution state within SLA | Winston explains handoff stage and responsible team, and offers an internal follow-up task. Only enable if states/timestamps exist. |
| P06-04 Renewal follow-up due | `FactRenewalEvent` and lease expiration | Daily, hourly within configured imminent window | Renewal has no action/decision as expiry comes inside 30/14/7-day windows, configurable by policy | Winston presents prioritized renewal list and suggested contact/review task; does not send external communication automatically. |
| P06-05 Critical maintenance concern | Work-order priority/status/age | Event-driven for critical priority; 5–15-minute queue | Critical ticket unassigned, over response SLA, or unresolved past target | Winston surfaces issue and assignee; offers authorized reassignment/escalation. |
| P06-06 Turn or make-ready readiness risk | Turn tasks/status/ready-by date (requires richer schema) | Hourly within 7 days of ready-by; daily otherwise | Required turn tasks incomplete inside readiness threshold | Winston shows blocker and owner; if source data is absent, explicitly say the turn workflow is not connected. |
| P06-07 Occupancy/availability mismatch | Occupancy/inventory/lease data, where consistent | Daily after load | Occupied/available/leased classifications conflict or the expected inventory total does not reconcile | Winston presents a data-quality finding before a performance conclusion. |
| P06-08 Property operating metric movement | Property semantic metrics | Daily | Occupancy, pace or operating cost crosses governed property threshold | Winston explains the metric versus target and links to relevant work queues. |
| P06-09 Unresolved issue after action | Finding/action history and current source state | Hourly/daily | Assigned action completed but condition persists, or finding remains active beyond due date | Winston reopens the conversation with updated evidence and asks whether a second action is required. |

**P06 UX behavior:** optimize for next action, not analytics overload. User should see actionable records, owner, due date, relevant dashboard and a one-click path into Winston's explanation.

## 29.7 P07 — Leasing Operations Manager

**Management question:** Is the leasing machine operating as intended across the portfolio, where is the funnel leaking, and which interventions can improve lease-up?

**Primary data:** `FactProspect`, `FactLeadEvent`, `FactApplication`, `FactApplicationStageEvent`, `FactLeaseAgreement`, `FactLeaseEvent`, `FactLeaseChargeSchedule`, `FactRenewalEvent`, `FactLeasingPaceSnapshot`, `DimLeaseStage`, `DimAcademicTerm`, `DimProperty`, and marketing/source attributes where present.

**Monitoring approach:**
- Prospect/lead/application/lease status CDC continuously.
- 1–5-minute consolidation for local stage backlogs and high-impact lifecycle events.
- 15–60-minute pipeline aging evaluation.
- Daily cohort/funnel and pace snapshots after data completeness.
- Weekly stage conversion, property ranking, forecast risk and source mix.
- Monthly term/season review, rent/concession and renewal review.

### P07 working rule examples

| ID | Data/change monitored | Consolidation and evaluation | Example condition | Mycroft → Winston → user |
|---|---|---|---|---|
| P07-01 Funnel volume collapse | Prospect/lead/application events | Daily by property, channel and term; compare 7-day and 28-day windows | New qualified lead volume falls by configurable percentage versus seasonally comparable baseline for 2+ periods | Winston separates reduced lead volume from reduced conversion, identifies affected properties/channels and suggests demand investigation. |
| P07-02 Lead engagement slowdown | `FactLeadEvent` | 15–60-minute work queue; daily aggregate | Contacted/response/tour event rate falls or response-age breaches SLA, if timestamps and event types exist | Winston explains response backlog and stage handoff; offers team follow-up plan. Do not infer contact SLA where event semantics are incomplete. |
| P07-03 Funnel conversion deterioration | Prospect → tour → application → approval → lease cohorts | Daily cohort refresh after source complete; weekly persistence test | Conversion rate falls below baseline/target by material percentage with minimum cohort size | Winston identifies exact funnel transition with denominator, cohort, trend and property/lead source; does not compare mismatched cohorts. |
| P07-04 Application stage aging | Application and stage event history | 15–60-minute | Count/share over stage SLA breaches target at property/region, or individual critical application exceeds exception threshold | Winston creates grouped backlog finding and supports drilldown by stage, property and age. |
| P07-05 Application backlog growth | Current application status plus stage events | 15-minute micro-batch; hourly summary | Backlog in a stage grows faster than completed/advanced applications over 2–3 observations | Winston shows inflow/outflow, net queue growth and stage bottleneck; suggests owner/capacity review. |
| P07-06 Leasing pace gap | `FactLeasingPaceSnapshot`, property/term targets | Daily complete snapshots; weekly trend | Pace below term target by a threshold for 2 consecutive observations; escalation adjusted by time remaining | Winston explains required daily/weekly pace from now, current gap, properties contributing and confidence. |
| P07-07 Pace acceleration/deceleration | Current and prior pace snapshots | Daily; weekly trajectory | Pace improves/deteriorates by material amount across comparable snapshots | Winston reports trajectory change and links to actions or funnel evidence; positive news is also surfaced. |
| P07-08 Renewal exposure | `FactRenewalEvent` + lease expiration/cohort | Daily horizon scan; hourly when inside critical deadline | Expiring lease count/share without accepted/declined/assigned action exceeds policy threshold | Winston shows upcoming expiry cohort, pending status distribution and property workload; proposes prioritized follow-up. |
| P07-09 Concession outlier / effective rent movement | `FactLeaseChargeSchedule`, lease agreement and approved pricing policy (if modeled) | On lease/charge update; daily distribution review | Concession exceeds policy cap or effective rent deviates from approved comparable band | Winston explains gross/base rent versus concession/effective rent definitions; routes to authorized approval, never auto-approves. |
| P07-10 Lease execution leakage | Application/lease event sequence | Event-driven; daily cohort summary | Approved applications fail to reach signed/executed lease state in expected window | Winston identifies handoff loss, affected cohorts, status age and possible owner. Use “handoff delay” not “lost lease” unless confirmed. |
| P07-11 Lead-source quality shift | `FactProspect`, `FactLeadEvent`, marketing/source fields | Daily cohort; weekly trend | A channel's conversion or qualified application yield falls below baseline despite stable/increased lead volume | Winston explains source mix and conversion, avoiding spend/ROI claims unless cost/attribution data exists. |
| P07-12 Leasing forecast miss risk | Pace, funnel, remaining time, approved target model | Daily with complete snapshots; weekly scenario | Expected lease completion under approved method falls below target with confidence bound | Winston presents base/low/high scenarios and assumptions; user chooses intervention. |
| P07-13 Data anomaly in funnel counts | Prospect/application/lease joins and source run metadata | Per load and daily reconciliation | Duplicate, orphan, invalid stage sequence, missing property or term mapping exceeds tolerance | Winston warns that funnel comparisons are unreliable, lists affected source scope and routes to data owner. |

**P07 UX behavior:** the Leasing Operations Manager should see: new material changes since last review; funnel conversion and where loss occurs; stage aging/backlog; pace versus target; renewal deadline workload; concession/effective rent exceptions; and a short list of recommended interventions. A “why did this trigger?” answer must include numerator, denominator, cohort and snapshot timestamp.

## 29.8 P08 — Leasing / Business Analyst

**Management question:** Are the numbers trustworthy, what explains the pattern, and which properties/cohorts should be investigated?

**Primary data:** the same leasing facts as P07, plus source pipeline metadata, semantic definitions, mapping/quality information and comparison dimensions.

**Monitoring approach:** continuous data-change awareness; per-load validation; daily cohort/denominator reconciliation; weekly anomaly and trend exploration; monthly definition review. P08 receives more analytical findings than executive interruptions.

### P08 working rule examples

| ID | Data/change monitored | Consolidation and evaluation | Example condition | Mycroft → Winston → user |
|---|---|---|---|---|
| P08-01 Funnel reconciliation failure | Prospect/application/lease counts and stage transitions | Per successful load | Counts fail expected transition/reconciliation relationships beyond tolerance | Winston shows the failed equation, affected properties/terms and source records. User can create a data-quality ticket. |
| P08-02 Stage transition anomaly | `FactApplicationStageEvent` sequence | Event-driven and daily sequence validation | Invalid transition sequence, negative duration, duplicate transition, or missing prior state | Winston labels as data/process exception and offers sample evidence, not a performance alert. |
| P08-03 Cohort denominator instability | Funnel cohort membership and source refresh | Daily | Cohort size or inclusion logic changes materially between runs without expected correction/backfill marker | Winston explains why period-over-period conversion may no longer be comparable. |
| P08-04 Property/source outlier | Prospect and event attributes, property, channel, term | Daily screening; weekly stable threshold | Outlier conversion or volume versus peers after sample-size and seasonality filters | Winston offers property/channel compare and evidence; user confirms whether to investigate. |
| P08-05 Late-arriving or backfilled data | Event occurred time versus captured/loaded time, source run | Per ingestion batch; daily | Material historical rows arrive after a reporting snapshot and restate prior cohorts | Winston identifies restated periods, affected KPIs and whether prior briefing changed. |
| P08-06 Metric definition/source drift | Semantic definition version, mapping, view/model release metadata | On deployment/config change; daily health check | Metric mapping/definition changed or source field was remapped | Winston explains which reports and rules depend on it; rule owner approves any threshold recalibration. |
| P08-07 Missing property/term coverage | `DimProperty`, `DimAcademicTerm`, snapshots and event coverage | Per batch | Expected property-term combinations missing | Winston surfaces coverage matrix and suppresses misleading regional rankings. |

**P08 UX behavior:** provide traceability, denominators, data lineage, sample sizes, metric definitions, and reproducible filters. Winston should support analyst exploration but must not silently alter governed metric logic.

## 29.9 P09 — Marketing Analyst

**Management question:** Is demand changing, which channels are producing qualified prospects, and are we confusing lead volume with lead quality?

**Primary data:** lead/prospect records and events, campaign/channel/source attributes if present, property and academic term, applications and lease conversion. Marketing cost, impression, click and attribution data may be absent; ROI monitors are therefore conditional.

**Monitoring approach:** ingest event changes continuously; consolidate by source/campaign/property daily; evaluate 7/28-day rolling volume and conversion; weekly channel trend; monthly campaign review.

### P09 working rule examples

| ID | Data/change monitored | Consolidation and evaluation | Example condition | Mycroft → Winston → user |
|---|---|---|---|---|
| P09-01 Lead volume shock | `FactProspect`/lead records by source and property | Daily; compare rolling 7 days with 28-day baseline | Qualified lead volume falls or spikes beyond threshold and minimum sample size | Winston separates absolute volume and percent movement; offers property/channel breakdown. |
| P09-02 Channel mix shift | Lead source/channel classification | Daily; weekly stable trend | Source share shifts materially compared with recent or seasonal baseline | Winston shows gained/lost share and downstream application/lease conversion where available. |
| P09-03 Channel quality deterioration | Prospects/leads linked to application/lease outcomes | Daily cohorts; weekly | One channel retains volume but its application or lease conversion falls materially | Winston highlights quantity-versus-quality distinction; suggests investigation rather than assuming campaign failure. |
| P09-04 Campaign performance anomaly | Campaign ID, spend, impressions/clicks/outcomes only if connected | After campaign batch; daily/weekly | Cost per qualified lead or conversion rate breaches campaign target | Winston can calculate ROI only if spend and attribution completeness exist; otherwise “lead performance” only. |
| P09-05 Attribution coverage failure | Campaign/source fields and event joins | Per load | Unattributed or unmapped lead share exceeds tolerance | Winston qualifies source comparison and identifies missing mappings. |
| P09-06 Demand-to-leasing disconnect | Lead volume, applications and lease outcomes | Weekly | Demand grows but applications/leases do not follow across comparable cohorts | Winston identifies funnel transition and suggests checking response time, qualification or property-specific constraints as hypotheses. |

**P09 UX behavior:** avoid claiming a marketing campaign caused a leasing outcome unless attribution/experiment data supports it. Present channel, cohort, property, denominator and sample size.

## 29.10 P10 — University Partnership / P3 Manager

**Management question:** Are partnership commitments being met, are milestones approaching, and is there evidence that partner-related performance is changing?

**Primary data:** existing partnership entities and related property/occupancy/utilization data only where represented. The current model may not contain a complete obligation, contract clause, partner reporting, milestone evidence or SLA history. Monitors must be conditional on source coverage.

**Monitoring approach:** status changes event-driven; deadline scan daily and hourly in the final configured window; milestone rollup weekly; partnership review monthly/quarterly as defined by contract calendar.

### P10 working rule examples

| ID | Data/change monitored | Consolidation and evaluation | Example condition | Mycroft → Winston → user |
|---|---|---|---|---|
| P10-01 Partnership milestone approaching | Modeled milestone due date/status/owner | Daily horizon scan; hourly inside critical window | Milestone due in configured 30/14/7-day range and remains incomplete | Winston shows milestone, owner, partner, due date and missing evidence. If milestone data is absent, mark “not monitored”. |
| P10-02 Milestone overdue | Milestone status and due date | Daily | Due date passed and status is incomplete | Winston creates overdue finding and prepares internal follow-up. It does not infer contractual breach without clause and evidence data. |
| P10-03 Partner utilization/performance gap | Occupancy/utilization metrics mapped to partner, if modeled | Daily snapshot; weekly trend | Utilization or agreed performance metric below approved target for persistent observations | Winston displays actual versus agreed metric and period; user can request partner review. |
| P10-04 Partner reporting completeness | Required reporting items and received/evidence status, if modeled | Daily near submission deadline | Required input/evidence missing inside the submission window | Winston identifies missing element and owner. If repository/checklist does not exist, indicate feature dependency. |
| P10-05 Partner-linked operating risk | Partner-related property findings and milestones | Weekly | A property-level risk and partner milestone are both active and have an explicit relationship | Winston creates a linked review brief, clearly differentiating correlation from contractual cause. |

**P10 UX behavior:** make dates, contract/term context, evidence status and accountable owner prominent. Keep “contractual obligation” language disabled until obligation source and interpretation are governed.

## 29.11 P11 — Facilities / Maintenance Leader

**Management question:** What is urgent, where is the backlog building, what problems are recurring, and which teams/vendors need intervention?

**Primary data:** work-order facts and status history, priority, property, assigned technician/vendor, created/updated/due/closed times, turns/make-ready where supported, and vendor service metrics where available.

**Monitoring approach:** immediate event-based priority/status changes; 5–15-minute urgent queue; 15–60-minute regular SLA scan; hourly backlog aggregation; daily property rollup; weekly repeat-issue and vendor trend.

### P11 working rule examples

| ID | Data/change monitored | Consolidation and evaluation | Example condition | Mycroft → Winston → user |
|---|---|---|---|---|
| P11-01 Critical work order unassigned | Work-order insert or priority change | Immediate event + 5-minute reconciliation | Critical/high-priority order has no assigned owner after grace period | Winston shows issue age, property and assignment gap; offers permitted assignment/escalation. |
| P11-02 Response SLA breach | Work-order create/assignment/status timestamps | 5–15-minute monitor | Time to first response exceeds priority-specific SLA | Winston shows elapsed time and required response; the SLA must be configured and source timestamps validated. |
| P11-03 Resolution SLA breach | Work-order state transition history | 15–30-minute scan | Open item exceeds target resolution time by priority/category | Winston provides aging, owner and similar history; notifies only authorized ops team. |
| P11-04 Maintenance backlog growth | Open work-order counts/age buckets | Hourly by property/priority; daily trend | Open or aged backlog increases beyond count/share threshold for successive windows | Winston shows inflow, closure, net change and age distribution. |
| P11-05 Repeat issue | Issue category, unit/asset/location, property and prior records | Daily matching; weekly trend | Similar issue recurs in same location/asset within a configurable window and confidence threshold | Winston shows prior related work orders and a “possible recurring issue” finding; human validates match. |
| P11-06 Vendor SLA performance | Vendor-linked work orders and completion/response times | Weekly; monthly vendor scorecard | Vendor response or resolution misses exceed threshold with minimum sample size | Winston supplies numerator/denominator, category mix and trend. If vendor mapping is missing, data gap instead of performance claim. |
| P11-07 Turn readiness blocker | Turn task/status/ready-by data | Hourly in near-ready window; daily otherwise | Required maintenance task prevents turn completion near expected ready date | Winston groups by property and due date and offers owner follow-up. Requires turn task and unit status data. |
| P11-08 Safety/critical category recurrence | Work-order category/priority, if safety classifications exist | Event-driven and daily | Designated critical category or repeated severe issue emerges | Winston escalates according to policy. No safety classification should be inferred from free text alone without governed classification. |

**P11 UX behavior:** prioritize response and resolution. Show severity, elapsed time, owner, property/location, vendor, related issue history, and clear next step. Restrict resident or unit details to authorized roles.

## 29.12 P12 — Procurement / Vendor Manager

**Management question:** Are vendors performing, are commitments/renewals approaching, and are procurement obligations or spend controls at risk?

**Primary data:** current model can support some vendor-related operational history if vendor IDs are connected to work orders, and some project costs. Full purchase orders, invoices, sourcing events, parent contracts, renewals, approval chains and segregation-of-duties are known gaps.

**Monitoring approach:** daily deadlines and current vendor issue queue; weekly service/usage consolidation; monthly scorecard. Do not activate spend compliance or contract monitors until the necessary data and policy exist.

### P12 working rule examples

| ID | Data/change monitored | Consolidation and evaluation | Example condition | Mycroft → Winston → user |
|---|---|---|---|---|
| P12-01 Vendor work-order SLA deterioration | Vendor-linked work orders | Weekly, minimum sample count | Vendor response/resolution performance falls below target for comparable categories | Winston shows service metric and sample, separates vendor effect from property/category mix. |
| P12-02 Repeat vendor callback | Work orders and related repeat/callback markers | Daily matching; monthly trend | Same vendor has repeated return visits or reopened work orders for same issue | Winston surfaces possible quality concern with linked records; requires confirmation. |
| P12-03 Contract renewal deadline | Contract entity, renewal/expiry terms, owner (not fully modeled today) | Daily; hourly near expiry | Renewal deadline enters configured horizon with missing review/decision status | Winston provides deadline brief only after contract data source exists. Otherwise show “contract lifecycle not connected”. |
| P12-04 PO/invoice approval exception | PO, invoice, approval chain and budget line (schema gap) | Event-driven plus daily queue | Invoice or PO exceeds approval limit, lacks required approval or exceeds commitment | Not enabled until PO/invoice and approval-chain data exists; Winston must not invent procurement controls. |
| P12-05 Vendor concentration/spend exposure | Vendor master, contract and invoice spend (schema gap) | Monthly | Spend concentration, contract overlap or vendor exposure crosses policy threshold | Future capability; requires normalized vendor master and spend facts. |
| P12-06 Vendor master data quality | Vendor identity/mapping fields if present | Per load, daily | Duplicate or unlinked vendor identity affects reporting | Winston shows data-quality finding, not a vendor risk conclusion. |

**P12 UX behavior:** distinguish current operational service signals from future procurement-control features. The system should explicitly label unsupported PO/contract/invoice monitors as “not connected”.

## 29.13 P13 — Development / Capital Projects Leader

**Management question:** Which project is slipping or exceeding its approved plan, what changed, and what decision is required?

**Primary data:** capital project/project cost facts, budget/forecast, actual cost, milestones, property/legal entity and project owner where modeled. Commitment/change-order/approval details may be incomplete.

**Monitoring approach:** event-driven for forecast or milestone changes; daily active project scan; weekly cost/schedule review; monthly portfolio rollup. Material changes should trigger immediate evaluation after authoritative version/approval status is known.

### P13 working rule examples

| ID | Data/change monitored | Consolidation and evaluation | Example condition | Mycroft → Winston → user |
|---|---|---|---|---|
| P13-01 Forecast-at-completion overrun | Project forecast and approved budget baseline | On forecast update; daily active project check | Forecast exceeds budget by both amount and percentage tolerance | Winston shows approved baseline, latest forecast, variance, period and evidence. If baseline approval is absent, phrase as “forecast differs from stored budget”. |
| P13-02 Cost acceleration | Actual/project costs over time | Daily load; weekly trend | Recent cost rate materially exceeds planned curve or prior forecast | Winston explains actual versus planned trajectory and what data is included. |
| P13-03 Milestone slippage | Project milestone baseline and forecast/actual dates | Daily, hourly near milestone | Forecast date slips beyond tolerance or milestone becomes overdue | Winston shows baseline date, current expected date, days variance and dependent milestones where modeled. |
| P13-04 Forecast version shock | Project forecast lines/version history | On version publish | New forecast changes cost/schedule beyond materiality | Winston summarizes changed assumptions and affected project rollups; requests owner commentary. |
| P13-05 Missing project cost coverage | Project cost facts, property/project mappings and pipeline metadata | Per load, daily | Project has active forecast but missing actual/commitment coverage or stale feed | Winston marks financial progress incomplete and prevents false “under budget” reassurance. |
| P13-06 Project dependency risk | Explicit dependency/milestone relationship plus property/operational date | Daily | Predecessor delay makes successor milestone infeasible | Winston explains modeled dependency chain; if no relationship is recorded, only suggest a possible dependency for review. |
| P13-07 Portfolio capital concentration | Active projects and forecast exposure | Weekly/monthly | A small number of projects account for an outsized share of total forecast exposure or variance | Winston shows concentration and ranks decision items. |
| P13-08 Project action overdue | Project action/issues/approvals, if modeled | Daily | Required internal review or decision remains overdue | Winston prepares owner/decision brief. Approval routing itself requires workflow support. |

**P13 UX behavior:** always differentiate approved budget, current forecast, actuals, commitments and unapproved estimates. Never label forecast as actual spend or imply approval without an approval state.

## 29.14 P14 — Investor / Ownership Reporting

**Management question:** Is the information needed for ownership reporting complete, consistent, timely and supported by evidence?

**Primary data:** property/legal entity performance, finance facts, portfolio metrics, reporting calendar, data quality and report/run metadata. Ownership waterfalls, distributions, lender covenants and external disclosure control are known gaps in the current model.

**Monitoring approach:** daily source completeness for active reporting period; weekly report-readiness checks; monthly/quarterly cycle deadlines; material data restatement events should be re-evaluated.

### P14 working rule examples

| ID | Data/change monitored | Consolidation and evaluation | Example condition | Mycroft → Winston → user |
|---|---|---|---|---|
| P14-01 Reporting package completeness | Required reporting metric/data checklist and report-run metadata | Daily; more frequent inside submission window | Required property/entity/period metric missing or stale at package cutoff | Winston lists missing components, source owners and readiness status. Formal external package controls require future schema. |
| P14-02 Material metric restatement | Late-arriving/backfilled transactions or revised semantic snapshot | On restatement; daily check | Previously presented period metric changes beyond reporting materiality | Winston flags impacted reports/briefings and provides old/new values and source reason. |
| P14-03 Entity/period reconciliation gap | Property/legal entity, currency and period mappings | Per load and monthly | Expected entity coverage or currency consistency fails | Winston explains which figures are not comparable and routes data correction. |
| P14-04 Investor deadline approaching | Reporting calendar/obligation metadata (requires source) | Daily; hourly near deadline | Package or obligation due within configured horizon with missing sign-off/evidence | Winston presents deadline status only if calendar and approval records exist. |
| P14-05 Ownership metric movement | Finance/property performance rollups | Monthly/quarterly | Material movement in approved investor metrics | Winston prepares a factual narrative with metric definition, source status and period context. No distribution/waterfall calculation unless implemented. |
| P14-06 Disclosure approval/authorization gap | External package versions and approval records (schema gap) | On workflow event | Package lacks required approver or evidence at release | Future capability; cannot be enabled with current data alone. |

**P14 UX behavior:** emphasize completeness, period integrity, evidence, versioning and restrictions. A report-ready indicator must not be represented as formal disclosure certification unless an actual controlled workflow exists.

## 29.15 P15 — CIO / Data / Platform Administrator

**Management question:** Is Mycroft and the data platform observing the data reliably, processing it correctly, and presenting trustworthy information?

**Primary data:** SQL Server CDC/Change Tracking metadata, pipeline/run tables, data-quality checks, semantic layer refreshes, worker checkpoints, event/finding/rule execution tables, API health and notification deliveries.

**Monitoring approach:** telemetry continuously; heartbeat and queue checks every 1–5 minutes; deeper pipeline/source validation at each load; daily reconciliation; weekly reliability trend.

### P15 working rule examples

| ID | Data/change monitored | Consolidation and evaluation | Example condition | Mycroft → Winston → user |
|---|---|---|---|---|
| P15-01 CDC capture lag | CDC capture LSN/time versus current transaction log progress | 1–5-minute health check | Capture lag exceeds warning/critical threshold or worsens rapidly | Winston shows capture status, lag, impacted capture instances and whether findings may be delayed. |
| P15-02 CDC retention/checkpoint risk | Mycroft LSN checkpoint and CDC minimum valid LSN | 1–5-minute | Checkpoint approaches retention boundary or becomes invalid | Winston presents recovery urgency and affected tables; operator follows re-baseline/reconciliation runbook. |
| P15-03 Event backlog growth | Pending event count and oldest event age | 1–5-minute | Queue age/count exceeds SLO or grows across observations | Winston shows event rates, worker count, top event types and estimated impact. |
| P15-04 Worker processing failure | Event attempts, dead-letter, worker heartbeat | 1–5-minute | Repeated failure or dead-letter count above threshold | Winston groups by event type/table and supplies correlation IDs and retry status. |
| P15-05 Source pipeline failure/staleness | Pipeline run metadata and expected schedule | Per-run plus 5-minute missed-heartbeat scan | Failed run or expected completion missed | Winston identifies impacted metrics/rules and downstream persona workspaces. |
| P15-06 Semantic metric refresh failure | Semantic view/materialization refresh status if recorded | Per refresh; 5-minute health scan | Critical metric refresh failed or version mismatch | Winston marks dependent findings and dashboards unavailable/stale. |
| P15-07 Rule quality/latency anomaly | Rule execution duration, error, fire/suppression rate | 15–60-minute rollup; daily trend | Error rate or execution time exceeds baseline; rule suddenly fires 10× more often | Winston recommends rule review and shows example events/evidence. |
| P15-08 Notification delivery degradation | Delivery records by channel | 1–5-minute | Failure rate/retry backlog exceeds threshold | Winston reports in-app durable inbox status and channel degradation; no finding is lost because delivery failed. |
| P15-09 API/real-time transport failure | API health and SignalR connection/outbox telemetry | 1–5-minute | Sustained failure or reconnect storm | Winston explains that durable data remains available through API reconciliation while real-time hints are degraded. |
| P15-10 Data volume anomaly | Source row counts, historical baseline and batch metadata | Per batch; daily trend | Sudden zero/large volume change beyond tolerance | Winston shows affected source, last good run and impacted downstream rules. |
| P15-11 Monitor coverage gap | Source table registration versus implemented rule/source dependencies | Daily reconciliation and on deployment | A critical semantic metric depends on an unmonitored source or capture instance is disabled | Winston identifies blind spots before business users rely on the monitor. |
| P15-12 Unauthorized or unusual administrative change | SQL Audit/security event where configured | Event-driven security control | Capture configuration, rule policy or privileges changed outside approved process | Route through security/audit workflow; do not infer malicious intent from a single change. |

**P15 UX behavior:** Mycroft needs its own operational console: source coverage, CDC/CT checkpoints, worker backlog, rule health, finding/notification counts, retries, dead letters, latency percentiles and replay tools. P15 can see platform-level metadata but still requires authorization to inspect sensitive business payloads.

## 29.16 P16 — Legal / Risk / Compliance

**Management question:** Are modeled obligations, approvals, evidence and deadlines being satisfied, and can the organization demonstrate what happened?

**Primary data:** current model includes users/roles/permissions/scopes, audit and some operational/project data; a formal legal document repository, obligation register, approval/delegation model, evidence management and compliance case workflow are known gaps.

**Monitoring approach:** event-driven for permission/role and governed workflow changes; daily obligation/deadline scan; weekly open-item rollup; retain immutable audit history under configured policy. Do not attempt to infer legal interpretation from arbitrary row text.

### P16 working rule examples

| ID | Data/change monitored | Consolidation and evaluation | Example condition | Mycroft → Winston → user |
|---|---|---|---|---|
| P16-01 Access scope exception | User/role/permission/scope changes and audit records | Event-driven; daily exception review | A user gains/remains with scope outside approved role/organization policy, where policy mapping exists | Winston provides access-change evidence and routes to authorized administrator. It does not declare a legal violation without policy context. |
| P16-02 Segregation-of-duties conflict | Approval roles and action audit (requires complete approval model) | On permission/assignment/action change | Same actor is assigned incompatible create/approve/execute responsibilities | Future monitor; only enable when formal responsibility rules and action data exist. |
| P16-03 Required evidence missing | Obligation/case/document checklist (schema gap) | Daily; near deadline hourly | Required evidence remains missing at due date/window | Winston creates evidence-gap notice once repository and obligation model exist. |
| P16-04 Compliance deadline overdue | Obligation register, owner, due date and status (schema gap) | Daily/higher frequency near critical due date | Deadline passes without complete status/evidence | Future capability; cannot be reliably derived from generic notes or calendar text. |
| P16-05 Policy/audit trail change | Audit records for rule configuration, scope, permissions and workflow | Event-driven; daily digest | Material governance setting changed, policy version changed or evidence record altered | Winston shows actor, timestamp, old/new setting, related policy and audit reference. |
| P16-06 External reporting approval missing | Package version and approval workflow (schema gap) | On package submission; daily deadline scan | A release candidate lacks required approval | Future capability; do not label a report “non-compliant” without configured obligations. |

**P16 UX behavior:** evidence-first, read-only by default, controlled access, full audit lineage and careful language. Winston can summarize records and deadlines but must not provide a legal conclusion or assert a breach from incomplete data.

---

# 30. Cross-persona findings: one condition, multiple tailored experiences

A central requirement is to avoid creating one alert per persona. Mycroft should create a canonical finding and generate role-specific **presentations** and authorized audience deliveries.

## 30.1 Example: property leasing pace falling behind

**Underlying facts:** `FactLeasingPaceSnapshot` updates for Property A and academic term T. The latest complete snapshot shows pace below target. Application stage aging is also above tolerance.

**Mycroft processing:**
1. CDC detects the snapshot and related application changes.
2. Worker waits for the relevant source run to complete and checks `CURRENT` freshness and minimum completeness.
3. Daily semantic metric refresh produces pace, gap, required remaining pace, and stage backlog.
4. Rule `LEASE_PACE_GAP` fires after configured persistence; `LEASE_APP_AGING` fires for the stage backlog.
5. Correlation policy creates one parent finding `PROPERTY_LEASING_RECOVERY_RISK`, with both child findings as evidence.
6. Finding routes to the Property Manager and Leasing Operations Manager; Regional Manager receives the regional summary if policy thresholds are reached; P01/P02 receive aggregated portfolio/region view only if materiality warrants it.

**Winston for each persona:**
- P06 Property Manager: “You have a leasing recovery issue at this property. The pace gap is X, and Y applications are older than the stage target. Start with these applications and owners.”
- P07 Leasing Operations: “The pace gap is concentrated in the application-to-lease handoff. Here are the stage conversion and aging cohorts across properties.”
- P05 Regional Manager: “Two properties in your region are below pace; Property A contributes most of the gap. One action is overdue.”
- P02 COO: “Regional leasing performance is deteriorating in a small set of properties. The issue is primarily pipeline execution, not simply lead volume.”
- P01 Executive: “Portfolio pace remains X below target. The shortfall is concentrated in N properties. Two interventions are underway; one is overdue.”

**Resolution:** Mycroft closes the child and parent findings only after the relevant pace/backlog recovery conditions persist for the configured recovery window, or a permitted user resolves with a reason. A dismissed notification does not close the finding.

## 30.2 Example: financial variance may be caused by incomplete data

**Underlying facts:** a finance transaction batch is loaded, but one legal entity's source feed is missing.

**Mycroft processing:**
1. CDC captures rows, but `DataPipeline.Completed`/coverage control indicates incomplete entity coverage.
2. Finance semantic metric is marked `PARTIAL` or `UNCERTIFIED`.
3. Variance rule is not allowed to create a definitive negative-performance finding for the incomplete scope.
4. Mycroft creates `FINANCE_DATA_COVERAGE_GAP` and links dependent metrics/rules as suppressed or qualified.
5. CFO/FP&A sees the data quality finding; P15 sees the platform source failure.

**Winston for P03:** “The current expense variance is not reliable yet. One legal entity's feed has not completed. The displayed amount is provisional and should not be used for a portfolio conclusion.”

**Winston for P15:** “Finance capture completed for 3 of 4 expected entities. The missing entity is blocking the portfolio finance freshness check. Here are the source run and impacted semantic metrics.”

**Resolution:** data feed completes, completeness reconciles, metrics refresh, and the finance rule is re-evaluated. Mycroft then either opens the actual variance finding or records that the apparent movement was due to incomplete data.

## 30.3 Example: capital project forecast change

**Underlying facts:** a project forecast line changes materially.

**Mycroft processing:**
1. Change captured with source version, project, timestamp and actor where available.
2. Worker verifies whether the line belongs to a draft, submitted or approved forecast version.
3. Project actual/budget/forecast metrics are recomputed for that project.
4. Materiality rule compares to approved baseline only if approval semantics exist.
5. Mycroft creates or updates project cost exposure finding and routes detailed view to P13, summary to P03/P02/P01 as threshold warrants.

**Winston for P13:** “The latest submitted forecast is $X higher than the stored baseline, primarily in categories A and B. The forecast is not yet approved.”

**Winston for P03:** “A project forecast change affects the capital outlook for entity/period. Here is the amount and whether it changes the period forecast.”

**Winston for P01:** “A material capital exposure has emerged. Decision owner and due date are shown; detailed project assumptions are available to authorized users.”

**Resolution:** new approved forecast version, corrective action, or authorized closure with rationale.

## 30.4 Example: critical work order becomes overdue

**Underlying facts:** a work-order priority changes to Critical, or a critical record remains unresolved.

**Mycroft processing:** event-driven transition evaluation plus 5–15-minute open-item scan. The finding is grouped by work order and location, with a deadline timer. If multiple critical work orders accumulate, a property-level parent finding is created.

**Winston for P11:** detailed queue, SLA time, vendor/assignee, history and possible reassignment.

**Winston for P06:** property impact, what is required today, and whether the issue affects a turn or resident/occupied space if this is explicitly linked.

**Winston for P02/P05:** property/region critical backlog and unresolved ownership.

**Resolution:** source work-order status reaches a permitted terminal state and SLA/quality checks pass. A user acknowledgement alone does not resolve the issue.

## 30.5 Example: several metrics change after a data correction

A backfill changes prior-period prospects, leases and financial transaction values. Mycroft should recognize a restatement, not interpret every changed historic row as new current-period activity.

- CDC event metadata and source batch/run IDs identify a backfill where possible.
- Event normalizer distinguishes `occurredAt`, `capturedAt`, and `effectivePeriod`.
- Historical semantic snapshots are recomputed for impacted periods.
- Findings are updated with “recalculated/restated” evidence.
- Winston reports what changed in previously viewed metrics and which active findings changed.
- Notification policy sends one material restatement notice, not dozens of historical row notifications.

---

# 31. Consolidation, windows, baselines and condition design

## 31.1 Use the right grain for each monitor

Each rule must declare its evaluation grain. Common grains include:

- Record: one application, lease, renewal, work order or project milestone.
- Property + academic term: leasing pace, conversion and renewal risk.
- Property + date/period: occupancy, operating performance and daily backlog.
- Property + account + period: finance variance.
- Legal entity + account + period: finance/reporting controls.
- Region + property set + period: regional operations.
- Vendor + service category + rolling period: vendor performance.
- Project + forecast version: capital cost/schedule exposure.
- Portfolio + period: executive performance and concentration.
- User/team + due-date window: assigned workload/action backlog.

Never compare different grains or denominators without explicit transformation and documentation.

## 31.2 Recommended aggregation windows

| Window | Intended use | Example |
|---|---|---|
| Event-time / transition | A state change whose exact transition matters | Application approved; work-order priority becomes Critical |
| 5-minute micro-batch | Coalesce bursty events and update operational queue | Several applications move stages in a batch |
| 15-minute rolling | Short-latency workload and SLA monitoring | Critical open work orders, queue aging |
| 1-hour rolling | Operational backlog, event throughput, near-term exception count | Application stage backlog or worker event backlog |
| 24-hour / daily | Stable operational and business metrics | Leasing pace snapshot, receivables aging, lead volume |
| 7-day rolling | Direction and short-term trend | Lead volume, application aging, weekly work-order closures |
| 28/30-day rolling | Smoother demand/conversion and operating baselines | Lead-source performance; avoid if seasonality makes it misleading |
| Academic-term cohort | Lease-up/funnel/renewal performance | Prospects entering in a comparable term cohort |
| Period-to-date | Financial actuals and budget | Month-to-date actual vs budget |
| 3-period / 3-month | Run rate and sustained trend | Expense acceleration, NOI trend |
| Monthly/quarterly | Management/ownership review | NOI, capital exposure, partner performance |

The window is selected by domain and governed metric definition, not by one universal setting.

## 31.3 Baseline selection

Mycroft must not blindly compare the latest value to the previous value. Every rule must define the comparison baseline:

- Approved budget/target.
- Prior approved forecast version.
- Prior comparable period.
- Same academic term phase in a prior year, if available.
- Rolling average/median.
- Peer group or property cohort.
- SLA duration or contractual date.
- Initial/current approved project baseline.

Baseline identity and version must be included in evidence. If a baseline changes, the rule must record that change and evaluate whether findings should be recalculated.

## 31.4 Rule conditions should combine materiality and persistence

A robust business rule usually combines several controls:

- Absolute threshold: dollar amount, count, number of days, or rate gap.
- Relative threshold: percentage/ratio against target or baseline.
- Persistence: consecutive observations or elapsed time.
- Minimum population/sample size.
- Scope: property, region, account, term or portfolio.
- Data trust requirement: freshness, completeness, certification state.
- Time remaining: urgency increases near a deadline.
- Exemption/suppression: known seasonal shutdown, approved project pause, source maintenance or policy exception.

Example: “Leasing pace is below target” is too vague. A rule should say “For a complete property/term snapshot with at least N expected units and current source freshness, pace is at least 4 percentage points below the approved term curve for two consecutive daily observations; escalate if the term is inside the final configured portion of the lease-up window.”

## 31.5 Hysteresis and recovery

Every threshold rule must define recovery separately from breach. Example:

- Open Warning when pace gap is at or below -4 percentage points for 2 snapshots.
- Escalate to High when gap is at or below -7 points or time remaining drops below configured threshold.
- Recover only when gap is above -2 points for 2 snapshots.

This prevents a finding opening/closing repeatedly around one threshold. A user acknowledgement is not a recovery signal.

## 31.6 Source load completeness gates

For every consolidated metric, Mycroft must understand whether the source load is:

- Not started.
- In progress.
- Completed.
- Completed with warnings/partial coverage.
- Failed.
- Backfilled/restated.

If a data pipeline writes tables over several minutes, metric evaluation should generally wait for the run-complete marker or other authoritative completeness evidence. If source systems do not yet provide such a marker, Mycroft should use a conservative quiet period plus row-count/coverage reconciliation and label the result provisional. A quiet period alone is not proof of completeness.

## 31.7 Event coalescing rules

- Coalesce repeated changes to one aggregate during a short configured window.
- Keep transition sequence where order matters.
- Never collapse away a meaningful terminal transition (for example, a lease cancellation or critical priority change).
- Use batch/run IDs to group ETL-generated changes.
- Maintain raw change references for replay and evidence.
- Create a parent finding for a meaningful group, with child entities available through authorized drilldown.

## 31.8 Scheduled re-evaluation is mandatory

CDC does not detect the passage of time. Therefore Mycroft needs scheduled evaluation for:
- Stage aging.
- Renewal and contract deadlines.
- Work-order SLA breaches.
- Turn ready-by dates.
- Project milestone dates.
- Overdue actions.
- Stale data feeds.
- Upcoming reporting obligations.
- Findings that have not recovered within their expected window.

These monitors should run at an interval determined by urgency and volume, not depend on a new database update.

---

# 32. Finding composition and Winston user experience rules

## 32.1 A finding should answer six questions

Every finding presented to Winston should carry enough structured content to answer:

1. **What changed?** The observed event/metric transition.
2. **Why does it matter?** The business consequence or policy threshold.
3. **How do we know?** Evidence, metric definition, period, source timestamp and data trust.
4. **Who is affected or accountable?** Scope and authorized owner/audience.
5. **What should happen next?** Candidate actions and decision boundary.
6. **How will we know it is resolved?** Explicit recovery condition.

## 32.2 Finding title and message composition

Use a concise title with entity/scope and issue. Avoid generic titles such as “Alert 123” or “Something changed”.

Good examples:
- “Leasing pace is 5.2 points behind target at Property A”
- “12 applications have exceeded the stage-age target”
- “Month-to-date operating expenses exceed budget by $X”
- “Critical work order has exceeded its response target”
- “Finance data is incomplete for one legal entity”
- “Project forecast increased by $X against the stored baseline”

The summary should include value, comparison, period, last updated time and reason. It should not bury the uncertainty or freshness state.

## 32.3 Winston response modes

| Mode | Trigger | Winston behavior | User intent |
|---|---|---|---|
| Proactive interruption | New Critical/Urgent finding in user's authorized scope | Brief, direct notification with impact and immediate next action | “I need to know this now” |
| Home briefing | User opens Home/Briefing | Ranked top findings and changes since last visit | “What should I focus on?” |
| Contextual insight | User opens a property/finance/leasing/project page | Surface relevant findings in current scope | “What matters on this screen?” |
| Explain | User opens finding or asks why | Evidence, calculation, baseline, data trust and reason | “Why am I seeing this?” |
| Investigate | User asks a follow-up | Query authorized semantic data, compare cohorts, show drivers | “What is causing or contributing to it?” |
| Recommend | User asks what to do | Present policy-compatible options, owners, effort, expected outcome and risks | “What should I do?” |
| Prepare action | User selects an option | Draft task/assignment/report; show target owner and due date | “Prepare this for me” |
| Confirm/execute | Action needs approval | Display exact action, impact and required permission; request confirmation | “Do this” |
| Follow-up | Finding/action changes or a review checkpoint passes | Compare result with baseline and update user | “Did it improve?” |
| Close-out | Recovery condition met or user resolves with reason | Summarize outcome and evidence; retain history | “Is this finished?” |

## 32.4 Winston must distinguish observation, interpretation and hypothesis

A response should use clear language:
- “The snapshot shows…” for source facts.
- “The metric calculation indicates…” for semantic metrics.
- “This may be contributing…” for plausible but unproven relationships.
- “A review could test whether…” for hypotheses.
- “Recommended next step…” for proposed action.

Do not state “the marketing campaign caused the leasing decline” merely because both moved at the same time.

## 32.5 “Since you last looked” intelligence

Mycroft should maintain per-user or per-workspace briefing cursors for new findings, material finding updates, priority escalations, action due dates and recoveries. Winston can then say “Since your last review” without resending the whole backlog. The cursor must not affect the durable finding or another user's view.

## 32.6 Positive developments

Mycroft should report material improvement as well as problems:
- Pace recovered above the recovery threshold.
- Application backlog decreased materially.
- Renewal acceptance improved.
- NOI variance narrowed.
- Critical work order backlog cleared.
- Project forecast returned within tolerance.

Positive updates should normally appear in daily/weekly summaries, not high-priority interruptions. This helps Winston reinforce effective actions without training users to ignore alerts.

---

# 33. Functional requirements — persona monitoring, consolidation and rules

The following requirements extend the baseline requirements in section 21. IDs in the `MON` family identify monitoring-specific requirements. Each requirement should be tracked in the implementation backlog and acceptance suite.

## 33.1 Monitoring framework

| ID | Priority | Requirement |
|---|---|---|
| MON-001 | Must | Mycroft shall support separate change-capture, event-processing, micro-batch, scheduled-state and trend-monitoring cadences. |
| MON-002 | Must | Each monitor shall declare source tables/events, semantic metrics, grain, evaluation window, schedule, time zone basis, freshness requirement and completeness requirement. |
| MON-003 | Must | Each monitor shall declare whether it is event-transition, state-threshold, deadline, trend, anomaly, reconciliation or cross-domain correlation. |
| MON-004 | Must | Each monitor shall declare a business owner, technical owner, supported personas, authorized scope and remediation path. |
| MON-005 | Must | Mycroft shall distinguish technical row mutations from business findings. |
| MON-006 | Must | Mycroft shall coalesce bursty row changes into configured aggregate windows without losing required transition sequence or replay references. |
| MON-007 | Must | Mycroft shall support source-run/batch-completion markers and defer consolidated evaluation until required source completeness is established. |
| MON-008 | Must | Mycroft shall support scheduled re-evaluation for conditions that arise through passage of time. |
| MON-009 | Must | Every rule shall define breach, escalation, persistence, recovery, cooldown and insufficient-data behavior. |
| MON-010 | Must | Every aggregate metric finding shall include numerator, denominator, grain, comparison baseline, period and metric-definition version where applicable. |
| MON-011 | Must | Mycroft shall support absolute and relative materiality thresholds. |
| MON-012 | Must | Mycroft shall support minimum sample/population sizes and suppress unreliable comparisons. |
| MON-013 | Must | Mycroft shall support hysteresis or equivalent anti-flapping behavior. |
| MON-014 | Must | Mycroft shall support property, region, portfolio, academic term, legal entity, account, vendor, project and owner grains where data supports them. |
| MON-015 | Must | Mycroft shall distinguish `InsufficientData`, `Stale`, `Partial`, `Uncertified`, `Unavailable` and `NotMonitored` outcomes. |
| MON-016 | Must | A stale or incomplete upstream data state shall suppress or qualify downstream performance findings according to dependency policy. |
| MON-017 | Must | Mycroft shall support parent/child findings and many-to-many relationships between one business issue and multiple source events. |
| MON-018 | Must | The same canonical finding shall be presented differently to different personas without duplicating the underlying issue. |
| MON-019 | Must | Rule execution shall be idempotent for the same event/window/rule version. |
| MON-020 | Must | Rule evidence shall be retained with the rule version and source snapshot identifiers used at evaluation time. |
| MON-021 | Should | Mycroft should support baseline selection by budget, target, peer cohort, prior period, seasonal comparison, rolling baseline and approved forecast. |
| MON-022 | Should | Mycroft should support event coalescing by data pipeline run, aggregate ID, property, period and business domain. |
| MON-023 | Should | Mycroft should detect material backfills/restatements and re-evaluate impacted historical findings. |
| MON-024 | Should | Mycroft should detect data coverage gaps across expected property/term/entity combinations. |
| MON-025 | Should | Mycroft should support positive recovery/achievement findings with lower notification urgency than risks. |
| MON-026 | Should | Administrators should be able to simulate a rule against historical evidence before enabling it. |
| MON-027 | Should | Administrators should be able to run a rule in shadow mode, storing results without notifying users. |
| MON-028 | Could | Mycroft could recommend rule threshold recalibration based on observed false-positive/false-negative feedback, but changes must be approved and versioned. |

## 33.2 Persona and audience requirements

| ID | Priority | Requirement |
|---|---|---|
| MON-030 | Must | Each finding shall identify one or more relevant personas but shall still enforce user-specific role and scope at read time. |
| MON-031 | Must | Persona selection shall not grant additional authorization. |
| MON-032 | Must | Audience resolution shall consider entity scope, team ownership, role, subscription and escalation policy. |
| MON-033 | Must | A high-level parent finding shall not expose restricted child-record detail to an unauthorized recipient. |
| MON-034 | Must | Mycroft shall support role-specific wording, grouping and recommended actions for the same underlying finding. |
| MON-035 | Must | A user's dismissed notification shall not dismiss or resolve the shared finding for other users. |
| MON-036 | Must | Mycroft shall support owner, backup owner and escalation target where organizational data exists. |
| MON-037 | Should | Mycroft should support cross-persona handoff summaries with source evidence and action history. |

## 33.3 Winston experience requirements

| ID | Priority | Requirement |
|---|---|---|
| MON-040 | Must | Winston shall retrieve a personalized attention briefing from Mycroft for the active persona and authorized scope. |
| MON-041 | Must | Winston shall explain each finding's reason, metric, comparison, scope, period, freshness and rule basis. |
| MON-042 | Must | Winston shall provide authorized drill-down to supporting records and semantic metrics. |
| MON-043 | Must | Winston shall distinguish source fact, calculated result, interpretation, hypothesis and recommendation. |
| MON-044 | Must | Winston shall explain what condition would resolve the finding. |
| MON-045 | Must | Winston shall retrieve related/parent/child findings to avoid fragmented explanations. |
| MON-046 | Must | Winston shall show what changed since the user's last briefing without changing the underlying finding state. |
| MON-047 | Must | Winston shall support authorized acknowledge, assign, snooze, feedback and action-preparation operations. |
| MON-048 | Must | Winston shall ask for user confirmation before material or externally visible actions. |
| MON-049 | Must | Winston shall not claim that an action was executed until the action service confirms success. |
| MON-050 | Must | Winston shall continue to use current server-side authorization for evidence retrieval and action execution. |
| MON-051 | Should | Winston should summarize positive outcomes and successful recoveries. |
| MON-052 | Should | Winston should prepare daily, weekly, monthly and meeting/review briefs from relevant findings. |
| MON-053 | Should | Winston should present structured choices with expected impact, risk and dependencies where supportable. |
| MON-054 | Could | Winston could support natural-language monitor investigation requests, but only through approved query templates and authorized semantic metrics. |

## 33.4 Quality and operations requirements

| ID | Priority | Requirement |
|---|---|---|
| MON-060 | Must | Mycroft shall monitor event capture lag, worker lag, oldest pending event, event throughput and dead-letter count. |
| MON-061 | Must | Mycroft shall monitor CDC retention/checkpoint validity or Change Tracking minimum valid version. |
| MON-062 | Must | Mycroft shall monitor source pipeline freshness and expected completion. |
| MON-063 | Must | Mycroft shall monitor notification delivery failures separately from finding lifecycle. |
| MON-064 | Must | Mycroft shall support a controlled re-baseline/replay path after capture checkpoint loss. |
| MON-065 | Must | Mycroft shall record why a rule was suppressed, not applicable or unable to evaluate. |
| MON-066 | Must | Mycroft shall provide a monitor coverage inventory showing source dependencies, enabled status and last successful evaluation. |
| MON-067 | Should | Mycroft should provide rule fire-rate, suppression-rate, feedback and recovery analytics to administrators. |
| MON-068 | Should | Mycroft should support canary deployment of new rule versions to a limited persona/property scope. |
| MON-069 | Should | Mycroft should provide shadow-vs-live comparison before a rule version is promoted. |

---

# 34. First implementation backlog by business value and data readiness

The following sequence avoids attempting to build every monitor before proving the usefulness of the core pattern.

## Sprint group A — Trust and foundational context

1. Source registry: table/change source, capture mechanism, owner, sensitivity and expected cadence.
2. Pipeline-run completeness model and last-successful-refresh semantics.
3. Mycroft worker checkpoint and capture-health dashboard.
4. Event normalization and correlation IDs.
5. Canonical rule execution result including insufficient-data outcomes.
6. Finding/evidence/audience/notification data model.
7. Winston briefing and finding-explanation tools.

**Demonstration:** Winston can tell a user that a metric is stale and explain which feed is missing, without producing a misleading performance alert.

## Sprint group B — Leasing proof of value

1. Application stage aging from `FactApplication` and `FactApplicationStageEvent`.
2. Application backlog by property/stage/term.
3. Leasing pace gap from `FactLeasingPaceSnapshot` and approved target.
4. Renewal deadline exposure from `FactRenewalEvent` plus lease expiry.
5. Funnel conversion from prospect/lead/application/lease cohorts.
6. Parent finding for property-level leasing recovery risk.
7. Winston persona presentations for P06, P07, P05 and P02.

**Demonstration:** a synthetic leasing scenario changes; Mycroft captures, waits for complete data, evaluates, groups and routes a finding; Winston provides role-specific explanations and action preparation; later data recovery resolves the finding.

## Sprint group C — Finance and executive value

1. Finance batch completeness and period coverage.
2. Actual-to-budget variance with amount and percent thresholds.
3. NOI movement and variance decomposition.
4. Forecast version drift if version metadata exists.
5. Receivables aging and unapplied cash backlog.
6. Executive and CFO briefing composition.
7. Financial stale/partial data suppression.

**Demonstration:** an incomplete finance load is blocked from producing a false variance alert; after completion, a material variance is detected and explained by Winston.

## Sprint group D — Operations and capital

1. Critical work-order aging and unassigned critical items.
2. Work-order backlog growth and repeat issue matching.
3. Turn readiness if detailed status history exists.
4. Project cost exposure and forecast change.
5. Project milestone slip and overdue action checks.
6. COO, Facilities, Regional and Project Leader handoffs.

## Sprint group E — expanded personas and governance

1. Marketing channel mix and conversion quality.
2. Partnership milestone/deadline monitors after source coverage verification.
3. Vendor scorecards limited to modeled relationships.
4. Investor package completeness and restatement monitoring.
5. Legal/Risk permission and audit-change monitors.
6. Full procurement/contract/approval and legal evidence monitors only after data model additions.

---

# 35. Synthetic demonstration scenarios for product validation

The proof of concept should include repeatable synthetic scenarios. They make it possible to demonstrate that Mycroft is not merely an alert list, but a continuous business intelligence partner for Winston.

## Scenario 1 — Application backlog quietly builds

- Begin with a healthy synthetic property and term.
- Insert a batch of applications with a concentrated group in one stage.
- Ensure the batch is marked complete.
- Advance time in the test clock so stage-age thresholds are crossed.
- Mycroft creates a grouped stage-aging finding, not one notification per row.
- Winston for P07 explains the bottleneck; P06 sees the specific authorized work queue; P05 sees the property compared with peers.
- Move applications forward and verify recovery hysteresis before resolving.

## Scenario 2 — Leasing pace decline with incomplete source data

- Update pace snapshots for most properties but omit one expected property.
- Mycroft detects incomplete coverage and suppresses a definitive regional pace alert.
- Winston says the regional comparison is incomplete and identifies missing data.
- Load the missing snapshot.
- Mycroft recomputes the complete pace aggregate and determines whether a true pace shortfall exists.
- Winston updates the briefing without duplicating the finding.

## Scenario 3 — Renewal deadline risk

- Create expiring leases with mixed renewal statuses and deadlines.
- Run daily deadline scan.
- As deadlines move inside 30, 14 and 7-day windows, urgency increases according to rule policy.
- Winston prepares a prioritized list and internal follow-up tasks.
- Update accepted/declined statuses and confirm finding count and urgency fall.
- Verify that a notification dismissal does not alter lease status or resolve the underlying condition.

## Scenario 4 — Finance variance hidden by incomplete entity load

- Load actual financial transactions for all but one expected entity.
- Mycroft marks the semantic period partial and suppresses the business variance finding.
- P03 sees a data-quality warning; P15 sees the pipeline failure.
- Complete the missing entity load.
- Recompute variance and open a material finding only if the threshold is truly breached.
- Winston explains actual, budget, variance, period and contributors.

## Scenario 5 — Expense run-rate deteriorates across three periods

- Load three comparable periods with gradually increasing expense actuals.
- Mycroft uses the configured run-rate model and seasonal/completeness gates.
- First observation generates no alert; second may generate a watch; third crosses warning/high threshold.
- Winston explains the trajectory and top account/property contributors.
- Load corrective period results and verify recovery requires configured persistence.

## Scenario 6 — Project forecast submitted but not approved

- Create draft/submitted forecast version with material cost increase.
- Mycroft detects the change and labels the finding “submitted forecast differs from baseline”.
- Winston for P13 explains status and cost categories; P03 sees potential outlook impact; P01 sees a summary only if materiality qualifies.
- Approve or reject the version through a simulated authorized workflow.
- Ensure language changes only when state changes are recorded.

## Scenario 7 — Critical work order escalates

- Create high/critical work order with no owner.
- Mycroft detects the critical transition and starts the response SLA timer.
- Winston notifies the authorized maintenance leader and property manager.
- User assigns an owner; Mycroft continues to track response and resolution conditions.
- If overdue, escalate per policy; if closed and verified, resolve.

## Scenario 8 — Data backfill changes previously reported results

- Load a historical correction affecting a prior term/period.
- Mycroft detects late-arriving/backfilled data via run metadata or effective dates.
- Recompute only impacted cohorts/periods.
- Update existing findings and briefing cursors with a restatement note.
- Winston tells P08/P03/P14 which historical metrics changed and why, rather than treating it as new current activity.

## Scenario 9 — Vendor pattern emerges from work-order history

- Simulate work orders linked to the same vendor/category with repeat callback outcomes.
- Mycroft waits for sufficient sample size and compares like categories.
- P11 sees service quality trend; P12 sees vendor scorecard only if relationship coverage and access exist.
- Winston labels as a possible vendor performance concern, not a confirmed contractual breach.

## Scenario 10 — Mycroft loses its CDC checkpoint safety margin

- Pause the capture worker or reduce throughput in a controlled test.
- Mycroft health monitor detects backlog growth and retention risk.
- P15 receives operational alert; business findings show detection degradation where material.
- Restore worker and verify replay/reconciliation, no duplicate findings and no silent gap.

---

# 36. Rule governance and quality lifecycle

## 36.1 Rule lifecycle

1. Proposed — business owner describes the risk/use case.
2. Data assessed — source coverage, metric definition, grain and freshness validated.
3. Designed — condition, threshold, audience, action and recovery defined.
4. Tested — historical/synthetic tests run, including edge and missing-data cases.
5. Shadow — evaluations stored without user notification.
6. Approved — designated business and technical owners sign off.
7. Active — version is enabled for defined scopes.
8. Tuned — thresholds adjusted through a new immutable version.
9. Deprecated — no longer used, with successor/retirement reason.

## 36.2 Feedback signals

Winston should collect feedback with controlled categories:
- Useful and timely.
- Useful but too late.
- Not relevant to my role.
- Duplicate of another finding.
- False positive / threshold too sensitive.
- Missing context or evidence.
- Suggested action not practical.
- Already known / already being handled.
- Positive outcome / intervention helped.

Feedback is an input to rule-quality analysis, not a direct automatic threshold update.

## 36.3 Rule-quality metrics

- Finding precision proxy: share marked useful/confirmed.
- False-positive feedback rate.
- Duplicate/suppressed notification rate.
- Median time from source event to finding.
- Median time from finding to acknowledgement/action.
- Median time to verified recovery.
- Reopen/recurrence rate.
- Share of findings with sufficient evidence.
- Share of monitored scopes with current data.
- Rule fire-rate drift after a release.

Do not use “user ignored the notification” as proof the finding was false. It may be poorly timed, misrouted or important but not actionable by that user.

---

# 37. Critical data requirements and schema enhancements by monitor family

Before implementing a monitor, Mycroft must confirm these fields exist and have consistent semantics. If they do not, the monitor must be marked unavailable or a schema enhancement requested.

| Monitor family | Minimum data required | Existing Campus Insights coverage / gap | Consequence if absent |
|---|---|---|---|
| Application stage aging | Application public identity, current stage, stage-entered timestamp/history, property, academic term, status | `FactApplication`, `FactApplicationStageEvent`, `DimLeaseStage`, property/term dimensions are present in concept | No trustworthy age/SLA calculation; show backlog count only if current state is reliable |
| Leasing pace | Snapshot date, actual leases/pace measure, target/curve, term, property, inventory/denominator | `FactLeasingPaceSnapshot`, `DimAcademicTerm`, `DimProperty` | Cannot determine pace gap without agreed target and denominator |
| Funnel conversion | Stable prospect/application/lease linkage, cohort date, event types, property/term/source | Prospects, lead events, applications, leases exist in concept; verify linkage and stage semantics | Conversion rates may be invalid if entities cannot be linked/cohorted consistently |
| Renewals | Lease expiry date, renewal status, event timestamp, offer/action status, property/term | `FactRenewalEvent` exists in concept; verify full expiry/action coverage | Deadline monitor must be limited to modeled renewal states |
| Effective rent/concessions | Base rent, charge schedule, concession value/type/period, start/end dates, approval state if applicable | `FactLeaseChargeSchedule`, lease agreement | Cannot claim policy breach without approved pricing/concession rules |
| Financial actuals | Account, amount/sign, currency, transaction/effective date, entity/property, period, source/final status | `FactFinancialTransaction`, `DimAccount`, calendar/currency/entity | Must validate transaction semantics and source finality before financial alerts |
| Budget comparison | Budget amount, version, effective period, scope, approval/published state | `FactBudgetLine`; verify version/approval semantics | Only compare to stored budget; do not call it approved baseline without evidence |
| Forecast drift | Forecast amount, version, scope, period, status, version timestamp | `FactForecastLine`; formal governance may be incomplete | Phrase as change to stored forecast; no “approved forecast” assertion |
| Receivables aging | Balance, due date/age basis, customer/account scope, snapshot date, currency | `FactReceivableSnapshot`; verify aging and customer mapping | Can report snapshot balance, not aging buckets if due dates are unavailable |
| Cash application | Cash receipt/reference, amount, applied amount/status, receipt date, target account | `FactCashApplication`; verify unmapped/unapplied semantics | Cannot reliably calculate unapplied backlog without amount/status semantics |
| Work-order SLA | Priority, created, assigned/first response, closed, due target, property, owner, category | Work-order domain exists conceptually; verify exact status history/fields | Only show status/age if reliable timestamps exist; no SLA claim without policy and timestamps |
| Turn readiness | Unit, move-in/ready date, task list, status and completion timestamps | Detailed inventory status history is a known gap | No unit-ready guarantee; show “turn workflow data not connected” |
| Marketing channel | Source/campaign, created date, qualified status, lead-event linkage and conversion link | Marketing and prospect/event areas exist; validate attribution | Report lead volume/source only; do not report campaign ROI or causality |
| Partnership milestones | Partner ID, obligation/milestone, due date, owner, status, evidence | Some partnership area exists; full obligation model uncertain | No contractual deadline alert without authoritative obligation record |
| Vendor scorecard | Vendor ID, service category, linked work orders, response/close time, SLA and sample size | Some vendor/work order relation may exist; verify | Report operational counts only, not contractual vendor performance |
| Procurement controls | PO, invoice, contract, vendor parent, sourcing, approval chain, commitments | Known schema gaps | Disable approval/spend compliance monitors until model is extended |
| Capital project exposure | Project, approved budget baseline, forecast version, actual/commitment distinction, milestone baseline | Project/capital facts exist; validate approved baseline and commitments | Report stored forecast/cost movement; avoid commitment/overrun claims without definitions |
| Investor reporting | Ownership entity, package checklist, reporting calendar, approval and distribution/waterfall data | Known gaps in distributions/waterfalls/covenants/disclosure controls | Limit to data completeness and performance rollups; do not claim formal investor reporting readiness |
| Legal/compliance | Obligation, clause/policy version, due date, owner, evidence, approval and case status | Legal evidence repository and formal workflow are known gaps | Do not infer compliance status from generic records or free text |
| Data pipeline | Source ID, run ID, start/end, expected schedule, success/partial/failure, row counts, coverage | Pipeline/data quality metadata exists in concept | Without expected cadence and completion semantics, freshness cannot be objectively evaluated |
| Access/security | User/role/scope changes, actor, timestamp, policy mapping and audit event | User/role/permission/scope and audit areas exist in concept | Can report changes; cannot assert policy violation without defined control matrix |

---

# 38. Final monitoring recommendation

The correct way to think about Mycroft is not “watch every table and alert when a row changes.” It is:

1. **Observe broadly:** capture changes from important SQL sources, plus semantic/application events.
2. **Understand the source:** know whether the change is a business event, a bulk load, a correction, a draft update or a final state.
3. **Consolidate deliberately:** aggregate changes at the right business grain and on the right time window.
4. **Evaluate with context:** apply targets, baselines, materiality, sample size, persistence, deadlines and data-trust gates.
5. **Create findings sparingly:** only when a meaningful condition exists, and update a continuing finding rather than generating repeated alerts.
6. **Route intelligently:** one canonical finding, multiple authorized persona-specific views.
7. **Let Winston collaborate:** explain, investigate, suggest, prepare and follow up.
8. **Close the loop:** measure the actual condition and confirm recovery, rather than treating an acknowledgement as resolution.

The first release should prove this cycle with application aging, leasing pace, renewal deadline exposure and data-quality trust gates. Once users experience Mycroft finding a genuine issue, Winston explaining it with evidence, and Mycroft later confirming that the issue improved, the foundation is in place to expand across finance, operations, capital, marketing and the remaining personas.

---

# Appendix D — Source and technical references

The SQL Server capture strategy should be checked against the actual engine edition, version and hosting model. Microsoft documentation for the platform features is maintained at:

1. SQL Server Change Data Capture: https://learn.microsoft.com/en-us/sql/relational-databases/track-changes/about-change-data-capture-sql-server
2. Enable and disable Change Data Capture: https://learn.microsoft.com/en-us/sql/relational-databases/track-changes/enable-and-disable-change-data-capture-sql-server
3. Change Data Capture capture and cleanup jobs: https://learn.microsoft.com/en-us/sql/relational-databases/track-changes/administer-and-monitor-change-data-capture-sql-server
4. SQL Server Change Tracking: https://learn.microsoft.com/en-us/sql/relational-databases/track-changes/about-change-tracking-sql-server
5. Change Event Streaming: https://learn.microsoft.com/en-us/sql/relational-databases/track-changes/change-event-streaming/overview-change-event-streaming
6. SQL Server 2025 edition feature matrix: https://learn.microsoft.com/en-us/sql/sql-server/editions-and-components-of-sql-server-2025
7. Temporal tables: https://learn.microsoft.com/en-us/sql/relational-databases/tables/temporal-tables
8. Transactional outbox pattern: https://learn.microsoft.com/en-us/azure/architecture/databases/guide/transactional-out-box-cosmos

The business monitor catalogue is a proposed functional design based on the Campus Insights synthetic schema and persona workflows described in the project. Every monitor must be validated against the actual deployed DDL, actual semantic definitions, data quality, source completion semantics, and user authorization before implementation or activation.

---

# Version 1.2 — Expanded persona-specific event and monitoring catalogue

**Version:** 1.2 — Additional persona-specific monitoring scenarios  
**Date:** 7 December 2026  
**Relationship to v1.1:** This version preserves the complete v1.1 specification and adds a deeper event catalogue. The new examples are additive; they do not silently replace the earlier requirements.

## 34. Purpose of this extension

This extension adds a second, more operationally detailed layer of examples for each of the 16 personas. It focuses on the specific data changes and state transitions Mycroft should watch, the cadence at which it should consolidate them, the business condition that should create or update a finding, and the experience Winston should provide.

The examples are proposed monitor designs, not claims that every source field or workflow already exists in the current synthetic schema. Where the current data model does not contain a required timestamp, approval state, obligation, contract, unit-level readiness record, campaign spend feed, or other source, the monitor must be marked **Not currently supported** until the model is extended and populated. Mycroft must never manufacture a condition from missing evidence.

### 34.1 Reading the examples

Each example includes:
- **Data/source:** likely source tables or semantic datasets. Names are grounded in the current Campus Insights model where known; conditional sources are explicitly described.
- **Cadence:** when Mycroft should evaluate the condition, separate from CDC capture latency.
- **Consolidation:** the grain/window used to avoid row-level alert noise.
- **Condition:** a candidate rule predicate; production thresholds must be governed and calibrated.
- **Winston experience:** what the user should see, ask, investigate or do.

### 34.2 Common event-to-finding pipeline

1. CDC captures the changed row version and operation metadata.
2. Mycroft normalizes the change into a source-change event with capture instance, LSN/sequence, source key, operation, changed columns and processing metadata.
3. A domain adapter resolves the change into business context and GUID PublicIds. BIGINT surrogate keys remain internal and must never appear in client-facing payloads.
4. The relevant monitor decides whether to evaluate immediately, wait for a source batch-complete marker, or include the change in a micro-batch.
5. The monitor evaluates the governed semantic definition, source freshness, completeness, sample size and authorization scope.
6. Mycroft creates or updates a durable finding with evidence, metric values, rule version, lifecycle and audience candidates.
7. The audience resolver selects only authorized personas/users. Winston receives a structured finding and relevant evidence references.
8. Winston explains the issue, answers questions and offers permission-compatible actions. A notification dismissal does not resolve the finding.
9. Mycroft re-evaluates recovery, recurrence and escalation conditions until the finding is resolved or formally closed.

### 34.3 Cadence conventions

| Cadence | Intended use |
|---|---|
| CDC continuous/asynchronous | Capture selected table changes without synchronous business logic in DML triggers |
| Event-driven | Evaluate important state transitions promptly after required source changes arrive |
| 5–15 minute micro-batch | Coalesce bursts, reconcile related changes, and evaluate short operational SLAs |
| 15–60 minute operational scan | Aging queues, upcoming deadlines and work-in-progress conditions |
| Daily complete-snapshot scan | Leasing pace, receivables aging, operational backlog and source freshness |
| Weekly cohort/trend scan | Conversion, recurring defects, vendor performance and cross-property comparisons |
| Monthly/period-complete scan | Actual-vs-budget, NOI, forecast, asset and investor reporting |
| Expected-event scan | Detect something that should have happened but has not happened by its due time |

All time-based rules must use the business entity's relevant timezone/calendar. Academic term milestones, fiscal periods, contract deadlines and operational SLAs are different clocks and must not be conflated.


## P01 — Executive Leadership: additional working examples

**Additional examples in this section:** 6. These supplement the persona-specific examples already in v1.1.

### P01-X01 — Portfolio risk concentration shift

- **Data/source:** Leasing pace snapshots; occupancy; NOI; receivables; work orders; capital projects.
- **Evaluation cadence:** Refresh after complete domain snapshots; hourly materiality scan; daily briefing.
- **Consolidation and grain:** Consolidate by property, region and portfolio; rank contributors by impact and persistence; suppress duplicate child alerts.
- **Candidate event rule:** Two or more risk dimensions worsen in the same property/region, or one property crosses a portfolio materiality threshold; require complete source periods.
- **Mycroft finding behavior:** Create a finding only when the condition is supported by sufficiently fresh, complete data. Update an existing finding when it is the same underlying issue; create a recurrence relationship if it reappears after recovery. Record rule version, evaluation time, source watermark, metric definition, affected entity PublicIds, and evidence references.
- **Winston / UX behavior:** Winston presents one portfolio-level issue with contributing properties, trend, exposure range and the executive decision potentially required; offer drill-down and a decision brief.
- **Action boundary:** Winston may explain, investigate, draft a task or prepare a permitted workflow. Material financial, legal, personnel, procurement or external communications actions require the relevant authorization and explicit human confirmation.

### P01-X02 — Performance divergence between regions

- **Data/source:** Regional leasing, occupancy, NOI, expense and action status.
- **Evaluation cadence:** Daily rollup; weekly comparative analysis.
- **Consolidation and grain:** Compare like-for-like property cohorts and terms; do not compare unlike assets without normalization.
- **Candidate event rule:** A region materially diverges from portfolio trend for two comparable periods, after seasonality and data completeness checks.
- **Mycroft finding behavior:** Create a finding only when the condition is supported by sufficiently fresh, complete data. Update an existing finding when it is the same underlying issue; create a recurrence relationship if it reappears after recovery. Record rule version, evaluation time, source watermark, metric definition, affected entity PublicIds, and evidence references.
- **Winston / UX behavior:** Winston identifies where divergence is occurring, what metrics differ, and which regional leader owns follow-up.
- **Action boundary:** Winston may explain, investigate, draft a task or prepare a permitted workflow. Material financial, legal, personnel, procurement or external communications actions require the relevant authorization and explicit human confirmation.

### P01-X03 — Strategic target no longer achievable

- **Data/source:** Leasing pace, remaining inventory, days to term start, renewal status.
- **Evaluation cadence:** Daily during active leasing; weekly outside critical window.
- **Consolidation and grain:** Calculate required weekly pace against trailing actual pace and eligible inventory; recalculate when inventory or term dates change.
- **Candidate event rule:** Required remaining lease velocity exceeds recent demonstrated capacity or available inventory cannot support target.
- **Mycroft finding behavior:** Create a finding only when the condition is supported by sufficiently fresh, complete data. Update an existing finding when it is the same underlying issue; create a recurrence relationship if it reappears after recovery. Record rule version, evaluation time, source watermark, metric definition, affected entity PublicIds, and evidence references.
- **Winston / UX behavior:** Winston explains the gap between target and feasible trajectory, states assumptions, and offers scenario analysis.
- **Action boundary:** Winston may explain, investigate, draft a task or prepare a permitted workflow. Material financial, legal, personnel, procurement or external communications actions require the relevant authorization and explicit human confirmation.

### P01-X04 — Unplanned financial exposure cluster

- **Data/source:** Budget variance, forecast revisions, project commitments, receivables.
- **Evaluation cadence:** After finance/project loads; daily material exposure scan.
- **Consolidation and grain:** Aggregate by legal entity, property, account and project; avoid double counting committed and actual amounts.
- **Candidate event rule:** Several individually moderate exposures aggregate above executive threshold, or one exposure threatens a strategic commitment.
- **Mycroft finding behavior:** Create a finding only when the condition is supported by sufficiently fresh, complete data. Update an existing finding when it is the same underlying issue; create a recurrence relationship if it reappears after recovery. Record rule version, evaluation time, source watermark, metric definition, affected entity PublicIds, and evidence references.
- **Winston / UX behavior:** Winston summarizes gross and net exposure, avoids presenting unapproved forecasts as final, and offers contributor drill-down.
- **Action boundary:** Winston may explain, investigate, draft a task or prepare a permitted workflow. Material financial, legal, personnel, procurement or external communications actions require the relevant authorization and explicit human confirmation.

### P01-X05 — Repeated failure to close executive actions

- **Data/source:** Action assignments, due dates, status transitions, linked findings.
- **Evaluation cadence:** Hourly due-date scan; daily leadership digest.
- **Consolidation and grain:** Group by accountable owner, originating finding and age; preserve individual action records.
- **Candidate event rule:** Multiple high-priority actions owned by the same accountable group become overdue or repeatedly reopen.
- **Mycroft finding behavior:** Create a finding only when the condition is supported by sufficiently fresh, complete data. Update an existing finding when it is the same underlying issue; create a recurrence relationship if it reappears after recovery. Record rule version, evaluation time, source watermark, metric definition, affected entity PublicIds, and evidence references.
- **Winston / UX behavior:** Winston provides a concise accountability view and offers an escalation or revised recovery plan.
- **Action boundary:** Winston may explain, investigate, draft a task or prepare a permitted workflow. Material financial, legal, personnel, procurement or external communications actions require the relevant authorization and explicit human confirmation.

### P01-X06 — Unexpected portfolio improvement

- **Data/source:** Leasing pace, NOI, receivables, work orders, project schedule.
- **Evaluation cadence:** Daily/weekly after validated snapshots.
- **Consolidation and grain:** Link improvement to prior finding and recorded actions; distinguish correlation from proven causation.
- **Candidate event rule:** A material adverse finding recovers beyond its recovery threshold and remains recovered for configured periods.
- **Mycroft finding behavior:** Create a finding only when the condition is supported by sufficiently fresh, complete data. Update an existing finding when it is the same underlying issue; create a recurrence relationship if it reappears after recovery. Record rule version, evaluation time, source watermark, metric definition, affected entity PublicIds, and evidence references.
- **Winston / UX behavior:** Winston reports the recovery, what changed, which actions preceded it, and whether the finding can be closed.
- **Action boundary:** Winston may explain, investigate, draft a task or prepare a permitted workflow. Material financial, legal, personnel, procurement or external communications actions require the relevant authorization and explicit human confirmation.


## P02 — COO / Portfolio Operations: additional working examples

**Additional examples in this section:** 6. These supplement the persona-specific examples already in v1.1.

### P02-X01 — Property operating exception cluster

- **Data/source:** Work orders, turns, occupancy, inspections if available, staffing/service metrics if available.
- **Evaluation cadence:** Event-driven for critical transitions; 15–30 minute queue scan.
- **Consolidation and grain:** Cluster by property and operating process; rank by severity, resident impact proxy and age.
- **Candidate event rule:** Several operational indicators at one property breach thresholds in the same rolling window.
- **Mycroft finding behavior:** Create a finding only when the condition is supported by sufficiently fresh, complete data. Update an existing finding when it is the same underlying issue; create a recurrence relationship if it reappears after recovery. Record rule version, evaluation time, source watermark, metric definition, affected entity PublicIds, and evidence references.
- **Winston / UX behavior:** Winston presents a single property operations incident view and the unresolved workstreams.
- **Action boundary:** Winston may explain, investigate, draft a task or prepare a permitted workflow. Material financial, legal, personnel, procurement or external communications actions require the relevant authorization and explicit human confirmation.

### P02-X02 — Turn readiness threatens occupancy

- **Data/source:** Unit status, work orders, lease start dates, move-in dates; requires unit-level turn status.
- **Evaluation cadence:** Event-driven changes; hourly upcoming move-in check.
- **Consolidation and grain:** Join unit, lease and work order; distinguish hard blocker from cosmetic/low-priority task.
- **Candidate event rule:** A unit tied to an imminent move-in is not ready and has unresolved blocking work beyond lead-time threshold.
- **Mycroft finding behavior:** Create a finding only when the condition is supported by sufficiently fresh, complete data. Update an existing finding when it is the same underlying issue; create a recurrence relationship if it reappears after recovery. Record rule version, evaluation time, source watermark, metric definition, affected entity PublicIds, and evidence references.
- **Winston / UX behavior:** Winston identifies affected move-ins, blockers, responsible team and latest safe completion date.
- **Action boundary:** Winston may explain, investigate, draft a task or prepare a permitted workflow. Material financial, legal, personnel, procurement or external communications actions require the relevant authorization and explicit human confirmation.

### P02-X03 — Regional service backlog imbalance

- **Data/source:** Work order queues, open age, priority, vendor assignment.
- **Evaluation cadence:** Hourly queue consolidation; daily regional comparison.
- **Consolidation and grain:** Normalize by units/occupied beds and priority mix; avoid raw count comparison.
- **Candidate event rule:** One region's weighted overdue backlog exceeds peer range or its own baseline.
- **Mycroft finding behavior:** Create a finding only when the condition is supported by sufficiently fresh, complete data. Update an existing finding when it is the same underlying issue; create a recurrence relationship if it reappears after recovery. Record rule version, evaluation time, source watermark, metric definition, affected entity PublicIds, and evidence references.
- **Winston / UX behavior:** Winston highlights regional capacity imbalance and asks whether reassignment or vendor support is needed.
- **Action boundary:** Winston may explain, investigate, draft a task or prepare a permitted workflow. Material financial, legal, personnel, procurement or external communications actions require the relevant authorization and explicit human confirmation.

### P02-X04 — Operating standard drift

- **Data/source:** Inspection/checklist results if modeled, repeat work orders, unresolved action records.
- **Evaluation cadence:** Weekly trend; event-driven severe exceptions.
- **Consolidation and grain:** Group by standard/category and property; require adequate sample count.
- **Candidate event rule:** Repeated failures of the same standard at a property or region exceed recurrence threshold.
- **Mycroft finding behavior:** Create a finding only when the condition is supported by sufficiently fresh, complete data. Update an existing finding when it is the same underlying issue; create a recurrence relationship if it reappears after recovery. Record rule version, evaluation time, source watermark, metric definition, affected entity PublicIds, and evidence references.
- **Winston / UX behavior:** Winston describes repeated pattern, affected locations and evidence; offer focused review.
- **Action boundary:** Winston may explain, investigate, draft a task or prepare a permitted workflow. Material financial, legal, personnel, procurement or external communications actions require the relevant authorization and explicit human confirmation.

### P02-X05 — Critical vendor dependency

- **Data/source:** Vendor assignment, work order status, vendor response timestamps if available.
- **Evaluation cadence:** Event-driven vendor status; hourly SLA evaluation if timestamps exist.
- **Consolidation and grain:** Aggregate by vendor, trade and property; distinguish missing timestamps from SLA breach.
- **Candidate event rule:** Critical work order remains unaccepted/unresolved beyond SLA or several critical jobs depend on one unavailable vendor.
- **Mycroft finding behavior:** Create a finding only when the condition is supported by sufficiently fresh, complete data. Update an existing finding when it is the same underlying issue; create a recurrence relationship if it reappears after recovery. Record rule version, evaluation time, source watermark, metric definition, affected entity PublicIds, and evidence references.
- **Winston / UX behavior:** Winston explains service exposure and suggests approved alternate vendor review; no automated procurement commitment.
- **Action boundary:** Winston may explain, investigate, draft a task or prepare a permitted workflow. Material financial, legal, personnel, procurement or external communications actions require the relevant authorization and explicit human confirmation.

### P02-X06 — Operational recovery not sustained

- **Data/source:** Previously breached work orders, turns, recurring issue categories.
- **Evaluation cadence:** Daily after recovery; weekly recurrence check.
- **Consolidation and grain:** Reopen or create recurrence linked to original finding; preserve history.
- **Candidate event rule:** A recovered operational finding breaches again within recurrence window.
- **Mycroft finding behavior:** Create a finding only when the condition is supported by sufficiently fresh, complete data. Update an existing finding when it is the same underlying issue; create a recurrence relationship if it reappears after recovery. Record rule version, evaluation time, source watermark, metric definition, affected entity PublicIds, and evidence references.
- **Winston / UX behavior:** Winston says the issue has returned, compares this occurrence with prior resolution, and offers root-cause review.
- **Action boundary:** Winston may explain, investigate, draft a task or prepare a permitted workflow. Material financial, legal, personnel, procurement or external communications actions require the relevant authorization and explicit human confirmation.


## P03 — CFO / Controller / FP&A: additional working examples

**Additional examples in this section:** 6. These supplement the persona-specific examples already in v1.1.

### P03-X01 — Unexpected journal/transaction reversal pattern

- **Data/source:** Financial transactions, transaction type, posting date, account, source batch.
- **Evaluation cadence:** After each finance batch; daily anomaly scan.
- **Consolidation and grain:** Group by account, source system, batch and entity; compare to historical baseline and exclude known accrual patterns.
- **Candidate event rule:** Reversals, credits or negative postings exceed expected ratio or concentrate in material accounts.
- **Mycroft finding behavior:** Create a finding only when the condition is supported by sufficiently fresh, complete data. Update an existing finding when it is the same underlying issue; create a recurrence relationship if it reappears after recovery. Record rule version, evaluation time, source watermark, metric definition, affected entity PublicIds, and evidence references.
- **Winston / UX behavior:** Winston presents affected accounts, gross/net effect and source batches; labels as anomaly requiring review, not error.
- **Action boundary:** Winston may explain, investigate, draft a task or prepare a permitted workflow. Material financial, legal, personnel, procurement or external communications actions require the relevant authorization and explicit human confirmation.

### P03-X02 — Expense run-rate acceleration

- **Data/source:** Financial transactions, budget lines, forecast lines, account/property dimensions.
- **Evaluation cadence:** Daily after successful load; weekly run-rate evaluation.
- **Consolidation and grain:** Compare equivalent elapsed periods; normalize one-time items and seasonality where supported.
- **Candidate event rule:** Recent normalized expense run-rate implies material period-end overrun versus budget/forecast.
- **Mycroft finding behavior:** Create a finding only when the condition is supported by sufficiently fresh, complete data. Update an existing finding when it is the same underlying issue; create a recurrence relationship if it reappears after recovery. Record rule version, evaluation time, source watermark, metric definition, affected entity PublicIds, and evidence references.
- **Winston / UX behavior:** Winston shows top accounts and whether variance is volume, timing or rate only where data supports it.
- **Action boundary:** Winston may explain, investigate, draft a task or prepare a permitted workflow. Material financial, legal, personnel, procurement or external communications actions require the relevant authorization and explicit human confirmation.

### P03-X03 — Revenue leakage indicator

- **Data/source:** Lease charge schedules, lease events, receivables, cash applications, financial transactions.
- **Evaluation cadence:** Daily reconciliation after relevant loads.
- **Consolidation and grain:** Match by lease/property/period/account; exclude concessions, free rent and approved amendments.
- **Candidate event rule:** Expected recurring lease charges are absent or materially differ from posted revenue for eligible leases.
- **Mycroft finding behavior:** Create a finding only when the condition is supported by sufficiently fresh, complete data. Update an existing finding when it is the same underlying issue; create a recurrence relationship if it reappears after recovery. Record rule version, evaluation time, source watermark, metric definition, affected entity PublicIds, and evidence references.
- **Winston / UX behavior:** Winston identifies unmatched expected charges and asks for accounting review; do not assert leakage until mapping completeness is proven.
- **Action boundary:** Winston may explain, investigate, draft a task or prepare a permitted workflow. Material financial, legal, personnel, procurement or external communications actions require the relevant authorization and explicit human confirmation.

### P03-X04 — Cash application backlog risk

- **Data/source:** Receivable snapshots, cash application records, unapplied cash if modeled.
- **Evaluation cadence:** Hourly/daily depending on feed; daily aging.
- **Consolidation and grain:** Match by customer/account/property and amount/date tolerances; preserve ambiguous matches.
- **Candidate event rule:** Unapplied cash or unmatched receipts exceed amount/age threshold, or receivables remain open despite corresponding cash.
- **Mycroft finding behavior:** Create a finding only when the condition is supported by sufficiently fresh, complete data. Update an existing finding when it is the same underlying issue; create a recurrence relationship if it reappears after recovery. Record rule version, evaluation time, source watermark, metric definition, affected entity PublicIds, and evidence references.
- **Winston / UX behavior:** Winston separates unapplied cash from delinquent receivables and suggests reconciliation queue.
- **Action boundary:** Winston may explain, investigate, draft a task or prepare a permitted workflow. Material financial, legal, personnel, procurement or external communications actions require the relevant authorization and explicit human confirmation.

### P03-X05 — Budget version or mapping integrity change

- **Data/source:** Budget lines, account mappings, semantic metric definitions, version metadata.
- **Evaluation cadence:** Event-driven on edits; nightly integrity scan.
- **Consolidation and grain:** Compare version and effective dates; scope to legal entity/fiscal period.
- **Candidate event rule:** An active budget version is changed after review, account mapping becomes unmapped, or duplicate effective mappings appear.
- **Mycroft finding behavior:** Create a finding only when the condition is supported by sufficiently fresh, complete data. Update an existing finding when it is the same underlying issue; create a recurrence relationship if it reappears after recovery. Record rule version, evaluation time, source watermark, metric definition, affected entity PublicIds, and evidence references.
- **Winston / UX behavior:** Winston warns that affected variance results may change and identifies dashboards/reports impacted.
- **Action boundary:** Winston may explain, investigate, draft a task or prepare a permitted workflow. Material financial, legal, personnel, procurement or external communications actions require the relevant authorization and explicit human confirmation.

### P03-X06 — Close readiness blocker

- **Data/source:** Transaction load status, period completeness, reconciliation status if available, data-quality results.
- **Evaluation cadence:** Hourly near close; daily otherwise.
- **Consolidation and grain:** Evaluate checklist dependencies by entity and period; do not infer certification where no close workflow exists.
- **Candidate event rule:** Required feeds or quality checks are incomplete by close milestone.
- **Mycroft finding behavior:** Create a finding only when the condition is supported by sufficiently fresh, complete data. Update an existing finding when it is the same underlying issue; create a recurrence relationship if it reappears after recovery. Record rule version, evaluation time, source watermark, metric definition, affected entity PublicIds, and evidence references.
- **Winston / UX behavior:** Winston shows readiness blockers, missing feeds and owner; explicitly says formal close approval is not currently modeled if applicable.
- **Action boundary:** Winston may explain, investigate, draft a task or prepare a permitted workflow. Material financial, legal, personnel, procurement or external communications actions require the relevant authorization and explicit human confirmation.


## P04 — Asset Manager / Investment: additional working examples

**Additional examples in this section:** 6. These supplement the persona-specific examples already in v1.1.

### P04-X01 — Asset plan trajectory deterioration

- **Data/source:** Occupancy, rent, NOI, capex, leasing pace, forecast.
- **Evaluation cadence:** Weekly; monthly after financial period completion.
- **Consolidation and grain:** Compare property against its approved plan version and comparable period; separate operating variance from plan change.
- **Candidate event rule:** Property trajectory diverges from approved asset plan across multiple material dimensions.
- **Mycroft finding behavior:** Create a finding only when the condition is supported by sufficiently fresh, complete data. Update an existing finding when it is the same underlying issue; create a recurrence relationship if it reappears after recovery. Record rule version, evaluation time, source watermark, metric definition, affected entity PublicIds, and evidence references.
- **Winston / UX behavior:** Winston prepares asset-level watchlist with plan-versus-current drivers.
- **Action boundary:** Winston may explain, investigate, draft a task or prepare a permitted workflow. Material financial, legal, personnel, procurement or external communications actions require the relevant authorization and explicit human confirmation.

### P04-X02 — Rent growth underperformance

- **Data/source:** Lease agreements, charge schedules, renewal events, concessions, market rent if available.
- **Evaluation cadence:** Weekly leasing rollup; monthly rent analysis.
- **Consolidation and grain:** Segment new leases vs renewals; compare effective rent net of concessions only if model supports it.
- **Candidate event rule:** New/renewal effective rent growth is below target or concessions erase nominal increase.
- **Mycroft finding behavior:** Create a finding only when the condition is supported by sufficiently fresh, complete data. Update an existing finding when it is the same underlying issue; create a recurrence relationship if it reappears after recovery. Record rule version, evaluation time, source watermark, metric definition, affected entity PublicIds, and evidence references.
- **Winston / UX behavior:** Winston distinguishes face rent from effective rent and shows sample size.
- **Action boundary:** Winston may explain, investigate, draft a task or prepare a permitted workflow. Material financial, legal, personnel, procurement or external communications actions require the relevant authorization and explicit human confirmation.

### P04-X03 — Occupancy quality deterioration

- **Data/source:** Occupancy, delinquency, concessions, lease expirations, renewal outcomes.
- **Evaluation cadence:** Weekly.
- **Consolidation and grain:** Build a multi-indicator asset quality profile; avoid a single composite score without governed weights.
- **Candidate event rule:** Headline occupancy holds while delinquency, short-term leases, concessions or upcoming expirations worsen.
- **Mycroft finding behavior:** Create a finding only when the condition is supported by sufficiently fresh, complete data. Update an existing finding when it is the same underlying issue; create a recurrence relationship if it reappears after recovery. Record rule version, evaluation time, source watermark, metric definition, affected entity PublicIds, and evidence references.
- **Winston / UX behavior:** Winston explains why occupancy alone may mask weakening asset quality.
- **Action boundary:** Winston may explain, investigate, draft a task or prepare a permitted workflow. Material financial, legal, personnel, procurement or external communications actions require the relevant authorization and explicit human confirmation.

### P04-X04 — Capex value realization concern

- **Data/source:** Capital project budgets, forecast, schedule, project status, asset metrics.
- **Evaluation cadence:** Weekly project refresh; monthly asset review.
- **Consolidation and grain:** Link project to property and benefit hypothesis; separate committed, actual and forecast costs.
- **Candidate event rule:** Project cost/schedule worsens while expected operating benefit is delayed or not observable.
- **Mycroft finding behavior:** Create a finding only when the condition is supported by sufficiently fresh, complete data. Update an existing finding when it is the same underlying issue; create a recurrence relationship if it reappears after recovery. Record rule version, evaluation time, source watermark, metric definition, affected entity PublicIds, and evidence references.
- **Winston / UX behavior:** Winston presents cost/schedule exposure and benefit tracking gap; no claim of ROI without approved benefit data.
- **Action boundary:** Winston may explain, investigate, draft a task or prepare a permitted workflow. Material financial, legal, personnel, procurement or external communications actions require the relevant authorization and explicit human confirmation.

### P04-X05 — Asset risk concentration

- **Data/source:** Property-level risk findings across leasing, finance, operations, legal.
- **Evaluation cadence:** Daily high severity; weekly portfolio scan.
- **Consolidation and grain:** Deduplicate underlying findings; score distinct risk domains and exposure without double-counting.
- **Candidate event rule:** A single asset accumulates multiple high-severity unresolved findings or risk persists beyond review cycle.
- **Mycroft finding behavior:** Create a finding only when the condition is supported by sufficiently fresh, complete data. Update an existing finding when it is the same underlying issue; create a recurrence relationship if it reappears after recovery. Record rule version, evaluation time, source watermark, metric definition, affected entity PublicIds, and evidence references.
- **Winston / UX behavior:** Winston gives an asset review brief with open decisions and evidence.
- **Action boundary:** Winston may explain, investigate, draft a task or prepare a permitted workflow. Material financial, legal, personnel, procurement or external communications actions require the relevant authorization and explicit human confirmation.

### P04-X06 — Business plan assumption invalidation

- **Data/source:** Forecast versions, leasing pace, expense run-rate, interest/covenant inputs if modeled.
- **Evaluation cadence:** Weekly; on material forecast revision.
- **Consolidation and grain:** Track assumption version and source metric; only monitor assumptions represented in data.
- **Candidate event rule:** A core assumption used in the current asset plan moves outside tolerance.
- **Mycroft finding behavior:** Create a finding only when the condition is supported by sufficiently fresh, complete data. Update an existing finding when it is the same underlying issue; create a recurrence relationship if it reappears after recovery. Record rule version, evaluation time, source watermark, metric definition, affected entity PublicIds, and evidence references.
- **Winston / UX behavior:** Winston highlights which assumptions need refresh and offers scenario comparison.
- **Action boundary:** Winston may explain, investigate, draft a task or prepare a permitted workflow. Material financial, legal, personnel, procurement or external communications actions require the relevant authorization and explicit human confirmation.


## P05 — Regional Manager: additional working examples

**Additional examples in this section:** 6. These supplement the persona-specific examples already in v1.1.

### P05-X01 — Property performance outlier emerging

- **Data/source:** Property leasing, occupancy, NOI, work orders and action metrics.
- **Evaluation cadence:** Daily property snapshots; weekly peer comparison.
- **Consolidation and grain:** Use like-for-like cohorts, minimum sample size and persistence; avoid ranking small populations as definitive.
- **Candidate event rule:** A property becomes a statistically or materially adverse outlier versus its peer cohort.
- **Mycroft finding behavior:** Create a finding only when the condition is supported by sufficiently fresh, complete data. Update an existing finding when it is the same underlying issue; create a recurrence relationship if it reappears after recovery. Record rule version, evaluation time, source watermark, metric definition, affected entity PublicIds, and evidence references.
- **Winston / UX behavior:** Winston identifies outlier, peers, metric drivers and property manager owner.
- **Action boundary:** Winston may explain, investigate, draft a task or prepare a permitted workflow. Material financial, legal, personnel, procurement or external communications actions require the relevant authorization and explicit human confirmation.

### P05-X02 — Cross-property staffing/capacity signal

- **Data/source:** Action queues, work order aging, leasing pipeline workload; staffing data if available.
- **Evaluation cadence:** Daily.
- **Consolidation and grain:** Normalize open workload by unit/bed count and task priority; mark staffing absence as unknown if not modeled.
- **Candidate event rule:** Workload per property/team rises above configured capacity proxy while outcomes deteriorate.
- **Mycroft finding behavior:** Create a finding only when the condition is supported by sufficiently fresh, complete data. Update an existing finding when it is the same underlying issue; create a recurrence relationship if it reappears after recovery. Record rule version, evaluation time, source watermark, metric definition, affected entity PublicIds, and evidence references.
- **Winston / UX behavior:** Winston suggests workload redistribution or management review, not an unsupported staffing diagnosis.
- **Action boundary:** Winston may explain, investigate, draft a task or prepare a permitted workflow. Material financial, legal, personnel, procurement or external communications actions require the relevant authorization and explicit human confirmation.

### P05-X03 — Escalation threshold breached

- **Data/source:** Property-level findings, action due dates, acknowledgement and escalation history.
- **Evaluation cadence:** Event-driven; hourly escalation scan.
- **Consolidation and grain:** Group by property and accountable role; honor business hours and configured escalation policy.
- **Candidate event rule:** High-priority property finding remains unacknowledged or action overdue past escalation window.
- **Mycroft finding behavior:** Create a finding only when the condition is supported by sufficiently fresh, complete data. Update an existing finding when it is the same underlying issue; create a recurrence relationship if it reappears after recovery. Record rule version, evaluation time, source watermark, metric definition, affected entity PublicIds, and evidence references.
- **Winston / UX behavior:** Winston provides regional intervention context and links the original finding.
- **Action boundary:** Winston may explain, investigate, draft a task or prepare a permitted workflow. Material financial, legal, personnel, procurement or external communications actions require the relevant authorization and explicit human confirmation.

### P05-X04 — Peer recovery opportunity

- **Data/source:** Property findings and recovery outcomes, action history.
- **Evaluation cadence:** Weekly.
- **Consolidation and grain:** Compare matched cohorts and time windows; avoid assuming the same intervention will transfer.
- **Candidate event rule:** One property materially improves a condition that remains poor elsewhere in comparable cohort.
- **Mycroft finding behavior:** Create a finding only when the condition is supported by sufficiently fresh, complete data. Update an existing finding when it is the same underlying issue; create a recurrence relationship if it reappears after recovery. Record rule version, evaluation time, source watermark, metric definition, affected entity PublicIds, and evidence references.
- **Winston / UX behavior:** Winston shares the recovery pattern as a practice to investigate, not proof of causality.
- **Action boundary:** Winston may explain, investigate, draft a task or prepare a permitted workflow. Material financial, legal, personnel, procurement or external communications actions require the relevant authorization and explicit human confirmation.

### P05-X05 — Term transition readiness gap

- **Data/source:** Leasing pace, application stages, lease execution, move-in readiness and term dates.
- **Evaluation cadence:** Daily; hourly inside final transition window.
- **Consolidation and grain:** Roll up by property and milestone; distinguish missing milestone data from missed milestone.
- **Candidate event rule:** One or more properties miss readiness milestones before term start.
- **Mycroft finding behavior:** Create a finding only when the condition is supported by sufficiently fresh, complete data. Update an existing finding when it is the same underlying issue; create a recurrence relationship if it reappears after recovery. Record rule version, evaluation time, source watermark, metric definition, affected entity PublicIds, and evidence references.
- **Winston / UX behavior:** Winston presents regional transition readiness and property-specific blockers.
- **Action boundary:** Winston may explain, investigate, draft a task or prepare a permitted workflow. Material financial, legal, personnel, procurement or external communications actions require the relevant authorization and explicit human confirmation.

### P05-X06 — Repeated forecast optimism

- **Data/source:** Property forecasts, prior forecasts, actual outcomes.
- **Evaluation cadence:** Monthly after actuals available.
- **Consolidation and grain:** Compare forecast vintages to actuals by horizon and metric; require consistent definitions.
- **Candidate event rule:** Repeated forecast versions materially overstate achieved leasing, revenue or cost performance.
- **Mycroft finding behavior:** Create a finding only when the condition is supported by sufficiently fresh, complete data. Update an existing finding when it is the same underlying issue; create a recurrence relationship if it reappears after recovery. Record rule version, evaluation time, source watermark, metric definition, affected entity PublicIds, and evidence references.
- **Winston / UX behavior:** Winston surfaces forecast bias trend and offers forecast calibration review.
- **Action boundary:** Winston may explain, investigate, draft a task or prepare a permitted workflow. Material financial, legal, personnel, procurement or external communications actions require the relevant authorization and explicit human confirmation.


## P06 — Property Manager: additional working examples

**Additional examples in this section:** 6. These supplement the persona-specific examples already in v1.1.

### P06-X01 — Application-to-lease handoff stalled

- **Data/source:** Application stages, stage events, lease agreement, lease events.
- **Evaluation cadence:** Event-driven; 15-minute aging scan.
- **Consolidation and grain:** Join application to lease by public relationship key; flag missing relationship as data issue.
- **Candidate event rule:** Approved/accepted application has no lease creation or next required event within configured SLA.
- **Mycroft finding behavior:** Create a finding only when the condition is supported by sufficiently fresh, complete data. Update an existing finding when it is the same underlying issue; create a recurrence relationship if it reappears after recovery. Record rule version, evaluation time, source watermark, metric definition, affected entity PublicIds, and evidence references.
- **Winston / UX behavior:** Winston lists affected applications, stage age and next handoff; protect applicant data by role.
- **Action boundary:** Winston may explain, investigate, draft a task or prepare a permitted workflow. Material financial, legal, personnel, procurement or external communications actions require the relevant authorization and explicit human confirmation.

### P06-X02 — Move-in risk from unresolved unit issue

- **Data/source:** Lease start/move-in date, unit status, work orders, turn status.
- **Evaluation cadence:** Event-driven; hourly upcoming move-in scan.
- **Consolidation and grain:** Consolidate by unit and move-in date; one finding per unit/lease risk cluster.
- **Candidate event rule:** Open critical work order or incomplete turn intersects with move-in inside lead-time threshold.
- **Mycroft finding behavior:** Create a finding only when the condition is supported by sufficiently fresh, complete data. Update an existing finding when it is the same underlying issue; create a recurrence relationship if it reappears after recovery. Record rule version, evaluation time, source watermark, metric definition, affected entity PublicIds, and evidence references.
- **Winston / UX behavior:** Winston identifies affected unit, issue, owner and latest safe resolution date.
- **Action boundary:** Winston may explain, investigate, draft a task or prepare a permitted workflow. Material financial, legal, personnel, procurement or external communications actions require the relevant authorization and explicit human confirmation.

### P06-X03 — Resident receivable escalation

- **Data/source:** Receivable snapshots, lease charges, cash applications, payment events if available.
- **Evaluation cadence:** Daily after finance refresh; critical threshold event-driven.
- **Consolidation and grain:** Group by lease/account; account for unapplied cash and dispute status if modeled.
- **Candidate event rule:** Balance crosses age/amount threshold or worsens across consecutive snapshots.
- **Mycroft finding behavior:** Create a finding only when the condition is supported by sufficiently fresh, complete data. Update an existing finding when it is the same underlying issue; create a recurrence relationship if it reappears after recovery. Record rule version, evaluation time, source watermark, metric definition, affected entity PublicIds, and evidence references.
- **Winston / UX behavior:** Winston shows aging buckets, payment history available to role and approved follow-up options; avoid sensitive exposure to unauthorized users.
- **Action boundary:** Winston may explain, investigate, draft a task or prepare a permitted workflow. Material financial, legal, personnel, procurement or external communications actions require the relevant authorization and explicit human confirmation.

### P06-X04 — Repeat maintenance issue

- **Data/source:** Work orders, unit/property, category, vendor, close/reopen history.
- **Evaluation cadence:** Daily recurrence scan; immediate for critical repeat.
- **Consolidation and grain:** Cluster by asset/unit and issue taxonomy; distinguish reopened same ticket from separate recurrence.
- **Candidate event rule:** Same unit or building system reports same issue repeatedly within recurrence window.
- **Mycroft finding behavior:** Create a finding only when the condition is supported by sufficiently fresh, complete data. Update an existing finding when it is the same underlying issue; create a recurrence relationship if it reappears after recovery. Record rule version, evaluation time, source watermark, metric definition, affected entity PublicIds, and evidence references.
- **Winston / UX behavior:** Winston summarizes prior tickets, recurrence interval and suggested inspection.
- **Action boundary:** Winston may explain, investigate, draft a task or prepare a permitted workflow. Material financial, legal, personnel, procurement or external communications actions require the relevant authorization and explicit human confirmation.

### P06-X05 — Lease exception requiring review

- **Data/source:** Lease events, charge schedules, concession fields, approval metadata if available.
- **Evaluation cadence:** Event-driven on amendment; daily exception scan.
- **Consolidation and grain:** Compare old/new values, effective dates and authorization trail; if approval workflow absent, report missing evidence rather than violation.
- **Candidate event rule:** Lease terms or charges change outside configured policy or without required approval evidence.
- **Mycroft finding behavior:** Create a finding only when the condition is supported by sufficiently fresh, complete data. Update an existing finding when it is the same underlying issue; create a recurrence relationship if it reappears after recovery. Record rule version, evaluation time, source watermark, metric definition, affected entity PublicIds, and evidence references.
- **Winston / UX behavior:** Winston shows change and policy reference, then routes to authorized reviewer.
- **Action boundary:** Winston may explain, investigate, draft a task or prepare a permitted workflow. Material financial, legal, personnel, procurement or external communications actions require the relevant authorization and explicit human confirmation.

### P06-X06 — Property operating checklist missed

- **Data/source:** Required inspections/tasks if modeled, action records, deadlines.
- **Evaluation cadence:** Daily expected-event scan.
- **Consolidation and grain:** Evaluate expected task calendar and evidence requirements; distinguish not modeled from not done.
- **Candidate event rule:** A required task is not recorded by due date or is marked complete without required evidence.
- **Mycroft finding behavior:** Create a finding only when the condition is supported by sufficiently fresh, complete data. Update an existing finding when it is the same underlying issue; create a recurrence relationship if it reappears after recovery. Record rule version, evaluation time, source watermark, metric definition, affected entity PublicIds, and evidence references.
- **Winston / UX behavior:** Winston presents overdue task and permitted completion workflow.
- **Action boundary:** Winston may explain, investigate, draft a task or prepare a permitted workflow. Material financial, legal, personnel, procurement or external communications actions require the relevant authorization and explicit human confirmation.


## P07 — Leasing Operations Manager: additional working examples

**Additional examples in this section:** 8. These supplement the persona-specific examples already in v1.1.

### P07-X01 — Lead response SLA deterioration

- **Data/source:** Prospects, lead events, channel, assigned team, first-contact timestamp if available.
- **Evaluation cadence:** Event-driven lead creation; 15-minute SLA scan.
- **Consolidation and grain:** Consolidate by property, source and team; exclude duplicates/test leads.
- **Candidate event rule:** Eligible new lead lacks first response beyond channel-specific SLA, or response compliance declines materially.
- **Mycroft finding behavior:** Create a finding only when the condition is supported by sufficiently fresh, complete data. Update an existing finding when it is the same underlying issue; create a recurrence relationship if it reappears after recovery. Record rule version, evaluation time, source watermark, metric definition, affected entity PublicIds, and evidence references.
- **Winston / UX behavior:** Winston shows uncontacted lead queue and source/team breakdown; if contact timestamps are absent, mark monitor unavailable.
- **Action boundary:** Winston may explain, investigate, draft a task or prepare a permitted workflow. Material financial, legal, personnel, procurement or external communications actions require the relevant authorization and explicit human confirmation.

### P07-X02 — Lead source quality shift

- **Data/source:** Prospects, lead events, applications, leases, marketing source.
- **Evaluation cadence:** Daily event capture; weekly conversion cohort.
- **Consolidation and grain:** Cohort by lead creation date and source; allow conversion maturation window.
- **Candidate event rule:** A source's lead volume rises while qualified application or lease conversion falls below baseline.
- **Mycroft finding behavior:** Create a finding only when the condition is supported by sufficiently fresh, complete data. Update an existing finding when it is the same underlying issue; create a recurrence relationship if it reappears after recovery. Record rule version, evaluation time, source watermark, metric definition, affected entity PublicIds, and evidence references.
- **Winston / UX behavior:** Winston distinguishes volume from conversion quality and suggests campaign review.
- **Action boundary:** Winston may explain, investigate, draft a task or prepare a permitted workflow. Material financial, legal, personnel, procurement or external communications actions require the relevant authorization and explicit human confirmation.

### P07-X03 — Stage transition loop

- **Data/source:** Application stage events.
- **Evaluation cadence:** Event-driven; daily pattern scan.
- **Consolidation and grain:** Sequence events by application; detect loops and unusual dwell time; preserve manual correction reasons.
- **Candidate event rule:** Applications repeatedly move backward/forward between stages or revisit same stage beyond threshold.
- **Mycroft finding behavior:** Create a finding only when the condition is supported by sufficiently fresh, complete data. Update an existing finding when it is the same underlying issue; create a recurrence relationship if it reappears after recovery. Record rule version, evaluation time, source watermark, metric definition, affected entity PublicIds, and evidence references.
- **Winston / UX behavior:** Winston surfaces workflow friction and representative examples.
- **Action boundary:** Winston may explain, investigate, draft a task or prepare a permitted workflow. Material financial, legal, personnel, procurement or external communications actions require the relevant authorization and explicit human confirmation.

### P07-X04 — Approval queue bottleneck

- **Data/source:** Application stages, application events, decision timestamps if available.
- **Evaluation cadence:** 15-minute queue scan.
- **Consolidation and grain:** Group by stage, property and age bucket; exclude paused/incomplete applicant cases where coded.
- **Candidate event rule:** Applications wait beyond stage SLA in a particular queue or reviewer group.
- **Mycroft finding behavior:** Create a finding only when the condition is supported by sufficiently fresh, complete data. Update an existing finding when it is the same underlying issue; create a recurrence relationship if it reappears after recovery. Record rule version, evaluation time, source watermark, metric definition, affected entity PublicIds, and evidence references.
- **Winston / UX behavior:** Winston identifies bottleneck stage and offers workload/exception review.
- **Action boundary:** Winston may explain, investigate, draft a task or prepare a permitted workflow. Material financial, legal, personnel, procurement or external communications actions require the relevant authorization and explicit human confirmation.

### P07-X05 — Lease execution gap

- **Data/source:** Lease agreements, lease events, application outcomes, lease start dates.
- **Evaluation cadence:** Event-driven; hourly aging scan.
- **Consolidation and grain:** Join application and lease entities; monitor only if signature/execution status exists.
- **Candidate event rule:** Lease-ready applicant lacks executed lease by deadline or lease start approaches without completion.
- **Mycroft finding behavior:** Create a finding only when the condition is supported by sufficiently fresh, complete data. Update an existing finding when it is the same underlying issue; create a recurrence relationship if it reappears after recovery. Record rule version, evaluation time, source watermark, metric definition, affected entity PublicIds, and evidence references.
- **Winston / UX behavior:** Winston lists at-risk starts and handoff owner; no claim about e-signature completion if not integrated.
- **Action boundary:** Winston may explain, investigate, draft a task or prepare a permitted workflow. Material financial, legal, personnel, procurement or external communications actions require the relevant authorization and explicit human confirmation.

### P07-X06 — Concession concentration

- **Data/source:** Lease charge schedules, concessions, rent, property, source, term.
- **Evaluation cadence:** Daily updates; weekly distribution analysis.
- **Consolidation and grain:** Normalize by leases and rent; segment approved promotions from exceptions.
- **Candidate event rule:** Concession incidence or effective concession value rises above approved band for a property/source/cohort.
- **Mycroft finding behavior:** Create a finding only when the condition is supported by sufficiently fresh, complete data. Update an existing finding when it is the same underlying issue; create a recurrence relationship if it reappears after recovery. Record rule version, evaluation time, source watermark, metric definition, affected entity PublicIds, and evidence references.
- **Winston / UX behavior:** Winston explains concession mix and identifies where policy review may be useful.
- **Action boundary:** Winston may explain, investigate, draft a task or prepare a permitted workflow. Material financial, legal, personnel, procurement or external communications actions require the relevant authorization and explicit human confirmation.

### P07-X07 — Renewal offer timing gap

- **Data/source:** Renewal events, lease end dates, offer/notice dates if modeled.
- **Evaluation cadence:** Daily expected-event scan; hourly near deadline.
- **Consolidation and grain:** Evaluate lease cohorts by expiration date; exclude ineligible/nonrenewable leases.
- **Candidate event rule:** Eligible expiring lease has no renewal offer event by configured lead time.
- **Mycroft finding behavior:** Create a finding only when the condition is supported by sufficiently fresh, complete data. Update an existing finding when it is the same underlying issue; create a recurrence relationship if it reappears after recovery. Record rule version, evaluation time, source watermark, metric definition, affected entity PublicIds, and evidence references.
- **Winston / UX behavior:** Winston gives upcoming deadline list and affected unit count; if offer events are not stored, expose data gap.
- **Action boundary:** Winston may explain, investigate, draft a task or prepare a permitted workflow. Material financial, legal, personnel, procurement or external communications actions require the relevant authorization and explicit human confirmation.

### P07-X08 — Leasing pace recovery durability

- **Data/source:** Leasing pace snapshots, applications, leases, cancellations.
- **Evaluation cadence:** Daily.
- **Consolidation and grain:** Use hysteresis and rolling trend; link to original finding.
- **Candidate event rule:** Pace briefly recovers then falls below threshold again within recovery observation window.
- **Mycroft finding behavior:** Create a finding only when the condition is supported by sufficiently fresh, complete data. Update an existing finding when it is the same underlying issue; create a recurrence relationship if it reappears after recovery. Record rule version, evaluation time, source watermark, metric definition, affected entity PublicIds, and evidence references.
- **Winston / UX behavior:** Winston reports whether recovery is sustained or fragile and suggests monitoring cadence.
- **Action boundary:** Winston may explain, investigate, draft a task or prepare a permitted workflow. Material financial, legal, personnel, procurement or external communications actions require the relevant authorization and explicit human confirmation.


## P08 — Leasing / Business Analyst: additional working examples

**Additional examples in this section:** 6. These supplement the persona-specific examples already in v1.1.

### P08-X01 — Source-to-funnel reconciliation break

- **Data/source:** Prospects, lead events, applications, leases, source mappings.
- **Evaluation cadence:** After each load; daily reconciliation.
- **Consolidation and grain:** Reconcile cohort and time basis; identify unmapped/duplicate records.
- **Candidate event rule:** Counts or conversion denominators differ beyond tolerance across funnel stages/source feeds.
- **Mycroft finding behavior:** Create a finding only when the condition is supported by sufficiently fresh, complete data. Update an existing finding when it is the same underlying issue; create a recurrence relationship if it reappears after recovery. Record rule version, evaluation time, source watermark, metric definition, affected entity PublicIds, and evidence references.
- **Winston / UX behavior:** Winston shows reconciliation bridge and missing mappings.
- **Action boundary:** Winston may explain, investigate, draft a task or prepare a permitted workflow. Material financial, legal, personnel, procurement or external communications actions require the relevant authorization and explicit human confirmation.

### P08-X02 — Metric definition drift

- **Data/source:** Semantic definitions, source mappings, reporting configuration.
- **Evaluation cadence:** Event-driven on definition change; nightly validation.
- **Consolidation and grain:** Track version and effective date; identify impacted metrics and consumers.
- **Candidate event rule:** A metric definition, denominator, or source mapping changes while dashboards/reports use prior version.
- **Mycroft finding behavior:** Create a finding only when the condition is supported by sufficiently fresh, complete data. Update an existing finding when it is the same underlying issue; create a recurrence relationship if it reappears after recovery. Record rule version, evaluation time, source watermark, metric definition, affected entity PublicIds, and evidence references.
- **Winston / UX behavior:** Winston warns that trend comparisons may no longer be apples-to-apples.
- **Action boundary:** Winston may explain, investigate, draft a task or prepare a permitted workflow. Material financial, legal, personnel, procurement or external communications actions require the relevant authorization and explicit human confirmation.

### P08-X03 — Cohort maturity bias

- **Data/source:** Prospect/application cohorts, event dates, lease outcomes.
- **Evaluation cadence:** Weekly cohort evaluation.
- **Consolidation and grain:** Compare equal observation windows; label immature cohorts.
- **Candidate event rule:** Recent cohort appears to convert poorly because it has not had enough time to mature.
- **Mycroft finding behavior:** Create a finding only when the condition is supported by sufficiently fresh, complete data. Update an existing finding when it is the same underlying issue; create a recurrence relationship if it reappears after recovery. Record rule version, evaluation time, source watermark, metric definition, affected entity PublicIds, and evidence references.
- **Winston / UX behavior:** Winston explains cohort maturity and prevents premature performance conclusions.
- **Action boundary:** Winston may explain, investigate, draft a task or prepare a permitted workflow. Material financial, legal, personnel, procurement or external communications actions require the relevant authorization and explicit human confirmation.

### P08-X04 — Duplicate prospect spike

- **Data/source:** Prospect identity matching fields, lead source, event history.
- **Evaluation cadence:** Hourly anomaly scan; daily summary.
- **Consolidation and grain:** Use approved privacy-safe matching; do not merge automatically without policy.
- **Candidate event rule:** Duplicate likelihood or duplicate records rise above baseline.
- **Mycroft finding behavior:** Create a finding only when the condition is supported by sufficiently fresh, complete data. Update an existing finding when it is the same underlying issue; create a recurrence relationship if it reappears after recovery. Record rule version, evaluation time, source watermark, metric definition, affected entity PublicIds, and evidence references.
- **Winston / UX behavior:** Winston presents likely duplicate clusters and asks for review.
- **Action boundary:** Winston may explain, investigate, draft a task or prepare a permitted workflow. Material financial, legal, personnel, procurement or external communications actions require the relevant authorization and explicit human confirmation.

### P08-X05 — Funnel leakage by transition

- **Data/source:** Application stage events and downstream outcomes.
- **Evaluation cadence:** Daily cohort analysis.
- **Consolidation and grain:** Measure transition counts and elapsed time; segment by property/source/term with minimum sample size.
- **Candidate event rule:** A specific transition's drop-off or dwell time worsens beyond baseline.
- **Mycroft finding behavior:** Create a finding only when the condition is supported by sufficiently fresh, complete data. Update an existing finding when it is the same underlying issue; create a recurrence relationship if it reappears after recovery. Record rule version, evaluation time, source watermark, metric definition, affected entity PublicIds, and evidence references.
- **Winston / UX behavior:** Winston identifies stage where conversion is weakening and shows cohort comparisons.
- **Action boundary:** Winston may explain, investigate, draft a task or prepare a permitted workflow. Material financial, legal, personnel, procurement or external communications actions require the relevant authorization and explicit human confirmation.

### P08-X06 — Analyst report variance unexplained

- **Data/source:** Semantic metrics, report runs, source batch metadata.
- **Evaluation cadence:** On report generation and refresh.
- **Consolidation and grain:** Compare snapshots, data version and filters; distinguish legitimate late-arriving data.
- **Candidate event rule:** A report result changes materially between refreshes without a corresponding source batch or definition change.
- **Mycroft finding behavior:** Create a finding only when the condition is supported by sufficiently fresh, complete data. Update an existing finding when it is the same underlying issue; create a recurrence relationship if it reappears after recovery. Record rule version, evaluation time, source watermark, metric definition, affected entity PublicIds, and evidence references.
- **Winston / UX behavior:** Winston gives a change explanation with lineage and confidence.
- **Action boundary:** Winston may explain, investigate, draft a task or prepare a permitted workflow. Material financial, legal, personnel, procurement or external communications actions require the relevant authorization and explicit human confirmation.


## P09 — Marketing Analyst: additional working examples

**Additional examples in this section:** 6. These supplement the persona-specific examples already in v1.1.

### P09-X01 — Campaign spend without funnel response

- **Data/source:** Campaign spend/performance data if integrated, prospects, applications, leases.
- **Evaluation cadence:** Daily after campaign and lead feeds; weekly attribution review.
- **Consolidation and grain:** Cohort by campaign and source; account for attribution completeness and maturation.
- **Candidate event rule:** Spend rises but qualified lead/application yield does not respond within expected lag window.
- **Mycroft finding behavior:** Create a finding only when the condition is supported by sufficiently fresh, complete data. Update an existing finding when it is the same underlying issue; create a recurrence relationship if it reappears after recovery. Record rule version, evaluation time, source watermark, metric definition, affected entity PublicIds, and evidence references.
- **Winston / UX behavior:** Winston shows spend and downstream funnel together, labels attribution limitations.
- **Action boundary:** Winston may explain, investigate, draft a task or prepare a permitted workflow. Material financial, legal, personnel, procurement or external communications actions require the relevant authorization and explicit human confirmation.

### P09-X02 — Channel mix shift

- **Data/source:** Prospect source, lead events, application and lease conversion.
- **Evaluation cadence:** Daily capture; weekly mix analysis.
- **Consolidation and grain:** Compare mix and conversion by cohort; exclude unmapped sources from attribution claims.
- **Candidate event rule:** A major channel's share changes materially or a high-volume low-conversion channel dominates.
- **Mycroft finding behavior:** Create a finding only when the condition is supported by sufficiently fresh, complete data. Update an existing finding when it is the same underlying issue; create a recurrence relationship if it reappears after recovery. Record rule version, evaluation time, source watermark, metric definition, affected entity PublicIds, and evidence references.
- **Winston / UX behavior:** Winston explains whether volume shift is helping or hurting qualified demand.
- **Action boundary:** Winston may explain, investigate, draft a task or prepare a permitted workflow. Material financial, legal, personnel, procurement or external communications actions require the relevant authorization and explicit human confirmation.

### P09-X03 — Campaign lead quality decay

- **Data/source:** Prospects, applications, stage progression, leases.
- **Evaluation cadence:** Weekly cohort monitoring.
- **Consolidation and grain:** Require sufficient cohort maturity and sample; segment property and campaign.
- **Candidate event rule:** Campaign lead volume remains stable but qualified application/lease rate declines over mature cohorts.
- **Mycroft finding behavior:** Create a finding only when the condition is supported by sufficiently fresh, complete data. Update an existing finding when it is the same underlying issue; create a recurrence relationship if it reappears after recovery. Record rule version, evaluation time, source watermark, metric definition, affected entity PublicIds, and evidence references.
- **Winston / UX behavior:** Winston identifies campaigns with declining downstream quality and offers review.
- **Action boundary:** Winston may explain, investigate, draft a task or prepare a permitted workflow. Material financial, legal, personnel, procurement or external communications actions require the relevant authorization and explicit human confirmation.

### P09-X04 — Untracked source growth

- **Data/source:** Prospect source values, mapping table, campaign IDs.
- **Evaluation cadence:** Event-driven on new source; daily unmapped scan.
- **Consolidation and grain:** Aggregate new values and impacted leads; do not silently map unknown sources.
- **Candidate event rule:** New or unmapped source values exceed threshold.
- **Mycroft finding behavior:** Create a finding only when the condition is supported by sufficiently fresh, complete data. Update an existing finding when it is the same underlying issue; create a recurrence relationship if it reappears after recovery. Record rule version, evaluation time, source watermark, metric definition, affected entity PublicIds, and evidence references.
- **Winston / UX behavior:** Winston flags attribution blind spots and offers mapping workflow.
- **Action boundary:** Winston may explain, investigate, draft a task or prepare a permitted workflow. Material financial, legal, personnel, procurement or external communications actions require the relevant authorization and explicit human confirmation.

### P09-X05 — Property demand imbalance

- **Data/source:** Lead volume, applications, inventory/availability, leasing pace.
- **Evaluation cadence:** Daily.
- **Consolidation and grain:** Compare lead demand to eligible available inventory and term; use only valid availability data.
- **Candidate event rule:** Demand is disproportionately concentrated in properties with limited inventory while other properties underperform.
- **Mycroft finding behavior:** Create a finding only when the condition is supported by sufficiently fresh, complete data. Update an existing finding when it is the same underlying issue; create a recurrence relationship if it reappears after recovery. Record rule version, evaluation time, source watermark, metric definition, affected entity PublicIds, and evidence references.
- **Winston / UX behavior:** Winston highlights potential marketing allocation mismatch, not an automatic budget move.
- **Action boundary:** Winston may explain, investigate, draft a task or prepare a permitted workflow. Material financial, legal, personnel, procurement or external communications actions require the relevant authorization and explicit human confirmation.

### P09-X06 — Promotion effectiveness erosion

- **Data/source:** Concession usage, lead conversion, effective rent, lease volume.
- **Evaluation cadence:** Weekly; monthly financial validation.
- **Consolidation and grain:** Compare before/after cohorts and seasonality; separate correlation from causal effect.
- **Candidate event rule:** Promotion/concession level increases without corresponding conversion or rent outcome improvement.
- **Mycroft finding behavior:** Create a finding only when the condition is supported by sufficiently fresh, complete data. Update an existing finding when it is the same underlying issue; create a recurrence relationship if it reappears after recovery. Record rule version, evaluation time, source watermark, metric definition, affected entity PublicIds, and evidence references.
- **Winston / UX behavior:** Winston presents evidence and caveats, proposes controlled review.
- **Action boundary:** Winston may explain, investigate, draft a task or prepare a permitted workflow. Material financial, legal, personnel, procurement or external communications actions require the relevant authorization and explicit human confirmation.


## P10 — University Partnership / P3 Manager: additional working examples

**Additional examples in this section:** 6. These supplement the persona-specific examples already in v1.1.

### P10-X01 — Partnership milestone approaching without progress

- **Data/source:** Partnership records, milestone dates/status, assigned actions; requires milestone model.
- **Evaluation cadence:** Daily; hourly within deadline window.
- **Consolidation and grain:** Evaluate by agreement/partner/campus; identify prerequisite tasks.
- **Candidate event rule:** Milestone due soon with no required evidence or dependent action incomplete.
- **Mycroft finding behavior:** Create a finding only when the condition is supported by sufficiently fresh, complete data. Update an existing finding when it is the same underlying issue; create a recurrence relationship if it reappears after recovery. Record rule version, evaluation time, source watermark, metric definition, affected entity PublicIds, and evidence references.
- **Winston / UX behavior:** Winston shows milestone, remaining time, dependencies and accountable owner.
- **Action boundary:** Winston may explain, investigate, draft a task or prepare a permitted workflow. Material financial, legal, personnel, procurement or external communications actions require the relevant authorization and explicit human confirmation.

### P10-X02 — Partner obligation overdue

- **Data/source:** Obligation register, contract dates, deliverables, evidence if modeled.
- **Evaluation cadence:** Daily expected-event scan.
- **Consolidation and grain:** Group by partner/agreement/obligation type; distinguish missing evidence from nonperformance.
- **Candidate event rule:** Obligation due date passes without completion evidence or approved extension.
- **Mycroft finding behavior:** Create a finding only when the condition is supported by sufficiently fresh, complete data. Update an existing finding when it is the same underlying issue; create a recurrence relationship if it reappears after recovery. Record rule version, evaluation time, source watermark, metric definition, affected entity PublicIds, and evidence references.
- **Winston / UX behavior:** Winston presents obligation status and evidence gap; legal interpretation remains with authorized staff.
- **Action boundary:** Winston may explain, investigate, draft a task or prepare a permitted workflow. Material financial, legal, personnel, procurement or external communications actions require the relevant authorization and explicit human confirmation.

### P10-X03 — Enrollment/demand forecast mismatch

- **Data/source:** University enrollment/demand feeds if available, applications, leasing pace, inventory.
- **Evaluation cadence:** Weekly after partner feed refresh.
- **Consolidation and grain:** Align academic term, campus and property catchment; require source freshness.
- **Candidate event rule:** Actual partner demand materially diverges from agreed planning assumptions.
- **Mycroft finding behavior:** Create a finding only when the condition is supported by sufficiently fresh, complete data. Update an existing finding when it is the same underlying issue; create a recurrence relationship if it reappears after recovery. Record rule version, evaluation time, source watermark, metric definition, affected entity PublicIds, and evidence references.
- **Winston / UX behavior:** Winston explains forecast gap and affected housing capacity.
- **Action boundary:** Winston may explain, investigate, draft a task or prepare a permitted workflow. Material financial, legal, personnel, procurement or external communications actions require the relevant authorization and explicit human confirmation.

### P10-X04 — Partner data feed failure

- **Data/source:** Partner feed run metadata, row counts, timestamps, quality checks.
- **Evaluation cadence:** At expected feed time; 15-minute retry window.
- **Consolidation and grain:** Compare to expected schedule and historical row counts; avoid business alert until feed state known.
- **Candidate event rule:** Expected partner data batch missing, incomplete or schema-invalid.
- **Mycroft finding behavior:** Create a finding only when the condition is supported by sufficiently fresh, complete data. Update an existing finding when it is the same underlying issue; create a recurrence relationship if it reappears after recovery. Record rule version, evaluation time, source watermark, metric definition, affected entity PublicIds, and evidence references.
- **Winston / UX behavior:** Winston reports data unavailable and impact on partnership metrics.
- **Action boundary:** Winston may explain, investigate, draft a task or prepare a permitted workflow. Material financial, legal, personnel, procurement or external communications actions require the relevant authorization and explicit human confirmation.

### P10-X05 — Shared initiative dependency blocked

- **Data/source:** Project/task/action records linked to partnership, owners and due dates.
- **Evaluation cadence:** Hourly due-date scan; daily summary.
- **Consolidation and grain:** Build dependency graph from explicit relationships only.
- **Candidate event rule:** A dependent task blocks a milestone or multiple owners await the same decision.
- **Mycroft finding behavior:** Create a finding only when the condition is supported by sufficiently fresh, complete data. Update an existing finding when it is the same underlying issue; create a recurrence relationship if it reappears after recovery. Record rule version, evaluation time, source watermark, metric definition, affected entity PublicIds, and evidence references.
- **Winston / UX behavior:** Winston explains blocker chain and identifies decision owner.
- **Action boundary:** Winston may explain, investigate, draft a task or prepare a permitted workflow. Material financial, legal, personnel, procurement or external communications actions require the relevant authorization and explicit human confirmation.

### P10-X06 — Agreement term/renewal review window

- **Data/source:** Agreement effective/expiry dates, renewal options, legal review actions.
- **Evaluation cadence:** Daily; weekly forward calendar.
- **Consolidation and grain:** Calculate from contractual dates and configurable lead time; no legal conclusion.
- **Candidate event rule:** Review lead time begins and required commercial/legal review is not assigned or started.
- **Mycroft finding behavior:** Create a finding only when the condition is supported by sufficiently fresh, complete data. Update an existing finding when it is the same underlying issue; create a recurrence relationship if it reappears after recovery. Record rule version, evaluation time, source watermark, metric definition, affected entity PublicIds, and evidence references.
- **Winston / UX behavior:** Winston opens a forward-looking renewal preparation item.
- **Action boundary:** Winston may explain, investigate, draft a task or prepare a permitted workflow. Material financial, legal, personnel, procurement or external communications actions require the relevant authorization and explicit human confirmation.


## P11 — Facilities / Maintenance Leader: additional working examples

**Additional examples in this section:** 6. These supplement the persona-specific examples already in v1.1.

### P11-X01 — Critical work order response breach

- **Data/source:** Work orders, priority, created/assigned/accepted timestamps, status.
- **Evaluation cadence:** CDC event-driven; 5–15 minute SLA scan.
- **Consolidation and grain:** Group by property, trade, vendor and age; prioritize life/safety classification only if explicitly captured.
- **Candidate event rule:** Critical/high-priority work order not accepted or progressed within configured SLA.
- **Mycroft finding behavior:** Create a finding only when the condition is supported by sufficiently fresh, complete data. Update an existing finding when it is the same underlying issue; create a recurrence relationship if it reappears after recovery. Record rule version, evaluation time, source watermark, metric definition, affected entity PublicIds, and evidence references.
- **Winston / UX behavior:** Winston provides critical queue and escalation owner.
- **Action boundary:** Winston may explain, investigate, draft a task or prepare a permitted workflow. Material financial, legal, personnel, procurement or external communications actions require the relevant authorization and explicit human confirmation.

### P11-X02 — Repeat failure by system or location

- **Data/source:** Work orders, asset/system/unit, category, reopen history.
- **Evaluation cadence:** Daily pattern scan; immediate critical recurrence.
- **Consolidation and grain:** Cluster across ticket IDs; normalize by asset count and operating exposure.
- **Candidate event rule:** Same asset/system/category generates repeated work orders within defined period.
- **Mycroft finding behavior:** Create a finding only when the condition is supported by sufficiently fresh, complete data. Update an existing finding when it is the same underlying issue; create a recurrence relationship if it reappears after recovery. Record rule version, evaluation time, source watermark, metric definition, affected entity PublicIds, and evidence references.
- **Winston / UX behavior:** Winston identifies repeat pattern and recommends inspection/root-cause work.
- **Action boundary:** Winston may explain, investigate, draft a task or prepare a permitted workflow. Material financial, legal, personnel, procurement or external communications actions require the relevant authorization and explicit human confirmation.

### P11-X03 — Parts or vendor dependency delay

- **Data/source:** Work order status, purchase requisition/PO/parts receipt if modeled.
- **Evaluation cadence:** Hourly for open blockers; daily summary.
- **Consolidation and grain:** Join explicit dependency IDs; distinguish unknown blocker from confirmed supply delay.
- **Candidate event rule:** Work order is blocked by parts/vendor beyond expected lead time.
- **Mycroft finding behavior:** Create a finding only when the condition is supported by sufficiently fresh, complete data. Update an existing finding when it is the same underlying issue; create a recurrence relationship if it reappears after recovery. Record rule version, evaluation time, source watermark, metric definition, affected entity PublicIds, and evidence references.
- **Winston / UX behavior:** Winston explains blocker and downstream work orders affected.
- **Action boundary:** Winston may explain, investigate, draft a task or prepare a permitted workflow. Material financial, legal, personnel, procurement or external communications actions require the relevant authorization and explicit human confirmation.

### P11-X04 — Preventive maintenance overdue

- **Data/source:** Asset register, preventive maintenance schedule, completion records if modeled.
- **Evaluation cadence:** Daily expected-event scan.
- **Consolidation and grain:** Evaluate by asset criticality and due date; if schedule data absent, mark unsupported.
- **Candidate event rule:** Scheduled maintenance is due/overdue without completion record.
- **Mycroft finding behavior:** Create a finding only when the condition is supported by sufficiently fresh, complete data. Update an existing finding when it is the same underlying issue; create a recurrence relationship if it reappears after recovery. Record rule version, evaluation time, source watermark, metric definition, affected entity PublicIds, and evidence references.
- **Winston / UX behavior:** Winston surfaces overdue asset list and risk category supported by data.
- **Action boundary:** Winston may explain, investigate, draft a task or prepare a permitted workflow. Material financial, legal, personnel, procurement or external communications actions require the relevant authorization and explicit human confirmation.

### P11-X05 — Work order closure quality concern

- **Data/source:** Work order close/reopen, resolution code, notes/evidence if modeled.
- **Evaluation cadence:** Daily; weekly recurrence scan.
- **Consolidation and grain:** Compare closure and reopen cohorts; do not infer poor quality from short duration alone.
- **Candidate event rule:** Tickets close rapidly but reopen frequently or lack required resolution evidence.
- **Mycroft finding behavior:** Create a finding only when the condition is supported by sufficiently fresh, complete data. Update an existing finding when it is the same underlying issue; create a recurrence relationship if it reappears after recovery. Record rule version, evaluation time, source watermark, metric definition, affected entity PublicIds, and evidence references.
- **Winston / UX behavior:** Winston highlights closure quality pattern and sample tickets.
- **Action boundary:** Winston may explain, investigate, draft a task or prepare a permitted workflow. Material financial, legal, personnel, procurement or external communications actions require the relevant authorization and explicit human confirmation.

### P11-X06 — Maintenance backlog forecast

- **Data/source:** Open work orders, creation/closure velocity, priority and staffing/vendor capacity if available.
- **Evaluation cadence:** Daily trend; weekly projection.
- **Consolidation and grain:** Use trailing completion rate and queue mix; label projection assumptions.
- **Candidate event rule:** Projected backlog age or count exceeds threshold given recent throughput.
- **Mycroft finding behavior:** Create a finding only when the condition is supported by sufficiently fresh, complete data. Update an existing finding when it is the same underlying issue; create a recurrence relationship if it reappears after recovery. Record rule version, evaluation time, source watermark, metric definition, affected entity PublicIds, and evidence references.
- **Winston / UX behavior:** Winston shows projected backlog trajectory and capacity assumptions.
- **Action boundary:** Winston may explain, investigate, draft a task or prepare a permitted workflow. Material financial, legal, personnel, procurement or external communications actions require the relevant authorization and explicit human confirmation.


## P12 — Procurement / Vendor Manager: additional working examples

**Additional examples in this section:** 6. These supplement the persona-specific examples already in v1.1.

### P12-X01 — Vendor concentration risk

- **Data/source:** Vendor assignments, spend/transactions, work orders, POs if modeled.
- **Evaluation cadence:** Weekly; immediate for critical single-source dependency.
- **Consolidation and grain:** Aggregate by trade/category/property and normalize by vendor coverage.
- **Candidate event rule:** One vendor carries excessive share of critical work or spend beyond concentration policy.
- **Mycroft finding behavior:** Create a finding only when the condition is supported by sufficiently fresh, complete data. Update an existing finding when it is the same underlying issue; create a recurrence relationship if it reappears after recovery. Record rule version, evaluation time, source watermark, metric definition, affected entity PublicIds, and evidence references.
- **Winston / UX behavior:** Winston identifies concentration and affected service lines; suggest sourcing review.
- **Action boundary:** Winston may explain, investigate, draft a task or prepare a permitted workflow. Material financial, legal, personnel, procurement or external communications actions require the relevant authorization and explicit human confirmation.

### P12-X02 — Purchase order approval aging

- **Data/source:** PO records, approval steps/timestamps if modeled.
- **Evaluation cadence:** Hourly queue scan.
- **Consolidation and grain:** Group by approver, amount band, property and urgency; if approval chain absent, do not infer.
- **Candidate event rule:** PO waits beyond approval SLA or blocks a critical work order/project.
- **Mycroft finding behavior:** Create a finding only when the condition is supported by sufficiently fresh, complete data. Update an existing finding when it is the same underlying issue; create a recurrence relationship if it reappears after recovery. Record rule version, evaluation time, source watermark, metric definition, affected entity PublicIds, and evidence references.
- **Winston / UX behavior:** Winston identifies stalled approval and downstream blocker.
- **Action boundary:** Winston may explain, investigate, draft a task or prepare a permitted workflow. Material financial, legal, personnel, procurement or external communications actions require the relevant authorization and explicit human confirmation.

### P12-X03 — Invoice-to-PO mismatch

- **Data/source:** Invoice, PO, receipt, financial transaction data if integrated.
- **Evaluation cadence:** After invoice/receipt load; daily reconciliation.
- **Consolidation and grain:** Match by vendor, PO, line, tax/freight rules; hold ambiguous matches for review.
- **Candidate event rule:** Invoice amount/quantity differs from approved PO or receipt beyond tolerance.
- **Mycroft finding behavior:** Create a finding only when the condition is supported by sufficiently fresh, complete data. Update an existing finding when it is the same underlying issue; create a recurrence relationship if it reappears after recovery. Record rule version, evaluation time, source watermark, metric definition, affected entity PublicIds, and evidence references.
- **Winston / UX behavior:** Winston presents variance and source documents/records available to role.
- **Action boundary:** Winston may explain, investigate, draft a task or prepare a permitted workflow. Material financial, legal, personnel, procurement or external communications actions require the relevant authorization and explicit human confirmation.

### P12-X04 — Vendor service deterioration

- **Data/source:** Work orders, vendor response/close timestamps, reopen/quality codes.
- **Evaluation cadence:** Weekly; event-driven severe issue.
- **Consolidation and grain:** Segment by trade and job complexity; compare like-for-like work.
- **Candidate event rule:** Vendor SLA attainment or repeat-repair rate deteriorates across sufficient sample.
- **Mycroft finding behavior:** Create a finding only when the condition is supported by sufficiently fresh, complete data. Update an existing finding when it is the same underlying issue; create a recurrence relationship if it reappears after recovery. Record rule version, evaluation time, source watermark, metric definition, affected entity PublicIds, and evidence references.
- **Winston / UX behavior:** Winston provides scorecard with sample size and caveats.
- **Action boundary:** Winston may explain, investigate, draft a task or prepare a permitted workflow. Material financial, legal, personnel, procurement or external communications actions require the relevant authorization and explicit human confirmation.

### P12-X05 — Contract expiry or renewal preparation

- **Data/source:** Vendor contract records, expiry dates, obligations; requires contract model.
- **Evaluation cadence:** Daily; weekly horizon.
- **Consolidation and grain:** Evaluate active contract and notice period; do not treat absent contract data as no contract.
- **Candidate event rule:** Contract reaches configured renewal lead time without assigned review or sourcing decision.
- **Mycroft finding behavior:** Create a finding only when the condition is supported by sufficiently fresh, complete data. Update an existing finding when it is the same underlying issue; create a recurrence relationship if it reappears after recovery. Record rule version, evaluation time, source watermark, metric definition, affected entity PublicIds, and evidence references.
- **Winston / UX behavior:** Winston creates forward review alert and lists dependent properties/services.
- **Action boundary:** Winston may explain, investigate, draft a task or prepare a permitted workflow. Material financial, legal, personnel, procurement or external communications actions require the relevant authorization and explicit human confirmation.

### P12-X06 — Spend anomaly or split purchase pattern

- **Data/source:** Financial transactions, vendor, account, PO if available.
- **Evaluation cadence:** Daily after finance batch; weekly pattern scan.
- **Consolidation and grain:** Cluster by vendor, amount, time, category and property; flag as review signal, not fraud conclusion.
- **Candidate event rule:** Repeated similar purchases or vendor spend exceed expected band or approval threshold pattern.
- **Mycroft finding behavior:** Create a finding only when the condition is supported by sufficiently fresh, complete data. Update an existing finding when it is the same underlying issue; create a recurrence relationship if it reappears after recovery. Record rule version, evaluation time, source watermark, metric definition, affected entity PublicIds, and evidence references.
- **Winston / UX behavior:** Winston presents anomaly evidence and recommends procurement/finance review.
- **Action boundary:** Winston may explain, investigate, draft a task or prepare a permitted workflow. Material financial, legal, personnel, procurement or external communications actions require the relevant authorization and explicit human confirmation.


## P13 — Development / Capital Projects Leader: additional working examples

**Additional examples in this section:** 6. These supplement the persona-specific examples already in v1.1.

### P13-X01 — Forecast-at-completion deterioration

- **Data/source:** Project budget, actual costs, forecast lines, commitments if modeled.
- **Evaluation cadence:** After each project/finance load; daily materiality scan.
- **Consolidation and grain:** Separate actual, committed, forecast-to-complete and contingency; prevent double counting.
- **Candidate event rule:** Forecast at completion exceeds approved budget by amount/percentage threshold.
- **Mycroft finding behavior:** Create a finding only when the condition is supported by sufficiently fresh, complete data. Update an existing finding when it is the same underlying issue; create a recurrence relationship if it reappears after recovery. Record rule version, evaluation time, source watermark, metric definition, affected entity PublicIds, and evidence references.
- **Winston / UX behavior:** Winston explains variance bridge and affected project decision.
- **Action boundary:** Winston may explain, investigate, draft a task or prepare a permitted workflow. Material financial, legal, personnel, procurement or external communications actions require the relevant authorization and explicit human confirmation.

### P13-X02 — Milestone slippage threatens downstream work

- **Data/source:** Project milestones, task dependencies, dates, status.
- **Evaluation cadence:** Event-driven milestone change; daily look-ahead.
- **Consolidation and grain:** Use explicit dependency graph and baseline version; distinguish revised baseline from actual slippage.
- **Candidate event rule:** Critical milestone slips beyond float or blocks dependent milestone.
- **Mycroft finding behavior:** Create a finding only when the condition is supported by sufficiently fresh, complete data. Update an existing finding when it is the same underlying issue; create a recurrence relationship if it reappears after recovery. Record rule version, evaluation time, source watermark, metric definition, affected entity PublicIds, and evidence references.
- **Winston / UX behavior:** Winston shows critical path impact and decisions needed.
- **Action boundary:** Winston may explain, investigate, draft a task or prepare a permitted workflow. Material financial, legal, personnel, procurement or external communications actions require the relevant authorization and explicit human confirmation.

### P13-X03 — Change order accumulation

- **Data/source:** Change orders, project budget, approval state if modeled.
- **Evaluation cadence:** Event-driven; weekly cumulative scan.
- **Consolidation and grain:** Aggregate by project and trade; separate requested, approved and rejected.
- **Candidate event rule:** Approved/pending change orders cumulatively consume contingency or exceed approval band.
- **Mycroft finding behavior:** Create a finding only when the condition is supported by sufficiently fresh, complete data. Update an existing finding when it is the same underlying issue; create a recurrence relationship if it reappears after recovery. Record rule version, evaluation time, source watermark, metric definition, affected entity PublicIds, and evidence references.
- **Winston / UX behavior:** Winston shows cumulative exposure and approval state; do not treat pending as committed actual.
- **Action boundary:** Winston may explain, investigate, draft a task or prepare a permitted workflow. Material financial, legal, personnel, procurement or external communications actions require the relevant authorization and explicit human confirmation.

### P13-X04 — Project invoice/actual mismatch

- **Data/source:** Project costs, invoices, financial transactions, PO/receipt if available.
- **Evaluation cadence:** After financial load; daily reconciliation.
- **Consolidation and grain:** Reconcile source IDs and coding; identify unallocated costs.
- **Candidate event rule:** Project-coded actuals lack project allocation or exceed invoice/PO support.
- **Mycroft finding behavior:** Create a finding only when the condition is supported by sufficiently fresh, complete data. Update an existing finding when it is the same underlying issue; create a recurrence relationship if it reappears after recovery. Record rule version, evaluation time, source watermark, metric definition, affected entity PublicIds, and evidence references.
- **Winston / UX behavior:** Winston lists transactions and coding exceptions for review.
- **Action boundary:** Winston may explain, investigate, draft a task or prepare a permitted workflow. Material financial, legal, personnel, procurement or external communications actions require the relevant authorization and explicit human confirmation.

### P13-X05 — Schedule recovery not credible

- **Data/source:** Milestone history, baseline and forecast dates, task completion velocity.
- **Evaluation cadence:** Weekly.
- **Consolidation and grain:** Compare baseline vintages and achieved milestone velocity; identify forecast churn.
- **Candidate event rule:** Forecast dates repeatedly move without proportional completion progress.
- **Mycroft finding behavior:** Create a finding only when the condition is supported by sufficiently fresh, complete data. Update an existing finding when it is the same underlying issue; create a recurrence relationship if it reappears after recovery. Record rule version, evaluation time, source watermark, metric definition, affected entity PublicIds, and evidence references.
- **Winston / UX behavior:** Winston explains forecast instability and suggests re-baselining review.
- **Action boundary:** Winston may explain, investigate, draft a task or prepare a permitted workflow. Material financial, legal, personnel, procurement or external communications actions require the relevant authorization and explicit human confirmation.

### P13-X06 — Operational handover readiness gap

- **Data/source:** Project closeout, asset register, warranties, manuals, inspections if modeled.
- **Evaluation cadence:** Daily near handover; weekly otherwise.
- **Consolidation and grain:** Evaluate checklist dependencies; show unsupported artifact types as not tracked.
- **Candidate event rule:** Project approaches handover while required closeout artifacts or ownership assignments remain incomplete.
- **Mycroft finding behavior:** Create a finding only when the condition is supported by sufficiently fresh, complete data. Update an existing finding when it is the same underlying issue; create a recurrence relationship if it reappears after recovery. Record rule version, evaluation time, source watermark, metric definition, affected entity PublicIds, and evidence references.
- **Winston / UX behavior:** Winston gives handover readiness and missing evidence.
- **Action boundary:** Winston may explain, investigate, draft a task or prepare a permitted workflow. Material financial, legal, personnel, procurement or external communications actions require the relevant authorization and explicit human confirmation.


## P14 — Investor / Ownership Reporting: additional working examples

**Additional examples in this section:** 6. These supplement the persona-specific examples already in v1.1.

### P14-X01 — Reporting package data changed after review

- **Data/source:** Report runs, financial transactions, semantic metric versions, report status.
- **Evaluation cadence:** Event-driven after report generation; daily package lock check.
- **Consolidation and grain:** Track exact report snapshot and source versions; distinguish draft from issued.
- **Candidate event rule:** Material source or metric change affects a previously reviewed package.
- **Mycroft finding behavior:** Create a finding only when the condition is supported by sufficiently fresh, complete data. Update an existing finding when it is the same underlying issue; create a recurrence relationship if it reappears after recovery. Record rule version, evaluation time, source watermark, metric definition, affected entity PublicIds, and evidence references.
- **Winston / UX behavior:** Winston flags impacted package, changed values and re-review requirement.
- **Action boundary:** Winston may explain, investigate, draft a task or prepare a permitted workflow. Material financial, legal, personnel, procurement or external communications actions require the relevant authorization and explicit human confirmation.

### P14-X02 — Ownership allocation discrepancy

- **Data/source:** Legal entity, ownership percentages, allocation records if modeled.
- **Evaluation cadence:** After allocation batch; monthly reconciliation.
- **Consolidation and grain:** Validate effective dates and entity scope; do not infer waterfalls if not modeled.
- **Candidate event rule:** Allocation totals do not reconcile to 100% or expected entity-level balances.
- **Mycroft finding behavior:** Create a finding only when the condition is supported by sufficiently fresh, complete data. Update an existing finding when it is the same underlying issue; create a recurrence relationship if it reappears after recovery. Record rule version, evaluation time, source watermark, metric definition, affected entity PublicIds, and evidence references.
- **Winston / UX behavior:** Winston reports structural discrepancy and blocks unsupported distribution conclusion.
- **Action boundary:** Winston may explain, investigate, draft a task or prepare a permitted workflow. Material financial, legal, personnel, procurement or external communications actions require the relevant authorization and explicit human confirmation.

### P14-X03 — Investor metric restatement

- **Data/source:** Financial transactions, semantic metrics, report snapshots.
- **Evaluation cadence:** Event-driven on late-arriving/restated data.
- **Consolidation and grain:** Compare prior and current snapshot; preserve audit trail and period status.
- **Candidate event rule:** Previously reported KPI changes beyond materiality after source correction.
- **Mycroft finding behavior:** Create a finding only when the condition is supported by sufficiently fresh, complete data. Update an existing finding when it is the same underlying issue; create a recurrence relationship if it reappears after recovery. Record rule version, evaluation time, source watermark, metric definition, affected entity PublicIds, and evidence references.
- **Winston / UX behavior:** Winston quantifies restatement and identifies affected reports.
- **Action boundary:** Winston may explain, investigate, draft a task or prepare a permitted workflow. Material financial, legal, personnel, procurement or external communications actions require the relevant authorization and explicit human confirmation.

### P14-X04 — Covenant or lender threshold proximity

- **Data/source:** Debt/covenant records, NOI, occupancy, debt service if modeled.
- **Evaluation cadence:** Monthly; more frequent near threshold.
- **Consolidation and grain:** Use approved covenant definition and source version; if covenant data absent, show not monitored.
- **Candidate event rule:** Metric approaches configured covenant threshold or required source inputs are stale.
- **Mycroft finding behavior:** Create a finding only when the condition is supported by sufficiently fresh, complete data. Update an existing finding when it is the same underlying issue; create a recurrence relationship if it reappears after recovery. Record rule version, evaluation time, source watermark, metric definition, affected entity PublicIds, and evidence references.
- **Winston / UX behavior:** Winston reports headroom and calculation provenance, not legal compliance certification.
- **Action boundary:** Winston may explain, investigate, draft a task or prepare a permitted workflow. Material financial, legal, personnel, procurement or external communications actions require the relevant authorization and explicit human confirmation.

### P14-X05 — Distribution readiness exception

- **Data/source:** Cash, ownership allocation, distribution approvals if modeled.
- **Evaluation cadence:** At each distribution cycle; daily near scheduled date.
- **Consolidation and grain:** Evaluate only explicit distribution workflow and approvals.
- **Candidate event rule:** Required cash, allocation or approval evidence is missing.
- **Mycroft finding behavior:** Create a finding only when the condition is supported by sufficiently fresh, complete data. Update an existing finding when it is the same underlying issue; create a recurrence relationship if it reappears after recovery. Record rule version, evaluation time, source watermark, metric definition, affected entity PublicIds, and evidence references.
- **Winston / UX behavior:** Winston presents readiness checklist; no automated payment.
- **Action boundary:** Winston may explain, investigate, draft a task or prepare a permitted workflow. Material financial, legal, personnel, procurement or external communications actions require the relevant authorization and explicit human confirmation.

### P14-X06 — Investor communication deadline

- **Data/source:** Reporting calendar, package status, review actions.
- **Evaluation cadence:** Daily; hourly near deadline.
- **Consolidation and grain:** Calendar-driven evaluation and owner mapping.
- **Candidate event rule:** External reporting deadline approaches with package incomplete or unapproved.
- **Mycroft finding behavior:** Create a finding only when the condition is supported by sufficiently fresh, complete data. Update an existing finding when it is the same underlying issue; create a recurrence relationship if it reappears after recovery. Record rule version, evaluation time, source watermark, metric definition, affected entity PublicIds, and evidence references.
- **Winston / UX behavior:** Winston summarizes outstanding items and required sign-offs.
- **Action boundary:** Winston may explain, investigate, draft a task or prepare a permitted workflow. Material financial, legal, personnel, procurement or external communications actions require the relevant authorization and explicit human confirmation.


## P15 — CIO / Data / Platform Administrator: additional working examples

**Additional examples in this section:** 8. These supplement the persona-specific examples already in v1.1.

### P15-X01 — CDC capture lag or stopped capture

- **Data/source:** CDC capture job state, max LSN, transaction log, capture errors.
- **Evaluation cadence:** 1–5 minutes.
- **Consolidation and grain:** Track per capture instance/database; distinguish low activity from stalled capture.
- **Candidate event rule:** Capture lag exceeds threshold, capture job stops, or expected LSN progression stalls.
- **Mycroft finding behavior:** Create a finding only when the condition is supported by sufficiently fresh, complete data. Update an existing finding when it is the same underlying issue; create a recurrence relationship if it reappears after recovery. Record rule version, evaluation time, source watermark, metric definition, affected entity PublicIds, and evidence references.
- **Winston / UX behavior:** Winston gives platform incident, affected tables and business monitors delayed.
- **Action boundary:** Winston may explain, investigate, draft a task or prepare a permitted workflow. Material financial, legal, personnel, procurement or external communications actions require the relevant authorization and explicit human confirmation.

### P15-X02 — CDC retention gap risk

- **Data/source:** CDC cleanup watermark, consumer checkpoint, oldest unprocessed LSN.
- **Evaluation cadence:** 1–5 minutes.
- **Consolidation and grain:** Calculate recoverable window and estimated time to loss; alert before gap occurs.
- **Candidate event rule:** Consumer checkpoint approaches or falls behind retention cleanup watermark.
- **Mycroft finding behavior:** Create a finding only when the condition is supported by sufficiently fresh, complete data. Update an existing finding when it is the same underlying issue; create a recurrence relationship if it reappears after recovery. Record rule version, evaluation time, source watermark, metric definition, affected entity PublicIds, and evidence references.
- **Winston / UX behavior:** Winston identifies risk, impacted capture instances and recovery urgency.
- **Action boundary:** Winston may explain, investigate, draft a task or prepare a permitted workflow. Material financial, legal, personnel, procurement or external communications actions require the relevant authorization and explicit human confirmation.

### P15-X03 — Event processing backlog

- **Data/source:** Mycroft inbox, retry queue, processing timestamps, worker heartbeat.
- **Evaluation cadence:** 1–5 minutes.
- **Consolidation and grain:** Group by event type/table and worker; detect poison-message concentration.
- **Candidate event rule:** Oldest unprocessed event age or queue depth exceeds capacity threshold.
- **Mycroft finding behavior:** Create a finding only when the condition is supported by sufficiently fresh, complete data. Update an existing finding when it is the same underlying issue; create a recurrence relationship if it reappears after recovery. Record rule version, evaluation time, source watermark, metric definition, affected entity PublicIds, and evidence references.
- **Winston / UX behavior:** Winston reports backlog age, affected domains and safe operational actions.
- **Action boundary:** Winston may explain, investigate, draft a task or prepare a permitted workflow. Material financial, legal, personnel, procurement or external communications actions require the relevant authorization and explicit human confirmation.

### P15-X04 — Semantic metric freshness breach

- **Data/source:** Source batch metadata, semantic snapshot timestamps, dependency graph.
- **Evaluation cadence:** At expected batch completion; 5–15 minute monitor.
- **Consolidation and grain:** Propagate freshness state through dependency graph; suppress false business findings.
- **Candidate event rule:** A metric's required source is stale, incomplete or failed.
- **Mycroft finding behavior:** Create a finding only when the condition is supported by sufficiently fresh, complete data. Update an existing finding when it is the same underlying issue; create a recurrence relationship if it reappears after recovery. Record rule version, evaluation time, source watermark, metric definition, affected entity PublicIds, and evidence references.
- **Winston / UX behavior:** Winston shows affected personas, dashboards and rules.
- **Action boundary:** Winston may explain, investigate, draft a task or prepare a permitted workflow. Material financial, legal, personnel, procurement or external communications actions require the relevant authorization and explicit human confirmation.

### P15-X05 — PublicId/API contract regression

- **Data/source:** API schema/version metadata, logs/contract tests if integrated.
- **Evaluation cadence:** On deployment; continuous synthetic checks.
- **Consolidation and grain:** Run contract tests and inspect representative responses; never log sensitive payloads.
- **Candidate event rule:** A response exposes BIGINT identifiers, breaks required GUID contract or removes a required field.
- **Mycroft finding behavior:** Create a finding only when the condition is supported by sufficiently fresh, complete data. Update an existing finding when it is the same underlying issue; create a recurrence relationship if it reappears after recovery. Record rule version, evaluation time, source watermark, metric definition, affected entity PublicIds, and evidence references.
- **Winston / UX behavior:** Winston raises technical governance issue to platform admins.
- **Action boundary:** Winston may explain, investigate, draft a task or prepare a permitted workflow. Material financial, legal, personnel, procurement or external communications actions require the relevant authorization and explicit human confirmation.

### P15-X06 — Authorization scope anomaly

- **Data/source:** Audit events, permission changes, scope assignments, access-denied rates.
- **Evaluation cadence:** Event-driven; daily pattern review.
- **Consolidation and grain:** Compare before/after role grants; require admin approval and audit evidence.
- **Candidate event rule:** Unexpected privilege expansion, scope broadening or unusual access-denied spike.
- **Mycroft finding behavior:** Create a finding only when the condition is supported by sufficiently fresh, complete data. Update an existing finding when it is the same underlying issue; create a recurrence relationship if it reappears after recovery. Record rule version, evaluation time, source watermark, metric definition, affected entity PublicIds, and evidence references.
- **Winston / UX behavior:** Winston describes exact permission change and affected scope; never disclose protected records.
- **Action boundary:** Winston may explain, investigate, draft a task or prepare a permitted workflow. Material financial, legal, personnel, procurement or external communications actions require the relevant authorization and explicit human confirmation.

### P15-X07 — Pipeline row-count/schema drift

- **Data/source:** ETL run metadata, row counts, schema versions, quality checks.
- **Evaluation cadence:** At every batch; compare historical profile daily.
- **Consolidation and grain:** Compare source batch and historical seasonal profile; identify downstream dependencies.
- **Candidate event rule:** Row counts deviate beyond tolerance, required column disappears, or null/duplicate rates spike.
- **Mycroft finding behavior:** Create a finding only when the condition is supported by sufficiently fresh, complete data. Update an existing finding when it is the same underlying issue; create a recurrence relationship if it reappears after recovery. Record rule version, evaluation time, source watermark, metric definition, affected entity PublicIds, and evidence references.
- **Winston / UX behavior:** Winston says which metrics are affected and whether findings are suspended.
- **Action boundary:** Winston may explain, investigate, draft a task or prepare a permitted workflow. Material financial, legal, personnel, procurement or external communications actions require the relevant authorization and explicit human confirmation.

### P15-X08 — Worker deployment/configuration mismatch

- **Data/source:** Application version, rule version, worker heartbeat, config version.
- **Evaluation cadence:** On deployment and every 5 minutes.
- **Consolidation and grain:** Compare deployed versions and expected configuration.
- **Candidate event rule:** Worker fleet runs incompatible rule/config version or lacks required capture instance.
- **Mycroft finding behavior:** Create a finding only when the condition is supported by sufficiently fresh, complete data. Update an existing finding when it is the same underlying issue; create a recurrence relationship if it reappears after recovery. Record rule version, evaluation time, source watermark, metric definition, affected entity PublicIds, and evidence references.
- **Winston / UX behavior:** Winston reports operational risk and affected processing partitions.
- **Action boundary:** Winston may explain, investigate, draft a task or prepare a permitted workflow. Material financial, legal, personnel, procurement or external communications actions require the relevant authorization and explicit human confirmation.


## P16 — Legal / Risk / Compliance: additional working examples

**Additional examples in this section:** 6. These supplement the persona-specific examples already in v1.1.

### P16-X01 — Contractual notice window approaching

- **Data/source:** Agreement/contract dates, notice period, owner and review actions; requires obligation model.
- **Evaluation cadence:** Daily; hourly inside notice window.
- **Consolidation and grain:** Evaluate by agreement, counterparty and notice clause; source clause must be structured/validated.
- **Candidate event rule:** Notice deadline enters configured lead-time window without assigned legal/commercial review.
- **Mycroft finding behavior:** Create a finding only when the condition is supported by sufficiently fresh, complete data. Update an existing finding when it is the same underlying issue; create a recurrence relationship if it reappears after recovery. Record rule version, evaluation time, source watermark, metric definition, affected entity PublicIds, and evidence references.
- **Winston / UX behavior:** Winston shows deadline, source clause reference and responsible owner; no legal advice.
- **Action boundary:** Winston may explain, investigate, draft a task or prepare a permitted workflow. Material financial, legal, personnel, procurement or external communications actions require the relevant authorization and explicit human confirmation.

### P16-X02 — Evidence missing for controlled process

- **Data/source:** Approval records, audit events, required evidence checklist if modeled.
- **Evaluation cadence:** Event-driven; daily control scan.
- **Consolidation and grain:** Compare action type to configured control matrix; distinguish no evidence from no process support.
- **Candidate event rule:** A controlled action lacks required approval/evidence or evidence link becomes unavailable.
- **Mycroft finding behavior:** Create a finding only when the condition is supported by sufficiently fresh, complete data. Update an existing finding when it is the same underlying issue; create a recurrence relationship if it reappears after recovery. Record rule version, evaluation time, source watermark, metric definition, affected entity PublicIds, and evidence references.
- **Winston / UX behavior:** Winston identifies control gap and required evidence, routes to compliance owner.
- **Action boundary:** Winston may explain, investigate, draft a task or prepare a permitted workflow. Material financial, legal, personnel, procurement or external communications actions require the relevant authorization and explicit human confirmation.

### P16-X03 — Policy exception concentration

- **Data/source:** Lease exceptions, concessions, procurement exceptions, access changes, approvals.
- **Evaluation cadence:** Weekly; immediate for high-risk categories.
- **Consolidation and grain:** Aggregate by policy, entity and approver; compare approved exceptions separately.
- **Candidate event rule:** Exception rate or repeated exceptions by property/approver exceeds threshold.
- **Mycroft finding behavior:** Create a finding only when the condition is supported by sufficiently fresh, complete data. Update an existing finding when it is the same underlying issue; create a recurrence relationship if it reappears after recovery. Record rule version, evaluation time, source watermark, metric definition, affected entity PublicIds, and evidence references.
- **Winston / UX behavior:** Winston shows trend and supporting records, avoids asserting misconduct.
- **Action boundary:** Winston may explain, investigate, draft a task or prepare a permitted workflow. Material financial, legal, personnel, procurement or external communications actions require the relevant authorization and explicit human confirmation.

### P16-X04 — Sensitive data access pattern change

- **Data/source:** Audit events, role grants, export events if logged.
- **Evaluation cadence:** Event-driven for privilege changes; daily anomaly scan.
- **Consolidation and grain:** Use minimum necessary metadata; respect privacy, avoid profiling unsupported by policy.
- **Candidate event rule:** Bulk access/export or access outside normal scope exceeds policy threshold.
- **Mycroft finding behavior:** Create a finding only when the condition is supported by sufficiently fresh, complete data. Update an existing finding when it is the same underlying issue; create a recurrence relationship if it reappears after recovery. Record rule version, evaluation time, source watermark, metric definition, affected entity PublicIds, and evidence references.
- **Winston / UX behavior:** Winston alerts authorized security/compliance persona without exposing sensitive payload.
- **Action boundary:** Winston may explain, investigate, draft a task or prepare a permitted workflow. Material financial, legal, personnel, procurement or external communications actions require the relevant authorization and explicit human confirmation.

### P16-X05 — Regulatory evidence retention risk

- **Data/source:** Document/evidence metadata, retention schedule, legal hold if modeled.
- **Evaluation cadence:** Daily expected-event scan.
- **Consolidation and grain:** Evaluate explicit retention/hold metadata; do not infer legal hold from document text.
- **Candidate event rule:** Required evidence approaches retention expiry or is deleted while hold is active.
- **Mycroft finding behavior:** Create a finding only when the condition is supported by sufficiently fresh, complete data. Update an existing finding when it is the same underlying issue; create a recurrence relationship if it reappears after recovery. Record rule version, evaluation time, source watermark, metric definition, affected entity PublicIds, and evidence references.
- **Winston / UX behavior:** Winston flags record set and required preservation workflow.
- **Action boundary:** Winston may explain, investigate, draft a task or prepare a permitted workflow. Material financial, legal, personnel, procurement or external communications actions require the relevant authorization and explicit human confirmation.

### P16-X06 — Unresolved incident recurrence

- **Data/source:** Incident/action register, control findings, corrective actions.
- **Evaluation cadence:** Daily; weekly recurrence analysis.
- **Consolidation and grain:** Link incident, corrective action and control taxonomy; retain closure evidence.
- **Candidate event rule:** Same control issue recurs after prior closure or corrective action overdue.
- **Mycroft finding behavior:** Create a finding only when the condition is supported by sufficiently fresh, complete data. Update an existing finding when it is the same underlying issue; create a recurrence relationship if it reappears after recovery. Record rule version, evaluation time, source watermark, metric definition, affected entity PublicIds, and evidence references.
- **Winston / UX behavior:** Winston explains recurrence and prior remediation history, proposes reassessment.
- **Action boundary:** Winston may explain, investigate, draft a task or prepare a permitted workflow. Material financial, legal, personnel, procurement or external communications actions require the relevant authorization and explicit human confirmation.


## 35. Cross-persona event correlation patterns

The most valuable Mycroft findings will often span multiple personas. The following patterns should create one underlying parent finding with carefully scoped child findings or audience-specific views.

| Pattern | Correlated evidence | Parent finding | Persona-specific Winston views |
|---|---|---|---|
| Leasing demand / capacity mismatch | Lead volume, application conversion, leasing pace, available inventory, turn readiness | Term lease-up capacity risk | P07 funnel and pace; P06 move-in readiness; P05 property intervention; P02 regional capacity; P01 portfolio exposure |
| Renewal exposure cluster | Lease expirations, renewal events, offers, acceptance, rent changes, future occupancy | Renewal retention risk | P07 renewal work queue; P06 resident follow-up; P05 property comparison; P04 asset plan; P01 portfolio risk |
| Revenue / cash mismatch | Lease charge schedules, financial transactions, receivable snapshots, cash applications | Revenue-to-cash reconciliation risk | P03 reconciliation; P06 account follow-up; P02 operational process; P01 exposure summary |
| Expense / work-order relationship | Work order volume, vendor spend, financial transactions, budget and forecast | Maintenance cost pressure | P11 service quality; P12 vendor/spend review; P03 expense variance; P04 asset economics; P02 operating response |
| Capital project / occupancy impact | Project milestones, unit availability, turn status, leasing demand, project costs | Capital delivery threatens leasing readiness | P13 schedule/cost; P11 field work; P06 move-in impact; P05 regional coordination; P02 operational escalation |
| Data quality / business metric integrity | CDC lag, batch status, row-count drift, semantic freshness, KPI changes | Business insight reliability incident | P15 technical incident; affected personas see qualified or suspended metrics; Winston explains data limitation |
| Contract / vendor / service exposure | Vendor contract dates, work orders, spend, project dependencies, obligations | Vendor continuity risk | P12 sourcing; P11 maintenance; P13 project delivery; P16 contractual review; P02 operating continuity |
| Financial restatement / reporting impact | Late transactions, semantic metric versions, report snapshots, approval state | Previously reviewed result changed | P03 financial analysis; P14 investor reporting; P01 executive briefing; P15 data lineage |

### 35.1 Correlation rules

- Correlate only through explicit entity relationships, approved matching logic or governed semantic dimensions.
- Keep the parent finding's evidence and severity authoritative; child views must not independently inflate the same exposure.
- Do not claim causality from temporal correlation. Winston must use language such as “coincides with,” “may be contributing,” or “is associated with” unless causal evidence exists.
- If one source is stale, mark the parent finding's confidence/completeness accordingly and suppress conclusions that depend on that source.
- Route each child view only to personas with permission to see its underlying records.
- When multiple users act on one finding, maintain one shared lifecycle and distinct user-specific notification/acknowledgement states.

## 36. Rule configuration contract

Every production monitor should be represented as versioned configuration, not hard-coded one-off notification code.

Minimum fields:

| Field | Purpose |
|---|---|
| RulePublicId | Stable GUID identifier exposed to API/UX |
| RuleCode / Version | Human-readable identity and immutable version |
| PersonaCodes | Intended persona audiences; authorization still resolved per user |
| SourceCaptureInstances | CDC capture instances and/or domain event types |
| SourceDependencies | Semantic datasets, source batches and freshness dependencies |
| Grain | Portfolio, region, property, unit, lease, account, vendor, project, partner, obligation |
| TriggerMode | Change-driven, micro-batch, scheduled, expected-event, trend, reconciliation |
| EvaluationWindow | Rolling or fixed time window |
| Schedule / TimeZonePolicy | Evaluation timing and business calendar |
| Predicate | Deterministic expression or registered evaluator |
| Materiality | Absolute, relative and population thresholds |
| Persistence | Required number/duration of breaches |
| Hysteresis | Separate breach and recovery thresholds |
| Cooldown / ReopenPolicy | Duplicate and recurrence behavior |
| SeverityPolicy | Governed severity mapping |
| DataTrustPolicy | Freshness, completeness and sample-size requirements |
| EvidenceDefinition | Required metrics, rows, source references and calculation |
| AudiencePolicy | Role/persona/scope routing constraints |
| SuggestedActionTemplates | Permitted action types and approval requirements |
| Owner | Business and technical rule owner |
| TestFixtures | Synthetic scenarios for breach, recovery, stale data and replay |

## 37. Additional acceptance requirements

| ID | Priority | Requirement |
|---|---|---|
| MONX-001 | Must | The system shall maintain a persona-specific catalogue of enabled, disabled, unsupported and planned monitors. |
| MONX-002 | Must | Each monitor shall declare its source dependencies and shall not execute as enabled when required source fields or semantic definitions are absent. |
| MONX-003 | Must | Each monitor shall distinguish change capture latency from evaluation latency and notification delivery latency. |
| MONX-004 | Must | The system shall retain the exact rule version and semantic metric version used to create or update a finding. |
| MONX-005 | Must | A monitor shall not treat missing rows, null values, stale snapshots or failed feeds as zero activity or a confirmed business breach. |
| MONX-006 | Must | The system shall support expected-event monitors that detect the absence of an expected transition by a configured deadline. |
| MONX-007 | Must | The system shall support parent findings with persona-specific authorized child views. |
| MONX-008 | Must | The system shall prevent duplicate severity/exposure counting when multiple monitors detect aspects of the same underlying condition. |
| MONX-009 | Must | Winston shall receive structured evidence, uncertainty, freshness and permitted-action metadata with every finding. |
| MONX-010 | Must | Winston shall not independently create, elevate, resolve or suppress an authoritative Mycroft finding. |
| MONX-011 | Must | The system shall support positive outcome findings and sustained recovery notifications, with lower-interruption defaults than critical alerts. |
| MONX-012 | Must | All thresholds, windows, routing rules and action templates shall be versioned and auditable. |
| MONX-013 | Must | All entity references exposed through APIs, event payloads, Winston context and notifications shall use GUID PublicIds; BIGINT keys remain server-side only. |
| MONX-014 | Must | A finding shall be visible only when the requesting user is authorized for its scope and supporting evidence. |
| MONX-015 | Must | Each rule shall have synthetic test cases for breach, non-breach, boundary, stale input, incomplete input, duplicate event, replay, recovery and recurrence. |
| MONX-016 | Should | The rule catalogue shall support shadow mode, where findings are calculated and measured without notifying users. |
| MONX-017 | Should | Rule owners shall be able to compare alert volume, precision feedback, acknowledgement, action and recovery outcomes by rule version. |
| MONX-018 | Should | Mycroft shall recommend candidate rule tuning based on observed false positives and user feedback, but shall not silently change production thresholds. |

## 38. Prioritization: what to implement from this extension

Do not enable all examples at once. Prioritize by data availability, actionability, business value, and confidence.

### First wave — reliable with current or near-current datasets

1. Application stage loops and stage aging.
2. Leasing funnel transition leakage and cohort maturity.
3. Renewal exposure where renewal dates/events are populated.
4. Leasing pace trajectory and term feasibility.
5. Finance expense run-rate and material budget variance, after semantic mapping validation.
6. Receivables aging and cash application backlog, after source completeness validation.
7. Work-order critical aging and recurrence, only for fields actually populated.
8. Capital forecast-at-completion movement, where project actual/forecast facts are present.
9. CDC capture lag, retention risk and event processing backlog.
10. Data freshness and source reconciliation failures.

### Second wave — requires richer lifecycle or governance data

1. Lead response SLAs and approval queue bottlenecks.
2. Unit-level move-in/turn readiness.
3. Lease execution and renewal offer timing.
4. Vendor SLAs, PO approval aging and invoice matching.
5. Partnership obligations and milestone evidence.
6. Formal close readiness and financial certification.
7. Contract expiry, notice windows and legal evidence controls.
8. Investor package restatement and distribution readiness.

### Third wave — advanced intelligence

1. Forecast bias and assumption invalidation.
2. Multi-domain risk concentration and scenario monitoring.
3. Vendor concentration and spend anomaly patterns.
4. Cohort-adjusted demand and promotion effectiveness.
5. Project schedule recovery credibility.
6. Cross-property operational capacity signals.
7. Outcome-based monitor calibration and recommended interventions.

## 39. Final design principle

Mycroft should not be judged by the number of alerts it creates. It should be judged by whether it reliably identifies a meaningful business condition early enough for the right person to do something useful about it.

A successful Mycroft finding has:
- A clearly stated condition.
- A trustworthy source and calculation.
- A relevant business entity and time window.
- A named accountable audience.
- A reason the user should care now.
- A useful next step or explicit statement that no action is currently required.
- A measurable recovery condition.

Winston then turns that finding into an intelligible, contextual conversation. The user can understand, decide, act and see whether the action worked. That complete loop—not raw CDC throughput—is the product.
