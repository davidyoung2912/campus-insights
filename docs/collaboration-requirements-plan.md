# Collaboration plan: from shared screens to shared work

| Phase | Scope | Size | Status |
|---|---|---|---|
| C0 | People in the demo, who is responsible for what, exception owners, fixes to sharing | M | proposed |
| C1 | My work: one inbox, response targets, cover while away, baseline measures | M | proposed |
| C2 | Cases, blockers, ask about a number | L | proposed |
| C3 | Early warning: horizon, knock-on alerts, heads-ups, projected exceptions | L | proposed |
| C4 | Operating cycles and write-once commentary (monthly, quarterly, seasonal) | L | proposed |
| C5 | Meetings that carry themselves, decision requests, approvals that do not stall | M | proposed |
| C6 | Handover, memory, Winston help, collaboration health | M | proposed |

Date: 2026-12-08. Everything stays synthetic, standalone and inside signed-in users. Nothing here is built. Pain points and benefits are design assumptions about a fictional operator, to be validated with real users before any claim of value.

## 1. Summary

The app already has many collaboration features: shared actions, mentions, hand-offs, questions, team queues, notes, shared views, meetings, decisions, approvals, snapshots and follows. What it lacks is a model of how work moves between roles.

Four things are missing:

1. **Nobody is named.** An exception has no owner. Alerts and escalations go to everyone holding a role, so each person can assume someone else has it.
2. **A problem has no home.** The scenario catalogue describes problems that cross four roles. The app holds the pieces on separate pages.
3. **The calendar is in people's heads.** Close, reviews, partner and investor packs, budget and turn season are chains of dependent steps. The app records some steps and none of the chain.
4. **Warnings arrive late and in one lane.** Rules fire on what has already happened, to the role that owns that figure, not to the roles it will hit next.

The proposal is four rules the product should keep, and the features that enforce them:

| Rule | Meaning |
|---|---|
| Every open item has one owner and a date | Not a role, a person, with a named backup |
| One thread for one problem | Evidence, questions, tasks, decisions and result travel together |
| The company calendar drives the work | The app asks for the next step; nobody has to remember it |
| Tell the people downstream early | A change in one lane notifies the lanes it will affect, with the reason |

**If only three things are built:** responsibility and ownership (C0), the single inbox (C1), and operating cycles with write-once commentary (C4). The first two remove daily friction, the third removes monthly and quarterly friction. Cases and early warning (C2, C3) are what make operations proactive.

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

## 3. Where the friction is

The cross-role journeys below come from the scenario catalogue (section 6) and the persona cadences. They are the test of the design.

| Rhythm | Typical friction | Roles | Answered by |
|---|---|---|---|
| Daily | Finding what needs me across Work, Alerts, approvals, team queue and notes | All | C1 |
| Daily | An exception that several people see and nobody takes | Property, regional, facilities | C0 |
| Daily | A repair waits on a purchase order that waits on a budget answer | Facilities, procurement, finance | C2 blockers |
| Weekly | Leasing finds a slow funnel; the property team hears days later (SCN-001) | Analyst, leasing, regional, property | C2 cases, C3 |
| Weekly | Late turns threaten signed move-ins; leasing keeps selling those beds (SCN-004) | Facilities, property, leasing, COO | C3 knock-on |
| Monthly | Chasing close tasks and variance explanations | Finance, property, regional, asset | C4 |
| Monthly | Green occupancy, red NOI: nobody owns the joint view (SCN-002) | Asset, finance, procurement, facilities | C2 |
| Quarterly | Partner and investor packs assembled by asking each team (SCN-007) | Partnership, development, finance, legal | C4 |
| Quarterly | A project slip surprises leasing and the partner (SCN-008) | Development, leasing, partnership | C3 |
| Seasonal | Turn season, renewal campaign and budget season each start from memory | Most | C4 |
| Any time | Someone is away or changes role and their work stalls | All | C1 cover, C6 handover |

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

Deliberately not proposed: chat, direct messages, presence or video. Every message hangs off a record, so it can be found, scoped and audited.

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

## 5. A worked example: late turns at C-003

| Today | Proposed |
|---|---|
| A rule raises an exception and notifies facilities and property roles. | The exception is owned by the named turns lead, with a response time. |
| Someone creates an action; blocked has no reason. | The lead opens a case from the late-turns template. Blocked on a parts order; procurement sees it in "Needs me" with the move-in date. |
| Leasing is not told. | A knock-on alert tells leasing which units have signed leases. |
| The regional manager finds it in a weekly review. | It appears on the review agenda by itself, with where it stands. |
| The COO sees an overdue item. | The COO gets one decision request: pay for a second vendor or move residents. |
| Next year starts from nothing. | The closed case is offered when the next turn cycle starts. |

## 6. Measuring whether it helps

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

In the demo these are computed from seeded and demo activity. They show the mechanism, not a proven benefit.

## 7. What each role gets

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

## 8. Phases

Each phase ends with schema, seed with a story, pure rules with tests, endpoints and OpenAPI, screens, Winston page entries, data classification update and a demo script walk-through between two or more sign-ins.

| Phase | Contents | Depends on | New tables (indicative) |
|---|---|---|---|
| C0 | Seed a property manager per property, a regional and asset manager per region, more facilities scope; RSP-01..07; ASK-04, 05; MTG-05 | none | `app.Responsibility`, `app.ExceptionAssignment` |
| C1 | MYW; response targets and escalation chain; cover; health measures recorded | C0 | `app.Absence`, `app.WorkEvent` |
| C2 | CAS-01..08, BLK, ASK-01..03, 06, 07 | C1 | `app.Case`, `app.CaseLink`, `app.CaseParticipant`, `app.Blocker`, `app.Question` |
| C3 | EWS-01..09 | C0; C2 for opening cases | `app.HeadsUp`, `ops.KnockOnRule`, `app.KnockOnAlert` |
| C4 | CYC, COM | C0, C1 | `app.Cycle`, `app.CycleStep`, `app.Commentary` |
| C5 | MTG-01..04, 06; DEC | C1, C2 | `app.MeetingAttendee`, `app.MeetingTopic`, `app.DecisionRequest` |
| C6 | MEM, WIN, CAS-09, health screen | all | none expected |

All new tables are additive in `app` and `ops`; `dw` stays read-only. Templates and the knock-on catalogue are pure C# like `ReviewCatalog`, with only the manager's settings in the database. C4 does not depend on C2 or C3 and can move ahead of them if the monthly story matters more.

Rough size: about 15 new tables, 7 screens, 60 endpoints. Estimates, not measured.

**Sign-off for each phase:** your `dotnet` build and tests and database step, then a walk-through in a browser by you. Earlier phases are still waiting for this (see risks).

## 9. Risks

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

## 10. Open decisions

| # | Question | Recommendation |
|---|---|---|
| 1 | Allow device push for items that need action? It goes through the browser maker's push service. | Later, opt-in, with a message that holds no figures or names. In-app only until then. |
| 2 | Email or workplace chat integration? | No. The app is standalone; show an integration contract if wanted. |
| 3 | Outside parties (university partner, investor) as participants? | No. Employees only; outward packs stay approved exports. |
| 4 | Working days and hours for response targets? | One organization calendar, Monday to Friday; critical items count all days. |
| 5 | Should responsibility be per duty per property, or simpler (one owner per property)? | Per duty, defaulted from role so setup is small. |
| 6 | Phase order: early warning (C3) or cycles (C4) first? | C4 first if the audience cares about month end, otherwise as listed. |
| 7 | Does "case" replace exceptions? | No. An exception is a signal; most are handled by their owner. A case is opened only when it needs others. |

**Suggested start:** C0. It is the smallest phase, fixes real defects (G1, G3, G4, G8, G11) and everything else relies on it.
