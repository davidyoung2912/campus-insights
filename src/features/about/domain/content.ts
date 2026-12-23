/**
 * The words of the About site, as data, so the pages stay presentation and a test can keep the claims in step with the product.
 * Everything here describes what is built (see CLAUDE.md and docs/requirements-coverage.md). Never name a real company: the
 * portfolio, universities, people and figures are all synthetic.
 */

import { visionAppPage } from '../suite/domain/vision'
import { dataScopeAppPage, SCOPE_PLANS } from './datascope'
import { DEMO_ACCOUNT_GROUPS, type DemoAccountGroup } from '../../../shared/auth/demoAccounts'

export type IconName =
  | 'chart' | 'finance' | 'facilities' | 'marketing' | 'asset' | 'actions' | 'forecast' | 'reports' | 'data'
  | 'shield' | 'lock' | 'users' | 'badge' | 'phone' | 'bot' | 'layers' | 'key' | 'flow'

export interface SitePage {
  path: string
  label: string
  title: string
  summary: string
  /** Pages for a technical reader sit apart in the menu, after the rest; 'work' pages (one per part of the work) have a row of their own. */
  group?: 'technical' | 'work'
  /** A page that lives at another address (the Campus One menu links to the Campus Insights technical pages). */
  href?: string
}

/** The sub pages, in navigation order: what sells the product first, the technical pages last. `path` is relative to /about ('' is the overview). */
export const SITE_PAGES: readonly SitePage[] = [
  { path: '', label: 'Overview', title: 'Student-housing operating intelligence', summary: 'What Campus Insights is and why it is different.' },
  { path: 'intelligence', label: 'Intelligence', title: 'Intelligence that works for you', summary: 'Software intelligence that notices, explains and prepares, so people spend their time deciding. Every step is checked, explained and yours to approve.' },
  dataScopeAppPage('Campus Insights', SCOPE_PLANS.insights),
  { path: 'collaboration', label: 'Collaboration', title: 'Working together is part of the product', summary: 'Owners, conversations, cases, cycles and decisions on the records the team already runs on.' },
  { path: 'campus-one', label: 'Campus One', title: 'Campus Insights in Campus One', summary: 'The control room: where everything the other apps do becomes something a team can see, decide and act on.' },
  { path: 'story', label: 'Story', title: 'One problem, followed to the end', summary: 'A property falls behind. Watch it get noticed, understood, fixed and checked.' },
  { path: 'product', label: 'Products', title: 'See it, then do something about it', summary: 'Leasing, pricing, collections, finance, operations and risk: the figures, the work and the decisions in one place.' },
  { path: 'work-middle', label: 'Leasing Work', title: 'The work in the middle of the business', summary: 'Leads, renewals, screening, lease changes, rooms, move days and summer: where leasing work is done, not only counted.', group: 'work' },
  { path: 'money', label: 'Money', title: 'Money and protection', summary: 'One ranked list of findings, then billing, deposits, payments, add-ons and fees.', group: 'work' },
  { path: 'costs', label: 'Costs & Compliance', title: 'Costs, capital and compliance', summary: 'Tax, cash, deals, agreements, energy, licences, emergencies, controls, supplies and openings.', group: 'work' },
  { path: 'residents', label: 'Residents & Buildings', title: 'Residents, buildings and how the company works', summary: 'Requests, condition, programmes, reputation, conduct, accommodations, networks, doors and shared services.', group: 'work' },
  { path: 'records', label: 'Records & Why', title: 'One record, the whole story', summary: 'Record pages, a tree for why NOI moved and benchmarks across every property.', group: 'work' },
  { path: 'planners', label: 'Planners & Field', title: 'Planners that propose, checks on the ground', summary: 'Six planners, field checks on a phone and a suggested plan for every warning.', group: 'work' },
  { path: 'worth', label: 'Time & Worth', title: 'Where time goes, and what it was worth', summary: 'Days by step and team, and what each finding came to: measured, estimated or not known.', group: 'work' },
  { path: 'rehearse', label: 'Rehearse & Predict', title: 'Rehearse, decide, predict and automate', summary: 'A season that answers your choices, figures on decisions, predictions with a record and automations that only draft.', group: 'work' },
  { path: 'walkthroughs', label: 'Walkthroughs', title: 'Follow one problem through the work', summary: 'Six stories across the new pages, with who to sign in as at each step.', group: 'work' },
  { path: 'tools', label: 'Tools', title: 'The right instrument, already filled in', summary: 'Seventy-four tools that work from the page you are on.' },
  { path: 'mycroft', label: 'Mycroft', title: 'Mycroft never stops watching', summary: 'The always-on intelligence behind Winston: it watches the data, decides by rule, keeps the evidence and tells the right people.' },
  { path: 'charts', label: 'Charts', title: 'Every chart, live', summary: 'Fifty-five honest views that point things out, are watched by Mycroft and explained by Winston.' },
  { path: 'assistant', label: 'Winston', title: 'Winston is on every page', summary: 'He explains, guides and prepares the next step. Answers use only what you can see, and nothing changes until you confirm.' },
  { path: 'together', label: 'Teamwork', title: 'Work that moves between people', summary: 'Hand-offs, approvals, meetings, decisions and snapshots, tied to the records they are about.' },
  { path: 'roles', label: 'Roles', title: 'A workspace for every role', summary: 'Sixteen roles, each with a home built for the decisions they make.' },
  { path: 'ecosystem', label: 'Ecosystem', title: 'One platform, a home for everyone involved', summary: 'Eleven apps for our team, residents and families, and partners: six working and five proposed, each labelled for what is built today.' },
  { path: 'next', label: "What's Next", title: 'Where it goes next', summary: 'Six proposed concepts, each labelled for what the demonstration can do today and what is still an idea.' },
  { path: 'value', label: 'Value', title: 'What is it worth to you?', summary: 'Your beds, your rent, your assumptions. See the arithmetic.' },
  { path: 'demo', label: 'Try it', title: 'See it for yourself', summary: 'A guided tour of the live demonstration, and things to try.' },
  visionAppPage('Campus Insights'),
  { path: 'architecture', label: 'Architecture', title: 'How it is built', summary: 'The database, the API and the screens, from a one-page picture down to the tables, the routes and the breakpoints.', group: 'technical' },
  { path: 'entrata', label: 'Entrata', title: 'Better with Entrata', summary: 'How Campus Insights is planned to work alongside Entrata: every data route, a considerate connection, and Entrata staying the system of record.', group: 'technical' },
  { path: 'trust', label: 'Trust', title: 'Numbers you can defend', summary: 'One definition per measure, honest gaps and a label on every figure.', group: 'technical' },
  { path: 'security', label: 'Security', title: 'Access that the server decides', summary: 'Scope, separation of duties and data that never rests on the device.', group: 'technical' },
  { path: 'status', label: 'Status', title: 'Honest about where it stands', summary: 'What is built, what is a recorded decision, and what a production system still needs.', group: 'technical' },
] as const

export interface Stat { value: string; label: string }

/** The synthetic portfolio, from the canonical scenario catalogue (docs/03_...). */
export const STATS: readonly Stat[] = [
  { value: '16', label: 'properties' },
  { value: '11,000', label: 'beds' },
  { value: '9', label: 'campuses' },
  { value: '4', label: 'regions' },
  { value: '16', label: 'role workspaces' },
]

export interface Point { icon: IconName; title: string; text: string }

export const PILLARS: readonly Point[] = [
  { icon: 'badge', title: 'One set of definitions', text: 'Occupancy, pace, funnel, renewal and financial measures are calculated once, on the server, from a documented dictionary. Two people never get two answers.' },
  { icon: 'shield', title: 'Honest numbers', text: 'A figure that cannot be worked out says so. It is never shown as zero, and a ratio is always a ratio of sums, never an average of averages.' },
  { icon: 'users', title: 'Built for the role', text: 'An executive, a property manager and a finance lead open different homes over the same certified numbers, limited to the properties they are granted.' },
  { icon: 'flow', title: 'From insight to action', text: 'A late pace or an overdue obligation becomes an exception, then an action with an owner. Rates, purchases and write-offs are worked and approved in the same place.' },
  { icon: 'bot', title: 'Help that stays in bounds', text: 'Winston explains and prepares from a short list of fixed, scoped tools. Every answer is labelled, and nothing happens until you confirm.' },
  { icon: 'phone', title: 'Works where you do', text: 'Phone first, scaling to tablet and desktop. Installable, three themes, adjustable text size, keyboard and screen-reader support.' },
]

export interface Capability { icon: IconName; title: string; lead: string; items: readonly string[] }

export const CAPABILITIES: readonly Capability[] = [
  { icon: 'chart', title: 'Leasing and occupancy', lead: 'See whether a term is on track while there is still time to change it.', items: [
    'Leasing pace against target and against the same point last year',
    'A stage funnel with conversion and cancellation, shown as a table because the stages cover different cohorts',
    'Renewal conversion, offer rate and rent realisation',
    'Unit readiness and lead performance',
  ] },
  { icon: 'finance', title: 'Finance', lead: 'Every figure names its period, currency, budget version and certification.', items: [
    'An NOI bridge whose parts add up to the total',
    'Profit and loss, receivables ageing and cash application',
    'Forecast quality: accuracy and bias against the latest version',
    'A cash collections forecast with its own backtest',
  ] },
  { icon: 'facilities', title: 'Operations and procurement', lead: 'Know where work is stuck and what it costs.', items: [
    'Work-order backlog, how much is past target and the SLA on completed work',
    'Unit turns and the availability they put at risk',
    'Vendor performance on the actual cost of completed work',
    'Expense measures drawn from closed months only',
  ] },
  { icon: 'marketing', title: 'Marketing', lead: 'Spend, leads and leases side by side, so cost per lead is never mistaken for value.', items: [
    'Channel scorecard from spend to executed lease',
    'First-source attribution, and the page says so',
  ] },
  { icon: 'asset', title: 'Assets, development and partners', lead: 'The long-cycle work that rarely gets a dashboard.', items: [
    'An asset watchlist and investment measures against underwriting',
    'Capital projects with underwriting versus actual and approval gates that require evidence',
    'University partnership obligations, complete only when their evidence is attached',
    'Investor ownership reporting and a legal obligation register of dates, owners and statuses',
  ] },
  { icon: 'actions', title: 'Exceptions and actions', lead: 'A rules engine watches the numbers so people do not have to.', items: [
    'Rules are data: change a threshold without a release',
    'Sixty kinds of rule, checked every hour',
    'Exceptions turn into actions with owners, helpers, checklists and escalation',
    'Actions can link to a business-plan initiative or the report they follow up',
    'Incidents with named roles, first tasks, situation reports, a kept log and a review. Not an alarm system',
    'Resident notices written from required parts and approved by a second person. Email and text are recorded, not sent',
  ] },
  { icon: 'forecast', title: 'Forecasts and scenarios', lead: 'Plan with a baseline that is scored against what actually happened.', items: [
    'Baseline leasing and occupancy forecasts with backtests',
    'Versions that are reviewed and published by someone other than the author, and locked once published',
    'An accuracy report on published versions',
    'What-if scenarios, always labelled hypothetical',
  ] },
  { icon: 'reports', title: 'Reports and meetings', lead: 'Take the numbers into the room, safely.', items: [
    'CSV, Excel and PDF that never show more than the dashboard, and a report builder',
    'Report approval before anything reaches a partner or investor',
    'Meeting mode with minutes, a decision register and frozen snapshots',
  ] },
  { icon: 'data', title: 'Data operations', lead: 'The people who keep the data honest get their own workspace.', items: [
    'Data health, refresh history and pipeline runs',
    'Metric certification and quality results',
    'A demonstration of failure and recovery that dashboards reflect immediately',
  ] },
]

export interface Story { code: string; title: string; text: string }

/** Two of the scenarios seeded in the synthetic portfolio, in the words the demonstration uses. */
export const STORIES: readonly Story[] = [
  { code: 'Scenario 1', title: 'Strong demand, weak conversion', text: 'Enquiries are healthy but applications are not following. The funnel points at the leasing process, not at marketing spend, so the right team gets the action.' },
  { code: 'Scenario 2', title: 'Strong leases, lower net beds', text: 'Executed leases look excellent. Cancellations explain why net leased beds are lower. Both are shown, apart, on purpose.' },
  { code: 'Scenario 3', title: 'A lease-up judged fairly', text: 'A new property is measured on its own trajectory, not against stabilised peers that started years earlier.' },
  { code: 'Scenario 4', title: 'Full, but costs rising', text: 'Occupancy looks healthy while NOI trails budget. Utilities, repairs and contracts show where it is going.' },
  { code: 'Scenario 5', title: 'Turns that run late', text: 'One property’s turns, backlog and repair spend tell the same story from three directions.' },
  { code: 'Scenario 6', title: 'A utility spike', text: 'Consumption leaves its expected band, an investigation is opened and the saving is recorded.' },
]

export type RoleGroup = DemoAccountGroup

/** What each demonstration role is for, keyed by user name (the sign-in list in shared/auth/demoAccounts is the source for names). */
export const ROLE_GROUPS: readonly RoleGroup[] = DEMO_ACCOUNT_GROUPS

export const ROLE_BLURBS: Readonly<Record<string, string>> = {
  'demo.ceo': 'An executive cockpit: briefing, scorecard and the material movements across all 16 properties. Also the opportunity board, benchmarks, the value record and acquisitions.',
  'demo.coo': 'Properties needing attention, staffing, meeting packs and the decision register. Also agreements, shared services, where time goes, running seasons and switching on automations.',
  'demo.cfo': 'NOI bridge, ledger, forecast quality, capital and covenants, and approvals. Also revenue assurance, payments, property tax, cash and reserves, deals and controls.',
  'demo.asset.east': 'Asset watchlist and investment measures for one region. Also appeals, reserves, deals, add-on prices and the capital planner.',
  'demo.regional.east': 'Ranked properties, a weekly review, approvals waiting and a team page. Also approvals of billing and deposit statements, why NOI moved, seasons and automations.',
  'demo.pm.e001': 'One property: its turn board, collections and budget, and nothing outside the grant. Also room assignment, deposits, move-in days, accommodation requests and field checks.',
  'demo.leasing': 'Pace, funnel, renewals and floor-plan pricing, with rate changes to propose. Also the lead desk, renewals, screening, lease changes and summer stays.',
  'demo.analyst': 'Pace curves, the forecast workbench and a report builder to schedule from. Also benchmarks, predictions and the leasing reviews.',
  'demo.marketing': 'Channels, campaigns to plan or pause, resident scores and move-out reasons. Also reputation, listing and fee checks and campus events.',
  'demo.partner': 'Partner obligations, packs, issues and commitments, with evidence. Also the campus calendar and partner blocks for short stays.',
  'demo.facilities': 'Turn board, triage, equipment and utility investigations for four properties. Also condition reports, energy, networks, stores and the turn and technician planners.',
  'demo.procurement': 'Contracts, purchase approvals, invoice checks and vendor performance. Also stores, warranties and the vendor planner.',
  'demo.development': 'Capital projects, change orders and draws, and stage gates that need evidence. Also new-building openings and deal diligence.',
  'demo.investor': 'Ownership position and distributions, by vehicle, per currency.',
  'demo.dataadmin': 'Data health, refresh and certification, plus access governance.',
  'demo.legal': 'Obligations, the risk register, inspections and insurance, never documents. Also licences and rules, conduct counts, accommodation decisions and control sign-off.',
}

export const FRESHNESS_LABELS: readonly { label: string; text: string }[] = [
  { label: 'Current', text: 'Refreshed within its agreed window and certified.' },
  { label: 'Stale', text: 'The data is older than its window. The figure stays visible and says so.' },
  { label: 'Partial', text: 'Some of what feeds the figure has not arrived.' },
  { label: 'Not certified', text: 'Calculated, but its definition has not been signed off.' },
  { label: 'Illustrative', text: 'Synthetic or hypothetical, as in every demonstration figure and every what-if scenario.' },
]

export const TRUST_POINTS: readonly Point[] = [
  { icon: 'badge', title: 'Calculated once', text: 'KPI and financial logic lives in the SQL semantic layer and the server. The browser only draws results, so a phone, a laptop and an export cannot disagree.' },
  { icon: 'layers', title: 'A ratio is a ratio of sums', text: 'Portfolio occupancy is total occupied beds over total beds, never the average of property percentages. Every metric has a hand-calculated test fixture.' },
  { icon: 'shield', title: 'Unavailable is not zero', text: 'No denominator, no value. A month that is not closed, or an account that is not mapped, makes a result provisional instead of hiding the gap.' },
  { icon: 'flow', title: 'Lineage and a glossary', text: 'Every measure traces to its source dataset, its definition and its assumptions. Open a figure and see where it came from.' },
  { icon: 'data', title: 'Governance you can inspect', text: 'Freshness classes, service notices, integration contracts and a governance scorecard are screens, not a binder on a shelf.' },
  { icon: 'key', title: 'Audit on every change', text: 'Every state change, approval and demonstration write is recorded with who did it and when.' },
]

export const ASSISTANT_POINTS: readonly Point[] = [
  { icon: 'lock', title: 'Fixed tools', text: 'Winston reaches data only through a short list of governed tools that call the same scoped services you use. There is no raw SQL, from you or from Winston.' },
  { icon: 'users', title: 'It acts as you', text: 'Tools run as the signed-in user, so it can never see a property, project or vehicle that you cannot.' },
  { icon: 'badge', title: 'Answers are labelled', text: 'Each answer carries the evidence it used, its freshness and certification, and what it is not able to say.' },
  { icon: 'key', title: 'His tools only read', text: 'No tool takes free text, a query or a write path, and a test fails the build if one ever does. A confirmed step goes through the same endpoint the screen uses.' },
  { icon: 'data', title: 'Budgeted and audited', text: 'Every request is checked, counted against a budget and audited. Usage records counts only, never the question or the answer.' },
  { icon: 'badge', title: 'On every page', text: 'Winston opens from the top bar, or docks beside your work on a wide screen, with starter questions for the page and your role.' },
  { icon: 'flow', title: 'Looks out for you', text: 'A short briefing on Home lists what needs you, from fixed rules over what you can already see. A quiet day says so.' },
  { icon: 'users', title: 'He prepares, you confirm', text: 'Twenty kinds of step, from an action to a scheduled report. You review each one, and the audit trail notes that Winston prepared it.' },
  { icon: 'bot', title: 'Works with no key', text: 'When the fuller mode is unavailable, Winston’s plain mode answers from the same tools. The demonstration never depends on a network.' },
]

export const SECURITY_POINTS: readonly Point[] = [
  { icon: 'lock', title: 'The server decides', text: 'Route guards in the browser are only convenience. Every request is authorised on the server, and scope is applied in SQL.' },
  { icon: 'key', title: 'No internal keys in the open', text: 'Routes, JSON, exports and notifications carry public GUIDs only. Internal identifiers never leave the data layer, and guard tests enforce it.' },
  { icon: 'shield', title: 'Sign-in done properly', text: 'Salted PBKDF2 hashes, a short-lived access token held in memory and a rotating refresh token in an httpOnly cookie.' },
  { icon: 'users', title: 'Separation of duties', text: 'Reports, forecast versions, stage gates, partner packs and annual targets are approved by someone other than their author.' },
  { icon: 'layers', title: 'Restricted by type', text: 'A capital project, partner agreement or ownership vehicle is reached only through a grant of its own type, never through region or portfolio access.' },
  { icon: 'shield', title: 'Hardened edges', text: 'Closed by default, rate limited, locked after failed sign-ins, strict headers and content policy, and errors that reveal nothing. Every request carries a correlation id into the audit trail.' },
  { icon: 'data', title: 'Least privilege underneath', text: 'Three database roles, an API that cannot change facts, triggers that make history permanent, and secrets that live only in user-secrets or the environment, never in source control.' },
  { icon: 'phone', title: 'Nothing sensitive on the device', text: 'The installed app keeps only its own shell. No API response is ever stored, so an offline phone shows no figures, and a build test checks it.' },
]

export interface Step { who: string; username: string; do: string; say: string }

/** The tour, from docs/demo-script.md, limited to what is built. */
export const TOUR: readonly Step[] = [
  { who: 'Executive', username: 'demo.ceo', do: 'Sign in. Read the briefing, then the scorecard and the material movements.', say: 'One configuration names this role\'s home. The sentences print the same certified numbers as the cards.' },
  { who: 'Regional manager', username: 'demo.regional.east', do: 'Open Performance. In the property comparison, open E-004, then use the scenario switcher.', say: 'Pace lags target and last year at the same point. Lease execution and physical occupancy are kept apart on purpose.' },
  { who: 'Business analyst', username: 'demo.analyst', do: 'Open the leasing view, change the term, compare with the prior cycle, step through the pace chart with the arrow keys.', say: 'Matched pace curves and a funnel that is a table, because a funnel chart would mislead.' },
  { who: 'Finance', username: 'demo.cfo', do: 'Open Finance. Read the basis line, then the NOI bridge, then open the lowest property.', say: 'Every figure names its period, currency, budget version and certification.' },
  { who: 'Property manager', username: 'demo.pm.e001', do: 'Paste the address of a property outside Harborstone.', say: '"Not available to you." The server decides, and the page reveals nothing about the property.' },
  { who: 'Data administrator', username: 'demo.dataadmin', do: 'Open Data health, simulate a pipeline failure, then go to a dashboard.', say: 'The dashboard turns stale straight away, through the same freshness path every figure uses.' },
]

/** The honest note shown on every page's footer and on the tour. */
export const SYNTHETIC_NOTE =
  'Campus Insights is a standalone demonstration. The portfolio of 16 properties, 11,000 beds, 9 campuses and 4 regions, and every university, person and figure in it, is fictional and synthetic. Nothing here describes a real company.'

export const pageFor = (path: string): SitePage | undefined => SITE_PAGES.find((p) => p.path === path)
