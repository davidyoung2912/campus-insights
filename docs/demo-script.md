# Demo script (v0.2)

All data is fictional and synthetic (a fictional operator, "Northstar Student Living", 16 properties, 11,000 beds). Say so at the start; the role introduction and Help say it too. Nothing below describes a real company.

## Before you start

1. Reset the database: `./db/reset-db.ps1` (drops everything the schema creates, reloads the seed, runs the verify checks). **The reset destroys all data in the `CampusInsights` database.** Every `Result` from `02-verify.sql` must say PASS.
2. Start the API (`dotnet run --project server/CampusInsights.Api`) and the app (`npm run dev`, or `npm run build && npm run preview` to show install and offline).
3. Password for every account: see `docs/demo-accounts.md`.

## Steps in this release

The catalogue's storyline (`docs/03_...`, section 12) has ten steps. Steps 1 to 3 are in v0.1, with step 1 reduced to the regional briefing. The executive and COO cockpits (the two Phase 8 rows) are the full step 1.

| Step | Sign in as | Do | What to say |
| --- | --- | --- | --- |
| 1 (reduced) | `demo.regional.east` | Open Performance. The regional briefing opens first; read the KPI strip and the property ranking. | One set of definitions drives every persona. Each figure carries its data label and as-of time. Open a metric definition from a KPI. |
| 1 (Phase 8) | `demo.ceo` | Sign in. Home is the executive cockpit: read the briefing, the scorecard, then Material movements. Open the exception queue's link to Work. | One configuration names this persona's home, widgets and actions. The briefing sentences print the same certified numbers as the cards. |
| 1b (Phase 8) | `demo.coo` | Sign in. Home is the operations cockpit: Properties needing attention, then the action queue. | A different persona is a different configuration over the same widgets and the same scope rules. Work orders arrive with Phase 10a. |
| 1c (Phase 10) | `demo.facilities` | Home is the facilities briefing: open work orders, how many are past their target, SLA, then unit turns and availability exposure. Open the Facilities tab for the priority table. | Work orders are counted, never listed. Open work past its target stays in the backlog; the SLA rate covers completed work only. This user sees four properties and nothing else. |
| 1d (Phase 10) | `demo.marketing` | Home is the marketing scorecard: spend, cost per lead, application and executed lease, then the channel table. | Cost per lead is not value: read the lease columns. Attribution is first-source and not lagged, which the briefing says. |
| 2 | `demo.regional.east` | In the property comparison, open **E-004**, then use the scenario switcher for **SCN-005** (pace below target). | Pace lags the target and last year at the same point. Lease execution and physical occupancy are shown apart on purpose. |
| 2b | `demo.regional.east` | Switcher: **SCN-009** (E-002). | Executed leases look strong, but cancellations explain why net leased beds are lower. |
| 3 | `demo.analyst` | Performance, leasing view. Change the term, compare with the prior cycle, step through the pace chart with the arrow keys, open the funnel table. | Matched pace curves, stage conversion and cancellation. The funnel is a table because its stages have different eligible cohorts; a funnel chart would mislead. |
| 3b | `demo.analyst` | Switcher: **SCN-001** (W-004), then **SCN-015** (W-003). | Strong demand with weak conversion points at the funnel, not at marketing. A lease-up asset is judged on its trajectory, not against stabilised peers. |
| Scope | `demo.pm.e001` | Paste a property URL outside Harborstone's scope. | "Not available to you": the server decides, and the page reveals nothing about the property. |
| Trust | any | Turn the network off and reload (preview build). | The app opens, says it is offline, and shows no figures. No data is cached on the device. |

| Finance (Phase 9) | `demo.cfo` | Home is the finance briefing. Open Finance: read the basis line, the NOI bridge (the parts add up to the total), the profit and loss, then open the lowest property in the ranking and its accounts. | Every figure names its period, currency, budget version and certification. An unmapped account or an unclosed month turns the result provisional rather than being hidden. Account detail is by ledger account, with no resident or transaction identity. |

| Renewals and rent (12.5) | `demo.analyst` | Performance, leasing view. Scroll to **Renewals and rent**. | Renewal conversion and offer rate are rates of beds; a rate stays provisional until every cohort is past its maturity window. Rent is contractual, not recognised revenue. |
| Forecast quality (12.5) | `demo.cfo` | Finance, below the dashboard: **Forecast quality**. | Accuracy and bias use the latest forecast version, and the basis sentence says so. |
| Procurement (12.5) | `demo.procurement` | Home, then the Procurement tab. Read the briefing and the vendor table. | Vendor spend is the cost of completed work orders, the only place a vendor meets cost. Expense measures use closed months only. |

## Winston

Winston's button is in the top bar. With no model key it answers in plain mode, which is enough for this walk-through. Say that Winston reads only what the signed-in person can already see, and that nothing changes until they confirm.

| Step | Sign in as | Do | What to say |
| --- | --- | --- | --- |
| Briefing | `demo.pm.e001` | On Home, read Winston's Briefing and follow one item. | It is a set of fixed rules over your own exceptions, actions and figures, not a model's opinion. Dismissing an item is remembered on this device. |
| Explain | `demo.regional.east` | On Performance, press **Explain** on a headline figure, then **Why?** on a ranking row. | The question is asked for you, and the answer names its sources. |
| Page help | `demo.cfo` | On Finance, open Winston and choose **Walk me through it**, or a starter question. | Each page has its own help and starters. On a wide screen the panel sits beside the page. |
| Follow up | `demo.cfo` | Ask `Why is NOI off?`, then `and the next property?`, then name one: `and at Harborstone?` | Winston keeps only the last question and property, not a conversation. The next property is the next one furthest behind. |
| Prepare a step | `demo.analyst` | On Performance, open Winston, type `save this view`, press **Review**, then **Confirm**. | A typed command opens the step. Review says what will happen and what will not; Confirm uses the same endpoint the screen uses. |
| From an exception | `demo.pm.e001` | On Work, open Winston and choose **Create actions for several exceptions**; tick two and review. | At most ten, each with its own title, created only when confirmed and marked in the audit trail as prepared by Winston. |
| The limit | `demo.cfo` | Ask `approve this report`. | Winston never approves, publishes or decides. |

## Tools

The **Tools** button is in the top bar (Alt+T); from 1024 px there is also a tab on the right edge. Say that tools are instruments, not a conversation: named inputs, visible working, the same answer every time, and no model involved.

| Step | Sign in as | Do | What to say |
| --- | --- | --- | --- |
| Page values | `demo.leasing` | On Performance, open Tools, then **Beds to target**. Open **How this was worked out**. | It starts from the property and term on screen and shows its arithmetic. |
| What-if | `demo.analyst` | Open **Quick what-if**, move the pace slider, **Update figures**, name it and **Save as scenario**. Find it on Analysis. | Labelled hypothetical. Saving keeps the inputs only. |
| Stays with you | `demo.cfo` | On Finance, open **Covenant headroom**, then go to another page. | Docked beside the page, it keeps what you typed and follows the new page's scope. |
| Next step | `demo.cfo` | Press **Create an action** under a result. | It opens the usual form with a title filled in. Nothing is saved until you save it. |
| Pin | any | Open a tool and press the pin. | Pins are kept with your account, so they follow you to another device. |
| No model needed | `demo.legal` | Open **Deadline radar**. | Roles that cannot ask Winston still get tools, over only what they may read. |
| Beside the work | `demo.pm.e001` | On Collections, open **Payment plan**, pick an account, copy the schedule. | The instalments come from what is past due now. Recording the promise is still done on the page. |
| Against the lender | `demo.cfo` | On the Capital review, open **Refinance check** and raise the rate. | Cover is set against that loan's own minimum, with the rate at which it would be reached. |

## Stories in the data (richer seed)

The seed gives each property its own profile (see `db/README.md`), so these stories from the scenario catalogue (`docs/03_...`) now show in the figures. Each persona's screen has a **Demo scenarios** card (below its dashboard) that lists the stories for that screen and jumps the context bar to the property; a story whose property is outside the signed-in user's scope reads "Not in your scope", and a user who can reach none sees no card. Look for them with any role that can reach the property:

| Scenario | Property | Where to see it |
| --- | --- | --- |
| SCN-001 strong demand, weak conversion | W-004 Westfield Commons | Performance, leasing: lead volume above its share, conversion to applications and leases low, slow lead response |
| SCN-002 full but costs rising | W-002 Union Yard | Finance: occupancy high, NOI under budget, utilities, repairs and contracts above plan |
| SCN-003 renewals falling | S-002 Pioneer Court | Performance, Renewals and rent: acceptance lower in each cohort (Fall 2024, 2025, 2026) |
| SCN-004 slow turns | C-003 Riverbend Student Village | Facilities: turn days, work order backlog, repairs cost |
| SCN-005 pace behind last year | E-004 Foundry Lofts | Performance, leasing pace chart against the same day last year |
| SCN-006 utility spike | S-003 Lakeside Exchange | Finance: utilities from June 2026 well above the seasonal level |
| SCN-009 cancellations | E-002 Maple Row | Performance, leasing: gross leased beds well above net |
| SCN-011 renewals improving | E-001 Harborstone Flats | Performance, Renewals and rent: acceptance up cohort on cohort |
| SCN-014 marketing up, little gain | S-001 Parkline at Central | Marketing: spend rising, cost per lease worsening |
| SCN-015 lease-up | W-003 Southbank Landing (also E-004, C-004) | Occupancy and Finance: ramping from opening month; rank separately from stabilised peers |

Not shown yet (the schema holds no data for them): SCN-010 stale feed (use Data health, simulate failure), SCN-012 market context, SCN-013 shared-cost allocation.

Stop after the Trust step. Steps 4 to 10 (property manager queue, facilities, asset, partnership, AI assistant, data administrator) arrive in later phases and should not be promised.

## Pricing, collections, turns and working together

1. As `demo.leasing`, choose the E-004 property and open Performance, then Pricing: one floor plan is priced above the surveyed rents and has a change waiting.
2. As a person who may approve pricing for that property (a regional or asset manager), open Work, then Waiting for my approval, and decide it.
3. As `demo.pm.e001`, open Resident collections from quick tasks: aging, how balances moved, and a write-off already asked for (someone else must decide it).
4. As a facilities or property user, choose C-003 and open the turn board: late and at-risk units come first. Open one to move it on or raise a damage charge, then open Maintenance.
5. On any action, add a step and a helper, ask a colleague to look, or escalate. Send to a colleague on any dashboard sends a link, never figures.

## Following through and moving time

1. Open an action: choose a measure to follow, hand it to a colleague (who accepts or returns it), ask someone a question, or send it to a team queue.
2. On a leasing or finance dashboard, open "Download or save a table", name it and keep today's figures. Sign in as an approver and approve it under Me, Snapshots.
3. As the data administrator, open Me, Data health and move the demonstration date forward four weeks. Preleasing for Fall 2027 rises, occupancy and the ledger gain months, and a banner says the date is moved. Return to today afterwards: it applies to everyone.

## Reviews (Me, then Reviews)

- Procurement (`demo.procurement`): Contracts and purchasing. Riverbend's HVAC spend has run past budget; approve the emergency compressor request; check an invoice billed twice.
- Utilities (`demo.facilities`): Lakeside Exchange building 1 is far above last year since June. Open an investigation.
- Market (`demo.ceo`): new supply beside Foundry Lofts this year and beside the West campus next year, where enrolment is falling.
- Campaigns (`demo.marketing`): Foundry Lofts' social campaign spends and brings no tours; Riverbend's resident score has slid.
- Capital (`demo.cfo` or `demo.ceo`): Summit Commons' change orders and thinning covenant cover. Decide the pending change order (project access is needed to see it: use `demo.development` to raise, `demo.asset.east` for East projects).
- Close (`demo.pm.e001`, then `demo.regional.east`, then `demo.cfo`): a budget submitted, reviewed and approved by three people.
- Staffing (`demo.coo`): Riverbend's vacant technicians and overtime; approve the requisition.
- Risk (`demo.legal`): overdue inspections, the top of the risk register and a corrective action closed with a reference.

## Protecting leases and revenue (Me, then Reviews)

- Leasing (`demo.leasing`): Lead desk, then the Lead follow-up plan tool. Ask for follow-up on a property with waiting leads; the leasing duty holder is told.
- Renewals (`demo.leasing`): send an offer, then propose another price for someone else to approve. Try the Renewal offer price tool.
- Screening (`demo.pm.e001`): escalate a flagged check. A flag is a reason to look; nothing scores or declines an applicant.
- Changes and rooms (`demo.pm.e001`): record a cancellation request; accept a proposed bed. Then open Campus Living, ask to change room, and see it arrive on Room assignment.
- Money (`demo.cfo`): Revenue assurance (ask to back-bill), Payments and cash timing (Thirteen-week cash tool), Security deposits (nearest deadline first).
- Add-ons, summer and move-in (`demo.pm.e001`): send an unbilled add-on for billing; flag a summer block that runs into the turn; open the Move weekend staffing tool.
- Put any review's figures or first chart on Home with Arrange my widgets.
- Hand-offs: the person holding the duty sees them on the bell. Those without account money also post a card to the simulated Slack.

## Working together and taking it away

- Meeting (`demo.coo`): Me, Meeting packs, Run the pack. Tick the agenda, record one decision and one action, download the minutes, then open the Decision register.
- Region (`demo.regional.east`): Weekly review, then Team page. Reply to a note and mark it resolved.
- Property (`demo.pm.e001`): on the property page choose Follow; on Work, swipe one of your actions to complete it and use Undo.
- Compare (`demo.coo`): pin two properties from their pages and open Compare. Ctrl+K finds a property or an action by name.
- Analyst (`demo.analyst`): Report builder, choose occupancy by region against a year earlier, save it as a report and schedule it under My reports. Printable packs and the Export centre are next to it.
- Capital (`demo.cfo`): the value bridge and the cash waterfall at the top of the capital charts.

## Limitations to state

- Fictional data; the demo sign-in and its shared password are for demonstration only.
- The app manages records for the demonstration only; nothing leaves it (no email, no public links).
- No offline data by design (`docs/data-classification.md`).
- Window and display constants (for example the leasing windows and request-time thresholds) are starting values, marked untuned in the docs.
- The request metrics view (`GET /api/v1/ops/request-metrics`, `demo.dataadmin`) is in memory and resets when the API restarts.

- Moving the date changes leasing pace, signed leases, occupancy and the ledger. Prospects, applications, marketing spend, work orders, turns, resident balances and receivables stop at 1 December 2026, so they age or read as stale. Nothing responds to decisions made in the app.

## The August the building was not ready (industry expansion V3)

1. Sign in as the development lead and open Reviews, then Opening a new building. The second phase at Summit Commons was planned for 1 August 2027.
2. The critical path runs through the furniture delivery. Point at the forecast: move-in is now later than planned, and the bar that moved is furniture.
3. Open "Units not ready by the opening". The signed beds affected are the figure at the top: these are people with a lease.
4. Declare the date at risk on the furniture item and say what would recover it. Sign in as a second person to approve it.
5. Propose fallback housing for a unit with signed beds, with its cost. It waits for a second person too.
6. Record that leaseholders were told. Say plainly that the app sends nothing.

## Costs, capital and compliance (industry expansion V3)

- Finance: Property tax shows W-001 reassessed; open Tools and run Appeal value. Cash and hedges shows the floor and the cap expiring; run Cash stress.
- Risk: Weather and continuity shows the S-003 storm; run Storm loss. Licences and training lists what has expired.
- Hand-offs: start a licence renewal, then sign in as the person holding the safety duty and open the bell.

## A week of small frictions (industry expansion V4 and V5)

1. As the property manager, open **Me, then Reviews, then Resident requests**: what is waiting and how long a first reply takes. Escalate one; the front desk duty holder is told.
2. Open **Stores, turn materials and warranties**, pick a part below its reorder level and open the **Reorder point** tool beside it.
3. Open **Fees and price disclosure** and use **Total monthly cost** to show what a resident really pays a month.
4. Open **Work, then Field checks**: a move-out with a damaged wall, and raise an action from it.
5. Finish on the **Opportunity board**: what is owed once, missed each month, estimated and at risk, each with its basis and never added together.

## Depth (industry expansion V6)

1. As Finance, open **Finance, then Why NOI moved** and follow one branch down to an account.
2. Open a property, then one of its buildings: the record page, its history and a conversation on it.
3. As facilities, open **Me, then Planners**, ask for a turn schedule, read what could not be satisfied, untick a line and accept.
4. Open **Where time goes**: find the step that waits longest and compare the figures before and after the recorded change.
5. As the executive, open **Value record** and say what is measured, what is estimated and what is not known. The history is invented.

## Rehearse and look ahead (industry expansion V7)

Reset any held season before showing other figures.

1. As the executive, open **Me, then Simulated season**, start a lease-up, record a concession at one property and advance two weeks. Point out the banner.
2. End and reset the season, and read the result of the check that the data is back as it was.
3. Open a decision request with figures on its options, and the calibration card on the list.
4. Open **Me, then Predictions**: one shown with its record, and why any is withheld.
5. Open **Me, then Automations**, run a dry run, save, and switch it on as a second person.
