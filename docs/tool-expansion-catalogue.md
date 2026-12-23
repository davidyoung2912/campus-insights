# Tool expansion: full catalogue

Companion to `docs/tool-expansion-plan.md`, which holds the status table, framework, phases, risks and decisions. Read only the section for the phase in hand.

Key: **C** calculated on the server, **P** page tool in the browser. **→** is the existing form or screen the result opens. **†** confirm the data field before building. **‡** needs a new server read, endpoint or seed. Nothing here writes anything.

All data is what the page's own services already return unless marked. Existing tools are not repeated; extra places to list them are under "Reuse".

## TE1. Tools that follow the selection (all apps with rows or records)

Owner: everyone. One implementation each, lit on every page that reports rows or a subject.

- P **Row brief** — the selected row's columns, actions and link as text
- P **Row history** — stages, records and evidence of the row or record † (review rows have a detail endpoint)
- P **List summary** — count, total, oldest and largest of the rows shown under the current filter; says when the list is capped
- P **Ticked rows** — totals of the selection before a bulk action
- P **Chase list** — overdue rows grouped by owner or property, as message text
- P **Sort my day** — rows ordered by due date then priority, as a checklist to copy
- P **Draft a message** — fixed sentences from the selected record, editable, copy only
- P **Changed since I last looked** — rows new or moved, against this session's earlier report
- P **Meeting one-pager** — figures collected from several pages this session (extends `brief`)
- P **Question for the owner** — reference, figure, as-of and the question, ready to send
- C **Open items here** — exceptions, actions and findings for the property or record → New action
- C **Who do I ask** — duty holder, backup and absence cover
- C **Record brief** — facts, who answers and open items for a property, building, unit, lease, vendor, equipment, project, campus or deal
- C **This record's clock** — age, due date, days left or late, blockers
- P **Figure reporting** on every screen that does not use the KPI strip, so **Show the working**, **Can I quote this** and **Copy a briefing** work there (not a new tool; lights three up across the estate)

## TE2. Reviews: leasing, residents and market

Owner: Leasing manager, Property manager, Marketing (Insights). 

- **Index `/reviews`** (everyone): C **Where to look first** (overdue and waiting counts per readable review); C **My review queue** (rows that are mine or waiting approval)
- **Leads:** C **Reply cover by hour**; C **Lost-lead reasons** → ask follow-up; C **Signed beds per 100 inquiries** against the scope
- **Renewals:** C **Offer value and break-even vacancy** for the selected offer → propose price; P **Offer deadline ladder**; C **Acceptance needed** to recover beds at risk
- **Short stays:** C **Quote builder** for the enquiry → quote; C **Turn overlap** days and beds → flag turn
- **Screening:** C **Slowest check** by type; P **Document request wording** → request document
- **Lease changes:** C **Cost per empty week** → offer re-let; C **No-show window** by days to move-in; C **Waiver cost** → request waiver
- **Market:** C **Rent gap to surveys**; C **Deliveries by distance and year**; C **Project share of enrolment** → watch supply
- **Campaigns and residents:** C **Campaign cost per tour and lease** → budget move; C **Leads per event attendee**; C **Move-out reasons in rent**
- **Reputation:** C **Stars needed** for a rating; C **Reply workload**; P **Response skeleton** → assign response
- **Campus intelligence:** C **Beds touched by a rule change** → scenario; C **Event cover sheet** → plan cover; C **Deposit lag in beds** → marketing plan
- **Fees:** P **Listing fee disclosure** → correct listing; C **Effect of retiring a fee** → propose
- **Requests:** C **Reply cover by arrival hour** → set cover; C **Clear-down at N a day**; C **Topic against usual**
- **Programmes:** C **Cost per attendee** → retire; C **Gap-month filler** → plan event; C **Turnout beside renewal rate** (no cause claimed)
- **Move-in days:** C **Spare-slot finder** → move booking; C **Extra slots needed** → open slots
- **Room assignment:** C **Units needed for the unplaced**; C **Who fits this unit** → accept bed
- **Deposits:** C **Statement preview and days left** → build statement; C **Deduction mix**
- **Accommodations** (stage and date only): C **Due-date clock** → acknowledge; P **Workload by stage**
- **Conduct** (coded counts only): C **Building repeat rate** → follow-up; P **Follow-up week plan**
- **Opportunities:** P **Work plan** of the top unraised; C **Time to clear at N a week**; C **One property's findings sheet** (no cross-kind totals)
- **Benchmarks:** C **Gap to median or top quartile** → what-if; C **Why the rank moved** (top and bottom of the ratio); C **Peer pick**

## TE3. Reviews: money, buildings, people and risk

Owner: Finance, Asset manager, Procurement, Facilities, COO, Legal and risk.

- **Revenue assurance:** C **Lease month-by-month bridge** → back-bill; C **Write off or back-bill** side by side; P **Missing cover by move-in date**
- **Payments:** C **Instalments around the aid date** → propose plan; C **Autopay target effect** → start drive; C **Processing cost by method**
- **Add-ons:** C **Money waiting to be billed** → bill item; C **Waiting list against stock** → give space
- **Contracts:** C **Who approves this purchase** → request purchase; C **Duplicate invoice check**; C **Category budget after a purchase**; C **Value per bed against median** → renewal
- **Capital and debt:** C **Payback ranking** → rank request; C **Contingency burn against completion** → change order; C **Loan maturity ladder**
- **Budget and close:** C **Budget driver trial** → submit budget; C **Variance per bed** → explain variance
- **Property tax:** C **Accrual gap** → update accrual; C **Past appeal success applied** → propose appeal; P **Filing countdown**
- **Cash and hedges:** C **Transfer finder** → propose transfer; C **Reserve draw room** → request draw; C **Unhedged rate rise cost** → start hedge
- **Deals:** C **Deal against comparable sales** → committee; C **Diligence readiness by decide-by date**
- **Agreements:** C **Notice date and yearly fee at stake** → open renewal; C **Margin needed to pass a measure**
- **Openings:** C **Punch burn-down**; C **Critical item float** → declare risk; C **Fallback cost of late units** → propose fallback
- **Stores and warranties:** C **Order quantity and transfer source** → reorder or transfer; C **Turn kit shortfall** → turn order; C **Unclaimed warranty sheet** → claim; C **Bulk-buy saving** → propose
- **Utilities:** C **Price, occupancy and use bridge** → investigation; C **Overage split per account** → propose billing; C **Tariff change trial**
- **Energy:** C **Project payback with penalty avoided** → send to capital; C **Intensity cut needed** → plan reduction
- **Condition:** C **Repeat units** → hold unit; C **Treatment days at N visits a day**; C **Building order** → order replacement
- **Network:** C **Credit owed by provider** → claim credit; C **Days to recover uptime target**; P **Resident notice draft** → send notice
- **Access and security:** C **Unreturned key charges** → charge; C **Patrol hours short** → adjust patrol; P **Door fault ageing**
- **Staffing:** C **Coverage if N vacancies fill** → requisition; C **Work items per person after a hire** (role totals, never a named ranking); C **Payroll effect** †
- **Risk:** P **Score after a mitigation** → review risk; C **Claims against premium by property** → renew policy
- **Emergencies:** C **Relocation capacity** → relocate beds ‡; C **Drill and plan calendar** → record drill
- **Licences:** C **People to train for the floor** → assign training; C **Sign-off readiness** → sign off
- **Shared services:** C **Hours freed by a central move** → move central; C **Queue rebalance trial**; C **Hit rate at a new target** → set target
- **Controls:** C **Sample size and pass threshold** (a stated, untuned rule) → run test; C **Test plan for the untested**

## TE4. Insights: home, performance, property, finance, asset, development

Owner: Executive, COO, Regional, Property, Leasing, Finance, Asset, Development.

- **Home:** P **Dated items from my cards**; C **My exceptions and actions roll-up** by property and age
- **Alerts and search:** P **Alert triage order**; P **Copy day plan**; P **Send two results to Compare**
- **KPI page** (new context: metric): C **Gap to yardstick** by property → action; C **What would move it** (change top or bottom); P **Trend check** (runs, best, worst)
- **Performance:** C **Beds each property needs** to reach the scope average; C **Renewal target** → renewal desk
- **Property:** C **Funnel stage leak**; C **Offline bed cost** → note; C **Availability runway by floor plan** → pricing
- **Property structure:** P **Capacity reconcile**; C **Target sanity check** → target form; P **Expiring document records**
- **Finance:** C **Run-rate year end**; C **Last closed month in brief**
- **Finance property:** C **Account what-if**; C **Per bed against portfolio**
- **Why NOI:** P **Explain this branch**; C **Recover a share of the gap** → action
- **Asset:** C **Watchlist distance**; C **Payback on an improvement**
- **Development:** C **Schedule slip and next gate**; P **Gate evidence checklist**; C **Underwriting variance with a typed change**
- **Analysis:** C **Past-error band on the baseline** → save scenario; C **Saved scenarios side by side**
- **Cross-page:** C **What changed between two as-of dates** † (only services that honour `asOfDate`)

## TE5. Insights: operations, commercial, residents, partners, legal, data

Owner: Facilities, Property, Procurement, Marketing, Finance, University partnership, Investor reporting, Legal, Data admin.

- **Facilities:** C **SLA recovery rate**; C **Move work to the median vendor**
- **Maintenance:** P **Triage order** → triage dialog; C **Preventive catch-up**; C **Replacement plan under a yearly cap**
- **Turns:** C **Daily target by stage**; C **Split open units across vendors** → set vendor; P **At-risk call list**
- **Crew review** (no tool today): C **Vendor quality sheet**; C **Review queue age and pace**
- **Procurement:** C **Spend concentration**
- **Where time goes:** C **Days saved by one faster step** → action
- **Pricing:** C **Whole-plan revenue mix** → propose; C **Concession burn and cap date** → end concession
- **Marketing:** C **Spend for N leases by channel**
- **Collections:** C **Chase list for N calls a day** → work dialog; C **Next month's buckets at recent roll rates** (a projection, not a promise)
- **Resident communications:** C **Acknowledgements to chase**; P **Send date from the template's due days**
- **Partnerships** (subject: agreement): C **Agreement brief**; C **Delivery needed per commitment**
- **Investor:** C **DPI and unfunded trend with a question draft** → send question
- **Legal:** P **Owner load by month**
- **Data health:** C **Next freshness breaches and certification blockers**; C **Recovery order by screens affected**

## TE6. Insights: engines, explorers and Winston-adjacent pages

Owner: the page's persona.

- **Planners:** P **Plan tally** of ticked and unmet lines
- **Automations:** C **Threshold finder** (repeats the dry run) → compose; C **Current matches for a draft rule** ‡
- **Predictions:** C **Range from the miss record**
- **Season:** C **Seeded against simulated by lever**; C **Cost of chosen levers** †
- **Value record:** P **Quarter summary** (measured, estimated, unknown kept apart); C **Found but not acted on** → action
- **DataScope:** P **Show the method**; P **Arrangement in words**; C **Does it tie out** → note; P **Small-group reading** (why a cell is hidden); P **Pivot reading** (largest, smallest, share of total)
- **Record page:** equipment, vendor and deal records open **repair-replace**, **vendor-sheet** and **deal-price** already filled
- **Finding:** C **Distance from threshold**; C **Days open and who was told** → hand over

## TE7. Work

Owner: Insights staff who do the work (every persona with `PORTFOLIO.READ`). Each `/work` tab becomes its own page key.

- **Inbox:** C **Clear my queue**; P **Plan my week**; C **What my absence would leave open** → add cover
- **Cases:** C **Case ageing by stage**; C **Stake at risk** (per currency)
- **Case:** C **Days in each stage**; C **Case summary** → decision request
- **Actions:** C **Will these finish** (against recent completion rate); C **Open load by owner and due week** † (own team only, see decision 6); P **Overdue chase**
- **Action:** C **Did it work yet** → outcome; C **What slips if the date moves**; C **Status update draft** → comment
- **Exceptions:** C **Exposure ranking**; C **Repeat finder** → case; C **Nobody owns these**
- **Exception:** C **Days waiting and exposure since**; C **Similar before and what worked** → action
- **Places and threads:** C **Place brief**; C **Quiet places**; P **Thread to action** → new action
- **Announcements:** C **Confirmation gap** → remind; C **Notice lead time**; P **Unanswered questions**
- **Incidents** (never dispatch): C **Report clock and overdue tasks**; C **Handover summary**; C **Unfilled roles**
- **Resident notices:** C **Who is not yet covered** → draft; P **Plain reading check**
- **The day:** C **Arrivals left against cover**; C **Carry over** → day book entry; P **Shift brief**
- **Field checks:** C **Units not checked in N days** → record check; C **Repeat findings** → action
- **Ahead:** C **Crunch weeks**; C **Working days to each date**; P **Knock-on to action**
- **Cycles:** C **Will it finish**; C **Slow steps against last time**; C **Back-plan from a start date**
- **Commentary:** C **Variance facts per slot** → what happened; C **What is missing**; C **Did last period's plan show up** 
- **Decisions:** C **Weighted options** (typed weights, stored figures); C **Votes in and days left** → remind; C **Calibration for this kind**; P **Minute draft**
- **Shared outside:** C **Reply clock**; C **Changed since shared** ‡
- **Handovers:** C **Weight per receiver and due in 30 days**
- **How we do this:** C **Review due** → edit; C **Duties with no note** → new note
- **Roll-outs:** C **Finish forecast**; P **Late property chase**
- **Approvals:** C **Oldest and soonest needed** †

## TE8. Me, governance and platform

Owner: the signed-in person; Data administrator for Mycroft and Winston.

- **Meetings:** P **Agenda timer**; C **Carried topics**; C **Pre-read**
- **Access:** C **Reviews per week to finish**; C **Delegations expiring**
- **Governance:** C **Certification runway**; C **Freshness headroom**; reuse **blast**
- **Responsibilities:** C **Coverage gaps and concentration** → set duty; C **If someone is away** → cover or handover
- **Notices and cover:** P **When would I hear**; C **Deadlines inside an absence**
- **Slack (simulated):** C **Delivery failures by cause** → replay; C **Shares expiring or waiting**
- **Reports and exports:** P **Next runs and expiring downloads**; C **Recipient problems**; C **Row count before export** ‡
- **Snapshots:** C **Compare two snapshots**
- **Team, weekly, following:** C **What changed since** ; P **Weekly note draft**
- **Decision register:** C **Decisions with no or late action** → action
- **Glossary:** P **Ratio of sums checker**
- **Compare and packs:** P **Gap to best**; P **Can I send this** (freshness across every section)
- **Mycroft:** C **Backlog and hours to clear**; C **Failure triage** → replay; C **Noisy rules**; C **Threshold what-if on recorded findings** (not a backtest); P **Changed from default**; P **Simulator watch list**; P **Shift digest**
- **Winston admin:** C **Time saved at a typed rate**; C **Low-acceptance proposals**

## TA1. Campus Living: residents

Owner: Resident (Campus Living). Routes `/living/<stage>/<tab>`.

- **Home and updates:** C **My week** (dues, bookings, events, guests); C **My key dates**; C **Do this first**; P **Copy this notice** → report a problem
- **Readiness and arrival:** C **What blocks ready, per day left**; C **Leave-by planner**; P **Arrival sheet**; P **Unclaimed packing items** → claim
- **Inspection and settle-in:** C **Coverage check** (areas, notes, photos); C **Who to contact now**
- **Pay:** C **Due by a date**; P **Explain this charge**; C **Month-by-month budget**
- **Fix:** C **Category and urgency suggestion** → report form (safety words point to a person); C **Visit window, age and what I can still do** → note or reopen; P **Repair summary**
- **Building:** C **Collect-by days**; C **Guest allowance for a date** → guest form; C **Find a free amenity time** → book or waitlist
- **Community:** C **Clash check**; C **Calendar file** (server-built); C **Where we differ** → propose; C **My chores ahead**; C **Split preview** → add bill; P **Settle-up message**; C **Post check** → post
- **Renewal:** C **Stay or go costs**; C **Compare my options**; P **Who has not answered** (no answers shown)
- **Move-out:** C **Deposit at risk** (not the final charge); C **Find a slot** → book; P **Deduction against move-in record** → dispute; P **Wrap-up sheet**
- **Privacy and family:** C **Who can see what, until when** → change or revoke; P **Record finder**; C **Quiet-hours check** → preferences
- **Anywhere:** C **Can I still change this** (rule and deadline for the selected booking, RSVP, guest or bill); P **Copy this page** (never pass or check-in codes, or roommate details); P **Who and which page** for a question

## TA2. Campus Living: team and roommates

Owner: Front desk, Community assistant, Community manager (Living); Roommate.

- **Desk:** C **Shift priorities**; C **Overdue shelf list** (no names when copied); C **Guest rule check**; C **No-show release**; C **Route this question**; P **Outage script**; C **Callback windows**; C **Handoff draft** → handoff form
- **Assistant:** C **My hours and rest gaps** → shift request; C **Next duty and escalation text**; C **Event readiness and turnout**; P **Announcement check**; C **Repeat inspection failures** → concern; C **Where a concern goes**; C **Training expiry and offboarding**; C **Handoff draft**
- **Manager:** C **Directory reviews due**; C **Calendar and comms clashes** → add event; C **Touchpoint preview**; C **Closure impact** (counts) → closure form; C **Recovery ageing** → reply; C **Pattern compare** → action handoff; C **Pulse response** with small-group warning; C **Duty load**; P **"You said, we did" draft**; P **Measure working**
- **Shared staff pages:** P **Open items briefing**; P **Unconfirmed announcements**; C **Notice audience check** ‡
- **Roommate:** C **Task load** (private ones left out) → add task; C **Shared calendar**; C **Arrival overlap**; C **Areas not yet recorded** → observation; P **Copy the guide**; C **What leaving removes** → leave

## TA3. Campus Family

Owner: Guarantor, Payer, Supporter, Delegate, Emergency contact (Family).

- **Money:** C **Due by a date** → pay; C **Which charges this amount covers**; C **Autopay limit and authority check** → autopay; C **Year paid summary**; P **Payment reference finder** → payment help; P **Authority runway**; P **Dispute draft**
- **Documents:** C **Do-by planner** in working days; C **Insurance cover against lease dates** → proof form; P **What changed in the obligation** → help; C **Guaranty limit beside charges** ‡ (says it is not a statement of liability); P **Receipt pack**
- **Move-in:** C **Leave-by planner**; P **Still to do**; P **New notices since a date**
- **Supporter:** C **Countdown to tasks and access end**; P **Packing and trip list**; P **Who handles this** → case; P **Before my access ends**
- **Delegate:** P **Arrival timeline**; C **Delay check** → delay report; P **Pickup card** in large text; P **Handover note**
- **Anywhere:** P **My dates**; P **What can I see and until when**; P **Question builder** → the persona's existing form; P **Notification summary**

## TA4. Campus Leasing: visitor to lease

Owner: Visitor, Verified prospect, Applicant, Co-applicant, Guarantor, Supporter (Leasing).

- **Search, plans and compare:** C **Lease cost estimate** (the supporter rule, for everyone); C **Total cost of up to three plans**; C **Roommate split**; C **Plans within a budget** → shortlist; C **Short or summer lease compare**; P **Walk and transit ranking**; P **Must-have matcher**; P **Figure dates** → ask; P **Question sheet** → ask a person; P **What a supporter will see** → share
- **Tour:** P **Slot finder** → book; P **Tour day sheet** → tour notes
- **Application:** P **My next step**; P **Document gaps** → submit; P **Waiting on whom**; C **Move-in money timeline** → fee handoff; P **Party progress and nudge** → invitation; P **Terms glossary**; P **Status summary**
- **Supporter:** C **Family budget split**; C **Once-only against monthly**; P **Trip planner**; P **Callback draft** → callback

## TA5. Campus Leasing: team

Owner: Consultant, Tour coordinator, Leasing manager, Marketing manager (Leasing). The Leasing persona does this work; renewals stay with Insights.

- **Desk:** C **Response clock** → log contact; P **Lead call brief**; P **Channel and consent check**; C **Price answer card** → share card; C **Open alternatives when full**; C **Next-step dates** → next step; P **Possible duplicate side by side**; C **My week**
- **Tour day:** P **Run sheet by host**; C **Capacity and host load** → walk-in or move; C **Route timer**; P **Talking points** with live checks flagged; C **Closeout blockers**; C **Credentials ending soon**; P **No-show rebook list**
- **Manager:** C **Funnel back-solver from the property's rates**; C **Conversion by response band** ‡ (descriptive); C **Tour capacity needed** → recovery plan; C **Offer and concession guardrail check**; C **Target gap** → plan form; P **Overdue milestones and checks**; C **Property against peers** → plan
- **Marketing:** C **Spend pacing**; C **Cost per lead, tour and application**; C **Budget move what-if**; C **Experiment sample check**; P **Tracking link builder** †; C **Calendar clashes**; P **Listing fix list** → content draft; P **Copy checker**; C **Audience reach after consent and limits** → send

## TA6. Campus Crew

Owner: Dispatcher, Technician, Company admin (Crew).

- **Home and Me:** C **My day**; P **Run sheet**; C **Am I clear to work**; C **What needs me**
- **Jobs:** C **Answer-by radar** → accept or decline; C **Window clashes** → assign; C **Who can take this job** → assign; C **Can we accept this on the job date**; C **Week load**; P **Question check** → ask; P **Waiting on whom**; P **Declines by reason**
- **On site:** P **Ready to hand over**; C **Labour since arrival**; P **Visit summary**; P **Which exception**; P **Sent-back fix list** (reachable from the field dialog, see decision 5)
- **Turn batches:** C **Can we make move-in** (capacity, not a promise); C **Next floor to plan** → plan a batch; C **Lead capacity finder**; C **Split a floor**; P **Waiting units**
- **Schedule:** P **Walk order**; C **Rework patterns**; P **End-of-shift note**; C **Move-in risk list**
- **Compliance:** C **Renewal planner** (what lapses and what it blocks); P **What blocks new work**; C **Trade and property coverage gaps**; P **Show the working** for the 7 measures; C **What-if rework** (sample size shown)
- **Invoices:** C **Approved work ready to bill** (hours and materials; amounts ‡)
- **Explore:** P **Copy this answer**; P **Can I quote this**

## TA7. Campus Connect

Owner: Partner director, Partner facilities lead (Connect). Suppression floor of 5 holds in every tool; no tool subtracts its way to a hidden count.

- **Summary and scorecard:** P **Show the working**; C **Which figure can I quote**; C **Change since the last pack** → room comment; C **Briefing**; C **My access and end date**
- **Obligations:** C **Due radar** → evidence form; C **Evidence gaps and waiting days**; P **Check a reference code** → evidence form; P **Fix a returned submission**; C **Whose move**; P **Copy the calendar**; C **Governance agenda**
- **Reports and room** (loaded on request, reading is audited): C **Compare two packs**; P **Comment limit helper** → comment; C **Accepted evidence index**
- **Projects and decisions:** C **Milestone slip** ‡; C **Decision finder** ‡
- **Explore:** P **Copy this answer**; P **Why is this hidden**; P **Which agreement is behind this**

## TA8. The five proposed apps and the preview personas

These have words only: no records, accounts or endpoints. Every tool works on what the person types, keeps nothing and says so. Business ratios wait for decision 2 (marked **$**).

- **All five:** C **Business days and due date** (the term clock's arithmetic); P **Checklist runner** from the page's own list; P **Draft builder** (message, question, note); P **Expiry radar** from typed dates; P **Weighted options**; P **What my role can open**; P **Who handles this**
- **Capital** (Investor, JV, Lender, Relations, Investment manager, Accounting, Committee): P **Reporting calendar**; P **Pack readiness**; P **Actual, forecast or scenario check**; C **Commitment position $**; C **Covenant distance $**; C **Rate and cap-rate sensitivity $**; P **Status sorter** (never "breach" from missing inputs); P **Grant expiry planner**
- **Projects** (Sponsor, Manager, Owner's rep, Architect, Contractor, Trade, Inspector, Contract admin, Controls, Operations): P **Gate evidence checklist**; P **RFI, change and daily-report drafters**; C **Review dates and workdays**; C **Slip and recovery rate**; C **Forecast final cost and retainage $**; P **Approver from thresholds**; C **Change cost and days $**; P **Deficiency note and self-check**; P **Handover acceptance list**; C **Warranty end dates**
- **Talent** (never ranks or scores a person): C **30/60/90 and preboarding plan**; C **Certification renew-by**; C **Study time**; P **Shadowing and observation sheets**; C **Coverage gap on typed hours $**; C **Season peak countdown**; P **Goal and coaching prep**; C **Small-group check**
- **Marketplace:** C **Quote compare $**; C **Split with roommates $**; P **Box and storage estimate** (untuned); C **Cancellation deadline**; C **Refund estimate $**; P **Listing disclosure check and preview**; P **Delay and completion drafters**; C **Rates and settlement check $**
- **Safety** (never emergency dispatch; the emergency line on every tool): P **My emergency card**; P **Room hazard self-check**; P **Fact organiser** (says nothing is sent); P **Verified-message template**; C **Plan and contact review dates**; P **Drill planner**; P **Redaction and timeline checklists**; C **Make-safe due date**; C **Small-group suppression**
- **Crew and Connect preview personas:** `calc`, `dates` and the shared tools above only

## Cross-app and reuse

- **Term clock with my own dates** for every app: lease, stage, batch, agreement and project dates
- **Deadline radar, more sources:** targets, document records, gates, resident items, actions, cycle steps, decisions, certifications, commentary; each read with its own permission
- **Reuse on more pages:** `compare` (benchmarks, Me compare), `funnel-back` (leads), `renewal-offer` (Performance), `repair-replace` (record page, condition), `overtime-hire` (staffing, Talent when it has data), `headroom` (capital review project rows), `whatif` (performance), `visit` (region rows), `monthly-cost` (Leasing)
- **Use this row** starts every existing tool that has a picker (vendor, contract, loan, meter, equipment, account, project, vehicle, position, campus, plan) from the selected row
