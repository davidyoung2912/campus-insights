# Campus One — Contextual Drawer Experience Proposal

## Extending the right-side Tools drawer into a persistent working environment

**Purpose:** Propose additional contextual drawers that give Campus One users useful information, actions and collaboration capabilities while they work through application pages—without repeatedly navigating away from their current task.

**Recommended additions:** Work, Context, Signals, Explore, Collaborate and Guide.

---

## 1. Executive recommendation

Campus One already has a useful right-side **Tools** drawer. It provides access to page-specific utilities and actions—such as calculations, checks, drafts and date-related functions—while allowing the user to remain on the current page.

I recommend extending this pattern with six additional drawers. Each should provide a distinct working environment with a clear purpose:

| Drawer | Core question it answers | Primary purpose |
|---|---|---|
| **Tools** *(existing)* | What can I do here? | Page-specific utilities, calculations, checks and actions. |
| **Work** | What do I need to get done? | Personal work queue, assignments, approvals and outstanding actions. |
| **Context** | What should I know about what I'm looking at? | A contextual view of the current property, resident, prospect, project or other entity and its related records. |
| **Signals** | What has changed, and what needs attention? | Mycroft findings, exceptions, risks, opportunities and emerging trends. |
| **Explore** | What can I discover in the data? | DataScope investigations and interactive analytical tools. |
| **Collaborate** | Who else is involved, and what has been discussed? | Record-linked conversations, comments, mentions, handoffs and decisions. |
| **Guide** | Help me understand and decide what to do next. | Winston's context-aware assistance, investigation and workflow guidance. |

The six additions should not be implemented as six more generic menus. Each should have a well-defined job and a contextual relationship to the page the user is currently viewing.

The intended experience is:

- **Tools:** What can I do?
- **Work:** What do I need to get done?
- **Context:** What do I need to know about what I'm looking at?
- **Signals:** What has changed, and what needs attention?
- **Explore:** What can I discover in the data?
- **Collaborate:** Who else is involved?
- **Guide:** Help me understand and decide what to do next.

Together, these drawers turn the right edge of Campus One into a persistent working environment that complements the main application page instead of competing with it.

## 2. Design principles

### 2.1 Preserve the current interaction pattern

Retain the existing vertical, right-edge tab treatment and familiar drawer behavior:

- Compact tab with a recognizable icon and short label.
- Consistent drawer header with title and close control.
- Drawer content that can scroll independently of the main page.
- Card-based information hierarchy similar to the existing Tools drawer.
- Collapsible sections where the drawer contains multiple categories.
- Clear actions on cards, such as Open, Investigate, Assign, Reply or Complete.

The drawers should feel like parts of one coherent Campus One interaction system.

### 2.2 Keep each drawer purpose-specific

Avoid turning every drawer into a miscellaneous collection of links. Each should have an obvious job, a consistent content model and a set of actions that make sense for that job.

### 2.3 Make content context-aware

The system should recognize the user's current application, page, entity and relevant scope. For example, while viewing a property, a drawer should use that property as its initial context. While viewing a resident, it should use the resident and the relationships the current user is authorized to see.

Users should not have to repeatedly select a property, reporting period or record that is already known from the page they are viewing.

### 2.4 Keep the user on the current page

A drawer should support quick understanding and lightweight action in place. More complex work can open a larger workspace or navigate to the appropriate page, but the user should not be forced away from the current context for every small task.

### 2.5 Respect role and relationship permissions

The presence of a drawer must not imply access to all the data that could appear inside it. Each data item and action must be authorized independently. This is especially important for resident, applicant, guarantor, employee, financial, investment and safety information.

### 2.6 Show only meaningful indicators

Unread counts and badges should signal genuinely useful content, not decorate every tab. An indicator should appear when something relevant and actionable exists for the current user or context.

---

# 3. Proposed drawers

## 3.1 Work — My work, my responsibilities

**Purpose:** Give users an always-available view of their outstanding responsibilities, independent of the particular page they happen to be viewing.

The existing Tools drawer provides things users can do. Work should show things they need to get done.

Work could become one of the most frequently used drawers in Campus One because nearly every role has responsibilities that cross records, properties, teams and application boundaries.

### Suggested screen layout

```text
┌───────────────────────────────────┐
│  Work                       Close │
│  My responsibilities              │
│                                   │
│  [Mine] [Team] [Following]        │
│                                   │
│  12 Open        3 Due Today       │
│  4 Overdue      5 Waiting         │
│                                   │
│  PRIORITY                          │
│  ┌─────────────────────────────┐  │
│  │ ● Lease exception           │  │
│  │   Unit 204 - Property A     │  │
│  │   Needs review              │  │
│  │   Due: Today                │  │
│  │   [Open] [Complete]         │  │
│  └─────────────────────────────┘  │
│                                   │
│  DUE TODAY                        │
│  ┌─────────────────────────────┐  │
│  │ Review budget variance      │  │
│  │ Property B                  │  │
│  │ Assigned by: Manager        │  │
│  │ [Open task]                 │  │
│  └─────────────────────────────┘  │
│                                   │
│  WAITING ON OTHERS                │
│  • Vendor quote                  │
│  • Application documents         │
│                                   │
│  UPCOMING                         │
│  • Month-end close                │
│  • Renewal review                 │
└───────────────────────────────────┘
```

### Main capabilities

- Personal and team task queues.
- Assigned, delegated and unassigned work.
- Due today, overdue, upcoming and waiting states.
- Approval requests and review queues.
- Escalation and reassignment.
- Follow-up reminders.
- Direct links to the relevant record and page.
- Quick completion of simple tasks without navigating away.
- Filters for status, priority, due date, application, property and team.
- A clear distinction between work assigned to the user and work the user is merely following.

### Campus One examples

| Application | Example work |
|---|---|
| Campus Insights | Review financial exceptions; complete close tasks; investigate variances. |
| Campus Leasing | Follow up with prospects; review applications; resolve missing documentation. |
| Campus Living | Resolve resident requests; coordinate move-ins; follow up on renewals. |
| Campus Crew | Complete work orders; submit inspections; confirm make-ready work. |
| Campus Projects | Review milestones; approve change requests; resolve project dependencies. |
| Campus Talent | Complete onboarding; review employee tasks; finish learning or readiness requirements. |
| Campus Safety | Review reports; complete assigned follow-up; track corrective actions. |

### Important product distinction

Work is the consolidated task environment. The task itself can still open the appropriate application page, while simple actions can be completed directly inside the drawer.

A task should have enough context to be actionable: what needs to happen, why it exists, who owns it, when it is due, what record it relates to and what constitutes completion. Avoid creating a second, competing task system if an application already owns a specialized workflow. Work should provide a unified view over the appropriate task and workflow sources.

---

## 3.2 Context — Everything related to what I'm viewing

**Purpose:** Give users an at-a-glance understanding of the entity currently being displayed, including connected records and relevant information from other Campus One applications.

Context is effectively a contextual dossier. It should help users see the broader picture without opening several separate application pages.

For example, while viewing a property in Campus Insights, a user could open Context and see related leasing performance, occupancy, open maintenance issues, active projects and relevant contacts.

### Suggested screen layout

```text
┌───────────────────────────────────┐
│  Context                    Close │
│                                   │
│  PROPERTY                         │
│  Lakeside Apartments              │
│  [Active] [All properties]        │
│                                   │
│  KEY INFORMATION                  │
│  ┌──────────────┐ ┌─────────────┐ │
│  │ Occupancy    │ │ Units       │ │
│  │ 94.2%        │ │ 420         │ │
│  └──────────────┘ └─────────────┘ │
│                                   │
│  RELATED AREAS                    │
│  ┌─────────────────────────────┐ │
│  │ Leasing                     │ │
│  │ 28 active applications      │ │
│  │ [View leasing]              │ │
│  ├─────────────────────────────┤ │
│  │ Operations                  │ │
│  │ 8 open work orders          │ │
│  │ [View operations]           │ │
│  ├─────────────────────────────┤ │
│  │ Projects                    │ │
│  │ 2 active projects           │ │
│  │ [View projects]             │ │
│  └─────────────────────────────┘ │
│                                   │
│  KEY CONTACTS                     │
│  • Property Manager               │
│  • Regional Manager               │
│  • Maintenance Lead               │
│                                   │
│  RECENT ACTIVITY                  │
│  • Occupancy updated              │
│  • Project milestone changed      │
│  • Maintenance issue opened       │
└───────────────────────────────────┘
```

### Main capabilities

- Current entity identity and status.
- Key attributes and summary metrics.
- Related records across Campus One.
- Associated people and organizations.
- Recent activity and history.
- Important relationships and dependencies.
- Links to related applications and records.
- Context-specific quick actions.

### Context changes according to the current page

| Current page | Context drawer content |
|---|---|
| Leasing prospect | Application, tour history, communications, guarantor relationship and outstanding requirements. |
| Resident profile | Unit, lease, service requests, payments and household relationships, subject to permissions. |
| Property financials | Leasing, occupancy, maintenance, projects and property leadership. |
| Vendor profile | Contracts, insurance, qualifications, active work orders and relevant contacts. |
| Capital investment | Property portfolio, investment structure, financial performance and reporting relationships. |
| Construction project | Property, budget, contractor, milestones, dependencies and project contacts. |

### Cross-application opportunity

Context can make Campus One feel like a connected ecosystem rather than a collection of separate applications. A property-related page in one application can reveal relevant, authorized information from another application without requiring the user to understand which application owns each record.

This requires a consistent entity relationship model, dependable record linking and clear ownership of each data element. Context should identify the source or owning application when that helps users understand where information comes from.

### Privacy and authorization

Context must be permission-aware at the individual data and action level. For example, access to a resident's service requests must not automatically grant access to that resident's private financial, identity or household information. A relationship to an entity is not itself an authorization grant.

---

## 3.3 Signals — What needs my attention?

**Purpose:** Make Mycroft's intelligence visible and actionable within the user's existing workflow.

Signals should show what Mycroft has detected about the current page, property, resident, portfolio, project, department or other business context.

It should not simply reproduce an ordinary notification list. Its purpose is to communicate meaningful business changes and explain why they matter.

### Suggested screen layout

```text
┌───────────────────────────────────┐
│  Signals                    Close │
│  Mycroft intelligence             │
│                                   │
│  [All] [Risks] [Opportunities]    │
│                                   │
│  3 Require Attention              │
│                                   │
│  PRIORITY SIGNAL                  │
│  ┌─────────────────────────────┐ │
│  │ ▲ NOI deterioration         │ │
│  │                             │ │
│  │ Property A                  │ │
│  │ NOI 4.8% below plan          │ │
│  │                             │ │
│  │ Primary driver:              │ │
│  │ Controllable expenses       │ │
│  │                             │ │
│  │ Detected: Today              │ │
│  │ [Investigate]                │ │
│  └─────────────────────────────┘ │
│                                   │
│  OPPORTUNITIES                    │
│  ┌─────────────────────────────┐ │
│  │ ↑ Leasing velocity          │ │
│  │ Property B                  │ │
│  │ Applications accelerating   │ │
│  │ [Explore]                   │ │
│  └─────────────────────────────┘ │
│                                   │
│  OTHER SIGNALS                    │
│  • Collection aging               │
│  • Work-order backlog             │
│  • Project milestone risk         │
│                                   │
│  [Ask Winston about signals]      │
└───────────────────────────────────┘
```

### A signal should contain more than a headline

Standardize signal cards around these elements:

1. **What happened?** A concise description of the detected change.
2. **Where?** The affected property, resident, project, department, portfolio or workflow.
3. **Why does it matter?** The potential financial, operational, customer or compliance implication.
4. **Evidence:** Relevant measurements, comparisons, source timestamps and related events.
5. **Suggested investigation:** A link to the relevant page, DataScope exploration or supporting record.
6. **Disposition:** Acknowledge, assign, monitor, resolve or dismiss with an appropriate reason.

### Main capabilities

- Filter by urgency, signal category, application, property, owner and status.
- See new, active, acknowledged, assigned, resolved and dismissed findings.
- Open supporting evidence and related records.
- Investigate the signal in DataScope.
- Ask Winston to explain the signal or help identify contributing factors.
- Assign follow-up work or create a tracked task.
- Record acknowledgement and resolution details.
- View signal history and changes in severity or status.

### Mycroft and Winston relationship

- **Mycroft detects and prioritizes the event.** Its monitoring and event logic should be deterministic, traceable and governed.
- **Signals presents the finding.** It gives the user a clear explanation, evidence and available next steps.
- **Winston helps investigate.** It can explain the issue, examine authorized supporting information and propose further investigation.

A user might select **Investigate**, ask Winston why a metric changed, and then move into a DataScope analysis with the appropriate entity, period, measures and dimensions already selected.

Signals should distinguish detected facts from hypotheses or recommendations. A possible cause must not be presented as a confirmed cause unless the evidence supports that conclusion.

---

## 3.4 Explore — Bring DataScope into the current workflow

**Purpose:** Make DataScope immediately accessible from relevant Campus One pages so users can investigate data without losing their place.

Explore should be a dedicated analytical drawer, not just another link inside Tools.

Tools contains discrete actions and utilities. Explore gives users an analytical working environment.

### Suggested screen layout

```text
┌───────────────────────────────────┐
│  Explore                    Close │
│  Powered by DataScope             │
│                                   │
│  CURRENT DATA                     │
│  Property financials              │
│  Fall Academic Year               │
│                                   │
│  START AN EXPLORATION             │
│  ┌─────────────────────────────┐ │
│  │ Pivot analysis              │ │
│  │ Cross-tabulation             │ │
│  │ Cohort analysis               │ │
│  │ Segmentation                  │ │
│  │ Comparisons                   │ │
│  │ Trend analysis                │ │
│  └─────────────────────────────┘ │
│                                   │
│  SUGGESTED INVESTIGATIONS         │
│  ┌─────────────────────────────┐ │
│  │ Compare NOI by region       │ │
│  │ Identify expense drivers    │ │
│  │ Compare occupancy trends    │ │
│  └─────────────────────────────┘ │
│                                   │
│  SAVED EXPLORATIONS               │
│  • Regional NOI comparison       │
│  • Leasing velocity by month     │
│  • Maintenance cost analysis     │
│                                   │
│  [Open DataScope workspace]      │
└───────────────────────────────────┘
```

### Main capabilities

- Create a pivot analysis from the current page's data.
- Switch between supported analytical tools.
- Start from suggested analyses relevant to the current page.
- Filter by property, region, date, department and available dimensions.
- Save and reopen explorations.
- Share an exploration with authorized colleagues.
- Open a larger DataScope workspace when more screen space is needed.
- Ask Winston to help construct or interpret an investigation.
- Carry the current page's entity and filters into the new exploration.

### Context-aware starting points

The Explore drawer should recognize the subject of the current page and recommend useful investigations.

**When viewing NOI by property**, suggestions might include:

- Compare NOI by property and region.
- Break down controllable expenses by account.
- Compare actuals against budget.
- Identify properties with deteriorating margins.
- Analyze historical NOI trends.

**When viewing leasing performance**, suggestions might include:

- Compare leasing velocity by property.
- Analyze applications by source.
- Explore conversion by stage.
- Compare renewal cohorts.
- Identify differences between expected and actual occupancy.

**When viewing maintenance operations**, suggestions might include:

- Compare work-order volume by property and category.
- Analyze time to completion.
- Identify repeat work-order patterns.
- Compare vendor performance.
- Explore maintenance cost trends.

### Relationship to DataScope

DataScope is the exploration experience; pivot tables are one analytical tool inside it. Explore is the contextual entry point into that experience. It can expose pivots, cross-tabulation, cohorts, segmentation, comparisons, trends and other analytical methods without creating separate product names for each one.

DataScope should operate on governed semantic datasets rather than allowing users to explore arbitrary underlying database tables. The drawer should make it easy to start an analysis; more complex analyses can open the full DataScope workspace while preserving the selected context.

---

## 3.5 Collaborate — Keep the conversation attached to the work

**Purpose:** Provide a shared communication space associated with the current page, record or business activity.

Information about a task often ends up scattered across email, chat conversations, documents and comments. Collaborate should bring the relevant discussion into Campus One and keep it connected to the business context.

### Suggested screen layout

```text
┌───────────────────────────────────┐
│  Collaborate                Close │
│  Property: Lakeside               │
│                                   │
│  [Discussion] [Activity]          │
│                                   │
│  ACTIVE DISCUSSION                │
│  ┌─────────────────────────────┐ │
│  │ Sarah M.                    │ │
│  │ NOI variance is mainly      │ │
│  │ driven by utilities.        │ │
│  │ 10:42 AM                    │ │
│  │                             │ │
│  │ James R.                    │ │
│  │ I've requested an updated   │ │
│  │ invoice review.             │ │
│  │ 11:03 AM                    │ │
│  └─────────────────────────────┘ │
│                                   │
│  OPEN HANDOFFS                    │
│  • Invoice review - James R.      │
│  • Budget explanation - Sarah M.  │
│                                   │
│  TEAM MEMBERS                     │
│  • Property Manager               │
│  • Regional Finance               │
│  • Operations Lead                │
│                                   │
│  ┌─────────────────────────────┐ │
│  │ Write a comment...          │ │
│  │                             │ │
│  │ [Attach] [@Mention]         │ │
│  │ [Post comment]              │ │
│  └─────────────────────────────┘ │
└───────────────────────────────────┘
```

### Main capabilities

- Record-specific comments and discussions.
- @mentions and notifications.
- Assign and hand off work to another person.
- Shared annotations on reports, charts and records.
- Decision logs and documented approvals.
- Links to relevant documents and tasks.
- Conversation history attached to the business entity.
- Slack integration for notification and discussion continuity.
- Follow or subscribe to updates on a record or discussion.

### Anchor conversations to business context

Conversations should be anchored to an entity, task, event or analytical finding—not just a generic chat room. That creates a searchable history of why something happened and what was decided.

For example, a user reviewing a budget variance could start a discussion directly against that variance, mention the property manager and ask for an explanation. The conversation remains associated with that financial issue.

Collaborate should also distinguish a conversation from a formal approval or decision. A comment or acknowledgement must not be treated as an authorization unless it is part of an explicitly defined approval workflow with the appropriate permissions and audit trail.

---

## 3.6 Guide — Winston, wherever you are working

**Purpose:** Provide a persistent, context-aware AI companion that helps users understand their current page, investigate questions and navigate the next steps.

Guide is different from a generic chatbot. Winston should understand which application, page, record and data context the user is currently working with, within the user's permissions.

### Suggested screen layout

```text
┌───────────────────────────────────┐
│  Guide                      Close │
│  Winston                          │
│                                   │
│  I'M LOOKING AT                   │
│  Property financials              │
│  Lakeside Apartments              │
│                                   │
│  HOW CAN I HELP?                  │
│  ┌─────────────────────────────┐ │
│  │ Explain this page           │ │
│  │ Summarize performance       │ │
│  │ What needs attention?       │ │
│  │ Investigate a variance       │ │
│  │ Suggest next steps           │ │
│  └─────────────────────────────┘ │
│                                   │
│  RECENT CONVERSATION              │
│  ┌─────────────────────────────┐ │
│  │ You: Why is NOI down?       │ │
│  │                             │ │
│  │ Winston: The primary        │ │
│  │ contributors are higher     │ │
│  │ controllable expenses and   │ │
│  │ lower rental income.        │ │
│  │                             │ │
│  │ Supporting data:            │ │
│  │ • Expense variance          │ │
│  │ • Rental revenue trend      │ │
│  │                             │ │
│  │ [Explore in DataScope]      │ │
│  └─────────────────────────────┘ │
│                                   │
│  ┌─────────────────────────────┐ │
│  │ Ask Winston...              │ │
│  │                             │ │
│  │ [Send]                      │ │
│  └─────────────────────────────┘ │
└───────────────────────────────────┘
```

### Main capabilities

- Explain the current page and its metrics.
- Summarize the current record or selected group of records.
- Answer questions using authorized data.
- Investigate Mycroft signals.
- Explain charts and DataScope explorations.
- Guide users through complex workflows.
- Draft comments, summaries and communications.
- Recommend next steps and link to relevant tools.
- Maintain conversational context for the current investigation.
- Help users locate the right application page, record or workflow.

### The most important feature: move between experiences without starting over

Consider this workflow:

1. The user opens Signals and sees that NOI is deteriorating.
2. The user opens Guide and asks Winston why.
3. Winston identifies the major contributors using available, authorized business data.
4. Winston offers to open a DataScope investigation.
5. DataScope opens with the relevant property, period, dimensions and measures already populated.
6. The user investigates and shares the result through Collaborate.
7. A follow-up task is created and tracked in Work.

The user should not have to restate the property, reporting period, original question or investigation context at each step.

### Human oversight

Winston can explain, investigate, draft and prepare actions. Consequential actions—such as lease, screening, pricing, payment, legal, accounting, investment, employment or safety decisions—must remain subject to the appropriate business rules, authorization and human approval. The assistant should make clear what is a sourced fact, what is an inference and what is a recommendation.

---

# 4. How the drawers work together

The greatest value comes from making the drawers cooperate rather than treating them as isolated side panels.

## Example: Regional manager investigating a property performance issue

1. **Context:** The manager opens a property and sees its occupancy, financial performance, active projects and open operational issues.
2. **Signals:** Mycroft highlights a deterioration in NOI and identifies the main contributing area.
3. **Guide:** The manager asks Winston to explain the change and identify potential causes.
4. **Explore:** DataScope opens a preconfigured analysis to compare expense categories and property performance.
5. **Collaborate:** The manager shares the findings with Finance and the Property Manager, asking for an explanation.
6. **Work:** A follow-up task is created, assigned and tracked through resolution.

The original property page remains the user's anchor throughout the process. Each drawer contributes a different capability to the same investigation.

## Shared context passed between drawers

To make this experience coherent, drawers should be able to share a common, permission-checked context envelope. Depending on the page and user's authorization, it could contain:

- Current application and page identifier.
- Current entity type and public reference identifier.
- Property, portfolio, region or organizational scope.
- Current reporting period or date range.
- Active page filters and selected record.
- The user's active role and applicable permission context.
- Related signal, task, discussion or investigation identifiers.
- Navigation origin, so the user can return to the original page.

This is context for navigation and experience continuity, not a substitute for server-side authorization. Every API request and action must independently enforce access controls.

---

# 5. Navigation and visual presentation

## 5.1 Recommended right-edge navigation

Retain the vertical right-edge tab pattern, with consistent iconography, compact labels and common drawer behavior.

```text
┌──────────────────────────────────────────┐
│                                          │
│  CURRENT APPLICATION PAGE                │
│                                          │
│  Financial performance / Property        │
│  details / Resident record / Project...  │
│                                          │
│                                ┌───────┐ │
│                                │ Tools │ │
│                                ├───────┤ │
│                                │ Work  │ │
│                                ├───────┤ │
│                                │Context│ │
│                                ├───────┤ │
│                                │Signals│ │
│                                ├───────┤ │
│                                │Explore│ │
│                                ├───────┤ │
│                                │Collaborate│
│                                ├───────┤ │
│                                │ Guide │ │
│                                └───────┘ │
└──────────────────────────────────────────┘
```

The diagram is conceptual; the actual rail should adapt to viewport width, available screen real estate, application context and user permissions.

## 5.2 Consistent drawer headers

Every drawer should have:

- Drawer name.
- Close control.
- Optional concise subtitle or current scope.
- Consistent header height and spacing.
- A clear indication of when the drawer is showing current-page context versus a broader user-level view.

Examples:

- Work — *My responsibilities*.
- Context — *Lakeside Apartments*.
- Signals — *Mycroft intelligence*.
- Explore — *Powered by DataScope*.
- Collaborate — *Property: Lakeside*.
- Guide — *Winston*.

## 5.3 Collapsible sections

Use collapsible sections for grouped content, as demonstrated by the current Tools drawer. Examples include Priority, Due Today, Waiting, Related Areas, Recent Activity, Risks, Opportunities and Saved Explorations.

Remember each user's section preferences where that improves repeat usage, but provide a sensible default arrangement for first-time users.

## 5.4 Search within each drawer

Search should be scoped to the drawer's purpose:

- Work: tasks, approvals and assignments.
- Context: related records, people and linked entities.
- Signals: findings and their affected entities.
- Explore: saved analyses, datasets and investigation templates.
- Collaborate: discussions, comments and mentions.
- Guide: conversational history and supported help topics.

Avoid presenting one generic search box that appears to search everything but behaves inconsistently.

## 5.5 Actionable cards

Cards should not be passive information displays when an appropriate action is available. Examples include Open, Investigate, Assign, Reply, Complete, View source and Explore in DataScope.

Actions should be short, understandable and permission-aware. Do not expose an action merely because it exists in the underlying application; the user must be authorized to perform it in the current business context.

## 5.6 Responsive behavior

On desktop, retain the narrow right-side drawer.

On tablets, the drawer can occupy a larger proportion of the screen or overlay the page, depending on orientation and available width.

On phones, seven narrow vertical tabs would be too crowded. Use a full-height overlay, bottom sheet or compact drawer launcher that exposes the same drawer set. Preserve the current entity and page context when opening and closing the mobile drawer.

The design should avoid obscuring essential page controls and should allow the user to return to the same scroll position and selection.

---

# 6. Where each drawer belongs across Campus One

The navigation model can be consistent while the content and availability vary by application and user role.

| Campus One application | Most valuable drawers | Example emphasis |
|---|---|---|
| **Campus Insights** | Work, Context, Signals, Explore, Collaborate, Guide | Financial exceptions, portfolio context, performance investigations and decision support. |
| **Campus Leasing** | Work, Context, Collaborate, Guide | Prospect follow-up, application review, tour context and leasing guidance. |
| **Campus Living** | Work, Context, Collaborate, Guide | Resident requests, unit and lease context, service coordination and resident support. |
| **Campus Family** | Context, Collaborate, Guide | Authorized family/guarantor context, relevant communications and guidance. |
| **Campus Crew** | Work, Context, Collaborate, Guide | Work orders, assignments, site context, inspections and contractor coordination. |
| **Campus Connect** | Work, Context, Collaborate, Guide | University and partner relationships, coordination, shared commitments and follow-up. |
| **Campus Capital** | Context, Signals, Explore, Collaborate, Guide | Investment and portfolio context, financial monitoring, performance analysis and documented discussions. |
| **Campus Projects** | Work, Context, Signals, Explore, Collaborate | Milestones, dependencies, project risks, budget analysis and coordination. |
| **Campus Talent** | Work, Context, Collaborate, Guide | Onboarding, employee tasks, learning/readiness context and manager guidance. |
| **Campus Marketplace** | Work, Context, Collaborate, Guide | Orders, providers, service context, fulfillment and issue resolution. |
| **Campus Safety** | Work, Context, Signals, Collaborate, Guide | Assigned reports, relevant incident context, prevention findings and authorized coordination. |

Explore should appear wherever users have access to meaningful analytical datasets rather than being restricted to Campus Insights. Signals should be available wherever Mycroft has relevant monitoring coverage.

Examples:

- A Campus Living user might see a Signal about a rising volume of unresolved service requests.
- A Campus Projects user might see a potential milestone delay.
- A Campus Capital user might investigate a change in portfolio performance.
- A Campus Leasing user might use Guide to understand a conversion trend or prepare a follow-up.

The underlying presentation can remain consistent while the business intelligence and available actions are tailored to the application.

---

# 7. Indicators and contextual recommendations

Introduce **contextual drawer recommendations**. Rather than showing every drawer as equally active all the time, Campus One can subtly indicate when another drawer contains something relevant to the page the user is viewing.

Examples:

- **Work:** 3 outstanding tasks related to this property.
- **Signals:** 2 new Mycroft findings.
- **Collaborate:** 1 unread mention.
- **Guide:** Suggested investigation for the current variance.
- **Context:** 4 related records available.
- **Explore:** 3 relevant saved analyses or suggested investigations.

These indicators should appear only when there is genuinely useful content. Avoid badges that simply indicate that a drawer has not been opened recently or that content exists somewhere in the application.

### Indicator behavior recommendations

- Use counts only when the count helps communicate workload or unread activity.
- Use a subtle visual state for a contextual suggestion rather than a high-urgency badge.
- Reserve stronger colors for meaningful urgency or risk.
- Do not show the same event as multiple unrelated unread notifications.
- Allow users to dismiss or snooze suggestions when appropriate.
- Make the reason for a recommendation discoverable.
- Respect notification preferences without hiding critical workflow obligations.

---

# 8. Recommended implementation sequence

I would not implement all six drawers simultaneously. The following is a suggested value-based order, not a strict technical dependency sequence.

| Priority | Drawer | Why it should be prioritized |
|---:|---|---|
| 1 | **Work** | Immediately useful across almost every application and persona. Establishes a unified view of responsibility and follow-up. |
| 2 | **Context** | Makes the Campus One ecosystem feel integrated rather than fragmented. Its value compounds as more applications and relationships become available. |
| 3 | **Signals** | Gives Mycroft a visible presence in everyday workflows and connects detection to investigation and resolution. |
| 4 | **Collaborate** | Reduces fragmented communication and creates business context around discussions and decisions. |
| 5 | **Guide** | Makes Winston available throughout the experience and connects explanations to real workflows. |
| 6 | **Explore** | Creates a powerful analytical workflow, initially focused on Campus Insights and other data-rich applications. |

Explore could reasonably move earlier if DataScope is already being developed alongside InsightCharts. Likewise, Guide can be introduced earlier in a bounded form if Winston's context, permissions and tool integrations are ready.

## 8.1 Suggested release progression

### Foundation

- Standard drawer shell, header, close behavior and responsive behavior.
- Shared current-page context model.
- Permission-aware drawer registration and availability.
- Consistent loading, empty, error and stale-data states.
- Telemetry for drawer opens, actions and navigation continuity.

### First useful drawers

- Work with a small set of unified task sources.
- Context for key entities such as properties, prospects, residents and projects.
- Signals for a limited set of high-confidence Mycroft findings.

### Collaboration and intelligence

- Collaborate with record-linked comments, mentions and handoffs.
- Guide with page explanation, evidence-backed questions and safe navigation support.

### Analytical expansion

- Explore with DataScope entry points, saved investigations and context-aware templates.
- Broaden to additional analytical methods and additional Campus One applications as governed datasets become available.

---

# 9. Cross-cutting product and technical recommendations

## 9.1 Drawer framework

Build a shared drawer framework rather than implementing seven independent side panels. The framework should own:

- Tab and drawer registration.
- Drawer open/close state.
- Responsive presentation.
- Header and common layout.
- Independent scrolling.
- Loading, empty, error and stale states.
- Keyboard and accessibility behavior.
- Context propagation.
- Permission-driven visibility and action availability.
- Telemetry and performance measurement.

Each drawer should own its domain-specific content, query behavior and actions.

## 9.2 Context-aware APIs

The client can pass a current-page context reference to drawer APIs, but the server must resolve and authorize the requested data. Do not trust client-provided property IDs, entity IDs, role labels or filter values as proof of authorization.

Use stable public reference identifiers in API routes and DTOs rather than exposing internal database primary keys. The established Campus One approach of using internal BIGINT primary and foreign keys with separate GUID-based public identifiers remains appropriate.

## 9.3 Data freshness and source attribution

Different drawers have different freshness requirements:

- Work should reflect task and assignment changes promptly.
- Context should identify when key related data was last refreshed.
- Signals should show detection time, source-data time and current finding status.
- Explore should expose dataset refresh or as-of information.
- Collaborate should reflect messages and mentions promptly.
- Guide should identify the time and scope of the evidence used in its answer when relevant.

Where information can be stale, show an understandable freshness indicator rather than implying that every figure is live.

## 9.4 Auditing and traceability

Record consequential actions initiated from a drawer with the same audit standards as actions initiated from a full application page. Capture actor, action, target, timestamp, outcome and relevant correlation identifiers. Where appropriate, record the source drawer and the context in which the action was initiated.

For AI-assisted work, preserve the distinction between the model's suggested content and the action actually approved or executed by a person or governed workflow.

## 9.5 Performance and resilience

- Load drawer data on demand when the drawer opens or when the relevant context changes.
- Avoid loading all drawer data simply because the page renders.
- Cache appropriate read-only context with clear freshness rules.
- Cancel or supersede obsolete requests when the user changes page context.
- Use pagination or incremental loading for long work queues, activity feeds and signal lists.
- Keep a usable shell if one drawer service is unavailable.
- Avoid allowing a slow assistant response to block access to the rest of a drawer.

## 9.6 Accessibility and usability

- Provide accessible names for icons and controls.
- Support keyboard navigation and focus management when drawers open and close.
- Keep focus within a modal-style mobile drawer when appropriate.
- Ensure status is communicated with text or icons as well as color.
- Use readable text sizes and touch targets.
- Preserve page scroll position and selection when the drawer closes.

---

# 10. Success measures

The drawers should be evaluated by whether they reduce work friction and improve completion—not merely by how often users open them.

| Drawer | Potential success measures |
|---|---|
| Work | Time to complete assigned tasks; overdue work rate; time from assignment to acknowledgement; fewer missed handoffs. |
| Context | Fewer navigation steps to reach related records; time to assemble an entity picture; use of cross-application links. |
| Signals | Time from detection to acknowledgement; time to investigation; percentage of high-priority findings with disposition; false-positive or dismissed-signal rate. |
| Explore | Number of useful investigations created; repeat use of saved explorations; time from question to supported finding; successful handoff to a decision or action. |
| Collaborate | Time to resolve questions; reduction in unlinked or untraceable discussions; completion of handoffs; documented decision coverage. |
| Guide | Successful resolution of user questions; usefulness of source-backed answers; successful transition into tools and workflows; user corrections and escalation rates. |

Measure by role and application as well as overall. A drawer that is valuable to a particular role should not be judged only by aggregate usage across all users.

---

# 11. Final recommendation

Keep **Tools** as the utility drawer and build the six additions as purpose-specific, contextual workspaces:

1. **Work** — manage responsibilities and follow-up.
2. **Context** — understand the entity and its connected records.
3. **Signals** — see what Mycroft has detected and why it matters.
4. **Explore** — investigate data through DataScope.
5. **Collaborate** — keep discussion and decisions attached to the work.
6. **Guide** — use Winston to understand, investigate and move to the next step.

The right-side drawer system should become a persistent working environment. It should help employees understand their context, manage responsibilities, investigate problems, collaborate with colleagues and get work done without repeatedly navigating away from the page they are on.

The strongest differentiator is not the number of drawers. It is the continuity between them: the same property, resident, project, task or investigation context follows the user as they move from understanding, to analysis, to discussion, to action.

**Campus One should feel like one connected operating environment—not a set of applications that happen to share a navigation bar.**
