import type { MascotPose } from '../ui/mascotPoses'
import { PERSONA_EXPANSION } from './expansionIntros'

/**
 * The first-sign-in introduction for each persona, as data. Every claim describes something that is built for that role (see CLAUDE.md and
 * docs/requirements-coverage.md): a feature a role has no permission for is never listed. The key is the role code the server reports as the
 * active persona. Every person, property and figure in the product is fictional; so is anything these pages imply about a company.
 */
/** `group` heads a run of features; those without one are the role's essentials. */
export interface PersonaFeature { title: string; text: string; where: string; group?: string }

export interface PersonaIntro {
  /** The role code (`activePersonaCode` from /workspace). */
  code: string
  /** The page title: the persona's name. */
  name: string
  /** One line under the title. */
  subtext: string
  pose: MascotPose
  /** Who they are and why this product is for them. */
  intro: readonly string[]
  responsibilities: readonly string[]
  goals: readonly string[]
  /** What they need from Campus Insights, in their own voice. */
  needs: readonly string[]
  /** What the product provides, each tied to where to find it. */
  features: readonly PersonaFeature[]
}

const BASE_INTROS: readonly PersonaIntro[] = [
  {
    code: 'EXECUTIVE', name: 'Executive Leadership', subtext: 'Run the whole portfolio from one briefing', pose: 'presenting',
    intro: [
      'You answer for sixteen properties, eleven thousand beds and the story told to owners, boards and partner universities. You do not need more dashboards. You need to know in one minute what changed, why it matters and who is on it.',
      'Campus Insights opens on a cockpit written for you: a briefing in plain sentences, a scorecard, and the movements that are material, all drawn from the same certified numbers every other role sees.',
    ],
    responsibilities: ['Set portfolio targets and hold regions and functions to them', 'Brief the board, owners and university partners with figures that stand up', 'Decide where to invest attention and capital', 'Make sure problems become owned actions, not meeting notes'],
    goals: ['Fill the portfolio to target every term, with early warning when pace slips', 'Never be surprised in a meeting by a number someone else can contradict', 'Know the three things that need you today'],
    needs: ['One briefing I can read in a minute, in sentences, not widgets', 'Every number to say how current and how certain it is', 'To see movements that are material and skip the noise', 'A way to turn a worry into an action with an owner'],
    features: [
      { title: 'The executive cockpit', text: 'A briefing whose sentences print the same certified numbers as the cards beneath it, a portfolio scorecard and an occupancy trend, so the words and the figures can never disagree.', where: 'Home' },
      { title: 'Material movements', text: 'The changes large enough to matter, ranked, with the property behind each one. Open one and you are in the detail.', where: 'Home' },
      { title: 'Exceptions and actions', text: 'A rules engine raises exceptions from the numbers. Turn one into an action with an owner, a due date, comments and notifications, and follow it to done.', where: 'Home and Work' },
      { title: 'Forecasts you can publish', text: 'Baseline leasing and occupancy forecasts with backtests, reviewed and published by someone other than the author, then locked. Published versions are scored against what actually happened.', where: 'Analysis' },
      { title: 'Honest labels on every figure', text: 'Current, Stale, Partial, Not certified or Illustrative, on every number. A figure that cannot be worked out says so; it is never shown as zero.', where: 'Everywhere' },
      { title: 'Meeting packs and Winston', text: 'Build a recurring agenda of live views for the leadership meeting, and ask Winston a question in plain language: it answers from certified measures and shows its evidence.', where: 'Me' },
      { title: 'Market and demand', text: 'See enrolment, new supply near campus and beds per student before they reach the leasing figures.', where: 'Performance, then Market and demand' },
      { title: 'Decision register', text: 'What was approved, rejected and agreed in meetings, with who decided and when.', where: 'Me, then Decisions' },
    ],
  },
  {
    code: 'COO', name: 'Portfolio Operations Leader', subtext: 'See which properties need you today', pose: 'checklist',
    intro: [
      'Operations is where plans meet beds, work orders and residents. Your day is triage across the portfolio: which property is slipping, which backlog is ageing, which action has gone quiet.',
      'Campus Insights gives you an operations cockpit that starts with the properties needing attention, then the queue of actions behind them, so you spend the morning fixing things, not finding them.',
    ],
    responsibilities: ['Keep every property operating to standard across regions', 'Own the work-order backlog, unit turns and readiness', 'Run the action queue so issues are closed, not just logged', 'Report operating performance to the executive team'],
    goals: ['Every unit ready when the lease starts', 'Backlogs shrinking, not hiding', 'A single list of what needs a decision today'],
    needs: ['A ranked list of properties needing attention, with the reason', 'Work orders counted honestly, including the ones past their target', 'To compare properties like for like', 'Actions with owners and a trail'],
    features: [
      { title: 'Properties needing attention', text: 'The operations cockpit ranks the properties that need you, with the measure that put them there, so triage starts with the answer.', where: 'Home' },
      { title: 'Facilities in one place', text: 'Open work orders, how many are past target, SLA on completed work, unit turns and the availability exposure they create. Open work past its target stays in the backlog; it is never quietly dropped.', where: 'Facilities' },
      { title: 'Property comparison', text: 'Compare properties on the same definitions, with the prior year at the same point, and open any one for the detail.', where: 'Home and Performance' },
      { title: 'The action queue', text: 'Exceptions become actions with owners, comments and notifications. Everything that changes state is audited.', where: 'Work' },
      { title: 'Forecasts for planning', text: 'Draft baseline leasing and occupancy forecasts with backtests, and test what-ifs that are always labelled hypothetical.', where: 'Analysis' },
      { title: 'Staffing and risk', text: 'Vacancies and overtime by role, and the incidents, inspections and risks behind them.', where: 'Me, then Reviews' },
      { title: 'Meeting mode', text: 'Walk an agenda of live views, record decisions and actions as you go, and download the minutes.', where: 'Me, then Meeting packs' },
    ],
  },
  {
    code: 'FINANCE', name: 'Finance: CFO, Controller and FP&A', subtext: 'Numbers you can close the books on and defend', pose: 'calculating',
    intro: [
      'Finance is the function everyone else checks their numbers against. You care less about a clever chart than about whether the parts add up, whether the month is closed and which budget version you are looking at.',
      'Campus Insights is built to be audited. Every figure names its period, currency, budget version and certification, and when something is not ready the result says provisional instead of hiding the gap.',
    ],
    responsibilities: ['Close the month and report NOI against budget', 'Own the forecast and its accuracy', 'Manage receivables and cash application', 'Explain variances to leadership, owners and lenders'],
    goals: ['A bridge from budget to actual that reconciles to the dollar', 'Forecasts that get better, with the proof', 'Cash collected on time, and a view of what is coming'],
    needs: ['Parts that add up to the total, always', 'To know when a figure is provisional and why', 'Ledger-level detail without resident or transaction identity', 'Forecast accuracy and bias scored honestly'],
    features: [
      { title: 'Resident collections', text: 'Balances by age, how they moved in 30 days, and write-offs that need a second person.', where: 'Finance' },
      { title: 'The finance briefing and basis line', text: 'Home opens on finance KPIs with a basis line that states the period, currency, budget version and certification of everything shown.', where: 'Home' },
      { title: 'NOI bridge and profit and loss', text: 'A bridge whose categories reconcile to the total, a full P&L, and account classes drawn from the effective-dated account mapping. An unmapped account or an unclosed month makes the result provisional.', where: 'Finance' },
      { title: 'Property ranking and account detail', text: 'Rank properties by NOI, open the lowest, and drill to ledger accounts. Detail is by account, never by resident.', where: 'Finance' },
      { title: 'Receivables ageing and cash application', text: 'Ageing buckets, and net cash received as receipts less reversals, with a cash collections forecast backtested against history.', where: 'Finance' },
      { title: 'Forecast quality', text: 'Accuracy and bias against the latest forecast version, with the basis sentence saying so. Publish baseline forecasts with review by someone other than the author.', where: 'Finance and Analysis' },
      { title: 'Exports that never show more than the screen', text: 'Formula-safe CSV and report approval before anything leaves, with the check repeated at run and at download.', where: 'Me' },
      { title: 'Budget and close', text: 'Follow the month close, ask for variance explanations and approve budgets someone else submitted.', where: 'Finance, then Budget and close' },
    ],
  },
  {
    code: 'ASSET_MANAGER', name: 'Asset Manager', subtext: 'Protect and grow the value of your assets', pose: 'upward-trend',
    intro: [
      'You are accountable for how each asset performs against the business plan and the underwriting. You live between the property team that runs the building and the owners who expect a return.',
      'Campus Insights puts NOI against budget and a watchlist of assets at risk on your home page, and keeps the leasing picture a tab away, so you see the cause as well as the effect.',
    ],
    responsibilities: ['Deliver NOI and value against the business plan', 'Track assets that are drifting from underwriting', 'Work with property and regional teams on the levers', 'Report asset performance to owners and investors'],
    goals: ['No asset drifts for a quarter without someone noticing', 'Plans that are met, or missed with a clear explanation', 'Owner reporting that reconciles first time'],
    needs: ['An early, rule-based watchlist, not a gut feel', 'NOI and its drivers side by side with leasing', 'Underwriting against actuals, honestly flagged where data is a best guess', 'Growth measured on the same definitions as everything else'],
    features: [
      { title: 'Asset workspace', text: 'NOI against budget, the basis for each figure, a trend, and the asset watchlist, all as your home page and as its own tab.', where: 'Home and Assets' },
      { title: 'The asset watchlist', text: 'A pure rule over finance results surfaces assets that need attention, so the list is explainable and consistent every time.', where: 'Assets' },
      { title: 'Investment measures', text: 'Underwriting NOI, plan milestones, valuation, debt service and project benefit measured against actuals. Where the data is a synthetic best guess it says so.', where: 'Assets' },
      { title: 'The leasing picture', text: 'Pace, funnel, occupancy and renewals for your region sit in Performance, with the same definitions finance uses.', where: 'Performance' },
      { title: 'Per-asset performance', text: 'Open one asset for its performance in a single page, from NOI to occupancy, with freshness on every figure.', where: 'Assets' },
      { title: 'Forecasts and actions', text: 'Draft and publish baseline forecasts, and turn a watchlist concern into an owned action.', where: 'Analysis and Work' },
      { title: 'Capital and debt', text: 'Rank capital requests, decide change orders and watch covenant headroom and maturities.', where: 'Finance, then Capital and debt' },
      { title: 'Value and cash bridges', text: 'How portfolio value moved between valuations, and what is left of this year\'s income after debt service and capital spend.', where: 'Me, then Reviews, then Capital and debt' },
    ],
  },
  {
    code: 'REGIONAL_MANAGER', name: 'Regional Manager', subtext: 'Lead every property in your region from one view', pose: 'analyzing',
    intro: [
      'You are the link between corporate targets and individual properties. You need to see your whole region at a glance, then walk into the one property that is off pace with the facts in hand.',
      'Campus Insights opens on a regional briefing and a ranked property comparison, so the first question is always answered: where should I spend my day?',
    ],
    responsibilities: ['Hit leasing and occupancy targets across the region', 'Coach property managers on pace and conversion', 'Escalate what the region cannot fix alone', 'Report regional performance upward'],
    goals: ['Every property on pace by the key leasing dates', 'Problems found while they can still be fixed', 'A region that is never the surprise in the portfolio review'],
    needs: ['The region ranked, with the measure behind the ranking', 'Pace against target and against last year at the same point', 'Lease execution and physical occupancy kept apart', 'A way to track the actions I assign'],
    features: [
      { title: 'Approvals in one list', text: 'Rate changes and write-offs waiting for you, decided on the page they belong to.', where: 'Work' },
      { title: 'Regional briefing', text: 'A KPI strip and a ranked property comparison for your region, each figure labelled with its freshness and certification.', where: 'Performance' },
      { title: 'Scenario switcher', text: 'Step through the demonstration scenarios, such as a property whose pace is below target, and see exactly how the funnel explains it.', where: 'Performance' },
      { title: 'Property detail', text: 'Open any property for pace, funnel, occupancy and readiness, then on to its structure: targets, sites and contacts.', where: 'Performance' },
      { title: 'Cancellations in context', text: 'Executed leases can look strong while cancellations explain lower net beds. Both are shown, apart, on purpose.', where: 'Performance' },
      { title: 'Forecasts and publishing', text: 'Baselines with backtests, versions reviewed and published by someone other than the author, and scenarios labelled hypothetical.', where: 'Analysis' },
      { title: 'Actions that stick', text: 'Assign actions with owners and due dates, follow comments, and see them close.', where: 'Work' },
      { title: 'Weekly review', text: 'Your region\'s week on one page: overdue and completed actions and the decisions taken.', where: 'Me, then Weekly review' },
    ],
  },
  {
    code: 'PROPERTY_MANAGER', name: 'Property Manager', subtext: 'Your property, your queue, your numbers', pose: 'wave',
    intro: [
      'Your property is your world. Leasing, readiness, work orders and a dozen things that need doing today. You need the picture of your building and nothing else in the way.',
      'Campus Insights shows you your property and only your property. The server decides what you can see, so the numbers are yours, and the queue of things to do sits beside them.',
    ],
    responsibilities: ['Lease the property to target for the term', 'Keep units ready and the building running', 'Work the action queue for the property', 'Report to the regional manager with confidence'],
    goals: ['Full by move-in, with no last-minute scramble', 'Fewer cancellations, faster conversion', 'No work order ageing unseen'],
    needs: ['My property, clearly, without other properties cluttering the screen', 'Pace against target and last year', 'To know what to do next', 'Honest figures I can repeat to my regional manager'],
    features: [
      { title: 'Turns, maintenance and collections', text: 'See which units may miss move-in, triage open work and chase past-due accounts, shown as codes and units rather than names.', where: 'Quick tasks' },
      { title: 'Property performance', text: 'Pace, funnel, occupancy and readiness for your property, with prior-cycle comparison and a definition one tap from every figure.', where: 'Performance' },
      { title: 'Scoped to you', text: 'You see your property and nothing else. Paste the address of one outside your scope and the answer is Not available to you, revealing nothing about it.', where: 'Everywhere' },
      { title: 'Your action queue', text: 'Exceptions raised on your property turn into actions you can own, comment on and close, with notifications when things change.', where: 'Work' },
      { title: 'Structure and records', text: 'Sites, annual targets (approved by a second person), contacts and document records for your property in one place.', where: 'Performance, property detail' },
      { title: 'Ask Winston', text: 'Ask a plain-language question and get an answer built from your certified numbers, with the evidence shown.', where: 'Me' },
      { title: 'Budget and close', text: 'Tick off close tasks, explain variances and submit next year\'s budget for review.', where: 'Me, then Reviews' },
      { title: 'Team page and following', text: 'A property\'s open work and notes in one place, and a notice when something you follow changes materially.', where: 'Me, then Team' },
    ],
  },
  {
    code: 'LEASING_MANAGER', name: 'Leasing Operations Manager', subtext: 'Win the term while there is still time to change it', pose: 'graphs',
    intro: [
      'Student housing is won or lost on a calendar that does not move. A pace problem found in March is a vacancy problem in September.',
      'Campus Insights is built around that calendar: pace against target and last year at the same point, a funnel that shows where leads stall, and renewals and rent alongside, so you can act while there is time.',
    ],
    responsibilities: ['Hit leasing pace and conversion across properties', 'Manage the funnel from lead to executed lease', 'Drive renewals and rent realisation', 'Coordinate with marketing on lead quality'],
    goals: ['On pace at every milestone date', 'Conversion that improves term over term', 'Renewals and rent that hold'],
    needs: ['Pace against target, prior year and a matched cohort', 'A funnel that is honest about each stage', 'Lead performance I can trust', 'Renewal and rent figures with maturity made clear'],
    features: [
      { title: 'Pricing', text: 'Compare each floor plan rate with surveyed rents and signing, and propose a change for someone else to approve.', where: 'Performance, then Pricing' },
      { title: 'Matched pace curves', text: 'Leasing pace against target and against the same point last year, steppable with the arrow keys, with a table equivalent for every chart.', where: 'Performance' },
      { title: 'The funnel as a table', text: 'Stage conversion and cancellation shown as a table, because the stages cover different cohorts and a funnel chart would mislead.', where: 'Performance' },
      { title: 'Renewals and rent', text: 'Renewal conversion and offer rate, rent realisation and the rest. A rate stays provisional until every cohort is past its maturity window.', where: 'Performance' },
      { title: 'Lead performance and readiness', text: 'Lead performance and unit readiness measures, so demand and the product being ready are read together.', where: 'Performance' },
      { title: 'Leasing pace forecast', text: 'A baseline pace forecast with a backtest, and what-if scenarios that are always labelled hypothetical.', where: 'Analysis' },
      { title: 'Actions and exports', text: 'Own actions on leasing exceptions and export the view you are looking at, never more than the dashboard shows.', where: 'Work and Me' },
    ],
  },
  {
    code: 'ANALYST', name: 'Leasing and Business Data Analyst', subtext: 'Answer the question, show the working', pose: 'analyzing',
    intro: [
      'You are the person everyone asks when the numbers do not look right. Your value is being correct, fast, and able to show how you know.',
      'Campus Insights is the analyst workbench you would build for yourself: one definition per measure, the calculation visible, the data labelled, and a trail from any figure to its source.',
    ],
    responsibilities: ['Answer leasing and occupancy questions with evidence', 'Build and maintain forecasts and their accuracy reports', 'Define and defend the metrics', 'Package analysis for others'],
    goals: ['Never give two answers to the same question', 'Spend time on insight, not reconciliation', 'Forecasts that earn trust through their backtests'],
    needs: ['Definitions, formulas and lineage one click away', 'Ratios of sums, calculated once, never averaged averages', 'Comparisons across terms and cohorts', 'Exports that are safe to share'],
    features: [
      { title: 'Metric definitions and lineage', text: 'Open a figure to see its definition, formula, source dataset and assumptions. The glossary and lineage are screens, not a binder.', where: 'Me, Glossary' },
      { title: 'Leasing and occupancy analysis', text: 'Change the term, compare with the prior cycle, step the pace chart with the arrow keys, and open the funnel table.', where: 'Performance' },
      { title: 'Forecast workbench', text: 'Pace-ratio and seasonal-drift baselines with backtests, versions through draft, review and publish, and an accuracy report on what was published.', where: 'Analysis' },
      { title: 'Scenarios', text: 'Hypothetical what-ifs on the pace baseline, saved as inputs only and recomputed under your current scope each time they are opened.', where: 'Analysis' },
      { title: 'Saved views and safe exports', text: 'Save a filtered view and export it as formula-safe CSV that never shows more than the dashboard.', where: 'Performance and Me' },
      { title: 'Ask Winston', text: 'A fast second opinion built on the same scoped tools you use, answering with evidence, freshness and certification.', where: 'Me' },
      { title: 'Report builder and packs', text: 'Build a table from approved measures, save and schedule it, and print board or property review packs.', where: 'Me, then Report builder' },
    ],
  },
  {
    code: 'MARKETING', name: 'Marketing Analyst', subtext: 'Prove which channels fill beds, not just the funnel', pose: 'idea',
    intro: [
      'Marketing is measured on leads, but the business is measured on leases. Your job is to connect the two and to show it.',
      'Campus Insights lays spend, leads, applications and executed leases side by side by channel, so cost per lead is never mistaken for value.',
    ],
    responsibilities: ['Plan and run lead-generation channels', 'Manage spend against results', 'Report channel performance to leasing and leadership', 'Improve lead quality over time'],
    goals: ['Spend moves toward channels that produce leases', 'Fewer vanity metrics in every review', 'A clear line from campaign to executed lease'],
    needs: ['Spend, leads, applications and leases in one scorecard', 'To know what the attribution rule is', 'Cost per lease as well as cost per lead', 'To share the picture with leasing'],
    features: [
      { title: 'The marketing scorecard', text: 'Spend, cost per lead, applications and executed leases at a glance, as Home and as its own tab.', where: 'Home and Marketing' },
      { title: 'Channel table', text: 'Every channel from spend to executed lease, so a cheap lead that never converts is visible at once.', where: 'Marketing' },
      { title: 'Attribution stated plainly', text: 'Marketing is first-source attribution and not lagged, and the briefing says so on the page, so nobody over-reads it.', where: 'Marketing' },
      { title: 'Leasing context', text: 'The leasing Performance tab sits beside marketing, so demand and conversion are read together.', where: 'Performance' },
      { title: 'Exports and Winston', text: 'Export the channel view safely and ask Winston about channel performance with evidence shown.', where: 'Me' },
      { title: 'Campaigns and residents', text: 'Compare campaigns, ask for a budget change and read why residents leave.', where: 'Marketing, then Campaigns and residents' },
    ],
  },
  {
    code: 'UNIVERSITY_PARTNERSHIP', name: 'University Partnership Manager', subtext: 'Keep every promise to every university, with the evidence', pose: 'wave',
    intro: [
      'Your universities are partners, not customers, and the relationship runs on commitments kept. Each agreement carries obligations with dates, and each obligation is only as good as the evidence behind it.',
      'Campus Insights treats an obligation as complete only when its evidence is attached, and gives you the packs, issues and commitments to run the relationship.',
    ],
    responsibilities: ['Manage the partner agreements in your grants', 'Track obligations and the evidence for them', 'Resolve issues raised by the university', 'Prepare and deliver partner packs'],
    goals: ['No obligation overdue without a plan', 'Partner packs that are right the first time', 'Commitments delivered and shown to be delivered'],
    needs: ['What is overdue, per agreement, now', 'Proof of completion, not a checkbox', 'A trail of issues and how they were resolved', 'Reports a partner can rely on'],
    features: [
      { title: 'Partnerships workspace', text: 'Obligation completion and what is overdue as your home page, and as a tab with every agreement.', where: 'Home and Partners' },
      { title: 'Evidence before complete', text: 'An obligation counts as complete only with its evidence, so completion is a fact, not a claim.', where: 'Partners' },
      { title: 'Partner packs', text: 'A pack snapshots obligation counts with the agreement version and is approved by someone other than the person who generated it.', where: 'Partners' },
      { title: 'Issues and commitments', text: 'Log issues, record how each was resolved, and track commitments. Delivery is shown over committed per currency, never added across currencies.', where: 'Partners' },
      { title: 'Restricted by design', text: 'You reach an agreement only through a grant of its own type, never through region or portfolio access.', where: 'Everywhere' },
      { title: 'Actions and exports', text: 'Own follow-ups as actions and export partner views with approval where the rules require it.', where: 'Work and Me' },
      { title: 'Collections', text: 'Gather the pages for one university or topic and share the set with a team. Each reader sees only their own access.', where: 'Me, then Collections' },
    ],
  },
  {
    code: 'FACILITIES', name: 'Facilities and Maintenance Leader', subtext: 'Know where work is stuck before a resident does', pose: 'checklist',
    intro: [
      'Facilities keeps the promise the leasing team made. A unit that is not ready is a bed that is not earning, and a work order that ages is a resident who stops trusting you.',
      'Campus Insights counts the backlog honestly, shows what is past its target, and ties turns and readiness to the availability they put at risk.',
    ],
    responsibilities: ['Run the work-order backlog and SLA', 'Turn units for move-in', 'Manage vendors and response times', 'Keep readiness ahead of the leasing calendar'],
    goals: ['Backlog down and ageing under control', 'SLA met on completed work', 'No unit unready on its start date'],
    needs: ['A backlog that includes work past its target', 'Turns and readiness against the calendar', 'Which properties are worst, and why', 'Owners and a trail for each fix'],
    features: [
      { title: 'Turn board and maintenance', text: 'Move turns through their stages, triage work orders and plan preventive visits and replacements.', where: 'Facilities' },
      { title: 'The facilities briefing', text: 'Open work orders, how many are past target and SLA on completed work, as your home page and as its own tab.', where: 'Home and Facilities' },
      { title: 'Backlog by age', text: 'Work orders counted by how long they have waited. Open work past its target stays in the backlog; the SLA rate covers completed work only.', where: 'Facilities' },
      { title: 'Priority table and property ranking', text: 'Properties ranked by backlog with the priority mix, so you start where it hurts.', where: 'Facilities' },
      { title: 'Turns and availability exposure', text: 'Unit turns and the availability they put at risk, read against leasing.', where: 'Facilities' },
      { title: 'Actions with owners', text: 'Turn a stuck item into an action with an owner, comments and notifications.', where: 'Work' },
      { title: 'Counted, never listed', text: 'Work orders are counted, not listed, so nothing about a resident or a request is exposed. You see the properties you are granted and nothing else.', where: 'Everywhere' },
      { title: 'Utilities and staffing', text: 'Investigate unusual consumption and ask for people or overtime when work outruns the team.', where: 'Facilities, then Utilities or Staffing' },
    ],
  },
  {
    code: 'PROCUREMENT', name: 'Procurement and Vendor Management', subtext: 'Spend that is controlled, vendors that are accountable', pose: 'reading',
    intro: [
      'You buy on behalf of every property, and every dollar you save lands in NOI. You also answer for the vendors: who performs, who concentrates the spend, who is late.',
      'Campus Insights puts vendor spend and its concentration, utility cost and controllable expense variance in one workspace, drawn only from closed months.',
    ],
    responsibilities: ['Manage vendor relationships and performance', 'Control controllable expense across properties', 'Negotiate utilities and recurring contracts', 'Report spend and savings'],
    goals: ['Less concentration risk in any one vendor', 'Controllable expense held to budget', 'Savings that survive an audit'],
    needs: ['Vendor spend on the actual cost of work done', 'Expense variance by property from closed months only', 'Vendor SLA I can put in front of a vendor', 'Numbers finance will accept'],
    features: [
      { title: 'Procurement workspace', text: 'Vendor spend concentration and SLA, utility cost and controllable expense variance, as Home and as its own tab.', where: 'Home and Procurement' },
      { title: 'Vendor performance', text: 'Vendor spend is the actual cost of completed work orders, the only place a vendor meets cost, and the page says so.', where: 'Procurement' },
      { title: 'Expense by property', text: 'Expense measures use closed months only, so a result is never built on a month still moving.', where: 'Procurement' },
      { title: 'Same definitions as finance', text: 'The measures use the finance semantic layer, so what you report reconciles to what the CFO reports.', where: 'Procurement' },
      { title: 'Exports and Winston', text: 'Export views safely, and ask Winston about vendors and spend, with the evidence shown.', where: 'Me' },
      { title: 'Contracts and purchasing', text: 'Decide purchase requests, start renewals and check invoices that do not match.', where: 'Procurement, then Contracts and purchasing' },
    ],
  },
  {
    code: 'DEVELOPMENT', name: 'Development and Capital Projects Leader', subtext: 'Deliver projects to the underwriting, with gates that mean something', pose: 'upward-trend',
    intro: [
      'Capital projects are long, expensive and rarely visible until they go wrong. Cost and schedule are your two ledgers, and the underwriting is the promise you are measured against.',
      'Campus Insights shows cost and schedule for the projects you are granted, compares underwriting with actuals, and holds each stage gate until the evidence is there.',
    ],
    responsibilities: ['Deliver projects on budget and on schedule', 'Compare actuals with underwriting', 'Move projects through approval gates', 'Report project status to owners'],
    goals: ['Forecast at completion that is believed', 'Critical milestones that are never a surprise', 'Gates passed on evidence, not on hope'],
    needs: ['Project cost and schedule in one view', 'Underwriting against actual, honestly', 'A gate process with evidence and a second approver', 'Visibility limited to my projects'],
    features: [
      { title: 'Deals and the opening', text: 'Diligence that is overdue, and what the new building’s opening date depends on.', where: 'Me, then Reviews' },
      { title: 'Development workspace', text: 'Capital project cost and schedule, critical milestones and a project table, as Home and as its own tab.', where: 'Home and Projects' },
      { title: 'Forecast at completion', text: 'DEV measures for cost and schedule, with forecast at completion shown as a floor, so it is never over-promised.', where: 'Projects' },
      { title: 'Underwriting versus actual', text: 'A comparison of what was underwritten with what is happening, project by project.', where: 'Projects' },
      { title: 'Stage gates with evidence', text: 'Feasibility, design approval, construction start and completion run in order. Evidence is a title and a document reference, and approval needs evidence and someone other than the requester.', where: 'Projects' },
      { title: 'Restricted by grant', text: 'A project is reached only through a project grant, never through region or portfolio access.', where: 'Everywhere' },
      { title: 'Actions and exports', text: 'Turn a slipping milestone into an owned action and export project views with the right approvals.', where: 'Work and Me' },
      { title: 'Change orders and contingency', text: 'Raise change orders and see contingency used against work complete.', where: 'Me, then Reviews, then Capital and debt' },
    ],
  },
  {
    code: 'INVESTOR_REPORTING', name: 'Investor and Ownership Reporting', subtext: 'Report to owners with figures that reconcile', pose: 'presenting',
    intro: [
      'Owners and investors judge you on whether the numbers are right and on time. The work is quiet, exacting and unforgiving of a figure that does not tie out.',
      'Campus Insights gives you the ownership position by vehicle, kept per currency, with the same discipline as the rest of the platform: a vehicle with no snapshot has no value, never a guessed one.',
    ],
    responsibilities: ['Report capital contributed and distributions per vehicle', 'Prepare investor reports and packs', 'Reconcile reporting with finance', 'Keep ownership data accurate'],
    goals: ['Reports that need no restatement', 'Every vehicle reported on time', 'Nothing mixed across currencies'],
    needs: ['Ownership position by vehicle, clearly', 'Currencies kept apart, never silently added', 'Reports approved by a second person before they leave', 'Access that matches my domain, nothing more'],
    features: [
      { title: 'Ownership workspace', text: 'Capital contributed, distributions and an ownership vehicle table, as Home and as its own tab.', where: 'Home and Ownership' },
      { title: 'No value without a snapshot', text: 'A vehicle with no snapshot has no value, and amounts are never added across currencies.', where: 'Ownership' },
      { title: 'Investor domain access', text: 'Your access is the investor domain, reached through grants on ownership vehicles. The as-of date is the one filter that applies.', where: 'Everywhere' },
      { title: 'Report approval', text: 'Investor reports need their own read grant to author and approval by someone other than the author before any export. The check repeats at run and download.', where: 'Me' },
      { title: 'Safe exports', text: 'Formula-safe CSV that can never show more than the dashboard does.', where: 'Me' },
    ],
  },
  {
    code: 'DATA_ADMIN', name: 'IT and Data Administrator', subtext: 'Keep every figure current, certified and explainable', pose: 'computer',
    intro: [
      'When a number is wrong, you hear first. Your job is to make sure it is not, and to prove it when someone asks.',
      'Campus Insights gives you the data operations workspace: freshness, pipeline runs, quality results and certification, plus the governance and access controls that keep the whole platform honest.',
    ],
    responsibilities: ['Keep datasets refreshed and certified', 'Respond to pipeline failures and data quality issues', 'Govern definitions, lineage and integrations', 'Review and control access'],
    goals: ['Dashboards that are never silently stale', 'Every metric certified and owned', 'Access that is reviewed and justified'],
    needs: ['Data health at a glance, with history', 'Failures that show on dashboards immediately', 'Rules as data, so thresholds change without a release', 'Access review and delegation I can defend'],
    features: [
      { title: 'Data health', text: 'Dataset refreshes, pipeline runs and data quality results in one place, with metric certification you can change and audit.', where: 'Me, Data health' },
      { title: 'Failure and recovery, demonstrated', text: 'Simulate a pipeline failure and watch dashboards turn stale through the same freshness path every figure uses, then recover.', where: 'Me, Data health' },
      { title: 'Exception rules engine', text: 'Rules are data. Change a threshold, add a rule, and exceptions are raised once per property that reads the dataset.', where: 'Me, Data health' },
      { title: 'Governance', text: 'Freshness classes, service notices, assumptions, glossary, lineage, integration contracts, source mappings and a governance scorecard.', where: 'Me, Governance' },
      { title: 'Access governance', text: 'Temporary delegation of at most 30 days decided by someone else, access review of inactive users and expiring grants, and four separate access domains.', where: 'Me, Access' },
      { title: 'Request metrics', text: 'Per-route request counts and timings, so you can see how the platform is behaving.', where: 'Me' },
    ],
  },
  {
    code: 'LEGAL_RISK', name: 'Legal, Risk and Compliance', subtext: 'Never miss an obligation, never expose a document', pose: 'security',
    intro: [
      'Your work is dates, owners and consequences. An obligation missed is a risk realised, and a document in the wrong hands is a different one.',
      'Campus Insights holds the legal obligation register as dates, owners and statuses only, never document content, scoped to the vehicles you are granted.',
    ],
    responsibilities: ['Track legal and compliance obligations', 'Make sure every obligation has an owner and a date', 'Review and approve sensitive reports', 'Monitor data health where risk is concerned'],
    goals: ['No obligation lapses unseen', 'Sensitive reports reviewed before release', 'A register that can be shown to an auditor'],
    needs: ['A single register with owners, dates and statuses', 'Evidence status, not the documents themselves', 'Approval rights for reports that leave the building', 'Confidential names handled correctly'],
    features: [
      { title: 'Licences, training and rules', text: 'Licences expiring, training below the floor and rule changes not yet assessed.', where: 'Me, then Reviews' },
      { title: 'The obligation register', text: 'Open and overdue obligations with owner, category, due date and evidence status, as Home and as its own tab. It holds dates, owners and statuses only, never document content.', where: 'Home and Legal' },
      { title: 'Ownership view', text: 'The ownership position beside the register, scoped to the vehicles you are granted, with amounts kept per currency.', where: 'Ownership' },
      { title: 'Report approval', text: 'Approve or reject reports before any export, with separation of duties: the author never approves their own.', where: 'Me' },
      { title: 'Confidential names', text: 'Legal entity names that are confidential show as Restricted to anyone without the right read grant.', where: 'Everywhere' },
      { title: 'Data health', text: 'See whether the datasets behind the register are current and certified.', where: 'Me, Data health' },
      { title: 'Risk and insurance', text: 'Coded incidents, overdue inspections, expiring policies and the risk register, with corrective actions.', where: 'Legal, then Risk and insurance' },
    ],
  },
]

/**
 * How Campus Insights meets a role's own priorities, drawn from the stakeholder strategy dossier (docs/CampusApartments_Stakeholder_...) and
 * reworded to be positive, plain and free of names. Only roles that dossier covers have an entry; `personaFitFor` returns undefined for the rest and
 * the page shows nothing extra. Every line describes something built (or a principle the build follows), never a claim about a real company.
 */
export interface PersonaFit {
  /** Short statements of the benefit, in the product's voice (the dossier's "strong phrases" and core message). */
  messages: readonly string[]
  /** What Campus Insights offers this role (the dossier's "what to pitch"). */
  offers: readonly string[]
  /** What it deliberately does not do, stated as a commitment (the dossier's "what to avoid"). */
  commitments: readonly string[]
  /** A question worth exploring together (the dossier's "best question to ask"). */
  questions: readonly string[]
  /** An encouraging, neutral way to begin and to take part. */
  start: readonly string[]
}

export const PERSONA_FIT: Readonly<Record<string, PersonaFit>> = {
  EXECUTIVE: {
    messages: [
      'Campus Insights turns existing operating data into a management advantage: faster, more consistent and better decisions across operations, asset management, finance and investment.',
      'It is a way to turn operating experience into a repeatable capability that grows more valuable as the portfolio grows.',
    ],
    offers: [
      'One shared set of definitions, so operations, asset management, finance and investment look at the same numbers',
      'Earlier visibility of what is drifting, with the property and the owner of the follow-up',
      'A line from underwriting to actual results, from leasing pace to property and portfolio performance, and from partner obligations to day-to-day work',
      'A small, measurable starting point with a clear decision to stop, revise or scale at the end',
      'Company-specific knowledge held in rules and definitions you control, not in one person\'s head',
    ],
    commitments: [
      'It leads with the decision, not the plumbing: the technical detail is there when you want it',
      'It makes no promise of a portfolio-wide return before a first use has proved itself',
      'It complements the systems of record you already run rather than asking you to replace them',
      'It describes what it measures, and says plainly when a figure is illustrative or not yet certified',
    ],
    questions: [
      'Where could better information and earlier action most improve your ability to grow the portfolio while protecting asset performance?',
      'Would a small, measurable first use, one that complements your systems of record and earns the right to expand through results, be strategically interesting?',
    ],
    start: [
      'Choose one decision that is slowed today by scattered or late information, and agree what a good result would look like.',
      'Invite one operating leader and one finance leader to shape it, so the first use belongs to the business.',
      'Set a review date at the start. Expand where the evidence supports it.',
    ],
  },
  COO: {
    messages: [
      'The system should make your people more effective, not replace the experience and relationships that make student housing different.',
      'The point is to connect what a property team is experiencing today with what asset management may otherwise see too late.',
    ],
    offers: [
      'Exceptions, not another wall of dashboards: the few properties and issues that need attention, ranked',
      'Early signs of slipping leasing pace, renewal gaps, ageing work orders, turn delays and unresolved issues',
      'A direct line from an operating condition to its likely resident or financial effect, with an owner and a due date for each exception',
      'Seasonality kept in view, so a normal swing is not treated as a problem',
      'Property teams keep working the way they do; the cockpit is for regional and portfolio leaders',
    ],
    commitments: [
      'Nobody on site has to log in to something new many times a day',
      'Not every movement in a measure is treated as an emergency: exceptions come from rules you can read and tune',
      'Winston explains and drafts; people decide. It is not a replacement for leasing or resident-facing staff',
      'It does not impose one property\'s way of working on all the others',
    ],
    questions: [
      'Which operating exceptions would you most like to see across the portfolio before a regional or property team has to escalate them by hand?',
      'Where is the biggest gap between what is happening at a property and the moment it shows up in the asset\'s financial results?',
    ],
    start: [
      'Pick one workflow to prove first, such as move-in readiness or leasing pace, and name who owns each kind of exception.',
      'Ask a regional leader, a property manager and a maintenance lead to try the first findings and say which are useful and which are noise.',
      'Measure the result in plain operating terms: readiness on time, time to act and work saved.',
    ],
  },
  FINANCE: {
    messages: [
      'Reconciled reporting, never a competing set of numbers: every figure names its period, currency, budget version and certification.',
    ],
    offers: [
      'Parts that add up to the total, a bridge that reconciles by category and a plain "provisional" when a month is not closed',
      'Earlier sight of revenue leakage, receivables ageing, expense variance and forecast drift',
      'Benefits kept apart: cash saved, loss avoided, revenue gained and staff time freed are never blended into one number',
      'Forecast accuracy and bias scored against what actually happened',
      'A scorecard agreed before a first use begins, so success is measured, not asserted',
    ],
    commitments: [
      'It does not treat spare capacity as payroll savings, or an occupancy gain as NOI without rent, expense and timing behind it',
      'It does not stand in for a market benchmark: your own property economics are the yardstick',
      'A summary written by Winston is not an accounting control. The figures and their calculation are the evidence',
    ],
    questions: [
      'Which reconciliations or recurring management-reporting tasks would need to improve for this to be worth the investment?',
    ],
    start: [
      'Agree the baseline and how value will be counted (cash, avoided loss, revenue or capacity) before anything is switched on.',
      'Pick the control totals the first figures should tie to, and check them together.',
      'Review the cost to run as well as the benefit, so the case is whole.',
    ],
  },
  ASSET_MANAGER: {
    messages: [
      'Every important finding is traceable to the underlying records and to a clearly defined calculation.',
    ],
    offers: [
      'The question answered first: what changed, why it matters and its likely financial consequence',
      'Properties compared on the same definitions, with market, asset, bed type and seasonal timing kept in view',
      'Early warnings tied to rent, occupancy, collections, expense and turn assumptions',
      'A route from any metric back to its source, and one business model shared by operations, asset management and finance',
      'Underwriting set beside what actually happened after acquisition and through operation',
    ],
    commitments: [
      'It uses the conventions you agree, and does not assume one definition of a measure fits every case',
      'It does not present a change in occupancy as extra NOI without the rent, expense, ownership and timing assumptions',
      'It does not offer an outside average as if it were your own internal benchmark',
      'Where data is a best guess, it says so on the page',
    ],
    questions: [
      'Which two or three operating indicators, seen earlier and trusted across the whole portfolio, would change the decisions you make?',
    ],
    start: [
      'Choose two or three indicators and agree their definitions with finance and operations, so everyone starts from one meaning.',
      'Open the lineage of the first ones and check it against records you know well.',
      'Bring the first findings to a portfolio review and note what they changed.',
    ],
  },
  DATA_ADMIN: {
    messages: [
      'Campus Insights is a controlled layer that respects the data and workflow foundation you already operate, while taking out some of the manual work of interpreting information across the portfolio.',
      'It is there to make your source-system investment more useful, not to create a parallel copy you have to keep clean.',
    ],
    offers: [
      'Reads from your systems of record and never writes to them; no site team re-enters anything',
      'Freshness, completeness and certification visible per dataset, so a stale figure announces itself',
      'Rules as data, with a source, a time and a version behind every exception',
      'Access you can defend: separate domains, time-limited delegation decided by a second person, and review of inactive users',
      'Winston with fixed, read-only tools, no free-form queries, and every action confirmed by a person',
      'Reconciliation to the reports you already trust, and mappings your team can check and correct',
    ],
    commitments: [
      'It does not change the configuration or structure of a source system',
      'It does not assume a field or endpoint is reliable until it has been checked against your reports',
      'It does not ask your team to create or keep manual exports',
      'Nothing is changed autonomously: no lease, balance, resident record or work order',
    ],
    questions: [
      'What would make a company-owned intelligence layer acceptable to you architecturally, one that adds value to your systems of record, adds no friction for property teams and keeps recommendations under human control?',
      'Which recurring reports and cross-property questions are hardest to answer today, and which data is safe and practical to bring in continuously within your limits?',
    ],
    start: [
      'Begin with a working session on which data domains are reliable and sensible to bring in first. The people who run the source systems know best, so their choices set the scope.',
      'Agree who supports it, how it is monitored, and where its boundaries sit, before it goes anywhere near production.',
      'Use Data health from the first day to see freshness and completeness, and to flag any assumption that does not hold.',
    ],
  },
  LEGAL_RISK: {
    messages: [
      'Data rights and risk controls come first: a clear data flow, a minimum of personal data and a person approving every consequential step.',
    ],
    offers: [
      'A register of dates, owners and statuses only, never the content of a document',
      'Resident accounts shown as codes and units, never names',
      'Access controls, an audit record of every state change and separation of duties on approvals',
      'Explicit limits on what Winston can read and do, with each answer naming its sources',
      'Confidential names shown as Restricted to anyone without the right grant',
    ],
    commitments: [
      'It does not assume internal use is covered by every vendor or partner term: those questions are written down first',
      'It does not give Winston broad access to personal or resident data',
      'It does not connect third-party integrations that have not been reviewed',
    ],
    questions: [],
    start: [
      'Review the data-flow description and the list of contract questions early, so nothing is built twice.',
      'Confirm which data the first use needs, and leave out the rest.',
      'Agree retention, audit and incident expectations in writing before production.',
    ],
  },
  DEVELOPMENT: {
    messages: [
      'Campus Insights can connect a project from underwriting to opening: cost and schedule while it is built, then performance against the plan once it is open.',
    ],
    offers: [
      'Cost and schedule for each project you are granted, with forecast at completion shown as a floor so it is never over-promised',
      'What was underwritten set beside what is happening, project by project',
      'Stage gates that run in order and pass on evidence, with a second person approving',
      'A slipping milestone turned into an owned action with a due date',
      'A clear view of when a project becomes operating beds, so leasing and readiness can plan for it',
    ],
    commitments: [
      'It does not claim a project is on track without the cost and schedule behind the statement',
      'It does not show you projects outside your own grants, whatever your regional or portfolio access',
      'It does not ask for a gate to be passed on a promise: evidence comes first',
      'It does not present a best-guess underwriting figure as a recorded one, and says where data is illustrative',
    ],
    questions: [
      'Where do cost, schedule or readiness surprises on a project reach you later than you would like, and what would you want to see earlier?',
    ],
    start: [
      'Choose one or two live projects and compare their underwriting with the current forecast, agreeing the definitions with finance.',
      'Agree which gate evidence you already keep, so recording it is light.',
      'Look at the hand-over from project to operations on one completed project, and note what the operating team needed to know sooner.',
    ],
  },
  INVESTOR_REPORTING: {
    messages: [
      'Campus Insights gives ownership reporting one consistent information layer: what was underwritten, what happened, and how it ties to the operating figures.',
    ],
    offers: [
      'Ownership position by vehicle, with currencies kept apart and never silently added',
      'Operating results on the same definitions finance uses, so a figure ties out the first time',
      'Underwritten assumptions compared with actual performance after acquisition and during operation',
      'Reports approved by someone other than the author before anything leaves, with the check repeated at run and at download',
      'Partner and university reporting on the same footing as owner reporting, so each can be traced to its source',
    ],
    commitments: [
      'It does not give a vehicle a value without a snapshot, and it does not guess one',
      'It does not mix currencies into a single total',
      'It does not use an external average as if it were your own result',
      'It does not show more in an export than the dashboard does, and it keeps you inside your own access domain',
    ],
    questions: [
      'Where would a consistent view of underwritten and actual results most improve what you can tell owners and partners, and how early?',
    ],
    start: [
      'Pick one or two vehicles and tie the position and operating figures to the last report that went out, noting any difference.',
      'Agree with finance which figures are the control totals for owner reporting.',
      'Treat acquisition and post-acquisition comparison as a next step once the first reports tie out.',
    ],
  },
}

export const personaFitFor = (code: string | null | undefined): PersonaFit | undefined => (code ? PERSONA_FIT[code] : undefined)

/** The roles the seed gives `AI.USE` (db/seed/01-synthetic-seed.sql); a test keeps this in step. The others get page help without questions. */
export const WINSTON_ASKING_ROLES: readonly string[] = ['EXECUTIVE', 'COO', 'FINANCE', 'ASSET_MANAGER', 'REGIONAL_MANAGER', 'PROPERTY_MANAGER', 'LEASING_MANAGER', 'ANALYST', 'FACILITIES', 'PROCUREMENT', 'DEVELOPMENT', 'MARKETING']

/** What Winston does for a role, listing only what that role has. */
export const winstonFor = (code: string): readonly string[] => [
  'Open Winston from the top bar on any page for a walk-through of what is there.',
  ...(WINSTON_ASKING_ROLES.includes(code) ? ['Ask a question in plain words, or use the Explain button on a headline figure. Every answer names its sources.'] : []),
  'Where your role allows, Winston can prepare a step such as a note or an action. Nothing happens until you confirm it.',
]

/** The calculating tools listed "For your role" in the Tools drawer, by name; a test keeps this in step with the server's catalogue. */
export const ROLE_TOOLS: Readonly<Record<string, readonly string[]>> = {
  EXECUTIVE: ['Beds to target', 'Quick what-if', 'Compare properties', 'Beds per student', 'Price at a cap rate', 'Storm loss', 'Range from the miss record', 'Seeded against simulated', 'Cost of chosen levers', 'Quarter summary', 'Found but not acted on', 'Distance from threshold', 'Days open and history', 'Open work by property', 'Gap to yardstick', 'What would move it', 'Trend check', 'Beds to reach the average', 'Offline bed cost', 'Target sanity check', 'Past-error band on the baseline', 'What changed between two dates', 'Agenda timer', 'Carried topics', 'Pre-read', 'When would I hear', 'Shares expiring or waiting', 'Compare two snapshots', 'What changed since', 'Weekly note draft', 'Decisions with no or late action', 'Ratio of sums checker', 'Gap to best', 'Delegations expiring', 'Coverage gaps and concentration', 'If someone is away', 'Next runs and expiring downloads', 'Recipient problems', 'Deal against comparable sales', 'Diligence readiness', 'Open items here', 'Who do I ask', "This record's clock", 'Record brief', 'Clear my queue', 'Plan my week', 'What my absence would leave open', 'Will these finish', 'Open load by due week', 'Overdue chase', 'Did it work yet', 'What slips if the date moves', 'Status update draft', 'Case ageing by stage', 'Stake at risk', 'Days in each stage', 'Case summary', 'Exposure ranking', 'Repeat finder', 'Nobody owns these', 'Days waiting and exposure', 'Similar before and what worked', 'Will it finish', 'Slow steps against last time', 'Back-plan from a start date', 'Finish forecast', 'Late property chase', 'What is missing', "Did last period's plan show up", 'Weighted options', 'Votes in and days left', 'Calibration for this kind', 'Minute draft', 'Confirmation gap', 'Notice lead time', 'Unanswered questions', 'Report clock and overdue tasks', 'Incident handover summary', 'Unfilled roles', 'Who is not yet covered', 'Plain reading check', 'Arrivals left against cover', 'Carry over', 'Shift brief', 'Units not checked lately', 'Repeat findings', 'Place brief', 'Quiet places', 'Thread to action', 'Crunch weeks', 'Working days to each date', 'Knock-on to action', 'Reply clock', 'Weight per receiver', 'Review due', 'Duties with no note', 'Oldest and soonest needed'],
  COO: ['Beds to target', 'Quick what-if', 'Compare properties', 'Backlog burn-down', 'Turn capacity', 'Move-in readiness', 'Overtime or hire', 'Move weekend staffing', 'Fees kept', 'Storm loss', 'Missed-date exposure', 'Opening slip', 'Threshold finder', 'Trigger check', 'Range from the miss record', 'Seeded against simulated', 'Cost of chosen levers', 'Quarter summary', 'Found but not acted on', 'Distance from threshold', 'Days open and history', 'Open work by property', 'Gap to yardstick', 'What would move it', 'Trend check', 'Beds to reach the average', 'Renewal target', 'Offline bed cost', 'Capacity reconcile', 'Target sanity check', 'Past-error band on the baseline', 'Saved scenarios side by side', 'What changed between two dates', 'Agenda timer', 'Carried topics', 'Pre-read', 'When would I hear', 'Shares expiring or waiting', 'Compare two snapshots', 'What changed since', 'Weekly note draft', 'Decisions with no or late action', 'Ratio of sums checker', 'Gap to best', 'Delegations expiring', 'Coverage gaps and concentration', 'If someone is away', 'Next runs and expiring downloads', 'Recipient problems', 'Notice date and fee at stake', 'Margin to pass a measure', 'Punch burn-down', 'Critical item float', 'Fallback cost of late units', 'SLA recovery rate', 'Triage order', 'Preventive catch-up', 'Replacement plan under a yearly cap', 'Daily target by stage', 'Split open units across vendors', 'At-risk call list', 'Vendor quality sheet', 'Review queue age and pace', 'Days saved by one faster step', 'Acknowledgements to chase', 'Open items here', 'Who do I ask', "This record's clock", 'Record brief', 'Where to look first', 'My review queue', 'Coverage if vacancies fill', 'Work per person after a hire', 'Payroll effect of filling vacancies', 'Score after a mitigation', 'Claims against premium', 'Relocation capacity', 'Drill and plan calendar', 'Central move effect', 'Queue rebalance trial', 'Hit rate at a new target', 'Sample size and pass threshold', 'Test plan for the untested', 'Clear my queue', 'Plan my week', 'What my absence would leave open', 'Will these finish', 'Open load by due week', 'Overdue chase', 'Did it work yet', 'What slips if the date moves', 'Status update draft', 'Case ageing by stage', 'Stake at risk', 'Days in each stage', 'Case summary', 'Exposure ranking', 'Repeat finder', 'Nobody owns these', 'Days waiting and exposure', 'Similar before and what worked', 'Will it finish', 'Slow steps against last time', 'Back-plan from a start date', 'Finish forecast', 'Late property chase', 'What is missing', "Did last period's plan show up", 'Weighted options', 'Votes in and days left', 'Calibration for this kind', 'Minute draft', 'Confirmation gap', 'Notice lead time', 'Unanswered questions', 'Report clock and overdue tasks', 'Incident handover summary', 'Unfilled roles', 'Who is not yet covered', 'Plain reading check', 'Arrivals left against cover', 'Carry over', 'Shift brief', 'Units not checked lately', 'Repeat findings', 'Place brief', 'Quiet places', 'Thread to action', 'Crunch weeks', 'Working days to each date', 'Knock-on to action', 'Reply clock', 'Weight per receiver', 'Review due', 'Duties with no note', 'Oldest and soonest needed'],
  FINANCE: ['NOI sensitivity', 'Covenant headroom', 'Variance commentary', 'Close check', 'Collections what-if', 'Payment plan', 'Refinance check', 'Billing put-right', 'Deposit deadline clock', 'Thirteen-week cash', 'Appeal value', 'Cash stress', 'Price at a cap rate', 'Distance from threshold', 'Days open and history', 'Run-rate year end', 'Last closed month in brief', 'Account what-if', 'Explain this branch', 'Recover a share of the gap', 'Watchlist distance', 'Agenda timer', 'Carried topics', 'Pre-read', 'When would I hear', 'Shares expiring or waiting', 'Compare two snapshots', 'What changed since', 'Weekly note draft', 'Decisions with no or late action', 'Ratio of sums checker', 'Delegations expiring', 'Coverage gaps and concentration', 'If someone is away', 'Lease bridge', 'Back-bill or write off', 'Missing cover message', 'Instalments around the aid date', 'Autopay target effect', 'Processing cost by method', 'Payback ranking', 'Contingency against completion', 'Loan maturity ladder', 'Budget driver trial', 'Variance per bed', 'Accrual gap', 'Past appeal results applied', 'Filing countdown', 'Transfer finder', 'Reserve draw room', 'Rate rise cost', 'Deal against comparable sales', 'Diligence readiness', 'Chase list for your calls', "Next month's buckets at recent roll rates", 'Sample size and pass threshold', 'Test plan for the untested', 'Clear my queue', 'Plan my week', 'What my absence would leave open', 'Will these finish', 'Open load by due week', 'Overdue chase', 'Did it work yet', 'What slips if the date moves', 'Status update draft', 'Case ageing by stage', 'Stake at risk', 'Days in each stage', 'Case summary', 'Exposure ranking', 'Repeat finder', 'Nobody owns these', 'Days waiting and exposure', 'Similar before and what worked', 'Will it finish', 'Slow steps against last time', 'Back-plan from a start date', 'Finish forecast', 'Late property chase', 'Variance facts per slot', 'What is missing', "Did last period's plan show up", 'Weighted options', 'Votes in and days left', 'Calibration for this kind', 'Minute draft', 'Confirmation gap', 'Notice lead time', 'Unanswered questions', 'Report clock and overdue tasks', 'Incident handover summary', 'Unfilled roles', 'Arrivals left against cover', 'Carry over', 'Shift brief', 'Place brief', 'Quiet places', 'Thread to action', 'Crunch weeks', 'Working days to each date', 'Knock-on to action', 'Reply clock', 'Weight per receiver', 'Review due', 'Duties with no note', 'Oldest and soonest needed'],
  ASSET_MANAGER: ['Rent and concession', 'Quick what-if', 'NOI sensitivity', 'Covenant headroom', 'Value at a cap rate', 'Budget headroom', 'Property visit sheet', 'Rate change check', 'Repair or replace', 'Utility saving', 'Beds per student', 'Refinance check', 'Renewal offer price', 'Billing put-right', 'Thirteen-week cash', 'Add-on price', 'Appeal value', 'Cash stress', 'Price at a cap rate', 'Energy penalty', 'Hold or sell', 'Range from the miss record', 'Seeded against simulated', 'Cost of chosen levers', 'Quarter summary', 'Found but not acted on', 'Distance from threshold', 'Days open and history', 'Open work by property', 'Gap to yardstick', 'What would move it', 'Trend check', 'Capacity reconcile', 'Expiring document records', 'Run-rate year end', 'Last closed month in brief', 'Account what-if', 'Per bed against portfolio', 'Explain this branch', 'Recover a share of the gap', 'Watchlist distance', 'Payback on an improvement', 'Underwriting variance with a change', 'Saved scenarios side by side', 'Agenda timer', 'Carried topics', 'Pre-read', 'When would I hear', 'Shares expiring or waiting', 'Compare two snapshots', 'What changed since', 'Weekly note draft', 'Decisions with no or late action', 'Ratio of sums checker', 'Delegations expiring', 'Coverage gaps and concentration', 'If someone is away', 'Next runs and expiring downloads', 'Recipient problems', 'Lease bridge', 'Back-bill or write off', 'Missing cover message', 'Instalments around the aid date', 'Autopay target effect', 'Processing cost by method', 'Money waiting to be billed', 'Waiting list against stock', 'Payback ranking', 'Contingency against completion', 'Loan maturity ladder', 'Budget driver trial', 'Variance per bed', 'Accrual gap', 'Past appeal results applied', 'Filing countdown', 'Transfer finder', 'Reserve draw room', 'Rate rise cost', 'Deal against comparable sales', 'Diligence readiness', 'Move work to the median vendor', 'Spend concentration', 'Whole-plan revenue mix', 'Concession burn and cap date', 'Agreement brief', 'Delivery needed per commitment', 'DPI and unfunded trend', 'Open items here', 'Who do I ask', "This record's clock", 'Record brief', 'Price, occupancy and use bridge', 'Overage split per account', 'Tariff change trial', 'Project payback with penalty avoided', 'Intensity cut needed', 'Clear my queue', 'Plan my week', 'What my absence would leave open', 'Will these finish', 'Open load by due week', 'Overdue chase', 'Did it work yet', 'What slips if the date moves', 'Status update draft', 'Case ageing by stage', 'Stake at risk', 'Days in each stage', 'Case summary', 'Exposure ranking', 'Repeat finder', 'Nobody owns these', 'Days waiting and exposure', 'Similar before and what worked', 'Will it finish', 'Slow steps against last time', 'Back-plan from a start date', 'Finish forecast', 'Late property chase', 'Variance facts per slot', 'What is missing', "Did last period's plan show up", 'Weighted options', 'Votes in and days left', 'Calibration for this kind', 'Minute draft', 'Confirmation gap', 'Notice lead time', 'Unanswered questions', 'Report clock and overdue tasks', 'Incident handover summary', 'Unfilled roles', 'Arrivals left against cover', 'Carry over', 'Shift brief', 'Units not checked lately', 'Repeat findings', 'Place brief', 'Quiet places', 'Thread to action', 'Crunch weeks', 'Working days to each date', 'Knock-on to action', 'Reply clock', 'Weight per receiver', 'Review due', 'Duties with no note', 'Oldest and soonest needed'],
  REGIONAL_MANAGER: ['Beds to target', 'Quick what-if', 'Compare properties', 'NOI sensitivity', 'Property visit sheet', 'Rate change check', 'Payment plan', 'Overtime or hire', 'Billing put-right', 'Re-let value', 'Deposit deadline clock', 'Add-on price', 'Fees kept', 'Renewal runway', 'Threshold finder', 'Trigger check', 'Range from the miss record', 'Seeded against simulated', 'Cost of chosen levers', 'Quarter summary', 'Found but not acted on', 'Distance from threshold', 'Days open and history', 'Open work by property', 'Gap to yardstick', 'What would move it', 'Trend check', 'Beds to reach the average', 'Renewal target', 'Funnel stage leak', 'Offline bed cost', 'Availability runway by floor plan', 'Capacity reconcile', 'Target sanity check', 'Expiring document records', 'Run-rate year end', 'Last closed month in brief', 'Account what-if', 'Per bed against portfolio', 'Explain this branch', 'Recover a share of the gap', 'Past-error band on the baseline', 'Saved scenarios side by side', 'What changed between two dates', 'Agenda timer', 'Carried topics', 'Pre-read', 'When would I hear', 'Shares expiring or waiting', 'Compare two snapshots', 'What changed since', 'Weekly note draft', 'Decisions with no or late action', 'Ratio of sums checker', 'Gap to best', 'Delegations expiring', 'Coverage gaps and concentration', 'If someone is away', 'Next runs and expiring downloads', 'Recipient problems', 'Lease bridge', 'Back-bill or write off', 'Missing cover message', 'Money waiting to be billed', 'Waiting list against stock', 'Budget driver trial', 'Variance per bed', 'Notice date and fee at stake', 'Margin to pass a measure', 'SLA recovery rate', 'Move work to the median vendor', 'Triage order', 'Preventive catch-up', 'Replacement plan under a yearly cap', 'Daily target by stage', 'Split open units across vendors', 'At-risk call list', 'Vendor quality sheet', 'Review queue age and pace', 'Spend concentration', 'Days saved by one faster step', 'Whole-plan revenue mix', 'Concession burn and cap date', 'Spend for N leases by channel', 'Chase list for your calls', "Next month's buckets at recent roll rates", 'Acknowledgements to chase', 'Send date from due days', 'Open items here', 'Who do I ask', "This record's clock", 'Record brief', 'Where to look first', 'My review queue', 'Reply cover by arrival hour', 'Clear-down plan', 'Topic against usual', 'Cost per attendee', 'Gap-month filler', 'Turnout beside renewal', 'Spare-slot finder', 'Extra slots needed', 'Units for the unplaced', 'Who fits this unit', 'Building repeat rate', 'Follow-up week plan', 'Work plan', 'Time to clear findings', 'Property findings sheet', 'Gap to median', 'Why the rank moved', 'Peer pick', 'Coverage if vacancies fill', 'Work per person after a hire', 'Payroll effect of filling vacancies', 'People to train for the floor', 'Sign-off readiness', 'Central move effect', 'Queue rebalance trial', 'Hit rate at a new target', 'Clear my queue', 'Plan my week', 'What my absence would leave open', 'Will these finish', 'Open load by due week', 'Overdue chase', 'Did it work yet', 'What slips if the date moves', 'Status update draft', 'Case ageing by stage', 'Stake at risk', 'Days in each stage', 'Case summary', 'Exposure ranking', 'Repeat finder', 'Nobody owns these', 'Days waiting and exposure', 'Similar before and what worked', 'Will it finish', 'Slow steps against last time', 'Back-plan from a start date', 'Finish forecast', 'Late property chase', 'Variance facts per slot', 'What is missing', "Did last period's plan show up", 'Weighted options', 'Votes in and days left', 'Calibration for this kind', 'Minute draft', 'Confirmation gap', 'Notice lead time', 'Unanswered questions', 'Report clock and overdue tasks', 'Incident handover summary', 'Unfilled roles', 'Who is not yet covered', 'Plain reading check', 'Arrivals left against cover', 'Carry over', 'Shift brief', 'Units not checked lately', 'Repeat findings', 'Place brief', 'Quiet places', 'Thread to action', 'Crunch weeks', 'Working days to each date', 'Knock-on to action', 'Reply clock', 'Weight per receiver', 'Review due', 'Duties with no note', 'Oldest and soonest needed'],
  PROPERTY_MANAGER: ['Beds to target', 'Rent and concession', 'Funnel back-solver', 'Backlog burn-down', 'Turn capacity', 'Property visit sheet', 'Rate change check', 'Payment plan', 'Move-in readiness', 'Repair or replace', 'Utility saving', 'Overtime or hire', 'Lead follow-up plan', 'Renewal offer price', 'Screening queue', 'Re-let value', 'Bed filling', 'Deposit deadline clock', 'Add-on price', 'Summer block', 'Move weekend staffing', 'Storm loss', 'Renewal runway', 'Replacement budget', 'Reorder point', 'Total monthly cost', 'Opening slip', 'Range from the miss record', 'Seeded against simulated', 'Cost of chosen levers', 'Quarter summary', 'Found but not acted on', 'Distance from threshold', 'Days open and history', 'Open work by property', 'Gap to yardstick', 'What would move it', 'Trend check', 'Beds to reach the average', 'Renewal target', 'Funnel stage leak', 'Offline bed cost', 'Availability runway by floor plan', 'Capacity reconcile', 'Target sanity check', 'Expiring document records', 'What changed between two dates', 'Agenda timer', 'Carried topics', 'Pre-read', 'When would I hear', 'Shares expiring or waiting', 'Compare two snapshots', 'What changed since', 'Weekly note draft', 'Decisions with no or late action', 'Ratio of sums checker', 'Delegations expiring', 'Coverage gaps and concentration', 'If someone is away', 'Money waiting to be billed', 'Waiting list against stock', 'Punch burn-down', 'Critical item float', 'Fallback cost of late units', 'Order quantity and transfer source', 'Turn kit shortfall', 'Unclaimed warranty sheet', 'Bulk-buy saving', 'SLA recovery rate', 'Triage order', 'Preventive catch-up', 'Replacement plan under a yearly cap', 'Daily target by stage', 'Split open units across vendors', 'At-risk call list', 'Vendor quality sheet', 'Review queue age and pace', 'Days saved by one faster step', 'Whole-plan revenue mix', 'Concession burn and cap date', 'Chase list for your calls', "Next month's buckets at recent roll rates", 'Acknowledgements to chase', 'Send date from due days', 'Open items here', 'Who do I ask', "This record's clock", 'Record brief', 'Where to look first', 'My review queue', 'Reply cover by hour', 'Lost-lead reasons', 'Signed per 100 inquiries', 'Offer break-even', 'Offer deadline ladder', 'Acceptance needed', 'Quote builder', 'Turn overlap', 'Slowest check', 'Document request wording', 'Cost of an empty week', 'No-show window', 'Waiver cost', 'Rent gap to surveys', 'Deliveries by distance', 'Projects against enrolment', 'Cost per tour and lease', 'Leads per attendee', 'Move-out reasons in rent', 'Stars needed', 'Reply workload', 'Response skeleton', 'Beds touched by a rule change', 'Event cover sheet', 'Deposit lag in beds', 'Listing fee disclosure', 'Effect of retiring a fee', 'Reply cover by arrival hour', 'Clear-down plan', 'Topic against usual', 'Cost per attendee', 'Gap-month filler', 'Turnout beside renewal', 'Spare-slot finder', 'Extra slots needed', 'Units for the unplaced', 'Who fits this unit', 'Statement preview', 'Deduction mix', 'Due-date clock', 'Workload by stage', 'Building repeat rate', 'Follow-up week plan', 'Work plan', 'Time to clear findings', 'Property findings sheet', 'Gap to median', 'Why the rank moved', 'Peer pick', 'Price, occupancy and use bridge', 'Overage split per account', 'Tariff change trial', 'Repeat units', 'Treatment days', 'Building order for replacement', 'Credit owed by provider', 'Days to recover uptime target', 'Resident notice draft', 'Unreturned key charges', 'Patrol hours short', 'Door fault ageing', 'Coverage if vacancies fill', 'Work per person after a hire', 'Payroll effect of filling vacancies', 'Score after a mitigation', 'Claims against premium', 'Relocation capacity', 'Drill and plan calendar', 'People to train for the floor', 'Sign-off readiness', 'Clear my queue', 'Plan my week', 'What my absence would leave open', 'Will these finish', 'Open load by due week', 'Overdue chase', 'Did it work yet', 'What slips if the date moves', 'Status update draft', 'Case ageing by stage', 'Stake at risk', 'Days in each stage', 'Case summary', 'Exposure ranking', 'Repeat finder', 'Nobody owns these', 'Days waiting and exposure', 'Similar before and what worked', 'Will it finish', 'Slow steps against last time', 'Back-plan from a start date', 'Finish forecast', 'Late property chase', 'What is missing', "Did last period's plan show up", 'Weighted options', 'Votes in and days left', 'Calibration for this kind', 'Minute draft', 'Confirmation gap', 'Notice lead time', 'Unanswered questions', 'Report clock and overdue tasks', 'Incident handover summary', 'Unfilled roles', 'Who is not yet covered', 'Plain reading check', 'Arrivals left against cover', 'Carry over', 'Shift brief', 'Units not checked lately', 'Repeat findings', 'Place brief', 'Quiet places', 'Thread to action', 'Crunch weeks', 'Working days to each date', 'Knock-on to action', 'Reply clock', 'Weight per receiver', 'Review due', 'Duties with no note', 'Oldest and soonest needed'],
  LEASING_MANAGER: ['Beds to target', 'Rent and concession', 'Funnel back-solver', 'Quick what-if', 'Rate change check', 'Lead follow-up plan', 'Renewal offer price', 'Screening queue', 'Re-let value', 'Summer block', 'Total monthly cost', 'Opening slip', 'Seeded against simulated', 'Cost of chosen levers', 'Distance from threshold', 'Days open and history', 'Open work by property', 'Gap to yardstick', 'What would move it', 'Trend check', 'Beds to reach the average', 'Renewal target', 'Funnel stage leak', 'Availability runway by floor plan', 'Past-error band on the baseline', 'What changed between two dates', 'Agenda timer', 'Carried topics', 'Pre-read', 'When would I hear', 'Shares expiring or waiting', 'Compare two snapshots', 'What changed since', 'Weekly note draft', 'Decisions with no or late action', 'Ratio of sums checker', 'Delegations expiring', 'Coverage gaps and concentration', 'If someone is away', 'Punch burn-down', 'Critical item float', 'Fallback cost of late units', 'Whole-plan revenue mix', 'Concession burn and cap date', 'Spend for N leases by channel', 'Acknowledgements to chase', 'Send date from due days', 'Open items here', 'Who do I ask', "This record's clock", 'Record brief', 'Where to look first', 'My review queue', 'Reply cover by hour', 'Lost-lead reasons', 'Signed per 100 inquiries', 'Offer break-even', 'Offer deadline ladder', 'Acceptance needed', 'Quote builder', 'Turn overlap', 'Slowest check', 'Document request wording', 'Cost of an empty week', 'No-show window', 'Waiver cost', 'Rent gap to surveys', 'Deliveries by distance', 'Projects against enrolment', 'Cost per tour and lease', 'Leads per attendee', 'Move-out reasons in rent', 'Stars needed', 'Reply workload', 'Response skeleton', 'Beds touched by a rule change', 'Event cover sheet', 'Deposit lag in beds', 'Listing fee disclosure', 'Effect of retiring a fee', 'Statement preview', 'Deduction mix', 'Clear my queue', 'Plan my week', 'What my absence would leave open', 'Will these finish', 'Open load by due week', 'Overdue chase', 'Did it work yet', 'What slips if the date moves', 'Status update draft', 'Case ageing by stage', 'Stake at risk', 'Days in each stage', 'Case summary', 'Exposure ranking', 'Repeat finder', 'Nobody owns these', 'Days waiting and exposure', 'Similar before and what worked', 'Will it finish', 'Slow steps against last time', 'Back-plan from a start date', 'Finish forecast', 'Late property chase', 'What is missing', "Did last period's plan show up", 'Weighted options', 'Votes in and days left', 'Calibration for this kind', 'Minute draft', 'Confirmation gap', 'Notice lead time', 'Unanswered questions', 'Report clock and overdue tasks', 'Incident handover summary', 'Unfilled roles', 'Who is not yet covered', 'Plain reading check', 'Arrivals left against cover', 'Carry over', 'Shift brief', 'Units not checked lately', 'Repeat findings', 'Place brief', 'Quiet places', 'Thread to action', 'Crunch weeks', 'Working days to each date', 'Knock-on to action', 'Reply clock', 'Weight per receiver', 'Review due', 'Duties with no note', 'Oldest and soonest needed'],
  ANALYST: ['Funnel back-solver', 'Quick what-if', 'Compare properties', 'Range from the miss record', 'Quarter summary', 'Found but not acted on', 'Distance from threshold', 'Days open and history', 'Past-error band on the baseline', 'Saved scenarios side by side', 'What changed between two dates', 'Agenda timer', 'Carried topics', 'Pre-read', 'When would I hear', 'Shares expiring or waiting', 'Compare two snapshots', 'What changed since', 'Weekly note draft', 'Decisions with no or late action', 'Ratio of sums checker', 'Gap to best', 'Delegations expiring', 'Coverage gaps and concentration', 'If someone is away', 'Next runs and expiring downloads', 'Recipient problems', 'Open items here', 'Who do I ask', "This record's clock", 'Record brief', 'Clear my queue', 'Plan my week', 'What my absence would leave open', 'Will these finish', 'Open load by due week', 'Overdue chase', 'Did it work yet', 'What slips if the date moves', 'Status update draft', 'Case ageing by stage', 'Stake at risk', 'Days in each stage', 'Case summary', 'Exposure ranking', 'Repeat finder', 'Nobody owns these', 'Days waiting and exposure', 'Similar before and what worked', 'Will it finish', 'Slow steps against last time', 'Back-plan from a start date', 'Finish forecast', 'Late property chase', 'What is missing', "Did last period's plan show up", 'Weighted options', 'Votes in and days left', 'Calibration for this kind', 'Minute draft', 'Confirmation gap', 'Notice lead time', 'Unanswered questions', 'Report clock and overdue tasks', 'Incident handover summary', 'Unfilled roles', 'Arrivals left against cover', 'Carry over', 'Shift brief', 'Units not checked lately', 'Repeat findings', 'Place brief', 'Quiet places', 'Thread to action', 'Crunch weeks', 'Working days to each date', 'Knock-on to action', 'Reply clock', 'Weight per receiver', 'Review due', 'Duties with no note', 'Oldest and soonest needed'],
  MARKETING: ['Funnel back-solver', 'Move marketing budget', 'Beds per student', 'Total monthly cost', 'Spend for N leases by channel', 'Rent gap to surveys', 'Deliveries by distance', 'Projects against enrolment', 'Cost per tour and lease', 'Leads per attendee', 'Move-out reasons in rent', 'Stars needed', 'Reply workload', 'Response skeleton', 'Beds touched by a rule change', 'Event cover sheet', 'Deposit lag in beds', 'Listing fee disclosure', 'Effect of retiring a fee'],
  UNIVERSITY_PARTNERSHIP: ['Deadline radar', 'Beds per student', 'Agreement brief', 'Delivery needed per commitment'],
  FACILITIES: ['Backlog burn-down', 'Turn capacity', 'Move-in readiness', 'Repair or replace', 'Utility saving', 'Overtime or hire', 'Move weekend staffing', 'Energy penalty', 'Replacement budget', 'Reorder point', 'Distance from threshold', 'Days open and history', 'Agenda timer', 'Carried topics', 'Pre-read', 'When would I hear', 'Shares expiring or waiting', 'What changed since', 'Weekly note draft', 'Decisions with no or late action', 'Ratio of sums checker', 'Delegations expiring', 'Coverage gaps and concentration', 'If someone is away', 'Order quantity and transfer source', 'Turn kit shortfall', 'Unclaimed warranty sheet', 'Bulk-buy saving', 'SLA recovery rate', 'Triage order', 'Preventive catch-up', 'Replacement plan under a yearly cap', 'Daily target by stage', 'Split open units across vendors', 'At-risk call list', 'Vendor quality sheet', 'Review queue age and pace', 'Days saved by one faster step', 'Price, occupancy and use bridge', 'Overage split per account', 'Tariff change trial', 'Project payback with penalty avoided', 'Intensity cut needed', 'Repeat units', 'Treatment days', 'Building order for replacement', 'Credit owed by provider', 'Days to recover uptime target', 'Resident notice draft', 'Unreturned key charges', 'Patrol hours short', 'Door fault ageing', 'Coverage if vacancies fill', 'Work per person after a hire', 'Payroll effect of filling vacancies', 'Clear my queue', 'Plan my week', 'What my absence would leave open', 'Will these finish', 'Open load by due week', 'Overdue chase', 'Did it work yet', 'What slips if the date moves', 'Status update draft', 'Case ageing by stage', 'Stake at risk', 'Days in each stage', 'Case summary', 'Exposure ranking', 'Repeat finder', 'Nobody owns these', 'Days waiting and exposure', 'Similar before and what worked', 'Will it finish', 'Slow steps against last time', 'Back-plan from a start date', 'Finish forecast', 'Late property chase', 'What is missing', "Did last period's plan show up", 'Weighted options', 'Votes in and days left', 'Calibration for this kind', 'Minute draft', 'Confirmation gap', 'Notice lead time', 'Unanswered questions', 'Report clock and overdue tasks', 'Incident handover summary', 'Unfilled roles', 'Arrivals left against cover', 'Carry over', 'Shift brief', 'Units not checked lately', 'Repeat findings', 'Place brief', 'Quiet places', 'Thread to action', 'Crunch weeks', 'Working days to each date', 'Knock-on to action', 'Reply clock', 'Weight per receiver', 'Review due', 'Duties with no note', 'Oldest and soonest needed'],
  PROCUREMENT: ['Variance commentary', 'Vendor review sheet', 'Deadline radar', 'Contract renewal', 'Replacement budget', 'Reorder point', 'Who approves this purchase', 'Duplicate invoice check', 'Budget after a purchase', 'Value per bed against median', 'Order quantity and transfer source', 'Turn kit shortfall', 'Unclaimed warranty sheet', 'Bulk-buy saving', 'Move work to the median vendor', 'Spend concentration'],
  DEVELOPMENT: ['Budget headroom', 'Gate readiness', 'Deadline radar', 'Beds per student', 'Price at a cap rate', 'Opening slip', 'Schedule slip and next gate', 'Payback ranking', 'Contingency against completion', 'Deal against comparable sales', 'Diligence readiness', 'Punch burn-down', 'Critical item float', 'Fallback cost of late units'],
  INVESTOR_REPORTING: ['Capital position', 'DPI and unfunded trend'],
  DATA_ADMIN: ['What does this dataset touch?', 'Threshold finder', 'Trigger check', 'Delivery failures by cause', 'Reviews per week to finish', 'Certification runway', 'Freshness headroom', 'Backlog and hours to clear', 'Delivery failure triage', 'Noisy rules', 'Threshold what-if', 'Changed from default', 'Simulator watch list', 'Shift digest', 'Time saved at a typed rate', 'Low-acceptance proposals', 'Freshness and certification blockers', 'Recovery order by screens affected'],
  LEGAL_RISK: ['Deadline radar', 'Capital position', 'Storm loss', 'Renewal runway', 'Missed-date exposure', 'Agreement brief', 'Delivery needed per commitment', 'DPI and unfunded trend', 'Owner load by month', 'Freshness and certification blockers', 'Recovery order by screens affected', 'Score after a mitigation', 'Claims against premium', 'Drill and plan calendar', 'People to train for the floor', 'Sign-off readiness', 'Sample size and pass threshold', 'Test plan for the untested'],
}

/** What the Tools drawer does for a role. */
export const toolsFor = (code: string): readonly string[] => [
  'Open Tools from the top bar (or press Alt+T) for a calculator, a term clock, the working behind a figure and a briefing you can copy.',
  ...(ROLE_TOOLS[code]?.length ? [`For your role: ${ROLE_TOOLS[code].join(', ')}.`] : []),
  'Tools read only what you can already see and change nothing. Pin the ones you use most.',
]

/** What each role that holds DATASCOPE.USE can explore, naming only datasets its other permissions open (db/seed/127-datascope-access.sql). */
const DATASCOPE_WHAT: Readonly<Record<string, string>> = {
  EXECUTIVE: 'occupancy, leasing, renewals, maintenance, staffing and safety incidents',
  COO: 'occupancy, leasing, unit turns, maintenance, resident service, staffing and safety',
  FINANCE: 'operating results against budget and forecast, receivables and occupancy',
  ASSET_MANAGER: 'operating results, occupancy, leasing, turns and capital projects',
  REGIONAL_MANAGER: 'operating results, occupancy, leasing, turns, maintenance, staffing and safety',
  PROPERTY_MANAGER: 'occupancy, leasing, turns, maintenance, resident service, staffing and safety',
  LEASING_MANAGER: 'the leasing funnel, renewal cohorts, leases, marketing spend and maintenance',
  ANALYST: 'operating results, the leasing funnel, renewal cohorts, occupancy and maintenance',
  MARKETING: 'the leasing funnel, marketing spend, leases, renewals and occupancy',
  FACILITIES: 'maintenance work, unit turns, resident service requests and staffing',
  PROCUREMENT: 'maintenance work by vendor, operating results and receivables',
  DEVELOPMENT: 'capital projects and milestones, operating results and maintenance',
  LEGAL_RISK: 'safety incidents, inspections and occupancy',
}
const datascopeFeature = (what: string): PersonaFeature => ({ group: 'Dig into the data', title: 'DataScope', text: `Rearrange ${what}: break it down by another field, filter it, step into a row and see it as a table or a chart. Start from a ready question, or press Break Down beside a figure.`, where: 'Home quick tasks' })

export const PERSONA_INTROS: readonly PersonaIntro[] = BASE_INTROS.map((base) => {
  const what = DATASCOPE_WHAT[base.code]
  const p = what ? { ...base, features: [...base.features, datascopeFeature(what)] } : base
  const more = PERSONA_EXPANSION[p.code]
  return more ? { ...p, responsibilities: [...p.responsibilities, ...more.responsibilities], needs: [...p.needs, ...more.needs], features: [...p.features.filter((f) => !more.features.some((m) => m.title === f.title)), ...more.features] } : p
})

/** The features under their headings, in the order the headings first appear; those with no group are the essentials, first. */
export function featureGroups(features: readonly PersonaFeature[]): { title: string; features: PersonaFeature[] }[] {
  const groups = new Map<string, PersonaFeature[]>()
  for (const f of features) {
    const title = f.group ?? 'The essentials'
    groups.set(title, [...(groups.get(title) ?? []), f])
  }
  return [...groups].map(([title, list]) => ({ title, features: list }))
}

export const personaIntroFor = (code: string | null | undefined): PersonaIntro | undefined =>
  code ? PERSONA_INTROS.find((p) => p.code === code) : undefined

/** Which introduction goes with each demonstration account (kept in step with the seeded roles by a test). */
export const INTRO_FOR_ACCOUNT: Readonly<Record<string, string>> = {
  'demo.ceo': 'EXECUTIVE', 'demo.coo': 'COO', 'demo.cfo': 'FINANCE', 'demo.asset.east': 'ASSET_MANAGER', 'demo.regional.east': 'REGIONAL_MANAGER',
  'demo.pm.e001': 'PROPERTY_MANAGER', 'demo.leasing': 'LEASING_MANAGER', 'demo.analyst': 'ANALYST', 'demo.marketing': 'MARKETING',
  'demo.partner': 'UNIVERSITY_PARTNERSHIP', 'demo.facilities': 'FACILITIES', 'demo.procurement': 'PROCUREMENT', 'demo.development': 'DEVELOPMENT',
  'demo.investor': 'INVESTOR_REPORTING', 'demo.dataadmin': 'DATA_ADMIN', 'demo.legal': 'LEGAL_RISK',
}
