import type { Point } from './content'

/**
 * The deeper sections of the About pages, as data. Same rule as content.ts: describe only what is built, and be plain about what is not. The figures quoted
 * from the requirements matrix are those in docs/requirements-coverage.md.
 */

export interface Faq { q: string; a: string }
export interface Beat { title: string; text: string }
export interface Contrast { topic: string; before: string; after: string }
export interface Vignette { time: string; who: string; title: string; beats: readonly string[]; closing: string }
export interface Family { code: string; title: string; text: string }
export interface Duty { what: string; rule: string }

/* ---------- Overview ---------- */

export const PROBLEMS: readonly Point[] = [
  { icon: 'flow', title: 'One unforgiving calendar', text: 'Leases are signed months before a term starts, and every bed unsold at move-in is rent lost for the year. By the time a monthly report shows a pace problem, the options have narrowed.' },
  { icon: 'layers', title: 'Many sources, many answers', text: 'Leasing, ledger, work orders, marketing and partner agreements each live in their own system. Reports built from each rarely agree, and the meeting becomes an argument about numbers.' },
  { icon: 'shield', title: 'A trust gap at the top', text: 'Leaders learn to discount what they are shown, because a figure arrives with no sign of how fresh, complete or certain it is. A confident wrong number does more harm than an honest gap.' },
  { icon: 'lock', title: 'Sensitive, scoped information', text: 'Investors, partner universities and legal teams need different views, and some must never see others. Access has to be exact and provable, not a convention.' },
]

export const HOW_IT_WORKS: readonly Beat[] = [
  { title: 'Define every measure once', text: 'A documented dictionary and a SQL semantic layer hold the definition. The server calculates each figure once, as a ratio of sums, and every screen, export and answer reads that result.' },
  { title: 'Label every figure', text: 'Each number carries its as-of time, its freshness and its certification. When something cannot be worked out, or is not ready, the result says so instead of showing a confident zero.' },
  { title: 'Put it in the right hands', text: 'Sixteen role workspaces over one scope model. What anyone sees follows their grants, enforced on the server and applied in SQL.' },
  { title: 'Turn insight into action', text: 'Rules raise exceptions, an exception becomes an owned action, decisions wait for a second person, and the measure is checked again later. The loop closes inside the product.' },
]

export const CONTRASTS: readonly Contrast[] = [
  { topic: 'Definitions', before: 'Each team calculates occupancy its own way, in its own spreadsheet.', after: 'One dictionary, one calculation on the server, the same answer on every screen and export.' },
  { topic: 'Gaps in the data', before: 'A missing figure shows as zero, or the whole report quietly omits it.', after: 'Unavailable says unavailable. An unclosed month or unmapped account makes a result provisional, visibly.' },
  { topic: 'Freshness', before: 'Nobody knows if the report is from this morning or last month.', after: 'Every figure shows Current, Stale, Partial, Not certified or Illustrative, with its as-of time.' },
  { topic: 'Who sees what', before: 'A shared drive and good intentions.', after: 'Scope applied in SQL, restricted views reached only by a grant of their own type, and an audit trail.' },
  { topic: 'From finding to fixing', before: 'A slide, an email thread and a follow-up that nobody owns.', after: 'An exception, an action with an owner and due date, approvals where they matter and a result checked at 30 and 90 days.' },
  { topic: 'Working it out', before: 'A side spreadsheet, retyped from the report and out of date by Friday.', after: 'A tool beside the page that starts from its figures and shows the arithmetic.' },
  { topic: 'Asking questions', before: 'A chat window pasted over a data export.', after: 'Answers use only what you can see and show their evidence. Nothing changes unless you confirm it.' },
]

export const VIGNETTES: readonly Vignette[] = [
  {
    time: '7:45 am', who: 'Executive', title: 'A minute with the briefing',
    beats: [
      'Signs in on a phone between meetings. Home opens on a briefing written in sentences, with the same certified numbers as the cards beneath it.',
      'Material movements shows two properties that shifted since last week. One is a lease-up that is on its own trajectory; the other is not.',
      'Opens the second, reads the funnel, and turns the exception into an action for the regional manager with a due date.',
    ],
    closing: 'Under five minutes, one owned action, and no number that anyone can contradict later in the day.',
  },
  {
    time: '10:30 am', who: 'Regional manager', title: 'Why is one property behind?',
    beats: [
      'The regional briefing ranks the properties. E-004 is below pace against target and against last year at the same point.',
      'The funnel table shows applications are healthy but conversion to executed lease is not, so the fix is in the leasing process, not in marketing spend.',
      'A cancellation measure explains why net beds trail executed leases. Both are shown apart, so the conversation starts from the right place.',
    ],
    closing: 'A specific conversation with the property manager, with the evidence already open on the screen.',
  },
  {
    time: 'Month-end', who: 'Finance', title: 'Closing with a bridge that adds up',
    beats: [
      'The basis line names the period, currency, budget version and certification of everything on screen.',
      'The NOI bridge reconciles category by category to the total. An unmapped account would have made the result provisional and said so.',
      'The lowest property opens to ledger accounts, with no resident or transaction identity anywhere.',
    ],
    closing: 'A close you can explain line by line, and an export that cannot show more than the dashboard does.',
  },
  {
    time: 'Turn week', who: 'Facilities and property', title: 'The units that will not be ready',
    beats: [
      'The turn board opens with late and at-risk units first.',
      'A unit is moved on, a failed inspection recorded and a damage charge raised without leaving the board.',
      'The turn capacity tool shows what another crew would change, with its working.',
    ],
    closing: 'The conversation is about which units and what to do, while there is still time.',
  },
  {
    time: 'An afternoon', who: 'Leasing, then asset', title: 'A rate change with two signatures',
    beats: [
      'One floor plan is priced above the surveyed rents and signing slowly.',
      'Leasing checks the effect with the rate change tool and proposes a new rate.',
      'It appears in the approver’s inbox. Someone else decides, and the record keeps both names.',
    ],
    closing: 'No email chain, and anyone can later see who asked and who agreed.',
  },
  {
    time: 'Budget season', who: 'Property, region, finance', title: 'Three people, one budget',
    beats: [
      'A property manager submits next year’s drivers.',
      'The regional manager reviews or returns them.',
      'Finance approves. No one can do two of the three steps for the same budget.',
    ],
    closing: 'Property managers get real financial work, and finance gets a trail.',
  },
]

export const OVERVIEW_FAQ: readonly Faq[] = [
  { q: 'Is the data real?', a: 'No. The portfolio of 16 properties, 11,000 beds, 9 campuses and 4 regions, and every university, person and figure, is fictional and synthetic. It is seeded with realistic patterns so the product can show how it behaves in real situations.' },
  { q: 'Does it work on a phone?', a: 'Yes. It is designed phone first, installs like an app, and scales up to a tablet and a desktop with a left rail from 1024 pixels. It offers light, dark and high-contrast themes and three text sizes.' },
  { q: 'Who can see what?', a: 'What anyone sees follows their role and the properties, projects, agreements or vehicles they are granted. The server enforces it and applies it in SQL; the browser only mirrors it for convenience.' },
  { q: 'Does Winston make things up?', a: 'He is designed on the assumption he could. He can call only a short, fixed list of scoped tools, every answer is labelled Fact, Interpretation or Suggestion with its evidence shown, and nothing changes unless you review and confirm it.' },
  { q: 'Can I do things in it, or only look?', a: 'You can work: propose rates, chase balances, move turns, request and approve purchases, run a month close and more. It keeps these records for the demonstration only; nothing is sent to another system.' },
  { q: 'What is it built on?', a: 'A React and TypeScript thin client, a .NET 9 REST API described by an OpenAPI 3.1 contract, and SQL Server 2022 with a semantic layer. All data access is hand-written, parameterised SQL.' },
  { q: 'Could it connect to our own systems?', a: 'This is a standalone demonstration over synthetic data. Connecting real sources is a production step, and the repository records what is still needed in a gate-by-gate production readiness review.' },
]

/* ---------- Product ---------- */

export const PIPELINE: readonly Beat[] = [
  { title: 'Source datasets', text: 'Leasing, occupancy, ledger, work-order, marketing, project and agreement data arrive as governed datasets, each with an owner, a freshness class and a contract.' },
  { title: 'Staging and warehouse', text: 'Data lands in staging, is conformed into a warehouse of facts and dimensions, and is checked. Pipeline runs and quality results are recorded.' },
  { title: 'The semantic layer', text: 'SQL functions and views expose the counts every metric needs, already scoped to what the signed-in person may see.' },
  { title: 'One calculation, on the server', text: 'A calculator turns counts into the measure, once, as a ratio of sums. A ratio without a denominator is unavailable, never zero.' },
  { title: 'A labelled result', text: 'The API returns the value with its status, freshness and as-of time. The app draws exactly that, and nothing more.' },
]

export const FAMILIES: readonly Family[] = [
  { code: 'OCC', title: 'Occupancy', text: 'Physical and leased occupancy, available and offline beds, unit readiness.' },
  { code: 'LEA', title: 'Leasing', text: 'Pace against target and prior year, the funnel, cancellation, lead performance, rent realisation.' },
  { code: 'REN', title: 'Renewals', text: 'Renewal conversion and offer rate with maturity windows.' },
  { code: 'FIN', title: 'Finance', text: 'NOI, the bridge, profit and loss, receivables ageing, forecast accuracy and bias.' },
  { code: 'EXP', title: 'Expenses and vendors', text: 'Controllable expense variance, utility cost, vendor spend and concentration.' },
  { code: 'OPS', title: 'Facilities', text: 'Work-order backlog and age, SLA on completed work, unit turns and turn cycle.' },
  { code: 'MKT', title: 'Marketing', text: 'Spend, cost per lead, applications and executed leases by channel.' },
  { code: 'AST', title: 'Assets', text: 'NOI growth, underwriting against actual, plan milestones, valuation and debt service.' },
  { code: 'DEV', title: 'Development', text: 'Project cost, schedule and forecast at completion, stage gates.' },
  { code: 'P3', title: 'Partnerships', text: 'Obligation completion with evidence, issues and commitment delivery.' },
  { code: 'INV', title: 'Ownership', text: 'Capital contributed and distributions per vehicle, per currency.' },
  { code: 'LEG', title: 'Legal', text: 'Obligation register: due dates, owners, statuses, evidence status.' },
  { code: 'FCT', title: 'Forecasting', text: 'Baseline forecasts, versions, scenarios and an accuracy report.' },
  { code: 'ENT', title: 'Enterprise', text: 'Exception and action measures: how much is raised, owned and closed.' },
]

export const EVERYDAY: readonly Point[] = [
  { icon: 'chart', title: 'Search across the platform', text: 'Find a property, a measure, an action or a glossary term from the top bar, limited to what you are allowed to see.' },
  { icon: 'reports', title: 'Saved views and notes', text: 'Save a filtered view, and add notes to a figure or a report. A report note is visible to the owner and approved recipients only.' },
  { icon: 'actions', title: 'Notifications that matter', text: 'A bell and an alerts page for actions, approvals and exceptions, with snooze and mute.' },
  { icon: 'layers', title: 'Arrange your Home', text: 'Pin quick tasks and tools, add widgets from other pages, and reorder. The scorecard lists the worst first.' },
  { icon: 'badge', title: 'A glossary at hand', text: 'Metric definitions, formulas, assumptions and lineage are one tap from any figure and work without a connection.' },
  { icon: 'phone', title: 'Installable and offline-aware', text: 'Install it like an app. Offline it opens, says it is offline, and shows no figures, because no data is ever stored on the device.' },
]

export const HOOD: readonly Point[] = [
  { icon: 'layers', title: 'A thin client', text: 'Vite, React and TypeScript with plain CSS. All KPI and financial logic lives on the server, so the browser can never disagree with an export.' },
  { icon: 'key', title: 'A contract-first API', text: 'A .NET 9 REST API with minimal endpoints, described by an OpenAPI 3.1 file. A check fails the build when the contract and the code disagree.' },
  { icon: 'data', title: 'SQL Server and a semantic layer', text: 'Schemas for reference, staging, warehouse, semantic, application, operations, audit and Mycroft, with a simulation schema on a demonstration database. Hand-written parameterised SQL only, with no ORM in the path.' },
  { icon: 'badge', title: 'Tested like finance software', text: 'Every metric has a hand-calculated fixture, and guard tests read the whole source tree for identifier exposure, caching and wording.' },
]

/* ---------- Roles ---------- */

export const ONE_QUESTION: readonly { who: string; sees: string }[] = [
  { who: 'Executive', sees: 'A one-line statement for the region in the briefing, with the movement since last week and whether it is material.' },
  { who: 'Regional manager', sees: 'The properties in the region ranked, with pace against target and last year, and the one that needs the next conversation.' },
  { who: 'Property manager', sees: 'Only their own property: pace, funnel and readiness, and the actions assigned to them.' },
  { who: 'Finance', sees: 'The same region as NOI against budget, with a bridge that reconciles and a basis line naming the budget version.' },
]

export const WORKSPACE_POINTS: readonly Point[] = [
  { icon: 'layers', title: 'A configuration, not a fork', text: 'A workspace names a home dashboard, widgets, tabs, default filters and permitted actions. A new role is a catalogue entry, not a new product.' },
  { icon: 'lock', title: 'The server draws the lines', text: 'The workspace is versioned and returned by the server. A tab a role does not have does not exist for them, and the client never adds one.' },
  { icon: 'users', title: 'Several roles, one person', text: 'Someone who holds more than one role can switch persona, and their queries, cache and layout switch with it.' },
  { icon: 'chart', title: 'Same widgets, different stories', text: 'Widgets are shared, so a briefing sentence and the card beneath it always print the same certified number, whoever is reading.' },
]

/* ---------- Trust ---------- */

export const ANATOMY: readonly Beat[] = [
  { title: 'The value', text: 'Calculated once on the server, from counts that come from the semantic layer.' },
  { title: 'The basis', text: 'A plain sentence naming the period, scope, currency, budget version or cohort the figure covers.' },
  { title: 'The as-of time', text: 'When the underlying data last refreshed, so a stale figure is recognisable at a glance.' },
  { title: 'The label', text: 'Current, Stale, Partial, Not certified or Illustrative, merged to the weakest when a page combines several figures.' },
  { title: 'The definition', text: 'One tap to the definition, formula, owner and certification of the measure, and to the dataset behind it.' },
  { title: 'The trail', text: 'Every approval, state change and demonstration write behind it is audited.' },
]

export const RULES: readonly string[] = [
  'A ratio is a ratio of sums, never an average of averages.',
  'A ratio with no denominator is unavailable. It is never shown as zero.',
  'An unclosed month or an unmapped account makes a result provisional, and says so.',
  'A rate stays provisional until every cohort is past its maturity window.',
  'Residents appear as account codes and unit numbers, and staffing as roles. Never names.',
  'Amounts in different currencies are never added together.',
  'Starting values, such as leasing windows and budget limits, are named constants flagged as untuned.',
  'Every metric has a hand-calculated fixture that a test and a SQL check both run.',
]

export const NOT_CLAIMED: readonly Point[] = [
  { icon: 'shield', title: 'Not real data', text: 'Every figure is synthetic and the page labels it Illustrative. Nothing describes a real company, resident or financial result.' },
  { icon: 'flow', title: 'Some measures are not built', text: 'Where the records to support a measure do not exist, the repository records that decision instead of showing a made-up figure.' },
  { icon: 'layers', title: 'Some numbers are starting values', text: 'Forecast windows, budget limits and backtest horizons are untuned starting values, named as constants and flagged in the documentation.' },
  { icon: 'data', title: 'Change capture is simulated', text: 'Mycroft’s capture in the demonstration simulates SQL Server change data capture. The real provider is written but has not run against a live instance.' },
  { icon: 'shield', title: 'Not independently tested', text: 'There are guard tests, scans and runbooks, but no formal threat model and no penetration test.' },
  { icon: 'key', title: 'Not yet a production system', text: 'Single sign-on and multi-factor authentication are a production item, recorded as a decision. A readiness review lists each gate and its status.' },
]

export const GOVERNANCE: readonly Point[] = [
  { icon: 'data', title: 'Freshness classes', text: 'Each dataset has a freshness class that says how old is too old, and dashboards turn stale by that rule.' },
  { icon: 'badge', title: 'Certification', text: 'A measure is Certified or Not certified, owned by a named role, and a data administrator can change it with an audit record.' },
  { icon: 'flow', title: 'Lineage and mappings', text: 'From a figure to its dataset, and from a source field to its mapping in the warehouse.' },
  { icon: 'layers', title: 'Integration contracts', text: 'What each source promises, when, and what happens when it does not arrive.' },
  { icon: 'bot', title: 'Service notices', text: 'Planned work and incidents are shown in the app, so a stale figure comes with its explanation.' },
  { icon: 'users', title: 'A governance scorecard', text: 'A single view of how well the platform is governed, built from the same records as everything else.' },
]

/* ---------- Winston ---------- */

export const ASK_STEPS: readonly Beat[] = [
  { title: 'You ask', text: 'Type a question, press Explain on a figure or choose a starter for the page.' },
  { title: 'The policy checks it', text: 'The request is matched to an approved use case. Anything prohibited, such as SQL, changing a record or personal details, gets a fixed refusal and no tool call.' },
  { title: 'The budget checks it', text: 'Per-user and system allowances are applied, and the dashboards keep working if a limit is reached.' },
  { title: 'A fixed tool answers', text: 'One of a short list of fixed tools runs as you, through the same scoped services the screens use: metric lookup, variance contributors, property comparison, exception summary, what the page shows, a metric definition, the help written for each page, your work queue and the findings Mycroft has raised for you.' },
  { title: 'The answer is labelled', text: 'Each line is a Fact, an Interpretation or a Suggestion. A suggestion is marked as a draft for your review, and the evidence and as-of date are shown.' },
  { title: 'It is audited', text: 'The request is recorded as counts only. The question and the answer are not stored.' },
]

export const ASK_EXAMPLES: readonly string[] = [
  'What is leased occupancy for my properties today?',
  'Which properties moved the most in the last 30 days?',
  'Why is NOI off?',
  'What am I looking at here?',
  'How do I add a note here?',
  'Show me the five lowest properties by leased occupancy.',
  'Summarise my open high-severity exceptions.',
]

export const ASK_WONT: readonly string[] = [
  'Run SQL, from you or from Winston.',
  'Change anything on his own: a prepared step happens only when you press Confirm.',
  'Approve, publish or decide anything.',
  'Show a property, project or vehicle outside your scope.',
  'Take free text or a query as a tool argument.',
  'Keep your question or its answer after the request.',
  'Pretend: when the fuller mode is unavailable, Winston’s plain mode answers from the same tools and says so.',
]

export const ASSISTANT_FAQ: readonly Faq[] = [
  { q: 'How is it tested?', a: 'An evaluation set of 85 test questions runs with the build and needs no key: ordinary questions must reach the right tool, requests Winston never serves must make no call, and hostile text must never become a tool argument.' },
  { q: 'What if the fuller mode is not set up?', a: 'Winston’s plain mode answers from the same governed tools, and the screen says so. The demonstration never depends on a network.' },
  { q: 'Can it read our policy documents?', a: 'Not in this release. Retrieval over documents needs a governed document store, so Winston is tools-only by design, and the decision is recorded.' },
  { q: 'Who can ask him?', a: 'Roles with permission to ask. Everyone signed in still gets page help, and the tools need no model at all.' },
]

/* ---------- Security ---------- */

export const SESSION_STEPS: readonly Beat[] = [
  { title: 'Sign in', text: 'Credentials are checked in the API against a salted PBKDF2 hash.' },
  { title: 'A short-lived token', text: 'A short-lived access token is held in memory only, never in browser storage.' },
  { title: 'A rotating refresh', text: 'A refresh token in an httpOnly cookie renews the session and rotates each time it is used.' },
  { title: 'Guarded at the door', text: 'Failed attempts are counted and lock the account for a while, and sign-in has its own tighter rate limit by address.' },
  { title: 'Checked on every request', text: 'The token only says who you are. Your permissions and scope are read from the database on each request, so a change takes effect at once.' },
  { title: 'Sign-out clears everything', text: 'Ending a session empties the query cache, so the next person never sees the last one\'s data.' },
]

export const DUTIES: readonly Duty[] = [
  { what: 'Reports for partners and investors', rule: 'The author needs their own read grant, and someone else approves before any export. The check repeats at run and at download.' },
  { what: 'Forecast versions', rule: 'The reviewer and the publisher are never the author, and a published version is locked by the database.' },
  { what: 'Project stage gates', rule: 'Approval needs evidence and someone other than the requester.' },
  { what: 'Annual property targets', rule: 'Approved by a second person.' },
  { what: 'Partner packs', rule: 'Approved by someone other than the person who generated them.' },
  { what: 'Temporary access delegation', rule: 'At most 30 days, decided by someone who is neither the delegator nor the delegate.' },
  { what: 'Report recipients', rule: 'Asked for by the owner and approved by an access administrator who is neither of them.' },
  { what: 'Rate changes and write-offs', rule: 'Whoever asks cannot decide.' },
  { what: 'Purchases, change orders, draws and overtime', rule: 'Requested by one person, approved by another with the approval permission.' },
  { what: 'Next year’s budget', rule: 'Submitted, reviewed and approved as separate steps.' },
  { what: 'Frozen snapshots', rule: 'Approved by someone other than the person who kept them.' },
  { what: 'Resident broadcasts', rule: 'Template text only, and a message to more than three residents needs a second person.' },
  { what: 'Steps Winston prepares', rule: 'Previewed without writing anything, then saved only when a person confirms, through the same endpoint a click would use.' },
]

export const DOMAINS: readonly Point[] = [
  { icon: 'users', title: 'Employee', text: 'Portfolio roles from executive to property manager.' },
  { icon: 'key', title: 'Investor', text: 'Ownership reporting, reached only through vehicle grants.' },
  { icon: 'layers', title: 'University partner', text: 'Partnership views, reached only through agreement grants.' },
  { icon: 'lock', title: 'Platform administrator', text: 'Data operations and access governance, and nothing else.' },
  { icon: 'phone', title: 'Resident', text: 'Campus Living residents reach only their own resident endpoints, and no staff account can reach those. The permission filter and the database each enforce it.' },
  { icon: 'users', title: 'Household', text: 'A roommate who holds no lease: their own role, and no resident endpoint such as a balance or a repair.' },
  { icon: 'users', title: 'Living team', text: 'Campus Living’s own staff: a community assistant, community manager and front desk coordinator, each limited to their assigned properties.' },
  { icon: 'users', title: 'Family', text: 'Campus Family accounts: a guarantor, an authorized payer or an emergency contact, each reaching only what their relationship to one resident allows.' },
  { icon: 'key', title: 'Vendor', text: 'Campus Crew accounts: a vendor’s administrator, dispatcher or field technician, each reaching only their own company’s work.' },
  { icon: 'users', title: 'Prospect', text: 'Campus Leasing accounts: a verified prospect’s own saved choices and handoff. A visitor needs no account and sees only public pages.' },
  { icon: 'users', title: 'Leasing team', text: 'Campus Leasing’s own staff: a consultant, tour coordinator, leasing manager and marketing manager, each limited to their assigned properties and unable to reach any other app.' },
  { icon: 'layers', title: 'Connect', text: 'Campus Connect accounts: a university housing office’s own agreed aggregate measures, kept apart from the Partnerships screens of the staff app.' },
]

export const GUARDS: readonly string[] = [
  'No internal identifier appears in a route, response, export or notification.',
  'No API response is ever placed in any cache or on the device.',
  'No Winston tool takes free text, a query or a write path.',
  'The roadmap pages name no real company or person.',
  'Mycroft’s change capture is an allow-list with no free text, personal or resident data.',
  'Winston’s page catalogue, destinations and tool list stay in step with the routes and the code, both ways.',
  'The resident app never calls a staff endpoint, and a staff account never reaches a resident one.',
  'Home tasks, widgets and tools are checked against the routes, builders and seeded permissions.',
  'Page sections and their jump links are checked against the dashboards they describe.',
  'Notice and touchpoint wording, catalogue, seed and schema agree.',
  'Every endpoint and the OpenAPI contract agree, and id routes are public GUIDs.',
  'Secrets never enter source control, and a scan runs in the pipeline.',
  'Every colour pair in every theme meets its contrast threshold.',
  'Images have alternative text, controls have labels and focus is always visible.',
]

export const A11Y_POINTS: readonly Point[] = [
  { icon: 'phone', title: 'Any size, any device', text: 'Phone first, scaling to tablet and desktop, with three text sizes that scale the whole interface.' },
  { icon: 'badge', title: 'Three themes', text: 'Light, dark and high contrast, each with contrast checked by a test over every declared colour pair.' },
  { icon: 'key', title: 'Keyboard and screen reader', text: 'Everything can be done by keyboard, charts have table equivalents, and dialogs trap focus and close on Escape.' },
  { icon: 'shield', title: 'Honest about the gaps', text: 'The automated checks pass. The manual passes (a screen reader, a keyboard walk, zoom and reflow) have not been done yet, and the audit lists each one.' },
  { icon: 'flow', title: 'Reduced motion', text: 'Hover lifts and transitions switch off for people who ask for reduced motion, in the app or on the device.' },
]

/* ---------- Status ---------- */

export const COVERAGE: readonly { value: string; label: string; text: string }[] = [
  { value: '1,487', label: 'numbered items', text: 'across the requirement documents below. They overlap, so this is not a count of distinct features.' },
  { value: '293', label: 'checked one by one', text: 'the master functional requirements and the Campus Living blueprint. The other 1,194 have not been.' },
  { value: '188', label: 'built', text: 'of the 293 checked, recorded as built.' },
  { value: '33', label: 'partly built', text: 'some of it works, and the rest is named in the coverage record.' },
  { value: '52', label: 'not built', text: 'all from the Campus Living blueprint.' },
  { value: '20', label: 'recorded decisions', text: 'left out of a synthetic demonstration on purpose, each with its reason.' },
]

export type CoverageCheck = 'One by one' | 'By phase' | 'Not checked' | 'Not built'

export interface RequirementSource { title: string; items: number; check: CoverageCheck; standing: string }

/** Each set of numbered items. `gates/aboutAssurance.test.ts` counts the identifiers in each document, so a count here cannot drift. */
export const REQUIREMENT_SOURCES: readonly RequirementSource[] = [
  { title: 'Master functional requirements', items: 193, check: 'One by one', standing: '171 built, 2 partly built, 20 recorded decisions.' },
  { title: 'Campus Living blueprint', items: 100, check: 'One by one', standing: '17 built, 31 partly built, 52 not built, as recorded when Campus Living was closed out. Later work has not been re-scored.' },
  { title: 'Master non-functional requirements', items: 18, check: 'Not checked', standing: 'Several are production targets. See what production would still need, below.' },
  { title: 'Master calculation acceptance tests', items: 30, check: 'Not checked', standing: 'Measures have hand-worked fixtures, which are not mapped to these identifiers.' },
  { title: 'Collaboration and Slack requirements', items: 166, check: 'By phase', standing: 'Every phase is built. Slack is simulated, and some items, such as snooze, are not built.' },
  { title: 'Mycroft requirements', items: 230, check: 'By phase', standing: 'The first slice is built. Narrative, rule lifecycle, later rule waves and the production path are planned.' },
  { title: 'Persona feature catalogue', items: 540, check: 'By phase', standing: 'Persona pages are built in phases, some close-outs are open, and the 8 Crew and Connect preview personas have no working features.' },
  { title: 'Extended enterprise applications', items: 210, check: 'Not built', standing: 'Five proposed apps. Preview pages only.' },
]

export const DECISIONS: readonly Point[] = [
  { icon: 'key', title: 'Single sign-on and MFA', text: 'The demonstration signs in inside the API by decision. Enterprise single sign-on and multi-factor authentication are a production item.' },
  { icon: 'data', title: 'No live source feeds', text: 'The portfolio is loaded by script. Ingestion, file import and quarantine of bad records are production work. Mycroft’s change capture is a simulation of SQL Server change data capture, and the real provider has not been run against a live instance.' },
  { icon: 'shield', title: 'Starting values, not tuned values', text: 'Thresholds, windows and floors are named constants flagged untuned. Tuning needs real data.' },
  { icon: 'lock', title: 'Nothing leaves the app', text: 'No email, text, push or public links. University partners sign in to Campus Connect, there is no investor portal, and Slack is simulated.' },
  { icon: 'reports', title: 'Document retrieval', text: 'Winston is tools-only. Retrieval with citations needs a governed document store, which is a later step.' },
  { icon: 'forecast', title: 'Bonus items', text: 'Portfolio optimisation, cross-company benchmarks, hold-sell scenarios and similar bonus items are listed so each omission is a decision, not an oversight.' },
]

export const BUILD_PHASES: readonly Beat[] = [
  { title: 'Foundations', text: 'The app frame, sign-in, themes, the metric registry and the occupancy and leasing measures with hand-calculated fixtures.' },
  { title: 'Personas and finance', text: 'Composite dashboards, the persona workspace framework, actions and exceptions, and the finance, facilities and marketing workspaces.' },
  { title: 'Governed depth', text: 'Saved views and exports, approvals, capital projects, partnerships, ownership reporting, legal obligations, renewals, vendors and expenses.' },
  { title: 'Forecasting and Winston', text: 'Baselines, versions, scenarios and the accuracy report, then Winston with his evaluation set.' },
  { title: 'Operations and close-out', text: 'Data operations, governance, access review, the rules engine, report delivery, meeting packs, and a requirement-by-requirement close-out.' },
  { title: 'Winston and tools everywhere', text: 'Page help, a briefing, prepared steps, the tool drawer, yardsticks on every measure and richer charts.' },
  { title: 'Mycroft', text: 'Always-on watching: a simulated change capture, rules, findings with their evidence, who hears about them, a Simulator, an administrator’s console and an in-app reset.' },
  { title: 'Charts that lead to action', text: 'Findings and next steps under the charts, recommendations from playbooks, outcome checks and a shared insight card.' },
  { title: 'Campus Living', text: 'A second app for residents, with a lease-phase engine, notices and acknowledgements, resident messages, and pre-arrival and move-in.' },
  { title: 'Home, alerts and sections', text: 'A board of widgets, quick tasks, one alerts page, and long pages folded into sections you can jump between.' },
  { title: 'Working the business', text: 'Pricing, collections, turns, maintenance, reviews, teamwork, exports and a movable demonstration date.' },
  { title: 'The work in the middle', text: 'A review workbench and new chart forms, then lead and renewal desks, screening, lease changes, rooms, deposits, payments, add-ons, short stays and move days.' },
  { title: 'Costs, buildings and the company', text: 'Tax, cash, deals, agreements, emergencies, energy, licences, condition and openings, then fees, requests, programmes, reputation, conduct, accommodations, networks, access, controls, supplies and the campus.' },
  { title: 'Deciding faster', text: 'The opportunity board, benchmarks, field checks and more tools, then record pages, why NOI moved, planners, where time goes and the value record.' },
  { title: 'A world that answers', text: 'A simulated season that resets, a decision lab, predictions with a track record and an automation builder that only drafts.' },
  { title: 'The Campus apps', text: 'Family, Crew, Leasing and Connect, each with its own sign-in and access domain, then more personas for them and for Campus Living.' },
  { title: 'One connected company', text: 'Who answers for what, one inbox, conversations, cases, incidents, operating cycles, meetings, handover and a simulated Slack.' },
  { title: 'DataScope', text: 'Self-service pivots and analytical methods over governed datasets, with saved views, stories and scheduled reports.' },
  { title: 'Previews of what could come', text: 'Five proposed apps as front-end previews, with personas and placeholder pages and no figures.' },
]

/* ---------- Demo ---------- */

export const MORE_TOUR: readonly { who: string; username: string; do: string; say: string }[] = [
  { who: 'Leasing manager', username: 'demo.leasing', do: 'Open Performance and scroll to Renewals and rent.', say: 'A rate stays provisional until every cohort is past its maturity window, and rent is contractual, not recognised revenue.' },
  { who: 'Facilities', username: 'demo.facilities', do: 'Read the briefing, then open the Facilities tab.', say: 'The dashboard counts the backlog; the maintenance page triages it by unit code. This role sees four properties and nothing else.' },
  { who: 'Marketing', username: 'demo.marketing', do: 'Read the channel table.', say: 'Cost per lead is not value: read the lease columns. Attribution is first-source, and the page says so.' },
  { who: 'Procurement', username: 'demo.procurement', do: 'Open the Procurement tab.', say: 'Vendor spend is the cost of completed work orders, and expense measures use closed months only.' },
  { who: 'Development', username: 'demo.development', do: 'Open Projects, then a project\'s stage gates.', say: 'A gate needs evidence and an approver who is not the requester. Forecast at completion is shown as a floor.' },
  { who: 'Leasing manager', username: 'demo.leasing', do: 'On Performance, open Tools, then Beds to target. Open How this was worked out.', say: 'It starts from the property and term on screen and shows its arithmetic.' },
  { who: 'Property manager', username: 'demo.pm.e001', do: 'Read Winston’s briefing on Home, then open Resident collections.', say: 'Fixed rules over your own work. Accounts are codes and units, and a write-off waits for someone else.' },
  { who: 'Facilities', username: 'demo.facilities', do: 'Choose C-003 and open the turn board, then a late unit.', say: 'At-risk units come first, and the next step is on the unit.' },
  { who: 'Finance', username: 'demo.cfo', do: 'Ask Winston “Why is NOI off?”, then “and the next property?”, then “approve this report”.', say: 'He follows up from your last question only, names his sources, and will not approve.' },
  { who: 'Chief operating officer', username: 'demo.coo', do: 'Me, Meeting packs, Run the pack. Record a decision and an action, then open the Decision register.', say: 'The meeting leaves a record and an owner behind it.' },
  { who: 'Legal and risk', username: 'demo.legal', do: 'Open the Risk review, then the Deadline radar tool.', say: 'A corrective action closes with an evidence reference, and the tool needs no model.' },
  { who: 'University partnerships', username: 'demo.partner', do: 'Open Partners and an agreement\'s obligations.', say: 'An obligation is complete only when its evidence is attached, and delivery is never added across currencies.' },
]

export const TRY_THESE: readonly Point[] = [
  { icon: 'phone', title: 'Switch the theme and text size', text: 'Me, then Display settings. Try dark, high contrast and the largest text, and notice nothing breaks.' },
  { icon: 'layers', title: 'Arrange your Home', text: 'Use Arrange my widgets to hide and reorder, then reset to the role arrangement.' },
  { icon: 'badge', title: 'Open a definition', text: 'Tap the help mark on any figure to see its formula, owner and certification.' },
  { icon: 'key', title: 'Use only the keyboard', text: 'Step through a pace chart with the arrow keys and open its table equivalent.' },
  { icon: 'shield', title: 'Go offline', text: 'In an installed or preview build, turn the network off and reload. The app opens and shows no figures.' },
  { icon: 'users', title: 'Switch roles', text: 'Sign out and in as another persona, and compare how the same portfolio reads from their seat.' },
  { icon: 'flow', title: 'Move time forward', text: 'As the data administrator, open Data health and move the demonstration date four weeks. Return to today afterwards: it applies to everyone.' },
  { icon: 'chart', title: 'Present a page', text: 'On a dashboard, choose Present this page and step through it full screen.' },
  { icon: 'actions', title: 'Press Ctrl+K', text: 'Jump to a page, a property or an action by name.' },
]

export const DEMO_FAQ: readonly Faq[] = [
  { q: 'What is the password?', a: 'Every demonstration account shares one public, intentionally weak password, which the sign-in page uses when you tap a persona. It exists only for this demonstration.' },
  { q: 'How do I start again?', a: 'Use Reset Demonstration at the bottom of the sign-in page. It clears the settings and saved choices Campus Insights keeps on this device, including the role introductions, and returns everything to the defaults.' },
  { q: 'Will I break anything?', a: 'Little can break. The data is synthetic and changes are audited. What you create is stored in the demonstration database until it is reset.' },
  { q: 'Does moving the date react to what I decide?', a: 'Moving the date does not: it reveals data loaded in advance. Leasing, occupancy and the ledger move; some other records stop at 1 December 2026 and read as ageing. A simulated season is different: it answers your choices week by week, and Reset puts the data back.' },
  { q: 'Where is my role introduction?', a: 'Each role opens with its own introduction the first time you sign in. You can read it again from Me, under Your role introduction.' },
]
