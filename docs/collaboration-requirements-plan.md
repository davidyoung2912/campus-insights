# Collaboration plan: from shared screens to a company that works in one place

| Phase | Scope | Size | Status |
|---|---|---|---|
| C0 | People in the demo, who is responsible for what, exception owners, fixes to sharing and notices | M | proposed |
| C1 | My work: one inbox, attention rules, response targets, cover while away, baseline measures | L | proposed |
| C2 | One conversation system on every record and chart, with live updates | L | proposed |
| C3 | Cases, blockers, ask about a number | L | proposed |
| C4 | Rooms, announcements and the site team's day | L | proposed |
| C5 | Early warning: horizon, knock-on alerts, heads-ups, projected exceptions | L | proposed |
| C6 | Incident command and resident notices | L | proposed |
| C7 | Operating cycles and write-once commentary | L | proposed |
| C8 | Meetings that carry themselves, decisions, committees, approvals that do not stall | M | proposed |
| C9 | Shared workspaces with universities, vendors and owners | L | proposed |
| C10 | Handover, knowledge, Winston as coordinator, collaboration health | M | proposed |

Date: 2026-12-08, second round. Everything stays synthetic and standalone: no email, text message or outside service. Nothing here is built. Pain points and benefits are design assumptions about a fictional operator, to be validated with real users before any claim of value.

**What the second round changed.** It reads this plan against `docs/industry-expansion-plan.md` (32 more domains, written E1 to E32 below). Phases are renumbered from C2 on. Two first-round positions are reversed and need your agreement (section 11, decisions 3 and 8): there is now a place for open discussion (rooms), and outside parties can take part in a walled-off space.

## 1. Summary

The app already has many collaboration features. What it lacks is a model of how work moves between roles, and a single way to talk about it.

Six things are missing:

1. **Nobody is named.** An exception has no owner. Alerts go to everyone holding a role.
2. **Talk is scattered and thin.** Action comments, note replies and action questions are three separate systems. Most records have none.
3. **A problem has no home**, and an emergency has even less of one.
4. **The calendar is in people's heads.** Close, packs, turn season and the 24 new domains are chains of dependent steps.
5. **Warnings arrive late and in one lane.**
6. **The conversation stops at the company wall**, although universities, vendors and owners are part of the work.

Six rules the product should keep:

| Rule | Meaning |
|---|---|
| Every open item has one owner and a date | A person, with a named backup |
| Talk lives on the thing it is about | Every record and chart can be discussed; nothing important sits in a side channel |
| One thread for one problem | Evidence, questions, tasks, decisions and result travel together |
| The company calendar drives the work | The app asks for the next step |
| Tell the people downstream early | With the reason |
| Interrupt only when someone must act | Everything else waits to be read |

**If only three things are built:** ownership (C0), the single inbox (C1) and one conversation system (C2). **For the strongest demonstration:** add incident command (C6): several roles, live, around one event.

## 2. What the code does today

### 2.1 Already built (reuse, do not rebuild)

Action kinds, helpers, watchers, checklist, mentions, escalation, history; hand-offs with accept or return; questions on an action; team queues; measured results at 30 and 90 days; approvals inbox; send a page; notes with replies and resolve; shared views and collections; team page and weekly review; meeting packs, meeting mode and minutes; decision register; follows and since your last visit; frozen snapshots; scheduled report delivery; exception rules with in-app notices; Winston briefing and proposals.

See `docs/data-and-review-expansion-plan.md` for what has and has not been run.

### 2.2 Gaps, checked in the code

| # | Finding | Where | Friction it causes |
|---|---|---|---|
| G1 | An exception has no owner, no acknowledgement and no response date. Updating one changes status and a note only. | `db/01-schema.sql:740`, `Contracts/ActionContracts.cs:25` | "I thought you had it" |
| G2 | Escalation notifies every regional manager and COO in scope. Nothing records that anyone picked it up. | `Domain/CollaborationRules.cs:21`, `Data/CollaborationStore.cs:195` | Escalations are broadcast, not handed over |
| G3 | A shared page carries the path only. Property, term and filters are lost, and query strings are refused. | `src/shared/share/ShareButton.tsx:17`, `CollaborationRules.cs:31` | "Which property did you mean?" |
| G4 | The recipient list is everyone in the same access domain, whether or not they can see the page or property. | `Data/CollaborationStore.cs:239` | Links that open to nothing; the sender never knows |
| G5 | A question must belong to an action. There is no way to ask about a figure. | `db/01-schema.sql:2060` | Questions move to side channels and answers are lost |
| G6 | Notes can anchor to a metric and month, but the note panel appears only on property, team, tool and report screens. | `shared/notes/ui/NotesPanel.tsx` and its four callers | The explanation is not where the number is |
| G7 | Blocked is a status with no "on what" or "on whom". | `Domain/Lifecycle.cs` | The blocker's owner does not know they are one |
| G8 | A meeting has an owner but no attendees. Agenda ticks are lost on leaving. An action captured in a meeting gets no owner and no date. | `db/01-schema.sql:852`, `MeetingMode.tsx:29`, `:36` | Meetings restart from nothing each time |
| G9 | Variance explanations and close tasks are separate review records, used by no report, meeting or pack. | `Domain/ReviewCatalog.cs:136-137` | The same story is written again at each level |
| G10 | A playbook is a shared code on separate actions, built in the browser. It has no owner or progress view. | `features/work/logic/playbook.ts` | No one runs the rollout |
| G11 | The demo has one property manager (E-001) and one regional manager (East). Facilities covers four properties. | `db/seed/01-synthetic-seed.sql:880-884` | Most scenario journeys (for example W-004, C-003) cannot be walked between people |

G11 matters most for the demo: collaboration features look empty without people to collaborate with.

### 2.3 Gaps found in the second round

| # | Finding | Where | Friction it causes |
|---|---|---|---|
| G12 | Three conversation stores (action comments, note replies, action questions). Comments are flat. Exceptions, review records, decisions and projects have no thread. | `db/01-schema.sql:772`, `:2060`, `:2234`, `:2192` | The discussion happens somewhere else |
| G13 | A note reply or mention opens the team page, not the note. | `src/shared/notifications/notificationLink.ts:32-33` | People hunt for what was said |
| G14 | Alerts refresh every five minutes or on focus. No live update, push or app badge. | `src/shared/notifications/refresh.ts:2` | Two people can work the same item without knowing |
| G15 | A notification has no priority, thread or "action needed" marker. | `db/01-schema.sql:722-727` | Everything looks equally urgent |
| G16 | A note can anchor only to a property, metric, month or report. | `db/01-schema.sql:822-824` | A chart point, unit, vendor or deal cannot be discussed |
| G17 | The only broadcast is a platform service notice, with no acknowledgement. | `db/01-schema.sql:1044` | A policy or rule change cannot be shown to have reached site teams |
| G18 | Access domains for investors and university partners exist, but there is no space shared with them. | `Domain/AccessRules.cs:10`, `db/seed/01-synthetic-seed.sql:856-862` | Outside questions and evidence arrive by some other route |

## 3. Where the friction is

The cross-role journeys below come from the scenario catalogue (section 6) and the persona cadences. They are the test of the design.

| Rhythm | Typical friction | Roles | Answered by |
|---|---|---|---|
| Daily | Finding what needs me across Work, Alerts, approvals, team queue and notes | All | C1 |
| Daily | An exception that several people see and nobody takes | Property, regional, facilities | C0 |
| Daily | A repair waits on a purchase order that waits on a budget answer | Facilities, procurement, finance | C3 blockers |
| Weekly | Leasing finds a slow funnel; the property team hears days later (SCN-001) | Analyst, leasing, regional, property | C3 cases, C5 |
| Weekly | Late turns threaten signed move-ins; leasing keeps selling those beds (SCN-004) | Facilities, property, leasing, COO | C5 knock-on |
| Monthly | Chasing close tasks and variance explanations | Finance, property, regional, asset | C7 |
| Monthly | Green occupancy, red NOI: nobody owns the joint view (SCN-002) | Asset, finance, procurement, facilities | C3 |
| Quarterly | Partner and investor packs assembled by asking each team (SCN-007) | Partnership, development, finance, legal | C7 |
| Quarterly | A project slip surprises leasing and the partner (SCN-008) | Development, leasing, partnership | C5 |
| Seasonal | Turn season, renewal campaign and budget season each start from memory | Most | C7 |
| Any time | Someone is away or changes role and their work stalls | All | C1 cover, C10 handover |
| Daily | What leasing promised, maintenance never heard | Leasing, facilities, property | C4 day book |
| Any time | A storm, leak or outage run from phone calls | COO, facilities, property, legal | C6 |
| Any time | Head office changes a rule or fee and cannot tell who has seen it | Legal, regional, property | C4 announcements |
| Weekly | A vendor's date, a university's question or an owner's query is retyped by someone | Facilities, partnership, investor reporting | C9 |

## 4. Functional requirements

Priority: **M** must, **S** should, **C** could. Every item obeys the existing rules: server-side authorization, scope applied in SQL, public IDs only, audit on every change, in-app delivery only, WCAG 2.2 AA, phone first.

### 4.1 Responsibility and routing (RSP)

A **responsibility map** says who answers for a duty at a place: duty (leasing, renewals, turns, maintenance, collections, vendor, utilities, close, safety, data, partner, project), scope (property, region or organization), primary and backup.

| ID | P | Requirement | Accepted when |
|---|---|---|---|
| RSP-01 | M | Keep the responsibility map, managed by regional managers, the COO and the access administrator within their scope | Only people who can already see the scope can be named; changes are audited and effective-dated |
| RSP-02 | M | Show "Who handles this" on property, exception, case and review pages | One tap shows primary and backup by duty, with Ask and Assign |
| RSP-03 | M | Every exception gets an owner when raised, from the map | No open exception is ownerless; a duty with no one named raises a visible gap to the map's manager |
| RSP-04 | M | Owner can acknowledge, reassign with a reason, or say "not mine" | "Not mine" returns it to the next person up and is counted |
| RSP-05 | M | Response targets by severity (starting values, untuned: critical 4 working hours, high 1 day, medium 3 days) | A missed target moves to the backup, then to the primary's regional manager, one named person at a time |
| RSP-06 | M | Exception notices go to the owner (action needed) and others (for information), shown differently | A person can tell in one glance whether they are expected to act |
| RSP-07 | S | A coverage screen lists duties with no primary or backup | Gaps are visible before an exception finds them |

Responsibility never grants access. It only chooses among people who already have it.

### 4.2 My work: one inbox (MYW)

One screen replaces hunting across five. It opens from the bell and sits first on Home.

| ID | P | Requirement | Accepted when |
|---|---|---|---|
| MYW-01 | M | Four lanes: **Needs me**, **Waiting on others**, **Coming up**, **For information** | Actions, exceptions, approvals, questions, hand-offs, mentions, cycle steps and escalations each land in exactly one lane |
| MYW-02 | M | Order "Needs me" by due date, severity and how many items are waiting on it | The sort reason is shown on each row |
| MYW-03 | M | Act from the row: acknowledge, answer, approve, return, snooze to a date, hand off | The common step needs no second page |
| MYW-04 | M | "Waiting on others" shows who has it, since when, and a Remind button | A reminder is limited to once a day per item |
| MYW-05 | M | Cover while away: dates and a cover person who already has the access, or an existing access delegation | New work routes to cover with a label; it returns afterwards with a summary |
| MYW-06 | S | Preferences: which "for information" kinds arrive, as they happen or as a daily summary | Items that need action cannot be muted |
| MYW-07 | S | Daily and Monday summaries built from the same lanes | Fixed rules over the person's own scope; no invented text |
| MYW-08 | C | Bulk acknowledge and mark read | Approvals are never bulk |

### 4.3 Cases: one thread for one problem (CAS)

A **case** is a problem that needs more than one role. It holds exceptions, actions, questions, notes, decisions, snapshots and the measured result.

| ID | P | Requirement | Accepted when |
|---|---|---|---|
| CAS-01 | M | Open a case from an exception, a figure, a heads-up or from scratch | The source item and its property or project come with it |
| CAS-02 | M | One case lead, plus participants by role (contribute or follow) | Lead can be handed over with accept or return |
| CAS-03 | M | Stages: spotted, diagnosing, deciding, doing, checking, closed | Moving to deciding needs a stated cause or "unknown"; closing needs an outcome |
| CAS-04 | M | A "where this stands" line, whose turn it is, and the next date, at the top | A newcomer understands the case without reading the history |
| CAS-05 | M | One timeline of everything linked | Filterable by kind |
| CAS-06 | M | Each linked item keeps its own access rules | A reader sees only what they could already see, and is told how many items are hidden |
| CAS-07 | S | Case templates for recurring patterns (slow funnel, late turns, expense overrun, renewal slide, utility spike, obligation at risk, project overrun) | Template proposes roles, first questions, tasks and the measure to watch; the lead edits before creating |
| CAS-08 | S | Money at stake, with its basis stated | Taken from the exception or typed with a note; never added across currencies |
| CAS-09 | C | Roll-out: one case run across several properties with a progress grid (replaces the playbook code) | One owner sees each property's state and result |

### 4.4 Blockers (BLK)

| ID | P | Requirement | Accepted when |
|---|---|---|---|
| BLK-01 | M | Blocked needs a reason: another action, an approval, a person's answer, a vendor, a data feed, or other with text | The blocker is a link where one exists |
| BLK-02 | M | The person blocking is told, and sees it in "Needs me" with who is waiting | Their row shows the downstream due date |
| BLK-03 | M | Clearing the blocker tells the blocked owner | Status returns to in progress only when they say so |
| BLK-04 | S | A case shows its blocker chain | The first thing to unstick is marked |

### 4.5 Ask and share in context (ASK)

| ID | P | Requirement | Accepted when |
|---|---|---|---|
| ASK-01 | M | "Ask about this" on KPI cards, table rows and review rows | The question stores metric, property and period (codes and public IDs, no free-form query) |
| ASK-02 | M | It is routed to the responsible person for that duty, who can be changed | Only people able to see the anchor are offered |
| ASK-03 | M | The answer stays on the figure, dated | Others viewing the same figure see "explained" and can read it before asking again |
| ASK-04 | M | Send this page carries property, term and date from an allow-list of filter names | Anything else is refused; the route still carries no data |
| ASK-05 | M | The people list says who can see what is being sent | The sender is warned before sending to someone who cannot |
| ASK-06 | S | Send to several people or a duty, with "please respond by" | Becomes a tracked request, not just an alert |
| ASK-07 | S | Notes panel on KPI, finance and review pages | Uses the existing metric and month anchors |

Deliberately not proposed: private direct messages, online status or video. Every message hangs off a record or a room (4.15), so it can be found, scoped and audited.

### 4.6 Early warning (EWS)

**Horizon**

| ID | P | Requirement | Accepted when |
|---|---|---|---|
| EWS-01 | M | One forward view of the next 14, 30 and 90 days: move-ins and move-outs, turns, renewals window, contract and certificate expiry, obligations, milestones and gates, close and pack dates, debt maturity, policy renewal | Each person sees their scope only; builds on the dates calendar |
| EWS-02 | M | Each dated item shows readiness: on track, no owner, no activity, at risk | The rule behind each label is shown |
| EWS-03 | S | A load view: weeks where one team has too much falling due | Counts of items, not judgements about people |

**Knock-on alerts.** A fixed, versioned catalogue: when this happens in one lane, tell these roles, with this context and this suggested step.

| Trigger | Who also needs to know | Why |
|---|---|---|
| Turn at risk on a bed with a signed lease | Leasing, property, regional | Resident promise; stop assigning the unit |
| Project milestone slips | Leasing, partnership, asset, finance | Beds, obligations and cash timing move |
| Rate change approved or concession started | Marketing, finance, property | Campaign message and forecast change |
| Leasing pace forecast moves materially | Finance, asset, marketing, facilities | Revenue, spend and turn volume |
| Vendor certificate lapses or contract ends | Facilities, property | Open work orders may need another vendor |
| Utility or repair cost runs over | Finance, asset, facilities | NOI exposure before month end |
| Vacant position at a property with slow lead response | Regional, leasing | Likely cause of a funnel problem (SCN-001) |
| New competing supply or enrolment fall | Asset, leasing, executive | Reprice and reforecast early |
| Data feed stale | Owners of open cases and due packs that read it | Do not decide or publish on it |
| Obligation evidence missing near due date | Partnership, development, legal | SCN-007 |

| ID | P | Requirement | Accepted when |
|---|---|---|---|
| EWS-04 | M | Run the catalogue with the hourly job; one alert per trigger, subject and period | Reruns never duplicate; a person gets a summary past a cap |
| EWS-05 | M | An alert states what happened, where, why it reaches this person, and what they might do | Wording says "may affect", never claims cause |
| EWS-06 | M | A receiver can mark it useful, not relevant, or open a case | Not-relevant rates per rule are shown to the rule's manager |

**Heads-ups and projections**

| ID | P | Requirement | Accepted when |
|---|---|---|---|
| EWS-07 | M | Anyone can raise a heads-up: concern, property or project, expected date, how likely, help needed | Lighter than an exception; takes under a minute on a phone |
| EWS-08 | M | On its date it is closed as happened, prevented or did not happen | Used to learn, never to score the person who raised it |
| EWS-09 | S | Projected exceptions from projections that already exist (sell-out, turn readiness, forecast baselines, budget committed) | Raised only with a stated lead time and basis; labelled projected; no projection means no alert |

### 4.7 Operating cycles (CYC)

A **cycle** is a template of steps with a role or duty, a due day relative to the period, dependencies and the evidence that completes each step.

| Cycle | Rhythm | Chain |
|---|---|---|
| Month close and business review | Monthly | Data current → close tasks → property commentary → regional review → finance lock → asset view → review meeting |
| Leasing and renewal review | Weekly in season | Pace refresh → property update → regional exceptions → decisions |
| Asset, investor and partner pack | Quarterly | Locked month → commentary → snapshot → draft pack → second-person approval → delivery |
| Budget build and reforecast | Annual, quarterly | Assumptions → property submit → regional review → finance approve |
| Turn season | Seasonal | Move-out list → vendor capacity → orders → turns → inspections → move-in sign-off |
| Renewal campaign | Seasonal | Pricing proposal → approval → offers → follow-up → review |

| ID | P | Requirement | Accepted when |
|---|---|---|---|
| CYC-01 | M | Start a cycle for a period; owners come from the responsibility map | Every step has a person and a date; gaps are listed at the start |
| CYC-02 | M | A step opens when what it depends on is done | Its owner is told then, not before |
| CYC-03 | M | Steps complete from existing records where possible (close task, explanation, budget status, report approval, snapshot, gate) | Nobody ticks a box for work the app can already see |
| CYC-04 | M | A progress board by property and step | Shows what is late, who has it and what it holds up |
| CYC-05 | M | A late step shows the effect on the cycle's end date | Stated as a rule over dependencies, not a prediction |
| CYC-06 | S | Retrospective: time per step against the last cycle | By step, never ranked by person |
| CYC-07 | S | Managers can change due days and add steps to a template | A running cycle keeps its own copy |

### 4.8 Write once, read everywhere (COM)

| ID | P | Requirement | Accepted when |
|---|---|---|---|
| COM-01 | M | A commentary block per property, period and subject: what happened, why, what we are doing, help needed | Material variances require one (existing materiality rule) |
| COM-02 | M | Draft, submitted, reviewed, locked; the reviewer is not the author | A reviewer can return it with a question |
| COM-03 | M | Regional and portfolio views show the blocks beneath them, with their own summary above | No copy and paste; each block shows its author and state |
| COM-04 | M | Reports, meeting pre-reads and packs include locked blocks | An outward pack takes only blocks chosen for it and still needs approval |
| COM-05 | M | If a figure changes after review, the block is flagged | Shows the figure then and now |
| COM-06 | S | Last period's block is shown beside the new one with its promised steps | "Did we do it?" is answered in place |
| COM-07 | C | Winston drafts from the figures and linked actions | Labelled draft; a person edits and submits |

Access follows the property and the metric's permission. A summary written above restricted detail can leak it, so the writer is shown who will read it.

### 4.9 Meetings (MTG)

| ID | P | Requirement | Accepted when |
|---|---|---|---|
| MTG-01 | M | Attendees and a facilitator | Attendees see the pack; each sees figures with their own access |
| MTG-02 | M | Suggested agenda from open cases, escalations, overdue items, changes since last time and decisions due | The facilitator accepts, drops or reorders |
| MTG-03 | M | Anyone invited can add a topic or update beforehand | A pre-read is ready the day before |
| MTG-04 | M | Unfinished topics and open actions carry over | The next meeting starts with them |
| MTG-05 | M | A captured action needs an owner and a date; agenda state is saved | Fixes G8 |
| MTG-06 | S | Minutes go to attendees' inbox; those absent see what affects them | Kept in the app |

### 4.10 Decisions and approvals (DEC)

| ID | P | Requirement | Accepted when |
|---|---|---|---|
| DEC-01 | M | A decision request: question, options, recommendation, who decides, who is consulted, needed by | Consulted people give a view and cannot block silently |
| DEC-02 | M | The record keeps options, views, choice and reason | Needs a public ID on `app.Decision`, which it lacks today |
| DEC-03 | M | Approvals show age, due date and what waits on them | All kinds in one list, including review requests |
| DEC-04 | M | "Return with a question" besides approve and reject | The request keeps its history and place |
| DEC-05 | S | A cover approver who already holds the permission | Second-person rules still apply to the cover |
| DEC-06 | S | A review date on a decision: did it do what was expected | Shows the measure then and now, described, not credited |

### 4.11 Handover and memory (MEM)

| ID | P | Requirement | Accepted when |
|---|---|---|---|
| MEM-01 | S | Handover pack for a property or duty: open cases and actions, promises, coming dates, recent decisions, key notes | New owner accepts; responsibilities move in one step |
| MEM-02 | S | "Seen before" on a case: closed cases with the same type, with what was done and the observed change | Only cases the reader can see |
| MEM-03 | C | Save a closed case as a template | Reviewed by a manager before others can use it |

### 4.12 Winston (WIN)

Read-only tools and confirm-first proposals, as today. No free-text queries, no sending on its own.

| ID | P | Requirement |
|---|---|---|
| WIN-01 | S | "What is waiting on me" and "what am I waiting for" from the inbox |
| WIN-02 | S | "Catch me up on this case" from its timeline, with each statement linked to an item |
| WIN-03 | C | Draft a hand-off note, question, agenda or commentary for the person to edit |

### 4.13 Conversations (CNV)

One conversation system on every record: exception, action, case, review row, figure, chart point, decision, project, deal, incident and cycle step. It replaces the three stores in G12.

| ID | P | Requirement | Accepted when |
|---|---|---|---|
| CNV-01 | M | The same thread panel on every record, with replies one level deep | Existing comments, replies and questions are carried over with author and date |
| CNV-02 | M | Message types: comment, question, update, concern, decision, hand-over | A question has a person and a date and stays open until marked answered |
| CNV-03 | M | Mention a person, a duty ("turns at C-003") or a role in scope, from inside the text | Only people who can see the record are offered; a duty resolves through the map |
| CNV-04 | M | Quick replies that mean something: seen, on it, done, agree, disagree | No free emoji; "on it" can take ownership if the person confirms |
| CNV-05 | M | Turn a message into an action, blocker, heads-up or decision request | The new record links back to the message |
| CNV-06 | M | A pinned "where this stands" line and an unread marker | Opening a thread lands on the first unread message |
| CNV-07 | M | Edit and withdraw keep history | A withdrawn message shows as withdrawn |
| CNV-08 | S | Draft kept in memory while moving around the app | Nothing typed is written to device storage |
| CNV-09 | S | Condition and reason codes alongside text on sensitive records (E21, E22) | Free text is off for those two |

### 4.14 Chart conversations (CHT)

| ID | P | Requirement | Accepted when |
|---|---|---|---|
| CHT-01 | M | Tap a point, bar or cell and say something about it | A marker appears on that mark for everyone who can see the data, in every view that draws the same series and period |
| CHT-02 | M | Send a chart as it is on screen: view, filters, highlight | The receiver sees their own scope, and is told when it differs |
| CHT-03 | S | Choose live or frozen when sending | Frozen uses an existing snapshot with its date shown |
| CHT-04 | S | Explanations as footnotes in presentation mode, meetings and packs | Only locked or chosen notes leave the app |
| CHT-05 | C | Compare two people's views side by side in a thread | Both rendered under the reader's access |

Markers need a stable mark key (series, category, period) in every chart form, including the 16 new ones. Decide that key before V0 of the industry plan builds them.

### 4.15 Rooms (ROM)

A **room** is a standing record for a place or a team: each property, each region, each duty, each project, each deal. It has threads, not a single scrolling chat.

| ID | P | Requirement | Accepted when |
|---|---|---|---|
| ROM-01 | M | Membership follows access and the responsibility map | Nobody is added by hand into data they cannot see; leaving a role leaves the room |
| ROM-02 | M | Start a thread with a title and type | Untitled posts are not possible |
| ROM-03 | M | The room's front page: who is responsible, open cases, incidents, coming dates, pinned notes | Useful before anyone posts |
| ROM-04 | S | Ask the network: a duty room across properties ("has anyone fixed this boiler fault?") | The answer can be saved to knowledge (4.22) |
| ROM-05 | S | Archive with a project or deal | Read-only, still searchable under the same access |

### 4.16 Live and safe together (LIV)

| ID | P | Requirement | Accepted when |
|---|---|---|---|
| LIV-01 | M | The server signals that something changed and the page refetches | The signal carries a kind and public ID only, never content; polling remains as fallback |
| LIV-02 | M | The access token goes in a header, never in the address | A streamed request, not a connection that needs the token in a query string |
| LIV-03 | M | Saving over a newer change is refused and shows what changed | Applies to records, commentary and approvals |
| LIV-04 | S | "Also here now" on an open record, incident or meeting | Shown only while both are on it; never stored, no last-seen |

### 4.17 Attention (ATT)

| ID | P | Requirement | Accepted when |
|---|---|---|---|
| ATT-01 | M | Three levels: act now, act by a date, for information | Only the first interrupts; each notice says why it reached this person |
| ATT-02 | M | One entry per thread, updated, not one per message | Opens at the exact message (fixes G13, G15) |
| ATT-03 | M | Mute a thread or room; quiet hours | An emergency (4.20) overrides both and says so |
| ATT-04 | S | App icon count where the browser supports it | Counts items needing action only |
| ATT-05 | S | A weekly "what you were sent" view with a turn-off beside each kind | Items needing action cannot be turned off |

### 4.18 Announcements (BRD)

| ID | P | Requirement | Accepted when |
|---|---|---|---|
| BRD-01 | M | Announce to roles and places, with an effective date and expiry | Needs a permission; a second person approves anything company-wide |
| BRD-02 | M | "Read and confirm" where it matters | The sender sees coverage by property; reminders go to those outstanding |
| BRD-03 | M | Questions on an announcement are public to its audience | Answered once |
| BRD-04 | S | Raised from a source: rule change (E15), fee change (E17), rate change, new playbook | The announcement links to the record |
| BRD-05 | C | A short check question for safety and compliance items | Results by property, not by person |

### 4.19 The site team's day (DAY)

| ID | P | Requirement | Accepted when |
|---|---|---|---|
| DAY-01 | M | A morning board per property, built from records: arrivals, tours, urgent work, deadlines, who is covering | Nothing is typed to produce it |
| DAY-02 | M | A day book: short entries with a type and unit, which can be passed to another duty | "Told maintenance" is a link they must acknowledge |
| DAY-03 | M | Promises to residents, recorded with a unit code, owner and date | Appears for whoever must keep it; no names |
| DAY-04 | S | End-of-day hand-over to the next person or after-hours cover | Receiver acknowledges |
| DAY-05 | S | Recurring checklists (opening, closing, weekly walk) | Missed items show on the morning board |

### 4.20 Incident command (INC)

For storms, leaks, outages, security events and anything else urgent (E13, E16, E23, E24).

| ID | P | Requirement | Accepted when |
|---|---|---|---|
| INC-01 | M | Declare an incident with type, severity and properties | Opens an incident room, pulls in the responsible people and starts the playbook |
| INC-02 | M | Named roles: lead, operations, communications, records | Hand-over of a role is accepted |
| INC-03 | M | Situation reports on a set rhythm: what we know, what we are doing, what we need, next update | A late report is flagged to the lead |
| INC-04 | M | A task board and a timestamped log | The log cannot be edited, only added to |
| INC-05 | M | "Are you reachable and safe to work" check for staff on duty | Acknowledgement only; no location |
| INC-06 | S | One status line shown to everyone whose work the incident touches | Open actions, move-ins and tours at that property show it |
| INC-07 | S | After-action review | Produces actions and a playbook change |

The app is not an alarm system and says so on the screen: emergency services and real alerting are outside it.

### 4.21 Resident and family notices (RES)

Residents do not sign in. This is drafting, approving and recording, with sending simulated.

| ID | P | Requirement | Accepted when |
|---|---|---|---|
| RES-01 | M | Templates for entry, outage, move-in, deposit statement, renewal and incident notices | Required parts cannot be removed |
| RES-02 | M | Audience by property, building, unit or lease status | Never by any personal characteristic |
| RES-03 | M | Draft, approve, mark as sent | Labelled "recorded, not sent" |
| RES-04 | S | Family contact only where a consent flag exists | Default is none |
| RES-05 | S | Questions received back are logged as resident requests (E18) | Topic code, no message text |

### 4.22 Knowledge (KNW)

| ID | P | Requirement | Accepted when |
|---|---|---|---|
| KNW-01 | S | Save an answer as "how we do this" | Has an owner and a review date; stale ones are flagged |
| KNW-02 | S | While asking, show answers already given | Filtered by the asker's access |
| KNW-03 | S | Search conversations, decisions and announcements | Same scope rules as the records |
| KNW-04 | C | Attach a page to a playbook step | Read at the moment of need |

### 4.23 Outside parties (EXT)

A **shared workspace** holds only what someone deliberately publishes into it. Synthetic sign-ins: a university housing office, a vendor, an owner.

| Party | Can see | Can do |
|---|---|---|
| University partner | Published obligations, approved packs, joint dates, issues | Raise an issue, comment, attach an evidence reference, confirm a date |
| Vendor | Work and orders assigned to them: unit code, category, priority, dates | Accept, give a date, ask, mark done with a code, show a certificate reference |
| Owner or investor | Approved reports and snapshots, management results (E12) | Ask a question, acknowledge, decide where the agreement gives them a decision |

| ID | P | Requirement | Accepted when |
|---|---|---|---|
| EXT-01 | M | Publish is an explicit step with a preview "as they will see it" | Nothing is shared by default; withdrawing is possible and logged |
| EXT-02 | M | Internal and shared threads are separate and look different, by label as well as colour | A message can never move from internal to shared; it is rewritten |
| EXT-03 | M | Outside accounts live in their own access domain with their own endpoints | The existing domain trigger and a gate test prove no internal route is reachable |
| EXT-04 | M | Time-limited access, reviewed with the access review | Expires on its own |
| EXT-05 | S | Response targets both ways | Our late replies show as well as theirs |

Residents and guarantors are not outside users here.

### 4.24 Winston as coordinator (WIN, continued)

| ID | P | Requirement |
|---|---|---|
| WIN-04 | S | "Who should know about this?" from the responsibility map and knock-on catalogue, with the reason |
| WIN-05 | S | Draft a situation report, announcement or resident notice from the record's figures and tasks |
| WIN-06 | C | Summarise a thread, each sentence linked to its message |
| WIN-07 | C | "This was asked before" with the earlier answer |

WIN-02, 06 and 07 put text people wrote in front of the model. Today its tools return governed figures. Text can carry instructions or sensitive detail, so this needs its own decision (11, number 9), its own evaluation cases and exclusion of sensitive and shared-workspace threads.

## 5. The new domains: where work changes hands

Each domain should ship with its hand-offs, not gain them later.

| Domain | Passes between | What gets dropped | What carries it |
|---|---|---|---|
| E1 Screening | Leasing → property → legal | A doubtful document waits in someone's head | Escalation with a date; restricted thread |
| E2 Lease changes | Leasing → property → finance | A released bed is not resold | Knock-on to leasing; release approval |
| E3 Room assignment | Leasing → property | Promises about roommates or units | Promises log; swap request thread |
| E4 Deposits | Facilities → property → finance → legal | The deadline | Cycle from move-out to refund |
| E5 Payments | Finance → property | A returned payment treated as paid | Owned item in the collector's inbox |
| E6 Add-ons | Property → finance | Used but unbilled | Day book entry to billing |
| E7 Summer | Leasing → facilities → partnership | A group block lands on turn week | Conflict thread; university workspace |
| E8 Move days | Leasing, facilities, property | Unit not ready, nobody told | Live move-day room and board |
| E9 Property tax | Finance → legal → asset | Appeal window | Cycle; decision request |
| E10 Cash and hedges | Finance → asset → executive | A cap expiring | Horizon; decision request |
| E11 Deals | Development, finance, legal, executive | Diligence owners and committee views | Deal room; committee vote with quorum |
| E12 Management agreements | COO → regional → investor reporting | Owner questions | Owner workspace; response targets |
| E13 Weather | COO, facilities, property, legal | Who is doing what, right now | Incident command |
| E14 Energy | Facilities → asset → finance | Limits years away | Heads-up; capital request |
| E15 Licences and rules | Legal → regional → property | Whether the change reached sites | Announcement with confirmation |
| E16 Furniture, pests, water | Resident → facilities → leasing | Unit assigned while out of use | Hold with knock-on to assignment; vendor workspace |
| E17 Fees | Finance → marketing → leasing → legal | A channel shows the old fee | Announcement; listing check tasks |
| E18 Requests | Anyone → the right duty | "I'll pass it on" | Routing by duty; claim; day book |
| E19 Programmes | Property → partnership | Joint events and budgets | Room; approval |
| E20 Reviews | Marketing → property → facilities | The cause is never fixed | Case from a theme |
| E21 Conduct | Property → legal | Follow-up date | Restricted case, codes only |
| E22 Accommodations | Property → legal → facilities | Adjustment not done before move-in | Cycle with dates, codes only |
| E23 Network | Property → facilities → provider | The same outage reported ten times | One incident; vendor workspace |
| E24 Access | Property → facilities → security vendor | A fob left active | Hand-off item with acknowledgement |
| E25 Lead desk | Marketing → central team → site | Nobody replies; the tour is never followed up | Claim, response target, hand-off to site |
| E26 Renewal desk | Leasing → property → asset | An offer never made, or an exception agreed by word | Cycle; price approval thread |
| E27 Openings | Development → operations → leasing → vendors | One late item moves the date and nobody is told | Case, critical path, vendor workspace, notices |
| E28 Revenue assurance | Finance → property | The correction is agreed and not made | Owned item with second-person approval |
| E29 Shared services | Site ↔ central team | Work bounces between them | Hand-offs with reasons; team queues |
| E30 Controls | Audit → property → finance | The fix is never retested | Cycle with evidence |
| E31 Stores and warranties | Facilities → procurement | Work waits on a part silently | Blocker with an owner |
| E32 Campus calendar | Partnership → property → facilities | A big weekend arrives unplanned | Heads-up; announcement |

**More cycles:** deposit disposition, move weekend, tax appeal, licence renewal, insurance renewal, investment committee, owner reporting, summer sales.

**More knock-on alerts:**

| Trigger | Who also needs to know |
|---|---|
| Lease cancelled close to move-in | Leasing, facilities, finance |
| Unit held for pests or water | Assignment, leasing, move-day lead |
| Group block accepted | Facilities, turns lead, property |
| Fee approved, changed or retired | Marketing, leasing, front desk |
| Rule change assessed as affecting a property | Property, regional |
| Assessment above budget | Asset, finance, owner reporting |
| Reserve or hedge condition at risk | Asset, executive |
| Weather alert with an open roof or drain item | Facilities, property, COO |
| Provider outage | Property, front desk, leasing |
| Deal passes committee | Operations, finance, people for onboarding |

## 6. A worked example: late turns at C-003

| Today | Proposed |
|---|---|
| A rule raises an exception and notifies facilities and property roles. | The exception is owned by the named turns lead, with a response time. |
| Someone creates an action; blocked has no reason. | The lead opens a case from the late-turns template. Blocked on a parts order; procurement sees it in "Needs me" with the move-in date. |
| Leasing is not told. | A knock-on alert tells leasing which units have signed leases. |
| The regional manager finds it in a weekly review. | It appears on the review agenda by itself, with where it stands. |
| The COO sees an overdue item. | The COO gets one decision request: pay for a second vendor or move residents. |
| Next year starts from nothing. | The closed case is offered when the next turn cycle starts. |

**A second example: a storm and a leak at S-003.** The weather alert reaches facilities with the open roof item beside it. The lead declares an incident: a room opens with the four roles filled from the map. Two floors are marked out of use, which holds those units from assignment and tells the move-day lead and leasing. The vendor accepts the job in their workspace and gives a time. A resident notice is drafted and approved. Situation reports reach the COO without anyone being phoned. The claim, the cost and the after-action review stay on the same record.

## 7. Measuring whether it helps

Collected from C1 so there is a baseline before the later phases. They describe the process, never rank people. Each needs a code, definition and fixture in the KPI documents before it is shown.

| Measure | Why |
|---|---|
| Open exceptions with an owner | Ownership |
| Median time to acknowledge, and share within target | Responsiveness |
| Days blocked, by blocker kind | Where work stalls |
| Questions answered by their date | Communication |
| Approval and decision age | Bottlenecks |
| Cycle steps on time; days from period end to lock | Monthly and quarterly friction |
| Cases started from a warning or heads-up, against after a breach | Proactive or reactive |
| Knock-on alerts marked not relevant | Noise control |
| Announcements confirmed by their date, by property | Reach |
| Incident: time to first situation report; reports on time | Emergency response |
| Notices per person per day, and share that needed action | Interruption |
| Shared-workspace response time, both directions | Outside relationships |

In the demo these are computed from seeded and demo activity. They show the mechanism, not a proven benefit.

## 8. What each role gets

| Role | Daily | Monthly and quarterly |
|---|---|---|
| Executive | Decision requests with options; early market and project warnings | Portfolio commentary already assembled |
| COO | Escalations with one name; blocker chains | Roll-outs, cycle board |
| Finance | Questions on figures in one place | Close chain, commentary lock, covenant dates |
| Asset manager | Knock-on alerts on NOI, rate and supply | Quarterly pack from locked commentary |
| Regional manager | Team's inbox gaps, coverage | Review agenda and pre-read build themselves |
| Property manager | One list; heads-up in a minute | Writes the explanation once |
| Leasing manager | Which beds and promises are at risk | Renewal campaign cycle |
| Analyst | Questions routed, answers reused | Fewer repeat requests |
| Marketing | Told when price or pace changes | Campaign review inputs |
| Partnership | Evidence gaps early | Partner pack cycle |
| Facilities | Blockers seen by those causing them | Turn season cycle |
| Procurement | Which orders hold up which work | Contract horizon |
| Development | Slips reach affected teams | Gate and draw dates |
| Investor reporting | Sources' status visible | No chasing; snapshot and approval chain |
| Data admin | Stale feed reaches affected work | Coverage and noise review |
| Legal and risk | Obligation and corrective dates | Evidence chain |

New in this round: site teams get a morning board, day book and one place to ask; head office gets proof that changes arrived; COO and facilities get incident command; partnership, procurement and investor reporting stop relaying outside messages by hand.

## 9. Phases

Each phase ends with schema, seed with a story, pure rules with tests, endpoints and OpenAPI, screens, Winston page entries, data classification update and a demo script walk-through between two or more sign-ins.

| Phase | Contents | Depends on | New tables (indicative) |
|---|---|---|---|
| C0 | Seed a property manager per property, a regional and asset manager per region, more facilities scope; RSP; ASK-04, 05; MTG-05; fix G13 | none | `app.Responsibility`, `app.ExceptionAssignment` |
| C1 | MYW, ATT; response targets and escalation chain; cover; health measures recorded | C0 | `app.Absence`, `app.WorkEvent`, `app.Mute` |
| C2 | CNV, CHT, LIV; carry over the three old stores | C1 | `app.Thread`, `app.Message`, `app.MessageMention`, `app.ThreadRead` |
| C3 | CAS-01..08, BLK, ASK-01..03, 06, 07 | C2 | `app.Case`, `app.CaseLink`, `app.CaseParticipant`, `app.Blocker`, `app.Question` |
| C4 | ROM, BRD, DAY | C0, C2 | `app.Room`, `app.Announcement`, `app.Acknowledgement`, `app.DayEntry`, `app.Checklist` |
| C5 | EWS | C0, C3 | `app.HeadsUp`, `ops.KnockOnRule`, `app.KnockOnAlert` |
| C6 | INC, RES | C2, C4 | `app.Incident`, `app.IncidentRole`, `app.SituationReport`, `app.ResidentNotice` |
| C7 | CYC, COM | C0, C1 | `app.Cycle`, `app.CycleStep`, `app.Commentary` |
| C8 | MTG-01..04, 06; DEC, with committee votes | C2, C3 | `app.MeetingAttendee`, `app.MeetingTopic`, `app.DecisionRequest`, `app.DecisionView` |
| C9 | EXT | C2; access review | `app.Workspace`, `app.Publication`, `app.OutsideGrant` |
| C10 | MEM, KNW, WIN, CAS-09, health screen | all | `app.KnowledgeNote` |

All new tables are additive in `app` and `ops`; `dw` stays read-only. Templates, playbooks and the knock-on catalogue are pure C# like `ReviewCatalog`.

Rough size: about 38 new tables, 16 screens, 130 endpoints. Estimates, not measured; roughly two to three times the first round.

### Combined order with the industry plan

| Step | Build | Why here |
|---|---|---|
| 1 | C0, C1 | New domains need owners and an inbox |
| 2 | C2 with industry V0 | Row detail panels, new chart forms and mark keys are designed once |
| 3 | Industry V1, C3 | Cases have something to open from |
| 4 | Industry V2 (E25, E26, E28, E1 to E8), C4 | Move days and deposits use rooms and the day book |
| 5 | C5, C7 | Warnings and cycles over the domains that now exist |
| 6 | Industry V3 (E9 to E16, E27), C6 | Weather, water and licences need incidents and announcements |
| 7 | Industry V4, C8, C9 | Vendor, university and owner work |
| 8 | Industry V5, C10 | Opportunity board, playbooks and Winston over everything |
| 9 | Industry V6, V7 | Entity pages, planners, process view and simulation need the records and events beneath them |

**Sign-off for each phase:** your `dotnet` build and tests and database step, then a walk-through in a browser by you.

## 10. Risks

| Risk | Response |
|---|---|
| **Alert noise** buries the useful ones | Needs-action and information are separate; caps and summaries; not-relevant feedback; knock-on rules can be turned off |
| **Another place to check** | The inbox replaces entry points; retire the separate team queue and approvals screens into it |
| **Too much to fill in** | Defaults from the map and templates; cycle steps complete from records; heads-up under a minute |
| **Measures used against people** | No rankings, no per-person league tables; process measures only |
| **Text carries figures to people without access** | Anchor all text to a record and apply its scope; show the audience while writing; extend `docs/data-classification.md` first |
| **Stale responsibility map** | Effective dates, gap screen, handover moves it, "not mine" feeds it |
| **Static demo** | Responses need other people. Seed history, use the time machine, and script two-account walk-throughs |
| **Unverified base** | The expansion completion run has not been compiled or run. Clear that before C0, because C0 builds on it |
| **In-app only** | Warnings reach people only when they open the app (open decision 1) |
| **Rooms become chat** and important things get buried | Titled threads only; turn a message into a record; no free-floating stream |
| **Leak to an outside party** | Separate domain, endpoints and threads; publish with preview; gate tests. Build C9 last and review it on its own |
| **Free text holds personal detail** | Guidance at the point of typing; codes only on sensitive records; withdraw with history; classification first |
| **Mistaken for an emergency or messaging system** | Say on screen that nothing leaves the app and emergency services are separate |
| **Scale of two plans** | Follow the combined order; each step is usable alone |

## 11. Open decisions

| # | Question | Recommendation |
|---|---|---|
| 1 | Allow device push for items that need action? It goes through the browser maker's push service. | Later, opt-in, with a message that holds no figures or names. In-app only until then. |
| 2 | Email or workplace chat integration? | No. The app is standalone; show an integration contract if wanted. |
| 3 | Outside parties as participants? (First round said no.) | Yes, synthetic university, vendor and owner sign-ins in a walled-off workspace, built last. No residents. |
| 4 | Working days and hours for response targets? | One organization calendar, Monday to Friday; critical items count all days. |
| 5 | Should responsibility be per duty per property, or simpler (one owner per property)? | Per duty, defaulted from role so setup is small. |
| 6 | Phase order: early warning (C5) or cycles (C7) first? | C7 first if the audience cares about month end, otherwise as listed. |
| 7 | Does "case" replace exceptions? | No. An exception is a signal; most are handled by their owner. A case is opened only when it needs others. |
| 8 | Rooms for open discussion? (First round said no chat.) | Yes, with titled threads. Still no private direct messages. |
| 9 | May Winston read what people wrote? | Not at first. Decide when C10 starts, with evaluation cases. |
| 10 | Resident notices when nothing can be sent? | Yes: drafting and approval are the useful part. Label as recorded, not sent. |

**Suggested start:** C0. It is the smallest phase, fixes real defects (G1, G3, G4, G8, G11, G13) and everything else relies on it.
