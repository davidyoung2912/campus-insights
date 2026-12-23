# Tool expansion: a useful drawer on every page of every app

| Phase | Scope | Parts | New tools | Status |
|---|---|---|---|---|
| TE0 | Framework: context, rows, handoffs, inputs, drawer for many tools | 5 | 0 | **built** |
| TE1 | Tools that follow the selection, on every list and record | 3 | 14 | **built** |
| TA0 | App framework: the other ten apps get page-aware tools | 4 | 0 | **built** |
| TA1 | Campus Living, residents | 3 | 38 | **built** |
| TA2 | Campus Living, team and roommates | 3 | 34 | **built** |
| TE2 | Reviews: leasing, residents, market | 4 | 51 | **built** |
| TE3 | Reviews: money, buildings, people, risk (stop after part 3) | 6 | ~62 | **built** (62 tools) |
| TA3 | Campus Family | 3 | 27 | **built** |
| TA4 | Campus Leasing, visitor to lease | 2 | ~23 | **built** (23 tools) |
| TA5 | Campus Leasing, team | 3 | ~31 | **built** (31 tools) |
| TE4 | Insights: home, performance, property, finance, asset, development | 3 | ~30 | **built** (25 tools) |
| TE5 | Insights: operations, commercial, residents, partners, legal, data | 3 | ~25 | **built** (25 tools) |
| TE6 | Insights: engines, DataScope, records, findings | 2 | ~15 | **built** (14 tools), waiting on `dotnet build` and `dotnet test` |
| TE7 | Work (stop after part 3) | 6 | ~55 | **built** (54 tools), waiting on `dotnet build` and `dotnet test` |
| TE8 | Me, governance, Mycroft, Winston admin | 3 | ~32 | all 3 parts **built** (30 tools), waiting on `dotnet build` and `dotnet test` |
| TA6 | Campus Crew | 3 | ~34 | not started |
| TA7 | Campus Connect | 2 | ~20 | not started |
| TA8 | Proposed apps and preview personas | 3 | ~50 | not started |
| TZ | Close-out: pins, introductions, tips, About, docs, accessibility | 2 | 0 | not started |

**Resume here:** TE8 is built. It waits on `dotnet build` and `dotnet test` in `server/`; no script changed. After that, take the next phase in the status table.

**TE8 part 3, what shipped differently:**
- 9 tools (`Metrics/MeToolCalculators.Mycroft.cs`), all for the data administrator. **Threshold what-if** reads the findings already recorded (30 newest of one monitor) and says it is not a backtest.
- **Noisy rules** reads the newest 200 findings at most. **Delivery failure triage** reads the failures listed (25 at most); replay stays on the delivery page.
- Six more read-only views: `IMycroftHealthReader`, `IMycroftConsoleReader`, `IMycroftRuleListReader`, `IMycroftSettingsReader`, `IMycroftActivityReader`, `ISimulatorReader`.

**TE8 part 2, what shipped differently:**
- 8 tools on the server (`Metrics/MeToolCalculators.Admin.cs`), and **What does this dataset touch?** is now on Governance too.
- Cut: **Row count before export** (‡): no read gives the count without running the export (backlog). **List summary** counts the rows on screen.
- **Reviews per week** counts grants you may review that are never reviewed or older than the review cycle.
- **Coverage gaps and concentration** lists people by name with a count of duties; it ranks nobody.
- **Recipient problems** and **Next runs** read your own reports only (20 at most).
- Five more read-only views: `IAccessReviewReader`, `IGovernanceReader`, `IDutyOverviewReader`, `IReportReader`, `IReportRecipientReader`.

**TE8 part 1, what shipped differently:**
- 13 tools: 12 run on the server (`Domain/Tools/MeToolSpecs.cs`, `Services/Tools/MeDeskTools.cs`, `Metrics/MeToolCalculators.cs`, tests `MeToolTests.cs`); **Can I send this?** is a page tool over the Packs page.
- **Me** covers meetings, notices and cover, Slack, snapshots, team, weekly, following, decisions, glossary, compare and packs. Access, governance, responsibilities and reports are part 2.
- Cut: **Deadlines inside an absence**, the same answer as **What my absence would leave open**, which is now on Notices and cover too.
- **Delivery failures by cause** needs `ADMIN.ACCESS`, as the channel health page does.
- **Gap to best** leaves rent out (neither direction is better); you choose the properties, as in Compare properties.
- **Ratio of sums checker** takes up to three typed pairs.
- Six more read-only views: `IMeetingPackReader`, `IMeetingReader`, `ISlackHealthReader`, `ISlackShareListReader`, `ISnapshotReader`, `ITeamworkReader`; `IInboxReader` gained the notice settings.

**TE7 parts 5 and 6, what shipped differently:**
- 24 tools, all run on the server: `Services/Tools/WorkPlaceTools.cs`, `Metrics/WorkToolCalculators.{Site,Places}.cs`. The entries marked as page tools are server tools returning text.
- Cut: **Changed since shared** (‡): what was published is a frozen copy and nothing reads the same rows now to set beside it (backlog).
- **Weight per receiver and due in 30 days** became **Weight per receiver**: a handover item has no date. Receivers are listed by name.
- **Notice lead time** is days from today to the effective date: the list holds no publishing time.
- **Unfilled roles** are those the lead still holds or has offered: a role always has a holder.
- **Who is not yet covered** is for an incident: its properties with no published notice linked to it. Nothing opens a draft; the text is copied.
- **Units not checked in N days** reads the last 40 checks, and says so when there are more.
- **Thread to action** and **Knock-on to action** give words to copy; no action is raised.
- Twelve more read-only views of the Work services; `ToolService` sees those only.
- Place and place-conversation addresses now start the tool on that place or conversation.
- Alongside, at the user's request: icons animate on page-link lists, pins and the link hover card, whose title now sits beside its icon.

**TE7 part 4, what shipped differently:**
- 7 tools, all run on the server; **Minute draft** is a server tool returning text.
- **Variance facts per slot** needs finance access, and fills no block: the words are copied to the commentary page. Its suggestions cover unwritten blocks only.
- **Did last period's plan show up** puts last month's "doing" text beside this month's gap and words. It judges nothing.
- **Weighted options** weighs the first 4 figure names, each divided by the largest of its name. Weights start at 1 and are not kept.
- **Votes in and days left** gives a reminder to copy; it sends none. For a request with no committee it counts the consulted people's views.
- The API tests had no fake stores for the Work pages of parts 1 to 3, so "every tool runs" could not have passed for them; `EmptyWorkStores.cs` adds them.

**TE7 parts 1 to 3, what shipped differently:**
- 23 tools, all run on the server: `Domain/Tools/WorkToolSpecs.cs`, `Services/Tools/WorkDeskTools.cs`, `Metrics/WorkToolCalculators.cs`, tests `WorkToolTests.cs`. The entries marked as page tools are server tools returning text.
- **Open load by owner**: the data has no team membership beyond unclaimed team work, so it counts the actions you raised or hold, owners listed by name.
- **What slips if the date moves**: a blocker is listed on the item that waits, so it looks through the blocked actions and blocked cases at the same property (30 at most).
- **Exposure since** an exception is the figure stated on it; nothing grows with time.
- **Stake at risk** reads 30 open cases at most and says when there are more.
- **Back-plan** applies a cycle's step offsets to any start date; it starts no cycle.
- Nothing is prefilled: cover, new action, decision request and comment are done on the page.
- The tool service takes four more read-only views: `IInboxReader`, `IOutcomeReader`, `ICycleReader`, `IRollOutReader`; `ICaseReader` and `IWorkItemReader` gained one read each.

**TE6, what shipped differently:**
- 14 tools: 9 run on the server, 5 are DataScope page tools reading the answer on screen.
- **Plan tally** is not a new tool: Planners report ticked lines and unmet lines, so Ticked rows and List summary do it.
- **Current matches for a draft rule** became **Trigger check** on the listed triggers: a draft that is not saved cannot be read.
- **Threshold finder** works on saved watches, at limits around each one's own; nothing is carried into the composer.
- **Seeded against simulated by lever** is by property, showing its choices: the season books no lease to one lever. **Cost of chosen levers** is by property too.
- **Days open and who was told** became **Days open and history**: who a finding was sent to is not readable by its audience (‡, backlog).
- **Found but not acted on** raises no action itself; that is done on the finding's review.
- The record pages fill in the three tools through the drawer's subject; no tool is added for it.
- One phase, not split into parts.

**TE5, what shipped differently:**
- 25 tools, all run on the server: `Domain/Tools/OfficeToolSpecs.cs`, `Services/Tools/OfficeDeskTools.cs`, `Metrics/OfficeToolCalculators.cs`, tests `OfficeToolTests.cs`. The entries marked as page tools (triage order, at-risk call list, send date, owner load) are server tools.
- A result links to nothing and prefills nothing: triage, set vendor, propose a rate, end a concession, work a case and send a question are done on the page.
- **Move work to the median vendor** needs finance: vendor on-time figures come from the spend analysis, so it is on Procurement and Facilities for those who may read it.
- **Days saved by one faster step** gives the most it could give off the middle case.
- **Next month's buckets** projects account counts, not amounts.
- **Send date** uses the fixed template catalogue, so it reads nothing.
- **DPI and unfunded trend** reads four quarter ends.
- **Next freshness breaches and certification blockers** became **Freshness and certification blockers**; a measure is certified as the code that works it out records it.
- The tool service takes four more read-only views: `ICrewPerformanceService`, `ICrewReviewReader`, `IProcessTimeReader`, `IResidentCommsReader`.

**TE4, what shipped differently:**
- 25 tools, all run on the server: `Domain/Tools/InsightToolSpecs.cs`, `Services/Tools/InsightDeskTools.cs`, `Metrics/InsightToolCalculators{,.Property,.Asset}.cs`, tests `InsightToolTests.cs`. The entries marked as page tools are server tools returning tables or text.
- Cut: **Dated items from my cards** (Deadline radar covers it), **Alert triage order** and **Copy day plan** (Alerts now reports its rows, so Sort my day and the list tools work there), **Send two results to Compare** (Compare properties is on the drawer), **Gate evidence checklist** (the same answer as Gate readiness).
- **My exceptions and actions roll-up** became **Open work by property**: exceptions carry no owner key, so it counts your actions and the open exceptions you may see.
- **What would move it** gives the change in the top or the bottom for a ratio; only the headline has both, so it is not per property.
- **Account what-if** and **Per bed against portfolio** use the year to the last complete month; portfolio means the properties you see.
- **Run-rate year end** averages recent months and takes no account of season.
- **Explain this branch** works on a category, the level the tree can name without a path.
- **What changed between two as-of dates** compares occupancy and leasing only.
- The tool service needed read-only views of two stores: `IScenarioReader` and `IPropertyStructureReader`.

**TA5, what shipped differently:**
- 31 tools, all run on the server: `Domain/Tools/LeasingTeamToolSpecs.cs`, `Services/Tools/LeasingTeamToolService.cs`, `Metrics/LeasingTeamToolCalculators*.cs`, tests `LeasingTeamToolTests.cs`. The entries marked as page tools are server tools returning a list or editable text.
- The team route serves four roles, so each entry carries its role's permission, as the Living team's do.
- **Response clock** and **Conversion by response time** count calendar hours, not the manager page's business hours.
- **Capacity and host load** works on one day; **Credentials ending soon** became **Credentials to check**: a credential has a day, not an end time.
- **Route timer** uses typed minutes: no time is recorded on a route.
- **Tour capacity needed**, **Offer guardrail check** and **Conversion by response time** read the manager and funnel stores under the person's own key, as the page services do.
- **Tracking link builder** became **Tracking link**: it gives the register's own link, with no site address.
- A result links to the page where the step is done. Nothing is prefilled.
- The desk's lead results use first names, as the desk does, and hold no address or number.
- The test account `demo.leasing.tours` now has the tour coordinator's permission in the fake role list.

**TA4, what shipped differently:**
- 23 tools, all run on the server: `Domain/Tools/LeasingToolSpecs.cs`, `Services/Tools/LeasingToolService.cs`, `Metrics/LeasingToolCalculators*.cs`, tests `LeasingToolTests.cs`. The entries marked as page tools are server tools returning text, as in TA1.
- A visitor gets the ten search, plan and tour tools and the monthly cost calculator; they read public data only. The prospects' route serves five relationships, and the list shows only each one's own.
- Tools is now on the Leasing sign-in page and the campaign landing page.
- One commit for the phase, not two.
- **Walk and transit ranking** ranks properties by the published minutes to one kind of place.
- **Short or summer lease compare** became **Lease length compare**: no separate summer rent is published.
- **Plans within a budget** lists plans; saving one is done on Compare and shortlist.
- **Move-in money timeline** gives fees by state and the lowest published rent: no fee has a date.
- **Waiting on whom** counts a document in review and screening as held by others.
- **Family budget split** uses the lowest published rent of a shared place.
- No rows are reported by the Leasing lists.
- TA3's `FamilyToolService.cs` was missing `using CampusInsights.Api.Data;` and would not have compiled; fixed with this phase.

**TA3, what shipped differently:**
- 27 tools, all run on the server: `Domain/Tools/FamilyToolSpecs.cs`, `Services/Tools/FamilyToolService.cs`, `Metrics/FamilyToolCalculators*.cs`, tests `FamilyToolTests.cs`. The entries marked as page tools are server tools returning text, as in TA1.
- One route serves five relationships, so each entry names the relationships that get it; the list shows only those and another's tool is not found. The relationship is the one the pages use (the oldest).
- One commit for the phase, not three.
- **Leave-by planner** is the supporter's and delegate's: a guarantor is never shown an appointment.
- **Do-by planner** counts Monday to Friday; holidays are not known.
- **Insurance cover against lease dates** compares with the end of the guaranty record, the only lease date the family pages hold.
- **Guaranty limit beside charges** needed no new read.
- **Year paid summary** uses charges marked paid this calendar year.
- **Pickup card** is ordinary text, not large print, and leaves the code on the pickup page.
- **New notices since a date** is the guarantor's and emergency contact's: reading it for a supporter would record a view of the arrival time.
- A supporter's or delegate's tool records the same shared views as the page would.
- No rows are reported by the Family lists beyond tasks (TA0).

**TE3, what shipped differently:**
- 62 tools, all run on the server: `Domain/Tools/MoneyToolSpecs.cs`, `SiteToolSpecs.cs`, `Services/Tools/{Money,Site}DeskTools.cs`, `Metrics/ReviewToolCalculators.{Money,Plan,Build,Site,People,Service}.cs`, tests `MoneyToolTests.cs`, `SiteToolTests.cs`.
- The arrows in the catalogue are done on the review; no tool prefills them.
- **Lease month-by-month bridge** became **Lease bridge**: months are not exposed by lease.
- **Missing cover by move-in date** became **Missing cover message**, by property: the review holds no move-in date.
- **Autopay target** counts payments, not residents.
- **Past appeal success applied** uses the value cut across all decided appeals, lost ones included.
- **Claims against premium by property** became **Claims against premium** over the properties in view: a claim row holds no property.
- **Relocation capacity** needed no new read: it uses the latest monthly occupancy.
- **Hours freed by a central move** became **Central move effect**: the data holds elapsed hours, not effort.
- **Payroll effect** is payroll per filled post at each property, not by role.
- **Project payback** counts the penalty avoided only; the data holds no energy price.

**TE2, what shipped differently:**
- 51 tools, all run on the server: `Domain/Tools/ReviewToolSpecs.cs`, `Services/Tools/ReviewDeskTools.cs`, `Metrics/ReviewToolCalculators*.cs`, tests `ReviewToolTests.cs`. The entries marked as page tools are server tools returning a table or editable text.
- A tool about one row uses the row selected on the review (`reviewRow`), else the first, with a chooser.
- The arrows in the catalogue (propose a price, request a document and so on) are done on the review; no tool prefills them.
- **Signed beds per 100 inquiries** became **Signed per 100 inquiries**: the lead records count signed prospects, not beds.
- **Move-out reasons in rent** prices each move-out at a typed rent for a typed number of months, starting from the average listed rent. It also needs `PORTFOLIO.READ`.
- **Listing fee disclosure** lists every mandatory fee: a listing check counts how many are shown, not which.
- **Peer pick** is three properties of the same region first, then closest in beds.
- **Who fits this unit** compares only the early-riser and quiet answers, and lists by signing date.
- Accommodation tools read stage and date only; conduct tools give counts by building.
- The opportunity board's source gathering is now shared by the board and the tools (`ReviewService.OpportunitySourcesAsync`).
- Result handoffs are the drawer's standard ones.

**TA2, what shipped differently:**
- 34 tools, all run on the server: `Domain/Tools/TeamToolSpecs.cs`, `Services/Tools/TeamToolService.cs`, `Metrics/TeamToolCalculators.*.cs`. 6 for the roommate, 8 desk, 8 assistant, 10 manager, 2 shared staff.
- The team route serves three roles, so each team entry carries its role's permission: the list shows only those held and another role's tool is not found.
- **Notice audience check** ‡ goes to the backlog: the team has no route that composes a notice.
- **Announcement check**, **Outage script** and the drafts are server tools returning editable text, as in TA1.
- The desk's logged resident lookup is never called. Desk results name no resident or guest.
- A result links to the page where the step is done. Nothing is prefilled.
- Rows are reported by the roommate's shared tasks only. The team's lists are not reported.

**TA1, what shipped differently:**
- 38 tools, all run on the server: `Domain/Tools/LivingToolSpecs.cs`, `Services/Tools/LivingToolService.cs` (the resident's own page services as "me"), `Metrics/LivingToolCalculators*.cs`. The entries marked as page tools are server tools returning editable text, so their wording is in C# and tested.
- Cut: **Who to contact now**, the same answer as **Who and which page**.
- **Where we differ** became **Agreement gaps**: the data holds no per-person answers, so it lists topics the agreement leaves out and who has not confirmed.
- **My chores ahead** became **My chores** (this week): the rota for later weeks is not exposed.
- **Calendar file** is iCalendar text to copy and save, not a download.
- **Settle-up message** and every other draft name no roommate; pass, pickup and check-in codes are never in a draft.
- A result links to its form where the resident's phase has that page. Nothing is prefilled.
- Rows are now reported by open charges, waiting parcels, amenity bookings, events and updates. Guest passes are not (a list of people).
- The household member's and Living team's drawers are unchanged (TA2).

**TA0, what shipped differently:**
- Server: nine audience routes in `Endpoints/AppToolEndpoints.cs`, lists in `Domain/Tools/AppToolCatalog.cs`, typed-value calculators in `Metrics/AppToolRunner.cs`. The only calculator listed so far is `monthly-cost`, on Leasing's visitor, prospect and team routes; the other lists are empty until TA1 and TA3 to TA7. The family shapes are unchanged.
- The app drawer takes its audience from the session, not from each shell. It offers the calculator, term clock, the row tools and Meeting one-pager. Row history is left out (it reads review rows).
- Rows are reported by four lists so far: Crew assigned jobs, Family tasks, Living open requests and Connect obligations. Each later phase adds its own pages' lists. Leasing desk leads are lists of people and are never reported.
- Handoffs in the apps are Copy only; no calculator yet has a form to open.
- The term clock still takes typed dates; feeding it an app's own dates moves to the app phases.
- The visitor has Tools inside the Leasing frame; the landing and sign-in pages, which have none, move to TA4.
- The proposed apps have the local tools only; their endpoint comes with TA8.

**TE1, what shipped differently:**
- 14 tools: 10 page tools and 4 calculating tools. The fifteenth entry, figure reporting, shipped with TE0.
- A page tool is offered only where the page has what it works on (`toolsFor`): rows, a selected row, ticking, or a review. Any listed row can be picked in the tool, so no screen needed its own selection.
- Row history covers review rows only; no other list keeps a history it can read.
- Changed since I last looked compares with the list as it was the first time the tool was opened on that page in the session.
- Who do I ask names primary and backup. Absence cover is **not** shown: `app.fnDutyCandidates` does not read absences and there is no read of another person's (‡, backlog).
- The record clock covers actions, exceptions and cases. An exception has no date, so its earliest open action is used.
- Open items counts the person's own findings for a property; a record shows what its record page lists.
- The other apps' drawers do not have the row tools yet; that comes with TA0.

**TE0, what shipped differently:**
- The service is split by area as parts of `ToolService` under `Services/Tools/`, each with its own switch, not one handler class per tool. The review-record tools moved there; the rest stay in `ToolService.cs`. Catalogue entries stay in `ToolCatalog.cs`; new areas go in `Domain/Tools/`, which the gates already read.
- `DATE`, `TEXT` and `CHOICE` values travel in the run request's existing `choices`, so the request did not change.
- The families (`Metrics/ToolFamilies.cs`: due list, ageing, gap to target, even split, percentage change, concentration, checklist) have no tool using them yet; TE1 is the first.
- The prefill handoff built so far is Create an action: it links a selected exception, else carries a draft into the details. Other dialogs are prefilled as their tools arrive.
- `GET /tools` was **not** narrowed by page: the drawer's "For your role" and "All other tools" groups need the whole list. Revisit if its size becomes a problem.
- A tool shelf on the About site can now count its tail (`more`) instead of naming every tool.

Rows are in build order. Resume from this file, then the phase's section of `docs/tool-expansion-catalogue.md`. This follows `docs/tool-drawer-plan.md` (T0 to T7, built).

## Summary

The catalogue lists about **540 new tools** (about 370 calculated on the server, the rest page tools), against 54 server tools and 6 page tools today. Counts are of catalogue entries and will move as data fields are confirmed.

Three things make this work, and they come before the volume:

1. **Context.** The drawer learns the app, persona, page, tab, selected row or record, and the rows on screen. Without this most of the list cannot be built.
2. **Generic tools first.** About 15 tools that act on "whatever is selected" light up every list in the estate at once.
3. **Tool families.** Most calculators are one of a few shapes (due list, ageing, gap to target, split, what-if, concentration, checklist). Build each shape once; a tool is then a definition, a data reader and a fixture.

Rules that do not change: tools never write; permissions decide access; calculations are in C# and SQL; a missing value is Unavailable, never 0; no causal claims or promised outcomes; nothing new can be seen.

## What the code does today

| Area | Today | Where |
|---|---|---|
| Server catalogue | 54 tools, version 9, one file of declarations and one switch | `Domain/ToolCatalog.cs`, `Services/ToolService.cs:50` |
| Coverage | 140 catalogued Insights pages: 89 have no tool of their own, 30 have one | `Domain/WinstonPageCatalogue.cs` |
| Other apps | Living, Family, Crew, Leasing, Connect and the proposed apps offer the calculator and term clock only | `src/shared/tools/toolModel.ts:47`, `features/tools/ui/EverydayToolDrawer.tsx` |
| Who may call | Tool endpoints are staff only, so app accounts get 403 | `Endpoints/ToolEndpoints.cs:26,45` |
| Context | Property from the route or context bar; review code. No metric, record, finding or tab | `src/shared/tools/toolContext.ts:31-42` |
| Selection | Five subject types; one screen reports one | `shared/tools/pageSubject.ts:6`, `ProjectWork.tsx:30` |
| Page figures | Cards and headline pairs only, no rows; several screens report nothing, so Show the working, Can I quote this and Copy a briefing are empty there | `shared/tools/pageFigures.ts` |
| Review rows | The row panel docks on the right outside the shared slot, so it and Tools collide; on a phone it is a modal, which blocks Alt+T | `features/reviews/ui/ReviewRowPanel.tsx:42` |
| Inputs | Numbers, choices up to 64 characters, property ids. No date or text | `Domain/ToolCatalog.cs` |
| Handoffs | Copy, create action, add note, ask Winston, save scenario | `features/tools/ui/Handoffs.tsx` |
| Pins | `/me/preferences`, staff only | `Endpoints/IdentityEndpoints.cs:36-55` |
| Gates | Tool pages and roles checked from a regex over the catalogue and a fixed list of seed files | `src/gates/tools.test.ts:16-19` |

## Proposals

### 1. Context (TE0)

- `ToolContext` gains `app`, `persona`, `pageKey` with a tab suffix (`work:actions`), route ids (metric, record, finding, property) and `subject`.
- `usePageSubject` accepts any public id or business code with a type and label, and carries extra picker values (a loan row fills `loan`).
- A new `useReportRows(columns, rows, capped)` beside `useReportFigures`, held in memory only. `ReviewScreen`, `DataTable` and the Work and Me lists report through it.
- "Selected" is separate from "open": the last row acted on stays the subject after its panel closes.

### 2. The drawer with many tools (TE0)

- Order: **For this row** (new), **On this page**, **Pinned**, **For your role**, **Everyday**, then **All tools** folded.
- A group shows five, then "Show all". Chips filter by what the tool does: Calculate, Check, Draft, Dates.
- Search also matches keywords. Recent tools are kept for the session.
- A tool that needs a row says so ("Select a renewal") instead of being hidden on its own page.
- The review row panel joins the right-hand slot and gets a **Tools for this row** button.
- Compact, answer first, per the existing interface preferences.

### 3. Framework (TE0)

- Split the catalogue and service by area (`Domain/Tools/*.cs`, one handler per tool registered by code) so 370 entries do not sit in one switch.
- **Tool families**: a pure calculator per shape, taking rows from a narrow read-only reader. Fixtures test the family once and each tool's mapping once.
- Input kinds `DATE`, `TEXT` (short, never logged, never sent to a model) and `CHOICE`.
- **Prefill handoff**: a result opens an existing dialog with values, through router state the screen reads. Nothing is submitted for the person.
- Update the gates: discover seed files and catalogue entries without a hand list, and let the About tests count tools by shelf rather than name each one.
- `GET /tools` returns only permitted tools for the page asked about, so the payload stays small.

### 4. The other apps (TA0)

- One catalogue per audience behind its own routes: `/living/tools`, `/living/household-member/tools`, `/living/team/tools`, `/family/tools`, `/leasing/public/tools-calc` (visitor), `/leasing/me/tools`, `/leasing/team/tools`, `/crew/tools`, `/connect/tools`. One route never mixes audiences, and each tool reads through that app's existing services as "me". (`/leasing/public/tours` already exists; keep names clear of it.)
- The client drawer takes an injected catalogue, runner and context per app, so `shared/` still imports no feature.
- Result handoffs are per app. Insights actions, notes and Winston do not apply; Living, Family, Crew, Leasing and Connect get links into their own forms.
- Pins for app audiences are kept on the device (`deviceStorage`), so no schema change.
- Privacy: no tool calls a read that writes an access log without the person asking; codes (pass, pickup, check-in) and roommate details never go into copied text; group suppression floors hold.
- A new gate ties app tool pages to each app's page registry and roles to its seeded permissions.

### 5. Owners

Each catalogue section names the owning persona. Where Leasing and Insights share a role name, the Leasing app does the leasing work and renewals stay with Insights.

### 6. Verification

Each part is one commit. Front end: `npm run test`, `lint`, `npx tsc -b`, `build`, `api:check`, `api:gen:check`. Server: your `dotnet build` and `dotnet test`, asked for at the end of each phase. No SQL script change is planned; entries marked ‡ are checked at the start of their phase and either get a read-only endpoint or move to the backlog. Every calculating tool gets a hand-worked fixture in a new `docs/tool-fixtures.md`, and starting values are named constants flagged untuned.

## Phases

Stop at the end of each phase. Before building a phase's tools, confirm each entry's data fields against its contract and drop or mark any the data cannot support; record that here.

| Phase | Parts |
|---|---|
| TE0 | 1 context and subjects; 2 rows and figure reporting on all screens; 3 drawer layout and review panel; 4 server split, families, input kinds; 5 prefill handoffs and gates |
| TE1 | 1 page tools over rows; 2 open items, who to ask, clock; 3 record brief |
| TA0 | 1 audience routes and catalogues; 2 app drawer, context and handoffs; 3 the existing calculators as families for app use; 4 gates and helper intro |
| TA1, TA2 | by stage, then by persona |
| TE2, TE3 | about ten reviews a part, starting with the twelve that have no tool |
| TA3 to TA7 | by persona |
| TE4, TE5, TE6 | by desk |
| TE7 | 1 inbox and actions; 2 exceptions and cases; 3 cycles and roll-outs; 4 commentary and decisions; 5 announcements, incidents, notices, day, field; 6 places, ahead, handovers, answers, approvals |
| TE8 | 1 Me; 2 governance, access, responsibilities, reports; 3 Mycroft and Winston |
| TA8 | 1 shared tools for all five; 2 Capital and Projects; 3 Talent, Marketplace, Safety |
| TZ | 1 pins, introductions, tips, About; 2 docs, demo script, accessibility read |

Backlog (needs schema, seed or accounts): Crew invoice amounts; Connect partner milestones and decisions; guaranty charge coverage rule; club meeting times; holiday calendar for working days; records and accounts for the five proposed apps.

## Risks

| Risk | Answer |
|---|---|
| Volume buries the useful tool | Row and page groups first, five per group, chips, search, pins; TZ prunes what reads as filler |
| Thin tools that restate the page | Entry test per tool: it must compute, combine or draft something the page does not show. Cut those that fail and record it |
| 370 server tools is a lot of code and fixtures | Families; per-phase stops; catalogue order lets any tail be dropped |
| A wrong audience sees data | Separate routes per audience, existing services only, scope tests per app, no shared catalogue |
| Figures disagree with the page | Same services as the page; base figure shown beside the result |
| A tool ranks or judges a person | Totals by role, property or team. Screening, conduct, accommodations and Talent use stages and dates only |
| Drafts read as sent | Every draft says "Copy. Nothing is sent." |
| Safety read as dispatch | Emergency line on every Safety and incident tool; no triage or reassurance |
| About pages and tool gates become slow to keep | Count by shelf; generate shelf lists from the catalogue |
| Bundle size | One chunk per family and per app, lazy loaded |

## Decisions

All seven recommendations were accepted on 2026-12-23.

| # | Question | Decided |
|---|---|---|
| 1 | Build order | As above: framework, selection tools, then the apps that have nothing. Alternative: finish Insights (TE2 to TE8) first |
| 2 | May the proposed apps do business arithmetic on typed figures (**$** in TA8)? | Yes, through a signed-out, stateless, rate-limited endpoint that reads no data. Not in the browser |
| 3 | Show tools that have no page yet (Preview personas)? | Only the shared ones |
| 4 | Visitors (signed out) on Leasing get calculating tools? | Yes, public data only; needs the drawer on the landing and sign-in free pages, which do not have it today |
| 5 | Reach tools from inside a dialog (Crew on-site work, review row on a phone)? | A Tools button in the dialog header that swaps the frame, not a second stacked dialog |
| 6 | Open-work-by-owner tools | Keep to the person's own team, counts only, no ranking or scoring |
| 7 | Count tool use to prune later? | Not yet; it needs a table |

## Research notes

A read-only sweep on 2026-12-23 covered seven areas: Insights desks; Reviews; Work, Me and platform; Living; Family and Leasing; Crew and Connect; the proposed apps. It read code, not the running app, and several page descriptions come from route and contract names, which is why each phase starts by confirming data fields.
