# Industry expansion plan: 24 more data domains, more ways to see them, more to do about them

| Phase | Scope | Database step | Status |
|---|---|---|---|
| V0 | Review workbench, workflow records, 16 new chart forms | one small, additive | proposed |
| V1 | New views over data already loaded (37 charts) | none | proposed |
| V2 | E1 to E8: protect leases and revenue | one, additive | proposed |
| V3 | E9 to E16: costs, capital, ownership and compliance | one, additive | proposed |
| V4 | E17 to E24: residents and buildings | one, additive | proposed |
| V5 | Opportunity board, playbooks, field mode, benchmarks, tools, Winston | one small, additive | proposed |

Date: 2026-12-08. Nothing here is built. Everything stays synthetic and standalone. Industry points come from public 2026 market and legal commentary found by web search; they are not verified and are not facts about any real company. Laws vary by place and are changing: the app tracks dates and evidence, it does not give legal advice.

## 1. Summary

The last expansion (`docs/data-and-review-expansion-plan.md`) added twelve domains. This one proposes twice that.

| | Last expansion (estimate) | This plan |
|---|---|---|
| Data domains | 12 | 24 |
| New tables | 40 to 50 | about 95 |
| New charts | about 60 | 157 (120 on new data, 37 on current data) |
| New chart forms | 8 | 16 |
| Things a person can do | about 45 | 106 |
| Exception rule kinds | 20 | 49 |

The last round filled in the operator's back office. This round covers what sits around it:

1. **Leases that are signed but not safe.** Screening, cancellations, no-shows, room assignment, deposits and returned payments.
2. **Revenue beyond rent.** Parking, pets, furniture, summer business, and the fee disclosure rules that now govern them.
3. **Costs and capital nobody can yet see.** Property tax, reserves and rate hedges, weather exposure, deals, management agreements.
4. **The resident's year.** Move-in, requests, community, reputation, accommodations, internet and access.

What the public commentary says is pressing: rent growth has slowed while insurance and property tax stay heavy; investors favour fewer, stronger campuses; new international enrolment has fallen; application fraud with fabricated documents is rising; and rules on fee disclosure, algorithmic pricing and animal accommodations changed in 2025 and 2026.

**If only three things are built:** the review workbench (V0), the lease-protection batch (V2) and the opportunity board (V5).

## 2. What the code does today

| # | Finding | Where | Why it matters here |
|---|---|---|---|
| H1 | A review list has no sort, filter, column choice, row selection or row detail. It shows the first rows and a "show all" button. | `src/features/reviews/ui/ReviewListCard.tsx` | 24 more domains of one-row-at-a-time lists would be slow to work |
| H2 | One record shape for every workflow: five numbers, one date, one choice, a note and six states. No line items, stages, evidence or history. | `db/01-schema.sql:2192-2205` | Deposit statements, tax appeals and deals do not fit |
| H3 | No server builder or feature screen starts a chart as area, stacked columns, stacked area, bars, donut, heat map, treemap, bullet, slope, small charts or profile (the gallery's samples aside). People meet them only by switching views. | `server/CampusInsights.Api/Services`, `Metrics`; `src/features` | Half the chart library is effectively hidden |
| H4 | 25 chart kinds, 8 of them special forms drawn from `low`, `high` and `y` on a point | `src/shared/widgets/logic/chart.ts:6`, `forms.ts:8` | New forms need a few more point fields (size, group, quartiles) |
| H5 | Eight reviews, each a catalogue entry, builder and loader. The loader file is already 815 lines. | `Domain/ReviewCatalog.cs:44-54`, `Data/ReviewStore.cs` | The pattern scales if the loader is split by domain |
| H6 | Nothing records: screening results, lease cancellations or transfers, room assignment, deposits, payment returns, parking or other add-ons, summer bookings, property tax, bank balances, deals, management fees, weather events, permits, furniture, resident requests, events, public reviews, conduct, accommodations, network or access | `db/01-schema.sql` table list | These are the 24 domains |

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
| **Winston** | Page entries, briefing items and confirm-first proposals for the new reviews | Same eight read-only tools |

## 4. Proposals: 24 data domains

"Do" lists what a person can do; items with money or a resident effect need a second person. "Warn" lists exception rule kinds. Stories are proposed seed profiles on existing property codes. Chart forms marked * are new (section 5).

### Batch A (V2): protect leases and revenue

#### E1. Screening and guarantors
- **Data:** application checks by type and result, document verification flags, guarantor requirement and status, review time. Codes only.
- **Charts:** applications to approved flow [SANKEY]; days to clear by property [BOXPLOT*]; flag rate by week [CONTROL]; flag types [PARETO]; guarantor status by property [STACKED_BAR]
- **Do:** request a document; record a verification result; escalate a suspected forgery; approve a guarantor exception
- **Warn:** unverified applications near move-in; flag rate unusual
- **For:** leasing, property, legal and risk. **Story:** W-004 slow checks lose applicants.
- **Guard:** the app records checks a person made. It never scores or declines an applicant.

#### E2. Lease changes: cancellations, no-shows, transfers, relets, early termination
- **Data:** change events with reason code, effective date, rent lost and recovered; expected-arrival confirmations.
- **Charts:** share of signed leases still in place by week [SURVIVAL*]; signed to occupied bridge [WATERFALL]; cancellation reasons [DIVERGING*]; changes by day [CALENDAR]; gross and net leases [AREA]
- **Do:** record a cancellation request; offer a relet or transfer; approve a release or fee waiver; confirm arrival; reopen the bed for sale
- **Warn:** melt above last year's curve; unconfirmed arrivals near move-in
- **For:** leasing, property, finance, regional. **Story:** E-004 loses signed leases to new supply.

#### E3. Room assignment and roommate matching
- **Data:** bed assignments, coded preferences, group requests, unit fill, room change requests.
- **Charts:** every bed in a building [ROOMBOARD*]; units by beds filled [WAFFLE*]; unfilled beds by floor plan [STACK]; preference match against room changes [SCATTER]; fill over weeks [STACKED_AREA]
- **Do:** assign or swap a bed; hold a unit; approve a room change; run a proposed matching and accept rows
- **Warn:** unassigned signed residents; partly filled units blocking whole-unit demand
- **For:** property, leasing. **Story:** S-004 has demand for four-bed units it cannot seat.
- **Guard:** preferences exclude protected characteristics; matching is a visible rule.

#### E4. Security deposits and disposition
- **Data:** deposits held, move-out date, jurisdiction deadline, deductions by code, refunds, disputes.
- **Charts:** days from move-out to return [HISTOGRAM*]; open statements against deadline [TIMELINE]; deposit to refund bridge [WATERFALL]; deduction types [DONUT]; dispute rate by property [DUMBBELL*]
- **Do:** build an itemised statement; approve deductions; issue a refund record; open and resolve a dispute
- **Warn:** statement deadline within seven days; dispute rate high
- **For:** property, finance, legal. **Story:** C-003 slow turns push statements past deadline.

#### E5. Payments and cash timing
- **Data:** method, autopay enrolment, returned payments, processing cost, financial aid disbursement dates by campus.
- **Charts:** cash by day against aid dates [LINE]; autopay adoption against late share [BUBBLE*]; payment method mix [MARIMEKKO*]; returns by weekday and hour [PUNCHCARD*]; autopay against target [BULLET]
- **Do:** start an autopay drive; apply or waive a returned-payment fee; set a payment plan around an aid date; block a failed method
- **Warn:** returned payments rising; autopay below target before a billing date
- **For:** finance, property.

#### E6. Add-on revenue: parking, pets, furniture, storage, amenities
- **Data:** inventory (spaces, lockers, furniture sets), allocations, price, waitlist, unbilled use.
- **Charts:** revenue per bed by add-on and property [MARIMEKKO*]; add-on revenue [TREEMAP]; utilisation against capacity [BULLET]; rent to total revenue per bed [WATERFALL]; price against take-up [SCATTER]
- **Do:** allocate or release a space; work a waitlist; propose a price; bill an unbilled item
- **Warn:** waitlist with idle inventory; allocated but unbilled
- **For:** property, asset, finance. **Story:** E-001 has a parking waitlist and unused permits.

#### E7. Summer, interns, conferences and short stays
- **Data:** bookings and enquiries, block holds, rate, nights, turn conflicts.
- **Charts:** summer pipeline [FUNNEL]; booking blocks against turn dates [TIMELINE]; nights by week [AREA]; summer revenue by source [SUNBURST]; this summer against last [SLOPE]
- **Do:** log an enquiry; quote; approve a group block; release a hold; flag a turn conflict
- **Warn:** block overlaps turn window; summer pace behind last year
- **For:** leasing, regional, partnership. **Story:** C-001 near a campus with a large intern intake.

#### E8. Move-in and move-out days
- **Data:** arrival slots, keys and fobs issued, condition checks, queue time, issues found.
- **Charts:** arrivals by hour and day [PUNCHCARD*]; slot fill against staff [GRID]; issues found at move-in [PARETO]; arrivals completed against plan [FAN]; readiness by building [STATUS]
- **Do:** open arrival slots; move a booking; record a condition check; raise an issue to maintenance; plan the staffing for a day
- **Warn:** slot over capacity; unit not ready for a booked arrival
- **For:** property, facilities, COO.

### Batch B (V3): costs, capital, ownership and compliance

#### E9. Property tax and assessments
- **Data:** assessed value, rate, notices, appeal deadlines, stages, fees, outcomes, payment dates.
- **Charts:** tax per bed across properties [STRIP*]; assessed value three years [SLOPE]; appeal dates [TIMELINE]; budget to expected bill [WATERFALL]; value of outcomes under three assumptions [TORNADO*]
- **Do:** log a notice; decide to appeal; add evidence; record the result; update the accrual
- **Warn:** appeal window closing; assessment up more than the budget assumed
- **For:** finance, asset, legal. **Story:** W-001 reassessed sharply.

#### E10. Cash, reserves, escrows and rate hedges
- **Data:** balances by entity, weekly receipts and payments, reserve requirements and draws, rate caps and expiry.
- **Charts:** thirteen-week cash [FAN]; cash by entity [STACKED_AREA]; reserve against requirement [BULLET]; hedge and loan dates [TIMELINE]; interest under rate cases [TORNADO*]
- **Do:** request a reserve draw; approve a transfer between accounts (record only); start a hedge renewal; explain a weekly miss
- **Warn:** cash below the floor in the horizon; hedge expiring uncovered
- **For:** finance, asset. **Guard:** no bank connection and no payment instruction.

#### E11. Acquisitions and disposals
- **Data:** deal pipeline and stages, underwriting cases, diligence items, comparable sales, committee decisions.
- **Charts:** pipeline stages [FUNNEL]; price per bed against cap rate, sized by beds [BUBBLE*]; underwriting sensitivity [TORNADO*]; targets on a campus plan [SITEPLAN*]; target against portfolio profile [RADAR]
- **Do:** add a deal; advance a stage; assign diligence; submit to committee; record the vote; compare hold with sell
- **Warn:** diligence item overdue before a deadline; campus concentration above limit
- **For:** executive, asset, development, finance. **Guard:** its own grant, like projects.

#### E12. Management agreements and owner services
- **Data:** agreements, fee terms, service measures and deductions, onboarding tasks, owner requests.
- **Charts:** fees earned by agreement [TREEMAP]; service measures against threshold [BULLET]; fee bridge [WATERFALL]; onboarding progress [STATUS]; rank of service score by month [BUMP*]
- **Do:** record a service result; accept or contest a deduction; run an onboarding checklist; answer an owner request; open a renewal
- **Warn:** service measure near deduction; agreement notice date near
- **For:** COO, regional, investor reporting, legal.

#### E13. Weather, emergencies and business continuity
- **Data:** events and alerts, buildings affected, beds out of use, replacement values, deductibles, continuity plans and drills.
- **Charts:** exposure by site [SITEPLAN*]; hazard by property [HEATMAP]; insured value against deductible [BUBBLE*]; beds out of use over an event [AREA]; plan and drill currency [STATUS]
- **Do:** open an incident room checklist; mark buildings affected; relocate beds; open a claim; record a drill
- **Warn:** weather alert on a property with an overdue roof or drain item; plan out of date
- **For:** COO, facilities, legal, property. **Story:** S-003 storm and a water claim.

#### E14. Energy performance and sustainability
- **Data:** floor area, energy intensity, local performance limits, filing dates, waste and diversion.
- **Charts:** intensity against limit year by year [LINE]; properties against limit [DUMBBELL*]; many meters at once [HORIZON*]; waste by stream [DONUT]; reduction projects by saving and cost [BUBBLE*]
- **Do:** file a benchmark record; plan a reduction project; send it to capital; record verified savings
- **Warn:** over a limit that takes effect within two years; filing due
- **For:** asset, facilities, finance. **Guard:** limits are synthetic; penalty figures are estimates.

#### E15. Licences, permits, certifications and rule changes
- **Data:** rental licences, elevator and fire certificates, staff training coverage by role, a register of rule changes by place.
- **Charts:** expiry runway [TIMELINE]; training coverage by property and course [HEATMAP]; certificates by state [STACKED_BAR]; rule changes by effective month [CALENDAR]; coverage against 100% [WAFFLE*]
- **Do:** start a renewal; attach evidence; assign training; assess a rule change; sign off a property
- **Warn:** licence expiring; training coverage below floor; rule change unassessed near its date
- **For:** legal, property, regional. **Guard:** roles and counts, no named training records.

#### E16. Furniture, pests, water and mould
- **Data:** furniture by unit with age and condition, treatments, leak and moisture events.
- **Charts:** condition by building [STACK]; replacement spend by year [STACKED_BAR]; time from report to clear [BOXPLOT*]; repeat treatments by unit [ROOMBOARD*]; events by month and type [MULTIPLES]
- **Do:** order a replacement; schedule a treatment; hold a unit from assignment; confirm clearance
- **Warn:** repeat pest event in a unit; moisture event not cleared in time
- **For:** facilities, property, procurement.

### Batch C (V4): residents and buildings

#### E17. Fees and price disclosure
- **Data:** fee schedule by property, what each listing shows, waivers, disclosure rule by place.
- **Charts:** advertised rent to total monthly cost [WATERFALL]; fee income by type [PARETO]; listing checks by channel [GRID]; waiver rate across properties [STRIP*]; mandatory against optional [STACKED_BAR]
- **Do:** propose, approve and retire a fee; record a listing check; correct a listing; approve a waiver
- **Warn:** listing missing a mandatory fee; fee without an approved record
- **For:** leasing, marketing, legal, finance. **Story:** one channel shows base rent only.

#### E18. Resident requests and response
- **Data:** requests and messages by channel, topic code, first response and resolution times. No message text.
- **Charts:** when requests arrive [PUNCHCARD*]; response time spread [HISTOGRAM*]; open requests by topic [HBAR]; topic to outcome [SANKEY]; response within target [CONTROL]
- **Do:** claim; reassign; escalate; link to a work order; set an after-hours cover
- **Warn:** unanswered past target; a topic spiking
- **For:** property, regional, leasing.

#### E19. Community programmes
- **Data:** planned and held events, attendance counts, cost, community assistant hours.
- **Charts:** attendance against renewal by property [SCATTER]; events on the year [CALENDAR]; budget against spend [BULLET]; attendance by programme type [MULTIPLES]; property profile of programme mix [RADAR]
- **Do:** plan an event; approve a budget; record attendance; repeat or retire a programme
- **Warn:** no programme in a move-in month; spend without attendance
- **For:** property, regional, partnership. **Guard:** association is shown, cause is not claimed.

#### E20. Reputation and public reviews
- **Data:** synthetic ratings by channel and month, theme codes, response status.
- **Charts:** themes praised and criticised [DIVERGING*]; rating rank across properties [BUMP*]; rating against conversion [SCATTER]; two years of rating by theme [HEATMAP]; response time [HBAR]
- **Do:** assign a response; record it as sent; open a recovery plan; mark a theme resolved
- **Warn:** rating falling for three months; low reviews unanswered
- **For:** marketing, property, regional.

#### E21. Conduct and community standards
- **Data:** coded violations by building, notices, outcomes, repeat flags. No names, no narrative.
- **Charts:** types [PARETO]; building by week [HEATMAP]; notice to resolution flow [SANKEY]; quiet-hours events by hour [PUNCHCARD*]; repeat share over time [LINE]
- **Do:** log; send a notice record; set a follow-up date; close with an outcome code
- **Warn:** cluster in one building; follow-up overdue
- **For:** property, legal. **Guard:** restricted access; counts only above property level; no health or wellbeing data.

#### E22. Accommodation requests
- **Data:** request type, stage, dates, outcome code. No diagnosis, document or reason.
- **Charts:** days in each stage [BOXPLOT*]; open requests by stage [FUNNEL]; due dates [TIMELINE]; outcomes [DONUT]; volume by month [BAR]
- **Do:** acknowledge; request information; record a decision (second person); schedule the adjustment
- **Warn:** acknowledgement overdue; approved adjustment not done before move-in
- **For:** property, legal. **Guard:** the app tracks the process and never suggests an outcome.

#### E23. Internet and building technology
- **Data:** uptime by building, speed samples, device counts, tickets, provider credits.
- **Charts:** uptime day by day [UPTIME*]; all buildings' speed [HORIZON*]; speed against provider promise [DUMBBELL*]; tickets by cause [TREEMAP]; devices per bed growth [AREA]
- **Do:** open a provider ticket; claim a service credit; plan an upgrade; send a resident notice record
- **Warn:** uptime below the contract; speed complaints rising
- **For:** facilities, procurement, property.

#### E24. Access, keys and site security
- **Data:** door faults, lockouts, keys and fobs by status, lighting and camera faults, patrol coverage. No record of who went where.
- **Charts:** door and camera uptime [UPTIME*]; lockouts by hour [PUNCHCARD*]; fault locations on the site [SITEPLAN*]; keys unreturned [SLOPE]; patrol hours against plan [BULLET]
- **Do:** deactivate a fob record; charge a replacement; raise a fault; adjust patrol coverage
- **Warn:** fob not deactivated after move-out; entry door fault open
- **For:** property, facilities, legal.

## 5. New chart forms

Counted across sections 4 and 6, every existing kind and every new form has at least two new instances.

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

New point fields: size, group, quartiles and position. All are computed on the server.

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

## 7. What each role gains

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
| Data admin | Health of 24 more feeds | Rules for 49 new kinds |
| Legal and risk | Licences, rule changes, conduct, accommodations | Assess, approve, sign off |

No new personas are proposed. Seeding more than one property manager and regional manager (collaboration plan C0) would make these workflows walkable.

## 8. Phases

| Phase | Contents | Size |
|---|---|---|
| V0 | Review workbench; workflow record tables; the 16 forms with gallery samples; split `ReviewStore` by domain | L |
| V1 | Section 6 | M |
| V2 | E1 to E8, seed files 09 to 16 | XL |
| V3 | E9 to E16, seed files 17 to 24 | XL |
| V4 | E17 to E24, seed files 25 to 32 | XL |
| V5 | Section 3.3 | L |

A domain is done when it has: schema, seed with a story, a review entry with builder and loader, hand-calculated fixtures, rule kinds, OpenAPI and API reference, Home board widgets, a tool or a place in one, Winston page entry, data classification, persona introduction and demo script lines.

One database step per batch, additive only, each seed file skipping when already loaded. Within a batch, domains ship in listed order, so stopping early still leaves whole domains.

## 9. Risks

| Risk | Response |
|---|---|
| **Size.** This is likely more than twice the last expansion once workflows and forms are counted. | Batches stand alone. Stop after any one. |
| **Unverified base.** The last plan's status table still shows parts awaiting your run, and several phases have not been seen in a browser. | Clear that before V0. |
| **Breadth over depth.** 24 shallow screens would be worse than 8 good ones. | Each domain needs a story that ends in a decision, or it is cut. |
| **Sensitive data**, even synthetic: screening, conduct, accommodations, access. | Codes only, own permissions, update `docs/data-classification.md` before the schema. |
| **Legal sensitivity**: screening, matching, pricing, fees. | Visible rules, human decisions, no protected characteristics, no pooled non-public competitor data. |
| **Seed volume and load time**: uptime days, request times, bed assignments. | Aggregate to day or week; estimate rows per file before writing it. |
| **Navigation.** 32 reviews will not fit one list. | Group reviews into six areas with search; the role's own first. |
| **Chart overload.** | Four charts at most before the list; the rest behind "More views". |
| **Rule noise.** 49 new kinds. | Seeded off except one or two a domain. |

## 10. Open decisions

| # | Question | Recommendation |
|---|---|---|
| 1 | All three batches, or choose domains? | All, in batch order, with a look after batch A |
| 2 | This plan or the collaboration plan first? | Collaboration C0 and C1 first, or at least C0: more domains multiply the ownerless-item problem |
| 3 | Include conduct (E21) and accommodations (E22)? | Yes, process tracking only |
| 4 | Site plan with invented positions? | Yes, clearly labelled as a schematic |
| 5 | Photos or file uploads in field mode? | No; condition codes only |
| 6 | Should bulk actions include anything with money? | Requests yes, approvals no |

**Suggested start:** V0 then V1. Both are useful alone, need at most one small database step, and make every later domain cheaper.
