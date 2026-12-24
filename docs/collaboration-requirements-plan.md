# Collaboration plan: one connected company across eleven apps, with Slack

| Phase | Scope | Size | Database step | Status |
|---|---|---|---|---|
| C0 | People in the demo, who is responsible for what, exception owners, fixes to sharing and notices | M | additive | built; .NET build, tests and SQL not yet run (`collaboration-c0-plan.md`) |
| C1 | Communication hub core (events, routing, delivery log), one inbox, attention, response targets, cover | XL | additive, new `comm` schema | built: `collaboration-c1-plan.md` |
| SL1 | Simulated Slack workspace, channel bindings, outbound cards | L | additive, demo-only `slacksim` script | built (SQL and C# not run): `collaboration-sl1-plan.md` |
| C2 | One conversation system, internal and shared threads, chart comments, live updates | XL | additive, one carry-over | built (SQL and C# not run): `collaboration-c2-plan.md` |
| SL2 | Slack account linking, signed buttons, commands into Campus One, thread updates | L | additive | built (SQL and C# not run): `collaboration-sl2-plan.md` |
| C3 | Cases, blockers, ask about a number | L | additive | built (.NET build and tests pass; SQL not confirmed run): `collaboration-c3-plan.md` |
| C4 | Place pages, announcements, the site team's day | L | additive | built; .NET build and tests pass: `collaboration-c4-plan.md` |
| SL3 | Events from every app, Share to Slack, preferences, digests | L | additive | built (SQL and C# not run): `collaboration-sl3-plan.md` |
| C5 | Early warning: horizon, knock-on alerts, heads-ups, projected exceptions | L | additive | built (SQL and C# not run): `collaboration-c5-plan.md` |
| C6 | Incident command and resident notices | L | additive | built: `collaboration-c6-plan.md` |
| C7 | Operating cycles and write-once commentary | L | additive | built (.NET and SQL not run): `collaboration-c7-plan.md` |
| SL4 | `/campus` commands, shortcuts, modals, App Home, link previews, temporary channels | M | small | built: `collaboration-sl4-plan.md` |
| C8 | Meetings that carry themselves, decisions, committees, approvals that do not stall | M | additive | built; builds and runs: `collaboration-c8-plan.md` |
| C9 | Shared work with vendors, universities and owners, through the apps they already have | L | additive | built; builds and runs: `collaboration-c9-plan.md` |
| SL5 | Simulated Slack Connect for one vendor and one university | M | small | built (SQL and C# not run): `collaboration-sl5-plan.md` |
| C10 | Handover, knowledge, Winston as coordinator, collaboration health | M | additive | built; builds and runs: `collaboration-c10-plan.md` |

Date: 2026-12-22, third round. The open decisions were settled the same day (section 11). Nothing here is built. Everything stays synthetic and standalone: no email, text message, push message or Slack message leaves the app. Pain points and benefits are design assumptions about a fictional operator, to be validated with real users before any claim of value.

**Read with:** `docs/industry-expansion-plan.md` (domains E1 to E32; the combined order is in section 9) and `docs/CampusOne_Slack_Communication_Integration_Strategy.md` (called **the strategy** below; its requirement IDs SLK-001 to SLK-055 are kept).

**What the third round changed.**

| Change | Why |
|---|---|
| Slack is in, simulated at the API level (section 6) | You have no Slack access for the demo. Reverses the second round's "no workplace chat integration" |
| Written for eleven apps, not one (section 7) | Campus Living, Leasing, Family, Crew and Connect are now built with their own sign-ins; five more are proposed |
| Outside parties and residents use their own apps | The second round planned new synthetic outside sign-ins (old C9) and said residents do not sign in. Both are out of date |
| A communication hub comes first (C1) | Inbox, Slack, announcements and incidents all need the same events, routing and delivery record |
| Live updates reuse SignalR | Mycroft already ships a hub and a durable change cursor |
| Slack phases SL1 to SL5 are interleaved | SL1 gives a visible demonstration early; each later one waits for what it depends on |

Phase numbers C0 to C10, section 5, section 9 and open decision 9 keep their meaning, because the industry plan refers to them.

## 1. Summary

The app now has many ways to say something and no single way for work to move. There are at least a dozen separate message, note and notice stores (section 2.3), seven kinds of broadcast, and one live connection that serves Mycroft findings to staff only. A resident, a property manager, a vendor and a regional manager can each be working the same leak without any of them knowing what the others said.

This plan gives the product:

1. **A named owner** for every open item (C0).
2. **One communication hub**: every app raises events; one set of rules decides who hears, how, and records what happened (C1).
3. **One inbox** and **one conversation system** on every record and chart, with internal and shared sides kept apart (C1, C2).
4. **Slack** as the staff coordination surface around that work, faithful to Slack's API but simulated, so it can be switched to a real workspace later without changing the rest (SL1 to SL5).
5. **Coordination tools** above that: cases, blockers, rooms, announcements, incidents, early warning, cycles, meetings, decisions, handover (C3 to C10).

Seven rules:

| Rule | Meaning |
|---|---|
| Every open item has one owner and a date | A person, with a named backup |
| Talk lives on the thing it is about | Every record and chart can be discussed |
| Campus One is the record; Slack is a surface | A Slack message or reaction never changes a record or approves anything by itself |
| Audiences stay apart | A resident, vendor or partner sees only what was addressed to them, in their own app; internal talk can never move to their side |
| One event, one decision about who hears | No app sends its own notices around the hub once it is moved over |
| Interrupt only when someone must act | Everything else waits to be read |
| Say what is simulated | Every Slack, email, text and push surface says nothing was sent |

**If only four things are built:** ownership (C0), hub and inbox (C1), simulated Slack outbound (SL1) and conversations (C2). **For the strongest demonstration:** add SL2 and C6: a resident reports a leak in Campus Living, a card appears in the simulated Slack, a manager acknowledges it there, a vendor acts in Campus Crew, and the resident sees the status, all on one record.

## 2. What the code does today

### 2.1 Already built (reuse, do not rebuild)

| Area | What exists |
|---|---|
| Work | Action kinds, helpers, watchers, checklist, mentions, escalation, history; hand-offs with accept or return; questions on an action; team queues; measured results; approvals inbox; send a page; notes with replies and resolve; follows; snapshots; scheduled report delivery; exception rules with in-app notices; meeting packs and minutes; decision register |
| Mycroft | Rules, findings, evidence, audiences, assignment and finding notes, delivery log (`mycroft.NotificationDelivery`, `db/01-schema.sql:3377`), change feed, hub |
| Live | `MycroftHub` at `/hubs/mycroft` (`Mycroft/Live/MycroftHub.cs:62`): hints only, per person, closed at token expiry; the query-string token is accepted for `/hubs` paths only (`Auth/ConfigureJwtBearer.cs:40`); client `shared/mycroft/MycroftLive.tsx` with cursor fallback |
| Notification discipline | `Domain/NotificationRules.cs`: categories, IN_APP real and PUSH, SMS, EMAIL simulated, quiet hours, weekly caps, delivery outcomes. Used by Campus Living |
| Audiences | Twelve access domains, one audience per endpoint, refused across audiences (`Domain/AccessRules.cs`, `Auth/Permissions.cs:101-120`), per-app switch |
| Simulation pattern | `IChangeCaptureProvider` with a simulated provider and a demo-only script (`db/mycroft-capture-sim.sql`): the model for Slack |

Several of these have not been compiled or run; see `docs/code-map.md` and the status tables of the other plans.

### 2.2 Gaps carried from earlier rounds (rechecked where a line is given)

| # | Finding | Where | Friction |
|---|---|---|---|
| G1 | An exception has no owner, acknowledgement or response date | `db/01-schema.sql:760` | "I thought you had it" |
| G2 | Escalation notifies every regional manager and COO in scope; nobody picks it up by name | `Domain/CollaborationRules.cs`, `Data/CollaborationStore.cs` | Broadcast, not handed over |
| G3 | A shared page carries the path only; property, term and filters are lost | `src/shared/share/ShareButton.tsx:17-23` | "Which property?" |
| G4 | Recipients are everyone in the same access domain, whether or not they can see the page or property; nobody outside the domain | `Data/CollaborationStore.cs:244` | Links that open to nothing |
| G5 | A question must belong to an action | `app.ActionRequest`, `db/01-schema.sql:2649` | Questions on figures move to side channels |
| G6 | The notes panel appears on a few screens only | `shared/notes/ui/NotesPanel.tsx` | Explanation is not where the number is |
| G7 | Blocked has no "on what" or "on whom" | `Domain/Lifecycle.cs:10` | The blocker does not know |
| G8 | A meeting has no attendees; agenda ticks are lost; a captured action has no owner or date | `MeetingMode.tsx:29`, `:36` | Meetings restart from nothing |
| G9 | Variance explanations and close tasks are review records used by no report, meeting or pack | `Domain/ReviewCatalog.cs` | The same story is written again |
| G10 | A roll-out playbook is a shared code on separate actions, built in the browser | `features/work/logic/playbook.ts` | No one runs the roll-out (`app.Playbook` is the recommendation step catalogue, a different thing) |
| G11 | One demo property manager (E-001) and one regional manager | `db/seed/01-synthetic-seed.sql:842`, `:880` | Journeys cannot be walked between people |
| G13 | A note reply or mention opens the team page, not the note | `src/shared/notifications/notificationLink.ts` | People hunt for what was said |
| G14 | Alerts refresh every five minutes or on focus (findings excepted) | `src/shared/notifications/refresh.ts:2` | Two people work one item unknowingly |
| G15 | A notification has no priority, thread or "action needed" marker | `db/01-schema.sql:742` | Everything looks equally urgent |
| G16 | A note anchors only to a property, metric, month or report | `app.Annotation`, `db/01-schema.sql:842` | A chart point, unit or vendor cannot be discussed |

G12 and G17 are replaced by G19 and G20. G18 (no space shared with outside parties) is partly closed by the apps and replaced by G22.

### 2.3 New gaps

| # | Finding | Where (`db/01-schema.sql` lines) | Friction |
|---|---|---|---|
| G19 | Separate conversation stores: action comments (792), action questions (2649), note replies (2823), finding notes (3356), resident request notes (4320), crew job messages (2396), Connect comments (4050), leasing application messages (3651), leasing tour messages (3826), desk questions, callbacks and hand-offs (4419 to 4448), household task notes (4384), board posts (3059) | as listed | One problem, several unconnected histories |
| G20 | Separate broadcast and notice stores: resident broadcast (2860), property announcement (3049), staff announcement (4528), family property notice (2268), Connect emergency notice (4033), platform service notice (1073), board posts | as listed | Head office cannot say something once, or tell who saw it |
| G21 | Separate delivery and preference models: `AppNotification` (742), Mycroft delivery (3377), resident preferences (2505), family preferences (2286) | as listed | No single answer to "was this person told?" |
| G22 | Staff are split across `EMPLOYEE`, `LEASING_STAFF` and `LIVING_STAFF` domains, each walled off; a hand-off between them has no shared thread | `Domain/AccessRules.cs` | Front desk, leasing and facilities cannot work one item together |
| G23 | No business event record or outbox; each store inserts its own `AppNotification` rows | `Data/ActionStore.cs`, `ReportStore.cs`, `TeamworkStore.cs`, `CollaborationStore.cs` and others | Adding a channel means editing every writer |
| G24 | The live hub serves findings and data administration only, and refuses residents | `Mycroft/Live/LiveRules.cs:69` | No live conversation or status in any app |
| G25 | No Slack, chat or webhook code of any kind | search of `server/` | Section 6 |
| G26 | A vendor question is a fixed topic and short note with one property reply; a partner comment gets exactly one reply | `app.CrewJobMessage`, `app.ConnectComment` | Deliberately narrow; a real exchange stalls after one turn |
| G27 | The five proposed apps have no server, account or data | `docs/code-map.md`, "Extended apps" | Nothing to collaborate on yet |

### 2.4 The eleven apps

| App | State | Who signs in | Talk and notices it has today |
|---|---|---|---|
| Campus Insights | Built | Employees | Comments, questions, hand-offs, notes, finding notes, alerts, meetings |
| Campus Living | Built | Residents, household, Living staff | Request notes, broadcasts, announcements, board, desk hand-offs, preferences |
| Campus Leasing | Built | Visitors, prospects, leasing staff | Application and tour messages, questions, callbacks |
| Campus Family | Built | Guarantor, payer, emergency contact, supporter, delegate | Notices, preferences, support cases |
| Campus Crew | Built | Vendor administrator, dispatcher, technician | Job questions, review notes |
| Campus Connect | Built | University partner | Package comments, links, relayed notices |
| Capital, Projects, Talent, Marketplace, Safety | Front-end preview | Persona chosen on the device | None |

## 3. Where the friction is

| Rhythm | Friction | Roles | Answered by |
|---|---|---|---|
| Daily | Finding what needs me across many screens | All staff | C1 |
| Daily | An exception several see and nobody takes | Property, regional, facilities | C0 |
| Daily | Coordination happens in a chat tool the product cannot see, with no link to the record | All staff | SL1, SL2 |
| Daily | A repair waits on a purchase order that waits on a budget answer | Facilities, procurement, finance | C3 |
| Daily | What leasing or the front desk promised, maintenance never heard | Living and leasing staff, facilities | C2, C4 |
| Daily | A resident asks for news; staff retype it from another screen | Resident, property | C2 shared threads |
| Weekly | A slow funnel is heard about days later | Analyst, leasing, regional | C3, C5 |
| Weekly | Late turns threaten signed move-ins while leasing keeps selling those beds | Facilities, Crew, leasing | C5, SL3 |
| Weekly | A vendor's date or a university's question gets one reply and stops | Facilities, partnership | C9 |
| Monthly, quarterly | Chasing commentary, close tasks and pack inputs | Finance, property, asset, partnership | C7 |
| Any time | A storm, leak or outage run from phone calls | COO, facilities, property, legal | C6 |
| Any time | Head office changes a rule or fee and cannot tell who has seen it | Legal, regional, property | C4 |
| Any time | Someone is away or changes role and their work stalls | All | C1, C10 |

## 4. Functional requirements

Priority: **M** must, **S** should, **C** could. Every item obeys the existing rules: server-side authorization, scope applied in SQL, public IDs only, audit on every change, WCAG 2.2 AA, phone first, `clock.Today` for business dates and `clock.UtcNow` for events.

### 4.1 Responsibility and routing (RSP)

A **responsibility map** says who answers for a duty at a place: duty (leasing, renewals, turns, maintenance, collections, front desk, community, vendor, utilities, close, safety, data, partner, project), scope (property, region, organization), primary and backup.

| ID | P | Requirement | Accepted when |
|---|---|---|---|
| RSP-01 | M | Keep the map, managed by regional managers, the COO and the access administrator within their scope | Only people who can already see the scope can be named, from any staff domain; changes are audited and effective-dated |
| RSP-02 | M | "Who handles this" on property, exception, case and review pages | One tap shows primary and backup, with Ask and Assign |
| RSP-03 | M | Every exception gets an owner when raised | No open exception is ownerless; a duty with no one named shows as a gap |
| RSP-04 | M | Owner can acknowledge, reassign with a reason, or say "not mine" | "Not mine" returns it up and is counted |
| RSP-05 | M | Response targets by severity (starting values, untuned: critical 4 working hours, high 1 day, medium 3 days) | A missed target moves to the backup, then to one named manager at a time |
| RSP-06 | M | Owner notices say action needed; others say for information | Told apart at a glance |
| RSP-07 | S | A coverage screen lists duties with no primary or backup | Gaps are visible before an exception finds them |
| RSP-08 | M | Cross-app hand-off: a duty can be addressed from any staff app | Front desk can pass an item to maintenance and see its state, without either seeing the other's screens |

Responsibility never grants access. It only chooses among people who already have it.

### 4.2 Communication hub (HUB)

The one place a business event becomes a message. It implements the strategy's "Communication Hub" inside the existing API.

| ID | P | Requirement | Accepted when |
|---|---|---|---|
| HUB-01 | M | A published event catalogue: code, source app, subject type, severity, duty, audiences, redaction profile, deduplication rule, version (section 6.5) | Pure C#, like `ReviewCatalog`; a gate test fails on an event raised but not listed |
| HUB-02 | M | An event is written in the same transaction as the change that caused it | A rolled-back change leaves no message; a committed one is never lost |
| HUB-03 | M | Routing is pure and tested: event, responsibility map, access, preferences, quiet hours give a list of deliveries with a reason each | The same inputs give the same list |
| HUB-04 | M | Channels: inbox, live hint, Slack (simulated), email, SMS and push (simulated) | Each delivery records channel, outcome and whether simulated, reusing `DeliveryOutcomes` |
| HUB-05 | M | Recipients are re-checked for access when the message is made and again when opened | A lost role stops delivery and opening |
| HUB-06 | M | Move writers over one at a time; `AppNotification` stays the bell's table | No duplicate bell items during the move; a gate test lists writers still direct |
| HUB-07 | S | "Was this person told?" on a record, for those allowed | Who, when, channel, outcome; never message text |
| HUB-08 | S | A kill switch per event, per channel and per app | Turning one off records suppressed deliveries, and urgent in-app items cannot be turned off |

### 4.3 My work: one inbox (MYW)

| ID | P | Requirement | Accepted when |
|---|---|---|---|
| MYW-01 | M | Four lanes: **Needs me**, **Waiting on others**, **Coming up**, **For information** | Actions, exceptions, findings, approvals, questions, hand-offs, mentions, cycle steps, escalations and outside replies each land in exactly one |
| MYW-02 | M | "Needs me" ordered by due date, severity and number waiting | The reason is shown on each row |
| MYW-03 | M | Act from the row: acknowledge, answer, approve, return, snooze, hand off | The common step needs no second page |
| MYW-04 | M | "Waiting on others" shows who has it, since when, and Remind | Once a day per item |
| MYW-05 | M | Cover while away: dates and a cover person who already has access, or an existing delegation | New work routes to cover with a label; a summary on return |
| MYW-06 | S | Preferences by kind and channel (app, Slack, email): as it happens, daily summary or off | Items that need action cannot be muted in the app |
| MYW-07 | S | Daily and Monday summaries from the same lanes | Fixed rules, no invented text |
| MYW-08 | C | Bulk acknowledge and mark read | Approvals are never bulk |
| MYW-09 | M | The same inbox pattern in Living staff and Leasing staff apps | Each shows only its own audience's items |
| MYW-10 | S | Constituent apps get an **Updates** list, not the staff inbox | Plain status in the person's own words; no internal owner names |

### 4.4 Cases (CAS)

A **case** is a problem that needs more than one role. It holds exceptions, findings, actions, requests, jobs, questions, notes, decisions, snapshots, Slack references and the measured result.

| ID | P | Requirement | Accepted when |
|---|---|---|---|
| CAS-01 | M | Open from an exception, finding, figure, heads-up, resident request or scratch | The source and its property come with it |
| CAS-02 | M | One lead, plus participants by role | Lead handed over with accept or return |
| CAS-03 | M | Stages: spotted, diagnosing, deciding, doing, checking, closed | Deciding needs a stated cause or "unknown"; closing needs an outcome |
| CAS-04 | M | "Where this stands", whose turn, next date, at the top | A newcomer understands without the history |
| CAS-05 | M | One timeline across apps | Filterable by kind |
| CAS-06 | M | Each linked item keeps its own access rules | A reader is told how many items are hidden |
| CAS-07 | S | Templates (slow funnel, late turns, overrun, renewal slide, utility spike, obligation at risk, project overrun, repeat repair) | Lead edits before creating |
| CAS-08 | S | Money at stake with its basis | Never added across currencies |
| CAS-09 | C | Roll-out across properties with a progress grid | Replaces the playbook code (G10) |

### 4.5 Blockers (BLK)

| ID | P | Requirement | Accepted when |
|---|---|---|---|
| BLK-01 | M | Blocked needs a reason: action, approval, person's answer, vendor job, data feed, other | A link where one exists |
| BLK-02 | M | The blocker is told and sees who is waiting | Their row shows the downstream date |
| BLK-03 | M | Clearing tells the blocked owner | Status changes only when they say |
| BLK-04 | S | A case shows its blocker chain | The first thing to unstick is marked |

### 4.6 Ask and share in context (ASK)

| ID | P | Requirement | Accepted when |
|---|---|---|---|
| ASK-01 | M | "Ask about this" on KPI cards, table rows and review rows | Stores metric, property and period as codes and public IDs |
| ASK-02 | M | Routed to the duty's person, changeable | Only people able to see the anchor are offered |
| ASK-03 | M | The answer stays on the figure, dated | Others see "explained" before asking again |
| ASK-04 | M | Send this page with property, term and date from an allow-list | Anything else is refused |
| ASK-05 | M | The people list says who can see what is being sent | A warning before sending to someone who cannot |
| ASK-06 | S | Several people or a duty, with "respond by" | A tracked request |
| ASK-07 | S | Notes on KPI, finance and review pages | Existing metric and month anchors |

No private direct messages, presence history or video. Every message hangs off a record or a place, so it can be found, scoped and audited.

### 4.7 Early warning (EWS)

| ID | P | Requirement | Accepted when |
|---|---|---|---|
| EWS-01 | M | A forward view of 14, 30 and 90 days: move-ins and outs, turns, renewals, contract and certificate expiry, obligations, milestones, close and pack dates, debt, insurance | Scoped to the person |
| EWS-02 | M | Readiness per item: on track, no owner, no activity, at risk | The rule is shown |
| EWS-03 | S | A load view by team and week | Counts of items, not judgements about people |
| EWS-04 | M | Knock-on catalogue (below and section 5) run by the hourly job | One alert per trigger, subject and period; summaries past a cap |
| EWS-05 | M | What happened, where, why you, what you might do | "May affect", never a claimed cause |
| EWS-06 | M | Useful, not relevant, or open a case | Not-relevant rates shown to the rule's manager |
| EWS-07 | M | Anyone on staff can raise a heads-up | Under a minute on a phone |
| EWS-08 | M | Closed as happened, prevented or did not happen | Never used to score the person |
| EWS-09 | S | Projected exceptions from existing projections | Stated lead time and basis, labelled projected |

| Trigger | Also told | Why |
|---|---|---|
| Turn at risk on a bed with a signed lease | Leasing, property, regional | Stop assigning the unit |
| Project milestone slips | Leasing, partnership, asset, finance | Beds, obligations and cash timing |
| Rate or concession approved | Marketing, finance, property | Messages and forecast change |
| Leasing pace forecast moves materially | Finance, asset, marketing, facilities | Revenue and turn volume |
| Vendor certificate lapses or contract ends | Facilities, property | Open jobs may need another vendor |
| Crew visit blocked or sent back | Property; resident-facing status | Promise at risk |
| Utility or repair cost runs over | Finance, asset, facilities | NOI exposure |
| Vacant position where lead response is slow | Regional, leasing | Likely funnel cause |
| New supply or enrolment fall | Asset, leasing, executive | Reforecast early |
| Data feed stale | Owners of open cases and due packs | Do not publish on it |
| Obligation evidence missing near due date | Partnership, development, legal | Partner commitment |

### 4.8 Operating cycles (CYC)

A **cycle** is a template of steps with a duty, a due day, dependencies and the evidence that completes each.

| Cycle | Rhythm | Chain |
|---|---|---|
| Month close and review | Monthly | Data current → close tasks → commentary → regional review → finance lock → asset view → meeting |
| Leasing and renewal review | Weekly in season | Pace → property update → regional exceptions → decisions |
| Investor and partner pack | Quarterly | Locked month → commentary → snapshot → draft → second approval → delivery |
| Budget and reforecast | Annual, quarterly | Assumptions → submit → review → approve |
| Turn season | Seasonal | Move-outs → vendor capacity → orders → Crew turns → inspections → move-in sign-off |
| Renewal campaign | Seasonal | Pricing → approval → offers → follow-up → review |

| ID | P | Requirement | Accepted when |
|---|---|---|---|
| CYC-01 | M | Start a cycle for a period; owners from the map | Every step has a person and date; gaps listed at the start |
| CYC-02 | M | A step opens when its dependencies are done | Its owner is told then |
| CYC-03 | M | Steps complete from existing records where possible | Nobody ticks what the app can see |
| CYC-04 | M | Progress board by property and step | Late, who, and what it holds up |
| CYC-05 | M | A late step shows the effect on the end date | A dependency rule, not a prediction |
| CYC-06 | S | Time per step against the last cycle | By step, never by person |
| CYC-07 | S | Managers change due days and add steps | A running cycle keeps its copy |

### 4.9 Write once, read everywhere (COM)

| ID | P | Requirement | Accepted when |
|---|---|---|---|
| COM-01 | M | Commentary per property, period and subject: what, why, doing, help needed | Material variances require one |
| COM-02 | M | Draft, submitted, reviewed, locked; reviewer is not author | Can be returned with a question |
| COM-03 | M | Regional and portfolio views show the blocks beneath with their own summary | No copy and paste |
| COM-04 | M | Reports, pre-reads and packs include locked blocks | Outward packs take only chosen blocks and still need approval |
| COM-05 | M | A figure changed after review flags the block | Then and now |
| COM-06 | S | Last period's block beside the new one | "Did we do it?" answered in place |
| COM-07 | C | Winston drafts from figures and linked actions | Labelled draft, a person submits |

The writer is shown who will read, since a summary can leak restricted detail.

### 4.10 Meetings (MTG) and decisions (DEC)

| ID | P | Requirement | Accepted when |
|---|---|---|---|
| MTG-01 | M | Attendees and facilitator | Each sees figures with their own access |
| MTG-02 | M | Suggested agenda from cases, escalations, overdue items, changes and decisions due | Facilitator accepts, drops, reorders |
| MTG-03 | M | Anyone invited adds a topic beforehand | Pre-read ready the day before |
| MTG-04 | M | Unfinished topics and actions carry over | Next meeting starts with them |
| MTG-05 | M | Captured action needs owner and date; agenda state saved | Fixes G8 |
| MTG-06 | S | Minutes to attendees' inbox; absentees see what affects them | Kept in the app |
| DEC-01 | M | Decision request: question, options, recommendation, decider, consulted, needed by | Consulted cannot block silently |
| DEC-02 | M | Record keeps options, views, choice, reason | `app.Decision` gets a public ID |
| DEC-03 | M | Approvals show age, due date and what waits | One list |
| DEC-04 | M | "Return with a question" | Keeps history and place |
| DEC-05 | S | Cover approver who already holds the permission | Second-person rules still apply |
| DEC-06 | S | Review date: did it do what was expected | Described, not credited |
| DEC-07 | M | No approval is given from Slack | A Slack card links to the approval screen |

### 4.11 Handover and memory (MEM), knowledge (KNW)

| ID | P | Requirement | Accepted when |
|---|---|---|---|
| MEM-01 | S | Handover pack for a property or duty | New owner accepts; responsibilities and channel ownership move together |
| MEM-02 | S | "Seen before" on a case | Only cases the reader can see |
| MEM-03 | C | Closed case saved as a template | Manager review first |
| KNW-01 | S | Save an answer as "how we do this" | Owner and review date |
| KNW-02 | S | Show earlier answers while asking | Filtered by access |
| KNW-03 | S | Search conversations, decisions and announcements | Same scope as the records |
| KNW-04 | C | Attach a page to a playbook step | Read at the moment of need |

### 4.12 Winston (WIN)

Read-only tools and confirm-first proposals. No free-text queries, nothing sent on its own.

| ID | P | Requirement |
|---|---|---|
| WIN-01 | S | "What is waiting on me" and "what am I waiting for" |
| WIN-02 | S | "Catch me up on this case", each statement linked |
| WIN-03 | C | Draft a hand-off note, question, agenda or commentary |
| WIN-04 | S | "Who should know about this?" from the map and knock-on catalogue, with the reason |
| WIN-05 | S | Draft a situation report, announcement or notice from the record's figures and tasks |
| WIN-06 | C | Summarise a thread, each sentence linked |
| WIN-07 | C | "This was asked before" |
| WIN-08 | S | "Draft the Slack share" for a record, showing the same preview a person would see |

WIN-02, 06 and 07 put text people wrote in front of the model (open decision 9). Hudson, in the constituent apps, never reads internal threads.

### 4.13 Conversations (CNV)

One thread system on every record: exception, finding, action, case, review row, figure, chart point, resident request, job, application, tour, package, decision, project, deal, incident and cycle step.

A thread has one of two **sides**, fixed at creation:

| Side | Who | Where seen |
|---|---|---|
| **Internal** | Staff with access to the record | Insights and staff apps |
| **Shared** | Named constituent or partner organisation plus the staff answering | Their own app and the staff apps |

A record can have one of each. They are drawn differently, by label as well as colour. A message is never moved from internal to shared: it is rewritten.

| ID | P | Requirement | Accepted when |
|---|---|---|---|
| CNV-01 | M | Same thread panel everywhere, replies one level deep | Staff-only stores (action comments, note replies, finding notes) are carried over with author and date |
| CNV-02 | M | Types: comment, question, update, concern, decision, hand-over | A question has a person and date and stays open until answered |
| CNV-03 | M | Mention a person, a duty or a role in scope | Only people who can see the record are offered |
| CNV-04 | M | Quick replies with meaning: seen, on it, done, agree, disagree | "On it" can take ownership on confirmation |
| CNV-05 | M | Turn a message into an action, blocker, heads-up or decision request | New record links back |
| CNV-06 | M | Pinned "where this stands" and an unread marker | Opens at first unread |
| CNV-07 | M | Edit and withdraw keep history | Withdrawn shows as withdrawn |
| CNV-08 | S | Drafts kept in memory only | Nothing typed goes to device storage |
| CNV-09 | M | Codes, not free text, on sensitive records (E21, E22) | Free text is off |
| CNV-10 | M | Shared threads keep each app's limits: length, no contacts or links, fixed topics where they exist | Existing rules move into one tested policy per audience |
| CNV-11 | M | Audience messages keep their own tables | Resident notes, job messages, Connect comments, application and tour messages appear in the thread through an adapter; nothing is migrated |
| CNV-12 | S | More than one turn in vendor and partner exchanges, with the existing waiting limits (G26) | A second reply is possible and audited |

### 4.14 Chart conversations (CHT)

| ID | P | Requirement | Accepted when |
|---|---|---|---|
| CHT-01 | M | Comment on a point, bar or cell | A marker on that mark in every view of the same series and period |
| CHT-02 | M | Send a chart as on screen | Receiver sees their own scope and is told of differences |
| CHT-03 | S | Live or frozen | Frozen uses a snapshot with its date |
| CHT-04 | S | Explanations as footnotes in presentation mode, meetings, packs | Only locked or chosen notes leave the app |
| CHT-05 | C | Two views side by side in a thread | Under the reader's access |

Markers need a stable mark key (series, category, period) in every chart form. Decide it before industry V0 builds the 20 new forms.

### 4.15 Places (ROM)

A **place page** is a standing record for a property, region, duty, project or deal, with titled threads. It is not a scrolling chat. A Slack channel can be bound to it (6.3).

| ID | P | Requirement | Accepted when |
|---|---|---|---|
| ROM-01 | M | Membership follows access and the map | Leaving a role leaves the place |
| ROM-02 | M | Threads need a title and type | No untitled posts |
| ROM-03 | M | Front page: who is responsible, open cases, incidents, dates, pinned notes, linked channel | Useful before anyone posts |
| ROM-04 | S | A duty place across properties ("has anyone fixed this boiler fault?") | Answer can become knowledge |
| ROM-05 | S | Archive with a project or deal | Read-only, searchable |

### 4.16 Live (LIV)

| ID | P | Requirement | Accepted when |
|---|---|---|---|
| LIV-01 | M | One hub at `/hubs/live` for all signed-in apps; `/hubs/mycroft` stays until its client moves | Hints carry a kind and public ID only, never content |
| LIV-02 | M | Same rules as today's hub: query token on `/hubs` only, closed at expiry and sign-out | Tests cover each audience; a person is only ever sent their own hints |
| LIV-03 | M | A per-person change cursor in `comm` is the guarantee; polling is the fallback | A missed hint loses nothing |
| LIV-04 | M | Saving over a newer change is refused and shows what changed | Records, commentary, approvals, Slack actions |
| LIV-05 | S | "Also here now" on a record or incident | Never stored, no last-seen; staff only |

### 4.17 Attention (ATT)

| ID | P | Requirement | Accepted when |
|---|---|---|---|
| ATT-01 | M | Act now, act by a date, information | Only the first interrupts; each says why it reached you |
| ATT-02 | M | One entry per thread, updated | Opens at the exact message (fixes G13, G15) |
| ATT-03 | M | Mute a thread or place; quiet hours | An emergency overrides both and says so |
| ATT-04 | M | Never tell the same person twice at once in two loud channels | If Slack took it, the bell records it quietly, and the reverse for people not linked |
| ATT-05 | S | App icon count where supported | Action items only |
| ATT-06 | S | Weekly "what you were sent" with a turn-off per kind | Action items cannot be turned off |

### 4.18 Announcements (BRD)

One composer over the seven stores in G20. Each store stays where it is; the hub records audience and confirmation.

| ID | P | Requirement | Accepted when |
|---|---|---|---|
| BRD-01 | M | To roles, places and audiences, with effective and expiry dates | A second person approves company-wide or outward |
| BRD-02 | M | "Read and confirm" | Coverage by property; reminders to the outstanding |
| BRD-03 | M | Questions answered once, visible to the audience | |
| BRD-04 | S | Raised from a source (rule, fee, rate, playbook) | Links to the record |
| BRD-05 | C | A short check question for safety and compliance | Results by property, not person |
| BRD-06 | M | A staff announcement may also post to bound Slack channels; a resident or family one never does | Gate test on the event's audience |

### 4.19 The site team's day (DAY)

| ID | P | Requirement | Accepted when |
|---|---|---|---|
| DAY-01 | M | Morning board per property from records: arrivals, tours, urgent work, crew visits, deadlines, cover | Nothing typed to produce it |
| DAY-02 | M | Day book with type and unit, passable to another duty | Acknowledged by the receiver; extends the Living desk hand-off |
| DAY-03 | M | Promises to residents: unit code, owner, date, no names | Appears for whoever must keep it |
| DAY-04 | S | End-of-day hand-over | Acknowledged |
| DAY-05 | S | Recurring checklists | Misses show on the board |

### 4.20 Incident command (INC)

| ID | P | Requirement | Accepted when |
|---|---|---|---|
| INC-01 | M | Declare with type, severity, properties | Opens an incident place, fills roles from the map, starts the playbook, creates a Slack channel (simulated) |
| INC-02 | M | Lead, operations, communications, records | Hand-over accepted |
| INC-03 | M | Situation reports on a rhythm | Late flagged to lead |
| INC-04 | M | Task board and append-only log | |
| INC-05 | M | "Reachable and safe to work" for staff on duty | Acknowledgement only, no location |
| INC-06 | S | One status line wherever work is affected, including plain wording in constituent apps | Approved before it is shown outward |
| INC-07 | S | After-action review | Actions and a playbook change |

The app is not an alarm system and says so. Emergency services and real paging are outside it. Slack is never the only route for a critical item (SLK-055).

### 4.21 Resident and family notices (RES)

Residents and family now sign in, so notices appear in their apps; email and text stay simulated.

| ID | P | Requirement | Accepted when |
|---|---|---|---|
| RES-01 | M | Templates for entry, outage, move-in, deposit, renewal, incident | Required parts cannot be removed |
| RES-02 | M | Audience by property, building, unit or lease status | Never a personal characteristic; extends `app.ResidentBroadcast` |
| RES-03 | M | Draft, approve, publish in the app | Other channels labelled "recorded, not sent" |
| RES-04 | M | Family see it only where their relationship and consent allow | Default none |
| RES-05 | S | Replies become resident requests | Topic code |

### 4.22 Cross-audience work (EXT)

The outside apps exist, so no new sign-ins are needed. What is missing is a governed step between internal work and what they see.

| Party | App | Gets | Can do |
|---|---|---|---|
| Resident, household | Living | Status, shared thread on their request, notices | Reply, confirm resolved |
| Family | Family | What the relationship and consent allow | Ask through a support case |
| Prospect | Leasing | Application and tour messages | Reply, ask |
| Vendor | Crew | Their company's jobs, shared thread | Accept, date, ask, evidence code |
| University partner | Connect | Approved packages, obligations, shared thread | Comment, evidence reference, confirm date |
| Owner or investor | Insights `INVESTOR` domain | Approved reports and snapshots | Ask, acknowledge |

| ID | P | Requirement | Accepted when |
|---|---|---|---|
| EXT-01 | M | Publishing outward is explicit, with a preview "as they will see it" | Nothing shared by default; withdrawal logged |
| EXT-02 | M | Internal and shared are separate threads | See 4.13 |
| EXT-03 | M | Each audience reaches only its own endpoints | `AudienceAllows` and a gate test on the new thread routes |
| EXT-04 | M | A shared thread closes when the relationship, agreement or job ends | Read-only, then removed per retention |
| EXT-05 | S | Response targets both ways | Our late replies show too |

## 5. The industry domains: where work changes hands

Each domain ships with its hand-offs: in its wide pass it registers its **events** (HUB-01) and **duties**; in its deep pass it adds Slack templates and thread anchors. "Slack" says what the staff channel may carry.

| Domain | Passes between | What gets dropped | What carries it | Slack |
|---|---|---|---|---|
| E1 Screening | Leasing → property → legal | A doubtful document waits | Escalation with date; restricted thread | Count and reference only |
| E2 Lease changes | Leasing → property → finance | Released bed not resold | Knock-on; release approval | Unit code, date |
| E3 Room assignment | Leasing → property | Roommate promises | Promises log; swap thread | Counts |
| E4 Deposits | Facilities → property → finance → legal | The deadline | Cycle | Deadline counts, no amounts per person |
| E5 Payments | Finance → property | Returned payment treated as paid | Owned inbox item | Never per account |
| E6 Add-ons | Property → finance | Used but unbilled | Day book to billing | Counts |
| E7 Summer | Leasing → facilities → partnership | Block lands on turn week | Conflict thread | Yes |
| E8 Move days | Leasing, facilities, property | Unit not ready | Move-day place and board | Temporary channel |
| E9 Property tax | Finance → legal → asset | Appeal window | Cycle; decision | Dates |
| E10 Cash and hedges | Finance → asset → executive | Cap expiring | Horizon; decision | Dates only |
| E11 Deals | Development, finance, legal, executive | Diligence owners | Deal place; committee vote | **Not sent** |
| E12 Management agreements | COO → regional → investor reporting | Owner questions | Shared thread; targets | Internal notice only |
| E13 Weather | COO, facilities, property, legal | Who does what now | Incident command | Incident channel |
| E14 Energy | Facilities → asset → finance | Limits years away | Heads-up; capital request | Yes |
| E15 Licences and rules | Legal → regional → property | Change never reached sites | Announcement with confirmation | Yes, links to confirm |
| E16 Furniture, pests, water | Resident → facilities → leasing | Unit assigned while out of use | Hold with knock-on; Crew job | Unit code |
| E17 Fees | Finance → marketing → leasing → legal | Channel shows old fee | Announcement; check tasks | Yes |
| E18 Requests | Anyone → duty | "I'll pass it on" | Routing, claim, day book | Minimised card |
| E19 Programmes | Property → partnership | Joint events | Place; approval | Yes |
| E20 Reviews | Marketing → property → facilities | Cause never fixed | Case from a theme | Themes only |
| E21 Conduct | Property → legal | Follow-up date | Restricted case, codes | **Not sent** |
| E22 Accommodations | Property → legal → facilities | Adjustment late | Cycle with dates | **Not sent** |
| E23 Network | Property → facilities → provider | Outage reported ten times | One incident; Crew or vendor | Yes |
| E24 Access | Property → facilities → security | Fob left active | Hand-off with acknowledgement | Count and reference, never codes |
| E25 Lead desk | Marketing → central → site | No reply | Claim, target, hand-off | Counts and reference |
| E26 Renewal desk | Leasing → property → asset | Offer never made | Cycle; price thread | Counts |
| E27 Openings | Development → operations → leasing → vendors | One late item moves the date | Case, critical path, notices | Project channel |
| E28 Revenue assurance | Finance → property | Correction agreed, not made | Owned item, second approval | Counts |
| E29 Shared services | Site ↔ central | Work bounces | Hand-offs with reasons | Queue summaries |
| E30 Controls | Audit → property → finance | Fix never retested | Cycle with evidence | Due dates |
| E31 Stores and warranties | Facilities → procurement | Silent wait on a part | Blocker with owner | Yes |
| E32 Campus calendar | Partnership → property → facilities | Big weekend unplanned | Heads-up; announcement | Yes |

**More cycles:** deposit disposition, move weekend, tax appeal, licence and insurance renewal, investment committee, owner reporting, summer sales.

**More knock-on alerts:**

| Trigger | Also told |
|---|---|
| Lease cancelled close to move-in | Leasing, facilities, finance |
| Unit held for pests or water | Assignment, leasing, move-day lead |
| Group block accepted | Facilities, turns lead, property |
| Fee approved, changed, retired | Marketing, leasing, front desk |
| Rule change affects a property | Property, regional |
| Assessment above budget | Asset, finance, owner reporting |
| Reserve or hedge condition at risk | Asset, executive |
| Weather alert with open roof or drain item | Facilities, property, COO |
| Provider outage | Property, front desk, leasing |
| Deal passes committee | Operations, finance, people |

## 6. Slack, simulated at the API level

### 6.1 What "simulated" means here

The product behaves as if it talks to Slack. The only thing replaced is Slack itself.

```text
business change ──► comm.Event ──► routing ──► comm.SlackOutbox ──► delivery worker
                                                                      │
                                                                 ISlackApi
                                                       ┌──────────────┴───────────────┐
                                              SimulatedSlackApi (built)        HttpSlackApi (not built)
                                                       │
                                              slacksim workspace  ──►  "Slack (simulated)" screen
                                                                              │ click, command, shortcut
                                                                              ▼
                              payload + v0 signature ──► the real receiver ──► inbox ──► handler ──► record
```

| Part | Real or simulated |
|---|---|
| Events, routing, templates, redaction, outbox, retry, deduplication | Real |
| Block Kit JSON, method names, `ok`/`error`/`ts` responses, `429` with `Retry-After` | Same shapes as Slack |
| Signature check: HMAC SHA-256 of `v0:{timestamp}:{raw body}`, five-minute window, constant-time compare | Real code, demo secret from user-secrets |
| Events (JSON, including the URL verification challenge), interactions and commands (form-encoded), quick acknowledgement, retry headers | Real receiver code |
| Workspace, channels, members, message storage, the screen that shows them | Simulated |
| OAuth install and account link | Simulated consent screen, real state checks and records; no token stored in SQL |
| Network, Slack's own search, history, notifications and apps | Absent |

Precedent: Mycroft's simulated change capture. Method names, scopes and limits are taken from the strategy and must be checked against Slack's current documentation when each phase is built.

| ID | P | Requirement | Accepted when |
|---|---|---|---|
| SIM-01 | M | One seam, `ISlackApi`: post, update, open view, publish view, permalink, open channel, archive, install exchange, auth test | Nothing outside the adapter knows Slack is simulated, apart from the banner |
| SIM-02 | M | Off unless `Slack:Mode=Simulated`; any other value without a real adapter turns Slack off and says so | No outbound HTTP exists in the build; a gate test checks it |
| SIM-03 | M | Every Slack surface carries "Simulated: nothing is sent to Slack" | Drawn in our own design, not a copy of Slack's appearance |
| SIM-04 | M | The simulated workspace holds channels, members, threads, buttons, modals, App Home and previews, rendered from the stored JSON | What is shown is what would have been sent |
| SIM-05 | M | Fault controls: rate limit, outage, ambiguous timeout, duplicate delivery, bad signature, old timestamp, revoked token | Each has a visible, correct outcome and a test |
| SIM-06 | M | Acting as a workspace member is limited: you act as your own linked member; acting as another needs `COMMS.SIMULATE`, demo database only, audited as simulated | The simulator can never be a way to act as someone else in normal use |
| SIM-07 | M | Demo reset clears Slack state and reseeds channels, links and a short history | In `reset-manifest.json` |
| SIM-08 | S | A guided walk-through: resident leak, card, acknowledge, vendor, resolved | Added to the demo script |

### 6.2 Rules Slack must follow (from the strategy, made testable)

| Rule | Test |
|---|---|
| Campus One stays the record; a message or reaction changes nothing | Only the defined actions change records |
| No history ingestion, no mirroring | No scope or code reads channel history. A person may copy one message into a thread with a shortcut ("Add to Campus One"), which is explicit, attributed and labelled |
| Never in a message: resident or prospect names, contacts, account amounts per person, door or pickup codes, documents, conduct, accommodation, health, legal or deal material, the text of shared threads | Redaction profile per event; a gate test renders every template from seeded extremes |
| Internal thread text is never sent automatically | Only a person's share note, after preview |
| No approvals from Slack | DEC-07 |
| Constituents are not in the workspace | No link for `RESIDENT`, `HOUSEHOLD`, `FAMILY`, `PROSPECT`, `INVESTOR`; `VENDOR` and `CONNECT` only in SL5 |
| Constituent apps work fully without Slack (SLK-043) | All SL features off leaves every app complete |
| Stale source data is said or suppressed | Card shows as-of; stale data qualifies or holds the message |

### 6.3 Channels (synthetic)

| Channel | Bound to | Carries |
|---|---|---|
| `#campusone-announcements` | Organization | Staff announcements |
| `#mycroft-critical` | Organization | Critical findings |
| `#ops-triage` | Organization | Cross-team exceptions, unrouted items |
| `#ops-region-east` (one per region) | Region | Regional items and digests |
| `#property-e-001-ops` (for story properties only) | Property | Exceptions, service recovery, crew review |
| `#leasing-ops`, `#maintenance-ops` | Duty | Aggregates and hand-offs |
| `#turn-c-003-2027` | Temporary | Turn season; expires |
| `#incident-s-003-storm` | Temporary | One incident; archived after review |
| `#integrations-alerts` | Data | Stale or failed feeds |
| `#university-e-001-internal` | Partnership | Internal talk about one partner |
| `#ext-crew-turns`, `#ext-university-e-001` | Slack Connect (SL5) | Shared, approved content only |

A binding has an owner, a backup, allowed event categories, a minimum severity, whether actions are allowed, whether outsiders are allowed, and an expiry. Only a platform administrator binds channels; others choose from approved targets. No channel per case, resident or finding.

### 6.4 What a person can do

| Surface | Actions | Phase |
|---|---|---|
| Card | Open, Acknowledge, Assign to me, View evidence, Snooze (where policy allows) | SL1 shows, SL2 works |
| Thread | Status changes append; the root card updates | SL2 |
| Direct message | A person's own assignment or digest | SL3 |
| Share to Slack on a record | Pick a target, preview, add a note, send, see delivery | SL3 |
| `/campus` | `help`, `my work`, `find property`, `who handles`, `heads-up`, `follow-up`, `incident` | SL4 |
| Message shortcut | Add to Campus One, make an action, raise a heads-up | SL4 |
| App Home | My open items (the MYW lanes, capped), links, settings | SL4 |
| Link preview | Generic until access is confirmed | SL4 |

Every action re-reads the record and checks: installation, signature, link, active user, role and scope, action permission, state, expected version, idempotency. A button is never a credential. The reply says what happened or why not.

### 6.5 Event catalogue (starting set)

Default delivery is a starting value and configurable. All events also reach the inbox.

| Event | From | Slack default | Arrives with |
|---|---|---|---|
| `FindingCreated`, `FindingEscalated`, `FindingAcknowledged` | Mycroft | Owning channel; critical also `#mycroft-critical`; ack as thread reply | SL1 |
| `ExceptionRaised`, `ExceptionOverdue`, `ExceptionEscalated` | Insights | Property or region channel | SL1 |
| `IntegrationRefreshFailed`, `IntegrationDataStale` | Data ops | `#integrations-alerts` | SL1 |
| `ActionAssigned`, `HandoffOffered`, `QuestionAsked` | Insights | Direct message | SL3 |
| `ResidentServiceRecoveryRequired`, `ResidentRequestOverdue` | Living | Property channel, opaque reference | SL3 |
| `DeskHandoffRaised` | Living staff | Duty channel | SL3 |
| `UnitReadinessAtRisk`, `TurnMilestoneMissed` | Insights Turns, Crew | Turn channel, batched | SL3 |
| `VendorCompletionSubmitted`, `VendorVisitBlocked`, `VendorDocumentExpiring` | Crew | Maintenance review | SL3 |
| `PartnerCommentReceived`, `PartnerMilestoneAtRisk` | Connect | Internal partner channel | SL3 |
| `ProspectLeadNeedsFollowUp`, `RenewalMilestoneApproaching` | Leasing | Aggregate digest | SL3 |
| `GuarantorTaskOverdue` | Family | Property channel, count only | SL3 |
| `KnockOnRaised`, `HeadsUpRaised` | C5 | Receiver's channel | C5 |
| `IncidentDeclared`, `SituationReportDue`, `ResidentSafetyEscalation` | C6 | Incident channel; never Slack alone | C6 |
| `CycleStepOverdue`, `ApprovalAgeing` | C7, C8 | Direct message or digest | C7, C8 |

Each industry domain adds its own rows (section 5).

Example card:

```text
CAMPUS ONE | SERVICE RECOVERY                         (Simulated)
A resident asked for follow-up on a completed repair.
Property: Harborstone (E-001)   Category: Plumbing
Reference: SR-10482   Priority: High   Respond by: today 16:00
Owner: Property maintenance. Details are in the case.
[Open case]  [Acknowledge]  [Assign to me]
```

### 6.6 Data model

New schema `comm` (part of the product) and `slacksim` (demonstration only, its own script, never created by the schema script). BIGINT keys, public IDs where addressable, Slack identifiers as opaque strings, all additive.

| Table | Holds | Phase |
|---|---|---|
| `comm.Event` | The transactional business event | C1 |
| `comm.Delivery` | Person, channel, outcome, simulated flag, reason | C1 |
| `comm.Preference` | Staff kind and channel choices, quiet hours | C1 |
| `comm.ChangeFeed` | Per-person cursor | C1 |
| `comm.SlackInstallation`, `comm.SlackChannelBinding` | As the strategy 7.2; secret references only | SL1 |
| `comm.NotificationPolicy` | Event to channel overrides over the catalogue | SL1 |
| `comm.SlackOutbox`, `comm.SlackMessageReference` | Payload, attempts, `ts`, the record it is about | SL1 |
| `comm.SlackUserLink`, `comm.SlackInbox`, `comm.SlackInteractionReceipt` | Links, received callbacks (minimised), action audit | SL2 |
| `slacksim.Workspace`, `.Channel`, `.Member`, `.Message`, `.View`, `.Fault` | The pretend Slack | SL1 |

**Keep in step:** `CLAUDE.md` gains both schemas; `db/reset-manifest.json`, `run-all.sql`, `db:gen`, `03-roles.sql` and the roles test; `docs/data-classification.md` before the first table.

### 6.7 Endpoints

| Route | Purpose |
|---|---|
| `POST /integrations/slack/events`, `/interactions`, `/commands` | Inbound, signature-checked, outside `/api/v1` and listed in the OpenAPI file and `check-api` |
| `GET /integrations/slack/oauth/callback` | Install and link return |
| `GET /api/v1/communications/slack/targets`, `/references`; `POST .../share` | Share to Slack |
| `GET|PUT /api/v1/communications/preferences`; `GET .../activity/{entityType}/{publicId}` | Preferences and activity |
| `/api/v1/admin/communications/...` | Bindings, policies, health, replay, switch off |
| `/api/v1/demo/slack/...` | The simulated workspace; absent unless simulated mode |

### 6.8 Strategy requirements by phase

| IDs | Subject | Phase | Note for the simulation |
|---|---|---|---|
| SLK-001 to 005 | Installation, scopes, tokens | SL1 | Simulated consent; scope list recorded; rotation exercised with fake tokens |
| SLK-010 to 014 | Identity and authorization | SL2 (013, 014 from SL1) | Link from a signed-in session; this app has in-API sign-in, not single sign-on |
| SLK-020 to 027 | Outbound messaging | SL1, 023 in SL2 | 025 proven by fault controls |
| SLK-030 to 036 | Inbound and actions | SL2 | Real receiver |
| SLK-040 to 043 | External collaboration | SL5 (043 from SL1) | Two simulated workspaces |
| SLK-050 to 055 | UX and operations | SL3 (054 SL1, 055 C6) | |

Where this plan differs from the strategy: eleven apps, not six; "Campus Move" has no app here, so turn events come from Insights Turns and Campus Crew; property names are synthetic; transaction systems named in the strategy are not connected; an explicit copy-to-record shortcut is added; `chat:write` only at first, with `commands`, `im:write` and `links:*` added with the features that need them.

### 6.9 If real Slack access ever exists

Build `HttpSlackApi`, host the three inbound routes over HTTPS (or Socket Mode for a trial), move tokens to a secret store, have a Slack administrator approve the app and scopes, decide retention, and test against a sandbox workspace. CLAUDE.md's rule against connecting to company systems would need your explicit decision first. Nothing else should need to change; that is the test of the seam.

## 7. Across the eleven apps

| App | Gains | Slack relationship | Phases |
|---|---|---|---|
| Insights | Inbox, threads, cases, place pages, cycles, commentary, Share to Slack, delivery activity | Main staff surface | C0 to C10, SL1 to SL4 |
| Living (residents, household) | Updates list, shared thread per request, resolved confirmation, incident status line | None | C2, C6, C9 |
| Living (staff) | Inbox, internal threads, day book, cross-app hand-off | Linked members | C1, C2, C4, SL3 |
| Leasing (prospects) | Shared thread on application and tour | None | C2 |
| Leasing (staff) | Inbox, lead and tour threads, knock-on from turns | Linked members | C1, C2, C5, SL3 |
| Family | Updates list, notices within consent | None | C6, C9 |
| Crew | Job thread with more than one turn, updates list, incident requests | Portal first; Connect for one turn programme | C2, C9, SL5 |
| Connect | Package and obligation threads, updates list | Portal first; Connect for one partner | C2, C9, SL5 |
| Capital, Projects, Talent, Marketplace, Safety | Illustrative "how this would coordinate" page, labelled Planned; their events reserved in the catalogue | None until real | C4 |

**Promoting a proposed app.** It joins collaboration only when it has server accounts and its own audience: then it registers duties, events, a thread policy and endpoints like the others. Until then it must not appear to send or receive anything. Projects and Capital overlap industry domains E11 and E27, which are built in Insights first.

## 8. Worked examples, roles and measures

### 8.1 A leak at Harborstone (E-001)

| Step | What happens | Phase |
|---|---|---|
| 1 | Resident reports it in Campus Living | built |
| 2 | Owned at once by the property's maintenance duty, with a time | C0, C1 |
| 3 | Minimised card in `#property-e-001-ops` | SL1, SL3 |
| 4 | Supervisor presses Assign to me in Slack; the thread says so | SL2 |
| 5 | Vendor accepts in Campus Crew, asks about access, gets an answer and a follow-up | C2 |
| 6 | Resident sees "scheduled" and replies on their shared thread | C2 |
| 7 | Vendor blocked by a part: blocker on procurement; the day board shows it | C3, C4 |
| 8 | Second unit affected: case opened, then incident; situation reports | C3, C6 |
| 9 | Completion reviewed, resident confirms, card shows resolved | built, SL2 |
| 10 | Repeat fault offered as "seen before" next time | C10 |

### 8.2 Late turns at C-003

A rule raises an exception owned by the turns lead (C0). Its card reaches the turn channel (SL1). The lead opens a late-turns case (C3), blocked on a parts order. Knock-on tells leasing which beds have signed leases (C5). The COO gets one decision request (C8). The closed case is offered at the next turn cycle (C7, C10).

### 8.3 What each role gets

| Role | Daily | Monthly and quarterly |
|---|---|---|
| Executive | Decision requests; early warnings | Commentary assembled |
| COO | One-name escalations; blocker chains; incidents | Roll-outs, cycle board |
| Finance | Questions on figures in one place | Close chain |
| Asset | Knock-ons on NOI and supply | Pack from locked commentary |
| Regional | Coverage gaps; one channel of regional items | Agenda builds itself |
| Property manager | One list; act from a card on a phone | Explanation written once |
| Leasing (both apps) | Beds and promises at risk | Renewal cycle |
| Living staff | Morning board; hand-offs that are acknowledged | Coverage of announcements |
| Facilities | Vendor exchange that does not stall | Turn cycle |
| Procurement | Which orders hold which work | Contract horizon |
| Partnership, investor reporting | Outside questions on the record | Pack cycle |
| Data admin | Delivery health, fault controls, stale feed reach | Noise review |
| Legal and risk | Confirmed announcements, restricted threads | Evidence chain |
| Resident, family, vendor, partner | Plain status and a place to answer, in their own app | |

### 8.4 Measures

Collected from C1 for a baseline. They describe the process and never rank people. Each needs a code, definition and fixture before it is shown. In the demo they show the mechanism, not a proven benefit.

| Measure | Why |
|---|---|
| Open exceptions with an owner; time to acknowledge and share within target | Ownership |
| Days blocked by kind; questions answered by date | Flow |
| Approval and decision age; cycle steps on time | Bottlenecks |
| Cases from a warning against after a breach | Proactive or reactive |
| Knock-ons marked not relevant; notices per person per day and share needing action | Noise |
| Announcements confirmed by date, by property | Reach |
| Incident time to first report | Response |
| Outside response time, both directions | Relationships |
| Slack: delivery failures, retries, duplicates, refused actions, items acted on from Slack, opt-outs | Integration health (strategy 18) |

## 9. Phases and combined order

Each phase ends with schema, seed with a story, pure rules with tests, endpoints and OpenAPI, screens, Winston page entries, data classification, About labels, and a walk-through between two or more sign-ins.

| Phase | Contents | Depends on | Indicative tables |
|---|---|---|---|
| C0 | A property manager per property, regional and asset manager per region, more facilities scope; RSP-01..04, 06, 07; ASK-04, 05; MTG-05; G13 | none | `app.Responsibility`, `app.ExceptionAssignment` |
| C1 | HUB, MYW, ATT, RSP-05, 08, cover, live hub (LIV-01..03), measures | C0 | `comm.Event`, `comm.Delivery`, `comm.Preference`, `comm.ChangeFeed`, `app.Absence`, `app.Mute` |
| SL1 | SIM, installation, bindings, policies, templates, outbox, worker, health; findings, exceptions and data events | C1 | section 6.6 |
| C2 | CNV, CHT, LIV-04, 05, shared threads and adapters | C1; mark key | `comm.Thread`, `.Message`, `.Mention`, `.ThreadRead` |
| SL2 | Linking, receiver, buttons, thread updates | SL1, C0, C2 | section 6.6 |
| C3 | CAS-01..08, BLK, ASK-01..03, 06, 07 | C2 | `app.Case`, `.CaseLink`, `.CaseParticipant`, `.Blocker`, `.Question` |
| C4 | ROM, BRD, DAY, proposed-app pages | C0, C2 | `app.Room`, `.Announcement`, `.Acknowledgement`, `.DayEntry`, `.Checklist` |
| SL3 | All app publishers, Share to Slack, preferences, direct messages, digests | SL2, C4 | few |
| C5 | EWS | C0, C3 | `app.HeadsUp`, `ops.KnockOnRule`, `app.KnockOnAlert` |
| C6 | INC, RES, temporary incident channels | C2, C4, SL1 | `app.Incident`, `.IncidentRole`, `.SituationReport`, `.ResidentNotice` |
| C7 | CYC, COM | C0, C1 | `app.Cycle`, `.CycleStep`, `.Commentary` |
| SL4 | Commands, shortcuts, modals, App Home, previews, channel lifecycle | SL2, C3, C5 | `slacksim.View` |
| C8 | MTG-01..04, 06; DEC with committee votes | C2, C3 | `app.MeetingAttendee`, `.MeetingTopic`, `.DecisionRequest`, `.DecisionView` |
| C9 | EXT, CNV-12 | C2; access review | `app.Publication` |
| SL5 | Simulated Slack Connect, one vendor and one university | C9, SL3 | binding flags, second workspace |
| C10 | MEM, KNW, WIN, CAS-09, health screen | all | `app.KnowledgeNote` |

Templates, event and knock-on catalogues and playbooks are pure C#. `dw` stays read-only. Rough size: about 55 new tables, 20 screens, 180 endpoints. Estimates, not measured.

### Combined order with the industry plan

Run top to bottom. Items on the same row are designed together and committed separately, in the order written.

| Step | Build | Why here | Stop for your check |
|---|---|---|---|
| 0 | Run and look at everything already built | C0 sits on it | Yes |
| 1 | **C0** | New domains and every message need owners | Database, `dotnet` |
| 2 | **C1** | Hub and inbox before anything sends or any domain raises events | Database, `dotnet` |
| 3 | **SL1** | Early visible Slack over findings and exceptions that exist | **Look at it** |
| 4 | **V0** then **C2** | Row detail panels, chart forms and mark keys designed once | Database, `dotnet`, browser |
| 5 | **SL2** | Needs owners and threads | Database, `dotnet` |
| 6 | **V1** then **C3** | Cases have something to open from | `dotnet` |
| 7 | **V2** (E25, E26, E28, then E1 to E8), wide pass then deep pass, then **C4** | Move days and deposits use places and the day book | **Look at the wide pass** |
| 8 | **SL3** | Every app and the new domains now publish | **Decision: keep going, or polish** |
| 9 | **C5**, then **C7** | Warnings and cycles over domains that exist | Database, `dotnet` |
| 10 | **V3** (E9 to E16, E27), then **C6** | Weather, water and licences need incidents and announcements | Database, `dotnet` |
| 11 | **SL4** | Commands and App Home over cases, heads-ups and incidents | `dotnet` |
| 12 | **V4** (E17 to E24, E29 to E32), then **C8**, then **C9** | Residents, buildings and vendor work need decisions and shared threads | Database, `dotnet`, access review |
| 13 | **SL5** | Only after outward publishing is governed | **Security review** |
| 14 | **V5**, then **C10** | Opportunity board, playbooks and Winston over everything | `dotnet` |
| 15 | **V6** | Entity pages, planners and process views need the records and events | Database, `dotnet` |
| 16 | **V7** | Simulation and predictions last; its events go through the hub marked as season | Reset drill |

In one line: **C0 → C1 → SL1 → V0 → C2 → SL2 → V1 → C3 → V2 → C4 → SL3 → C5 → C7 → V3 → C6 → SL4 → V4 → C8 → C9 → SL5 → V5 → C10 → V6 → V7.**

**Demonstration checkpoints:** after step 3 (cards from Mycroft), step 5 (act from Slack), step 8 (every app publishing), step 10 (incident), step 13 (outside partners).

**Rules for interleaving:**

- A domain's wide pass registers events and duties (section 5); it never inserts notices itself.
- Workbench bulk actions (V0) raise one summarised event, not one per row.
- V0 review records and C2 threads share the record anchor: agree it at the start of step 4.
- V7 seasons mark every event; Slack cards made in a season say so and are removed on reset.
- **Sign-off per step:** your `dotnet` build and tests and database step, then a browser walk-through by you.

## 10. Risks

| Risk | Response |
|---|---|
| **Scale.** Two large plans | Follow the order; each step is usable alone; the checkpoints are places to stop |
| **Alert noise**, now in two places | Action against information; caps, digests, ATT-04; not-relevant feedback; rules switchable |
| **Leak across audiences** | Fixed thread sides; adapters not migration; one policy per audience; gate tests; SL5 last with its own review |
| **Sensitive text reaching Slack** | Redaction profiles, never-list, preview, render tests |
| **The simulator used to impersonate** | SIM-06; absent outside simulated mode |
| **Simulation mistaken for a real integration** | Banner, About labels say Preview, no outbound HTTP |
| **Real Slack differs from the simulation** | Same shapes; recheck documentation each phase; say it is untested against Slack |
| **Two conversation places** (threads and Slack) drift | Records and decisions live in Campus One; links both ways; explicit copy |
| **Moving writers to the hub drops or doubles notices** | One writer at a time with tests; gate listing what is left |
| **Too much to fill in** | Defaults from map and templates; steps complete from records |
| **Measures used against people** | No rankings; process only |
| **Stale responsibility map** | Effective dates, gap screen, handover, "not mine" |
| **Free text holding personal detail** | Guidance at typing; codes on sensitive records; withdraw with history; classification first |
| **Unverified base** | Step 0 |
| **Mistaken for an emergency system** | Say so on screen; never Slack-only |

## 11. Decisions

**All sixteen were decided by you on 2026-12-22, each as recommended.** The body of the plan is written to them.

| # | Question | Decision |
|---|---|---|
| 1 | Real device push for action items? | Later, opt-in. Push stays simulated |
| 2 | Slack or other chat? | Slack, simulated at the API level |
| 3 | Outside parties as participants? | Yes, through their existing apps (4.22). Replaces the second round's new sign-ins |
| 4 | Working days for response targets? | One calendar, Monday to Friday; critical counts all days |
| 5 | Responsibility per duty or one owner per property? | Per duty, defaulted from role |
| 6 | Early warning (C5) or cycles (C7) first? | As listed; swap if month end matters more to the audience |
| 7 | Does a case replace exceptions? | No |
| 8 | Places with open discussion? | Titled threads only; no private messages. Casual chat belongs in Slack |
| 9 | May Winston read what people wrote? | Not at first; decide at C10 with evaluation cases |
| 10 | Resident notices when email and text cannot be sent? | Publish in Living; label other channels recorded, not sent |
| 11 | Build a real Slack adapter now, untested? | No. Keep the seam and contract tests |
| 12 | Who sees the simulated workspace? | Staff demo accounts see their own member view; data administrator sees all and the fault controls |
| 13 | Allow "Add to Campus One" as an exception to the strategy's no-ingestion rule? | Yes: one message, chosen by a person, attributed |
| 14 | Collaboration in the five proposed apps? | Illustrative pages only until each has accounts |
| 15 | Carry old comment stores into threads? | Staff-only ones yes; audience ones by adapter |
| 16 | Stop for review after step 3? | Yes: check the Slack demonstration before building on it |

**Suggested start:** step 0, then C0. It is the smallest phase, fixes real defects (G1, G3, G4, G8, G11, G13) and everything relies on it.
