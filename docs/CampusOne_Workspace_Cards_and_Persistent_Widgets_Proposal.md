# Campus One — Workspace Cards & Persistent Widgets Proposal

## 1. Executive overview

Campus One already uses contextual drawers to give users access to deeper working environments without requiring them to leave the page they are viewing. Examples include Tools, Work, Context, Signals, Explore, Collaborate and Guide.

The addition of a **Page Visit Tracker** card at the bottom-left of the screen introduces a complementary interaction pattern: small, persistent, glanceable cards that expose useful information or lightweight functionality while a user works.

These cards should be treated as **ambient workspace widgets**. They should provide immediate awareness or quick access, stay out of the way when not needed, and expand only when the user wants more detail.

The distinction is important:

- **Drawers** provide complete, purpose-specific working environments.
- **Workspace cards** provide small amounts of timely information or lightweight functionality without opening another workspace.

The recommendation is to develop a deliberate Campus One capability called **Workspace Cards** or **Workspace Widgets**. The Page Visit Tracker becomes the first example of this pattern, not a one-off component.

The strongest initial additions are:

1. Active Scope
2. Data Freshness
3. Recently Changed
4. Comparison Tray
5. Quick Notes
6. Save & Sync Status

Other useful candidates include Live Activity, People Here, Quick Capture, Recently Viewed, Shortcuts, My Focus, Workflow Progress, Selection Summary and Connection Status.

The cards should be configurable by the user, with sensible defaults based on application, role, page and current context. They should not all be displayed at once. The workspace should remain compact and calm rather than becoming a second dashboard competing with the page itself.

---

## 2. Design principles

### 2.1 Glanceable first, expandable second

A card should communicate its most important information immediately. A user should not have to open it to understand the basic state. The expanded view can provide supporting details, controls or links to a full application workspace.

### 2.2 Context-aware by default

Cards should recognize the page, entity, reporting period, selected records and other context already established by the user. Avoid asking users to re-enter information that the current page already knows.

Examples:

- An Active Scope card on a property financial page should reflect the current portfolio, region, property and reporting-period scope.
- A Recently Changed card should prioritize relevant records and developments related to the current application or user's responsibilities.
- A Comparison Tray should retain selected entities as the user navigates between records.
- Quick Notes should make it easy to associate a note with the current property, resident, project or other record.

### 2.3 Keep cards distinct from drawers

Cards should not become miniature versions of the drawers. A card may summarize a signal, task or discussion, but the full investigation, task queue or conversation should open in the appropriate drawer or application workspace.

### 2.4 Surface meaningful information, not noise

A card should appear or display a badge only when it has something useful to communicate. Avoid persistent unread indicators that are not actionable, repeated notifications, or counts that users learn to ignore.

### 2.5 Support user control

Users should be able to choose which cards are visible, reorder them where appropriate, and select compact or expanded presentation. Role- and application-specific defaults should make the initial experience useful without requiring configuration.

### 2.6 Respect permissions and data boundaries

Cards must use the same authorization rules as the underlying application and record. A card must not reveal the existence or content of information the user is not authorized to see. This is particularly important for resident, guarantor, employee, financial and safety-related information.

### 2.7 Be responsive

On desktop, cards can occupy a compact workspace area near the bottom-left, complementing the existing Page Visit Tracker. On smaller screens, they should collapse into a compact widget launcher, stack into a manageable panel, or appear as a bottom sheet. Do not force a collection of desktop-sized cards onto a phone screen.

---

## 3. Highest-value workspace cards

## 3.1 Active Scope Card

**Priority: Very high**

### Purpose

Always show the user exactly what data scope they are working within.

This is particularly valuable in Campus Insights, where the same page may display information for one property, a region, selected properties or the entire portfolio. It is also useful in Campus Projects, Campus Capital, Campus Leasing and other applications where a page can operate over different sets of entities or reporting contexts.

### Example compact layout

```text
┌───────────────────────────────┐
│ Active Scope             Current│
│                               │
│ All Properties                │
│                               │
│ Reporting period  Fall 2027–28 │
│ Properties              42 of 42│
│ Scenario          Current Budget│
│                               │
│ Scope affects 8 page components│
│                         Change →│
└───────────────────────────────┘
```

### Useful capabilities

- Change property, region or portfolio scope.
- Change reporting period or academic year.
- Switch between actual, budget, forecast and scenario views where relevant.
- Show the number of entities included in the current scope.
- Warn when some entities are excluded or unavailable.
- Indicate whether scope was inherited from another page or explicitly selected.
- Explain which page components are affected by the current scope.
- Preserve user selections when moving between related pages, where the destination supports the same scope.

### Why it matters

Users can forget which filters, properties or reporting periods are active, particularly when navigating through multiple pages. This card makes the current operating context explicit and reduces the risk of interpreting a result against the wrong population or period.

### Design recommendation

Use a clear hierarchy: scope name first, then reporting period, entity count and scenario. Make the most important scope-changing control easy to reach. When a change will materially affect the displayed page, provide clear feedback that the page is being recalculated or refreshed.

The card should not silently change a page's data scope. Changes need to be explicit and reflected in all affected components.

---

## 3.2 Data Freshness Card

**Priority: Very high**

### Purpose

Tell the user how current the information on the page actually is.

Campus One may assemble information from multiple source systems and internal services, including Entrata and Campus One's own operational datasets. A single page may combine financial, leasing, maintenance and project information that refreshes on different schedules.

### Example compact layout

```text
┌───────────────────────────────┐
│ Data Status             Healthy│
│                               │
│ ↻ Last refreshed               │
│   Today at 10:42 AM             │
│                               │
│ Financial data          Current│
│ Leasing data            Current│
│ Maintenance data        Delayed│
│                               │
│ Maintenance feed last updated  │
│ 2 hours ago                    │
│                               │
│ View data status →             │
└───────────────────────────────┘
```

### Useful capabilities

- Show the last successful refresh timestamp.
- Show status for each source or dataset contributing to the current page.
- Identify delayed, failed, incomplete or unavailable feeds.
- Indicate whether information is live, cached, batch-refreshed or calculated.
- Show the last successful synchronization with an upstream system.
- Identify stale values or portions of a page that may be affected by a delay.
- Link to detailed source status, lineage or data-quality information.
- Explain whether a delay affects the entire page or only specific measures.

### Why it matters

Users should not have to guess whether a number is current. A delayed feed is not the same thing as a genuine business-performance issue. The card helps users distinguish data-pipeline conditions from operating conditions.

### Design recommendation

Show a concise overall state, but do not hide partial failures behind a generic green “Healthy” status. If one dataset is delayed, make that visible and identify which information is affected. Provide timestamps and clear descriptions rather than relying only on colors.

This card can also provide a natural place to communicate source-system and ingestion health without turning it into a duplicate of the Signals drawer.

---

## 3.3 Recently Changed Card

**Priority: Very high**

### Purpose

Show the user what has changed since they last visited or since a clearly defined reference point.

The existing Page Visit Tracker answers: **Where have I been?**

Recently Changed answers: **What has happened since I was last there?**

### Example compact layout

```text
┌───────────────────────────────┐
│ Recently Changed   Since last visit│
│                               │
│ Lakeside Apartments           │
│ Budget forecast updated       │
│ 12 minutes ago                │
│                               │
│ Riverside Commons             │
│ Maintenance status changed    │
│ 28 minutes ago                │
│                               │
│ University Village            │
│ New lease applications        │
│ 43 minutes ago                │
│                               │
│ View all changes →            │
└───────────────────────────────┘
```

### Useful capabilities

- Show records changed since the user's last visit to the relevant page or entity.
- Show meaningful changes within the current application, selected portfolio or user's area of responsibility.
- Identify what changed, when it changed and, where appropriate, who or what initiated the change.
- Link directly to the affected record or relevant section of the page.
- Filter changes by type, application, property, project or time window.
- Distinguish routine updates from changes that have been identified as material.
- Mark changes as reviewed or dismiss them from the user's personal view without altering the underlying business record.

### Mycroft integration

Recently Changed can complement Mycroft without duplicating the Signals drawer.

For example:

- A routine update might say that a budget forecast was revised.
- A Mycroft finding might say that the revision created a material forecast variance.

The card can show the ordinary update and visually distinguish a material finding, with a link to Signals for investigation.

### Design recommendation

Define the reference point clearly. “Since last visit” should mean the last time the user visited the relevant entity or page, not an ambiguous global timestamp. When a reliable last-visit timestamp is unavailable, use a clear alternative such as “Recent changes” or “Updated today.”

Do not surface every low-value database update. Prioritize user-relevant business changes and group repetitive changes where possible.

---

## 3.4 Comparison Tray

**Priority: Very high**

### Purpose

Allow users to collect entities while navigating around Campus One and compare them later.

Think of it as a temporary basket for properties, residents, projects, vendors or other entities, with the available entity types controlled by the current application and user permissions.

### Example compact layout

```text
┌───────────────────────────────┐
│ Compare                3 selected│
│                               │
│ Lakeside Apartments        [×]│
│ Riverside Commons          [×]│
│ University Village         [×]│
│                               │
│ Add entities as you browse     │
│                               │
│ Compare now →                 │
└───────────────────────────────┘
```

### Useful capabilities

- Add the current entity to the tray.
- Add entities from lists, search results, maps or record pages.
- Retain selections while the user navigates between pages.
- Remove individual entities or clear the tray.
- Show the number and type of selected entities.
- Warn when selected entities are not comparable for a particular analysis.
- Launch a comparison page, InsightCharts view or DataScope exploration.
- Save a comparison set for later reuse, subject to permissions and data-retention rules.

### Examples across Campus One

- Select three properties and compare financial performance.
- Select several construction projects and compare delivery progress.
- Select vendors and compare qualifications, contracts and performance.
- Select leasing cohorts and compare conversion.
- Select authorized resident-service records for an operational review.
- Select investment entities and compare performance indicators.

### Why it matters

Users often need to compare records that are not displayed together in the same list. The Comparison Tray makes it possible to browse different parts of an application, collect relevant entities and analyze them together later.

### Design recommendation

Keep the tray lightweight and persistent across navigation within the same application. Make the selected entity type obvious. Do not assume that every entity can be compared against every other entity. The destination comparison experience should validate compatible measures, time periods, units and definitions before rendering results.

The tray should integrate with DataScope and InsightCharts rather than implementing its own analytical engine.

---

## 3.5 Quick Notes Card

**Priority: High**

### Purpose

Give users a small, persistent scratchpad for thoughts, observations and reminders while they work.

This should be closer to a sticky note than a full document editor.

### Example compact layout

```text
┌───────────────────────────────┐
│ Quick Notes             Private│
│                               │
│ Check why Lakeside utility     │
│ expenses increased in         │
│ September. Ask Finance about  │
│ the latest invoice adjustment.│
│                               │
│ Saved automatically · Just now│
│                               │
│ [Attach to page] [Convert to task]│
│ [Share]                       │
└───────────────────────────────┘
```

### Useful capabilities

- Autosaving personal notes.
- Attaching a note to the current property, resident, project or other record.
- Converting a note into a task in the Work drawer.
- Turning a note into a comment in Collaborate.
- Sharing a note with colleagues.
- Associating notes with a page visit or investigation.
- Searching and reopening previous notes.
- Distinguishing private notes from shared or official record comments.

### Why it matters

Users regularly notice something while reviewing a page and need to remember to investigate it later. A persistent note helps them capture that thought immediately instead of opening another application or interrupting their workflow.

### Design recommendation

Clearly distinguish personal scratch notes from formal business comments, audit records and official communications. A private note should not automatically become part of an official record. When a user chooses to attach or share a note, make the destination and visibility explicit.

---

## 3.6 Save & Sync Status Card

**Priority: High**

### Purpose

Give users continuous reassurance that their work is being saved and synchronized.

This becomes increasingly useful as Campus One supports interactive forms, analytical configurations, drafts, comments, offline-capable workflows and multi-step processes.

### Example compact layout

```text
┌───────────────────────────────┐
│ ☁ All changes saved           │
│ Last synchronized 10:43:18 AM │
│                               │
│ Budget commentary       Saved │
│ Analysis configuration  Saved │
│ Offline changes          0 pending│
└───────────────────────────────┘
```

### Useful capabilities

- Clear save confirmation.
- Unsaved-change warnings.
- Offline edit queue status.
- Synchronization status and timestamp.
- Conflict notifications.
- Failed upload or attachment warnings.
- Retry synchronization where safe.
- Identification of which document, form or configuration remains unsaved.

### Why it matters

Users need confidence that their work will not be lost, especially when working on mobile devices or in locations with inconsistent connectivity.

### Design recommendation

Only report a successful save after the server or supported local persistence mechanism confirms it. Distinguish “saved locally” from “synchronized to Campus One” when offline operation is supported. Do not imply that a consequential action is complete merely because a draft or form was saved.

---

## 4. Additional workspace card candidates

These cards are more specialized, but several could become valuable as Campus One matures.

| Card | Purpose | Example |
|---|---|---|
| **Live Activity** | Show important changes occurring while the user is on the page. | A new application arrives, a work order changes status, or a project milestone is completed. |
| **People Here** | Show relevant colleagues currently viewing or working on the same item. | Sarah is reviewing the same budget; James is editing the project. |
| **Quick Capture** | Capture information without interrupting the workflow. | Add a photograph, voice note, issue, observation or follow-up. |
| **Recently Viewed** | Provide fast access to recently opened records, not just pages. | Return to the last five properties or residents. |
| **Shortcuts** | Provide user-configurable shortcuts to commonly used pages and actions. | Open month-end close, leasing dashboard or a frequently used report. |
| **My Focus** | Show the user's current priority or selected objective. | Complete month-end review; 4 of 7 steps completed. |
| **Workflow Progress** | Show progress through a multi-stage process. | Application review: 4 of 6 steps completed; waiting for guarantor documents. |
| **Selection Summary** | Show what the user has currently selected on the page. | 18 properties selected, 3 filters applied, 2 excluded. |
| **Connection Status** | Show application and service connectivity. | Entrata connection healthy; notification service unavailable. |
| **Recently Changed** | Highlight records changed since the user last visited. | 3 property budgets and 5 project milestones updated since the last visit. |

### 4.1 Live Activity

Live Activity is a real-time or near-real-time awareness card. It should show only changes that are useful to the current user and context. Examples include a work order moving to a new status, an application being received, a colleague completing a review or a project milestone changing.

It should complement, not replace, Signals. Activity reports that something happened; Signals identifies a change that may deserve attention because of its potential business significance.

### 4.2 People Here

People Here can show which colleagues are currently viewing, editing or collaborating on the same record or workspace. It may help users avoid duplicate work and coordinate handoffs.

Presence should be privacy-aware and configurable. Do not expose detailed activity or location information beyond what is necessary for collaboration. Editing indicators should be accurate and should not imply that a user is actively working when the session is merely open.

### 4.3 Quick Capture

Quick Capture can provide a small entry point for capturing a photograph, voice note, issue, observation, follow-up or other structured input. It is particularly relevant to Campus Living, Campus Crew, Campus Projects and Campus Safety.

The card should identify the record to which the capture will be attached and make the visibility and submission destination clear before the user submits it.

### 4.4 Recently Viewed

Recently Viewed provides quick access to records rather than page URLs. It can help users return to a property, resident, prospect, vendor or project even if the user has moved through several pages since then.

The card should respect access changes: a record that the user can no longer access should not remain openable merely because it appears in personal history.

### 4.5 Shortcuts

Shortcuts can expose frequently used pages, reports, tasks or actions. Defaults can be suggested based on role and observed usage, but users should control their own shortcuts. Avoid presenting too many choices or duplicating the global navigation.

### 4.6 My Focus

My Focus can let a user identify a current objective, such as completing a month-end review, resolving a priority exception or preparing a project milestone review. It can summarize progress and link to related Work tasks.

This should remain an optional productivity aid rather than a monitoring or performance-surveillance mechanism.

### 4.7 Workflow Progress

Workflow Progress is useful for multi-stage activities such as application review, resident move-in, vendor qualification, project approvals, onboarding and safety follow-up. It should show the current stage, completed steps, blockers and the next permitted action.

### 4.8 Selection Summary

Selection Summary can summarize the set of records currently selected in a page. This is especially useful for bulk operations and analysis. It can show selection count, filters, exclusions and whether the selected records are eligible for the intended action.

### 4.9 Connection Status

Connection Status can summarize application and integration availability. It should be distinct from Data Freshness: an upstream connection may be available even if its most recent data load is delayed, and a cached dataset may remain available even when an upstream service is temporarily unavailable.

---

## 5. Recommended bottom-of-screen workspace ecosystem

The Page Visit Tracker should become the first member of a small persistent workspace widget area. The following is an illustrative arrangement, not a requirement to show every card at once.

```text
┌───────────────────────────────────────────────────────────────┐
│ Campus One workspace widgets                                  │
│                                                               │
│ ┌───────────────────────────────────────────────────────────┐ │
│ │ Page Visits                                      Existing  │ │
│ │ Recently visited pages and navigation history.            │ │
│ │                                                           │ │
│ │ ◷ Property Financials                         2 min ago   │ │
│ │ ◷ Regional Overview                           18 min ago  │ │
│ └───────────────────────────────────────────────────────────┘ │
│                                                               │
│ ┌───────────────────────────┐ ┌─────────────────────────────┐ │
│ │ Active Scope              │ │ Save Status                 │ │
│ │ 42 properties             │ │ All changes saved           │ │
│ │ Fall 2027–28               │ │ All changes synchronized    │ │
│ └───────────────────────────┘ └─────────────────────────────┘ │
│                                                               │
│ ┌───────────────────────────┐ ┌─────────────────────────────┐ │
│ │ Compare                   │ │ Quick Notes                 │ │
│ │ 3 entities selected       │ │ 2 unfinished notes          │ │
│ └───────────────────────────┘ └─────────────────────────────┘ │
│                                                               │
│ ┌───────────────────────────────────────────────────────────┐ │
│ │ Recently Changed                                  2 new   │ │
│ │ 2 relevant records have changed since your last visit.    │ │
│ └───────────────────────────────────────────────────────────┘ │
└───────────────────────────────────────────────────────────────┘
```

### Recommended initial set

1. Page Visits — existing navigation history.
2. Active Scope — what information am I looking at?
3. Data Freshness — how current is the information?
4. Recently Changed — what has happened since I last visited?
5. Comparison Tray — what am I collecting to investigate?
6. Quick Notes — what do I need to remember?
7. Save & Sync Status — has my work been saved and synchronized?

The initial visible set should be smaller than this full list. Some cards, such as Save & Sync Status, may only need to appear when the page supports editable work or when a save/sync operation is in progress. Other cards may appear only when relevant data exists.

---

## 6. Relationship with the Campus One drawers

Workspace Cards should complement the contextual drawers rather than replicate them.

| Workspace card | Related drawer or experience | Relationship |
|---|---|---|
| Page Visits | Global navigation / page history | Provides a compact navigation history; can reopen a page. |
| Active Scope | Context / Explore | Summarizes and can change the current data scope. |
| Data Freshness | Signals / data-status details | Summarizes feed health and data currency; detailed diagnostics live elsewhere. |
| Recently Changed | Signals / Context | Shows relevant record changes; material findings can open Signals. |
| Comparison Tray | Explore / DataScope | Collects entities and hands them to a comparison or analysis workspace. |
| Quick Notes | Work / Collaborate | Captures a thought and can convert it into a task or shared comment. |
| Save & Sync Status | Work and page-level form workflows | Communicates persistence and synchronization state without replacing the workflow. |
| Live Activity | Signals / Collaborate | Shows events; discussion and investigation happen in the appropriate drawer. |
| People Here | Collaborate | Shows limited presence; full discussion and coordination occur in Collaborate. |
| Quick Capture | Work / Context | Starts a structured capture flow and attaches it to the current record. |
| Workflow Progress | Work / Tools | Shows a process summary; actual steps and actions remain in the workflow. |
| Shortcuts | Application navigation / Tools | Offers personal access points without replacing either. |

A useful rule is: **the card summarizes or starts; the drawer or page completes.**

---

## 7. Cross-application applicability

The same card framework can be reused across Campus One, with different defaults and contents depending on the application, user's role and current record.

| Application | Particularly useful cards | Examples |
|---|---|---|
| **Campus Insights** | Active Scope, Data Freshness, Recently Changed, Comparison Tray, Quick Notes, Save & Sync Status | Portfolio/reporting scope, source freshness, changed budgets, property comparisons, analyst notes. |
| **Campus Leasing** | Recently Changed, Quick Notes, Save & Sync Status, Workflow Progress, Recently Viewed | New applications, prospect follow-ups, tour notes, application-stage progress. |
| **Campus Living** | Recently Changed, Quick Capture, Workflow Progress, Recently Viewed, Save & Sync Status | Resident requests, maintenance observations, move-in/move-out progress. |
| **Campus Family** | Workflow Progress, Recently Viewed, Save & Sync Status | Guarantor document progress, authorized actions and outstanding steps. |
| **Campus Crew** | Live Activity, Quick Capture, Workflow Progress, Connection Status | Work-order updates, site photographs, inspection progress and field connectivity. |
| **Campus Connect** | Recently Changed, Quick Notes, People Here, Workflow Progress | University partner updates, coordination notes and agreement milestones. |
| **Campus Capital** | Active Scope, Data Freshness, Recently Changed, Comparison Tray, Save & Sync Status | Investment or portfolio scope, reporting freshness, changed financial reports and investment comparisons. |
| **Campus Projects** | Active Scope, Recently Changed, Comparison Tray, Quick Capture, Workflow Progress, People Here | Project portfolio, milestone changes, contractor comparisons, site observations and approvals. |
| **Campus Talent** | Workflow Progress, Recently Viewed, Quick Notes, Save & Sync Status | Onboarding or review progress, employee-related reminders and saved work. |
| **Campus Marketplace** | Recently Changed, Comparison Tray, Quick Notes, Connection Status | Provider updates, vendor comparisons, service notes and marketplace availability. |
| **Campus Safety** | Live Activity, Recently Changed, Quick Capture, Workflow Progress, Connection Status | Relevant incident updates, authorized observations, response and follow-up progress. |

Not every card belongs everywhere. For example, Active Scope is especially valuable on data-heavy pages, while Quick Capture may be more useful in field-oriented applications. Cards should appear where they support a real workflow, not merely to make the interface look consistent.

---

## 8. Mycroft, Winston, InsightCharts and DataScope integration

### 8.1 Mycroft

Mycroft can supply event and finding information for cards such as Recently Changed and Live Activity. The card should distinguish ordinary source changes from findings that Mycroft has assessed as meaningful.

Mycroft remains responsible for monitoring, detection, correlation, prioritization and finding lifecycle. The card is a lightweight presentation surface, not a new alert engine.

### 8.2 Winston

Winston can help users interpret a card or move from a summary into a useful next step. Examples:

- Explain why a data source is delayed.
- Summarize the changes since the last visit.
- Suggest a comparison based on the current scope.
- Turn a Quick Note into a draft task.
- Explain the implications of selected records before opening an analysis.

Winston should operate using authorized, typed capabilities and evidence-backed context. It should not infer access from a card being visible or bypass the permissions of the underlying application.

### 8.3 InsightCharts and DataScope

The Comparison Tray should hand selected entities to InsightCharts or DataScope. Active Scope should provide the relevant population and period. Recently Changed can link to a chart or analysis when the change is quantitative and analytically useful.

The card itself should not implement pivoting, segmentation, cohort analysis, forecasting or other analytical methods. Those belong in the governed DataScope experience.

### 8.4 Keep responsibilities clear

- Mycroft detects and prioritizes meaningful changes.
- InsightCharts provides interactive analytical and decision environments.
- DataScope provides the broader exploration experience, with pivot tables and other analytical tools.
- Winston explains, investigates and guides users through authorized next steps.
- Workspace Cards provide ambient awareness and quick entry points into these capabilities.

---

## 9. Functional and technical design recommendations

### 9.1 Shared card framework

Build Workspace Cards as a reusable UI framework rather than as unrelated page-specific widgets.

A shared card contract should support:

- Stable card identifier and version.
- Display name, icon and concise description.
- Supported application and page contexts.
- Eligibility rules based on role, permission and available data.
- Compact, expanded and hidden presentation states.
- Card-specific data loading and refresh policy.
- Loading, empty, stale, error and restricted states.
- Accessible labels and keyboard interactions.
- Optional quick actions.
- Navigation targets using public GUID/reference IDs rather than internal database keys.
- Telemetry for usage, performance and errors.

### 9.2 Context contract

A card should receive a standardized context object containing only what it needs, for example:

- Current application.
- Current page or route identifier.
- Current entity type and public reference identifier, when applicable.
- Active property, region or portfolio scope.
- Reporting period or date range.
- Current selection set, where relevant.
- User role and authorized capabilities.
- Relevant page state, such as whether a form is dirty or a workflow is in progress.

The context contract should not expose internal BIGINT database identifiers to the browser. Use public GUID or other approved external identifiers in client-facing routes and contracts.

### 9.3 Data retrieval and refresh

Cards have different freshness requirements. Do not force every card to poll at the same frequency.

- **Active Scope:** update when scope changes; refresh dependent counts or labels as needed.
- **Data Freshness:** update when ingestion or dataset-status events occur, with a modest fallback refresh.
- **Recently Changed:** refresh on relevant events and when the user returns to the page.
- **Comparison Tray:** update immediately on add/remove actions and persist according to user preferences.
- **Quick Notes:** save promptly with clear pending/saved states.
- **Save & Sync Status:** react to local save and synchronization lifecycle events.
- **Live Activity:** use an event-driven channel where appropriate; avoid excessive polling.

Use server-side authorization for every data request. The fact that a card is hidden or visible in the UI is not a security boundary.

### 9.4 Event-driven updates

Where appropriate, publish relevant domain events so cards can update without repeatedly querying entire datasets. Examples include:

- Data source refreshed or delayed.
- Record changed.
- Mycroft finding created, updated or resolved.
- Task assigned or completed.
- Comment or mention created.
- Comparison selection changed.
- Draft saved or synchronization failed.

Use established Campus One event patterns, idempotency and durable processing. Cards should tolerate duplicate, delayed or out-of-order notifications and should be able to recover by requesting the authoritative current state.

### 9.5 Persistence

Persist user preferences and appropriate workspace state:

- Which cards are enabled.
- Card order and compact/expanded preference.
- Comparison Tray contents, with expiry and permission revalidation.
- Personal Quick Notes and their explicit attachments or sharing state.
- Relevant visit timestamps used by Recently Changed.

Do not persist sensitive information in an unrestricted browser store. Apply the relevant retention, privacy and access policies to notes, comparison sets and history.

### 9.6 Accessibility and responsive interaction

- Every card must work with keyboard navigation.
- Provide accessible names for icon-only controls.
- Do not communicate status using color alone.
- Support screen readers for state changes such as saved, delayed or new activity.
- On mobile, consolidate cards into a compact launcher or stack with a clear open/close interaction.
- Avoid covering critical page controls or obscuring data.

### 9.7 Telemetry

Track whether cards are useful, not just whether they render.

Potential telemetry includes:

- Card impressions and opens.
- Expand/collapse actions.
- Quick actions initiated and completed.
- Navigation initiated from a card.
- Time to load and error rates.
- Dismissal or hide frequency.
- Repeated empty states.
- User customization patterns.

Use this information to remove or refine cards that create noise. Avoid collecting note contents or sensitive contextual information in analytics telemetry.

---

## 10. Presentation and interaction model

### 10.1 Three presentation states

Every card should support three general states:

1. **Compact:** A concise indicator, count or one-line summary.
2. **Expanded:** Additional information and a small number of relevant actions.
3. **Hidden:** Removed from the user's persistent workspace, while remaining available through workspace customization where appropriate.

Not every card needs all three states. For example, Save & Sync Status may appear only when there is an active save or synchronization state.

### 10.2 Card placement

The existing Page Visit Tracker at the bottom-left provides a natural starting location. Additional cards can appear beside it or in a small workspace area that expands when selected.

Avoid a design in which every card permanently occupies a large rectangle. Consider:

- A compact strip of card pills or icons that expand on click.
- A small number of visible cards with additional cards available through a workspace control.
- Automatic prominence for urgent or actively changing states, with user control over the underlying card set.

### 10.3 Avoid excessive badges

Badges should communicate meaningful states, such as new relevant changes, a genuine data delay or unsaved work. Do not show a badge simply because a card exists or has a nonzero historical count.

### 10.4 Do not interrupt the user's work

Cards should not steal focus, open automatically over important page content or repeatedly animate. Meaningful changes can be indicated subtly and expanded by the user.

---

## 11. Recommended implementation priorities

| Priority | Card | Main benefit | Suggested rollout |
|---:|---|---|---|
| 1 | **Active Scope** | Prevents confusion about what information is being viewed. | Begin with Campus Insights and other data-heavy pages. |
| 2 | **Data Freshness** | Builds confidence in the currency and provenance of displayed information. | Begin with pages combining multiple data sources. |
| 3 | **Recently Changed** | Helps users pick up where they left off and notice developments. | Start with properties, projects and other frequently revisited entities. |
| 4 | **Comparison Tray** | Enables cross-record analysis without interrupting navigation. | Start with property comparison and DataScope integration. |
| 5 | **Quick Notes** | Captures thoughts and follow-ups during work. | Start with private notes and explicit task conversion. |
| 6 | **Save & Sync Status** | Makes complex and mobile workflows more reassuring. | Add wherever editable, offline-capable or multi-step workflows exist. |
| 7 | **Live Activity** | Provides awareness of changes as they happen. | Add where event volume and user value justify it. |
| 8 | **People Here** | Helps coordinate simultaneous work. | Add after collaboration and presence semantics are established. |

The sequence is a suggested prioritization, not a strict dependency order. Save & Sync Status may need to be implemented earlier for any page that already supports drafts or offline changes. Comparison Tray could also move earlier if DataScope is being developed in parallel.

### Suggested first release

A pragmatic first release would include:

- Keep the existing Page Visit Tracker.
- Add Active Scope to Campus Insights and selected data-rich pages.
- Add Data Freshness to pages that combine multiple sources.
- Add Recently Changed for property and project contexts.
- Introduce the shared card framework, including compact/expanded/hidden states and user preferences.

The Comparison Tray and Quick Notes can follow once their persistence, permissions and destination workflows are defined.

---

## 12. Acceptance criteria

A Workspace Cards implementation should meet the following baseline requirements:

1. Cards render only when the user is authorized and the current application context supports them.
2. Each card has a clear purpose and does not duplicate an existing drawer's full functionality.
3. A card can present useful information in compact form without requiring expansion.
4. Loading, empty, stale, restricted and error states are clearly handled.
5. Card actions lead to valid, authorized destinations or complete a clearly bounded lightweight operation.
6. Context changes update the relevant cards without leaving stale values on screen.
7. Card refresh behavior is appropriate to the data's freshness requirements.
8. User preferences for visibility and presentation persist reliably.
9. Mobile layouts remain usable and do not obstruct essential page controls.
10. Accessibility requirements are met for keyboard, screen-reader and non-color status communication.
11. Telemetry measures utility and reliability without capturing sensitive user-entered content.
12. The framework supports adding new cards without rewriting page layouts or creating a separate interaction pattern for each application.

---

## 13. Final recommendation

Develop **Workspace Cards** as a deliberate Campus One interface capability, with the Page Visit Tracker as its first implementation.

The best initial combination is:

- **Page Visits:** Where have I been?
- **Recently Changed:** What has happened since?
- **Active Scope:** What am I currently looking at?
- **Data Freshness:** How current is this information?
- **Comparison Tray:** What am I collecting to investigate?
- **Quick Notes:** What do I need to remember?
- **Save & Sync Status:** Has my work been saved and synchronized?

These cards provide context, awareness and lightweight productivity support without adding another navigation layer. The drawers remain the places where users go to do more; the cards are where Campus One quietly keeps them informed.

The overall design principle is:

> **Drawers are where users go to do more. Workspace Cards are how Campus One keeps them informed while they work.**
