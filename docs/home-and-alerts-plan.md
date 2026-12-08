# Home: quick tasks, alerts that reach, and a widget board

| Part | Scope | Needs you | Status |
|---|---|---|---|
| H1 | Quick tasks on Home, pinned and ordered per persona | nothing (front end only) | built, not yet seen in a browser |
| H2 | Alerts reach every role; a top-bar alerts button; notification links fixed | `dotnet` | built, build passes |
| H3 | A cockpit for the five roles that have none | `dotnet` | built, build passes |
| H4 | Widget board: add from a library, resize, reorder | `dotnet` | built, build passes |
| H5 | Persona alerts, snooze and mute | `dotnet` | built, awaiting your run |
| H6 | Exception rules run on a timer and notify the right people | `dotnet` | built, awaiting your run |

Phase 26. H1 to H4 are built and on `main` (the build passes; not yet seen in a browser). H5 and H6 were built together and are not yet compiled or committed. No part needs a schema or seed change.

## Shipped

H1, with these changes from the proposal below:

- The catalogue is `src/features/home/logic/quickTasks.ts`, not `src/shared/tasks/`: only Home uses it.
- Tool tasks come from the drawer's own list, so their names and permissions are not repeated.
- There is no "question for Winston" target; no default needed one. "Ask Winston" opens its page.
- "My property" is offered only to a person with exactly one property in scope.
- The Home alerts card now shows three items with "Show all" (from "Home layout" below), so the tasks are not pushed down.
- "Go further" is gone, and with it the unused `canDo`.
- Home's page help in `WinstonPageCatalogue.cs` does not mention quick tasks yet; add it in H2, which needs a `dotnet` run anyway.

H2:

- Alerts is a page, `/alerts`, rather than a panel, so Back works and Winston has page help for it.
- The bell counts unread notifications only, not briefing items.
- A target decision has no page of its own, so its notification has no link.
- Work keeps its Notifications tab and briefing list; both draw the shared components.
- On a phone the top bar now shows icons only (Winston, Help) and the logo without the name, to make room for the bell.

H3:

- Regional manager uses the regional page; leasing manager and analyst use the leasing page with different widgets; property manager the property page; data administrator the new platform page.
- The platform page has no KPI cards: its counts are not registered measures.
- `CockpitTests.cs` expected COO configuration version 1; the catalogue says 2, so the test was corrected.

H4:

- Open decision 1 was taken as proposed: a person may add any widget their permissions allow.
- The library holds the widgets worth having on Home, not every table (account detail, property NOI and a few others stay on their pages).
- The role's page counts as one of the three source pages even when its widgets are hidden.
- All widgets start full width; half width is offered for charts, rankings, lists and sentences.

H5:

- The briefing takes `personaCode`, which picks the scorecard and the work-order item.
- The server now returns up to 12 items (was 5), so that snoozed or muted ones do not crowd out the rest. Home still shows three.
- The scorecard alert uses the pages' default filters (`Services/HomeScorecardService.cs`). A person who narrowed the context bar can see different figures there.
- Work orders are said only to Facilities, Property Manager and Regional Manager.
- "Gates awaiting your approval" needs `FINANCE.READ`, `OPERATIONS.READ` and `REPORTS.APPROVE` together, as the approve endpoint does. No seeded role holds all three, so no demo account sees it.
- A snooze holds for its days even if the count changes; a dismissal still ends when it does. Dismissals saved on a device before this are not carried over.

H6:

- Open decision 2 was taken as proposed: the timer is on unless `Jobs:ExceptionRulesEnabled` is false. It first runs 30 seconds after start-up.
- A run by hand notifies too: the rule is "newly raised", however the run started.
- A data feed raises one exception per property, so it is notified once per dataset, to the data administrator, with a link to data health.
- More than three new exceptions for one person in a run become one summary notification (untuned).
- Of the seeded rules only occupancy and the two data feeds are HIGH, so only they notify.
- Rule-raised exceptions are not matched against the seeded ones, so a property can show both.

Run this (nothing to run in SQL):

```
dotnet build server/CampusInsights.sln
dotnet test server/CampusInsights.sln
```

## Summary

The three requests are one page. Home should answer, in this order: **what needs me** (alerts), **what do I want to do** (quick tasks), **how are things** (scorecard and widgets). Much of the machinery exists, but it is thin in places and some of it cannot reach the people it was written for.

- Arranging widgets exists, but only hides and reorders the four to seven the role is given.
- There are no quick tasks; Home ends in two text links.
- Winston's briefing is the only proactive part. Three of the 16 roles never see it, and nothing raises an exception unless an administrator presses Run.

## What the code did before H1

Widgets
- `server/CampusInsights.Api/Domain/WorkspaceCatalog.cs:51` onwards gives 11 roles a cockpit and a fixed widget list. The rest fall to `Default` (`:93`), which has none: **Regional Manager, Property Manager, Leasing Manager, Analyst and Data Administrator** get a plain Home.
- `src/features/home/ui/CockpitHome.tsx:41` offers only the configured keys; `ArrangePanel` (`:71`) shows, hides and moves them. A layout is stored per person and persona (`/me/dashboard-layouts/{persona}`, code `HOME`).
- Every widget on Home comes from one composite call, so a widget from another page cannot be shown.

Quick tasks
- `CockpitHome.tsx:61` is a "Go further" row of one or two links.
- Pins exist for tools only (`src/shared/tools/pins.ts`), per person, not per persona.

Alerts
- The briefing endpoint requires `PORTFOLIO.READ` (`Endpoints/AiEndpoints.cs:58`), and so does the client (`src/shared/winston/WinstonBriefing.tsx:18`). In the seed, Data Administrator, Legal and Investor do not hold it.
- As a result the data-health, access and report-approval items cannot appear for any demo account: the only roles with `ADMIN.DATA`, `ADMIN.ACCESS` or `REPORTS.APPROVE` are Data Administrator and Legal.
- Notifications are a tab inside Work (`src/features/work/ui/WorkScreen.tsx`), with no unread count anywhere. Their endpoint also requires `PORTFOLIO.READ`.
- Every notification with a related record links to `/work/actions/{id}` (`WorkScreen.tsx:127`), so access, target and report notifications open a page that does not exist for them.
- Exception rules run only on `POST /ops/exception-rules/run`; "nothing runs on a timer" (`Services/ExceptionRuleService.cs:16`).
- Dismissals are kept per device and not per persona (`src/shared/winston/briefing.ts:7`). There is no snooze.
- No signal covers obligations, project milestones, gates or work-order backlog.

## Proposals

### Home layout

Alerts strip, then quick tasks, then scorecard and widgets. The alerts card shows the top three items with "Show all", so the scorecard stays on the first screen of a phone.

### Quick tasks (H1)

- A framework-free catalogue, `src/shared/tasks/`: code, label, icon, target and the permissions it needs. A target is one of: a route, a route that opens a dialog (New action already works through router state), a tool in the drawer, or a question for Winston.
- Each persona has a default list of up to six. A person can pin up to eight, from anything their permissions allow, plus their saved views.
- Edit mode: pin, unpin, move earlier, move later, reset. Buttons, not drag only (WCAG 2.2, 2.5.7).
- Stored with the existing layout endpoint under code `TASKS`: per person and persona, no server change.
- Compact button grid: two columns on a phone, one row on desktop. Replaces "Go further".
- A gate test checks that every default is a real route or tool and is allowed by the seeded grants, as `src/gates/tools.test.ts` does.

| Persona | Default tasks |
|---|---|
| Executive | Open exceptions, New action, Compare properties, Forecasts, Meetings |
| COO | Open exceptions, New action, My overdue actions, Facilities, Meetings |
| Finance | Finance workspace, Close check, Variance commentary, Collections what-if, Reports |
| Asset manager | Asset watchlist, NOI sensitivity, Covenant headroom, Property visit sheet, Reports |
| Regional manager | Open exceptions, New action, Compare properties, Property visit sheet, Forecasts |
| Property manager | New action, My actions, Beds to target, Turn capacity, My property |
| Leasing manager | Beds to target, Funnel back-solver, Rent and concession, Performance, New action |
| Analyst | Forecasts, Compare properties, Glossary, Reports, Ask Winston |
| Marketing | Marketing workspace, Move marketing budget, Funnel back-solver, Reports |
| Facilities | Backlog burn-down, Turn capacity, New action, Open exceptions |
| Procurement | Procurement workspace, Vendor review sheet, Variance commentary, Reports |
| Development | Capital projects, Gate readiness, Budget headroom, Deadline radar |
| University partnership | Open obligations, Deadline radar, New action, Reports |
| Investor reporting | Ownership reporting, Capital position, Reports |
| Legal and risk | Obligation register, Deadline radar, Report approvals, Data health |
| Data administrator | Data health, Access review, Governance, Glossary |

### Alerts that reach (H2)

- The briefing and notification endpoints open to any signed-in person. Each source inside the briefing keeps its own permission check; exceptions and actions are read only with `PORTFOLIO.READ`. Tests: a role without it gets no exception or action data.
- An alerts button in the top bar with an unread count, opening the briefing and notifications together, so roles without a Work tab have somewhere to read them.
- One client function maps a notification's type to a route; an unknown type gets no link.
- Refresh while the app is visible and on return to it (starting value: every 5 minutes, untuned). Nothing is cached offline.

### Cockpits for the other five (H3)

- Regional Manager, Leasing Manager, Analyst and Property Manager reuse the existing `/dashboards/regional|leasing|property` payloads: a catalogue entry each. The property page needs a property, so use the first in scope with a picker.
- Data Administrator needs a small new payload (`/dashboards/platform`) built from data health and access review.

### Widget board (H4)

- `Domain/WidgetCatalog.cs` (pure): widget id as `page:key`, title, one-line description, source page, permissions, allowed sizes. The role's list stays the default.
- "Add widget" lists everything the person's permissions allow, role suggestions first.
- Two sizes, half and full width, from 1024px; always full width below. Existing container queries handle the inside of each widget.
- The client calls each source page once and picks the widgets. Starting limit: three source pages and 12 widgets, untuned. Each widget keeps its own page's trust status and as-of time.
- Saved layouts with bare keys are read as belonging to the role's own page, so nothing is lost and Winston's "reset Home" still works.

### Persona alerts (H5)

Rules in `WinstonBriefing.cs`, same shape as today: one sentence, the rule that raised it, the screen that lists the records, no claim of cause.

| Signal | Who (by permission) |
|---|---|
| Measures behind their yardstick, naming the worst | every role with a scorecard |
| Obligations overdue or due soon | partnership, legal (agreement or vehicle grant) |
| Project milestones overdue; gates awaiting your approval | development (project grant) |
| Work orders past target days | facilities, property and regional managers |
| Vehicles with no snapshot | investor reporting |

- The first rule reuses `Metrics/Yardsticks.cs`, so an alert and the scorecard can never disagree.
- Snooze (1 or 7 days) and mute a kind. Critical items cannot be muted. Stored per person and persona under layout code `ALERTS`, replacing the device list.
- A hidden widget never hides its alert. Alerts do not reorder a person's widgets.

### Rules on a timer (H6)

- A hosted service beside `ExportJobRunner`, switch `Jobs:ExceptionRulesEnabled`, hourly (starting value). The existing unique index (rule, property, month) makes repeats harmless.
- A newly raised CRITICAL or HIGH exception notifies people whose scope includes the property and whose role suits the rule kind, once each. Audited as a system run.
- Delivery stays in the app (REP-009). No email or push.

## Phases

One commit each, in table order. H1 first because it is visible at once and needs nothing from you. H2 second because it fixes defects. H3 before H4 so the board has something to offer every role. Each of H2 to H6 ends with a run list (`dotnet build`, `dotnet test`) and updates the OpenAPI file and API reference where a contract changes.

## Risks

- A busy Home. Mitigation: three alerts shown, compact tasks, scorecard before other widgets.
- Alert fatigue. Mitigation: caps per source, snooze, mute, notify only on newly raised CRITICAL or HIGH.
- Slower Home with several source pages. Mitigation: the page limit; measure with `npm run load:test` before raising it.
- Opening endpoints to all signed-in people widens who reaches them. Mitigation: per-source checks with a test for each role without `PORTFOLIO.READ`.
- Rules run "as of today" over synthetic data with fixed dates, so a timer may raise nothing or the same things each month. Check against the seed in H6.
- Thresholds, intervals and limits are untuned and must be named constants.

## Open decisions

1. May a person add any widget they have permission for? Built as proposed (yes); say if it should be role suggestions only.
2. Should the rule timer be on by default in the demo? Built as proposed (yes); `Jobs:ExceptionRulesEnabled=false` turns it off.
3. Is in-app only still right, or should the installed app also show an unread badge on its icon (proposed: not yet)?
4. Do the default task lists above match how you see each persona?
