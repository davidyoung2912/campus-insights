# Campus One: Slack Communication Integration Strategy
## Enterprise Collaboration, Event-Driven Notifications and Contextual Workflow Integration

**Prepared for:** Campus Apartments  
**Product suite:** Campus One  
**Primary integration:** Slack  
**Related applications:** Campus Insights, Campus Living, Campus Leasing, Campus Family, Campus Crew and Campus Connect  
**Core intelligence components:** Mycroft, InsightCharts, Winston and Hudson  
**Planning basis:** December 15, 2026  
**Scope:** U.S. operations, users, integrations and deployment  
**Status:** Strategic architecture and product proposal; requires validation against Campus Apartments' Slack plan, workspace configuration, identity provider, security policies and integration agreements.

---

# 1. Executive Summary

## 1.1 The recommendation

Integrate Slack into Campus One as a **first-class internal collaboration and workflow communication channel**, connected to the Campus One backend through a dedicated Communication Integration capability.

Do not treat Slack as a replacement for Campus Insights, the property-management system, work-order systems, or the system of record for resident, vendor, financial or operational data. Slack should be the place where employees coordinate, discuss and act on important business events that originate in Campus One. Campus One remains authoritative for the underlying business objects, findings, service requests, assignments, approvals and audit history. Slack provides the fast-moving conversation and collaboration surface around those objects.

The strategic pattern is:

**Campus One detects and structures the work. Slack helps people coordinate around it. Campus One records the decision and outcome.**

This is especially relevant to Campus Insights:
- Mycroft detects a material exception, risk, opportunity or workflow condition.
- Campus Insights determines the affected business object, audience, urgency and evidence.
- The Communication Integration routes a concise, permission-aware message to the appropriate Slack channel or user.
- Employees discuss the issue in Slack using a thread.
- Interactive Slack actions can acknowledge, assign, open or update approved Campus One workflows.
- The authoritative finding, task, approval and outcome remain in Campus One.
- InsightCharts and Winston show the full business context and whether the action worked.

The same communication foundation can connect Campus Living, Campus Crew, Campus Connect and Campus Leasing to internal employee coordination. However, **external constituents should not all be expected to use Slack**. Parents, residents and prospects should continue using their Campus One experiences. Vendors and university partners can use Slack Connect selectively when there is a specific ongoing collaboration need and both organizations approve it. Their portal remains the normal operational interface.

## 1.2 The most important design decision: Slack is a collaboration surface, not a source of truth

A Slack message saying “Unit 412 is ready” is not proof that the unit readiness record has been changed. A Slack reaction is not a formal approval. A conversation about a vendor invoice does not mean the invoice has been approved. A message about a resident issue does not replace the work-order record or service-recovery case.

| Concern | Authoritative home | Slack's role |
|---|---|---|
| Mycroft finding and severity | Campus Insights | Notify, discuss, acknowledge via controlled action |
| Action assignment and status | Campus Insights workflow | Collaborate and link to the action |
| Work order | Entrata or approved work-order system | Coordinate internal response; link to record |
| Turn readiness | Campus Move / authorized source | Coordinate blockers and team execution |
| Resident feedback and service recovery | Campus Living + Campus Insights | Internal coordination with minimized resident data |
| Vendor dispatch and completion evidence | Campus Crew / work-order system | Notify internal teams; selective vendor collaboration |
| Lease, payment and guarantor record | Entrata / approved payment system | Notify authorized staff of a permitted exception; never store transaction details in Slack |
| University partnership obligation | Campus Connect / approved agreement record | Discuss and coordinate, possibly via approved Slack Connect |
| Financial approval or commitment | Authorized Campus One or finance workflow | Request review and link to approval; no implied approval from a message or emoji |
| Conversation | Slack | Native human-to-human collaboration |

## 1.3 Recommended initial scope

The first release should focus on **internal Campus Apartments communication** and begin with outbound notifications from Campus Insights to Slack.

Start with:
1. Mycroft findings routed to role- and property-specific channels.
2. Critical operational exceptions posted to a designated triage channel.
3. Contextual Slack messages with deep links back to Campus Insights.
4. Threaded updates that consolidate activity around one finding or operational issue.
5. A user-level Slack identity link so Slack interactions can be tied to a verified Campus One user.
6. A small set of safe, auditable actions such as Open, Acknowledge, Assign to Me and View Evidence.
7. Delivery preferences, severity rules, deduplication and notification controls.

Do not begin with full Slack history ingestion, a generic chat mirror, broad user-token access, external Slack Connect automation, or the publication of sensitive resident or financial data.

## 1.4 Why this should be built as shared Campus One infrastructure

Slack integration should not be coded separately into Campus Insights, Campus Crew and Campus Connect. Build one shared backend capability with product-specific event publishers and authorization policies.

That common capability should provide:
- Slack installation and workspace configuration;
- verified user identity mapping;
- channel bindings to Campus One teams, properties and workflows;
- notification routing and preferences;
- durable outbound message delivery;
- inbound events and interactive actions;
- Slack message/thread references linked to Campus One business objects;
- audit and delivery status;
- content templates and redaction policies; and
- an extension point for Slack Connect collaboration.

This gives Campus One a reusable communication layer rather than a series of app-specific Slack bots.

## 1.5 Strategic position on external constituents

| Audience | Recommended relationship with Slack | Primary Campus One interface |
|---|---|---|
| Corporate, regional and property employees | Core internal Slack integration | Campus Insights |
| Student residents | No direct Slack requirement | Campus Living |
| Parents and guarantors | No direct Slack requirement | Campus Family / Campus Living Family View |
| Prospects and touring families | No direct Slack requirement | Campus Leasing |
| Vendors and turn crews | Campus Crew is primary; Slack Connect only for selected vendors/projects | Campus Crew |
| University/P3 partners | Campus Connect is primary; Slack Connect only for selected relationships and shared work | Campus Connect |
| CAs, RAs and student ambassadors | Campus Living Staff Mode by default; restricted Slack access only if separately approved | Campus Living Staff Mode |

## 1.6 Benefits in one sentence

Slack can make Campus One more operationally immediate: **the platform identifies what matters, reaches the right people in the tools they already use, preserves the business context, and brings the resulting action back into a governed system.**

---

# 2. Why Slack Fits the Campus One Product Model

## 2.1 Campus One is a multi-audience operating ecosystem

Campus One brings several applications and audiences together:
- **Campus Insights:** employee and leadership analytics, intelligence and action coordination.
- **Campus Living:** daily resident experience, services and community.
- **Campus Leasing:** prospects, touring families and application handoff.
- **Campus Family:** parent and guarantor visibility and approved financial/logistics tasks.
- **Campus Crew:** vendor and turn-crew field execution.
- **Campus Connect:** university and P3 partner reporting and collaboration.

The apps have different interfaces and permissions, but many workflows eventually require Campus Apartments employees to coordinate across departments.

Examples:
- A resident reports a leaking pipe through Campus Living; maintenance, property management and regional operations coordinate the response.
- A move-in unit is not ready; facilities, housekeeping, vendors, leasing and property leadership need a shared, time-sensitive view.
- A vendor completes a task; a property employee reviews evidence and accounts payable handles the invoice.
- A university partner raises a P3 issue; partnership leadership, property operations and legal/compliance coordinate an authorized response.
- Mycroft detects an unusual leasing or expense variance; the appropriate managers investigate and agree on action.

Slack is useful in the human coordination portion of these workflows. Campus One should own the structured operational state and bring that context into Slack.

## 2.2 Slack is the communication layer around the work

```text
Campus One Applications
  ├── Campus Insights
  ├── Campus Living
  ├── Campus Leasing
  ├── Campus Family
  ├── Campus Crew
  └── Campus Connect
          |
          | structured business events
          v
Campus One Backend
  ├── Domain APIs and workflow services
  ├── Authorization and audience resolution
  ├── Mycroft findings and action lifecycle
  ├── Communication Hub
  |     ├── Routing policies
  |     ├── Notification preferences
  |     ├── Channel bindings
  |     ├── Message templates
  |     ├── Outbox / delivery worker
  |     ├── Slack Web API adapter
  |     └── Slack Events / interaction receiver
  └── Audit, telemetry and SQL Server
          |
          | authorized, contextual messages
          v
Slack Workspace
  ├── Team channels
  ├── Property/region channels
  ├── Mycroft alert channels
  ├── Threads and direct messages
  ├── Campus One bot / app
  └── Interactive message actions
```

Slack does not become the backend of Campus One. It becomes one of the collaboration surfaces connected to the backend.

## 2.3 Why not simply send email or push notifications?

Email is appropriate for formal, slower-moving communication and external notifications. Push notifications are useful for personal task updates. Neither is ideal for rapid multi-person coordination around a changing operational issue.

Slack provides persistent team channels, threaded conversation around an event, mentions and group coordination, structured interactive messages, shortcuts and modals, direct access to colleagues, and an environment many business and technology teams already use.

The integration should complement email, SMS, phone escalation and Campus One notifications—not attempt to replace them.

## 2.4 Why not put all communication inside Campus One?

A built-in chat platform would require Campus One to build and operate real-time messaging, conversation membership, presence, notifications, search and history, retention and legal discovery, moderation, file sharing, mobile push delivery and integrations with other work tools.

That is a large product in its own right. Slack already provides the general-purpose communication experience. Campus One should focus on domain-specific intelligence, operational context and action lifecycle. A later Campus One collaboration panel can surface links and discussion context without reimplementing Slack itself.

---

# 3. Recommended Slack Integration Model

## 3.1 One internal Campus One Slack application

Create a dedicated Slack application/bot, provisionally named **Campus One** or **Campus One Assistant**.

The app should have a single organizational identity and a clear purpose:
- deliver relevant Campus One notifications;
- publish Mycroft findings and workflow updates;
- link conversations to the correct Campus One records;
- receive supported interactions and shortcuts;
- help employees open the correct Campus One workspace; and
- maintain an App Home with a compact view of relevant Campus One items, if useful.

The bot should not impersonate employees. It should post as the Campus One app and attribute a human decision to the verified Campus One user who made it.

## 3.2 One app installation, many product event sources

Campus Insights, Campus Living, Campus Crew and Campus Connect should publish events to the shared Communication Hub. They should not each hold Slack tokens or call Slack APIs directly.

Examples:
- Campus Living publishes `ResidentServiceRecoveryRequired`.
- Campus Move publishes `UnitReadinessAtRisk`.
- Campus Crew publishes `VendorCompletionSubmitted`.
- Campus Connect publishes `PartnerMilestoneAtRisk`.
- Mycroft publishes `FindingCreated` or `FindingEscalated`.

The Communication Hub decides whether and where each event should appear in Slack. This allows routing, severity thresholds, templates and preferences to change without redeploying each product.

## 3.3 One internal Slack workspace initially

Unless Campus Apartments already operates multiple Slack workspaces for different business units or subsidiaries, begin with the approved internal workspace/Enterprise organization. Do not create separate workspaces for each Campus One application. Product boundaries belong in application UX, channel governance and server-side authorization—not necessarily in separate Slack tenants.

A future Enterprise Grid architecture may involve multiple workspaces; that should be discovered with IT and Slack administrators rather than assumed.

## 3.4 Recommended communication modes

| Mode | Best use | Campus One behavior |
|---|---|---|
| Channel message | Team or property-wide event requiring awareness | Post a concise card to a governed channel |
| Thread reply | Updates on an existing finding/task | Append to the original Slack thread |
| Direct message | Assigned user's personal task reminder or digest | Use selectively after verified identity linking |
| Slack App Home | Personal Campus One summary and shortcuts | Optional compact task view |
| Slash command / global shortcut | Employee asks Campus One to find or create something | Route to authenticated Campus One API |
| Modal | Collect a small amount of structured input | Submit to Campus One workflow after validation |
| Slack Connect channel | Selected joint work with an outside organization | Use only with explicit external access governance |

The default should be channel messages and threads for operational coordination. DMs are more intrusive and should be reserved for clear user-specific notifications.

## 3.5 No full Slack conversation mirroring

The integration should not copy all messages from Slack into Campus One or regularly poll every channel.

Reasons:
- Slack is already the conversation platform.
- Channel contents may include unrelated personal, confidential or privileged information.
- Message-history permissions are broad relative to the initial use case.
- Retention and deletion rules could become inconsistent between Slack and Campus One.
- History extraction adds API volume and creates a secondary message archive.
- The operational value can be achieved through message references, events and explicit workflow actions.

Store only the metadata needed to connect a Slack conversation to a Campus One object: workspace ID, channel ID, message timestamp, parent thread timestamp, Campus One entity type and public GUID, message purpose/template version, send and delivery status, and interaction receipts.

If a later use case genuinely requires message ingestion, scope it to a defined channel/event, obtain appropriate approval and define a retention purpose before building it.

---

# 4. Detailed Use Cases

## 4.1 Use Case A — Mycroft findings routed to the right Slack team

**Scenario:** Mycroft detects that leasing pace at a property is materially behind the approved forecast.

### Trigger
Mycroft creates a finding with property and region, finding category, period and comparison basis, measured result and threshold, source freshness, severity and confidence, recommended owning role, and Campus Insights public finding ID.

### Slack experience
Campus One posts a concise structured card in the configured regional leasing/operations channel.

```text
CAMPUS ONE  |  MYCROFT FINDING
Leasing pace below plan

Property: North Campus Commons
Period: Current leasing week
Observation: Signed leases are 8.4% below the approved pacing threshold.
Severity: High
Source freshness: Updated 18 minutes ago
Suggested owner: Regional Leasing

[Open Finding]  [Acknowledge]  [Assign to Me]
```

The values are illustrative; the live message uses certified metrics and approved wording.

### Employee flow
1. An authorized employee opens the Slack card.
2. The employee selects **Open Finding** to view the full Campus Insights detail, or selects **Acknowledge**.
3. Campus One receives the interaction and resolves the Slack user to a Campus One identity.
4. Server-side authorization confirms that the user can access this property and finding.
5. Campus Insights records acknowledgement with actor, timestamp and source `Slack`.
6. The Slack thread receives a short confirmation.
7. Investigation and action continue in Campus Insights/Winston.

### Benefits
Important findings reach the people who can act; employees do not need to keep Campus Insights open continuously; channel discussion remains connected to a structured finding; and Mycroft remains the owner of detection and severity.

## 4.2 Use Case B — Property maintenance service-recovery coordination

**Scenario:** A resident reports that a maintenance issue remains unresolved after a work order was closed.

Campus Living records resident feedback and opens a service-recovery case linked to the original work order. A minimized, access-controlled message is sent to the property's maintenance/service-recovery channel. The default message should not expose the resident's name, phone number, private comment or photos.

```text
CAMPUS ONE  |  SERVICE RECOVERY
Resident reports issue remains unresolved

Property: North Campus Commons
Service category: Plumbing
Reference: SR-10482
Priority: High
Response target: 2 hours
Owner queue: Property Maintenance

[Open Case]  [Acknowledge]  [Open Work Order]
```

The maintenance supervisor and property manager coordinate in the thread. The authorized employee opens the Campus Living/Campus Insights case to see full details. The team assigns a technician or vendor in the authoritative work-order process. Campus Living provides status updates to the resident. Campus Insights measures recovery time and resident-confirmed resolution.

Benefits: less handoff delay, a shared view of priority issues, less PII in broad channels, and service recovery becomes accountable work rather than informal chat.

## 4.3 Use Case C — August turn command center

**Scenario:** A property's move-in date is approaching and several units have unresolved readiness dependencies.

Campus Move or Campus Insights publishes readiness milestones and Mycroft identifies at-risk units. For the defined turn period, a temporary channel such as `#turn-north-campus-2027` is created for authorized internal employees. Vendor collaboration remains in Campus Crew or a separately approved Slack Connect channel.

```text
CAMPUS ONE  |  TURN READINESS
Daily readiness exception summary

Property: North Campus Commons
Move-in deadline: August 16
Units at risk: 7
Critical blockers: 3
Vendor tasks overdue: 4
Latest readiness refresh: 06:45

[Open Turn Board]  [View Critical Units]  [Create Shift Briefing]
```

The channel thread consolidates readiness milestone changes, vendor completion evidence submissions, inspection blockers, assigned recovery owners and final readiness confirmations.

Do not post access PINs, lock codes, resident information or photos containing private details in Slack.

Benefits: aligns teams during a high-pressure period, reduces status-chasing and duplicate meetings, gives regional leadership an exception-focused view, and keeps the full turn record in Campus Move/Campus Insights.

## 4.4 Use Case D — Vendor completion and invoice handoff

**Scenario:** A contracted HVAC vendor completes a work order and submits before/after photos in Campus Crew.

Campus Crew records completion submission and stores evidence. Campus One posts to the property's maintenance channel:

```text
CAMPUS ONE  |  VENDOR COMPLETION SUBMITTED
Work order: WO-58319
Vendor: Approved HVAC Partner
Property: North Campus Commons
Completion submitted: 14:32
Evidence: 3 photos uploaded
Review status: Awaiting property verification

[Review Completion]  [Open Work Order]
```

The property employee reviews evidence in Campus Crew, approves or rejects completion using the authorized workflow, and the approved PMS/accounting process handles invoice submission and approval. Slack receives a status update, not the invoice as an attachment.

Vendor communication defaults to Campus Crew, email or SMS. Selected vendor managers may join a controlled Slack Connect channel for an active project or high-volume turn program. There is no requirement for every contractor or technician to have Slack.

Benefits: employees review important vendor submissions promptly, while evidence and approval remain in the correct system.

## 4.5 Use Case E — University/P3 partner issue coordination

A university partner raises a building-service concern under an active P3 agreement. Campus Connect records the issue and links it to the applicable property and partnership obligation. Campus One posts a minimized notice to the internal university-partnership channel and relevant operations channel.

If the university uses Slack and both organizations approve, a dedicated Slack Connect channel may be considered for that specific partnership issue or program.

Boundaries:
- share only information permitted by the partnership agreement;
- do not share student-identifiable conduct, counseling, health or disciplinary information;
- keep official notices, contractual responses and evidence in Campus Connect or the approved document system;
- Slack is not the official record of a contractual commitment unless policy explicitly establishes it.

Benefits: more coordinated internal response and a controlled path for joint collaboration without exposing unrelated Campus Apartments channels.

## 4.6 Use Case F — Integration and data-quality incident response

**Scenario:** Entrata ingestion fails or a critical data feed becomes stale.

The integration monitoring service detects a missed refresh, authentication failure, rate-limit condition or data-quality breach. Campus One posts to `#integrations-alerts` with the source system, environment, affected data product, last successful refresh, failure category, downstream products affected and owner/incident reference.

Buttons: Open integration status, Acknowledge incident and View affected data products.

Benefits: data reliability problems become visible to IT and affected business teams; Mycroft can suppress or qualify downstream findings that rely on stale data; users see that metrics are stale instead of receiving false confidence.

## 4.7 Use Case G — Leasing and renewal operating coordination

Campus Insights detects renewal workflow milestones approaching or a decline in renewal intent capture. Post an aggregate summary to the leasing/region channel, not a list of resident-level balances or personal details. The card can show properties with pending milestones, aggregate units/beds awaiting intent, due dates, service-recovery themes requiring follow-up and links to authorized views.

Benefits: creates a shared operating rhythm, helps regional teams coordinate follow-up and keeps resident-level lease/payment information behind Campus Insights authorization.

## 4.8 Use Case H — Employee-initiated action from Slack

An employee uses a shortcut or slash command such as `/campus find property`, `/campus create follow-up`, `/campus open my findings` or `/campus help`. The command opens a modal for a small amount of structured input. Campus One validates identity and authority, creates the task/query through its API and responds with a link/reference.

Do not turn this into a general free-form SQL or administrative interface. It should invoke only narrowly defined operations.

---

# 5. Slack Front-End Experience

## 5.1 Campus Insights: Slack-aware decision workspace

Campus Insights should gain contextual communication affordances rather than a full embedded Slack client.

### A. Share to Slack action

On an authorized finding, action, property, turn or service-recovery detail, provide **Share to Slack**.

Flow:
1. User selects the relevant item.
2. UI resolves only destinations the user is allowed to use.
3. User chooses a channel or an existing linked conversation.
4. Campus One generates a preview with permitted fields.
5. User can add a short note.
6. User confirms sending.
7. Backend creates an outbox item and sends to Slack.
8. UI displays delivery status and a link to the Slack message/thread when available.

The user must not select arbitrary channels or share sensitive data that policy disallows.

### B. Conversation reference panel

On a finding or action page, show a compact panel:
- Slack discussion channel;
- started by and last activity time;
- conversation status (active/resolved/archived); and
- Open in Slack link.

Do not render the full Slack transcript in Campus Insights during the first release. A link and contextual metadata are sufficient.

### C. Communication activity timeline

Show Campus One workflow events such as finding created, notification sent, discussion linked, employee acknowledged, action assigned, status changed and finding resolved. This is an audit of Campus One events, not a copy of every chat message.

### D. Notification preferences

Allow users to configure Slack channel notifications for designated findings, personal DM alerts for assigned items, digest versus immediate notification, severity threshold, quiet hours for noncritical messages, email/PWA fallback where supported, and opt-out for low-priority categories.

Critical operational notifications follow a separate on-call policy and cannot rely solely on a user's Slack preference.

## 5.2 Slack itself: structured, actionable messages

Use Slack Block Kit messages for a heading and event type, property/region context, concise summary, priority/severity, source freshness, owner or queue, one or more permitted actions and a deep link to Campus One.

Keep messages compact. Do not post a full dashboard into Slack. The purpose is to help employees decide whether to open Campus One and act.

Suggested buttons: Open in Campus Insights, Acknowledge, Assign to Me, Open Work Item, View Evidence, Snooze (where policy allows), Resolve (only for eligible low-risk workflow states and with explicit confirmation).

Every button must be backed by a server-side authorization check. The Slack payload's user ID is an identity hint, not proof of permission.

## 5.3 Slack App Home

An optional Campus One App Home can show My open Campus One findings, tasks assigned to me, recent high-priority items, quick links to Campus Insights, a preferences/settings link and integration connection status.

Do not reproduce entire persona dashboards in Slack. App Home should be a launchpad and compact personal queue, not another full product.

## 5.4 Threads as operational context

For recurring updates, use one thread per Campus One finding or operational incident. The root message contains the finding summary; replies contain state changes and follow-up milestones; actions remain in Campus One; message references are stored in the Communication Hub.

Use a stable mapping between the Campus One entity and the Slack channel/thread. If a finding reopens, follow an explicit policy: append to the original thread if active, or start a new thread and link the prior cycle.

## 5.5 Link unfurling as a later enhancement

When an employee pastes a Campus Insights or Campus Crew URL into Slack, Campus One could provide a rich preview showing safe metadata such as object type, property, status, priority, assigned team and last-updated time.

This is optional and requires relevant Slack link scopes and registered domains. It must not expose data the Slack user is not authorized to see. A preview should be generic until the app verifies permission to view the object.

## 5.6 Campus Living, Campus Family and Campus Leasing UX

Do not embed Slack inside the resident, parent or prospect applications.

Instead, resident submissions generate internal Campus One events; parents receive approved Campus Family status/communications; prospects receive Campus Leasing follow-up; Campus One routes internal operational work to Slack; and the external user sees updates through their own Campus One experience.

The resident should not need a Slack account to have a maintenance issue resolved. A parent should not need Slack to understand an approved move-in or financial task. A prospect should not be invited into an internal leasing Slack channel.

## 5.7 Campus Crew and Campus Connect UX

Campus Crew and Campus Connect remain the official external workspaces. They can expose a linked Slack discussion where the user is a verified participant, an Open in Slack action for approved Slack Connect relationships, an internal discussion indicator without exposing private channel names or message content, and a “contact Campus Apartments” workflow when no Slack collaboration exists.

The portal must remain fully functional without Slack.

---

# 6. Backend Architecture

## 6.1 Recommended implementation shape

Given the established Campus One technical direction, start with a **Communication Hub module inside the existing ASP.NET Core modular monolith**, plus one or more .NET background workers.

Technology alignment:
- C# / ASP.NET Core REST API;
- SQL Server for durable integration state and audit;
- React + TypeScript for Campus One UX;
- OIDC/OAuth 2.0 and JWT for Campus One authentication;
- Slack OAuth v2 for Slack app installation;
- Slack Web API for outbound messages;
- Slack Events API and interactivity endpoints for inbound events/actions;
- durable SQL outbox/inbox and background workers; and
- optional SignalR for in-app delivery status if justified.

Do not create a separate microservice or introduce another runtime solely to call Slack. Use typed `HttpClient` clients and a clearly bounded adapter module. If future complexity justifies a separate service, the module boundary makes that possible.

## 6.2 Logical components

### A. Slack Installation Manager
- OAuth installation and callback.
- Workspace and Enterprise organization registration.
- Encrypted bot token storage.
- Token refresh/rotation.
- App reinstall and uninstall lifecycle.
- Scope inventory and consent record.

### B. Slack Identity Link Service
- Link Slack user IDs to Campus One user IDs.
- Validate the Slack workspace and app installation.
- Require a verified account-linking flow.
- Handle changed email, user deactivation and unlinking.
- Support multiple roles for one person without merging their permissions.

### C. Channel Binding Registry
- Map Slack channels to Campus One scopes: portfolio, region, property, department/team, workflow, project/turn and university partnership.
- Record allowed event categories and severity levels.
- Control membership governance outside the application.
- Support temporary channels with expiry dates.

### D. Notification Policy Engine
- Determine whether an event is Slack-worthy.
- Resolve audience and destination.
- Apply severity, quiet hours, digest and dedup rules.
- Minimize/redact content.
- Choose channel, thread or DM.
- Select template and deep link.

### E. Slack Message Composer
- Generate Block Kit payloads.
- Build accessible, compact text fallbacks.
- Generate safe links and message metadata.
- Include Campus One public GUID references, never database keys.
- Add correlation and template version metadata.

### F. Outbound Delivery Worker
- Read pending outbox records.
- Apply per-channel rate control.
- Call Slack Web API.
- Handle `429` and `Retry-After` behavior.
- Store Slack channel/message/thread identifiers.
- Record errors and dead-letter unrecoverable items.

### G. Slack Event Receiver
- Receive Events API callbacks.
- Verify signing secret HMAC signature and timestamp.
- Validate workspace/app installation.
- Persist event to inbox and acknowledge quickly.
- Deduplicate by Slack event ID.
- Queue processing outside the HTTP request.

### H. Interaction Handler
- Receive button, modal, shortcut and slash-command payloads.
- Validate signature and payload.
- Resolve identity link and authorization.
- Validate that the underlying entity is still in a state that permits the action.
- Execute the Campus One command.
- Return an interaction response and update the Slack message/thread.

### I. Audit and Telemetry Service
- Record installation, scope and token events.
- Record notification creation, delivery and failure.
- Record who invoked a Slack action and the resulting Campus One state change.
- Track latency, rate limits, retries and duplicate events.
- Avoid storing complete message text unless there is an approved business reason.

## 6.3 Outbound event flow

```text
Campus One domain transaction
      |
      v
Business event / Mycroft finding
      |
      v
Communication policy evaluation
      |
      +--> Suppressed (not material / preference / no destination)
      |
      v
Audience + channel resolution
      |
      v
Content minimization / redaction
      |
      v
SQL transactional outbox
      |
      v
.NET delivery worker
      |
      v
Slack Web API (chat.postMessage / chat.update)
      |
      v
Delivery receipt + Slack message reference
      |
      v
Campus One activity timeline + UX link
```

Use a transactional outbox so a business event and the decision to notify are committed consistently. The Slack API call happens asynchronously after the transaction.

## 6.4 Inbound interaction flow

```text
Slack user clicks action / invokes shortcut / slash command
      |
      v
Slack sends signed HTTP request
      |
      v
ASP.NET Core endpoint
  - validate signature
  - validate timestamp/replay window
  - validate payload size/type
      |
      v
Persist interaction receipt / inbox
      |
      v
Respond within Slack acknowledgement window
      |
      v
Background handler
  - validate workspace installation
  - map Slack user to Campus One identity
  - resolve current authorization/scope
  - re-read underlying object state
  - execute allowed command
      |
      v
Campus One database transaction + audit
      |
      v
Update Slack message/thread
      |
      v
Return status / deep link
```

Slack expects prompt acknowledgements for events and interactive requests. Do not perform a lengthy database workflow, AI call or external integration inline before acknowledging the request.

## 6.5 Recommended choice: Events API over HTTPS for production

Use Slack's HTTP Events API and interactivity request URLs for production if Campus One can expose a secure HTTPS endpoint.

Benefits include a straightforward ASP.NET Core fit, easier load balancing and observability, a clean inbound webhook pattern, no continuously maintained WebSocket connection, and suitability for cloud-hosted deployment.

Use Socket Mode for local development, proof-of-concept or environments where inbound public endpoints are not permitted. Slack documents Socket Mode as a WebSocket alternative to a public request URL; it requires an app-level token and granular permissions. Slack also notes that Socket Mode apps cannot be listed in the public Slack Marketplace. For a private, single-customer app that may not matter, but HTTP is the cleaner production default for an integration that may later expand.

## 6.6 Event reliability requirements

The receiver should verify the request signature against the raw body; validate timestamp freshness to reduce replay risk; use constant-time signature comparison; return a success acknowledgement promptly; persist the event before acknowledging when possible; deduplicate by `event_id` or interaction identifier; process asynchronously; detect Slack retry headers; support poison-message/dead-letter handling; and monitor delivery success/failure.

Slack's Events API documentation describes retries after failed deliveries and recommends acknowledging quickly and processing asynchronously. Assume at-least-once delivery, not exactly-once delivery.

For outbound calls, network timeouts can create an ambiguous state: Slack may have accepted a message even if Campus One did not receive the response. Track attempts and returned Slack timestamps, use safe retry/backoff, and apply reconciliation/duplicate-suppression logic. Do not claim exactly-once delivery unless a method and contract actually guarantee it.

---

# 7. Proposed Data Model

## 7.1 Design conventions

Continue the existing Campus One database conventions:
- BIGINT primary and foreign keys internally;
- separate GUID `PublicId` for API-addressable records;
- no BIGINT/INT database identifier exposed in APIs, URLs, Slack messages or browser state;
- Slack identifiers stored as opaque strings;
- all timestamps UTC;
- explicit source/workspace and data-retention metadata.

Slack's `team_id`, `enterprise_id`, `channel_id`, `user_id` and message `ts` are integration identifiers, not Campus One authorization keys.

## 7.2 Core tables

### `comm.SlackInstallation`
One record per approved workspace installation.

Fields: `SlackInstallationId` BIGINT PK; `PublicId` UNIQUEIDENTIFIER; `EnterpriseId` NVARCHAR(64) nullable; `WorkspaceId` NVARCHAR(64); `WorkspaceName` NVARCHAR(256); `AppId` NVARCHAR(64); `BotUserId` NVARCHAR(64) nullable; `BotTokenSecretReference` NVARCHAR(512); `RefreshTokenSecretReference` NVARCHAR(512) nullable; `TokenExpiresAtUtc` DATETIME2 nullable; `GrantedScopesJson` NVARCHAR(MAX); `InstallationStatus` NVARCHAR(32); `InstalledAtUtc`, `LastValidatedAtUtc`, `RevokedAtUtc`; internal audit fields.

Do not store plaintext access/refresh tokens in ordinary SQL columns. Store secret references and use a managed secret vault.

### `comm.SlackUserLink`
Maps a verified Slack identity to a Campus One identity.

Fields: `SlackUserLinkId` BIGINT PK; `PublicId` UNIQUEIDENTIFIER; `SlackInstallationId` BIGINT FK; `WorkspaceId` NVARCHAR(64); `SlackUserId` NVARCHAR(64); `CampusUserId` BIGINT FK; `LinkMethod` NVARCHAR(32); `LinkedAtUtc`; `LastValidatedAtUtc`; `Status`; `UnlinkedAtUtc`; audit fields.

Unique constraints should prevent multiple active links for the same workspace/user combination unless a multi-account design is explicitly supported.

### `comm.SlackChannelBinding`
Maps channels to a Campus One collaboration scope.

Fields: `SlackChannelBindingId` BIGINT PK; `PublicId` UNIQUEIDENTIFIER; `SlackInstallationId` BIGINT FK; `WorkspaceId` NVARCHAR(64); `ChannelId` NVARCHAR(64); `ChannelNameSnapshot` NVARCHAR(128); `ScopeType` NVARCHAR(32); `ScopePublicId` UNIQUEIDENTIFIER nullable; `AllowedEventCategoriesJson`; `MinimumSeverity`; `AllowInteractiveActions`; `AllowExternalParticipants`; `LifecycleStatus`; `ExpiresAtUtc` nullable; created/updated audit fields.

### `comm.NotificationPolicy`
Configures event-to-channel behavior.

Fields: `NotificationPolicyId` BIGINT PK; `PublicId` UNIQUEIDENTIFIER; `ProductArea`; `EventType`; `AudienceRole`; `ScopeType`; `SeverityMinimum`; `DeliveryMode` (Channel, Thread, DM, Digest); `TemplateKey`; `RedactionProfile`; `DeduplicationWindowSeconds`; `QuietHoursPolicy`; `IsEnabled`; effective dates and version.

### `comm.SlackOutbox`
Durable outbound notifications.

Fields: `SlackOutboxId` BIGINT PK; `PublicId` UNIQUEIDENTIFIER; `EventId` UNIQUEIDENTIFIER; `SlackInstallationId` BIGINT FK; `SlackChannelBindingId` BIGINT FK nullable; `TargetChannelId` NVARCHAR(64); `ThreadTs` NVARCHAR(32) nullable; `PayloadJson` NVARCHAR(MAX); `TemplateVersion`; `RedactionProfile`; `DeliveryStatus`; `AttemptCount`; `NextAttemptAtUtc`; `LastErrorCode`; `LastErrorSummary`; `SlackMessageTs` NVARCHAR(32) nullable; created/sent timestamps.

Payload should contain only the minimum data needed to render the message. Sensitive source content should be fetched after user authentication in the Campus One app.

### `comm.SlackMessageReference`
Connects Slack messages and threads to Campus One objects.

Fields: `SlackMessageReferenceId` BIGINT PK; `PublicId` UNIQUEIDENTIFIER; `SlackInstallationId` BIGINT FK; `WorkspaceId`; `ChannelId`; `MessageTs`; `ThreadTs` nullable; `EntityType`; `EntityPublicId` UNIQUEIDENTIFIER; `MessagePurpose`; `CreatedBySystem`; `CreatedAtUtc`; `LastUpdatedAtUtc`; `Status`.

### `comm.SlackEventInbox`
Durable inbound event processing.

Fields: `SlackEventInboxId` BIGINT PK; `PublicId` UNIQUEIDENTIFIER; `WorkspaceId`; `EventId`; `EventType`; `ReceivedAtUtc`; `PayloadHash`; `PayloadJson` (minimized or encrypted; retention-limited); `ProcessingStatus`; `AttemptCount`; `LastError`; `ProcessedAtUtc`.

### `comm.SlackInteractionReceipt`
Audits button/shortcut/modal actions.

Fields: `SlackInteractionReceiptId` BIGINT PK; `PublicId` UNIQUEIDENTIFIER; `WorkspaceId`; `SlackUserId`; `ChannelId`; `MessageTs`; `ActionId`; `CampusUserId` BIGINT nullable; `EntityType`; `EntityPublicId`; `AuthorizationResult`; `ActionResult`; `ReceivedAtUtc`; `CompletedAtUtc`; `CorrelationId`.

### `comm.NotificationPreference`
User-level notification preferences.

Fields: `NotificationPreferenceId` BIGINT PK; `CampusUserId` BIGINT FK; `ProductArea`; `EventCategory`; `SeverityMinimum`; `DeliveryMode`; `QuietHours`; `DigestSchedule`; `IsEnabled`; effective dates.

## 7.3 Relationship and indexing guidance

- Index active installation by `WorkspaceId`.
- Index user links by `WorkspaceId + SlackUserId`.
- Index channel binding by `WorkspaceId + ChannelId`.
- Index outbox by `DeliveryStatus + NextAttemptAtUtc`.
- Enforce uniqueness for event IDs within workspace/app installation.
- Index message references by `EntityType + EntityPublicId`.
- Index interaction receipts by correlation ID and completion state.
- Partition/retention-manage inbox/outbox records if volumes warrant it.
- Never expose internal row IDs in external API responses.

---

# 8. API and Integration Contracts

## 8.1 Slack inbound endpoints

| Route | Purpose |
|---|---|
| `POST /integrations/slack/events` | Slack Events API callback |
| `POST /integrations/slack/interactions` | Buttons, modals and interactive payloads |
| `POST /integrations/slack/commands` | Slash commands |
| `GET /integrations/slack/oauth/callback` | OAuth installation callback |
| `POST /integrations/slack/oauth/uninstall` | Optional app uninstall/revocation lifecycle if supported/configured |

These endpoints are integration endpoints, not public user APIs. Apply request-size limits, signature validation, rate controls and telemetry.

## 8.2 Campus One communication APIs

| Route | Purpose |
|---|---|
| `POST /api/v1/communications/slack/share` | Share a permitted Campus One entity to Slack |
| `GET /api/v1/communications/slack/targets` | Return destinations the current user may use |
| `GET /api/v1/communications/slack/references` | Get Slack thread/message references for an entity |
| `POST /api/v1/communications/preferences` | Update notification preferences |
| `GET /api/v1/communications/preferences` | Read current user's preferences |
| `GET /api/v1/communications/activity/{entityType}/{publicId}` | Read Campus One communication activity |
| `POST /api/v1/admin/communications/slack/channel-bindings` | Admin channel configuration |
| `GET /api/v1/admin/communications/slack/health` | Integration health and delivery summary |

All user-facing APIs use Campus One GUID public identifiers and server-side authorization.

## 8.3 Example share request

```json
{
  "entityType": "MycroftFinding",
  "entityPublicId": "8f86d456-b17e-4a3f-9a0b-4e36d7839701",
  "targetBindingPublicId": "b236b1ac-a086-4e38-897b-5c702f6f7a31",
  "messagePurpose": "OperationalEscalation",
  "userNote": "Please review before the regional check-in."
}
```

The backend must resolve the Campus One user from their JWT, load the finding by public GUID, verify view/share permission, resolve the configured Slack installation/channel, re-check content-redaction policy, create a durable outbox record, send asynchronously, and return a correlation ID and delivery state.

## 8.4 Example Slack interaction payload handling

A Slack button can carry a compact action descriptor, not sensitive data:

```json
{
  "action": "finding.acknowledge",
  "entityType": "MycroftFinding",
  "entityPublicId": "8f86d456-b17e-4a3f-9a0b-4e36d7839701",
  "expectedVersion": 7
}
```

The server re-reads the finding and validates workspace installation, Slack user link, active Campus One account, current role/property scope, action permission, entity state, expected version/concurrency and idempotency. A Slack button must not be treated as a bearer authorization token.

---

# 9. Slack App Design and Permission Strategy

## 9.1 OAuth installation

Slack apps are installed using Slack's OAuth v2 authorization-code flow. Installation should be owned by a Slack/IT administrator or authorized platform administrator.

Recommended controls: explicit allow-list of the Campus Apartments workspace/Enterprise org; OAuth state validation; redirect URI allow-list; least-privilege scopes; installation and scope audit; encrypted token storage; secure refresh-token rotation; uninstall/revocation handling; and controlled reinstallation after scope changes.

Slack documents token rotation for granular permission apps; with rotation enabled, access tokens expire every 12 hours and must be refreshed using the refresh token. Design the token manager and alerting before production deployment.

## 9.2 Minimum scopes for the first release

Start with the smallest bot-scope set that supports the approved use cases.

| Scope | Need | Initial decision |
|---|---|---|
| `chat:write` | Post messages as the Campus One bot | Required |
| `app_mentions:read` | Receive `@Campus One` mentions if the app will respond to them | Optional Phase 2 |
| `channels:read` | Read public channel metadata for admin configuration | Avoid initially; use configured channel IDs where possible |
| `users:read` | Read user profile basics if a specific feature requires it | Avoid initially; use verified account linking |
| `users:read.email` | Read email addresses | Do not request initially |
| `im:write` | Open or manage direct messages where needed | Defer until user-specific DM requirements exist |
| `channels:history` / `groups:history` / `im:history` | Read conversation history | Do not request for initial design |
| `files:read` / `files:write` | Access or upload files | Do not request initially |
| `links:read` / `links:write` | Custom link unfurling | Optional later phase |
| `admin` / `auditlogs:read` | Administrative user provisioning or audit log access | Separate IT/security project, not part of the core bot |

The exact scopes must be confirmed in the Slack app configuration at implementation time. Avoid broad user tokens when bot identity and server-side actions are sufficient.

## 9.3 Slack channel permissions

A new Slack app does not automatically have permission to post in every public channel. The simplest and safest design is to have an administrator invite the Campus One app into each configured channel. Avoid requesting `chat:write.public` unless there is a clear and approved need to post to public channels without joining them.

Only the platform administrator should configure channel bindings. Employees should select from approved targets, not arbitrary Slack channel IDs.

## 9.4 Slack API rate limits

Design for Slack's published rate limits:
- `chat.postMessage` generally allows around one message per second per channel, with additional workspace-wide limits.
- API methods can return rate-limit responses; respect `Retry-After`.
- Avoid creating one Slack message per raw database change.
- Group repeated events and update or reply in a thread where appropriate.
- Use digests for routine activity.
- Use channel-keyed delivery queues to avoid bursts.

Slack's `conversations.history` and `conversations.replies` limits vary by app distribution and installation type. Internal customer-built apps are treated differently from commercial third-party apps, but the proposed design should avoid depending on bulk history retrieval regardless.

## 9.5 Request verification and interaction security

For inbound HTTP callbacks:
- use Slack's signing secret;
- validate `X-Slack-Signature`;
- validate `X-Slack-Request-Timestamp`;
- compute HMAC SHA-256 over the exact raw request body;
- compare signatures in constant time;
- reject stale requests;
- impose strict body size and parsing limits;
- deduplicate event and interaction identifiers; and
- log request metadata without logging secret tokens or unnecessary message text.

Never trust a channel ID, Slack user ID, message block value or modal field merely because it came from Slack. Each is untrusted input after signature verification and must be validated against server-side state.

---

# 10. Slack Channel Architecture and Governance

## 10.1 Suggested channel taxonomy

Do not create a channel for every property, every resident case or every finding. That creates channel sprawl and notification fatigue.

| Pattern | Intended use |
|---|---|
| `#campusone-announcements` | Product/platform announcements and operating notices |
| `#campusone-help` | Internal support for the Campus One suite |
| `#mycroft-critical` | Critical, cross-property findings requiring immediate attention |
| `#ops-triage` | Cross-functional operational exceptions |
| `#ops-region-<region>` | Regional operational coordination |
| `#property-<property>-ops` | Persistent local property coordination where justified |
| `#turn-<property>-<season>` | Temporary, time-bound turn coordination |
| `#leasing-ops` | Internal leasing coordination |
| `#maintenance-ops` | Cross-property maintenance themes |
| `#integrations-alerts` | IT/data/integration reliability |
| `#university-<partner>-internal` | Internal discussion for one university relationship |
| `#campuscrew-vendor-<project>` | Optional Slack Connect, only after approval |

Channel names are illustrative; the actual naming convention should follow Campus Apartments' existing Slack standards.

## 10.2 Channel lifecycle

For each channel binding, define a business owner, technical administrator, purpose and allowed event categories, allowed membership, whether external participants are permitted, whether bot posting is enabled, retention classification, creation and expiry dates, review frequency, and archival/closure criteria.

Temporary turn channels should expire and be archived after the event window and any required record-retention period. A permanent channel should exist only when there is recurring collaboration demand.

## 10.3 Message routing matrix

| Event | Typical audience | Suggested Slack destination | Delivery style |
|---|---|---|---|
| Critical Mycroft finding | Regional/functional owners | `#mycroft-critical` plus owning team | Immediate, concise |
| Property-level exception | Property manager/maintenance/leasing | Property or regional channel | Channel card + thread |
| Unit readiness risk | Turn and property team | Temporary turn channel | Batched summary + blocker threads |
| Resident service recovery | Property/service owner | Property operations channel | Minimized case summary |
| Vendor completion awaits review | Maintenance supervisor | Property maintenance channel | Action card |
| University milestone at risk | Partnership team | Internal partner channel | Event summary |
| Entrata/API data stale | IT/data/security | `#integrations-alerts` | Immediate technical alert |
| Routine KPI digest | Relevant leadership/team | Designated team channel | Scheduled digest |
| User-specific assigned action | Assigned employee | DM or PWA notification | Targeted reminder |

## 10.4 Avoid channel spam

Use materiality thresholds, deduplication windows, one root message per finding, threaded updates, digest delivery for low-severity events, notification caps, ownership resolution before posting, quiet hours for noncritical messages, and explicit suppression when source data is stale or incomplete.

Mycroft should decide whether a condition merits a finding. Communication policy should decide whether that finding merits Slack delivery. These are separate decisions.

---

# 11. External Constituents: Where Slack Should and Should Not Extend

## 11.1 Parents and guarantors

**Recommendation: no direct Slack integration.** Parents and guarantors should use Campus Family or the Family View inside Campus Living. They need role-authorized financial, lease/insurance, move-in and approved safety information—not access to internal team channels.

Campus One can notify internal employees through Slack when an authorized parent/guarantor request requires action. The parent receives status through Campus Family, email or another approved direct channel. Do not post a student's balance, insurance record, lease status or emergency details in a Slack channel simply because a parent contacted the office.

## 11.2 Student residents

**Recommendation: no direct Slack integration.** Residents use Campus Living. Maintenance, service recovery, package or building events can trigger internal Slack messages, but the resident's primary communication remains inside Campus Living and approved notification channels.

Do not ask students to join a corporate Slack workspace for basic housing services. That adds friction, creates unclear expectations and exposes internal communication practices.

## 11.3 Prospects and touring families

**Recommendation: no direct Slack integration.** Prospects use Campus Leasing. A lead inquiry, tour request or application handoff may trigger internal Slack notifications to a leasing team, but the prospect interacts through Campus Leasing, phone, email or approved CRM channels. Slack should not become the prospect CRM or store unstructured lead conversations that are not tracked in the authoritative leasing workflow.

## 11.4 Vendors and turn crews

**Recommendation: Campus Crew first; Slack Connect selectively.** Campus Crew is the operational interface for dispatched work orders, scope and location, approved access instructions, time-bound access credentials, before/after evidence, work completion and invoice submission.

Slack Connect may be useful for a major turn program, long-term strategic vendor relationship, construction/renovation project, vendor escalation room or planned joint operational improvement. It should not be used for routine dispatch to every contractor. Many field technicians will not have Slack, may work for multiple clients and may not be permitted to join another organization's workspace.

Never send door PINs, smart-lock codes, resident details, payment instructions or sensitive work-order evidence into Slack Connect channels. Use Campus Crew with time-bound access controls.

## 11.5 University and P3 partners

**Recommendation: Campus Connect first; Slack Connect as an optional collaboration path.** A university partner may already use Slack, and a specific P3 relationship may benefit from a shared channel. However, each partnership has its own agreement and governance; partner access must be property/partnership scoped; student-identifiable information must remain protected; external organizations must be individually approved; channel ownership, invitation and removal rights must be understood; and official records/reports remain in Campus Connect or the designated document repository.

Slack Connect supports collaboration with external organizations in shared channels and DMs, but access and workflow behavior is governed by the organizations' settings. Slack documents restrictions on certain workflows and actions in Slack Connect. Do not assume a Campus One workflow that works internally will work identically with an external participant.

## 11.6 CAs, RAs and student ambassadors

**Recommendation: Campus Living Staff Mode by default; restricted Slack membership only when justified.** Student staff occupy a hybrid position: they are residents but also perform work for the property. That dual relationship must be explicit.

Campus Living Staff Mode should provide shift checklists, event check-in, approved notices, issue/incident reporting, masked resident messaging, escalation to on-duty staff and work-related task history.

A student worker should not gain broad employee Slack access merely because they have a Staff Mode role. If Slack access is needed, provision a restricted account or user group with limited channels and expiry tied to employment/assignment. Keep resident information unavailable in general Slack channels.

## 11.7 External Slack Connect operating model

If Campus Apartments adopts Slack Connect:
- use dedicated channels, not existing internal channels;
- identify the business owner and partner sponsor;
- confirm both organizations' Slack plans and policies;
- define permitted content and participant roles;
- restrict bot actions to the approved workspace and channel;
- ensure Campus One messages do not disclose information beyond the agreed scope;
- review external membership periodically;
- remove access when the contract/project ends;
- archive the channel according to policy; and
- retain official work records in Campus One or designated systems.

Slack documentation notes that channel-owning organizations control invitations, removal of external organizations and posting permissions. Messages from apps in shared channels are visible to channel participants, so bot content must be designed with the same disclosure discipline as human messages.

---

# 12. Security, Compliance and Information Governance

## 12.1 Identity linking

A Slack identity is not automatically a Campus One identity.

Recommended link flow:
1. Employee signs in to Campus One using enterprise SSO.
2. Employee chooses **Connect Slack** in communication settings.
3. Campus One initiates a verified OAuth/account-link process.
4. Employee confirms the intended Slack workspace/user.
5. Backend records the Slack workspace ID and user ID linked to the Campus One user.
6. On each Slack action, backend checks the link is active and re-evaluates Campus One permissions.

Do not rely only on matching email addresses. Email can change, aliases can differ and a shared identity provider may not prove that the Slack user is entitled to a particular property or business action.

## 12.2 Authorization model

Slack is an interaction channel, not an authorization authority.

For every Slack button/action:
- verify the app installation and workspace;
- identify the Slack user;
- resolve the linked Campus One user;
- validate current employee status;
- resolve role and property/region scope;
- verify the action permission;
- reload the business object;
- verify object state and version; and
- record the action and audit result.

A user with permission to see a Slack channel might not have permission to open every linked Campus One object. The deep link must enforce authorization again when opened.

## 12.3 Token and secret management

- Store signing secrets and tokens in an approved managed secret store.
- Encrypt tokens at rest and restrict runtime access.
- Use OAuth token rotation where supported.
- Implement refresh with concurrency protection and alerting.
- Revoke tokens on uninstall or administrative disablement.
- Never expose bot tokens or signing secrets to the browser.
- Redact secrets from logs and exception traces.
- Separate development, staging and production Slack apps/workspaces.

## 12.4 Data classification and Slack message design

| Classification | Slack treatment |
|---|---|
| Public/internal general | May be posted to approved channels |
| Internal operational | Allowed only in approved internal channels |
| Confidential business | Minimized summary; linked record requires Campus One authentication |
| Resident personal information | Do not post by default; use opaque reference and secure link |
| Financial account/payment details | Never post |
| Lease/guarantor documents | Never attach; link to authorized system |
| Student wellness/academic/conduct data | Do not post; special legal and university governance required |
| Safety/security credentials | Never post codes, PINs or access tokens |
| Legal/privileged/investigation material | Restricted; generally keep in designated systems |

The safest pattern is a reference plus a contextual summary, not a full data dump.

## 12.5 Retention and legal hold

Slack retention is governed by the organization's Slack plan and administrative policy. Campus One must not assume that a message remains available indefinitely or that deleting a message deletes a linked file in another system.

Decide which discussions are informal coordination; which actions/decisions must be recorded in Campus One; which records belong in the formal document management system; whether legal holds or e-discovery apply; how long message references are retained; how temporary channels are archived; and what happens when Slack messages are deleted or retention expires.

Campus One should retain the authoritative action, approval and outcome—not rely on Slack history to prove that a business decision occurred.

## 12.6 Enterprise administration

Depending on the Slack plan and organization configuration, additional governance APIs may be available: SCIM for user/group provisioning and deprovisioning on supported plans; Audit Logs API for Enterprise Grid organizational audit events; SSO and domain management; retention controls and legal hold/e-discovery features; DLP and Enterprise Key Management options.

These are optional administrative integrations, not prerequisites for the first Campus One bot. Confirm availability, cost and plan entitlements with Slack administrators.

---

# 13. Benefits and Expected Business Value

## 13.1 Faster operational response

**Mechanism:** Mycroft findings and key workflow events reach the right employee channels without requiring users to monitor multiple dashboards.

**Potential measures:** time from finding creation to first human acknowledgement; time from service-recovery creation to owner assignment; time from turn blocker detection to action; number of missed/overdue escalations.

## 13.2 Better cross-office coordination

**Mechanism:** Slack threads create a shared place for leasing, operations, facilities, finance, IT and regional staff to discuss one issue while staying linked to the authoritative Campus One record.

**Potential measures:** number of handoffs per issue; time waiting for interdepartmental response; duplicate status requests; percentage of cross-functional actions with named owner.

## 13.3 Reduced status-chasing and meeting overhead

**Mechanism:** Event-driven notifications and digest summaries communicate changes as they happen; users open Campus Insights only when deeper analysis or action is required.

**Potential measures:** manual status emails/messages per workflow; time spent preparing operating briefings; recurring meeting time spent gathering facts; duplicate data entry.

## 13.4 Better use of Mycroft

**Mechanism:** Findings become actionable communication objects with a known audience, channel, thread and action owner.

**Potential measures:** finding acknowledgement rate; percentage of findings with owner; time to investigation; action completion; false-positive feedback and alert suppression.

## 13.5 Faster resident service recovery

**Mechanism:** Resident feedback and service exceptions are routed to property teams in a shared coordination channel, while Campus Living continues resident-facing status updates.

**Potential measures:** time to acknowledge resident issue; time to successful recovery; repeat issue rate; resident-confirmed resolution.

## 13.6 More reliable turns

**Mechanism:** Campus Move readiness events and vendor completion submissions surface blockers to turn teams and leadership.

**Potential measures:** units at risk identified before deadline; blocker resolution time; units ready by move-in; vendor evidence review time; turn-related communication volume.

## 13.7 Stronger vendor accountability

**Mechanism:** Campus Crew remains the formal field workflow, while Slack informs internal owners when vendor work requires review or escalation.

**Potential measures:** completion review latency; rejected/reworked completion rate; overdue vendor tasks; invoice approval cycle time.

## 13.8 Improved partnership coordination

**Mechanism:** Campus Connect records partner issues and obligations, while internal Slack channels enable quick coordination and selective Slack Connect supports approved joint work.

**Potential measures:** partner issue acknowledgement; milestone remediation time; report preparation effort; partner communication handoffs.

## 13.9 More consistent organizational knowledge

**Mechanism:** Slack conversations around findings and tasks are linked to the underlying Campus One record, while approved decisions and outcomes are captured in structured fields.

**Potential measures:** percentage of action discussions linked to a work item; percentage of material decisions recorded in Campus One; reduction in undocumented handoffs; time to reconstruct issue history.

## 13.10 Better employee experience

**Mechanism:** Employees can act on important Campus One events in a familiar collaboration environment while retaining access to specialized product experiences.

**Potential measures:** user adoption of contextual Slack actions; notification usefulness rating; time to complete common handoffs; user satisfaction; opt-out/mute rates and reported noise.

## 13.11 Benefits that should not be overstated

Slack integration does not automatically improve occupancy, reduce maintenance costs, ensure faster incident resolution, improve resident satisfaction, create a complete audit record or replace existing communication practices. Those outcomes depend on correct routing, operating ownership, accurate source data, team behavior and adoption. Slack is an enabler, not the operating improvement by itself.

---

# 14. Risks and Mitigation Plan

| Risk | How it can damage Campus One | Mitigation |
|---|---|---|
| Notification overload | Employees ignore or mute Campus One | Severity thresholds, dedup, digests, channel mapping and feedback |
| Too many channels | Fragmented communication and ownership confusion | Governed channel taxonomy and lifecycle |
| Slack becomes system of record | Decisions and work status are lost in informal messages | Persist state changes in Campus One and deep-link all cards |
| Sensitive information leaks | Resident, financial or university data exposed | Redaction profiles, approved destinations and minimal payloads |
| Identity mismatch | Wrong employee can perform an action | Verified account linking and server-side authorization |
| Stale or duplicate notifications | Users lose trust | Source freshness, event IDs, outbox/inbox and reconciliation |
| Slack outage or delivery failure | Important event not seen | PWA/email/on-call fallback; never Slack-only for critical paging |
| Token theft | Unauthorized posting or actions | Secret vault, rotation, least privilege and rapid revocation |
| External channel oversharing | Partner sees internal details | Dedicated Slack Connect channels and approved message templates |
| Student workers over-privileged | Resident and employee identities blur | Staff Mode and limited Slack access |
| Retention mismatch | Business evidence unavailable or over-retained | Formal record retention in Campus One and policy review |
| Workflow race conditions | Slack action changes an item already updated | Re-read object, concurrency version and idempotency |
| Bot impersonation/confusion | Users mistake bot text for human approval | Distinct bot identity and explicit action attribution |
| API rate limiting | Alert backlog during bursts | Per-channel queue, backoff, batch/digest and queue telemetry |
| Poor adoption | Employees keep using untracked chat | Embed in operating routines and demonstrate reduced friction |

---

# 15. Implementation Roadmap

## 15.1 Phase 0 — Discovery and Slack governance

**Indicative duration:** 2–3 weeks, subject to access and stakeholder availability.

Activities:
- Confirm Slack plan and workspace/Enterprise Grid structure.
- Identify Slack owners/admins and app-installation approval path.
- Review SSO, SCIM, retention, audit and DLP capabilities.
- Establish permitted data classifications for Slack.
- Identify initial channels and owners.
- Select 3–5 Mycroft finding categories for pilot.
- Confirm Campus One user identity and Slack account-linking approach.
- Confirm whether HTTP Events API endpoint is permitted.
- Define bot name, icon, app manifest and requested scopes.

Deliverables: Slack integration decision record; approved channel taxonomy; data-classification/message-redaction policy; app scope inventory; pilot event catalogue and success baseline.

## 15.2 Phase 1 — Outbound Campus Insights notifications

**Indicative duration:** 3–5 weeks.

Build Slack app installation, token/secret management, `SlackInstallation` and `SlackChannelBinding`, notification policy engine, outbox and delivery worker, Block Kit templates, Mycroft finding publisher, channel rate limiting/retry, Slack message references and delivery status, and a basic Communication panel in Campus Insights.

Pilot one critical findings channel, one regional/operational channel, 3–5 finding types and channel messages only; no conversation history ingestion.

Exit criteria: accurate and permission-safe messages; visible delivery/retry state; correct deep links; no database numeric identifiers exposed; duplicate and stale event behavior tested.

## 15.3 Phase 2 — Interactive Slack actions

**Indicative duration:** 3–5 weeks.

Build signed Slack interaction endpoint, verified Slack-to-Campus user mapping, Acknowledge, Assign to Me, Open in Campus Insights, limited structured modal action, interaction receipts and audit, and thread updates after workflow state changes.

Exit criteria: every action re-checks authorization; duplicate clicks are safe; stale/version-conflict responses are clear; Campus One remains authoritative.

## 15.4 Phase 3 — Broader Campus One event publishing

**Indicative duration:** 4–8 weeks after successful Phase 2.

Add Campus Living service recovery, Campus Move readiness, Campus Crew completion submissions, Campus Connect partnership milestones and integration/data quality alerts. Add notification preferences, daily/weekly digests, App Home summary, communication activity timeline and channel lifecycle controls.

## 15.5 Phase 4 — Employee-initiated Slack workflows

Add `/campus` slash commands, global shortcuts, modals for selected actions, contextual link unfurling, improved search/deep-link handoffs, and command audit/abuse controls. Keep the command set intentionally small and domain-specific.

## 15.6 Phase 5 — Selective external collaboration

Only after internal governance is mature:
- select one strategic vendor relationship or project;
- select one university/P3 partner only if there is demonstrable demand;
- establish Slack Connect channel and owners;
- verify data-sharing boundaries;
- test app/workflow limitations for external participants;
- preserve Campus Crew/Campus Connect as record and portal; and
- define channel expiry and offboarding.

Do not broaden Slack Connect to parents, residents or prospects.

## 15.7 Suggested release sequence

| Release | Capability | Value |
|---|---|---|
| R0 | Slack governance, identity and channel plan | Safe foundation |
| R1 | Mycroft-to-Slack outbound cards | Faster awareness |
| R2 | Slack actions and thread linkage | Faster operational follow-through |
| R3 | Campus Living/Campus Move/Campus Crew/Connect event publishers | Cross-product coordination |
| R4 | App Home, commands, digests and unfurls | Better employee experience |
| R5 | Selected Slack Connect relationships | Controlled external collaboration |

---

# 16. Functional Requirements and Acceptance Criteria

## 16.1 Installation and workspace

- **SLK-001:** The system shall support an administrator-approved Slack app installation.
- **SLK-002:** The system shall store the Slack workspace and Enterprise organization identifiers.
- **SLK-003:** The system shall reject callbacks from an unknown or revoked installation.
- **SLK-004:** The system shall maintain an audit record of granted OAuth scopes.
- **SLK-005:** The system shall support token rotation and secure secret storage where enabled.

## 16.2 Identity and authorization

- **SLK-010:** A Slack user shall be linked to a Campus One identity only through a verified account-linking process.
- **SLK-011:** Every interactive action shall resolve current Campus One user status and authorization.
- **SLK-012:** A Slack channel membership shall not automatically grant access to Campus One records.
- **SLK-013:** The system shall use GUID public references in all Campus One Slack links and payloads.
- **SLK-014:** The system shall not expose internal BIGINT identifiers in Slack message content or action payloads.

## 16.3 Outbound messaging

- **SLK-020:** Product events shall be evaluated by a configurable notification policy.
- **SLK-021:** Only approved channel bindings may receive Campus One messages.
- **SLK-022:** The system shall support Block Kit message templates with text fallbacks.
- **SLK-023:** The system shall support threaded updates for linked findings and tasks.
- **SLK-024:** The system shall deduplicate repeated event notifications.
- **SLK-025:** The system shall respect Slack rate limits and retry guidance.
- **SLK-026:** The system shall record delivery status and error conditions.
- **SLK-027:** The system shall apply content redaction before sending.

## 16.4 Inbound events and actions

- **SLK-030:** The system shall verify Slack request signatures.
- **SLK-031:** The system shall acknowledge inbound callbacks promptly and queue processing.
- **SLK-032:** The system shall deduplicate inbound events and interactions.
- **SLK-033:** The system shall support a defined set of interactive actions.
- **SLK-034:** The system shall re-read business object state before applying actions.
- **SLK-035:** Every successful action shall update the Campus One record and audit history.
- **SLK-036:** Unauthorized or stale actions shall be rejected with a clear response.

## 16.5 External collaboration

- **SLK-040:** Slack Connect shall be disabled by default.
- **SLK-041:** External collaboration shall require an approved partner, owner, channel and data scope.
- **SLK-042:** External users shall not receive access to internal Campus One channels or data by implication.
- **SLK-043:** Campus Crew and Campus Connect shall remain functional without Slack.

## 16.6 UX and operations

- **SLK-050:** Campus Insights shall show linked Slack conversation references where available.
- **SLK-051:** Users shall be able to share eligible records to approved channels.
- **SLK-052:** Users shall configure permitted notification preferences.
- **SLK-053:** Channel bindings shall have an owner and lifecycle.
- **SLK-054:** Integration health, queue lag and error rates shall be monitored.
- **SLK-055:** Critical alert workflows shall have a non-Slack fallback where required.

---

# 17. Testing and Operational Readiness

## 17.1 Security testing

- forged Slack signatures are rejected;
- stale/replayed requests are rejected;
- unknown workspace IDs are rejected;
- unlinked Slack users cannot invoke protected actions;
- linked but unauthorized users are rejected;
- a user cannot use a button from another property outside their scope;
- expired/revoked tokens disable outbound delivery safely;
- no secrets appear in logs or client payloads; and
- no numeric database IDs appear in messages, URLs or API responses.

## 17.2 Reliability testing

- duplicate event delivery creates one logical action;
- Slack retries are handled;
- queue outage does not lose outbox records;
- worker restarts resume pending delivery;
- Slack `429` responses delay retries according to `Retry-After`;
- malformed Block Kit payload is dead-lettered and alerted;
- uncertain network timeout does not cause uncontrolled duplicate spam; and
- event processing latency and queue backlog are observable.

## 17.3 UX testing

- messages make clear what happened and what the user should do;
- users can open the correct Campus One record;
- action buttons give clear success/failure feedback;
- stale findings cannot be incorrectly acknowledged or resolved;
- users can control noncritical notifications;
- links never bypass Campus One authorization; and
- employees can use the workflow on desktop and mobile Slack clients.

## 17.4 Operational readiness

Before production, define channel owner and backup, app owner and technical support contact, escalation/on-call path, token rotation monitoring, channel membership review, retention/legal approval, external channel expiry/review dates, incident response for compromised token or accidental disclosure, and a disable/rollback switch for message categories and the full integration.

---

# 18. Measuring Integration Success

## 18.1 Adoption metrics

- proportion of target internal users linked to Slack;
- percentage of eligible findings routed to the intended channel;
- active users opening Campus One links from Slack;
- use of interactive actions; and
- percentage of teams with a named channel owner.

## 18.2 Operational metrics

- finding-to-acknowledgement time;
- acknowledgement-to-assignment time;
- action completion time;
- cross-functional handoff count;
- service-recovery response time;
- turn blocker resolution time;
- vendor completion review latency; and
- integration incident acknowledgement time.

## 18.3 Quality metrics

- notifications per user/channel/day;
- duplicate notification rate;
- suppressed/filtered alert rate;
- stale-data notification rate;
- failed delivery rate;
- false/irrelevant notification feedback;
- user mute/opt-out rate; and
- unauthorized interaction attempts.

## 18.4 Business metrics

Over time, connect Slack-supported workflows to resident issue resolution, units ready by move-in deadline, repeat maintenance visits, vendor rework, renewal follow-through, partner milestone resolution, data pipeline availability and employee coordination effort.

The business outcome should be measured in the relevant Campus One domain, not claimed as a Slack metric.

---

# 19. Recommended Decisions

| Decision | Recommendation |
|---|---|
| Is Slack part of Campus One? | Yes, as a shared collaboration and workflow communication integration |
| Is Slack the system of record? | No |
| Which application benefits first? | Campus Insights, especially Mycroft findings and action workflows |
| Backend implementation | Shared ASP.NET Core Communication Hub + SQL outbox/inbox + .NET worker |
| Slack connection method | Slack Web API outbound + Events API/interactivity inbound |
| Production callback | HTTPS request URL by default; Socket Mode for constrained development/private scenarios |
| Identity | Verified Slack-to-Campus One account link; server-side permission checks |
| Initial Slack app scopes | Minimal bot scopes, starting with `chat:write`; add only when features require them |
| History ingestion | No bulk channel/DM history ingestion |
| Frontend | Contextual Share to Slack, conversation reference panel, notification settings |
| External audiences | Keep in their Campus One portals; Slack Connect only by exception |
| Vendors | Campus Crew first, Slack Connect selective |
| University partners | Campus Connect first, Slack Connect only where agreed |
| Critical incidents | Slack plus approved paging/phone/SMS fallback; never Slack-only |
| Rollout | Outbound notifications, then interactive actions, then other product event sources |

## 19.1 Final strategic assessment

Slack integration is a strong opportunity because Campus One is designed to surface important conditions and coordinate action across people who work in different offices, properties and functions. A notification-only integration would be useful, but its greatest value comes when messages are connected to the underlying Campus One object and employees can take safe, auditable actions without losing context.

The implementation should be deliberately modest at first:
- one internal Slack app;
- a small number of approved channels;
- selected Mycroft event types;
- concise, redacted Block Kit messages;
- secure deep links;
- durable delivery and observability; and
- a few low-risk interactive actions.

Then expand across Campus Living service recovery, Campus Move turn readiness, Campus Crew vendor completion and Campus Connect partnership milestones.

The strategic proposition:

> **Slack brings the people together. Campus One brings the work and context together. The integration makes it easier for the right people to move from awareness to action without losing the authoritative business record.**

---

# Appendix A — Proposed Slack Message Templates

## A.1 Mycroft finding

```text
CAMPUS ONE | MYCROFT
{Finding Title}

Property: {Property Name}
Severity: {Severity}
Observation: {Short evidence-based summary}
Source freshness: {As-of timestamp}
Owner: {Owning team}

[Open Finding] [Acknowledge] [Assign to Me]
```

## A.2 Service recovery

```text
CAMPUS ONE | RESIDENT SERVICE RECOVERY
A resident has requested follow-up on a completed service issue.

Property: {Property}
Category: {Service Category}
Reference: {Opaque Case Reference}
Priority: {Priority}
Response target: {Target}
Owner queue: {Team}

Resident details and comments are available only in the authorized Campus One case.

[Open Case] [Acknowledge]
```

## A.3 Turn readiness

```text
CAMPUS ONE | TURN READINESS
{Property} — {Move-in Date}

Units at risk: {Count}
Critical blockers: {Count}
Overdue dependencies: {Count}
Last readiness update: {Timestamp}

[Open Turn Board] [View Blockers] [Open Daily Brief]
```

## A.4 Integration health

```text
CAMPUS ONE | DATA INTEGRATION ALERT
Source: {Source System}
Data product: {Data Product}
Last successful refresh: {Timestamp}
Current state: {Failure / Stale / Partial}
Affected capabilities: {Products/metrics}
Owner: {Team}

[Open Integration Status] [Acknowledge]
```

---

# Appendix B — Suggested Event Catalogue

| Event name | Origin | Default communication policy |
|---|---|---|
| `MycroftFindingCreated` | Campus Insights | Route by scope/severity |
| `MycroftFindingEscalated` | Campus Insights | Immediate team channel |
| `MycroftFindingAcknowledged` | Campus Insights | Thread update |
| `CampusActionAssigned` | Campus Insights | Assigned-user DM or channel thread |
| `ResidentServiceRecoveryRequired` | Campus Living | Property/service-recovery channel, redacted |
| `ResidentSafetyEscalation` | Campus Living | Approved emergency protocol; Slack not sole path |
| `UnitReadinessAtRisk` | Campus Move | Turn/property channel |
| `TurnMilestoneMissed` | Campus Move | Turn channel and regional escalation |
| `VendorCompletionSubmitted` | Campus Crew | Maintenance review channel |
| `VendorWorkOverdue` | Campus Crew | Owning team channel |
| `PartnerMilestoneAtRisk` | Campus Connect | Internal partnership channel |
| `IntegrationRefreshFailed` | Integration platform | IT/data channel |
| `IntegrationDataStale` | Integration platform | Affected data owner channel |
| `ProspectLeadNeedsFollowUp` | Campus Leasing | Leasing team route, subject to CRM policy |
| `RenewalMilestoneApproaching` | Campus Insights / Leasing | Aggregate leasing channel or digest |

Events must have documented schemas, source ownership, severity and deduplication rules before publication.

---

# Appendix C — Slack API and Platform References

Official Slack documentation reviewed for this proposal on December 15, 2026. API behavior, rate limits, feature availability and plan entitlements should be rechecked during implementation.

1. **Slack OAuth installation:** [Installing via OAuth authorization code flow](https://docs.slack.dev/authentication/installing-with-oauth/) — OAuth v2 installation, requested scopes and bot/user token concepts.
2. **Slack tokens:** [Tokens](https://docs.slack.dev/authentication/tokens/) — token types and granular permission model.
3. **Token rotation:** [Using token rotation](https://docs.slack.dev/authentication/using-token-rotation/) — expiring access tokens and refresh-token rotation.
4. **Request verification:** [Verifying requests from Slack](https://docs.slack.dev/authentication/verifying-requests-from-slack/) — HMAC SHA-256 signature using the signing secret and request headers.
5. **Events API:** [The Events API](https://docs.slack.dev/apis/events-api/) — event subscriptions, HTTPS request URLs, Socket Mode, retries and acknowledgements.
6. **Socket Mode:** [Using Socket Mode](https://docs.slack.dev/apis/events-api/using-socket-mode/) — WebSocket-based delivery without a public HTTP request URL; app-level token requirement and distribution limitations.
7. **Interactive messages:** [Interactivity overview](https://docs.slack.dev/interactivity/) — message actions, modals, shortcuts and interactive surfaces.
8. **App Home:** [App Home](https://docs.slack.dev/surfaces/app-home/) — personalized app Home and app-user messaging surfaces.
9. **Posting messages:** [`chat.postMessage`](https://docs.slack.dev/reference/methods/chat.postMessage/) — bot `chat:write` scope, channel membership and per-channel posting rate guidance.
10. **Conversation history:** [`conversations.history`](https://docs.slack.dev/reference/methods/conversations.history/) — history access scopes, bot membership and rate-limit considerations.
11. **Rate limits:** [Slack Web API rate limits](https://docs.slack.dev/apis/web-api/rate-limits/) — method tiers, per-channel posting limits and rate-limit behavior.
12. **Message metadata:** [Using message metadata](https://docs.slack.dev/messaging/message-metadata/) — structured metadata attached to Slack messages for app-to-app and workflow context.
13. **Slack Connect:** [Slack Connect guide](https://slack.com/help/articles/115004151203-Slack-Connect-guide--Work-with-external-organizations) — external organization channels, channel ownership and app/workflow behavior.
14. **Slack Connect administration:** [External people dashboard](https://slack.com/help/articles/5682545991443-Use-the-Slack-Connect-external-people-dashboard) — review and management of external participants.
15. **Slack Connect workflows:** [Manage workflow usage in Slack Connect conversations](https://slack.com/help/articles/14844871922195-Slack-administration--Manage-workflow-usage-in-Slack-Connect-conversations) — organization controls and limitations for shared-channel workflows.
16. **Retention:** [Customize data retention in Slack](https://slack.com/help/articles/203457187-Customize-data-retention-in-Slack) — workspace/org message and file retention configuration.
17. **Security and compliance:** [Slack Security](https://slack.com/trust/security) — encryption, identity/device management, DLP, audit and governance feature overview.
18. **SCIM:** [Using the Slack SCIM API](https://docs.slack.dev/admins/scim-api/) — user/group provisioning and plan availability.
19. **Audit Logs API:** [Using the Audit Logs API](https://docs.slack.dev/admins/audit-logs-api/) — Enterprise organization audit events and required authorization.

---

# Appendix D — Assumptions and Discovery Items

This proposal assumes:
- Campus One retains the planned React/TypeScript PWA and C#/ASP.NET Core backend direction.
- SQL Server remains the primary application/operational data store.
- Campus One continues to use server-side authorization with role and business-scope rules.
- Campus Insights remains the internal decision and action platform.
- Entrata remains authoritative for the transaction domains it currently owns.
- Slack is an approved collaboration platform for internal Campus Apartments employees.
- External audiences continue to use their dedicated Campus One entry points unless a specific collaboration agreement justifies Slack Connect.

The following must be confirmed:
- Slack plan and Enterprise Grid status;
- existing workspace and channel governance;
- enterprise SSO and identity-provider configuration;
- app installation and scope-approval process;
- retention, DLP, audit and legal-hold settings;
- approved public HTTPS callback hosting;
- internal app distribution requirements;
- external organization and Slack Connect policies;
- IT/security ownership; and
- the actual Campus One pilot workflow and target teams.

No assumption in this document should be interpreted as confirmation that Campus Apartments has purchased a particular Slack plan, enabled a specific feature or approved a specific integration.
