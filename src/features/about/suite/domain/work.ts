/**
 * What the suite can now do, beyond reading figures (industry expansion V0 and V5 to V7). Each entry names what is built, where a person finds it in Campus Insights and who
 * uses it. src/gates/aboutSuite.test.ts keeps the counts and the review list in step with the code.
 */
import { MORE_KINDS } from '../../../../shared/widgets/logic/formsMore'

export interface Feature { title: string; where: string; who: string; text: string; items: readonly string[] }

export const BENCH: readonly Feature[] = [
  { title: 'Real tables', where: 'Me, then Reviews, then any review', who: 'Anyone who can read the review', text: 'Sort, filter, reorder and hide columns, saved on your device.', items: ['The table acts on every row, not only the first few', 'Tap a bar, cell or slice to narrow the rows, or choose Rows about with the keyboard'] },
  { title: 'Select and act', where: 'On a review’s list', who: 'People with the action’s permission', text: 'One action across many rows, each row checked and audited on its own, with a result for each.', items: ['Approvals are never done in bulk', 'The person who asked cannot be the one who answers'] },
  { title: 'Everything about a row', where: 'Open a row', who: 'Anyone who can read the review', text: 'A side panel with its history, the amounts that make up its total, evidence references and the actions you can take.', items: ['Evidence is a title and a reference code, never a file or a link'] },
  { title: 'Queues and review mode', where: 'On each review', who: 'Anyone who works it', text: 'Mine, waiting for approval, due this week and nothing open, then step through rows one at a time.', items: ['Built to work on a phone'] },
]

export const PLAN_AND_DECIDE: readonly Feature[] = [
  { title: 'Opportunity board', where: 'Me, then Reviews, then Opportunity board', who: 'People who can see the portfolio', text: 'Every finding with money on it, ranked, with its basis and the review that owns it.', items: ['Owed once, missed each month, estimated savings and money at risk are kept apart', 'No total is taken across kinds, so nothing is counted twice', 'Something you may not read is absent, never shown as zero'] },
  { title: 'Benchmarks', where: 'Me, then Reviews, then Benchmarks', who: 'People who can see the portfolio', text: 'One measure across every property.', items: ['Physical occupancy, leased occupancy or NOI margin', 'A strip of every property, rank month by month, regions side by side and the year before'] },
  { title: 'Six planners', where: 'Work, then Planners', who: 'Property, facilities, asset and procurement roles', text: 'A proposal with its goal and constraints stated, and what could not be satisfied listed above it.', items: ['Room assignment, turn schedule, move weekend staffing, technician day, capital allocation and vendor award', 'Change crews or budget and ask again', 'Nothing applies itself: you accept the lines you tick'] },
  { title: 'Decision lab', where: 'Work, then Decisions', who: 'People asked to decide', text: 'Each option can carry projected figures and what each rests on, reviewed against what happened.', items: ['Calibration by kind of decision, never by person', 'Too few reviewed figures show a count and no median', 'A link from an open decision to rehearse it in a season'] },
  { title: 'The season', where: 'Work, then Season', who: 'Managers and executives; platform and data roles run it', text: 'A simulated season that answers your choices week by week, and puts the data back afterwards.', items: ['Lease-up crunch, storm week, turn weekend, rate shock and enrolment fall', 'Rent, concession, follow-up speed, staff hours and outside crews, each within a range', 'A banner stays up while a season is held, and exports say so', 'These are the rules of a demonstration, not a forecast of any market'] },
  { title: 'Predictions with a record', where: 'Work, then Predictions', who: 'People who can see the portfolio', text: 'Each shows how often it was tried and how far off it was.', items: ['A prediction with a poor record is withheld and shows no figures', 'Each figure is the mean of past values, nothing more', 'Nothing here is about an individual applicant or resident'] },
]

export const LOOK_DEEPER: readonly Feature[] = [
  { title: 'Record pages', where: 'From search or a link on a page', who: 'Anyone who may read that kind of record', text: 'One page for a property, building, unit, lease, vendor, equipment, project, campus or deal.', items: ['Facts, sections, a timeline and what is open on it', 'Start a conversation about it'] },
  { title: 'Why NOI moved', where: 'Finance, then Why NOI moved', who: 'Finance readers', text: 'Net operating income opened one part at a time, largest effect first.', items: ['Each category has a named owner and related pages'] },
  { title: 'Where time goes', where: 'Work, then Where time goes', who: 'Operations readers', text: 'The steps, days waiting and returns for lead, turn, purchase, deposit and approval paths.', items: ['By step and team only: nothing names or measures a person', 'Before and after a recorded process change, with case counts'] },
  { title: 'The value record', where: 'Work, then Value record', who: 'People who can see the portfolio', text: 'What findings came to, once someone acted.', items: ['Measured, estimated and not known are never added together', 'An estimate states the rule it rests on'] },
]

export const AUTOMATE: readonly Feature[] = [
  { title: 'Automations', where: 'Work, then Automations', who: 'Chief operating, regional and data administrator roles build and switch on; action writers use the drafts', text: 'When this happens, draft an action with a checklist and tell a role.', items: ['Only listed triggers and steps can be combined', 'A dry run counts how often it would have fired over ninety days', 'A second person switches it on, and a draft becomes an action only when a person creates it'] },
  { title: 'Suggested plans', where: 'On an exception, when you draft an action', who: 'Whoever is acting on it', text: 'Each kind of warning comes with a suggested plan to start from.', items: ['A person edits and saves; nothing is created on its own'] },
  { title: 'Field checks', where: 'Work, then Field checks; technicians on their Crew job', who: 'Property managers and field technicians', text: 'Phone checklists for move-in, move-out, unit, pest and water checks with condition codes.', items: ['Good, worn, damaged, missing or not checked', 'Online only, with no photos or files', 'A flagged check can draft an action'] },
  { title: 'Tools beside the page', where: 'The Tools button in the top bar', who: 'Each role sees its own', text: 'Small calculators that start from what you are looking at and show their working.', items: ['Lead follow-up plan, renewal offer price, billing put-right and re-let value', 'Deposit deadline clock, thirteen-week cash, appeal value and cash stress', 'Hold or sell, missed-date exposure, reorder point, total monthly cost and opening slip', 'Read-only: a tool never changes a record'] },
  { title: 'Winston', where: 'The Winston button in Campus Insights', who: 'Campus Insights staff', text: 'Knows the new reviews and pages, and briefs you on what is due.', items: ['Say plan my day to line up your inbox, calendar and duties', 'Ask to rehearse a decision and Winston takes you to the season', 'The briefing raises amounts at risk by a date and flagged field checks', 'Anything that changes a record is confirmed by you first'] },
]

/** The headings of Me, then Reviews, and the reviews under each. A test keeps them the same as the app's own list. */
export const REVIEW_AREAS: readonly { title: string; codes: readonly string[] }[] = [
  { title: 'Leasing and market', codes: ['leads', 'renewals', 'shortstays', 'screening', 'changes', 'market', 'experience', 'reputation', 'campus'] },
  { title: 'Money and capital', codes: ['opportunities', 'benchmarks', 'assurance', 'payments', 'addons', 'contracts', 'capital', 'close', 'tax', 'cash', 'deals', 'agreements', 'openings', 'fees', 'supplychain'] },
  { title: 'Residents and buildings', codes: ['movedays', 'assignments', 'deposits', 'utilities', 'energy', 'condition', 'requests', 'programmes', 'network', 'access'] },
  { title: 'People and risk', codes: ['people', 'risk', 'emergencies', 'licences', 'conduct', 'accommodations', 'sharedservices', 'controls'] },
]

/** The chart forms shown live on the work page: every newer form, drawn from the gallery’s own made-up samples. */
export const LIVE_FORMS: readonly string[] = MORE_KINDS
