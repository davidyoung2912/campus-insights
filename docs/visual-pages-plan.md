# Visual pages: the showcase visualisations of Campus One

Plan for making data visualisation a highlight of Campus One: timelines, partial calendars, charts, journeys and depth-shaded 2.5D pictures that people can explore, with Winston or Hudson alongside to help read them. It covers **every app**: Campus Insights (where a page has no picture, or a weak one), Campus Living, Family, Crew, Leasing, Connect and the proposed apps. Like everything here it is a standalone demonstration over fictional synthetic data.

Second version, 22 December 2026. The first covered the non-Insights apps with flat pictures. All of it is kept; this version adds the pages built since by `industry-expansion-plan.md` and `collaboration-requirements-plan.md`, Campus Insights, depth and richer interaction, and Winston and Hudson on the pictures. **Nothing here is built.**

**Additive.** No existing page content, wording or control changes, and no existing chart is replaced or duplicated. Each new picture is a block added to a page; the list, table or card below it stays. The one visible change to what exists is the depth look on current Insights charts (section 3.5), which a Flat view switch turns off.

## Status

In build order. VP phases cover the constituent and proposed apps and shared groundwork; VI phases cover Campus Insights.

| Phase | Scope | Server work | Status |
| --- | --- | --- | --- |
| VP0 | Groundwork: kit, depth engine, interaction, Show me and Ask, stylesheet, page register, gate, gallery | None | Built (not yet looked at) |
| VP0D | Fuller demonstration data | SQL seed (you run it) | Built, not yet run |
| VP1 | Showcase in Insights, Living, Family, Crew and Leasing. **Stops for your review** | None | Built; VI1 started after it with no changes asked |
| VI1 | Insights: executive and property pages | None | Built (not yet looked at) |
| VI2 | Insights: finance, asset, pricing and collections | None | Built (not yet looked at) |
| VI3 | Insights: operations | None | Built (not yet looked at) |
| VI4 | Insights: Work and coordination | None | Built (not yet looked at) |
| VI5 | Insights: oversight functions and personal pages | None | Built (not yet looked at) |
| VI6 | Insights: industry-expansion pages | None | Built (not yet looked at) |
| VI7 | Insights: Mycroft, Winston and studio | None | Built (not yet looked at) |
| VP2 | Living resident, first half | None | Built (not yet looked at) |
| VP3 | Living resident, second half | None | Built (not yet looked at) |
| VP4 | Family: guarantor and payer | None | Built (not yet looked at) |
| VP5 | Family: supporter and delegate | None | Built (not yet looked at) |
| VP6 | Crew | None | Built (not yet looked at) |
| VP7 | Leasing: public, applicant and supporter | None | Built (not yet looked at) |
| VP8 | Leasing: consultant and tour coordinator | None | Built (not yet looked at) |
| VP9 | Leasing: manager and marketing | None | Built (not yet looked at) |
| VP10 | Connect | None | Built (not yet looked at) |
| VP11 | Living roommate and staff, and the new team pages | None | Built (not yet looked at) |
| VP12 | Home pages, shared frame, proposed apps, placeholders | None | Built (not yet looked at) |
| VP13 | Pictures that need new fields | `dotnet` | Built; builds and runs (your check, 23 December 2026) |
| VP14 | Close-out and showcase tour | None | Built; your phone, theme and print checks are open; bundle budget still fails |

## 1. Summary

1. **One set of shared pictures, reused everywhere.** A date looks the same on a repair, a tour and a partner obligation. That gives consistency without per-page artwork.
2. **The fields are already there.** VP1 to VP12 and VI1 to VI7 draw fields the pages already receive, apart from rows marked (VP13): no new endpoint or table; VP0D adds more demonstration rows.
3. **Start with what catches the eye.** A journey ribbon with Hudson on it, a "where your money is" bar, a turn-unit tile grid, a charges timeline and three Insights pictures go first, so the look can be judged before it spreads.
4. **Every page is accounted for.** Each page of every app has a picture, keeps the charts it already has, or has a stated reason for none.
5. **Honest pictures.** Nothing is invented, estimated or compared that the server did not send. Sparse data gets a small picture or none.
6. **Impressive, and still honest.** Depth, light and motion draw the eye; values are always read from a true baseline on a flat face, and a flat view is one tap away.
7. **Made to be explored.** Hover, tap, drill in, scrub through time, filter the page from a mark, and ask Winston or Hudson about what you are looking at.
8. **Insights gets the biggest step.** It has a large chart library, but most Work, coordination, oversight and new expansion pages have only lists and cards.
9. **One headline picture per area** (section 3.6), so each app has something worth showing.

## 2. What the code does today

| Area | Today | Where |
| --- | --- | --- |
| Living resident pages (37 live) | Cards and lists. Graphics: one `<progress>`, a pill stepper on repairs, a big countdown number | `src/features/living/ui/LivingReadiness.tsx:84`, `LivingFix.tsx:78` |
| Living staff (36) and roommate (12) pages | Text lists and forms; no graphic | `features/constituent/ui/Living{Desk,Assistant,Manager,Household}Pages.tsx`, `staffParts.tsx` |
| Family | Cards, `dl` facts, badges; no graphic | `FamilyMoney.tsx:51`, `FamilyDocuments.tsx:49`, `FamilySupporter.tsx`, `FamilyDelegate.tsx` |
| Crew | One `<progress>` per batch | `CrewBatches.tsx:56`, `:177` (schedule) |
| Leasing | Lists, tables, status pills; no graphic on any page | `Leasing*.tsx` |
| Connect | All live data is one long stack on `/connect/me`; the tab pages are placeholders | `ConstituentMe.tsx:49` |
| Proposed apps | Static text placeholders, no data | `domain/constituentApps/` |
| Insights charts | About 50 hand-built SVG forms (line to sunburst, Sankey, room board, critical path, process map), with hover, keyboard reading, brush zoom, legend solo, view-as, full screen, export and a table view. No depth shading | `src/shared/widgets/logic/chart.ts:7`, `ui/ChartWidget.tsx` |
| Insights dashboards | Performance, finance, facilities, asset, marketing, pricing, collections, turns, maintenance and the 42 review pages are already charted | `server/CampusInsights.Api/Domain/ReviewCatalog.cs`, `Metrics/` |
| Insights pages without pictures | Most Work, coordination and teamwork pages; process, value, planners, season, predictions, records, NOI tree; development, legal, investor and partnerships are mainly KPIs and tables | `src/features/{work,process,value,planners,season,predictions,records,legal,investor}/ui` |
| Forms without Show me | The special forms get no step-through | `src/shared/widgets/ui/ChartWidget.tsx:112` |
| Linked highlight and pick | Linked highlight works inside a dashboard body only; pick-to-filter only on the review screen | `shared/widgets/ui/DashboardBody.tsx:56`, `ChartPickContext.ts` |
| Winston from a chart | Fixed-text questions carrying the chart's title, series and labels, no ids | `shared/widgets/logic/winstonHandoff.ts`, `ui/InsightDetail.tsx` |
| Winston page tour | Outlines only `.ranking`, `.chart`, `.export-bar` and `.kpi` | `features/assistant/logic/tourAnchors.ts:5` |
| Hudson help | A question box over fixed help topics; reads no account data and calls no server | `shared/helper/HelperSheet.tsx` |
| New team pages | Day board, incidents, resident notices, announcements, heads-ups and an inbox in Living and Leasing staff apps: lists and badges | `features/constituent/ui/TeamCoordination.tsx`, `TeamInbox.tsx` |

The Insights charts are not reused in the constituent apps: their input model, menus and table fallbacks are dashboard-shaped, and those pages need dates, stages and small counts. In Campus Insights the reverse applies: new views are added to `ChartWidget`, not built beside it. Both share the depth engine and the interaction logic.

## 3. Proposals

### 3.1 The picture kit (`src/shared/visual/`)

| Picture | What it shows | Typical use |
| --- | --- | --- |
| **Journey** | Path of named stages with a "you are here" marker (Hudson or the owl) | Lease phases, application, tour route |
| **Flow** | The same path with fixed words and no data | Processes and preview pages |
| **Steps** | Compact stage stepper | Repairs, documents, hand-offs |
| **Timeline** | Vertical dated events, an icon per kind | Histories, messages, handoffs |
| **Rail** | Horizontal line with a today marker and dated marks | Deadlines and expiries |
| **Span** | One or more periods against today (stacked, a Gantt) | Lease, access, cover, campaigns |
| **Calendar** | Month grid or week strip with dots and stay spans | Tours, slots, events, shifts |
| **Lanes** | A day split into time lanes | Tour day, amenities, arrivals |
| **Ring** | Done of total | Checklists, confirmations |
| **Split** | One bar in labelled parts | Money, states, outcomes |
| **Bars** | Labelled bars with an optional target tick | Rent, capacity, spend, counts |
| **Dots** | Points by date or value, ratings | Payments, ratings, comparisons |
| **Tiles** | A grid of labelled states | Turn board, rooms, who-sees-what |
| **Arrows** | Who owes whom | Bill split |

Pictures added in this version:

| Picture | What it shows | Typical use |
| --- | --- | --- |
| **Skyline** | One shaded isometric tower per property, grouped by region; height is the value, from zero | Portfolio home, comparisons |
| **Building** | A 2.5D building of unit blocks, coloured and iconed by state | Turn board, room assignment, inspections |
| **Terrain** | A shaded grid of columns: week by category | Workload ahead, readiness, activity |
| **River** | Steps laid against dates with what holds up what, planned against expected | Operating cycles, projects, cases |
| **Flow map** | Stages as raised nodes with links, waiting counts on each | Process time, automations, approvals |
| **Stairs** | Raised steps by period, two bases kept apart | Value record, capital flow |
| **Day theatre** | Hour lanes with cards at their times and a now line on the demonstration day | Team day, tours, arrivals |
| **Dial** | A 24-hour or 12-month ring with arcs and markers | Quiet hours, obligations year, cadence |
| **Gauge** | One value against its threshold or limit | Exceptions, predictions, caps |
| **Swimlanes** | Items in lanes by owner or state, placed by date or age | Work queue, approvals, handovers |

Sketches:

```
Journey (Living Home)
  Pre-arrival ──── Move-in ──── Daily life ──── Community ──── Renewal ──── Move-out
      ✓               ✓            (Hudson)          ○              ○            ○
                                  you are here

Deadline rail (Family charges)
  ──■ Nov rent (paid)────■ Utilities (overdue)──┃today┃────▲ Dec rent (in 9 days)────▲ Fee──

Split bar (Living deposit)
  [ Coming back to you ████████████ │ Agreed deductions ███ │ On hold ▒▒ ]

Turn board (Crew schedule, one row per floor)
  Bldg B · Fl 3   [✓][✓][✓][↻][ ][ ][ ]     ✓ done   ↻ rework   ! past its day
  Bldg B · Fl 4   [!][ ][ ][ ][ ][ ][ ]
```

### 3.2 Rules for every picture

- **Placement:** its own block above the list it summarises, under the `PageHeader`. On a phone it is one screen-width, at most about 200px tall, so the list is still visible. A headline picture (section 3.6) may be taller, up to about 280px on a phone and 420px on a desktop (starting values, untuned), and can be folded away; the choice is kept per device.
- **One new stylesheet,** `src/styles/visuals.css`, new class names only, colours only from `themes.css` tokens. No existing rule is edited. New colour pairs join `PAIRS` in the contrast test.
- **No new library.** Hand-built SVG and CSS (ADR-013).
- **Logic is framework-free** (`shared/visual/logic/`, tested in node): date placement, month grids, segment widths. Components are in `shared/visual/ui/`. Each app maps its own data in its `domain/` folder, so `shared/` imports no feature.
- **Server dates only:** "today" is `asOfDate` or `today` from the response, never the device clock. A page with no such field gets no today marker.
- **No new figures in the client:** widths and positions are presentation; the client does not print a total, percentage or average the server did not send.
- **Hidden is not zero:** suppressed ("Fewer than 5") and unavailable values are drawn hatched and labelled, and are never worked out by subtraction.
- **Accessible:** state is shown by shape, icon and words as well as colour. Each picture has a one-sentence text label; keyboard focus reads a mark where marks carry detail. Any draw-in motion stops with Reduce motion.
- **Quiet when empty:** nothing is drawn for an empty list, and timelines and rails need at least two points.
- **Print:** pictures are hidden on printed records.

### 3.3 Interaction and polish

Added at your request on 22 December 2026. Built into the kit, so every picture gets it without per-page work. The page's own list and controls are unchanged and remain the only way to act.

| Feature | Behaviour |
| --- | --- |
| Tap to explore | Tapping, clicking or pressing Enter on a mark opens a small detail card under the picture: name, date, state and amount as the server sent them. Escape or Close dismisses it and returns focus |
| Show in list | The detail card scrolls to the matching row, moves focus there and highlights it briefly. It never filters, reorders or hides anything. A row on another tab or page gets a link instead |
| Calendar days | Tapping a day lists that day's items in the detail card |
| Linked highlighting | Pictures on one page light up the same item together (a charge on the rail and its segment in the split bar) |
| Draw-in | A short entrance as a picture first appears, off with Reduce motion or the device setting; never repeated on refresh |
| Full screen | Turn board, campaign timeline, calendars and lanes can expand in a dialog (`useDialog`: focus trap, Escape) |
| View as list | Every picture offers its own values as a plain list, for screen readers and anyone who prefers text |

Not included in the constituent apps: export and chart-type switching, which suit analysts more than those pages. Campus Insights keeps both.

Added in this version, for every picture where it makes sense:

| Feature | Behaviour |
| --- | --- |
| Drill in | Skyline to property to building to unit, with a trail back. Each level is a route or a dialog, so Back works |
| Time scrubber | A slider with step and Play over dated series; the date shown is always written out. Paused by default, stopped by Reduce motion |
| Filter the page | Choosing a mark in Insights can filter the lists on the page through `ChartPickContext`, with a visible chip to clear it. The constituent apps keep highlight-only |
| Compare two | Pin two marks and see their values side by side; no difference is computed unless the server sent one |
| Layers | Switches for planned, expected, actual, threshold and today |
| Flat or depth | One switch, kept per device |
| Tilt | Three fixed viewing angles for Skyline, Building and Terrain, by buttons and arrow keys. No free rotation |
| Act from a mark | The detail card carries the same action button as the row (open, acknowledge, approve) and opens the same dialog. A picture itself changes nothing; nothing is dragged to reschedule |
| Presentation | Headline pictures join `PresentationMode` with a written caption |

### 3.4 Show me, with Hudson or Winston

The companion sits beside a picture with one line reading it, for example "Your utilities charge is overdue". **Show me** steps through the points that matter, spotlighting each mark in turn, with Back, Next and Done.

- **Who speaks:** the product's own companion (`Companion`, `helperName`): Hudson where the app uses Hudson, Winston (the owl) where it uses the owl.
- **Where the words come from:** fixed rules over the data already on the page, written as pure functions in each app's `domain/` folder and tested. No language model, no new endpoint, no request to Winston's or Insights' services.
- **What it may say:** states, dates and names the server sent, in a stable order (overdue, due soon, next, done). No new totals, counts or averages, no cause, no promise, nothing about other people beyond what the page already shows, and nothing worked out from a hidden value. Never "AI" or "language model".
- **Quiet:** if no rule applies there is no line. At most one companion line per page; it can be hidden, and the choice is kept per device through `deviceStorage`.
- **Campus Safety:** process explanation only, never advice in an incident.

A free-form "ask Hudson about this picture" chat is not part of this plan.

Added in this version:

| Feature | Insights (Winston) | Other apps (Hudson, or the owl where the app uses it) |
| --- | --- | --- |
| **Ask about this** on a mark's detail card | Uses the existing Winston hand-off (`ask({ question, chart })`): fixed question text, labels, no ids; shown only with permission | Opens the existing help sheet on the topic for that picture, with starter chips. No server call, no account data |
| **Show me** | Extended to the special forms, which have none today | As above |
| **Walk me through this page** | The page tour gains anchors for the new pictures | Show me covers this |
| **Answer with a picture** | A Winston answer's "show on page" link lands with the mark highlighted, using the existing `highlight` router state | Not offered |
| **Caption** | In presentation and tour, the companion reads the fixed one-sentence label | Show me line |

Winston keeps its nine read-only tools and gets no new one. Nothing is drafted or sent without the existing confirm step. A companion never suggests a cause or promises an outcome.

### 3.5 Depth, light and motion (2.5D)

The "3D" look is hand-built isometric SVG and CSS transforms: no WebGL and no 3D library, so the kit keeps keyboard reading, themes, contrast checks and printing (to be recorded as ADR-019).

| Element | Rule |
| --- | --- |
| Projection | Isometric or parallel only. No perspective on anything that carries a value, so equal values look equal |
| Faces | The front face or edge is measured from a zero baseline; top and side faces are shading from the same theme colour |
| Never | 3D pie or donut, foreshortened axes, depth used to mean a number, a tall block hiding another (order, tilt and Flat view solve it) |
| Light | One light source, soft shadow from `--elev-1` to `--elev-3`, gentle gradient, a raised and glowing state for the chosen mark |
| Motion | Towers rise, river fills, path walks once on first view; hover lifts. All off with Reduce motion or the device setting |
| Flat fallback | High contrast, forced colours and print draw flat; a switch offers it everywhere |
| Phone | Fewer faces and labels; where blocks would be under 44px, tapping opens the group as a list |
| Existing Insights charts | Bars, stacks, treemap, funnel, waterfall, room board and heatmap gain the shaded style through one class. Line, scatter and similar get soft fills and shadow only |

### 3.6 Headline pictures

The pieces worth showing first. Fields are from the current responses unless marked (VP13).

| Picture | Page | What you can do | Data |
| --- | --- | --- | --- |
| **Portfolio skyline** | Insights Home and Performance | Tilt, hover a tower, pick a region, drill to the property, ask Winston | The ranking already shown as tiles; bed footprint (VP13) |
| **Why NOI moved** | `/finance/why` | Open branches as a shaded impact tree beside a bridge; unexplained shown as its own block | `NoiTreeData`: actual, budget, impact, favorability, unexplained |
| **Work-ahead terrain** | `/work/ahead` | Columns by week and duty; tap one to list what is in it; projected items hatched | `Horizon.load` and `items` |
| **Cycle river** | `/work/cycles/:id` | Follow what holds up what; toggle planned and expected | `CycleStepData`: due, expected, completed, `holdsUp` |
| **Day theatre** | `/work/day` and Living team day | Hour lanes of tours, visits, arrivals and cover | `DayBoard`; visit windows to scale (VP13) |
| **Building view** | Insights turn board, Crew schedule | Unit blocks by building, state by colour and icon, filter by stage | `buildingCode`, `unitCode`, stage, risk; floors on Crew (`floorNumber`) now, on the turn board (VP13) |
| **Lease year path** | Living Home | Walk the six phases with Hudson, tap a phase for its dates | `stage`, `leaseStart`, `leaseEnd`, `today` |
| **Money horizon** | Family Charges | Raised markers on a deadline rail over a paid and due block | `charges[]`, `asOfDate` |
| **Tour day** | Leasing tour roster | Lanes by host with capacity blocks | `tours[]`, `capacity[]` |
| **Partnership year** | Connect `/connect/me` | A 12-month dial of obligations, packs and reviews | Obligations and reporting dates |

Sketches:

```
Skyline                                   Terrain (/work/ahead)
  North            South                    duty   wk1  wk2  wk3  wk4
   ▛▜              ▛▜                        Turns   ▁    ▆    █▒   ▃
   ▌▐ ▛▜    ▛▜     ▌▐                        Renew   ▃    ▃    ▅    ▇
   ▌▐ ▌▐    ▌▐ ▛▜  ▌▐                        Close   █    ▁    ▁    ▆
  E-001 E-002 S-003 S-004                              (▒ projected)

Cycle river                               Why NOI moved
  Post ▇▇▇┐        │today                   NOI ▇▇▇▇▇ vs budget
  Accrue   └▇▇▇┐   │                          ├ Revenue ▼▇▇
  Review        └▒▒│▒▒  late, holds up Pack   ├ Expense ▼▇
                                              └ Unexplained ▒
```

## 4. Phases

Order: groundwork, fuller demonstration data, a showcase you approve, then Campus Insights (the largest gain and the newest pages), then one app at a time so each page is visited once, then anything needing the server. The VI phases are set out after VP1 below. Each table lists every page in that phase. "None" means the page stays as it is, for the reason given. Every picture in VP2 to VP12 comes with the section 3.3 interactions; each app phase also writes its own Show me rules for the pages that have something worth pointing out. Flow pictures on preview pages get a companion line explaining the step, with no data.

### VP0 Groundwork (no page changes)

Everything later phases share, so that each app phase is only mapping data to pictures.

| Piece | Where | What |
| --- | --- | --- |
| Logic | `src/shared/visual/logic/` | Date placement on a rail or span, month and week grids, lane packing, segment and bar widths, suppressed and unavailable handling, the text label for each picture. Node tests |
| Components | `src/shared/visual/ui/` | Journey, Flow, Steps, Timeline, Rail, Span, Calendar (month and week), Lanes, Ring, Split, Bars (with target tick), Dots, Tiles, Arrows |
| Interaction | `src/shared/visual/ui/` | One frame around every picture: selection and detail card, Show in list, linked highlighting, draw-in, full screen, view as list (section 3.3). Selection and keyboard order are pure logic with tests |
| Show me | `src/shared/visual/` | Companion line and step-through (section 3.4); the sentence rules take facts in and give ordered points out, with tests for the wording limits |
| Styles | `src/styles/visuals.css` | New classes only, theme tokens only, four themes, text sizes, reduced motion, hidden in print |
| Contrast | `shared/design/contrast.test.ts` | New colour pairs |
| Page register | `src/shared/visual/logic/pageVisuals.ts` | One row per page of every app: its pictures, or the reason it has none. This plan's tables become its first content |
| Gate | `src/gates/visuals.test.ts` | Every page in every app definition and the Living catalogue has a register row; `visuals.css` uses tokens only; `shared/visual` imports no feature |
| Gallery | a route that exists only in the development build | Every picture with made-up sample values, with its interactions and Show me, so you can judge the look and feel without a database |

Added to VP0 in this version:

| Piece | Where | What |
| --- | --- | --- |
| Depth engine | `src/shared/visual/logic/iso.ts` | Isometric projection, face shading, draw order, tilt steps. Node tests, including that equal values give equal measured heights |
| New components | `shared/visual/ui/` | Skyline, Building, Terrain, River, Flow map, Stairs, Day theatre, Dial, Gauge, Swimlanes; each a lazy chunk |
| Insights forms | `shared/widgets/` | Those ten as `ChartWidget` forms with table and written summary; depth class for existing forms; Show me for forms; tour anchors |
| Ask about this | detail card | Winston hand-off in Insights; help-sheet topic elsewhere |
| Decision record | `docs/adr/019-depth-and-2-5d.md` | The rules in section 3.5 |
| Bundle gate | `scripts/check-bundle.mjs` | Unchanged budgets: 250 kB first load, 60 kB per screen chunk |

#### VP0 as built (22 December 2026)

| Piece | Where |
| --- | --- |
| Logic, with node tests | `src/shared/visual/logic/` (`model`, `dates`, `layout`, `iso`, `select`, `showMe`, `ask`, `prefs`, `pageVisuals`) |
| Components | `src/shared/visual/ui/` (`Picture` is the one way in; `PictureFrame`, `ShowMe`, `VisualLinkProvider`; each depth picture in `depth/`) |
| Styles | `src/styles/visuals.css`, loaded with the kit |
| Chart forms | `shared/widgets/logic/pictureForms.ts`, `ui/PictureForm.tsx` |
| Gate | `src/gates/visuals.test.ts` |
| Gallery (development only, no sign-in) | `/dev/pictures` (Winston) and `/living/dev/pictures` (Hudson) |

Changes from the plan:

- A choice of flat or depth is one switch for pictures and charts together. Existing charts get a shading class (bars, funnel, heat map, drawn shapes); line charts get the same soft shadow.
- Show me on the ten new forms uses mark states, else the highest and lowest of like values. Show me on the older special forms (Pareto and the rest) waits for VI6, which lists it.
- The ten new chart forms are not in the server's widget types, so no dashboard can send one yet. A page maps its response to the kit, or the type is added with the OpenAPI file in VP13.
- The About site now says fifty-five chart views, with a sample of each new one, because its gates hold that count to the code.
- "Ask about this" outside Insights can open the helper on a topic (`HelpAskContext`); each app phase passes the topic.
- Presentation captions come with the pages that show headline pictures (VP1 on).
- The bundle budget check was already failing before this phase (first load 305 kB of 250; `TeamCoordination` 142 kB of 60) and still does; this phase adds under 1 kB to first load, and the kit is its own chunk.

**Resume here (after VP0):** VP0 is built and committed on branch `visual-pages`. Next is VP0D below: `db/seed/125-visual-density.sql`, listed in `db/reset-manifest.json` and `run-all.sql`, with `db/02-verify.sql` and `docs/kpi-fixtures.md` updated, then `npm run db:check`. Stop at the end of each phase so the context can be cleared.

#### VP0D as built (22 December 2026)

`db/seed/125-visual-density.sql`, about three times the targets below at your request, in the manifest and `run-all.sql`; verify counts and `docs/kpi-fixtures.md` updated; `npm run db:check` passes. **Not run against SQL Server**, and the planned SQL review was stopped because you run the scripts. Short of the plan: charges cover only the months the unique keys and collections charts allow; no new document-expiry rows (slots full); no record-page timelines from `dw` facts. Also fixed: `seed/110-v5-field.sql` looked up `E001` (the code is `E-001`), so it inserted nothing.

**Resume here (after VP0D):** once your reset and `02-verify.sql` pass, VP1 (showcase, stops for your review).

### VP0D Fuller demonstration data (you run the SQL)

Added at your request on 22 December 2026, so calendars, timelines and boards have enough on them to judge. One pass for every app, before the showcase, so you run the database step once.

**Where:** a new seed, `db/seed/125-visual-density.sql` (60 is now taken; the highest today is 124), listed in `db/reset-manifest.json` and `run-all.sql`. No schema change. It only adds rows; existing rows, accounts and stories stay as they are.

| Area | What gets added (targets, untuned) |
| --- | --- |
| Living residents | A year of charges and payments, more requests at different stages with notes, parcels, guest passes, amenity bookings, events across two months, announcements, chores, bills, touchpoints |
| Living roommate and staff | Shifts and duties over four weeks, handoffs, callbacks, inspections, pulse rounds, shared tasks and bookings |
| Family | Charges and payments across several months, tasks with spread due dates, notices, delegate activity, help cases |
| Crew | Jobs across two weeks, turn batches with enough units per floor to fill the board, document and clearance expiry dates |
| Leasing | Tour slots and bookings across the month, leads with contact histories, application timelines, campaigns that overlap, spend months |
| Connect | Obligations across a year, several approved reporting packages, records, evidence and comments |
| Insights Work and coordination | Cases with timelines, two or three operating cycles with held-up and late steps, incidents (closed and one rehearsal), day-book entries, heads-ups, decision requests with votes, approvals of several ages |
| Insights expansion pages | Enough records per review list and per record kind to give a timeline; only where current seeds 60 to 124 are thin (checked first) |

Aim: a calendar month shows activity in most weeks, a timeline has 5 to 12 events, a turn board has 20 or more tiles, and at least one person in each role still has a quiet, empty state to check.

**Rules for the rows**

- Dates are offsets from the demonstration's today, so pictures do not go stale; history is never dated after it.
- Product limits are respected (guest passes, upcoming bookings, saved places, board posts), and every status has the earlier events that lead to it.
- Fictional people, codes and figures only; no links, phone numbers or card data.
- One transaction, skips itself when already loaded, like the other seeds.

**Knock-on effects, checked in this phase**

- `db/02-verify.sql` holds exact row counts (for example five resident requests): those checks are updated with the new totals.
- Hand calculations in `docs/kpi-fixtures.md` that are read from the seed are recalculated.
- Some of these rows feed Campus Insights and Mycroft (leasing funnel, vendor scorecards, resident communications, exceptions). The aim is to leave the property stories unchanged: rows are placed on the demonstration accounts, and where a measure would still move, the phase report names it.
- Existing lists on these pages get longer, since the pictures and lists read the same rows.

**Run list:** `npm run db:check` (mine), then you run the new seed and `db/02-verify.sql`, or a full `db/reset-db.ps1`. VP1 is built while you do.

### VP1 Showcase (stop for your review)

One signature picture in each of four apps (two in Living), each with the full interaction set and Show me, so you can try all of it before it spreads.

| App and page | Picture | Data already there |
| --- | --- | --- |
| Living Home | Journey of the six lease phases, Hudson on "you are here"; lease term span | `stage`, `leaseStart`, `leaseEnd`, `today` |
| Living Deposit tracker | Split (returning, agreed, on hold) and Steps | `MoveOutData.deposit`, `steps` |
| Family Charges | Rail and paid and due split | `charges[]`, `asOfDate`, `balanceDue` |
| Crew Schedule | Turn board: unit tiles by building and floor | `batches[].units[]` |
| Leasing tour roster | Day lanes by host and capacity bars | `tours[]`, `capacity[]` |
| Insights Home | Portfolio skyline with Show me and Ask Winston | The portfolio ranking |
| Insights Why NOI moved | Shaded impact tree and bridge | `NoiTreeData` |
| Insights Work ahead | Terrain | `Horizon` |

The review also settles the look: how strong the depth is, whether Flat or depth is the default, and whether tilt earns its place. Check too that the industry and collaboration database steps your showcase accounts need have been run.

Those pages are then finished; the app tables below still list them for completeness. You look at them on a phone and a desktop, light and dark, and say what to change before the pictures spread, including whether Show me earns its place.

#### VP1 as built (22 December 2026)

| Page | Picture | Mapping |
| --- | --- | --- |
| Living Home | Journey of the six phases, lease term span | `living/domain/pictures.ts` |
| Living Deposit tracker | Split, Steps | `living/domain/pictures.ts` |
| Family Charges | Rail with the date slider, split with one part per charge; the two light up together | `constituent/domain/familyPictures.ts` |
| Crew Schedule | Turn board, one row per building floor; a tile's card has the row's own buttons | `constituent/domain/crewPictures.ts` |
| Leasing tour roster | Lanes by host, booked against capacity bars | `constituent/domain/tourPictures.ts` |
| Insights Home | Skyline with region chips, above the widget board | `home/logic/skyline.ts`, `home/ui/HomeSkyline.tsx` |
| Why NOI moved | Flow map of raised blocks with one branch open at a time, and a budget-to-actual bridge; unexplained is its own block and step | `finance/logic/noiPictures.ts` |
| Work ahead | Terrain | `work/logic/aheadPictures.ts` |

Tests: `src/gates/showcasePictures.test.ts`. "Ask about this" uses the Winston hand-off in Insights and a new "Reading the pictures" helper topic elsewhere.

Changes from the plan:

- The skyline is drawn from the first Home ranking of properties that can stand on a zero baseline; a ranking with a negative value is skipped, so some Home pages have none. Towers are labelled with the property code; the name is on the detail card.
- The family split has one part per charge, because the response has no paid or due totals. The balance in its title is the server's.
- A tour is placed on the track by the time of its property's capacity row; a tour with no such row is listed, not placed.
- Not done: headline pictures are not yet slides in Present this page.
- The bundle budget check still fails as before (first load about 305 kB of 250; `TeamCoordination` about 143 kB of 60).

**Resume here (after VP1):** stopped for your review of the look (depth strength, flat or depth as the default, tilt, Show me, picture height on a phone). Say what to change; then VI1.

### Campus Insights phases (VI1 to VI7)

Rules for all of them: a page that is already charted gets depth and interaction, **not a second chart of the same figures**. New views go through `ChartWidget` so they keep the table, summary, export and Winston hand-off. Fields marked (VP13) wait for the server.

### VI1 Executive and property pages

| Page | Picture | Shows or adds |
| --- | --- | --- |
| Home (`/`) | Skyline, Day theatre | Portfolio towers; my actions and deadlines on a week strip |
| Performance | Skyline, Swimlanes | Towers for the ranked measure; waiting leads and tours by age. Existing charts get depth |
| Property | Building | Buildings as blocks sized by the inventory shown; leased against beds |
| Property structure | River, Stairs, Rail | Lifecycle dates; ownership shares; document expiry |
| KPI page | Skyline, Gauge | Properties on one measure; value against target. Existing trend kept |
| Weekly, Packs | Existing board | Depth, presentation captions, week timeline on Weekly |
| Compare (`/me/compare`) | Dumbbell, Radar (existing forms) | Chosen properties side by side |
| Alerts | Swimlanes | Notices by severity and date |
| Value record (`/value`) | Stairs | Found and acted by quarter; measured and estimated as separate stairs, never added |

#### VI1 as built (22 December 2026)

| Page | Picture | Mapping |
| --- | --- | --- |
| Home | The VP1 skyline, and my dated open actions on a calendar | `home/logic/myWeek.ts` |
| Performance | Skyline where the view has a property ranking; waiting leads, questions and tours in lanes, oldest first | `shared/widgets/logic/skyline.ts`, `performance/logic/pictures.ts` |
| Property | Building: a block per building and floor plan, height the beds, solid part leased | `performance/logic/pictures.ts` |
| Property structure | Lifecycle river, ownership share stairs, document expiry rail | `portfolio/logic/pictures.ts` |
| KPI page | Skyline of the properties; gauge against the target | `kpi/logic/pictures.ts`, `kpi/ui/KpiSkyline.tsx` |
| Weekly | Timeline of overdue, completed and decided | `teamwork/logic/weekPicture.ts` |
| Compare | Percentage measures: dumbbell for two properties, profile for more (the chart widget) | `studio/logic/compareChart.ts` |
| Alerts | Notices in lanes by date | `alerts/logic/pictures.ts` |
| Value record | Stairs for found and acted on; separate stairs for measured and estimated | `value/logic/pictures.ts` |

Tests: `src/gates/insightPictures.test.ts`. No server or seed change.

Changes from the plan:

- Home uses the calendar, not the day theatre: actions have due dates and no times.
- Alerts lanes are "Action needed" and "For information": a notice has no severity.
- The skyline moved to `shared/widgets` so Home, Performance and the KPI page share it.
- The building view now sizes blocks by value and fills the target part; the gauge can call its line "target".
- Packs is unchanged (its charts already have depth). Presentation captions are not done.
- The dumbbell prints "first then second", its existing wording, which suits periods better than two properties.
- `bundle:check` still fails as before (first load 306 kB of 250; `TeamCoordination` 143 kB of 60).

**Resume here (after VI1):** VI2 next.

### VI2 Finance, asset, pricing and collections

| Page | Picture | Shows or adds |
| --- | --- | --- |
| Finance, property finance | Existing charts, Stairs | Depth; collections forecast card as columns with its history and backtests |
| Why NOI moved | Impact tree, Waterfall | Branches by impact and favourability; unexplained as its own block |
| Collections | Sankey, Calendar | Roll between aging states if the response carries flows, else (VP13); promises by date. Existing charts kept |
| Pricing | Gauge | Concession used against cap, per plan |
| Asset | None new | Already charted; depth only |
| Planners | Swimlanes, Gauge | Proposed lines between their min and max; constraints met and unmet |

#### VI2 as built (22 December 2026)

| Page | Picture | Mapping |
| --- | --- | --- |
| Finance | Stairs: cash received, the method tested on earlier months, forecast. Three flights, never added | `finance/logic/forecastPictures.ts` |
| Property finance | The same stairs for the property, three months ahead | `finance/ui/PropertyForecastStairs.tsx` |
| Why NOI moved | Nothing new: the impact tree and bridge were built in VP1 | |
| Collections | Flow diagram of the 30-day roll (chart widget, beside the grid); calendar of promised payments | `collections/logic/collectionsModel.ts` |
| Pricing | Gauge of concession beds used against the cap | `pricing/logic/pricingModel.ts` |
| Asset | None new; charts already have depth | |
| Planners | Lanes: proposed, left out, not satisfied | `planners/logic/pictures.ts` |

Tests: `src/gates/insightPictures.test.ts`. No server or seed change.

Changes from the plan:

- The planner gauge (lines between their min and max) is left for VP13: a proposed line carries only text cells.
- Planner lanes show up to 8 cards each (`PLAN_LANE_CARDS`, untuned); the list below has every line.
- The promise calendar covers the accounts in the list to chase, and its title says when those are only the largest.

**Resume here (after VI2):** VI3 next.

### VI3 Operations

| Page | Picture | Shows or adds |
| --- | --- | --- |
| Turn board | Building, Terrain | Units by building, state and risk; days to move-in. Stacked by floor (VP13) |
| Turn move-outs | Calendar | Move-outs by day |
| Maintenance | Swimlanes | Triage queue by age. Existing charts kept |
| Crew review | Ring, Day theatre | Checklist done of total; crews by work date |
| Facilities | None new | Already charted; depth and linked highlight |
| Procurement | Treemap (existing form) | Spend by vendor, if not already shown by the page's charts |
| Marketing | None new | Already charted; campaign River (VP13) |
| Data health | River, Gauge | Load runs through time; rows rejected against rules |

#### VI3 as built (22 December 2026)

| Page | Picture | Mapping |
| --- | --- | --- |
| Turn board | Building: units by building, worst first, up to 10 each | `turns/logic/pictures.ts` |
| Turn move-outs | Calendar by lease end | the same file |
| Maintenance | Lanes: triage queue by priority, oldest first | the same file |
| Crew review | Gauges: checklist done of total for jobs waiting; calendar of turn crew batches | `facilities/logic/pictures.ts` |
| Facilities, Marketing | None new; already charted | |
| Procurement | None new: the vendor spend chart already offers the treemap view | |
| Data health | River of the latest load runs; gauges of quality rules failing and rows rejected | `dataops/logic/pictures.ts` |

Tests: `src/gates/insightPictures.test.ts`. No server or seed change.

Changes from the plan:

- No terrain on the turn board: it would need counts the server does not send (VP13). Units are unsized blocks, so days to move-in are in each block's words.
- Maintenance lanes are priorities, not age bands: no age threshold exists to band by.
- Crew review uses gauges, not rings (one per job), and a calendar, not the day theatre: batches have work dates and no times.
- `BUILDING_UNITS`, `QUEUE_LANE_CARDS`, `CHECKLIST_GAUGES` and `RUNS_DRAWN` are untuned starting values.

**Resume here (after VI3):** VI4 next.

### VI4 Work and coordination

| Page | Picture | Shows or adds |
| --- | --- | --- |
| Work, team queue, inbox | Swimlanes | Due date by lane, age and severity; choosing a lane filters the list |
| Action | River, Gauge, Flow map | Lifecycle to date; expected against actual; what blocks what |
| Exception | Gauge | Observed against threshold, with exposure as sent |
| Case | River, Swimlanes | Stage track, timeline, who has the turn |
| Approvals | Swimlanes | Waiting items by age |
| Day | Day theatre | Arrivals, tours, visits, deadlines, cover |
| Field checks | Calendar, Tiles | Checks due and missed |
| Work ahead | Terrain, Rail | Load by week and duty; horizon items with readiness |
| Places, place, thread | Building, Rail | What is coming up at a place; threads stay plain |
| Incidents, incident | River, Ring | Phase ribbon and event log by time; check-ins of total. Safety wording: not an alarm system |
| Resident notices | Flow map | Draft to sent, by state |
| Announcements | Bars, Ring | Confirmations by place (server percent) |
| Cycles, cycle | River | Critical path, late and held-up steps |
| Commentary | Bars, Ring | Actual against budget and previous; explained of total |
| Decision requests | Ring, Dots | Votes cast; projected against actual once recorded |
| Shared outside | River | Exchanges and reply-due dates |
| Handovers | Flow map | From, to, accepted or not |
| Answers | Rail | Review dates |
| Roll-outs | Tiles | Properties by status, due and late |

#### VI4 as built (22 December 2026)

| Page | Picture | Mapping |
| --- | --- | --- |
| Work: actions, inbox | Lanes: open actions by priority; inbox by lane | `work/logic/pictures.ts` |
| Action | River of its dates; gauge actual against expected | the same file |
| Waiting on (actions and cases) | Flow map: what holds up what | the same file |
| Exception | Gauge observed against threshold, exposure in the detail | the same file |
| Case | Stage steps; river of the latest timeline entries | the same file |
| Approvals | Lanes by kind, oldest first | the same file |
| The day | Day theatre of tours | `shared/coordination/logic/pictures.ts` |
| Field checks | Calendar; latest check by unit as tiles | `work/logic/pictures.ts` |
| Work ahead | Terrain (VP1) and a rail of the next items | the same file |
| Place | Rail of what is coming up | the same file |
| Incidents, incident | River by declaration date; gauge of check-ins; river of the log | the same file |
| Resident notices | Lanes by state | `shared/coordination/logic/pictures.ts` |
| Announcement | Bars of the server's percent confirmed by property | the same file |
| Cycles, cycle | Gauges of steps done; river of steps, late ones kept | `work/logic/pictures.ts` |
| Commentary | Bars actual against budget | the same file |
| Decisions, decision | Rail by date needed; gauge of votes; bars actual against projected | the same file |
| Shared outside | Rail of replies due; timeline of an exchange | the same file |
| Handovers, answers, roll-outs | Lanes by state; rail by review date; gauges and tiles | the same file |

Tests: `src/gates/insightPictures.test.ts`. No server or seed change.

Changes from the plan:

- The day, announcement and resident notice views are shared with Campus Living's team pages, so their pictures appear there too (ahead of VP11). Ask Winston is offered in Insights only.
- Choosing a lane does not filter the list: the mark's detail card opens the record instead.
- No picture on the Places list (only conversation counts) or the Announcements list (no coverage). The team queue has none.
- The day theatre holds tours only: visits and deadlines carry no time.
- Flow maps of notices and handovers became lanes, since a count per stage would be worked out in the client. Check-ins and votes are gauges, not rings.
- Caps (`LANE_CARDS`, `TIMELINE_DRAWN`, `STEPS_DRAWN`, `RAIL_MARKS`, `GAUGES_DRAWN`, `NOTICE_CARDS`) are untuned starting values.

**Resume here (after VI4):** VI5 next.

### VI5 Oversight functions and personal pages

| Page | Picture | Shows or adds |
| --- | --- | --- |
| Development, project work | River, Dots | Gates and milestones against plan; slip days |
| Partnerships and Connect staff pages | Dial, Gauge | Obligations year; commitment delivery |
| Investor, owner shared | Stairs, Treemap | Contributions and distributions; vehicles |
| Legal | Rail, Ring | Obligations by due date; done of total |
| Governance | Gauge, Calendar | Dataset age against limit; review calendar |
| Access, vendor directory, family invitations | River | Grant spans, last review, expiry |
| Responsibilities | Tiles | Duty by property: primary, backup, gap |
| Collaboration health, work measures | Gauge, Bars | Current measures; trends (VP13) |
| Meetings and meeting mode | Dial, Ring | Cadence; agenda covered |
| Team | Bars | Open and overdue per person as shown |
| Decisions | River | Decisions by date |
| Notices preferences | Dial | Quiet hours and cover dates |
| Snapshots, exports, scheduled reports | Rail | Dates and states |
| Slack, channels, shared | Gauge, Rail | Pending, failed and oldest age; share expiry. Messages stay plain |
| Me, settings, welcome, search, glossary, following, saved collections | None | Profile, forms and lists |

#### VI5 as built (22 December 2026)

| Page | Picture | Mapping |
| --- | --- | --- |
| Projects | River of critical milestones against baseline; forecast finish as dots; stage gates as steps | `development/logic/pictures.ts` |
| Partners | Dial of open obligations; gauges of complete against due per agreement | `partnerships/logic/pictures.ts` |
| Ownership | Stairs: committed, contributed and distributed per vehicle | `investor/logic/pictures.ts` |
| Legal | Rail of open obligations; gauges of complete against due per vehicle | `legal/logic/pictures.ts` |
| Governance | Gauges of dataset age against limit; rail of next metric reviews | `governance/logic/pictures.ts` |
| Access | Rivers of temporary access, grants and family invitations; rail of company document expiries | `access/logic/pictures.ts` |
| Responsibilities | Tiles of duties with a gap; gauges of the share measures on the two measure cards | `responsibility/logic/pictures.ts` |
| Slack channels, shared channels | Bars of the posting queue; rail of share end dates | `slack/logic/pictures.ts` |
| Meetings, meeting mode | Dial of next meetings; ring of agenda covered | `meetings/logic/pictures.ts` |
| Team, decisions | Lanes of open work by owner; river of decisions | `teamwork/logic/pictures.ts` |
| Notices and cover | Dials of quiet hours and cover dates | `work/logic/noticePictures.ts` |
| Snapshots, exports, reports | Rails by date | `reports/logic/pictures.ts`, `domain/pictures.ts` |

Tests: `src/gates/insightPictures.test.ts`. No server or seed change.

Changes from the plan:

- The dashboard pages (projects, partners, ownership, legal) draw from their own table widgets, so a picture appears only when the dashboard sends the table.
- Ownership draws nothing when vehicles are in more than one currency, and has no treemap of its own.
- Legal and governance use gauges and rails instead of a ring and a calendar: a ring is one total, and the calendar shows only one month.
- Team is lanes by owner, not bars: a count per person would be worked out in the client.
- The Slack workspace page has no picture: it has no queue figures, and messages stay plain.
- Only share measures are gauged; times and counts have no line to be measured against. No trends (VP13).
- The reports page draws recent exports; scheduled run dates are read one report at a time and are not drawn.
- `RAIL_ITEMS`, `GAUGE_ITEMS`, `DIAL_MARKS`, `VEHICLE_FLIGHTS`, `GAP_TILES`, `OWNER_CARDS` and `DECISION_MARKS` are untuned starting values.

**Resume here (after VI5):** VI6 next.

### VI6 Industry-expansion pages

| Page | Picture | Shows or adds |
| --- | --- | --- |
| Reviews hub | Tiles | One tile per review grouped by area; headline figure (VP13) |
| Each of the 42 review pages | Existing charts | Depth, Show me on special forms, chart-to-list pick (exists), a Building look for room board and stack. No duplicate charts |
| Review row panel | River | The record's history beside its existing small chart |
| Records (`/records/:kind/:id`) | River, Flow map | Dated moments; links to related records as a small map |
| Process time | Flow map | Steps with median days, waiting, oldest and returns |
| Predictions | Gauge | Typical miss against its limit; withheld stays withheld; miss history (VP13) |
| Season | River, Stairs, Skyline | Week track with decisions on it; property state today. Week-by-week replay (VP13) |
| Automations | Flow map | Trigger, condition, draft, tell; dry-run count. Fire history (VP13) |
| Resident communications | Terrain, Bars | Phase by status; acknowledgements; age of open items |
| Field mode lists | Ring | Checks done of total |

#### VI6 as built (22 December 2026)

| Page | Picture | Mapping |
| --- | --- | --- |
| Reviews hub | Tiles, one per review by area | `reviews/logic/pictures.ts` |
| Review pages | Building as a second view of stack plans and room boards; Show me on the special chart forms | `shared/widgets/logic/pictureForms.ts` (`asBuilding`), `formInsights.ts` |
| Review row panel | River of each record's history | `reviews/logic/pictures.ts` |
| Records | Flow map of linked records; river of dated moments | `records/logic/pictures.ts` |
| Process time | Flow map of each path's steps | `process/logic/pictures.ts` |
| Predictions | Gauges of typical miss against limit | `predictions/logic/pictures.ts` |
| Season | Week steps with decisions; bars by property against the seeded path or work opened | `season/logic/pictures.ts` |
| Automations | Flow map of when, draft, tell; one for the dry run | `automations/logic/pictures.ts` |
| Resident communications | Terrain of open items by property and phase; bars of days open | `residentcomms/logic/pictures.ts` |
| Field checklists | Ring of items answered (Field checks and Crew) | `domain/pictures.ts` |

Tests: `src/gates/expansionPictures.test.ts`. No server or seed change.

Changes from the plan:

- Show me on the special forms is words only: they have no spotlight. It names problem and watch items, or the highest and lowest where that reads honestly; survival, box plot, rank, bubble and the like stay quiet.
- The building view is offered only while a stack plan or room board has no more than `MAX_BLOCKS` entries.
- Season has no river, stairs or skyline: weeks carry no dates, and property names are too long for tower labels.
- Automations have no condition field, so the map is when, draft, tell.
- Resident communications pictures have no Ask Winston: their labels carry unit codes.
- `HISTORY_DRAWN`, `MOMENTS_DRAWN`, `LINKS_DRAWN`, `LABEL_LENGTH`, `AUTOMATIONS_DRAWN`, `PHASE_CELLS` and `OPEN_BARS` are untuned starting values.

**Resume here (after VI6):** VI7 next.

### VI7 Mycroft, Winston and studio

| Page | Picture | Shows or adds |
| --- | --- | --- |
| Mycroft overview | Flow map | Events through workers with pending depth |
| Events, findings | Terrain | Severity by monitor or status |
| Finding (both) | River, Gauge | State history; actual against threshold |
| Activity | River | Activity by time |
| Rule | Flow map, Bars | Checks and findings by state; versions |
| Delivery | Bars | By channel and failure |
| Winston administration | Bars, Gauge | Use against limits; outcomes |
| Winston conversation | Existing tables as charts | Evidence with "view as chart" through `compatibleKinds` |
| Report builder | Live `ChartWidget` preview | The server's result, in any view that reads honestly |
| Simulator, configuration | None | Controls and forms |

#### VI7 as built (22 December 2026)

| Page | Picture | Mapping |
| --- | --- | --- |
| Mycroft overview | Flow map: capture, events waiting, workers | `mycroft/logic/pictures.ts` |
| Events | Bars of accepted events by source | same |
| Findings | Terrain of the server's counts by severity and state | same |
| Finding (both) | Gauges of readings against limits; timeline of state changes | same |
| Activity | Timeline of the newest entries | same |
| Rule | Flow map of sources, monitor and latest check; bars of findings by state | same |
| Delivery | Bars by channel and state | same |
| Winston administration | Bars of prepared-step outcomes | same |
| Report builder | A `ChartWidget` for each unit, above the table | `studio/logic/builderCharts.ts` |

Tests: `src/gates/studioPictures.test.ts`. No server or seed change.

Changes from the plan:

- Events have no severity and the response no counts, so the page draws each source's event count instead of a terrain.
- The findings terrain uses the activity summary, so it covers every finding and does not follow the page's filter.
- Histories and activity are timelines, not rivers: entries often share a day, and a timeline shows the time.
- Rule versions carry no figure, so they stay a list.
- Winston has no use-against-limit gauge: the page has the limits but no usage figure.
- Winston conversation evidence has no chart: its values arrive as words. A numeric field is a VP13 item.
- The finding pages have no Ask on their pictures: evidence labels can carry unit codes, and the person's page already has Ask Winston.
- `SOURCE_BARS`, `HISTORY_DRAWN`, `ACTIVITY_DRAWN`, `EVIDENCE_GAUGES`, `OUTCOME_BARS` and `DEPENDENCIES_DRAWN` are untuned starting values.

**Resume here (after VI7):** the Insights phases are done. VP2 next.

### VP2 Campus Living resident: frame, Pre-arrival, Move-in, Daily routine

**Frame pages**

| Page | Picture | Shows |
| --- | --- | --- |
| Home | Journey, Span | the six lease phases with Hudson; lease term |
| Updates | Split, Rail | needs you, open, done; due dates |
| Update detail | Timeline | what happened, when, by whom |
| Me | Journey, Span | phase and lease term |
| My records | Timeline | acknowledgements and requests by date |
| Family access | Span, Tiles | sharing window; person by topic |
| How you are told | Lanes | quiet hours on a 24-hour band |
| Welcome | Journey | where this phase sits |
| Words, Privacy, All sections, Settings, Sign in, record search | None | reference, form and settings pages |

**Pre-arrival**

| Page | Picture | Shows |
| --- | --- | --- |
| Readiness | Ring | required items done, one ring per group |
| Documents | Steps | each document from not started to verified |
| Insurance | Steps | proof from started to verified |
| Move in slot | Calendar | days with open places, your slot marked |
| Fast pass | Calendar | arrival date tile, drawn like a ticket |
| Parking | Span | your loading window against the time now |
| Countdown | Calendar | month with the days left to move-in |

**Move-in**

| Page | Picture | Shows |
| --- | --- | --- |
| Inspection | Tiles | one tile per room area: recorded, has a defect, to do |
| First 48 hours | Flow | the six steps as a path |
| Pulse | None | a short question |
| Keys | Flow | collect, use, lost, return |
| Contacts | None | a contact list |

**Daily routine**

| Page | Picture | Shows |
| --- | --- | --- |
| Balance | Split, Bars | due, overdue, upcoming; ledger lines by month |
| Report | Flow | what happens after you send it |
| Track | Steps, Span | stages; expected window against today |
| Rate | Dots | the rating you gave |
| Packages | Bars | days each parcel has waited |
| Guests | Calendar, Ring | stays as spans; passes used of the limit |
| Amenities | Lanes | each day’s slots: open, full, yours |

#### VP2 as built (22 December 2026)

Every page in the VP2 tables with a picture now has it, mapped in `living/domain/residentPictures.ts` (Home, Me and Welcome reuse the VP1 journey in `pictures.ts`). Tests: `src/gates/residentPictures.test.ts`. No server or seed change.

Changes from the plan:

- Balance is bars, not a split: "due now" already includes what is overdue, and the client subtracts nothing. The ledger is one bar per charge (the latest `LEDGER_BARS`), not a total by month.
- Updates shows the server's counts as bars for the same reason ("open" includes "needs you"); the due dates rail uses the list being shown, so it follows the filter.
- Parking is lanes (the arrival slot and the loading zone inside it), because a span counts whole days.
- The fast-pass is a calendar day with the code on its card; no ticket styling.
- Readiness draws one ring per group, so it can have more than two pictures. Documents and Insurance draw one stepper per item inside one picture per group.
- The kit changed in two places: a stepper with grouped marks draws one path per group, and a calendar with nothing in the weeks around today opens on the month that has something, named above the grid.
- `LEDGER_BARS` and `RECORD_EVENTS` are untuned starting values.

**Resume here (after VP2):** VP3 next (Community, Renewal, Move-out).

### VP3 Campus Living resident: Community, Renewal, Move-out

**Community**

| Page | Picture | Shows |
| --- | --- | --- |
| Introductions | Tiles | who shares which interest |
| Agreement | Ring | who has confirmed |
| Chores | Tiles, Ring | this week’s rota; done of total |
| Events | Calendar | month with dots on event days |
| Announcements | Timeline | posts by date |
| Board | Bars | posts by category |
| Clubs | Bars, Ring | members per club; clubs joined of the limit |
| Packing | Ring, Bars | claimed of total, by group |
| Bills | Arrows, Bars | who pays whom; paid against share |

**Renewal**

| Page | Picture | Shows |
| --- | --- | --- |
| Your offer | Rail | offered, early rate ends, closes, new term |
| Sync | Ring | who has answered |
| Options | Bars | each option’s rent against today’s |

**Move-out**

| Page | Picture | Shows |
| --- | --- | --- |
| Self audit | Ring, Calendar | checks done; open booking days |
| Tracker | Split, Steps | returning, agreed, on hold; where it has got to |
| Forwarding | None | a form only |
| Donations | None | a static list of places |
| Final bills | Ring, Span | bills done; days left on the lease |
| Farewell | Journey | your year, all six phases |

#### VP3 as built (22 December 2026)

Every page in the VP3 tables with a picture now has it, mapped in `living/domain/residentLaterPictures.ts` (Tracker, built in VP1, is unchanged; Farewell reuses the VP1 journey). Tests: `src/gates/residentLaterPictures.test.ts`. No server or seed change.

Changes from the plan:

- Board is tiles grouped by category, not bars: the server sends no count per category and the client does not make one. It follows the filter.
- Packing is one ring per group, with no bars, for the same reason.
- Bills draws "who pays whom" and, beside it, what each person paid with their share marked. When nobody owes anything, only the second shows.
- The offer rail compares its dates with the resident's as-of date; Final bills' lease span carries the server's days left in its title.

**Resume here (after VP3):** VP4 next (Campus Family: guarantor and payer).

### VP4 Campus Family: guarantor and payer

**Money**

| Page | Picture | Shows |
| --- | --- | --- |
| Charges | Rail, Split | due dates; paid, due, overdue |
| Pay | Rail, Split | the same pair above the pay rows |
| Authority | Span | when your authority starts and ends (today marker in VP13) |
| Payments | Dots | payments by date and status |
| Recovery | Timeline | declined and reversed payments |
| Autopay | Span | the mandate inside your authority |
| Reminders | Tiles | reminder by channel |
| Billing answers | None | written answers only |
| Payment help | Timeline | asked and answered |

**Documents**

| Page | Picture | Shows |
| --- | --- | --- |
| Tasks | Rail, Ring | deadlines; done of total |
| Guaranty | Steps | sent, signed, submitted, accepted |
| Insurance | Steps, Span | proof status; cover to expiry |
| Obligation | Span | cover period against today |
| Obligation changes | Span | each version’s period, stacked |
| Access history | Timeline | signatures, proofs, payments, views |
| Guaranty help | Timeline | asked and answered |

**Move-in**

| Page | Picture | Shows |
| --- | --- | --- |
| Arrival | Flow, Timeline | arrive, park, unload; notices by date |
| Checklist | Ring | items done |
| Notices | Timeline | notices by date |

#### VP4 as built (22 December 2026)

Every page in the VP4 tables with a picture now has it, mapped in `constituent/domain/familyGuarantorPictures.ts` (Charges, built in VP1, is unchanged). Tests: `src/gates/familyGuarantorPictures.test.ts`. No server or seed change.

Changes from the plan:

- Pay draws the Charges pair; only a payable charge offers "Show in list", because only those have a row there.
- Authority and the two Obligation pages have no today marker: their responses carry no as-of date (VP13).
- Autopay draws the mandate and, on its own line, the day your authority ends: the response gives no start for the authority. Nothing is drawn with autopay off.
- Insurance cover runs from the as-of date to the end date, since no start of cover is sent; cover that has ended is its end day alone.
- Guaranty steps are Sent for signature and Signed. Submitted and Accepted appear only if the server says the guaranty reached them.
- A timeline with one item is not drawn, so a quiet history or a single failed payment shows the list only.

**Resume here (after VP4):** VP5 next (Campus Family: supporter and delegate).

### VP5 Campus Family: supporter and delegate

**Supporter**

| Page | Picture | Shows |
| --- | --- | --- |
| Shared move in progress | Journey | the shared milestones |
| Property and arrival information | Calendar | the move-in appointment |
| Family move in coordination checklist | Ring, Rail | tasks done and due |
| Shared document and task reminder | Rail | open tasks by due date |
| Resident shared resource guide | None | static guides and links |
| Family assistant for shared information | None | question and answer text |
| Emergency and property notice subscription | Timeline | notices by date |
| Family communication preferences | Tiles | category by channel |
| Support request and human contact | Timeline | asked and answered |
| Verified family invitation and account | Tiles | shared, not shared, never |
| Share scope and expiry dashboard | Span, Tiles | access window; what it covers |
| Share revocation and account closure | Span | the access window you can end |

**Delegate**

| Page | Picture | Shows |
| --- | --- | --- |
| Move in appointment and arrival pass | Calendar | appointment as a date tile |
| Assigned logistics task checklist | Ring, Rail | tasks done and due |
| Authorized item or key pickup verification | Steps | open, released or expired |
| Travel and property logistics guide | Flow | before you go, on arrival, unloading |
| Emergency contact verification | Steps | number entered, code sent, verified |
| Emergency notice and contact preference center | Tiles | category by channel |
| Property help and handoff directory | Flow | who to go to, in order |
| Selected resident shared status | Tiles | one tile per shared fact |
| Arrival delay and exception coordination | Span | expected arrival against the new one |
| Purpose specific delegate invitation | Tiles | what a delegate will and will not see |
| Temporary share expiry and revocation | Span | access window |
| Delegate activity receipt | Timeline | what was done, when |

**Shared Family pages**

| Page | Picture | Shows |
| --- | --- | --- |
| Me (notifications) | Split | sent and held |
| Invitation link | Span, Tiles | days left; will see, will not see |

#### VP5 as built (22 December 2026)

Every page in the VP5 tables with a picture now has it, mapped in `constituent/domain/familySharedPictures.ts` (tasks, notice choices, notices and questions are shared between the two roles). Tests: `src/gates/familySharedPictures.test.ts`. No server or seed change.

Changes from the plan:

- The help directory flow is "In danger: call 911", "Otherwise: front desk", "Then: manager on duty", so it never reads as though the desk is tried before emergency services. The resident is in the list below, not in the flow.
- The invitation link has the tiles only: its response carries no as-of date, so days left is not drawn (VP13).
- The supporter's and delegate's task rails have no today marker: the task responses carry no as-of date (VP13).
- Arrival delay runs from the server's today to the day now expected: the booked time is not sent to that page (VP13).
- The access window is drawn only when the response gives a last day.
- The supporter's two Access pages for invitation and scope show what is shared, not shared and never shared as tiles.
- "Sent and held" is one equal part for each message in the log.

**Resume here (after VP5):** VP6 next (Campus Crew).

### VP6 Campus Crew

| Page | Picture | Shows |
| --- | --- | --- |
| Queue | Calendar, Split | week strip by window date; job states. Work-on-site dialog: Ring, Tiles, Steps |
| Detail | Flow | a job from offer to completion |
| Evidence | Flow | what evidence a visit needs |
| Batches | Calendar, Bars | batches over the plan horizon; units against lead capacity |
| Schedule | Tiles | turn board by building and floor |
| Invoices | Flow | work done to invoice paid |

| Page | Picture | Shows |
| --- | --- | --- |
| Me (company) | Rail, Split | expiry dates; roster by state |
| Me (your performance) | Ring | each rate with its counts |

#### VP6 as built (22 December 2026)

Every page in the VP6 tables has its picture, mapped in `constituent/domain/crewMorePictures.ts` (the turn board stays in `crewPictures.ts`). Tests: `src/gates/crewPictures.test.ts`. No server or seed change.

Changes from the plan:

- Your performance uses bars, not rings: a rate is not a done-of-total, and the server sends it as a percentage. Measures in hours have no 0 to 100 scale and stay in the list; a measure with no value is hatched and reads "No data".
- "Units against lead capacity" is one bar for each lead and day, from the figure the server sends on the batch. Batches without a lead have no bar.
- Job states and the roster are one equal part for each job or person, so the client counts nothing.
- "Unit-check tiles by area" shows the checks already saved, one row for each kind of check. The form keeps the ring it already had.
- Detail, Evidence and Invoices are still plan pages; their paths are fixed words with no figures, and the Planned label is unchanged.

### VP7 Campus Leasing: visitor, prospect, applicant, co-applicant, guarantor, supporter

**Visitor and prospect**

| Page | Picture | Shows |
| --- | --- | --- |
| Search | Bars | rent from, per property |
| Property | Bars, Tiles | rent and open beds per plan; bed layout |
| Pricing | Bars | rent per plan |
| Compare | Bars | chosen plans side by side |
| Book | Calendar, Timeline | open slots; your tour |
| Self | Ring, Steps | eligibility checks; what to do |
| Questions | None | question and answer text |
| Person | None | a form only |
| Saved | Ring, Timeline | saved of the limit; history |
| Apply | Steps | saved, handed off, lease, invite |
| Share | Span, Dots | expiry; days it was opened |

**Applicant**

| Page | Picture | Shows |
| --- | --- | --- |
| Application continuity and secure launch | Journey | the application stages reported so far |
| Applicant identity verification | Steps | identity check state |
| Personalized application checklist | Ring, Rail | tasks done; due dates |
| Secure document submission and tracking | Steps | each version: sent, reviewed, outcome |
| Co applicant and guarantor invitation | Tiles | each invited person’s progress |
| Application status timeline | Timeline | observed status changes |
| Missing information and correction loop | Ring | accepted against required |
| Decision and communication center | Timeline | messages by date |
| Electronic signature handoff | Tiles | who has signed |
| Payment and fee task handoff | Split | paid and due |
| Plain language terms and fee explanation | None | explanatory text |
| Lease confirmed resident transition | Flow | from lease to Campus Living |

**Family supporter**

| Page | Picture | Shows |
| --- | --- | --- |
| Family friendly tour mode | Calendar | shared tour dates |
| Shared property shortlist | Bars | rent from, per place |
| Coordinated tour party and logistics | Tiles | who is coming |
| Tour notes and prospect controlled sharing | Span | how long the share lasts |
| Prospect privacy and share controls | Tiles, Span | what is shared and until when |
| Housing cost and fee guide | Split | the estimate, line by line |
| Family leasing faq | None | questions and answers |
| Guarantor process preview | Flow | the guarantor steps |
| Move in travel and logistics guide | Flow | the move-in sequence |
| Leasing team contact and callback request | Timeline | callback requests |
| Family notification preferences | Timeline | notices and preference changes |
| Verified handoff to campus family | Steps | hand-off state |

**Shared pages**

| Page | Picture | Shows |
| --- | --- | --- |
| Me | Steps | verification state |
| Campaign landing page | Tiles | amenities as icons |
| Invitation link | Span, Tiles | days left; will see, will not see |
| Co applicant and guarantor workspace | Ring, Timeline, Steps | the applicant pictures, for their own tasks |

#### VP7 as built (22 December 2026)

Every page in the VP7 tables has its picture, mapped in `constituent/domain/{leasingPictures,leasingApplicantPictures,leasingSupporterPictures}.ts`. Tests: `src/gates/leasingPictures.test.ts`. No server or seed change.

Changes from the plan:

- Tour notes uses a calendar of the days shares end, not a span: a supporter's share has no start date. Privacy and share controls has the same calendar beside the tiles. The invitation link uses it too, in place of a "days left" span, so the client works out no number of days.
- The self-guided "what to do" steps are a path of the server's words, with no state on them.
- No applicant response carries an as-of date, so no applicant picture has a today marker, and nothing is called overdue.
- The bed layout is one tile for each bed in a plan's unit.
- The property page's two pictures follow the "Moving in" filter, like the plan list under them.
- Picture marks do not repeat row buttons; booking, inviting, paying and signing stay on the page's own controls.

**Resume here (after VP7):** VP8 next (Campus Leasing: consultant and tour coordinator).

### VP8 Campus Leasing: consultant and tour coordinator

**Consultant**

| Page | Picture | Shows |
| --- | --- | --- |
| Unified assigned lead inbox | Split | leads by owner and reply state |
| Lead de duplication and ownership | Bars | leads per owner |
| Contact preference and context card | Tiles | allowed channels, verified facts |
| Next best follow up queue | Bars | waiting time against the response target |
| Omnichannel interaction timeline | Timeline | every contact by date |
| Prospect specific next step plan | Calendar | next step inside the latest date |
| Human escalation from leasing concierge | Split | handled, waiting, overdue |
| Availability and pricing share cards | Bars | rate and open beds |
| Tour scheduling workbench | Calendar | week agenda of tours |
| Application handoff visibility | Bars | leads by application stage |
| Source system activity capture | Timeline | activity by day |
| Consultant coaching and quality view | Ring | each measure with its counts |

**Tour coordinator**

| Page | Picture | Shows |
| --- | --- | --- |
| Daily tour roster and capacity board | Lanes, Bars | day by host; booked against capacity |
| Visitor check in and identity match | Ring | arrived of booked |
| Property specific tour route | Journey | numbered stops, closed ones marked |
| Tour talking points and verified feature notes | None | notes to read |
| Self guided tour credential console | Tiles | eligibility checks passed |
| Tour access and entry event monitor | Timeline | entry events |
| Model unit and property readiness check | Ring | readiness items passed |
| Tour outcome capture | Split | attended and not |
| No show and reschedule workflow | Timeline | contact attempts |
| Tour exception and safety escalation | Split | open and closed |
| Tour day communications | Timeline | messages per visitor |
| Tour operations closeout | Split | the day’s outcomes |

#### VP8 as built (23 December 2026)

Every page in the VP8 tables with a picture now has it, mapped in `constituent/domain/{leasingDeskPictures,leasingTourDayPictures}.ts` (the roster's lanes and capacity bars stay in `tourPictures.ts` from VP1). Tests: `src/gates/leasingDeskPictures.test.ts`. No server or seed change.

Changes from the plan:

- Lead ownership and application stage are tiles, one for each lead, not bars: the server sends no count per owner or stage.
- The follow-up queue is a timeline of first contact, not bars against the response target: no waiting time is sent (VP13). Why each lead is queued is the server's words.
- Share cards are tiles: a rate and a bed count have no common scale.
- Coaching and quality is bars of the server's percentages, not rings, as in VP6.
- Coordinator check-in, outcomes and exceptions use one equal part or ring item for each tour or exception. Closeout uses the server's counts and leaves "Moved" to the list, since it overlaps the others.
- Readiness is drawn only for a property checked on that day.
- Picture marks do not repeat row buttons.

**Resume here (after VP8):** VP9 next (Campus Leasing: manager and marketing).

### VP9 Campus Leasing: manager and marketing

**Leasing manager (recovery now; the nine measure pages wait for VP13)**

| Page | Picture | Shows |
| --- | --- | --- |
| Mycroft leasing exception review | Bars, Rail | findings by severity and age |
| Recovery plan and outcome tracking | Bars, Rail | baseline, current, target; milestones |
| Hudson leasing review brief | Tiles | facts, gaps and open items |

**Marketing manager**

| Page | Picture | Shows |
| --- | --- | --- |
| Property content publishing workflow | Steps | draft, review, published |
| Campaign landing page builder | Steps | page version state |
| Property listing quality monitor | Bars | days since verified, issues |
| Campaign and lead source registry | Ring, Bars | source coverage; leads per campaign |
| Creative and message experiment manager | Bars | A against B; progress to minimum views |
| Campaign calendar and cross property coordination | Span | Gantt of campaigns with today |
| Referral and university channel toolkit | Bars | leads per channel |
| Demand spend and pacing view | Bars | spend against plan and budget |
| Marketing attribution and executive pack | Bars | spend to applications |
| Qualified lead quality scorecard | Bars | reached, toured, applied per source |
| Reputation and feedback theme monitor | Bars, Dots | themes; ratings |
| Audience and message preference rules | Split | eligible, no consent, at limit |

#### VP9 as built (23 December 2026)

The three recovery pages and the twelve marketing pages have pictures, mapped in `constituent/domain/{leasingRecoveryPictures,leasingMarketingPictures}.ts`. Tests: `src/gates/leasingManagerPictures.test.ts`. No server or seed change.

Changes from the plan:

- Findings are tiles grouped by severity and a rail of the days they were opened, not bars: the server sends no count by severity and no age.
- The listing monitor is tiles of each listing's issues and a rail of the days the words were checked, not bars of days since verified, which the client would have to work out.
- Source coverage is one bar of the server's percentage, not a ring.
- Lead quality is three bar pictures (contacted, toured, applied), one bar for each source.
- The pack's bars are spend for each campaign, with forms, toured and applied in the words: money and counts have no common scale.

**Resume here (after VP9):** VP10 next (Campus Connect).

### VP10 Campus Connect

**Live sections on `/connect/me`**

| Section | Picture | Shows |
| --- | --- | --- |
| Agreement header | Rail | last review, today, next, end |
| Property summary | Split, Ring | leased and vacant by building; occupancy |
| Scorecard | Ring | each measure, hidden ones hatched |
| Reporting packages | Dots | measures across approved packs |
| Obligations | Ring, Steps | complete of total; each submission |
| Calendar and records | Rail | Campus and partner lanes |
| Evidence room | Timeline | packs, comments, acceptances |

**Tab pages (still previews, so a static process path, no figures)**

| Page | Picture | Shows |
| --- | --- | --- |
| Summary | Flow | where the partnership summary comes from |
| Scorecard | Flow | measure to published figure |
| Register | Flow | obligation to accepted evidence |
| Calendar | Flow | the reporting cycle |
| Evidence | Flow | submit, review, accept or return |
| Milestones | Flow | project stages |
| Decisions | Flow | proposed to recorded |
| Packs | Flow | draft to approved pack |
| Room | Flow | publish, read, comment, reply |

#### VP10 as built (23 December 2026)

The live sections on `/connect/me` and the nine preview pages have pictures, mapped in `constituent/domain/connectPictures.ts` (paths drawn by `ui/ConnectFlowPicture.tsx`). Tests: `src/gates/connectPictures.test.ts`. No server or seed change.

Changes from the plan:

- Leased and vacant beds are bars, not split bars: a suppressed part would leave the other filling the whole bar. With no building list, they are the property's own two counts.
- Occupancy is one bar of the server's ratio, not a ring, as in VP6. The scorecard is bars too, beds and rates apart.
- A package with a measure hidden is left out of that measure's dots, and a measure shown in fewer than two packs has none.
- The calendar is one rail with "Campus" or "Partner" in each label, not two lanes: a rail has no lanes.
- The obligation ring fills only for what the server calls complete.

**Resume here (after VP10):** VP11 next (Campus Living roommate and staff, and the new team pages).

### VP11 Campus Living roommate and staff

**Roommate**

| Page | Picture | Shows |
| --- | --- | --- |
| Verified household association | Flow | invited, verified, member |
| Granular shared household view | Ring, Rail | shared tasks done and due |
| Household messaging and handoff | Timeline | notes by date |
| Roommate coordination board | Tiles | who has which task |
| Shared maintenance request participation | Steps | each repair’s status |
| Shared amenity and space reservations | Calendar | bookings by day |
| Move in arrival coordination | Lanes | arrivals by date and time |
| Room condition contribution | Tiles | areas and their condition |
| Household information and utility guide | None | reference text |
| Shared building notices | Timeline | notices by date |
| Personal privacy and relationship controls | Timeline | changes you made |
| Household exit and access review | Flow | what happens when you leave |

**Community assistant**

| Page | Picture | Shows |
| --- | --- | --- |
| Explicit staff mode and context switch | Span | your assignment with days left |
| Shift schedule and on duty status | Calendar | week strip with cover |
| Assigned duty task center | Ring, Rail | steps done; due duties |
| Event setup and operations checklist | Ring, Bars | setup by phase; places taken |
| Qr event check in and attendance summary | Ring | attended of going |
| Approved resident announcements | Steps | waiting, approved or returned |
| Common area inspection and issue capture | Ring, Timeline | answered of total; past inspections |
| Structured concern intake and escalation | Bars | concerns by place |
| Offline field capture and safe sync | Ring | draft items answered |
| Supervisor handoff and review | Timeline | handoffs, acknowledged or not |
| Training and role eligibility gate | Span | each certificate’s validity |
| Term end offboarding and access expiry | Rail | end date with open duties |

**Community manager**

| Page | Picture | Shows |
| --- | --- | --- |
| Resident content and service directory manager | Rail | review dates |
| Community calendar and campaign publisher | Calendar, Bars | month of events; places taken |
| Property communications planner | Timeline, Bars | sends; audience size |
| Lifecycle touchpoint planner | Journey | each rule placed on the lease |
| Amenity capacity and issue console | Span, Bars | closures; bookings and waiting |
| Resident service recovery queue | Bars, Dots | age of open cases; ratings |
| Resident issue pattern review | Bars | counts by source, hidden ones hatched |
| Mycroft service findings handoff | Split | handed on and not |
| Resident experience pulse designer | Bars | response and rating |
| Community staff task and event assignment | Split, Rail | duties by state and date |
| Resident facing you said we did updates | Tiles | you said, we did pairs |
| Resident experience performance pack | Tiles | measure tiles; rings once values are numbers (VP13) |

**Front desk**

| Page | Picture | Shows |
| --- | --- | --- |
| Front desk start of shift queue | Split | queue by kind and priority |
| Limited resident lookup | None | a privacy-limited search, kept plain |
| Routine question triage | Bars | questions by category |
| Package intake and pickup verification | Bars | days held; delegate expiry |
| Visitor and guest guidance | Ring | arrived of expected today |
| Amenity check in and room use | Lanes | today by amenity (to scale in VP13) |
| Service request link and status assist | Steps | request status |
| Building notice and outage board | Timeline | notices and flags |
| After hours support directory | Tiles | who is open now |
| Resident contact request and callback tracking | Split, Bars | state; age |
| Shift handoff and exception log | Timeline | handoffs by date |
| Desk activity and service quality summary | Bars | questions by topic, hidden ones hatched |

**Team pages added since the first version** (Living staff and Leasing staff)

| Page | Picture | Shows |
| --- | --- | --- |
| Inbox (team Home) | Swimlanes | needs me, waiting, coming up, for information; age |
| The day | Day theatre | arrivals, tours, visits, deadlines, cover |
| Incidents | River, Ring | phases by time; report late or due. Not an alarm system |
| Resident notices | Flow map | draft to sent; count sent |
| Announcements | Bars, Ring, Rail | confirmations by place (server percent); effective and expiry dates |
| Heads-ups | Rail | expected dates, owner, outcome |

**Smaller additions to other pages:** Living Home incident banner stays plain; Living Me asks get Steps only if their states are a fixed order; the Crew unit-check dialog gets Tiles by area; the Leasing property fee list stays a list with a split bar only if the server sends the total (VP13); Leasing recovery late openings get a Rail of planned open dates.

**Richer forms for pictures already listed** (VP2 to VP12), applied where the data is the same:

| Listed as | Also offered as | Where |
| --- | --- | --- |
| Journey | Raised isometric path with the companion walking it | Living Home, application, tour route, farewell |
| Tiles (turn board, inspection) | Building or room blocks, labelled "illustration, not a floor plan" | Crew schedule, inspection, bed layout, condition contribution |
| Calendar | Partial calendar: the two or three weeks around today, expanding to the month | Home strips, move-in, tours, shifts |
| Rail | Deadline horizon with raised markers | Charges, expiries, renewal offer |
| Split, Bars | Shaded blocks | Deposit, rent compare, spend |
| Lanes | Day theatre | Amenities, arrivals, tours |
| Ring | Raised dial | Checklists, readiness |

#### VP11 as built (23 December 2026)

The roommate, community assistant, community manager and front desk pages and the team pages have pictures. No server or seed change. Tests: `src/gates/staffPictures.test.ts`.

Changes from the plan. Several planned splits and bars would have needed the client to count rows, so they draw one mark per record instead:

- Staff tasks are tiles by state and a rail of open ones; Mycroft findings are tiles, handed on and not; concerns and routed questions are tiles by place and category.
- The desk queue and callbacks are lanes (by kind, by state). Callback age is the date on each card: the desk response has no as-of date, so no age is worked out.
- Event check-in is a bar of attended against expected, not a ring: the response has counts, not people. Event setup is places-taken bars and a ring for the soonest event only.
- Counts the server writes as text (issue patterns, desk topics) draw a bar only when the text is a number; anything else is hatched.
- The team day board and resident notices keep their VI4 pictures, and announcements keep the coverage bars with a rail of effective and expiry dates added (Insights shows it too). No ring was added to incidents: the list carries no check-in counts.
- Heads-ups have their rail in the team apps only; Campus Insights' Ahead page already has pictures.

#### VP12 as built (23 December 2026)

The constituent apps' Home, Welcome, All sections and placeholder pages have pictures. No server or seed change. Tests: `src/gates/homePictures.test.ts`.

Changes from the plan:

- A Home picture is the tab page's own picture with every mark leading to that page. So the kinds follow the page: a supporter and delegate get a ring and rail, a roommate a rail and ring, the community manager a rail and tiles, the front desk two sets of lanes.
- The Home of an emergency contact, a visitor, a verified prospect and a leasing family supporter has no picture: there is no task read of their own behind it. Campus Living residents' Home already had its journey and lease bar (VP2).
- All sections draws one tile for each page (working or preview), not a split, so nothing is counted in the client.
- A placeholder page with only two points starts its path from its purpose sentence, so every path has at least three steps. Crew and Connect pages that already had their own path (VP6, VP10) keep that one only.
- Campus Connect's Home pictures draw the first agreement that carries obligations, and lead to Me, where the agreements are.

VP13 followed; see its as-built notes.

### VP12 Home pages, shared frame, placeholders and proposed apps

**Shared frame (all constituent apps)**

| Page | Picture | Shows |
| --- | --- | --- |
| Home, Family guarantor, payer, supporter, delegate | Ring, Rail | Open tasks and next dates for the role |
| Home, Crew | Calendar, Split | Today and this week's jobs |
| Home, Leasing staff (and applicant) | Rail, Split | What is due today |
| Home, Connect | Ring, Rail | Obligations and next review |
| Home, roommate and Living staff | Rail, Split | What is due today |
| All sections | Split | Working and preview pages per tab |
| Welcome | Flow | The first steps in order |
| Sign-in, Display settings, app launcher | None | Forms and settings |

Where a Home already has an inbox or Updates list, the picture summarises that list and does not repeat it.

Home strips reuse the queries the tab pages already make (no new endpoint). A persona who may not reach a tab gets no picture of it.

**Proposed apps: every page gets a Flow** (three to five steps taken from its own text, no figures, Preview label kept). Home pages show the app's tabs as one path.

| App | Pages |
| --- | --- |
| Capital | Performance; Packs; Documents; Events; Notices; Inquiries; Covenants; Briefs; Scenarios; Partners |
| Projects | Register; Gates; Decisions; Design; Schedule; Progress; Cost; Changes; Inspections; Deficiencies; Commissioning; Package |
| Talent | Roles; Preboarding; Onboarding; Paths; Competencies; Knowledge; Coverage; Development; Trends |
| Marketplace | Services; Offers; Bookings; Payments; Support; Listings; Fulfilment; Providers; Quality; Settlement |
| Safety | Guidance; Plans; Rosters; Drills; Concern; Mine; Triage; Messages; Cases; Actions; Trends |

**Other placeholders** (preview personas of Crew, Connect and any other `/preview` page): the same Flow, from their feature text. Safety diagrams make no dispatch or emergency claim.

### VP13 Pictures that need new fields (you run `dotnet`)

| Pictures | Server change |
| --- | --- |
| Leasing manager's nine measure pages | A typed numeric series beside the text cells (`Contracts/LeasingManagerContracts.cs:7`) |
| Living performance pack rings | Numeric values, numerators and denominators |
| Amenity, shift and duty lanes drawn to scale | Start and end minutes beside the time text |
| Fill bars on resident events and move-out times | Capacity beside `spotsLeft` |
| Dated repair and deposit steps | Step timestamps |
| Family payer authority today marker | An as-of date in the response |
| Application journey with stages still to come | The stage order from the server |

| Building views stacked by floor | A floor level on units (Insights turn board and room assignment; Crew batches already carry one) |
| Skyline bed footprint | Beds per property in the ranking response |
| Season week replay, prediction and automation history, collaboration trends | Dated series; some may need stored history, which is checked first |
| Review hub tiles | A headline figure per review |
| Winston conversation evidence as charts | A numeric value beside each evidence row's text |
| Campaign River in Insights Marketing; collections roll flows | Campaign dates; flows between aging states, if not already sent |
| Day theatre visit windows | Start and end minutes (with the lane row above) |

Each follows the usual rule: OpenAPI file, API reference and generated types in the same commit. Fields that need new tables or seed history are not in this plan.

#### VP13 as built (23 December 2026)

Server fields and the pictures that read them. No new table, endpoint or seed change. Tests: `src/gates/newFieldPictures.test.ts`, `server/CampusInsights.Api.Tests/NewPictureFieldTests.cs`. The web checks pass, and you confirmed it builds and runs.

| Part | Built |
| --- | --- |
| VP13a | Day visits and desk bookings to scale; places left on resident events and move-out times; turn units stacked by floor; today on payer authority and both obligation pictures; application stages still to come; the two shares in the living performance pack; Winston evidence as bars; skyline bases by rentable beds |
| VP13b | One series per leasing manager measure page (`ManagerTable.series`) |
| VP13c | Season replay by week; typical miss by past period; when automation drafts were made; campaign River on Insights Marketing (`campaign-river`, a new `RIVER` widget type) |

Changes from the plan:

- Shift and duty times gained no minutes: no picture draws them as lanes.
- The performance pack shares are bars out of 100, not rings.
- The skyline needed no server change: the property list already carries beds.
- Visit windows are drawn over fixed hours (`CrewJobRules`, starting values, untuned): morning 08:00 to 12:00, afternoon 12:00 to 17:00, any time 08:00 to 17:00.
- Past years in the miss history are named by how far back they are; their keys are internal.
- A Winston evidence table is charted only when every row has a figure of zero or more.

Not built:

- Repair and deposit step timestamps: no status history is stored.
- Collaboration trends: the measures are worked out from each record's current state, so a past window would not read as it did then.
- Review hub headline figures: each would mean loading every review to open the hub.
- Today on the invitation link, task rails and arrival delay (noted under VP5): not among this phase's rows.
- Collections roll flows were already drawn (VI2).

**Resume here (after VP13):** VP14 next (close-out).

### VP14 Close-out

Every picture in the four themes, at 150% text and on a narrow phone; keyboard and screen-reader labels, including the detail card and Show me; motion off with Reduce motion; print check; bundle size check; the gallery matches the kit; a "show me the best of it" page in the gallery and About words for what was built, checked by the About gates; a frame-rate and tap check on a mid-range phone by you; code map entry; this plan records what shipped and what changed.

### Verification

Each phase: `npm run test`, `npm run lint`, `npx tsc -b`, `npm run build`, `npm run contrast`; one commit per phase when you ask for commits. Phases run back to back after the VP1 review. The looks need your eyes: each phase ends with a short list of pages and demonstration accounts to open. VP13 adds `dotnet build` and `dotnet test` for you.

#### VP14 as built (23 December 2026)

Checked from the code and the web checks, not in a browser: tests, lint, type check, build and contrast pass.

| Check | Result |
| --- | --- |
| Four themes | Colours are theme tokens only (gate) and the contrast test passes; the look needs your eyes |
| Large text | Picture heights were fixed in pixels; now in rem, so they grow with the text size |
| Keyboard and screen reader | Fixed: focus was lost on Show me, Next, Back, Done, Hide, Unpin and at the last tilt step |
| Reduce motion | Draw-in and transitions already stop; Play is no longer offered, the slider stays |
| Print | Pictures are hidden and the lists and chart tables print, as planned; needs your check |
| Gallery against the kit | Every kind has a sample (held by the type of the sample map) |
| Best of it | The first view of `/dev/pictures`: ten headline pictures with a caption each, over made-up samples |
| About words | `/about/charts`: "Pictures beside the lists" |
| Bundle size | **Fails.** First load 306 kB of 250 (305 before this plan's pictures). The shared constituent chunk (`TeamCoordination`) is 166 kB of 60, up from 142 at VP0: every constituent page is imported up front. CI runs this check |

Changes from the plan:

- The best-of view uses made-up samples, not live pages.
- The bundle failure is not fixed: it needs the constituent pages and parts of the first load to be loaded lazily, which is its own piece of work.

Your checks: open `/dev/pictures` and a few live pages on a mid-range phone (frame rate, taps, small text in the drawn pictures such as the skyline and river), in each theme, at 150% text, and in print preview.

## 5. Risks

| Risk | Handling |
| --- | --- |
| Seed data is thin (often 0 to 3 rows), so pictures look empty | VP0D adds rows; a two-point rule still covers quiet accounts |
| Pictures push the list down on a phone | Height limit; reviewed at VP1 |
| Sameness or noise across well over two hundred pages | At most two pictures a page; forms and text pages get none |
| Show me says something wrong or alarming | Fixed tested rules, server facts only, section 3.4 limits |
| Show me becomes nagging | One line a page, hideable; judged at VP1 |
| Tap targets are too small on dense pictures | 44px hit areas; where marks crowd, tapping opens the group as a list |
| A picture disagrees with its list | Both draw from the same response; mapping is tested |
| Bundle size | Small kit, no library, loaded with each app's own chunk |
| Many pages still await your database and `dotnet` runs | The VP0 gallery shows the look; a page's picture is seen where the page loads |

| Depth makes values harder to read | Section 3.5: parallel projection, zero baseline on a flat face, Flat view, a node test on heights; judged at VP1 |
| Showy pictures bury the answer | Answer first: the page's headline and action stay above the fold; headline pictures fold away |
| Existing charts change look under people's feet | One class, one switch, reviewed at VP1 |
| Insights coverage is very large (about 90 routes) | Phased by persona area; "None" is an allowed answer; kit work first |
| Duplicating a chart a review already has | VI6 rule; the page register names existing graphics, so the gate shows them |
| Some industry and collaboration database steps and .NET runs are still outstanding | Check each phase's pages load before judging pictures; your run list comes first |
| Isometric SVG with hundreds of marks is slow on a phone | Cap marks per view and group beyond it (a named, untuned constant); lazy chunks |

## 6. Decisions

| # | Question | Answer |
| --- | --- | --- |
| - | A new additive stylesheet | **Accepted** (22 Dec 2026) |
| - | Tap to explore, polish and Show me | **Add all three** (22 Dec 2026) |
| - | Add more fictional demonstration data | **Yes** (22 Dec 2026, VP0D) |
| - | Order of work, and coverage of all non-Insights apps | **Mine to order; cover everything** (22 Dec 2026) |
| - | Cover Campus Insights, add 2.5D depth and Winston/Hudson interaction | **Yes** (22 Dec 2026, this version) |
| 2 | "3D": hand-built isometric SVG, or a WebGL 3D library? | **Recommend isometric SVG.** WebGL would add weight and lose keyboard reading, table views and print |
| 3 | Should detail cards carry the row's action button? | Assumed yes; a picture still changes nothing by itself |
| 4 | Depth on by default for existing Insights charts? | Assumed yes, with a Flat switch; settled at VP1 |
| 5 | Free-form "ask Hudson about this picture" that reads the person's data? | Assumed no: it would need a new governed service. Help topics only |
| 6 | Build Insights (VI) before the constituent apps (VP2 to VP12)? | Assumed yes |
| 1 | Connect's tab pages are previews. Keep live pictures on `/connect/me` only? | Assumed yes; moving content to tabs is a separate change |

Not covered: the public About sites (marketing pages, outside the apps), apart from describing what is built. Not proposed: geographic maps or photos (no coordinates or images behind them), or trend lines in the constituent apps (no series). Campus Insights keeps the trends it has.
