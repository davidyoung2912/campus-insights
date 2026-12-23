import type { Point, Stat } from './content'
import type { Beat } from './sections'

/**
 * The words for the newer parts of the product: the operating pages and reviews, the tools and charts, Winston's reach and working together. Same rule as content.ts:
 * describe only what is built. Counts quoted here are checked against the code by gates/about.test.ts.
 */

/* ---------- Overview ---------- */

export const PROOF: readonly Stat[] = [
  { value: '335', label: 'tools beside the page' },
  { value: '42', label: 'working reviews' },
  { value: '60', label: 'kinds of warning rule' },
  { value: '20', label: 'steps Winston can prepare' },
  { value: '55', label: 'chart views' },
]

export interface Door { to: string; title: string; text: string }

export const NEW_DOORS: readonly Door[] = [
  { to: '/about/story', title: 'Follow one problem to the end', text: 'A property falls behind. Seven steps from the warning to the result.' },
  { to: '/about/product', title: 'Work the business, not just watch it', text: 'Set a rate, chase a balance, move a unit turn along, approve a purchase. Reviews and four operating pages.' },
  { to: '/about/tools', title: 'Tools that read the page', text: 'Sixty instruments that start from what is on screen and show their working.' },
  { to: '/about/assistant', title: 'Winston on every page', text: 'Explains a figure, walks you through a screen and prepares the next step for you to confirm.' },
  { to: '/about/together', title: 'Work that moves between people', text: 'Hand-offs, approvals, meeting mode, decisions and snapshots, all tied to the records they are about.' },
  { to: '/about/value', title: 'What is it worth to you?', text: 'Put your own beds and rent in and see the arithmetic.' },
]

export const LOOP: readonly Beat[] = [
  { title: 'See it', text: 'A figure with its basis and freshness, ranked so the worst comes first.' },
  { title: 'Understand it', text: 'Open the working, switch the chart, or ask Winston why.' },
  { title: 'Act on it', text: 'Raise an action, propose a rate, open an investigation, request a purchase.' },
  { title: 'Get it agreed', text: 'Money and policy decisions wait for a second person in one approvals inbox.' },
  { title: 'Follow it through', text: 'Name a measure and see how it stood 30 and 90 days later, shown as a change observed, not proof of cause.' },
]

/* ---------- Operations ---------- */

export interface Spotlight { id: string; kicker: string; title: string; text: string; items: readonly string[] }

export const SPOTLIGHTS: readonly Spotlight[] = [
  { id: 'pricing', kicker: 'Pricing', title: 'Set the rate with the evidence in view', text: 'Rates by floor plan against surveyed rents and the speed of signing.', items: [
    'A sell-out date projected by a stated rule, and no projection when the pace cannot support one',
    'Propose a rate change; someone else approves it',
    'Run concessions with a bed cap, and be warned when one goes over',
  ] },
  { id: 'collections', kicker: 'Resident collections', title: 'Chase the balance, keep the dignity', text: 'Accounts are codes and unit numbers. Never names.', items: [
    'Ageing, how balances move between buckets, and a collection curve by billing month',
    'A worklist with promises to pay, and a warning when one is broken',
    'A write-off is asked for by one person and decided by another',
  ] },
  { id: 'turns', kicker: 'Turn season', title: 'Know which units will miss move-in', text: 'Late and at-risk units come first, not last.', items: [
    'A turn board by stage, a ready curve toward move-in and a building stack plan',
    'Move a unit on, record a failed inspection, raise a damage charge',
    'Warnings for stuck stages and high inspection failure',
  ] },
  { id: 'maintenance', kicker: 'Maintenance', title: 'Fix the cause, not the same call again', text: 'Triage today’s work and plan for what is ageing.', items: [
    'A triage queue with priority, vendor and status',
    'Preventive visits, repeat failures and an equipment watch list',
    'A replacement plan, and a failing asset turned into a capital request',
  ] },
  { id: 'depth', kicker: 'Depth', title: 'Look behind a figure, and plan the next step', text: 'Record pages, a tree for why NOI moved, planners that propose and a record of what findings came to.',
    items: ['A page for a building, unit, lease, vendor and more, with search and conversation', 'Planners that say what they could not satisfy and apply nothing by themselves', 'Days by step and team, never by person', 'Measured, estimated and not known value, kept apart'] },
  { id: 'try', kicker: 'Try it', title: 'Rehearse a decision before making it', text: 'A simulated season that answers your choices and resets, figures on each option of a decision, predictions that show their record and automations that only draft.',
    items: ['A season that changes leasing week by week, then puts the data back', 'Decisions reviewed later against what was expected', 'A prediction withheld when its record is poor', 'Automations a second person switches on'] },
]

export interface ReviewCard { code: string; icon: Point['icon']; title: string; see: string; act: readonly string[] }

export const REVIEW_CARDS: readonly ReviewCard[] = [
  { code: 'opportunities', icon: 'finance', title: 'Opportunity board', see: 'Findings with money from the other reviews in one ranked list: owed once, missed each month, estimated savings and money at risk, each with its basis. No total is taken across kinds.', act: ['Read the largest findings first', 'See what already has a record raised', 'Open the review that owns a finding'] },
  { code: 'benchmarks', icon: 'chart', title: 'Benchmarks', see: 'Physical occupancy, leased occupancy or NOI margin for every property: a strip, rank month by month, regions side by side and the year before.', act: ['Pick a measure', 'See where a property stands', 'Compare with a year earlier'] },
  { code: 'leads', icon: 'marketing', title: 'Lead desk', see: 'Inquiries, how fast they are answered, what is waiting and why leads are lost.', act: ['Ask a property for follow-up', 'See who has waited longest', 'Mark a follow-up done'] },
  { code: 'renewals', icon: 'users', title: 'Renewal desk', see: 'Every expiring lease, its offer, the answer and the beds at risk.', act: ['Send an offer record', 'Propose another price for a second person', 'Release a declined bed'] },
  { code: 'assurance', icon: 'finance', title: 'Revenue assurance', see: 'Each lease against what was billed, its concession and its cover.', act: ['Ask to back-bill or write off, with approval', 'End a concession that ran on', 'Record a cover certificate'] },
  { code: 'screening', icon: 'shield', title: 'Screening and guarantors', see: 'Checks on applications as codes: what is open, slow or flagged. Nobody is scored.', act: ['Ask for a document and record a result', 'Escalate a suspect document', 'Ask for a guarantor exception, approved by someone else'] },
  { code: 'changes', icon: 'users', title: 'Lease changes', see: 'Signed leases that fall through or move, what was recovered and who has not confirmed.', act: ['Confirm an arrival or record a cancellation', 'Offer a re-let or reopen the bed', 'Ask for a fee waiver, approved by someone else'] },
  { code: 'assignments', icon: 'users', title: 'Room assignment', see: 'Who has no bed yet, part-filled units and requests to move.', act: ['Accept a proposed bed', 'Hold a unit', 'Approve a room change'] },
  { code: 'deposits', icon: 'finance', title: 'Security deposits', see: 'Deposits after move-out: deadlines, deductions, late returns and disputes.', act: ['Build a statement, approved by someone else', 'Record the refund', 'Open and resolve a dispute'] },
  { code: 'payments', icon: 'finance', title: 'Payments and cash timing', see: 'How rent is paid, what comes back, autopay take-up and cash around aid days.', act: ['Start an autopay drive', 'Apply or waive a returned-payment fee', 'Set a plan around an aid day, approved by someone else'] },
  { code: 'addons', icon: 'finance', title: 'Add-on revenue', see: 'Parking, pets, furniture and storage: held, unbilled and waited for.', act: ['Send an unbilled item for billing', 'Give a space to someone waiting', 'Propose a price, approved by someone else'] },
  { code: 'shortstays', icon: 'users', title: 'Summer and short stays', see: 'Summer, intern and conference enquiries, held blocks and turn conflicts.', act: ['Log and quote an enquiry', 'Ask to approve a group block', 'Flag a conflict with the turn'] },
  { code: 'movedays', icon: 'users', title: 'Move-in days', see: 'Arrival slots, queues, faults and readiness for move-in.', act: ['Open slots and plan staffing', 'Move a booking or record a condition check', 'Raise a fault to maintenance'] },
  { code: 'contracts', icon: 'finance', title: 'Contracts and purchasing', see: 'Spend against budget, contracts ending and invoices to check.', act: ['Request and approve a purchase', 'Start a renewal or tender', 'Catch an invoice billed twice'] },
  { code: 'utilities', icon: 'data', title: 'Utilities', see: 'Consumption against an expected band, weather and last year.', act: ['Open an investigation', 'Record the fix and expected saving', 'Approve overage billing'] },
  { code: 'market', icon: 'chart', title: 'Market and demand', see: 'Enrolment, new supply and beds per student by campus.', act: ['Log a rent survey', 'Watch new supply', 'Feed an assumption into a forecast scenario'] },
  { code: 'experience', icon: 'marketing', title: 'Campaigns and residents', see: 'Campaign results, survey scores and why residents leave.', act: ['Plan, launch or pause a campaign', 'Move budget, with approval', 'Start a recovery plan'] },
  { code: 'capital', icon: 'asset', title: 'Capital and debt', see: 'Requests, change orders, contingency and loan covenants.', act: ['Submit, rank and approve capital', 'Decide a change order or draw', 'Sign a covenant certificate'] },
  { code: 'close', icon: 'badge', title: 'Budget and close', see: 'Month close, variances to explain and next year’s budget.', act: ['Complete close tasks', 'Explain a variance', 'Submit, review and approve a budget, three people'] },
  { code: 'tax', icon: 'finance', title: 'Property tax', see: 'Each assessment, the bill that follows, the budget gap and the appeal window.', act: ['Log a notice', 'Propose an appeal for a second person', 'Update the accrual'] },
  { code: 'cash', icon: 'finance', title: 'Cash and reserves', see: 'Cash by entity, the weeks ahead, reserves against requirement and rate cover.', act: ['Request a reserve draw', 'Record a transfer for a second person', 'Start a hedge renewal'] },
  { code: 'deals', icon: 'asset', title: 'Acquisitions and disposals', see: 'Each target and disposal, its price per bed, what other assumptions do to it and what is unchecked.', act: ['Add a deal and advance its stage', 'Assign diligence', 'Submit to the committee for a second person'] },
  { code: 'agreements', icon: 'reports', title: 'Management agreements', see: 'What each agreement earns, the measures that cost money when missed, onboarding and owner requests.', act: ['Accept or contest a deduction', 'Answer an owner request', 'Open a renewal'] },
  { code: 'emergencies', icon: 'shield', title: 'Emergencies and continuity', see: 'What each site is exposed to, what an event took out of use and whether plans and drills are current.', act: ['Open an incident checklist', 'Mark buildings affected and relocate beds', 'Record a drill'] },
  { code: 'energy', icon: 'facilities', title: 'Energy and sustainability', see: 'Energy a square foot against each local limit, filings due, waste and projects.', act: ['Plan a reduction project', 'Send it to capital', 'Record a filing or a verified saving'] },
  { code: 'licences', icon: 'lock', title: 'Licences and rules', see: 'What expires next, training coverage by role and rule changes not yet assessed.', act: ['Start a renewal', 'Assign training', 'Assess a rule change and sign off a property'] },
  { code: 'condition', icon: 'facilities', title: 'Furniture, pests and water', see: 'Furniture by unit, pest, leak and mould reports, what keeps coming back and what is late.', act: ['Order a replacement', 'Schedule a treatment or hold a unit', 'Confirm clearance'] },
  { code: 'fees', icon: 'finance', title: 'Fees and price disclosure', see: 'Advertised rent against total monthly cost, fee income, listings that leave a mandatory fee out and waivers.', act: ['Propose or retire a fee', 'Record a listing check', 'Approve a waiver'] },
  { code: 'requests', icon: 'users', title: 'Resident requests and response', see: 'When requests arrive, how long a first reply takes, what is open by topic and whether replies are inside target.', act: ['Claim or reassign a request', 'Escalate or link it to a work order', 'Set after-hours cover'] },
  { code: 'programmes', icon: 'users', title: 'Community programmes', see: 'Events on the year, attendance by type, budget against spend and attendance beside renewal, which is an association only.', act: ['Plan an event and approve its budget', 'Record attendance', 'Repeat or retire a programme'] },
  { code: 'reputation', icon: 'marketing', title: 'Reputation and public reviews', see: 'Themes praised and criticised, rating rank over time, rating beside conversion and low reviews waiting for a reply.', act: ['Assign a response and record it sent', 'Open a recovery plan', 'Mark a theme resolved'] },
  { code: 'conduct', icon: 'lock', title: 'Conduct and community standards', see: 'Violation types, clusters by building, notice to outcome and quiet-hours timing. Counts only above one property, and no names.', act: ['Log a concern code', 'Record a notice and a follow-up date', 'Close with an outcome code'] },
  { code: 'accommodations', icon: 'lock', title: 'Accommodation requests', see: 'Open requests by stage, days in each stage and due dates. It tracks the process and never suggests an outcome.', act: ['Acknowledge and ask for information', 'Record a decision for a second person', 'Schedule the adjustment'] },
  { code: 'network', icon: 'facilities', title: 'Internet and building technology', see: 'Uptime day by day, speed against the provider promise, tickets by cause and devices a bed.', act: ['Open a provider ticket', 'Claim a service credit', 'Plan an upgrade'] },
  { code: 'access', icon: 'key', title: 'Access, keys and site security', see: 'Door and camera uptime, when lockouts happen, where faults are on a plain site plan, keys not returned and patrol hours.', act: ['Deactivate a fob record', 'Raise a fault', 'Adjust patrol cover'] },
  { code: 'sharedservices', icon: 'flow', title: 'Head office and shared services', see: 'Work volume by type and place, where work travels, time per step, cost to serve a bed and queues by team. Teams, never people.', act: ['Move a task type to a central team', 'Set a service target', 'Trial a change on some properties'] },
  { code: 'controls', icon: 'badge', title: 'Controls and internal audit', see: 'Control results by property, findings by age and risk, opened against closed and remediation dates.', act: ['Run a test and raise a finding', 'Agree a fix and retest', 'Sign off as a second person'] },
  { code: 'supplychain', icon: 'facilities', title: 'Stores, turn materials and warranties', see: 'Stock against reorder levels, lead times and prices, turn materials needed against held, warranties and work waiting on parts.', act: ['Reorder, issue or transfer a part', 'Count and adjust with a second person', 'Claim a warranty or switch supplier'] },
  { code: 'campus', icon: 'users', title: 'Campus intelligence', see: 'The year by campus, admitted to housed, shuttle and walk access, large events and university rule changes. Area-level counts only.', act: ['Add an event and plan cover', 'Assess a university rule change', 'Log a campus visit or raise a transport issue'] },
  { code: 'openings', icon: 'asset', title: 'Opening a new building', see: 'What the opening date depends on, punch items, units ready and the signed beds at stake.', act: ['Close an item with evidence', 'Declare a date at risk for a second person', 'Propose fallback housing'] },
  { code: 'people', icon: 'users', title: 'Staffing', see: 'Vacancies, overtime and workload by role, never by name.', act: ['Open a requisition', 'Ask for and approve overtime', 'Plan seasonal staffing'] },
  { code: 'risk', icon: 'shield', title: 'Risk and insurance', see: 'Incidents, inspections, policies and the risk register.', act: ['Add a corrective action', 'Close it with an evidence reference', 'Start a policy renewal'] },
]

/* ---------- Tools and charts ---------- */

export const TOOL_POINTS: readonly Point[] = [
  { icon: 'layers', title: 'Starts where you are', text: 'A tool picks up the property, term and figures on the page, so there is little to type.' },
  { icon: 'badge', title: 'Shows its working', text: 'Named inputs, visible arithmetic and the same answer every time. These are instruments, not a conversation.' },
  { icon: 'flow', title: 'Stays with you', text: 'On a wide screen the drawer docks beside the page, keeps what you typed and follows you to the next one. Alt+T opens it.' },
  { icon: 'actions', title: 'Leads to a next step', text: 'A result can open the usual form with the title filled in. Nothing is saved until you save it.' },
  { icon: 'key', title: 'Yours to pin', text: 'Pins are kept with your account, so your instruments follow you to another device and onto Home.' },
  { icon: 'lock', title: 'Cannot change anything', text: 'Calculating tools read only what your role may read, and a test keeps them unable to write.' },
]

export const EVERYDAY_TOOLS: readonly string[] = ['Calculator', 'Term clock', 'Show the working', 'Can I quote this?', 'Copy a briefing', 'Notes here', 'Row brief', 'Row history', 'List summary', 'Ticked rows', 'Chase list', 'Sort my day', 'Draft a message', 'Changed since I last looked', 'Question for the owner', 'Show the method', 'Arrangement in words', 'Does it tie out', 'Small-group reading', 'Pivot reading', 'Meeting one-pager', 'Can I send this?']

/** A shelf names its tools; once it is long, the rest are counted in `more`. Named and counted together are the whole catalogue (gates/about.test.ts). */
export const TOOL_SHELVES: readonly { title: string; tools: readonly string[]; more?: number }[] = [
  { title: 'Leasing and planning', tools: ['Beds to target', 'Rent and concession', 'Funnel back-solver', 'Rate change check', 'Quick what-if', 'Compare properties'] },
  { title: 'Finance', tools: ['NOI sensitivity', 'Covenant headroom', 'Value at a cap rate', 'Variance commentary', 'Close check', 'Collections what-if', 'Refinance check', 'Hold or sell', 'Total monthly cost'] },
  { title: 'Properties and operations', tools: ['Backlog burn-down', 'Turn capacity', 'Move-in readiness', 'Repair or replace', 'Utility saving', 'Overtime or hire', 'Property visit sheet', 'Payment plan', 'Reorder point'] },
  { title: 'Suppliers, projects and demand', tools: ['Vendor review sheet', 'Contract renewal', 'Budget headroom', 'Gate readiness', 'Move marketing budget', 'Beds per student'] },
  { title: 'The record in view', tools: ['Open items here', 'Who do I ask', "This record's clock", 'Record brief'] },
  { title: 'The work in the middle', tools: ['Lead follow-up plan', 'Renewal offer price', 'Billing put-right', 'Screening queue', 'Re-let value', 'Bed filling', 'Deposit deadline clock', 'Add-on price', 'Summer block', 'Move weekend staffing'] },
  { title: 'Costs, capital and compliance', tools: ['Thirteen-week cash', 'Appeal value', 'Cash stress', 'Price at a cap rate', 'Fees kept', 'Storm loss', 'Energy penalty', 'Renewal runway', 'Replacement budget', 'Opening slip'] },
  { title: 'Registers and data', tools: ['Deadline radar', 'Capital position', 'Missed-date exposure', 'What does this dataset touch?'] },
  { title: 'Leasing, residents and market reviews', tools: ['Where to look first', 'My review queue', 'Reply cover by hour', 'Lost-lead reasons', 'Signed per 100 inquiries', 'Offer break-even', 'Offer deadline ladder', 'Acceptance needed', 'Quote builder', 'Turn overlap', 'Slowest check', 'Document request wording', 'Cost of an empty week', 'No-show window', 'Waiver cost', 'Rent gap to surveys', 'Deliveries by distance', 'Projects against enrolment', 'Cost per tour and lease', 'Leads per attendee', 'Move-out reasons in rent', 'Stars needed', 'Reply workload', 'Response skeleton', 'Beds touched by a rule change', 'Event cover sheet', 'Deposit lag in beds', 'Listing fee disclosure', 'Effect of retiring a fee', 'Reply cover by arrival hour', 'Clear-down plan', 'Topic against usual', 'Cost per attendee', 'Gap-month filler', 'Turnout beside renewal', 'Spare-slot finder', 'Extra slots needed', 'Units for the unplaced', 'Who fits this unit', 'Statement preview', 'Deduction mix', 'Due-date clock', 'Workload by stage', 'Building repeat rate', 'Follow-up week plan', 'Work plan', 'Time to clear findings', 'Property findings sheet', 'Gap to median', 'Why the rank moved', 'Peer pick'] },
  { title: 'Money and buildings reviews', tools: ['Lease bridge', 'Back-bill or write off', 'Missing cover message', 'Instalments around the aid date', 'Autopay target effect', 'Processing cost by method', 'Money waiting to be billed', 'Waiting list against stock', 'Who approves this purchase', 'Duplicate invoice check', 'Budget after a purchase', 'Value per bed against median', 'Payback ranking', 'Contingency against completion', 'Loan maturity ladder', 'Budget driver trial', 'Variance per bed', 'Accrual gap', 'Past appeal results applied', 'Filing countdown', 'Transfer finder', 'Reserve draw room', 'Rate rise cost', 'Deal against comparable sales', 'Diligence readiness', 'Notice date and fee at stake', 'Margin to pass a measure', 'Punch burn-down', 'Critical item float', 'Fallback cost of late units', 'Order quantity and transfer source', 'Turn kit shortfall', 'Unclaimed warranty sheet', 'Bulk-buy saving'] },
  { title: 'Buildings, people and risk reviews', tools: ['Price, occupancy and use bridge', 'Overage split per account', 'Tariff change trial', 'Project payback with penalty avoided', 'Intensity cut needed', 'Repeat units', 'Treatment days', 'Building order for replacement', 'Credit owed by provider', 'Days to recover uptime target', 'Resident notice draft', 'Unreturned key charges', 'Patrol hours short', 'Door fault ageing', 'Coverage if vacancies fill', 'Work per person after a hire', 'Payroll effect of filling vacancies', 'Score after a mitigation', 'Claims against premium', 'Relocation capacity', 'Drill and plan calendar', 'People to train for the floor', 'Sign-off readiness', 'Central move effect', 'Queue rebalance trial', 'Hit rate at a new target', 'Sample size and pass threshold', 'Test plan for the untested'] },
  { title: 'Home, performance and property pages', tools: ['Open work by property', 'Gap to yardstick', 'What would move it', 'Trend check', 'Beds to reach the average', 'Renewal target', 'Funnel stage leak', 'Offline bed cost', 'Availability runway by floor plan', 'Capacity reconcile', 'Target sanity check', 'Expiring document records', 'Run-rate year end', 'Last closed month in brief', 'Account what-if', 'Per bed against portfolio', 'Explain this branch', 'Recover a share of the gap', 'Watchlist distance', 'Payback on an improvement', 'Underwriting variance with a change', 'Schedule slip and next gate', 'Past-error band on the baseline', 'Saved scenarios side by side', 'What changed between two dates'] },
  { title: 'Operations, commercial, resident, legal and data desks', tools: ['SLA recovery rate', 'Move work to the median vendor', 'Triage order', 'Preventive catch-up', 'Replacement plan under a yearly cap', 'Daily target by stage', 'Split open units across vendors', 'At-risk call list', 'Vendor quality sheet', 'Review queue age and pace', 'Spend concentration', 'Days saved by one faster step', 'Whole-plan revenue mix', 'Concession burn and cap date', 'Spend for N leases by channel', 'Chase list for your calls', 'Next month\'s buckets at recent roll rates', 'Acknowledgements to chase', 'Send date from due days', 'Agreement brief', 'Delivery needed per commitment', 'DPI and unfunded trend', 'Owner load by month', 'Freshness and certification blockers', 'Recovery order by screens affected'] },
  { title: 'Engine pages and findings', tools: ['Threshold finder', 'Trigger check', 'Range from the miss record', 'Seeded against simulated', 'Cost of chosen levers', 'Quarter summary', 'Found but not acted on', 'Distance from threshold', 'Days open and history'] },
  { title: 'The Work tab', tools: ['Clear my queue', 'Plan my week', 'What my absence would leave open', 'Will these finish', 'Open load by due week', 'Overdue chase', 'Did it work yet', 'What slips if the date moves', 'Status update draft', 'Case ageing by stage', 'Stake at risk', 'Days in each stage', 'Case summary', 'Exposure ranking', 'Repeat finder', 'Nobody owns these', 'Days waiting and exposure', 'Similar before and what worked', 'Will it finish', 'Slow steps against last time', 'Back-plan from a start date', 'Finish forecast', 'Late property chase', 'Variance facts per slot', 'What is missing', "Did last period's plan show up", 'Weighted options', 'Votes in and days left', 'Calibration for this kind', 'Minute draft', 'Confirmation gap', 'Notice lead time', 'Unanswered questions', 'Report clock and overdue tasks', 'Incident handover summary', 'Unfilled roles', 'Who is not yet covered', 'Plain reading check', 'Arrivals left against cover', 'Carry over', 'Shift brief', 'Units not checked lately', 'Repeat findings', 'Place brief', 'Quiet places', 'Thread to action', 'Crunch weeks', 'Working days to each date', 'Knock-on to action', 'Reply clock', 'Weight per receiver', 'Review due', 'Duties with no note', 'Oldest and soonest needed'] },
  { title: 'The Me pages', tools: ['Agenda timer', 'Carried topics', 'Pre-read', 'When would I hear', 'Delivery failures by cause', 'Shares expiring or waiting', 'Compare two snapshots', 'What changed since', 'Weekly note draft', 'Decisions with no or late action', 'Ratio of sums checker', 'Gap to best', 'Reviews per week to finish', 'Delegations expiring', 'Certification runway', 'Freshness headroom', 'Coverage gaps and concentration', 'If someone is away', 'Next runs and expiring downloads', 'Recipient problems', 'Backlog and hours to clear', 'Delivery failure triage', 'Noisy rules', 'Threshold what-if', 'Changed from default', 'Simulator watch list', 'Shift digest', 'Time saved at a typed rate', 'Low-acceptance proposals'] },
]

/** The pictures on pages (docs/visual-pages-plan.md). Only what the kit does: see shared/visual. */
export const PICTURE_POINTS: readonly Point[] = [
  { icon: 'flow', title: 'Shapes that suit the page', text: 'Paths, timelines, calendars, hour lanes, rings and tiles in the apps; towers, terrain, a river and a dial where depth helps. Values are still measured from a true baseline.' },
  { icon: 'chart', title: 'Explore without losing the list', text: 'Choose a mark for its details, find its row below, pin it to compare, or view the same facts as a list.' },
  { icon: 'badge', title: 'Show me', text: 'A short step-through of what to look at, written by fixed rules over the page’s own figures. Ask about a mark: Winston in Insights, the helper’s guidance elsewhere.' },
  { icon: 'reports', title: 'Easy on the eyes and hands', text: 'A flat view, keyboard movement between marks, no motion when you ask for less, and nothing told by colour alone.' },
]

export const CHART_POINTS: readonly Point[] = [
  { icon: 'chart', title: 'Switch the view honestly', text: 'A chart offers only the views that read truthfully for its data. No donut of a time series, no stacked percentages.' },
  { icon: 'flow', title: 'Linked across the page', text: 'Highlight a property in one chart and find it in the others. Solo a series, pin a point and compare.' },
  { icon: 'badge', title: 'It points things out', text: 'Peaks, lows and gaps to target, with suggested next steps from fixed rules. It never claims a cause.' },
  { icon: 'reports', title: 'Take it into the room', text: 'Present a whole page full screen, or save a chart as an image or copy it as a table.' },
  { icon: 'layers', title: 'Tables you can shape', text: 'Reorder, hide, filter and sort columns. Your layout is remembered on your device.' },
  { icon: 'key', title: 'Readable without the picture', text: 'Charts come with a table that says the same thing, and work by keyboard.' },
]

/* ---------- Winston ---------- */

export const WINSTON_MOMENTS: readonly Beat[] = [
  { title: '“What needs me today?”', text: 'A briefing from fixed rules over your exceptions, actions, approvals, pace, NOI, obligations and data. Snooze or mute what can wait.' },
  { title: '“Explain this figure”', text: 'Press Explain on a headline figure, Why? on a ranking row, or ask from a chart. The question is written for you.' },
  { title: '“Walk me through it”', text: 'Pages have their own help and starter questions, fitted to your role.' },
  { title: '“And the next property?”', text: 'Follow-ups work. Winston keeps only your last question and property, not a conversation.' },
  { title: '“Save this view”', text: 'Type a command. Review says what will happen and what will not, and Confirm does it.' },
  { title: '“Plan my day”', text: 'A short list of what needs you, including board items at risk and flagged field checks.' },
  { title: '“Rehearse”', text: 'He takes you to the season, where choices can be tried and then put back.' },
  { title: '“Approve this report”', text: 'He will not. Approving, publishing and deciding stay with people.' },
]

export const PREPARED_STEPS: readonly string[] = [
  'Create an action, or up to ten from selected exceptions', 'Update an action or comment on it', 'Update an exception', 'Add a note to a figure',
  'Save a view or a what-if scenario', 'Download a table', 'Draft a report, submit it, schedule it or ask for a recipient',
  'Add a meeting item or record a meeting', 'Create a forecast version', 'Raise a partner issue or add gate evidence',
  'Mark notifications read, or reset Home',
]

/* ---------- Teamwork ---------- */

export const ACTION_POINTS: readonly Point[] = [
  { icon: 'users', title: 'One owner, many hands', text: 'Helpers, watchers, a checklist and mentions, offering only people who can already see the property.' },
  { icon: 'actions', title: 'A conversation on the record', text: 'Talk sits on the exception, finding, action, property or chart point it is about: questions with a date, replies, mentions and a pinned line on where it stands. What a resident or vendor wrote shows beside the staff side, clearly marked.' },
  { icon: 'flow', title: 'Hand-offs that are accepted', text: 'Pass work to a colleague who accepts or returns it, or send it to a team queue to be claimed.' },
  { icon: 'flow', title: 'An owner for every open exception', text: 'A new exception goes to the person who answers for that duty at that property. They acknowledge it or say it is not theirs, and places with nobody are listed.' },
  { icon: 'actions', title: 'A case for a shared problem', text: 'One lead, a stage, where it stands and whose turn it is, with the records about it in one place. Each person sees only the records their access includes.' },
  { icon: 'flow', title: 'Blocked says on what', text: 'An action or a case names what it is waiting on and who can unstick it, and that person is told.' },
  { icon: 'chart', title: 'Ask about a number', text: 'Put a question on a property’s figure or a review row. The answer stays there for the next person.' },
  { icon: 'badge', title: 'Ask, escalate, record', text: 'Ask a colleague a question on the action, escalate it, and read the whole history in one place.' },
  { icon: 'chart', title: 'Did it work?', text: 'Follow a measure from the day work starts and look again at 30 and 90 days.' },
  { icon: 'actions', title: 'One playbook, many properties', text: 'Raise the same action at up to twenty properties at once, tied together by one playbook code.' },
  { icon: 'phone', title: 'Quick on a phone', text: 'Swipe to complete your own action. Nothing is sent until the Undo has passed.' },
]

export const ROOM_POINTS: readonly Point[] = [
  { icon: 'reports', title: 'Meeting mode', text: 'Run a pack: live views on the agenda, decisions and actions captured as you go, minutes at the end.' },
  { icon: 'badge', title: 'Decision register', text: 'What was decided, when, and on which property.' },
  { icon: 'key', title: 'Frozen snapshots', text: '“What we saw on Monday”: dated figures, approved by someone else, that no later refresh can change.' },
  { icon: 'users', title: 'Team page and weekly review', text: 'A region’s open work, notes and recent decisions for everyone with that scope.' },
  { icon: 'layers', title: 'Notes, shares and collections', text: 'Notes with replies and resolve, saved views for named people or roles, and collections of pages by topic.' },
  { icon: 'lock', title: 'Send a link, never the data', text: 'Send a page to a colleague. They see it under their own access.' },
]

/** A made-up Monday: one problem followed from the signal to the proof. Every step is something the demonstration does today. */
export const TEAM_STORY: readonly { who: string; title: string; text: string }[] = [
  { who: 'The system', title: 'A rule raises an exception', text: 'Leasing pace at one property falls behind its target. The rules engine raises an exception and tells the people whose scope and permissions cover it.' },
  { who: 'Regional manager', title: 'Turns it into an action', text: 'They open the exception, draft an action with an owner and a due date, and tick Watch so the measure is followed afterwards.' },
  { who: 'Property manager', title: 'Takes it, asks, hands part on', text: 'They accept it, ask the leasing manager a question on the action, and pass a piece of the work to a colleague who has to accept it.' },
  { who: 'Leasing manager', title: 'Answers in the same place', text: 'The reply sits on the action beside the history, so nobody has to search a message thread to learn what was decided.' },
  { who: 'Everyone in the meeting', title: 'Reviews it together', text: 'The item is on a meeting pack. Meeting mode shows the live view, captures the decision and the next action, and writes the minutes.' },
  { who: 'The system', title: 'Looks again later', text: 'At 30 and 90 days the watched measure is read again and a verdict is recorded apart from the action’s status. Finishing the task never closes the finding by itself.' },
]

/** Where a second person is required. Each is enforced by the server, not by the screen. */
export const TWO_PEOPLE: readonly Point[] = [
  { icon: 'badge', title: 'Reports to partners and investors', text: 'The author cannot approve their own report, and the check repeats when it runs and when it is downloaded.' },
  { icon: 'chart', title: 'Forecast versions', text: 'Reviewing and publishing are done by someone other than the author, and a published version is then locked.' },
  { icon: 'key', title: 'Snapshots, targets and gates', text: 'Frozen snapshots, annual targets and development stage gates each need an approver who is not the requester.' },
  { icon: 'users', title: 'Delegated access', text: 'Temporary access lasts at most 30 days and is decided by someone who is neither the person lending it nor the person receiving it.' },
  { icon: 'lock', title: 'Report recipients', text: 'The report owner asks for a recipient; an access administrator who is neither of them approves. Each run then goes out under the recipient’s own access.' },
  { icon: 'actions', title: 'Messages to residents', text: 'A broadcast to more than three residents needs a second person, and only from approved templates.' },
  { icon: 'finance', title: 'Money on a lease or a deposit', text: 'Back-billing, write-offs, deposit statements and waivers are asked for by one person and decided by another.' },
  { icon: 'flow', title: 'Automations', text: 'The person who composes a rule cannot switch it on.' },
  { icon: 'asset', title: 'Deals, openings and controls', text: 'A committee submission, a date declared at risk and a control sign-off each need someone else.' },
]

/** Boundaries that make sharing safe. */
export const SHARING_LIMITS: readonly string[] = [
  'A shared page is a route, not a copy: the person who opens it sees it under their own access',
  'A note on a report is visible to its owner and approved recipients only',
  'Only people who can already see a property are offered as helpers, watchers or mentions',
  'Delivery happens inside the app: no email, no public links',
  'Every state change on an action, report or approval writes an audit entry',
  'Swiping to complete an action sends nothing until the Undo window has passed',
]

/** Which role usually hands what to whom. A pattern, not a rule: the permissions decide. */
export const HANDOFFS: readonly { from: string; to: string; what: string }[] = [
  { from: 'Executive', to: 'Regional manager', what: 'A portfolio worry becomes an action for the region, with a due date and a watched measure.' },
  { from: 'Regional manager', to: 'Property manager', what: 'A shared action or a team queue item the property claims and works.' },
  { from: 'Analyst', to: 'Leasing manager', what: 'A finding with the evidence table attached, as a note or a draft action.' },
  { from: 'Finance', to: 'Investor reporting', what: 'A drafted report, approved by someone else before it can be exported.' },
  { from: 'University partnerships', to: 'Legal and risk', what: 'An obligation or issue with its evidence reference, so that complete means evidenced.' },
  { from: 'Leasing manager', to: 'Property manager', what: 'A cancellation or a bed to fill, moved from the lead desk to room assignment with the history on the record.' },
  { from: 'Property manager', to: 'Finance', what: 'A deposit statement or a billing difference, built by one and approved by the other.' },
  { from: 'Facilities', to: 'Procurement', what: 'A vendor question from the backlog, with the work orders counted, not listed.' },
]

export const TAKE_AWAY: readonly string[] = [
  'CSV, Excel and PDF built by the server, never showing more than you can see',
  'A whole review as one workbook, one sheet per table',
  'A report builder over approved measures, saved and scheduled for delivery inside the app',
  'Printable packs, an action register and an export centre',
  'A calendar file for action due dates and key dates',
]

export const KEEPING_UP: readonly Point[] = [
  { icon: 'bot', title: 'Alerts and the bell', text: 'One place for what has been raised and sent to you, with snooze and mute.' },
  { icon: 'flow', title: 'Follow what matters', text: 'Follow a property, a measure or an action, and see what changed since your last visit.' },
  { icon: 'chart', title: 'Compare and command bar', text: 'Pin properties to a compare tray. Ctrl+K finds a page, a property or an action.' },
  { icon: 'layers', title: 'A Home you arrange', text: 'Quick tasks you pin, widgets from other pages, and a scorecard that lists the worst first.' },
]
