# Industry expansion plan: from a reporting app to the place the company is run

| Phase | Scope | Database step | Status |
|---|---|---|---|
| V0 | Review workbench, workflow records, 20 new chart forms | one small, additive | proposed |
| V1 | New views over data already loaded (37 charts) | none | proposed |
| V2 | E25, E26, E28, then E1 to E8: work the revenue and protect it | one, additive | proposed |
| V3 | E9 to E16 and E27: costs, capital, ownership, compliance and openings | one, additive | proposed |
| V4 | E17 to E24 and E29 to E32: residents, buildings and how the company works | one, additive | proposed |
| V5 | Opportunity board, playbooks, field mode, benchmarks, tools, Winston | one small, additive | proposed |
| V6 | Entity pages, cause explorer, planners that optimise, process intelligence, value record | one, additive | proposed |
| V7 | Living simulation, decision lab, predictions with a track record, automation builder | one, additive, in the current database | proposed |

Date: 2026-12-08, third round. Nothing here is built. Everything stays synthetic and standalone. Industry points come from public 2026 market, vendor and legal commentary found by web search; they are not verified and are not facts about any real company. Laws vary by place and are changing: the app tracks dates and evidence, it does not give legal advice.

**What the third round changed.** It reads this plan beside `docs/collaboration-requirements-plan.md` (then in its second round; now its third, which adds simulated Slack). It adds eight domains (E25 to E32), four chart forms and a new layer of capabilities (section 7).

**Revised 2026-12-22: which app does what.** The plan had put every screen in Campus Insights. Each domain now has an **App** line (section 4, rule in section 3.4), checked against the other apps' API paths, tables and code map, not screen by screen. H6 and H7 are corrected. The combined order with the collaboration plan is unchanged.

**Decided 2026-12-08 by you:** breadth comes before a single end-to-end story; the living simulation runs in the current demonstration database; the two weakest domains (E31, E32) are strengthened rather than cut.

## 1. Summary

The last expansion (`docs/data-and-review-expansion-plan.md`) added twelve domains.

| | Last expansion (estimate) | This plan |
|---|---|---|
| Data domains | 12 | 32 |
| New tables (estimate) | 40 to 50 | about 155 |
| New charts | about 60 | 217 (180 on new data, 37 on current data) |
| New chart forms | 8 | 20 |
| Things a person can do | about 45 | 158 |
| Exception rule kinds | 20 | 72 |

It covers:

1. **The work in the middle of the business.** Following up leads and offering renewals, which the app measures today but cannot do.
2. **Leases that are signed but not safe**, and revenue that is earned but not billed.
3. **Costs, capital and openings** nobody can yet see.
4. **The resident's year**, and how head office and sites work together.
5. **Things a reporting tool does not do:** a demonstration world that answers your decisions, planners that propose a schedule, and a view of where the company's own time goes.

What the public commentary says is pressing: rent growth has slowed while insurance and property tax stay heavy; operators are centralising leasing and service work; new student buildings must open on a fixed date or miss a year; application fraud is rising; and rules on fees, algorithmic pricing and animal accommodations changed in 2025 and 2026.

**Order:** breadth first. All 32 domains are built before the capabilities that join them (V6, V7).

## 2. What the code does today

| # | Finding | Where | Why it matters here |
|---|---|---|---|
| H1 | A review list has no sort, filter, column choice, row selection or row detail. It shows the first rows and a "show all" button. | `src/features/reviews/ui/ReviewListCard.tsx` | 24 more domains of one-row-at-a-time lists would be slow to work |
| H2 | One record shape for every workflow: five numbers, one date, one choice, a note and six states. No line items, stages, evidence or history. | `db/01-schema.sql:2192-2205` | Deposit statements, tax appeals and deals do not fit |
| H3 | No server builder or feature screen starts a chart as area, stacked columns, stacked area, bars, donut, heat map, treemap, bullet, slope, small charts or profile (the gallery's samples aside). People meet them only by switching views. | `server/CampusInsights.Api/Services`, `Metrics`; `src/features` | Half the chart library is effectively hidden |
| H4 | 25 chart kinds, 8 of them special forms drawn from `low`, `high` and `y` on a point | `src/shared/widgets/logic/chart.ts:6`, `forms.ts:8` | New forms need a few more point fields (size, group, quartiles) |
| H5 | Eight reviews, each a catalogue entry, builder and loader. The loader file is already 815 lines. | `Domain/ReviewCatalog.cs:44-54`, `Data/ReviewStore.cs` | The pattern scales if the loader is split by domain |
| H6 | Partly recorded in other apps: application identity and documents (Leasing), deposits and deductions, arrival slots, inspections, resident requests, events, amenity booking (Living), guarantor records (Family). Nothing records: screening results for staff, lease cancellations or transfers, room assignment, payment returns, parking or other add-ons, summer bookings, property tax, bank balances, deals, management fees, weather events, permits, furniture, public reviews, accommodations, network or door faults | `db/01-schema.sql` table list | These domains are E1 to E24; extend what exists rather than add a second record |
| H7 | Warehouse lead and renewal events are read-only facts. Follow-up is already recorded for Leasing's own website leads (`app.LeasingLead`, `app.LeasingLeadWork`), and renewal answers for Living residents (`app.ResidentRenewalOffer`, seeded). No staff screen makes a renewal offer, and these records are separate from the warehouse figures | `db/01-schema.sql`, `/leasing/team/*`, `/living/renewal/*` | E25 mostly extends Leasing; E26 adds the staff half. How they reconcile with the warehouse measures must be settled in design |
| H8 | Nothing checks one lease against its charges and receipts; checks are totals | `dw.FactLeaseChargeSchedule` (`db/01-schema.sql:346`), `db/02-verify.sql:156-170` | Money missed on a single lease cannot be found (E28) |
| H9 | The demonstration date is one value for everyone, moving through data seeded in advance to 30 September 2027. Decisions change nothing. | `Domain/Clock.cs:16-24` | A good decision and a bad one look the same a month later (V7) |
| H10 | The demonstration date is held in memory only | `Domain/Clock.cs:22-24` | Once decisions change data, a restart would leave the data and the date disagreeing |
| H11 | The API's database role may not write facts; the few `dw` tables it does write are granted one by one and checked by a test | `db/03-roles.sql`, `src/gates/roles.test.ts` | The simulation needs its own narrow, listed grants (7.2) |

## 3. Proposals: the foundations (V0, V5)

### 3.1 Review workbench (V0)

| Feature | What it adds |
|---|---|
| Real tables | Review lists use `DataTable`: sort, filter, reorder, hide, saved per device |
| Select and act | One action across many rows, each row checked and audited on its own, with a result per row. Approvals are never bulk. |
| Row detail | A side panel with the record's history, line items, evidence references, linked actions and a small chart |
| Chart to rows | Tap a bar or cell to filter the list beneath it |
| Queues | "Mine", "Waiting for approval", "Due this week", "No owner" on every review |
| Review mode | Step through rows one at a time, decide, next. Built for a phone. |

### 3.2 Workflow records (V0)

Additive tables beside `app.ReviewRecord`: `app.ReviewRecordLine` (amounts that make up a total), `app.ReviewRecordEvent` (history), `app.ReviewRecordEvidence` (title and reference code, never a file or link), and per-kind stage lists in `ReviewCatalog`. The second-person rule stays.

### 3.3 Making the company faster (V5)

| Feature | What it adds | Guard |
|---|---|---|
| **Opportunity board** | Every finding with money attached in one ranked list: unfilled beds, unreturned deposits at deadline, unbilled add-ons, tax appeals, reserve draws not claimed | Each shows its basis; overlapping kinds are never added together |
| **Playbooks** | A rule that fires drafts an action with checklist, owner suggestion and the measure to watch | A person confirms; nothing is created on its own |
| **Field mode** | Phone checklists for move-in, move-out, inspections, pest and water checks, with condition codes | Online only, because no API response or record is cached; no photos |
| **Benchmark workbench** | Pick a measure, see all properties as a strip, small charts and rank over time | Governed measures only, ratios of sums |
| **Planners** | Tool drawer entries: `hold-sell`, `appeal-worth`, `summer-plan`, `move-weekend`, `deposit-clock`, `cash-13week`, `addon-price`, `penalty-exposure` | Read-only, as `ToolService` is tested to be |
| **Winston** | Page entries, briefing items and confirm-first proposals for the new reviews | Same nine read-only tools |

### 3.4 Which app does what

| Rule | Detail |
|---|---|
| Staff who manage the portfolio work in Insights | Reviews, charts, approvals and money decisions |
| Site and leasing staff keep their existing desks | Living staff screens and Leasing team screens are extended, not rebuilt in Insights |
| Residents, families, prospects, vendors and universities act only in their own app | On their own records, through that product's endpoints and audience check |
| One database and API | One record per thing: the outside app and Insights read and write the same table |
| Outside apps get no portfolio charts | Charts in section 4 are Insights charts unless an App line says otherwise |
| Proposed apps (Capital, Projects, Talent, Marketplace, Safety) | No accounts or server yet, so their domains are built in Insights and can move later |

## 4. Proposals: 32 data domains

"Do" lists what a person can do; items with money or a resident effect need a second person. "Warn" lists exception rule kinds. Stories are proposed seed profiles on existing property codes. Chart forms marked * are new (section 5).

### Batch A (V2): protect leases and revenue

#### E1. Screening and guarantors
- **App:** Leasing: applicants send requested documents (the application workspace already takes identity, documents and parties). Family: guarantor status (exists). Insights: record results, approve exceptions, charts.
- **Data:** application checks by type and result, document verification flags, guarantor requirement and status, review time. Codes only.
- **Charts:** applications to approved flow [SANKEY]; days to clear by property [BOXPLOT*]; flag rate by week [CONTROL]; flag types [PARETO]; guarantor status by property [STACKED_BAR]
- **Do:** request a document; record a verification result; escalate a suspected forgery; approve a guarantor exception
- **Warn:** unverified applications near move-in; flag rate unusual
- **For:** leasing, property, legal and risk. **Story:** W-004 slow checks lose applicants.
- **Guard:** the app records checks a person made. It never scores or declines an applicant.

#### E2. Lease changes: cancellations, no-shows, transfers, relets, early termination
- **App:** Living: confirm arrival, ask to cancel or transfer (renewal already records a wish to transfer). Insights: offer, approve, reopen the bed, charts.
- **Data:** change events with reason code, effective date, rent lost and recovered; expected-arrival confirmations.
- **Charts:** share of signed leases still in place by week [SURVIVAL*]; signed to occupied bridge [WATERFALL]; cancellation reasons [DIVERGING*]; changes by day [CALENDAR]; gross and net leases [AREA]
- **Do:** record a cancellation request; offer a relet or transfer; approve a release or fee waiver; confirm arrival; reopen the bed for sale
- **Warn:** melt above last year's curve; unconfirmed arrivals near move-in
- **For:** leasing, property, finance, regional. **Story:** E-004 loses signed leases to new supply.

#### E3. Room assignment and roommate matching
- **App:** Living: preferences, group requests, room change requests (roommate sharing and agreement exist). Insights: assign, hold, matching, charts.
- **Data:** bed assignments, coded preferences, group requests, unit fill, room change requests.
- **Charts:** every bed in a building [ROOMBOARD*]; units by beds filled [WAFFLE*]; unfilled beds by floor plan [STACK]; preference match against room changes [SCATTER]; fill over weeks [STACKED_AREA]
- **Do:** assign or swap a bed; hold a unit; approve a room change; run a proposed matching and accept rows
- **Warn:** unassigned signed residents; partly filled units blocking whole-unit demand
- **For:** property, leasing. **Story:** S-004 has demand for four-bed units it cannot seat.
- **Guard:** preferences exclude protected characteristics; matching is a visible rule.

#### E4. Security deposits and disposition
- **App:** Living: read the statement and dispute a line (move-out deductions with acknowledgement and dispute exist). Family: the payer sees it where consent allows. Insights: build, approve and refund on the existing `app.ResidentDeposit` records, not new ones.
- **Data:** deposits held, move-out date, jurisdiction deadline, deductions by code, refunds, disputes.
- **Charts:** days from move-out to return [HISTOGRAM*]; open statements against deadline [TIMELINE]; deposit to refund bridge [WATERFALL]; deduction types [DONUT]; dispute rate by property [DUMBBELL*]
- **Do:** build an itemised statement; approve deductions; issue a refund record; open and resolve a dispute
- **Warn:** statement deadline within seven days; dispute rate high
- **For:** property, finance, legal. **Story:** C-003 slow turns push statements past deadline.

#### E5. Payments and cash timing
- **App:** Living: autopay enrolment. Family: payer autopay, reminders and payment history (exist). Insights: drives, fees, plans, charts.
- **Data:** method, autopay enrolment, returned payments, processing cost, financial aid disbursement dates by campus.
- **Charts:** cash by day against aid dates [LINE]; autopay adoption against late share [BUBBLE*]; payment method mix [MARIMEKKO*]; returns by weekday and hour [PUNCHCARD*]; autopay against target [BULLET]
- **Do:** start an autopay drive; apply or waive a returned-payment fee; set a payment plan around an aid date; block a failed method
- **Warn:** returned payments rising; autopay below target before a billing date
- **For:** finance, property.

#### E6. Add-on revenue: parking, pets, furniture, storage, amenities
- **App:** Living: request a space or item, join a waitlist (amenity booking and waitlist exist; parking, pets, furniture and storage do not). Insights: inventory, allocation, price, billing, charts.
- **Data:** inventory (spaces, lockers, furniture sets), allocations, price, waitlist, unbilled use.
- **Charts:** revenue per bed by add-on and property [MARIMEKKO*]; add-on revenue [TREEMAP]; utilisation against capacity [BULLET]; rent to total revenue per bed [WATERFALL]; price against take-up [SCATTER]
- **Do:** allocate or release a space; work a waitlist; propose a price; bill an unbilled item
- **Warn:** waitlist with idle inventory; allocated but unbilled
- **For:** property, asset, finance. **Story:** E-001 has a parking waitlist and unused permits.

#### E7. Summer, interns, conferences and short stays
- **App:** Leasing: short-stay enquiry and group request. Insights: quote, approve, release, conflicts, charts.
- **Data:** bookings and enquiries, block holds, rate, nights, turn conflicts.
- **Charts:** summer pipeline [FUNNEL]; booking blocks against turn dates [TIMELINE]; nights by week [AREA]; summer revenue by source [SUNBURST]; this summer against last [SLOPE]
- **Do:** log an enquiry; quote; approve a group block; release a hold; flag a turn conflict
- **Warn:** block overlaps turn window; summer pace behind last year
- **For:** leasing, regional, partnership. **Story:** C-001 near a campus with a large intern intake.

#### E8. Move-in and move-out days
- **App:** Living: book a slot, record condition, book move-out inspection and key return (all exist). Insights: open slots, staffing, raise issues, charts.
- **Data:** arrival slots, keys and fobs issued, condition checks, queue time, issues found.
- **Charts:** arrivals by hour and day [PUNCHCARD*]; slot fill against staff [GRID]; issues found at move-in [PARETO]; arrivals completed against plan [FAN]; readiness by building [STATUS]
- **Do:** open arrival slots; move a booking; record a condition check; raise an issue to maintenance; plan the staffing for a day
- **Warn:** slot over capacity; unit not ready for a booked arrival
- **For:** property, facilities, COO.

### Batch B (V3): costs, capital, ownership and compliance

#### E9. Property tax and assessments
- **App:** Insights only.
- **Data:** assessed value, rate, notices, appeal deadlines, stages, fees, outcomes, payment dates.
- **Charts:** tax per bed across properties [STRIP*]; assessed value three years [SLOPE]; appeal dates [TIMELINE]; budget to expected bill [WATERFALL]; value of outcomes under three assumptions [TORNADO*]
- **Do:** log a notice; decide to appeal; add evidence; record the result; update the accrual
- **Warn:** appeal window closing; assessment up more than the budget assumed
- **For:** finance, asset, legal. **Story:** W-001 reassessed sharply.

#### E10. Cash, reserves, escrows and rate hedges
- **App:** Insights only.
- **Data:** balances by entity, weekly receipts and payments, reserve requirements and draws, rate caps and expiry.
- **Charts:** thirteen-week cash [FAN]; cash by entity [STACKED_AREA]; reserve against requirement [BULLET]; hedge and loan dates [TIMELINE]; interest under rate cases [TORNADO*]
- **Do:** request a reserve draw; approve a transfer between accounts (record only); start a hedge renewal; explain a weekly miss
- **Warn:** cash below the floor in the horizon; hedge expiring uncovered
- **For:** finance, asset. **Guard:** no bank connection and no payment instruction.

#### E11. Acquisitions and disposals
- **App:** Insights only. Campus Projects and Capital are proposed apps with no accounts.
- **Data:** deal pipeline and stages, underwriting cases, diligence items, comparable sales, committee decisions.
- **Charts:** pipeline stages [FUNNEL]; price per bed against cap rate, sized by beds [BUBBLE*]; underwriting sensitivity [TORNADO*]; targets on a campus plan [SITEPLAN*]; target against portfolio profile [RADAR]
- **Do:** add a deal; advance a stage; assign diligence; submit to committee; record the vote; compare hold with sell
- **Warn:** diligence item overdue before a deadline; campus concentration above limit
- **For:** executive, asset, development, finance. **Guard:** its own grant, like projects.

#### E12. Management agreements and owner services
- **App:** Insights only for now. Owner requests could move to Campus Capital once it has accounts.
- **Data:** agreements, fee terms, service measures and deductions, onboarding tasks, owner requests.
- **Charts:** fees earned by agreement [TREEMAP]; service measures against threshold [BULLET]; fee bridge [WATERFALL]; onboarding progress [STATUS]; rank of service score by month [BUMP*]
- **Do:** record a service result; accept or contest a deduction; run an onboarding checklist; answer an owner request; open a renewal
- **Warn:** service measure near deduction; agreement notice date near
- **For:** COO, regional, investor reporting, legal.

#### E13. Weather, emergencies and business continuity
- **App:** Insights: incidents, relocation, claims. Living, Family: notices through collaboration C6. Connect: relayed emergency notices (exist). Campus Safety is proposed and is never emergency dispatch.
- **Data:** events and alerts, buildings affected, beds out of use, replacement values, deductibles, continuity plans and drills.
- **Charts:** exposure by site [SITEPLAN*]; hazard by property [HEATMAP]; insured value against deductible [BUBBLE*]; beds out of use over an event [AREA]; plan and drill currency [STATUS]
- **Do:** open an incident room checklist; mark buildings affected; relocate beds; open a claim; record a drill
- **Warn:** weather alert on a property with an overdue roof or drain item; plan out of date
- **For:** COO, facilities, legal, property. **Story:** S-003 storm and a water claim.

#### E14. Energy performance and sustainability
- **App:** Insights only.
- **Data:** floor area, energy intensity, local performance limits, filing dates, waste and diversion.
- **Charts:** intensity against limit year by year [LINE]; properties against limit [DUMBBELL*]; many meters at once [HORIZON*]; waste by stream [DONUT]; reduction projects by saving and cost [BUBBLE*]
- **Do:** file a benchmark record; plan a reduction project; send it to capital; record verified savings
- **Warn:** over a limit that takes effect within two years; filing due
- **For:** asset, facilities, finance. **Guard:** limits are synthetic; penalty figures are estimates.

#### E15. Licences, permits, certifications and rule changes
- **App:** Insights only for now. Training coverage could move to Campus Talent once it has accounts.
- **Data:** rental licences, elevator and fire certificates, staff training coverage by role, a register of rule changes by place.
- **Charts:** expiry runway [TIMELINE]; training coverage by property and course [HEATMAP]; certificates by state [STACKED_BAR]; rule changes by effective month [CALENDAR]; coverage against 100% [WAFFLE*]
- **Do:** start a renewal; attach evidence; assign training; assess a rule change; sign off a property
- **Warn:** licence expiring; training coverage below floor; rule change unassessed near its date
- **For:** legal, property, regional. **Guard:** roles and counts, no named training records.

#### E16. Furniture, pests, water and mould
- **App:** Living: report a problem through the existing requests. Crew: record a treatment or replacement on a job. Insights: orders, holds, charts.
- **Data:** furniture by unit with age and condition, treatments, leak and moisture events.
- **Charts:** condition by building [STACK]; replacement spend by year [STACKED_BAR]; time from report to clear [BOXPLOT*]; repeat treatments by unit [ROOMBOARD*]; events by month and type [MULTIPLES]
- **Do:** order a replacement; schedule a treatment; hold a unit from assignment; confirm clearance
- **Warn:** repeat pest event in a unit; moisture event not cleared in time
- **For:** facilities, property, procurement.

### Batch C (V4): residents and buildings

#### E17. Fees and price disclosure
- **App:** Leasing: shows the prospect every fee beside the rent (published facts, pricing and support cost views exist). Insights: fee register, approvals, listing checks, charts.
- **Data:** fee schedule by property, what each listing shows, waivers, disclosure rule by place.
- **Charts:** advertised rent to total monthly cost [WATERFALL]; fee income by type [PARETO]; listing checks by channel [GRID]; waiver rate across properties [STRIP*]; mandatory against optional [STACKED_BAR]
- **Do:** propose, approve and retire a fee; record a listing check; correct a listing; approve a waiver
- **Warn:** listing missing a mandatory fee; fee without an approved record
- **For:** leasing, marketing, legal, finance. **Story:** one channel shows base rent only.

#### E18. Resident requests and response
- **App:** Living: residents raise and follow requests (exists). Living desk: claim, reassign, escalate (extend the existing desk screens). Insights: response measures and charts.
- **Data:** requests and messages by channel, topic code, first response and resolution times. No message text.
- **Charts:** when requests arrive [PUNCHCARD*]; response time spread [HISTOGRAM*]; open requests by topic [HBAR]; topic to outcome [SANKEY]; response within target [CONTROL]
- **Do:** claim; reassign; escalate; link to a work order; set an after-hours cover
- **Warn:** unanswered past target; a topic spiking
- **For:** property, regional, leasing.

#### E19. Community programmes
- **App:** Living: residents RSVP and check in; Living manager and assistant plan, run and count events (these exist). Insights: budget against spend, renewal comparison, charts.
- **Data:** planned and held events, attendance counts, cost, community assistant hours.
- **Charts:** attendance against renewal by property [SCATTER]; events on the year [CALENDAR]; budget against spend [BULLET]; attendance by programme type [MULTIPLES]; property profile of programme mix [RADAR]
- **Do:** plan an event; approve a budget; record attendance; repeat or retire a programme
- **Warn:** no programme in a move-in month; spend without attendance
- **For:** property, regional, partnership. **Guard:** association is shown, cause is not claimed.

#### E20. Reputation and public reviews
- **App:** Insights only. Prospect and resident feedback already collected in Leasing and Living stays separate from the synthetic public ratings.
- **Data:** synthetic ratings by channel and month, theme codes, response status.
- **Charts:** themes praised and criticised [DIVERGING*]; rating rank across properties [BUMP*]; rating against conversion [SCATTER]; two years of rating by theme [HEATMAP]; response time [HBAR]
- **Do:** assign a response; record it as sent; open a recovery plan; mark a theme resolved
- **Warn:** rating falling for three months; low reviews unanswered
- **For:** marketing, property, regional.

#### E21. Conduct and community standards
- **App:** Living staff: log a concern (assistant concerns exist). Living: the resident sees only a notice addressed to them. Insights: restricted follow-up, counts, charts.
- **Data:** coded violations by building, notices, outcomes, repeat flags. No names, no narrative.
- **Charts:** types [PARETO]; building by week [HEATMAP]; notice to resolution flow [SANKEY]; quiet-hours events by hour [PUNCHCARD*]; repeat share over time [LINE]
- **Do:** log; send a notice record; set a follow-up date; close with an outcome code
- **Warn:** cluster in one building; follow-up overdue
- **For:** property, legal. **Guard:** restricted access; counts only above property level; no health or wellbeing data.

#### E22. Accommodation requests
- **App:** Living: the resident makes the request and sees its stage. Insights: acknowledge, decide, schedule, charts.
- **Data:** request type, stage, dates, outcome code. No diagnosis, document or reason.
- **Charts:** days in each stage [BOXPLOT*]; open requests by stage [FUNNEL]; due dates [TIMELINE]; outcomes [DONUT]; volume by month [BAR]
- **Do:** acknowledge; request information; record a decision (second person); schedule the adjustment
- **Warn:** acknowledgement overdue; approved adjustment not done before move-in
- **For:** property, legal. **Guard:** the app tracks the process and never suggests an outcome.

#### E23. Internet and building technology
- **App:** Living: residents report a fault through requests. Insights: provider tickets, credits, charts.
- **Data:** uptime by building, speed samples, device counts, tickets, provider credits.
- **Charts:** uptime day by day [UPTIME*]; all buildings' speed [HORIZON*]; speed against provider promise [DUMBBELL*]; tickets by cause [TREEMAP]; devices per bed growth [AREA]
- **Do:** open a provider ticket; claim a service credit; plan an upgrade; send a resident notice record
- **Warn:** uptime below the contract; speed complaints rising
- **For:** facilities, procurement, property.

#### E24. Access, keys and site security
- **App:** Living: residents report a lockout or lost fob. Crew: repair a door or camera fault. Insights: fob records, patrols, charts.
- **Data:** door faults, lockouts, keys and fobs by status, lighting and camera faults, patrol coverage. No record of who went where.
- **Charts:** door and camera uptime [UPTIME*]; lockouts by hour [PUNCHCARD*]; fault locations on the site [SITEPLAN*]; keys unreturned [SLOPE]; patrol hours against plan [BULLET]
- **Do:** deactivate a fob record; charge a replacement; raise a fault; adjust patrol coverage
- **Warn:** fob not deactivated after move-out; entry door fault open
- **For:** property, facilities, legal.

### Batch D: the work in the middle (E25 to E32)

Listed last, but E25, E26 and E28 are built first (section 9).

#### E25. Lead desk
- **App:** Leasing team screens: they already hold lead owner, contact log, next step, tours and tour day. Add what is missing there (lost reasons, sharing load). Insights: the charts only.
- **Data:** follow-up tasks, contact attempts by channel, tour bookings and attendance, lost reasons. Built over the existing prospects. Codes only.
- **Charts:** inquiry to signed by week of inquiry [FUNNEL]; hours to first reply [HISTOGRAM*]; when inquiries arrive [PUNCHCARD*]; attempts against conversion [SCATTER]; lost reasons [PARETO]
- **Do:** claim a lead; log an attempt; book or move a tour; set the next step; close as lost with a reason; share load across a central team
- **Warn:** lead unanswered past target; toured and not followed up
- **For:** leasing, property, regional, marketing. **Story:** W-004 slow replies, worked lead by lead (SCN-001).
- **Guard:** order by age and next step only. No scoring of a person's likelihood or worth.

#### E26. Renewal desk
- **App:** Living: the resident answers an offer (exists; offers are seeded, no staff screen makes one). Insights: make, price and approve offers, campaigns, charts, writing to the same `app.ResidentRenewalOffer`.
- **Data:** every expiring lease with offer, price, deadline, response, counter-request.
- **Charts:** offered, accepted and declined by week [STACKED_AREA]; share still undecided by days since offer [SURVIVAL*]; renewal price change against acceptance [SCATTER]; beds at risk by floor plan [STACK]; this year against last [DUMBBELL*]
- **Do:** send an offer record; propose a different price; approve it; record a response; release the bed to new leasing; run a campaign over a group
- **Warn:** offer window open with no offer; acceptance behind last year
- **For:** leasing, property, asset. **Guard:** offer rules are visible and applied alike; exceptions need a second person.

#### E27. Opening a new building
- **App:** Insights: the programme, dates and decisions. Crew: punch items as jobs. Living: notice and fallback housing for affected residents. Campus Projects is proposed.
- **Data:** readiness items with dependencies, permits, punch list by unit, furniture and utility delivery, hiring, pre-leases, fallback housing.
- **Charts:** what the opening date depends on [CRITICALPATH*]; punch items burning down [AREA]; units ready by floor [ROOMBOARD*]; readiness by workstream [STATUS]; opening date range [FAN]
- **Do:** close an item with evidence; accept a unit; declare a date at risk; approve fallback housing; notify affected leaseholders (record)
- **Warn:** critical item late; units not ready against signed arrivals
- **For:** development, COO, property, leasing. **Story:** C-004 slips toward an August opening.

#### E28. Revenue assurance
- **App:** Insights only.
- **Data:** lease terms against charges, receipts, concessions, add-ons and required resident liability cover.
- **Charts:** billed against contracted bridge [WATERFALL]; difference types [PARETO]; found and recovered by month [STACKED_BAR]; differences by property and type [HEATMAP]; leases checked and clean [WAFFLE*]
- **Do:** open a difference; correct the charge (request); approve a back-bill or write it off; end an expired concession; record a missing cover certificate
- **Warn:** concession running past its end; lease with no charge schedule match
- **For:** finance, property. **Story:** E-001 bills no parking on a block of permits.

#### E29. Head office and shared services
- **App:** Insights only.
- **Data:** work items by type, where done (site or central), volume, elapsed time, hand-backs. Teams, never people.
- **Charts:** work volume by type and place [MARIMEKKO*]; where work travels [PROCESSMAP*]; time per step [BOXPLOT*]; cost to serve per bed [STRIP*]; queue by team over weeks [HORIZON*]
- **Do:** move a task type to a central team; set a service target; rebalance a queue; trial a change on some properties and compare
- **Warn:** central queue past target; high hand-back rate
- **For:** COO, regional.

#### E30. Controls and internal audit
- **App:** Insights only.
- **Data:** control list, tests, findings, approval limits, same-person exceptions, remediation.
- **Charts:** control results by property [GRID]; findings by age [HISTOGRAM*]; risk and likelihood [HEATMAP]; findings opened and closed [LINE]; remediation dates [TIMELINE]
- **Do:** run a test on a sample; raise a finding; agree a fix and date; retest; sign off
- **Warn:** control not tested in period; finding overdue
- **For:** finance, legal, data admin.

#### E31. Supply chain: stores, turn materials, equipment and warranties
- **App:** Insights: stock, orders, warranties, charts. Crew: parts used on a job (job lines exist; link them to stock).
- **Data:** stock by property and store room; reorder levels; usage on work orders; transfers; supplier catalogue, prices and lead times; turn kits by floor plan; deliveries and shortfalls; warranties, claims and recalls; tools, carts and vehicles with service dates; counts and shrinkage.
- **Charts, stock:** stock against reorder level [BULLET]; spend by part group [TREEMAP]; usage by month [MULTIPLES]; stock cover in weeks across properties [STRIP*]; count differences either side of zero [DIVERGING*]
- **Charts, supply:** supplier lead time spread [BOXPLOT*]; price of the same part over time [LINE]; promised against actual delivery [DUMBBELL*]; spend by supplier and group [MARIMEKKO*]; open orders by due date [TIMELINE]
- **Charts, turns and assets:** turn materials needed against held by week [AREA]; shortfall by property and kit [HEATMAP]; warranty value claimed and missed [DIVERGING*]; tool and vehicle availability [UPTIME*]; work waiting on parts, by cause [PARETO]
- **Do:** issue a part; reorder; transfer between properties; count and adjust (second person); build the turn order from signed move-outs; accept or short a delivery; switch to an approved substitute; claim a warranty; act on a recall; book a tool or vehicle; propose a bulk buy
- **Warn:** urgent work waiting on a part; turn materials short before the window; repair paid on equipment under warranty; price jump on a common part; recall open on installed equipment; count difference large
- **For:** facilities, procurement, property, finance. **Story:** C-003 slow turns partly trace to late paint and flooring (SCN-004).
- **Planner:** turn kit and order planner: quantities from move-outs and floor plans, order dates from lead times.

#### E32. Campus intelligence: calendar, policy, access and events
- **App:** Insights: events, plans, charts. Connect: the university supplies dates, rule changes and shuttle notices (links and notices exist).
- **Data:** term, exam, break, orientation and aid dates; university housing rules (who must live on campus, by year) and on-campus bed changes; admissions and deposit signals by campus; transit and shuttle routes, ridership and walk times; large events, parking and noise pressure; coded area safety counts; university contacts and visits.
- **Charts, demand:** the year by campus [CALENDAR]; admitted to deposited to housed [FUNNEL]; students free to live off campus, by rule change [WATERFALL]; on-campus and private beds over years [STACKED_AREA]; deposit signal against pre-leasing [SCATTER]
- **Charts, access:** walk and ride time on a campus plan [SITEPLAN*]; shuttle ridership by day and hour [PUNCHCARD*]; ride time against rent premium [BUBBLE*]; shuttle on time day by day [UPTIME*]; route use against capacity [BULLET]
- **Charts, events and relationship:** demand around key dates [LINE]; incidents before and after events [SLOPE]; campus profile compared [RADAR]; event weekends by load and staffing [GRID]; campus rank on demand signals [BUMP*]
- **Do:** add an event; plan staffing, patrols or parking for it; hold works or tours around it; brief a property; assess a university rule change; feed it into a forecast scenario; change a shuttle timetable; raise a transport issue with the university; log a campus visit; plan marketing around admissions dates
- **Warn:** large event with no plan; works scheduled in exam week; rule change not assessed; admissions signal falling; shuttle below its on-time level
- **For:** property, facilities, marketing, partnership, asset, development. **Story:** W-001 faces a longer live-on rule (SCN-012).
- **Planner:** event weekend planner: staffing, parking and quiet-hours cover.
- **Guard:** area-level counts only; nothing tracks a student's movement or identity.

## 5. New chart forms

Counted across sections 4 and 6, every existing kind and every domain form has at least two new instances. METRICTREE and SCHEDULEBOARD belong to section 7.

Each follows ADR-013, is offered only when its reading is true, has a table and a sentence saying the same thing, works by keyboard and passes contrast in all three themes.

| Form | Shows | Offered only when |
|---|---|---|
| SURVIVAL | Share of a cohort still in place over time | A fixed starting cohort, never rising |
| BOXPLOT | Median, quartiles and outliers | At least five observations a group |
| HISTOGRAM | How values spread | Equal bins, from the server |
| DUMBBELL | Two values per row and the gap | Same unit |
| DIVERGING | Parts either side of zero | Two named opposite directions |
| BUMP | Rank over time | At most 16 lines, one highlighted |
| TORNADO | Which assumption moves the result most | One assumption changed at a time |
| MARIMEKKO | Size and mix together | Additive, non-negative |
| BUBBLE | Two measures with size | Size is additive; area is proportional |
| PUNCHCARD | Weekday by hour | Counts with a time of day |
| UPTIME | One cell a day by state | Dated states; shape as well as colour |
| STRIP | Every property on one line | One measure; selected one marked |
| WAFFLE | Share out of 100 squares | One whole, at most four parts |
| HORIZON | Many series in little height | At least eight series, one unit |
| SITEPLAN | Places by position and state | Synthetic positions on a plain plane, no real map |
| ROOMBOARD | Floors, units and beds by state | Inventory codes exist |
| CRITICALPATH | Dependent tasks and the chain that sets the end date | Dependencies are recorded |
| PROCESSMAP | Steps work actually took, with volume and time | An event history exists |
| METRICTREE | A figure broken into what makes it up | The arithmetic is exact; related-only links look different |
| SCHEDULEBOARD | Who or what is booked when, editable | Resources and time slots exist |

New point fields: size, group, quartiles, position and links between points. All are computed on the server. Every form needs a stable mark key (series, category, period) so a comment can be pinned to it (collaboration CHT-01).

## 6. New views over data already loaded (V1, no database change)

MAP is the existing region tile map, which is not geographic.

These use the chart kinds the app rarely or never starts with (H3), plus the new forms.

| Area | Charts |
|---|---|
| Leasing | Weekly leases by floor plan [STACKED_AREA]; funnel by lead source [MULTIPLES]; days in each application stage [BOXPLOT*]; property pace rank by week [BUMP*]; last year against this year by property [DUMBBELL*]; leases signed by month, both years [BAR] |
| Occupancy | All 16 properties' occupancy over time [HORIZON*]; beds by region, property and plan [SUNBURST]; occupied beds out of 100 [WAFFLE*]; renewal rate by region tile [MAP] |
| Finance | Revenue size and mix by property [MARIMEKKO*]; NOI against budget either side of zero [DIVERGING*]; expense by account and property [TREEMAP]; margin across properties [STRIP*]; cash applied by month [STACKED_BAR]; net revenue by month [BAR]; margin by region tile [MAP] |
| Collections | Balances paid by days since billing [SURVIVAL*]; days late spread [HISTOGRAM*]; aging mix [DONUT] |
| Facilities | When work orders arrive [PUNCHCARD*]; days to complete [HISTOGRAM*]; fastest, typical and slowest by vendor [RANGE]; turn stage duration by property [BOXPLOT*]; equipment age, repair cost and count [BUBBLE*] |
| Pricing | Asking rent against comparables [DUMBBELL*]; rate by plan and term [HEATMAP]; rent spread by plan across properties [RANGE] |
| Procurement and utilities | Spend by category and vendor [TREEMAP]; use per bed by building [MULTIPLES]; vendor profile [RADAR]; unit price spread by category [RANGE] |
| People and risk | Overtime by role and week [HEATMAP]; claim size spread [HISTOGRAM*] |
| Capital and asset | Value two years apart [SLOPE]; properties on yield, growth and size [BUBBLE*]; asset plan progress [BULLET] |

## 7. Pushing the envelope (V6, V7)

These are not more screens. Each joins the domains to the collaboration features.

### 7.1 A showcase story (V3)

**"The August the building was not ready."** Not a separate first phase: a demo script that walks E27 once it is built. A furniture delivery pushes the opening; leasing learns which signed beds are affected; the COO chooses between two options; a room planner proposes who moves where; and, once V7 exists, the outcome follows the choice.

### 7.2 Living simulation (V7), in the current database

| Feature | What it adds |
|---|---|
| A world that answers | Rates, offers, vendor choices, staffing and follow-up speed change the following weeks by pure, published rules with a fixed random seed |
| Scenario seasons | Lease-up crunch, storm week, turn weekend, rate shock, enrolment fall |
| Played together | Several sign-ins work the same season |
| Debrief | What was decided, when, what followed, beside the seeded path with no action |
| Reset | Puts the database back exactly as it was |

Because it shares the demonstration database, these are requirements:

| Requirement | How |
|---|---|
| Every change can be undone | A season writes each inserted, changed or removed fact to a journal (`app.SimRun`, `app.SimChange`, with the earlier values). Reset replays it backwards in one transaction |
| Proof it was undone | Row counts and totals of every touched table are captured at the start and compared after reset; `db/02-verify.sql` reports PASS or FAIL |
| A way out if the app cannot | A `db/sim-reset.sql` you can run by hand; the full database reset remains the last resort |
| Date and data stay together | The season date is stored with the run, not in memory (H10) |
| Narrow permission | Per-table grants only for the facts the rules change (leases and their events, pace, occupancy, renewals, prospects, work orders, turns, ledger, receivables, cash), kept in step by the existing roles test |
| One writer | A single store writes facts, only inside a running season; a gate test fails on any other |
| Seeded future | The seed already holds months ahead. A season replaces that future for what it touches, and the journal keeps the original |
| Nobody is misled | A banner on every screen while a season runs; reports, snapshots, exports and forecast versions made then are marked |
| Not by accident | Its own permission to start and reset; one season at a time |
| Work done during a season | Reset removes actions, messages and records created in it, keeping the audit trail |

Everything is labelled simulated. It shows how the rules behave, never what a real market would do. The journal's size and the reset time must be measured with one season type before the others are written.

### 7.3 Everything has a page (V6)

One page each for a property, building, unit, lead, lease, vendor, equipment, project, campus and deal: its facts across all domains, its timeline, open items, conversation and who answers for it. Search and every chart mark lead here. This is the connective tissue the 32 domains need.

### 7.4 Why did it move (V6)

A metric tree from NOI down through rent, occupancy, add-ons and each cost line to the records behind them. Exact arithmetic is drawn solid; "related, not proven" is drawn dashed. Each node shows its owner and opens a question or case.

### 7.5 Planners that propose (V6)

| Planner | Proposes | Constraints shown |
|---|---|---|
| Room assignment | Who goes in which bed | Lease terms, requests, holds |
| Turn schedule | Order of units and crews | Move-in dates, crew hours |
| Move weekend | Arrival slots and staffing | Desk capacity, ready units |
| Technician day | Work order order by building | Priority, parts, skills |
| Capital allocation | Which requests to fund | Budget, safety first, covenants |
| Vendor award | A choice among quotes | Price, record, insurance |

Server-side, pure and tested. A planner states its goal and what it could not satisfy. A person edits and accepts; nothing applies itself.

### 7.6 Where the company's time goes (V6)

Built from record events and the collaboration work log: the real path of a lead, turn, purchase, deposit or approval, where it waits, how often it comes back, and the effect of a changed process. By step and team, never by person. This is the most direct answer to "make the company more efficient".

### 7.7 What the app was worth (V6)

A value record for each finding: found, acted on, then **measured** (a later fact shows it), **estimated** (a stated rule) or **not known**. The three are never added together. Quarterly summary for the executive.

### 7.8 Decision lab and predictions (V7)

| Feature | What it adds | Guard |
|---|---|---|
| Options with consequences | A decision request carries each option's projected figures | Basis and assumptions shown |
| Calibration | On the review date, projected against actual | By kind of decision, not by person |
| Predictions | Melt, late turns, equipment failure, renewal by cohort, cash | Each shows its backtest and is withheld when poor; never about an individual applicant or resident |
| Automation builder | "When this, then draft that and tell them" from allowed triggers and steps | A dry run shows how often it would have fired; a second person switches it on; it drafts and notifies only |

### 7.9 Winston as a working partner (V7)

"Plan my day" from the inbox and calendar; "run this review with me", row by row with a draft each time; "show me this differently", building a view from governed measures; "rehearse this decision" in a season. Confirm-first throughout, with the same limits on what it may read (collaboration decision 9).

### 7.10 How it joins the collaboration plan

| Capability | Uses | Gives back |
|---|---|---|
| Entity pages | Conversations, rooms, follows | One address for every discussion |
| Metric tree | Ask, cases | Questions land on the right owner |
| Planners | Decisions, hand-offs, announcements | Accepted plans become assigned work |
| Process view | Work events, cycles | Evidence for changing a playbook |
| Simulation | Inbox, knock-on, incidents | Something to collaborate about, on demand |
| Value record | Cases, measured results | Whether any of it helped |

## 8. What each role gains

| Role | New to review | New to decide or do |
|---|---|---|
| Executive | Deals, concentration, weather exposure | Committee votes, hold or sell |
| COO | Move weekends, incidents, management service levels | Incident checklists, playbooks across properties |
| Finance | Cash horizon, tax, reserves, deposits, fees | Draws, accruals, deductions |
| Asset manager | Tax, energy limits, add-ons, deals | Appeals, reduction projects, prices |
| Regional manager | Melt, requests, reputation, training | Releases, escalations |
| Property manager | Rooms, arrivals, deposits, requests | Assign beds, issue statements, run move day |
| Leasing manager | Screening, melt, summer | Verify, relet, quote groups |
| Analyst | Benchmarks, rank over time | Publish views and packs |
| Marketing | Reviews, listing checks | Respond, correct listings |
| Partnership | Summer blocks, programmes | Quote and hold blocks |
| Facilities | Furniture, pests, network, access | Treatments, provider credits, faults |
| Procurement | Provider performance, furniture spend | Order, claim credits |
| Development | Deals, reduction projects | Diligence tasks |
| Investor reporting | Management results, tax, reserves | Answer owner requests |
| Data admin | Health of 32 more feeds | Rules for 72 new kinds |
| Legal and risk | Licences, rule changes, conduct, accommodations | Assess, approve, sign off |

From E25 to E32 and section 7: leasing gets a desk to work from, not only a funnel to look at; development gets an opening it can run; finance gets leakage and controls; the COO gets process views and the simulation; every role gets planners and entity pages where its records are.

No new personas are proposed. Seeding more than one property manager and regional manager (collaboration plan C0) would make these workflows walkable.

## 9. Phases

| Phase | Contents | Size |
|---|---|---|
| V0 | Review workbench; workflow record tables; the 20 forms with gallery samples; split `ReviewStore` by domain | L |
| V1 | Section 6 | M |
| V2 | E25, E26, E28, then E1 to E8 | XL |
| V3 | E27 in full, E9 to E16 | XL |
| V4 | E17 to E24, E29 to E32 | XL |
| V5 | Section 3.3 | L |
| V6 | Sections 7.3 to 7.7 | XL |
| V7 | Sections 7.2, 7.8, 7.9 | XL |

**Other apps.** A domain's App line is part of its batch. Its screens in other apps are in the wide pass, because without them the Insights lists have nothing a resident, prospect or vendor put there. This adds screens to V2 to V4 and takes some from E25. The order of phases does not change.

**How breadth is built.** Each batch has two passes, so every domain in it is usable before any is polished:

| Pass | Each domain gets |
|---|---|
| Wide | Schema, seed with a story, review page with charts and lists, its actions, rule kinds, hand-calculated fixtures, OpenAPI and API reference, data classification |
| Deep | Home board widgets, a tool or planner, Winston page entry, persona introduction, demo script lines, collaboration hand-offs (collaboration plan section 5) |

Under the collaboration plan, the wide pass also registers each domain's events and duties, and the deep pass adds its Slack templates and thread anchors (collaboration section 5). E11, E21 and E22 send nothing to Slack.

One database step per batch, covering both passes, additive only, each seed file skipping when already loaded. A domain is not called done until both passes are.

## 10. Risks

| Risk | Response |
|---|---|
| **Size.** With the collaboration plan this is many times the app as it stands, far more than can be checked by hand at the current pace. | Breadth is your choice, so check in batches: run and look at each batch's wide pass before its deep pass. |
| **Simulation mistaken for prediction** | Banner on every screen, marked outputs, published rules |
| **Simulation damages the demonstration data** | Journal, verified reset, hand-run reset script, gate test on the one writer |
| **A season changes what everyone sees** | One season at a time, its own permission, banner; fixtures and money checks are run only when none is active |
| **Planners trusted blindly** | Show goal, constraints and what was not met; a person accepts |
| **Process views used to watch staff** | Teams and steps only; no person field in the source query |
| **Unverified base.** The last plan's status table still shows parts awaiting your run, and several phases have not been seen in a browser. | Clear that before V0. |
| **Breadth over depth.** 24 shallow screens would be worse than 8 good ones. | Each domain needs a story that ends in a decision, or it is cut. |
| **Sensitive data**, even synthetic: screening, conduct, accommodations, access. | Codes only, own permissions, update `docs/data-classification.md` before the schema. |
| **Legal sensitivity**: screening, matching, pricing, fees. | Visible rules, human decisions, no protected characteristics, no pooled non-public competitor data. |
| **Seed volume and load time**: uptime days, request times, bed assignments. | Aggregate to day or week; estimate rows per file before writing it. |
| **Other apps add work and overlap.** Living and Leasing already hold part of several domains, and some of that work still awaits your database step or `dotnet` run. | Read the app's screens and tables when designing a domain; extend them; clear the pending runs in step 0. |
| **Navigation.** 40 reviews will not fit one list. | Group reviews into six areas with search; the role's own first. |
| **Chart overload.** | Four charts at most before the list; the rest behind "More views". |
| **Rule noise.** 72 new kinds. | Seeded off except one or two a domain. |

## 11. Open decisions

| # | Question | Recommendation |
|---|---|---|
| 1 | All three batches, or choose domains? | All, in batch order, with a look after batch A |
| 2 | This plan or the collaboration plan first? | **Decided 2026-12-22: interleave them**, in the order in `docs/collaboration-requirements-plan.md` section 9: C0, C1, SL1, V0, C2, SL2, V1, C3, V2, C4, SL3, C5, C7, V3, C6, SL4, V4, C8, C9, SL5, V5, C10, V6, V7 |
| 3 | Include conduct (E21) and accommodations (E22)? | Yes, process tracking only |
| 4 | Site plan with invented positions? | Yes, clearly labelled as a schematic |
| 5 | Photos or file uploads in field mode? | No; condition codes only |
| 6 | Should bulk actions include anything with money? | Requests yes, approvals no |
| 7 | Flagship slice before breadth? | **Decided: breadth** |
| 8 | Where does the simulation run? | **Decided: the current database**, with the safeguards in 7.2 |
| 9 | Automation builder, or a fixed catalogue only? | Fixed first (collaboration C5); the builder composes only from the same allowed parts |
| 10 | Drop the weakest domains? | **Decided: strengthen E31 and E32 instead** |
| 11 | On reset, remove the work people did during a season, or keep it? | Remove it, keeping the audit trail: it refers to events that no longer happened |
| 12 | Lead desk and resident requests: extend the Leasing and Living staff screens, or build them in Insights? | **Decided 2026-12-22: extend them**; Insights shows the measures |
| 13 | Build the proposed apps' domains in Insights for now? | **Decided 2026-12-22: yes**; they can move when those apps have accounts |

**Start:** run and look at what is already built, then collaboration C0, C1 and SL1 (stop to check the simulated Slack demonstration), then V0 with C2.
