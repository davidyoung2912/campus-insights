# Winston everywhere: guidance and help on every page, for every persona

| Part | Scope | Status |
|---|---|---|
| X0 | Foundations: page context, server page catalogue, launcher | built, including the docked panel from 1024 px |
| X1 | Reads for every page, widened `metric_lookup` | built (investor and legal pages deliberately not readable) |
| X2 | Proposal framework and the no-risk kinds | built: note, save view, download a table, scenario, reset Home. Filter and display preference kinds are left to the context bar and Settings |
| X3 | Proposals that create shared records | built: action (form), comment, exception update, meeting-pack item, report draft, partner issue, gate evidence, bulk actions (up to 10) |
| X4 | Proactive layer | built, including leasing pace and NOI items (digest is a once-a-day line on Home, not a stored notification) |
| X5 | Persona packs | built except restricted-scope tools: packs for 16 roles, help without `AI.USE`, Winston in each introduction; approver briefings are the briefing items |
| X6 | Guided tours and field help | built: step-through with outline of the part named (wide screens only); hints on action, scenario and report forms (there is no saved-view form) |
| X7 | Governance, evaluation, measurement, kill switch, audit, docs | built: switches, use report, tests, docs, `/me/winston`, audit `via` marker. Not done: accessibility pass in a browser and screen reader |

Resume from this file. It builds on `docs/ask-winston-drilldown-plan.md` (W0 to W6, built).

## What shipped (X0, X1, X3 partly, X4 partly)

Decisions taken with the recommended answer: sheet entry point (decision 1, but a centred dialog on every size; the docked right panel from 1024 px is not built), about eight tools (2), client calls the existing endpoint (3), deterministic layer for every role (4), nothing stored on the server (5), no standing instructions (6), dismissals per device (5, 10: briefing before tier 2 forms).

Changes from the plan:

- **No per-screen `useWinstonContext`.** The launcher derives the page from the route (`features/assistant/logic/winstonPages.ts`, matched against the server catalogue's route patterns) and the property from the route parameter, so a screen cannot forget it. A gate (`src/gates/winston.test.ts`) fails when a routed screen has no catalogue entry or the catalogue names a route that does not exist.
- **Catalogue**: `Domain/WinstonPageCatalogue.cs` (29 pages: title, route pattern, required permissions, the dashboard `page_snapshot` can read, starter questions, a fixed help text). `GET /winston/pages` returns the entries the person's permissions allow; `/ai/ask` takes `context.page.pageCode` and answers 422 for an unknown or unpermitted code alike (`WinstonPageRules`). The field is `pageCode`, not a key, because `src/gates/identifiers.test.ts` reserves `*Key` for internal keys.
- **Tools** (now eight, `AiToolNames.Approved`): `page_snapshot` (performance, finance, facilities, marketing, through `IDashboardService`, `IFinanceDashboardService` and `IFacilitiesDashboardService`, so the page and Winston cannot disagree; the page's own permissions are checked), `glossary_lookup` (any registry code, quoted), `how_do_i` (the catalogue's fixed help text for a page), `work_queue` (the person's assigned actions, overdue first, and optionally open exceptions). All arguments are enums; the toolbox still has no write dependency. Use case AI-UC-05 covers them.
- **Not built in X1**: widened `metric_lookup` (any registry code). `page_snapshot` covers the headline measures of four pages instead; development, partnerships, investor, legal, asset, procurement, work approvals and home variants are not readable yet. Approvals are not in `work_queue`.
- **Offline routing**: `OfflineAiModel.PlanPage(question, page)` routes guidance first (what am I looking at, what does a term mean, how do I, what needs me, what can you do), then falls back to `Plan`. Refused words still apply first. Every starter question on every page is tested to have a plan.
- **Launcher**: a Winston button in the top bar when the person has `AI.USE` and `PORTFOLIO.READ` and the page has a catalogue entry (not on Ask Winston itself); `features/assistant/ui/WinstonSheet.tsx` (lazy) opens with the page's starters, a question box and the answer cards (`TurnCard.tsx`, extracted from the Ask Winston screen). The sheet closes when the route changes.
- **Briefing (X4, rules only)**: `Domain/WinstonBriefing.cs` (critical and high open exceptions, overdue actions, actions due within 3 days; at most five items; constants in `WinstonBriefingParameters`, untuned), `Services/WinstonBriefingService.cs`, `GET /winston/briefing` (`PORTFOLIO.READ`, no model, no key). Client: `shared/winston/` (`WinstonBriefing.tsx` on both Home variants and as the inbox on Work, which also lists dismissed items; dismissals in `deviceStorage` by item code, which changes when the situation does). An exception item offers Draft an action, which opens the New action dialog prefilled from the exception (`draftState.ts`, router state, public ids only); the person reviews and saves, so there is no new write path.
- **Not built in X4**: approvals waiting, stale or failed data, report schedules due, expiring grants, the daily digest notification.

## What shipped next (close-out of the gaps, 2026-12-07)

- **Reads**: `metric_lookup` takes any registry `code` and returns the card the page itself draws for it (domain to page table in `AiToolbox`); a metric with no card says so. `page_snapshot` adds asset, procurement, development and partnerships. Investor and legal stay unreadable until someone decides a model may see them.
- **Briefing**: datasets needing attention (`ADMIN.DATA`), reports awaiting approval (`REPORTS.APPROVE`), delegations to decide, grants expiring or overdue for review (`ADMIN.ACCESS`). A source the person cannot read is skipped, never shown as zero. The report count is the approvals list, which can include the person's own report. Development gates, property targets, report recipients and report schedules due are not sources.
- **Proposals**: `Domain/WinstonProposals.cs`, `POST /winston/proposals/preview` (writes nothing), `ProposalReview.tsx`; Confirm calls the existing endpoint. Differences from the plan: the preview uses its own field rules, not a dry run of the target endpoint's validators; no idempotency key on these confirms; the text is typed by the person, so nothing is labelled as drafted by Winston; the target write's audit event does not note Winston.
- **Counts**: `ops.WinstonProposalCount` (`OFFERED` means the review was opened), `GET /ops/winston-use`, a card on Data health. Switches: `Winston:Enabled`, `Winston:DisabledKinds`.
- **Docked panel**: `shared/ui/DockPanel.tsx`, not modal.

### Run this

1. `dotnet build server/CampusInsights.sln`
2. `dotnet test server/CampusInsights.sln` (new: `WinstonProposalTests`; extended: `WinstonGuidanceTests`, `WinstonBriefingTests`, `AiTests`)
3. `db/01-schema.sql` (re-runnable; adds `ops.WinstonProposalCount`). No seed change. Then `db/03-roles.sql` (grants the API role INSERT and UPDATE on the new table).

## Second pass (2026-12-07)

- **Plain mode** reads any metric a value question names, by name or code (`metric_lookup` `code`), and a definition by code.
- **Briefing** adds leasing pace behind last year and NOI under budget (thresholds in `WinstonBriefingParameters`, untuned); the report approval count leaves out the person's own reports.
- **Ask Winston buttons** (`shared/winston/AskWinstonButton.tsx`, fixed questions in `askQuestions.ts`): Explain on a headline figure, Why? on a property ranking row, exceptions and actions pages. Table rows have no links, so none there.
- **Proposals**: save view, download a table and report draft on the leasing, finance, facilities, marketing and procurement pages; the review reads the dashboard again to list its tables. Performance uses the leasing dashboard whichever view is showing.
- This pass needs `dotnet build` and `dotnet test`; no SQL change.

## Third pass (2026-12-07)

- **Steps:** save a what-if scenario (Analysis), reset Home to the role layout (Home), raise a partner issue (Partnerships), add stage gate evidence (Development), create up to 10 actions from open exceptions (Work). Bulk is one review sheet: each ticked exception gets its own action with an editable title, and a retry does not repeat one already made.
- **Reset Home** replaces the planned "arrange Home" step: arranging is already on Home itself.
- **Audit:** a confirmed step sends `x-winston-step`; `AuditVia` adds `via: WINSTON` to the event. The client asserts it, so it records how a change started and grants nothing. A drafted action saved through the New action form is not marked, nor is any change whose endpoint writes no audit event.
- **Address:** `/me/winston`; `/me/assistant` redirects.

### Next

Restricted-scope tools (needs the decision on investor and legal data), and the browser, screen reader and model-key checks.

## Fourth pass (2026-12-07)

- **Typed requests** (`shared/winston/typedStep.ts`): a command at the start of a sentence opens the matching step in the sheet and is not sent as a question. Fixed wording only; the full Ask Winston screen does not do this.
- **More steps:** submit a report, ask for a recipient, schedule a report (Reports); change an action's status, due date or owner; mark notifications read (up to 100, Work); start a forecast version (Analysis); record a meeting as held (Meetings). This replaces the "Next" list above where they overlap.
- **Review checks the record** (`Services/WinstonProposalCheck.cs`): reachable and in the right state. Not checked: saved view, scenario, forecast version and table steps, which have no record yet.
- **Demo script and About pages** now cover Winston.
- **Code review** of the four passes fixed: one failing briefing source blanked the whole briefing; focus was lost when a step opened; a finished step could not be reopened by typing; ratio, hour and score units would have been rounded to whole numbers (no headline card used them yet). The review was a read of the riskier files, not a line-by-line audit, and nothing has run in a browser.
- Built and tests passing (your run); no SQL change.

## Fifth pass (2026-12-07)

- **Follow-ups** (`Services/Ai/AiFollowUp.cs`, `features/assistant/logic/followUp.ts`): a question opening with "and", "what about", "how about", "same" or "then", a bare "why", or "the next property" is read against the last standalone question and its property. Only that is carried, in memory, and nothing is stored. "Next property" walks the comparison ranking, furthest behind first, and stops at the end of the list the tool reads. A property named in the question is matched in the browser against the person's own list, on first questions too. A follow-up that changes only the period ("and last month?") keeps the previous period.
- **Typed details:** words after a colon fill the title or note, "save this view as West" names it, and "resolve" or "dismiss" picks the exception status.
- Built and tests passing (your run); no SQL change.

## Summary

Today Winston is one page (`/me/assistant`) the person has to go and find, with a handoff from chart observations. The aim is the opposite: Winston is already there on every screen, knows what the person is looking at and what their role is for, says the useful thing without being asked (briefly, and only from rules we can check), and when the useful thing is "do this", offers to do it in one confirmation.

Three jobs, in order of how much time they save:

1. **Guide**: orient, explain, point. "What am I looking at, is it good, what should I open next, what does this term mean, how do I do X here." Mostly deterministic, free, works with no key.
2. **Offer to act**: turn a finding into a prepared step the person reviews and confirms: create the action, comment, save the view, draft the report, add to the meeting pack, export the table. Winston prepares; the person (and the existing endpoint, under the person's own permission) commits.
3. **Look out for you**: the morning briefing, what is waiting for your approval, what slipped, what is stale. Computed by rules over data the person can already see, shown when they arrive, never pushed outside the app.

What stays fixed (CLAUDE.md, `AiPolicy`, `AiTests`): Winston reaches data only through governed, parameterised tools that run as the signed-in person; no raw SQL; **Winston has no write path**. "Take action" is therefore designed as **propose, review, confirm through the existing endpoint**, never "Winston writes". Approvals, publishing, access decisions and anything with a four-eyes rule are never executed by a proposal; Winston can only brief the approver and open the review screen.

## What the code does today

- One screen: `src/features/assistant/ui/AssistantScreen.tsx`, reached from Me, Analysis and the chart panel. Nothing in the app frame offers Winston: the top bar has persona, Search and Help only (`src/app/shell/Shell.tsx:64-73`).
- Page knowledge: none on the server. A question carries a property or region and, since W2, an optional chart (`AiChartRules` in `Domain/AiPolicy.cs`, `AiAskContextRequest` in `Contracts/AiContracts.cs`). The client has per-page tips (`src/shared/tips/tipCatalogue.ts`, `TipCard.tsx:13`, mounted by `PageHeader.tsx:19`) and per-role introductions (`src/features/persona/domain/personaIntros.ts`, 15 roles), which are exactly the guidance content Winston needs, held as client data.
- Tools: four, all through scoped services (`Services/Ai/AiToolbox.cs:35`): `metric_lookup` (occupancy and finance values, the occupancy baseline), `variance_contributors` (occupancy and the NOI bridge), `property_comparison` (occupancy and NOI against budget), `exception_summary`. Nothing reads leasing pace, renewals, facilities, marketing, procurement, development, partnerships, investor, legal, data health, reports or approvals. Approved list `Domain/AiPolicy.cs:44`; the "no write, no free text, no connection" guards are `AiTests.cs`.
- Who may use Winston: `AI.USE` (seed `db/seed/01-synthetic-seed.sql:793`) is held by 12 roles. **INVESTOR_REPORTING, LEGAL_RISK, UNIVERSITY_PARTNERSHIP and DATA_ADMIN have none**, because their data is reached through restricted grants (`app.fnAllowedProject|Agreement|Vehicle`) that no tool uses yet.
- Per-persona configuration already exists and is the right home for Winston's per-role setup: `Domain/WorkspaceCatalog.cs` (versioned: home dashboard, widget keys, tabs, permitted actions) and `WorkActions` there (`action.create`, `action.update`, `exception.update`, `report.export`).
- The raw material for proactive help already exists: the exception rules engine (`Services/ExceptionRuleService.cs`), the chart observation rules (`src/shared/widgets/logic/chartInsight.ts`, `chartNextSteps.ts`), data-quality and freshness (`DataOpsService`), the approval queues (`/reports/approvals`, development gates, targets, access delegations, recipients), notifications (`/notifications`), and the Home briefing sentences built server-side (for example `DashboardBuilder.Executive`).
- The raw material for acting already exists as endpoints, all permissioned, audited and idempotent where it matters. The write surface a proposal could prepare: `POST /actions`, `PATCH /actions/{id}`, `POST /actions/{id}/comments`, `POST /exceptions`, `PATCH /exceptions/{id}`, `POST /annotations`, `POST /saved-views`, `POST /exports/table`, `POST /reports`, `PATCH /reports/{id}`, `POST /reports/{id}/submit|exports|recipients`, `PUT /reports/{id}/schedule`, `POST /meeting-packs`, `PUT /meeting-packs/{id}`, `POST /forecasts/scenarios`, `POST /forecasts/versions`, `PUT /me/preferences`, `PUT /me/dashboard-layouts/{persona}`, `POST /partnerships/{id}/issues`, `POST /development/projects/{id}/gates|evidence`, `POST /properties/{id}/targets`. Approve, reject, publish, review, delegate and recover endpoints exist too and are **out of bounds** for proposals (see tiers).
- Draft prefill pattern already shipped: Draft an action navigates to Work with the title in router state (`WorkScreen.tsx`, `NewActionDialog.tsx` `draftTitle`); the New action dialog also takes `fromException`.
- The cost controls already exist: `AiLimits` (30 questions an hour, 60,000 tokens a day per person, 1,000,000 system tokens a day), the offline fallback (AI-010), usage counts only (`ops.AiUsage`), audit of every question.

## Design

### Principle: a deterministic spine, a model on top

Most of the value is not language. Knowing the page, ranking what needs attention, preparing the right form, and finding the approval waiting are rules over data we already compute. Build those as pure, tested, key-free code (the same shape as `chartNextSteps.ts` and `AiNextSteps`). The model's job is to word things, answer free questions through the same tools, and draft text a person will edit. Consequences: it works in the offline demo, it costs nothing to show a suggestion, and every suggestion can be unit tested against a fixture.

### 1. The page context (X0)

Every routed screen declares what it is, with a small hook (`useWinstonContext`) mounted by `PageHeader` so a screen cannot forget it:

```
{ pageKey, entity?: { type, publicId }, scope: { propertyId?, regionId? },
  period?: { from, to }, metrics?: [registry codes], selection?: { chart?, rowLabel? } }
```

- `pageKey` comes from a **server catalogue** (`Domain/WinstonPageCatalogue.cs`, pure, versioned like `WorkspaceCatalog`): one entry per page with its title, the tool reads that describe it, the starter questions, the proposal kinds it may offer and the permission each needs. The client sends the key; the server checks it against the catalogue (an unknown key is a 422, as with chart context today).
- Entities are public GUIDs only, and are resolved and scope-checked in the data layer exactly as the page itself does it. Labels the person sees are quoted data in the prompt, never instructions (W2 rule).
- The same context object replaces the one-off chart context from W2; a chart selection becomes `selection.chart`.

### 2. The launcher (X0)

- A Winston button in the top bar (`Shell.tsx`), beside Search and Help, shown only when the person has `AI.USE` plus the page's own read permission. It opens a bottom sheet on phone and tablet and a docked right-hand panel from 1024 px (decision 1), built on `useDialog`/`Dialog` (focus trap, Escape closes, reduced motion respected). It never opens by itself.
- The sheet opens with **what Winston can do here**, not an empty box: page-specific starter questions from the catalogue, the page's top suggestions (X4) and any prepared steps. Typing is optional.
- Inline "Ask Winston" entry points go where a question naturally arises: a KPI card (explain this number), a table row or ranking row (why is this one low), an exception (what should I do), an action (what is next), a chart observation (W1, already built), a report row (is this ready), a form (help me fill this in). Each one passes its own context, so the question is already asked.

### 3. Reads for every page (X1)

Today four tools cover occupancy and NOI. Hand-writing a tool per metric group does not scale and keeps the "four tools" promise false. Instead add a small number of **generic, table-driven** tools, still enumerated and scoped:

| Tool | What it does | Why it scales |
|---|---|---|
| `page_snapshot` | `pageKey` (enum from the catalogue) -> a compact projection of exactly what that page's dashboard shows: KPI values with status and certification, top rows, the page's own observations, as-of and quality. Built by the existing dashboard services as the signed-in person. | One tool covers every dashboard (Home variants, Performance, Finance, Facilities, Procurement, Marketing, Asset, Development, Partnerships, Investor, Legal) and can never disagree with the page. |
| `metric_lookup` (widened) | Any `MetricRegistry` code the person's permissions allow, with numerator, denominator, target, prior and status. A table maps registry domain to the permission that unlocks it. | The registry already records domain, definition and certification. |
| `glossary_lookup` | A metric or term code -> its approved definition, formula and caveat (`MetricRegistry`, glossary data). | Definitions are quoted, never recalled by a model. |
| `how_do_i` | A fixed help corpus (the tips, the persona introductions, the demo script) -> the steps for a task on a page. | Retrieval over our own product help only; no document store, no free web. |
| `work_queue` | The person's open actions, exceptions, approvals waiting and notifications, ranked by the existing rules. | The basis of "what needs me". |

Offline mode (`OfflineAiModel.Plan`) routes the same intents by keyword and page, so every page works with no key. `exception_summary` stays. The product copy that says "four fixed tools" (About site, tips, persona text) changes to "a short list of fixed tools" in the same part (decision 2).

New tools keep the existing invariant that `AiTests` enforces: enumerated arguments, a thin call to an existing scoped service, no free text, no query, no write.

### 4. Proposals: how Winston "takes action" (X2, X3)

A **proposal** is a typed, prepared step the server returns and the person confirms:

```
{ proposalId, kind, title, summary, tier, effect: NAVIGATE | DRAFT | WRITE,
  params: { ...typed, public ids only }, requires: permission, preview: [lines] }
```

How it works:

1. The server builds proposals by fixed rules over what the tools returned and the page context (like `AiNextSteps.Build`). The model may supply **text** (a title, a note body, a description) which is length-capped and labelled "drafted by Winston"; it never supplies the kind, the route, the endpoint or an id. A kind outside the catalogue cannot exist.
2. `POST /winston/proposals/preview` (new, read only) re-validates the parameters with the target endpoint's own validators (dry run) and returns the preview: what will be created, where, for whom, and what it will not do. It writes nothing.
3. The client shows **Review and confirm**: editable fields, the preview, Confirm and Cancel. **Confirm calls the existing endpoint** (`POST /actions` and so on) with the person's own token and an idempotency key. Authorization, scope, validation, audit and four-eyes rules are therefore exactly what they are today; Winston added no new way in. This keeps the `AiTests` guarantee that nothing in the Winston code can write (decision 3 records the alternative).
4. The audit event for the write notes it was prepared by Winston (`via`), and a small `ops.WinstonProposal` row records only the kind, offered, confirmed or dismissed, and the page (counts, no content), so we can measure value and tune.

**Risk tiers** (what Winston may propose, and what it may never):

| Tier | Meaning | Kinds | Confirmation |
|---|---|---|---|
| 0 | Move around | open a view, a property, an exception, a report; apply a filter or period; switch comparison; scroll a table to a row | none: a link |
| 1 | Personal state only | save the view, annotate a point, export the table (server-side), save a scenario draft, set a preference or arrange Home | one tap |
| 2 | Shared records | create an action (prefilled from an exception, a gap or an observation), comment on an action, update an exception, create a report draft, add a view to a meeting pack, raise a partner issue, add gate evidence | review sheet, editable, then Confirm |
| 3 | Governed decisions | approve or reject a report, target, gate, recipient or delegation; publish or review a forecast version; certify a metric; recover a dataset; delegate access | **never executed from a proposal.** Winston briefs the approver (what changed, what is waiting, who asked) and opens the review screen. |
| 4 | Standing instructions ("watch this and tell me") | recurring watches, auto-actions | not in this plan (decision 6) |

Bulk: "create actions for these five properties" is five Tier 2 proposals under one review sheet (at most 10), each re-validated, each confirmed together or one by one. Nothing runs in the background.

### 5. The proactive layer (X4)

- **Winston's briefing**, a widget at the top of Home for every persona: three to five items, each one sentence, each with a one-tap next step. Sources are rules over existing results: new or worsening exceptions in scope, leasing pace behind prior year, an NOI month under budget, stale or failed data, overdue or soon-due actions, approvals waiting on this person, report schedules due, access grants expiring. Ranked by severity and recency; the same item never repeats once dismissed (dismissals and snoozes kept per device in `deviceStorage`, not on the server).
- **Suggestion inbox**: the same items as a list on Work, so nothing is lost when the briefing rolls.
- **Daily digest**: one in-app notification at first sign-in of the day summarising the briefing (in-app only; email and push are still out of scope, REP-009).
- No model call is needed to show any of it. "Write this up for me" and "explain this" are the on-demand model steps and are budgeted as a question.
- Anything Winston says proactively carries the evidence link, as-of and status line, like every answer.

### 6. Persona packs (X5)

Each role gets, in `WorkspaceCatalog` (so it is versioned with the rest of the workspace): its starter questions per page, its **jobs to be done** (the three things Winston should make fastest), the proposal kinds it may be offered, and a voice note for the prompt (the Executive wants one line and the number; the Property Manager wants the next task; Finance wants the basis and status stated). Role differences are about emphasis, never about access: what Winston can read and propose is always the person's own permission.

| Persona | Winston's top three jobs |
|---|---|
| Executive | Morning brief in a minute; "what changed since the last board" with the property behind each move; turn a worry into an assigned action; draft the meeting pack from the live views |
| COO / Operations | Which properties need me today; chase an exception to an owner and a date; weekly operations summary from the queues; draft the actions for the three worst properties |
| Finance | Explain the NOI bridge and variance in words with basis and status; flag unmapped accounts and unclosed months before close; prepare the board finance report draft; reconcile "why did this month move" |
| Asset Manager | Watchlist triage: which asset and why; underwriting variance and DSCR in words; draft the asset report; open the capital project behind a variance |
| Regional Manager | Rank my properties and say what is different about the weakest; draft the regional action list; prepare the regional review pack |
| Property Manager | "What do I do first": today's exceptions and actions in order; fill the action from the exception in one tap; leasing pace against last year with the next lever; explain a figure to a resident-facing colleague |
| Leasing Manager | Where pace slips and by how much; renewal and rent-realisation reading; which lead channel to push; draft the weekly leasing note |
| Analyst | Answer a question with the working shown; build and save the view; export the table; set up a scenario from a sentence; show the metric definition and its caveats |
| Marketing | Which channel fills beds, not just leads; cost per lease by channel in words; draft the channel review |
| Facilities | Backlog by age and SLA, where work is stuck; create the work-order follow-up action; turn-cycle and availability exposure |
| Procurement | Vendor concentration and SLA in words; expense variance by property; draft the vendor review action |
| Development | Project cost and schedule against underwriting; the gate that is blocked and what evidence is missing (prepare the evidence record, never the approval); critical milestones this month |
| University Partnership | Obligations due and overdue per agreement; prepare the issue or the partner pack draft; what evidence is missing |
| Investor Reporting | Capital and distributions in plain language per vehicle, never added across currencies; prepare the report draft for approval |
| Legal and Risk | The obligation register: due soon, overdue, missing owner; prepare the follow-up; open the document record (dates, owners and statuses only, never content) |
| Data Admin | Data health in words: what failed, what is stale, who is affected; open the pipeline run; the exception rules that fired; access review prompts (the decision itself is a Tier 3 screen) |

For the four roles without `AI.USE`, enabling Winston needs tools that read through their restricted scopes (`fnAllowedProject`, `fnAllowedAgreement`, `fnAllowedVehicle`, the legal register) and a decision that a model may see that data at all (decision 4). Until then they still get the **deterministic** layer (briefing, suggestions, proposals, page guides), because that needs no model and no `AI.USE`.

### 7. Page by page (what Winston guides, what it offers)

"Offer" means a proposal at the tier shown; "needs" is the read it depends on (all through scoped services).

| Page | Guide | Offer | Needs |
|---|---|---|---|
| Home (each persona's cockpit) | the briefing sentences, what changed, what needs me | open the item; create the action (T2); add to the meeting pack (T2) | `page_snapshot`, `work_queue` |
| Performance | leasing and occupancy reading, pace against last year, the property behind a number | open the property; save the view (T1); create an action from a gap (T2); export (T1) | `page_snapshot`, widened `metric_lookup` |
| Property page | this property against peers and its own history; inventory mix reading | action prefilled with the property; annotate a point (T1) | snapshot, `variance_contributors` |
| Finance and Finance property | NOI, bridge, aging, forecast quality; basis and status stated | open the bridge category; draft the report (T2); create an action on a variance (T2) | snapshot, NOI tools (built) |
| Facilities, Procurement, Marketing | backlog, SLA, vendor concentration, channel cost in words | action; export; open the worst property | snapshot |
| Asset, Development, Partnerships, Investor, Legal | watchlist, project cost and schedule, obligations, ownership position, register | evidence record or issue (T2); report draft (T2); open record | snapshot (restricted scopes: X5) |
| Work: actions | what is next, what is overdue, what is blocked | comment (T2); update status or due date (T2); reassign (T2) | `work_queue` |
| Work: exceptions | why it fired, severity, exposure, the usual response | create the action prefilled (T2); update the exception (T2) | `exception_summary`, rule text |
| Work: notifications | group and rank; ignore what is noise | mark read (T1) | `work_queue` |
| Analysis (forecast, scenarios, accuracy) | what the baseline says and how sure it is; what a scenario assumes | save the scenario (T1); create a version draft (T2); publish stays T3 | forecast reads (built) |
| Reports | is this ready, who must approve, what is missing | submit for approval (T2); add a recipient request (T2); schedule (T2) | report status, approvals |
| Approvals (reports, gates, targets, recipients, delegations) | what changed since last time, who asked, what the evidence shows | **open the review screen only** (T3) | `work_queue` approvals |
| Meetings | agenda from live views; what changed since the last meeting | add the view; record held (T2) | snapshot |
| Search | turn a sentence into the right page and filter | open it (T0) | page catalogue |
| Data health, Governance, Access | what is stale or failed and who is affected; assumptions in force; who is inactive or expiring | open the run; service notice draft (T2, admin); never decisions | data health |
| Glossary and metric popovers | the definition in plain words, the formula, the caveat | open the metric page | `glossary_lookup` |
| Me, Settings | how to arrange Home, set text size, themes | apply the setting (T1) | none |
| Welcome and first use | introduce the role, offer the guided tour | start the tour (T0) | persona intro data |

## Phases

1. **X0 Foundations.** `WinstonPageCatalogue` (server, pure), the page context contract and its validation (supersedes the W2 chart context, which becomes `selection.chart`), `useWinstonContext` mounted by `PageHeader`, the top-bar launcher and sheet or panel, catalogue starters (no new tools yet). Exit: every routed page opens a Winston sheet that names the page and offers its starters; a missing catalogue entry fails a test (a guard like `gates/` that reads the route table).
2. **X1 Reads.** `page_snapshot`, widened `metric_lookup`, `glossary_lookup`, `how_do_i`, `work_queue`; offline routing; keep `AiTests` green (enumerated args, no write). Exit: for each of the 15 personas, a golden question per page answered correctly offline; the "four tools" copy updated.
3. **X2 Proposals, tiers 0 and 1.** The proposal contract, `AiProposals.Build` (pure), `POST /winston/proposals/preview`, the Review sheet, `ops.WinstonProposal` outcome counts. Kinds: open, filter, save view, annotate, export, scenario draft, preference. Exit: each kind has a build test, a permission-matrix test (offered only when the person holds the permission) and a no-write guard on the builder.
4. **X3 Proposals, tier 2, and form prefill.** Action, comment, exception update, report draft, meeting-pack item, partner issue, gate evidence; bulk review sheet (max 10); prefill through router state (the pattern shipped in W4). Model-drafted text is labelled and must be edited or confirmed. Exit: the dry-run preview matches what the real endpoint then does for every kind.
5. **X4 Proactive layer.** The suggestion rules (pure, per source), Winston's briefing widget on every Home variant, the inbox on Work, the daily digest notification, per-device dismissals. Exit: each rule has a fixture; a person with nothing to do sees an honest "nothing needs you".
6. **X5 Persona packs.** Starters, jobs, voice and allowed kinds per role in `WorkspaceCatalog` (bump versions); approver briefings (Tier 3 as navigation only); restricted-scope tools and the decision on `AI.USE` for the four roles. Exit: each persona's first-sign-in introduction lists its Winston features (and only those it has).
7. **X6 Guidance.** Guided tours (fixed steps with highlight, from catalogue data, `how_do_i` as the text source) and field-level help on the New action, report, scenario and saved-view forms. Exit: a tour per persona's first job; keyboard and screen reader walkthrough.
8. **X7 Governance and measure.** Evaluation set per page and per kind (`AiEvaluationTests`, `docs/ai-evaluation.md`), the Winston use report on Data health (offered, accepted, dismissed, estimated time saved, constants flagged untuned), a server kill switch per kind and overall, accessibility audit entry, `CLAUDE.md` and About-site updates, route rename if chosen. Exit: the production-readiness review lists Winston.

Order rationale: X0 and X1 deliver visible value on every page with no writes; X2 and X3 are the "take action" promise and need those foundations; X4 is the biggest time saver but needs the reads and the rules to be trustworthy first.

## Risks and how the design answers them

- **Winston proposes something wrong and the person clicks through.** Tier 2 shows an editable review with a preview from the endpoint's own validators; model text is labelled drafted; nothing runs without Confirm; the proposal contains only fields the person could type themselves.
- **A proposal becomes a back door.** Confirm uses the existing endpoints with the person's token, so permission, scope, four-eyes and audit are unchanged. A permission-matrix test and a test that the proposal builder has no write-capable dependency guard it. Tier 3 is navigation only, by catalogue, not by judgement.
- **Prompt injection through data.** Property names, labels and note text are quoted data in the user turn and in tool results; the tool list and the kind catalogue are fixed whatever they say (W2 and W6 tests extend to every new tool and kind).
- **Over-claiming a reading.** Same labelling as today (Fact, Interpretation, Suggestion), plus the as-of and status line; proactive items state their rule ("pace is 4 points behind last year") rather than a cause.
- **Noise and nagging.** At most five briefing items, no pop-ups, nothing opens by itself, dismissals are remembered, a quiet day says so.
- **Cost.** The deterministic spine is free; the model is on demand and budgeted (`AiLimits`); `page_snapshot` is compact and built once per request; offline mode covers everything for a demo.
- **Privacy.** No conversation or proposal content stored on the server (counts and kinds only); no internal key anywhere (`IdentifierExposureTests`, `src/gates/identifiers.test.ts` extended); restricted-scope roles get nothing until their scoped tools exist.
- **Accessibility.** The launcher, sheet and review use `useDialog`; announcements for new suggestions are polite and batched; every action reachable by keyboard; the docked panel never traps focus; reduced motion respected; contrast checked for the new surfaces (`npm run contrast`).
- **Trust erosion if it is wrong in front of an executive.** Everything Winston states comes from a tool result shown under "Where this comes from"; the page and Winston read the same service, so they cannot disagree.
- **Scope creep into autonomy.** Tier 4 is explicitly out. No background writes, no auto-approval, no outbound messages.
- Untested in a browser, as with all front-end work in this project.

## Open decisions (recommendations first)

1. **Entry point.** Bottom sheet on phone and tablet and a docked right panel from 1024 px, opened from a top-bar button (recommended), or always a full-page route as today?
2. **Tool count.** Grow from four to about nine generic tools and retire the "four fixed tools" wording (recommended), or keep four by overloading existing tools with more `measure` values as W3 did? Overloading stops being honest past a few more.
3. **Who executes a confirmed proposal.** The client calls the existing endpoint (recommended: no new write path, `AiTests` unchanged) or the server executes it through a `/winston/proposals/{id}/confirm` endpoint (one round trip, but a new write path in the Winston namespace and the guard test would need rewriting).
4. **The four roles without `AI.USE`.** Give them the deterministic layer now and the model later once scoped tools exist (recommended), or hold all of it?
5. **Should suggestions be stored?** Recommended no: computed on request, dismissals per device. Storing allows "since you last looked" across devices but adds data to govern.
6. **Standing instructions** ("tell me if pace drops below X"): out of this plan. Needs a scheduler, storage and a notification contract. Worth a separate plan if the briefing proves valuable.
7. **Model-drafted text in shared records** (comments, report notes). Allow with a visible "drafted by Winston" label and a forced edit step (recommended), or never allow it into a shared record?
8. **Showing time saved to the person.** Recommended: only in the admin use report with untuned constants; do not show an individual a "minutes saved" figure.
9. **Route and name.** Keep `/me/assistant` and move to `/me/winston` with a redirect in X7 (recommended), and rename the remaining About pages from "the governed assistant" to Winston.
10. **Where the first value lands.** Recommended order after X0 and X1: the Home briefing (X4) before the tier 2 forms (X3), because a briefing helps every persona on every sign-in while form prefill helps only the moment of acting. Confirm or reverse.

## First step when approved

X0 alone: the page catalogue, the context hook, the launcher and sheet with starters. It is front end plus one pure server catalogue and one validation rule, adds no tool and no write, and every later part hangs from it.
