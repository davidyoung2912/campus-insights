import { CHOOSE_ORDER, PRODUCTS, SUITE_PATH, type ProductId } from '../../../../shared/product/product'
import { workbenchPage } from '../../domain/workbench'
import { visionPage } from './vision'
import { SUITE_LEDE, SUITE_NAME, SUITE_TAGLINE } from './brand'
import type { SitePage } from '../../domain/content'
import { SITE_PAGES, SYNTHETIC_NOTE } from '../../domain/content'
import type { Build, Capability } from '../../domain/next'
import { EXTENDED_SUITE } from '../../constituent/domain/extended/suite'
import oneLogo from '../../../../assets/logos/campus-one-logo.webp'
import oneSmall from '../../../../assets/logos/campus-one-small.webp'
import type { SiteConfig } from '../../domain/siteConfig'
import { OVERVIEW_FIGURES, PLATFORM_RULES, SIX_FACES } from '../../domain/architecture'

/**
 * The words of the Campus One About site (/one): the suite told as one product: six working apps and five proposed ones. As everywhere in the About sites, it describes only what is built, labels anything
 * else Partly built or Proposed, and names no real company or person. The figures are read from the Architecture page's data, which a gate checks against the code, so the
 * suite pages cannot disagree with it. src/gates/aboutSuite.test.ts keeps the app order, the labels and the wording honest.
 */

export { SUITE_LEDE, SUITE_NAME, SUITE_TAGLINE }

/** The technical pages are the Campus Insights ones with identical content, drawn here inside the Campus One frame (its own header and menu) so the Campus Insights About site is untouched. */
const TECHNICAL: readonly SitePage[] = SITE_PAGES.filter((p) => p.group === 'technical')

/** Intelligence sits in the top row, beside the Overview, and Campus One tells its own suite-wide version of it (suite/domain/intelligence.ts). */
const INTELLIGENCE: SitePage = { path: 'intelligence', label: 'Intelligence', title: 'Intelligence across one community', summary: 'Why Campus One adds intelligence, the principles it keeps, and how each app’s version is shaped for the people who use it.' }

/** DataScope sits right of Intelligence (suite/domain/datascope.ts). */
const DATASCOPE: SitePage = { path: 'datascope', label: 'DataScope', title: 'DataScope: see the figure, then take it apart', summary: 'Governed exploration across Campus One: ask, turn, compare, explain and act, with each audience kept to its own data.' }

/** Collaboration sits beside Intelligence: a core feature of Campus One (suite/domain/collaboration.ts). */
const COLLABORATION: SitePage = { path: 'collaboration', label: 'Collaboration', title: 'Collaboration is a core feature of Campus One', summary: 'One record, one owner and one conversation, from the resident to the regional manager, with each audience kept to its own side.' }

/** The Workbench sits beside Collaboration; Tools is one of its sections (suite/domain/tools.ts). */
const WORKBENCH: SitePage = workbenchPage('Workbench: the next step, right beside the page', 'Tools across Campus One, and the Campus Insights Workbench around them: work it out, check it and see the story, without leaving the page.')

export const SUITE_PAGES: readonly SitePage[] = [
  { path: '', label: 'Overview', title: 'One platform. Multiple experiences. Every stakeholder.', summary: 'Campus One is one platform for student housing: eleven apps, six working and five proposed, so each person gets an app of their own and every app tells the same truth.' },
  INTELLIGENCE,
  DATASCOPE,
  COLLABORATION,
  WORKBENCH,
  { path: 'work', label: 'Reviews', title: 'From reading the numbers to running the work', summary: 'Reviews that act, an opportunity board, planners, a season to rehearse in, predictions that show their record and automations that only draft.' },
  { path: 'together', label: 'Events', title: 'One event, many apps', summary: 'Follow an arrival, a fee, a treatment, a building opening and more as each crosses from one app to the next.' },
  { path: 'apps', label: 'The Apps', title: 'An app for each person in the story', summary: 'Eleven apps, six working and five proposed: who each is for, what it does today and what comes next.' },
  { path: 'platform', label: 'One Platform', title: 'Many experiences, one foundation', summary: 'Shared data, shared definitions and shared rules, with a hard wall between audiences, so each app can be simple and all of them can be trusted.' },
  { path: 'ecosystem', label: 'Ecosystem', title: 'One platform, a home for everyone involved', summary: 'Eleven apps for our team, residents and families, and partners: six working and five proposed, each labelled for what is built today.' },
  { path: 'next', label: "What's Next", title: 'What is built, and what comes after', summary: 'Every idea for the suite is labelled Built, Partly built or Proposed against what the demonstration does today.' },
  visionPage,
  ...TECHNICAL,
]

export const SUITE_SITE: SiteConfig = {
  product: 'insights', brandLogo: { logo: oneLogo, small: oneSmall }, name: SUITE_NAME, basePath: SUITE_PATH, tagline: SUITE_TAGLINE.toUpperCase(), slogan: SUITE_LEDE,
  pages: SUITE_PAGES, endPath: 'next', groupLabel: 'For technical readers',
  signIn: { to: '/', label: 'Choose your app' }, signedIn: { to: '/', label: 'Open your app' },
  footer: { title: 'Pick the app that is yours', lead: 'One platform. Choose the app for your part in the story, and look around a fictional portfolio.', tourLabel: 'See what comes next' },
  note: SYNTHETIC_NOTE,
}

export const suitePageFor = (path: string): SitePage | undefined => SUITE_PAGES.find((p) => p.path === path)

/** Figures drawn from the Architecture data, so there is one source. */
const fig = (label: string) => OVERVIEW_FIGURES.find((f) => f.label === label)!
export const SUITE_FIGURES: readonly { value: string; label: string; note: string }[] = [
  { ...fig('apps'), note: 'six working, five proposed' },
  { ...fig('access domains'), note: 'a hard wall between audiences' },
  { ...fig('SQL tables'), note: 'one database, one set of definitions' },
  { ...fig('API operations'), note: 'one contract behind every app' },
  { ...fig('role workspaces'), note: 'in Campus Insights alone' },
  { value: '0', label: 'real records', note: 'every property, person and figure is fictional' },
].map((f) => ({ value: f.value, label: f.label, note: f.note ?? '' }))

export const SUITE_PILLARS: readonly { title: string; text: string }[] = [
  { title: 'Working together', text: 'Collaboration is a core feature: every open item has an owner, the conversation sits on the record, and residents, vendors and partners each have their own side of it.' },
  { title: 'One platform', text: 'Every app reads the same warehouse, the same definitions and the same audit trail. A bed counted in Leasing is the bed counted in Insights.' },
  { title: 'Multiple experiences', text: 'A prospect, a resident, a guarantor, a vendor technician, a partner and a regional manager have nothing in common but the building. So each gets an app made for them, and nothing else.' },
  { title: 'Every stakeholder', text: 'The person who signs, the person who pays, the person who fixes, the person who funds and the person who decides all see their part, at the level their relationship allows.' },
]

/** What the suite gained when it began to run the work, not only report it. */
export const SUITE_NEW: readonly { title: string; text: string }[] = [
  { title: 'Reviews that act', text: 'Dozens of areas, from leads and deposits to tax, openings and access, each with rows you can work, history, evidence references and a second person for money.' },
  { title: 'Money you can find', text: 'One ranked board of findings with money on them, each with its basis, and no total across kinds.' },
  { title: 'Plans you approve', text: 'Six planners propose room, turn, move-day, technician, capital and vendor choices, and say what they could not satisfy.' },
  { title: 'Rehearse first', text: 'A simulated season answers your choices week by week, then puts the data back. Decisions are reviewed against what was projected.' },
  { title: 'Asked once, heard everywhere', text: 'A resident asks in Living, a crew records on a unit, a leasing manager hears an opening is late, and each lands where the work is done.' },
  { title: 'Help that drafts', text: 'Automations, suggested plans, tools and Winston prepare. A person decides and confirms.' },
]

export const SUITE_ONE_RECORD: readonly { title: string; text: string }[] = [
  { title: 'Residents ask', text: 'Arrival, cancellation, room change, add-ons, accommodation, lockout and lost fob each become a record on the review that handles them. The resident sees Waiting or Handled.' },
  { title: 'Crews record', text: 'A treatment, replacement, part used or door repair on an assigned unit job reaches the matching review.' },
  { title: 'Leasing learns', text: 'Mandatory fees show on public listings, lost-lead reasons add up and late openings reach the leasing manager.' },
]

export interface SuiteApp { id: ProductId; role: string; headline: string; today: readonly string[] }

/** What each app does today (built, per the project notes; what is still ahead comes from `stillAhead.ts`), in the order the choose-your-app page shows them. */
const APPS: Readonly<Record<ProductId, Omit<SuiteApp, 'id'>>> = {
  ...EXTENDED_SUITE,
  insights: {
    role: 'The team: corporate, regional and property staff, finance, asset, development, partners, investors and legal.',
    headline: 'Sixteen role workspaces over one fictional portfolio, with a watcher and an assistant.',
    today: ['A home for each role, built for the decisions that role makes', 'Leasing, occupancy, renewals, pricing, collections, finance, facilities, development, partnerships and risk, each figure with its definition', 'Reviews that run the work: leads, renewals, deposits, payments, tax, cash, openings, fees, access and many more, with history, evidence and a second person for money', 'An opportunity board, benchmarks, record pages, why NOI moved, where time goes and a value record', 'Planners that propose, a season to rehearse in, predictions that show their record and automations that only draft', 'Exceptions that become owned actions, approvals, meetings, reports and forecasts', 'Mycroft watches the data and finds problems while they are small, and Winston explains, guides and prepares the next step'],
  },
  leasing: {
    role: 'Prospects, applicants and touring families, and the property team that answers them.',
    headline: 'Browse, tour, apply: with the date every number was checked.',
    today: ['Published properties with amenities, availability and rent, each with the date it was checked; an unknown count is never shown as zero', 'Approved answers to common questions, and a hand-off of a question to a person', 'Staffed tours that can be moved or cancelled by reference', 'A verified prospect saves places and hands off to the application; a lease report issues a Campus Living invitation', 'For the property team, a funnel from lead to tour to application, a recorded reason when a lead does not go ahead and a card for openings running late', 'Mandatory monthly fees on each public listing, and a form for group or summer stays'],
  },
  living: {
    role: 'Residents, from the weeks before arrival to the day they hand back the keys.',
    headline: 'One app that follows you through your lease.',
    today: ['A journey of six lease phases; the server decides which tabs you see', 'Notices and things to confirm, where silence is never taken as agreement', 'Move-in readiness, a booked arrival and an inspection', 'Repairs you can follow, parcels, guest passes, amenity booking and a balance in plain words', 'A household: roommate introductions, an agreement, a chore rota, a packing list and a bill split', 'Events, a moderated board and clubs at your own property', 'Ask the office: confirm arrival, ask to cancel, change room, roommate preferences, add-ons, an accommodation, a lockout or a lost fob, and see whether it is handled'],
  },
  family: {
    role: 'Guarantors, authorised payers and emergency contacts.',
    headline: 'Peace of mind, with only what your relationship allows.',
    today: ['An invitation by link, then a task centre for documents and a simulated signing hand-off', 'Charges and a simulated payment hand-off that records a reference and never an amount or a card', 'Move-in logistics and building notices, with choices over how to be told', 'An emergency contact sees emergency notices only, and emergencies cannot be turned off'],
  },
  crew: {
    role: 'Vendors, contractors and turn crews, and the property team that reviews their work.',
    headline: 'A queue, a checklist, evidence and a clean hand-over.',
    today: ['A company, its roster and its compliance documents, with state worked out from the dates', 'A work queue: accept, decline with a reason, assign a worker, ask a question', 'Work on site: arrival, checklist, hours and materials, sample pictures and exceptions', 'The property team’s review: accept, send back for rework or reject, with a fixed reason', 'Turn crews working a floor in one phase, and seven performance measures watched by Mycroft', 'Record on a unit (treatment, replacement, part used, door repair) and short pest, water and unit checks on the job'],
  },
  connect: {
    role: 'University and partnership representatives, and the property team that reports to them.',
    headline: 'Aligned on the numbers, at the level an agreement allows.',
    today: ['Agreements that say what each partner role may view, comment on or submit', 'A property summary in which a count under five beds is never shown', 'An agreed scorecard and approved reporting packages that a second person signed off', 'Obligations with evidence recorded as a title and a reference code, never a link or a file', 'An evidence room with short comments that staff answer once, and an audit of who opened it'],
  },
}

export const SUITE_APPS: readonly SuiteApp[] = CHOOSE_ORDER.map((id) => ({ id, ...APPS[id] }))

export const appName = (id: ProductId): string => PRODUCTS[id].name

export interface Step { title: string; text: string }

/** One lease year across the suite, in the order a person meets it. Each step names an app and says only what that app does today. */
export const SUITE_STORY: readonly Step[] = [
  { title: 'A family finds a place', text: 'In Campus Leasing a family browses a property, sees how recently its availability was checked and which monthly fees are mandatory, asks a question and books a staffed tour. Nothing is promised that has not been checked.' },
  { title: 'A lease is reported, and an invitation follows', text: 'When the application system reports a lease, Campus Leasing issues a Campus Living invitation. The application itself stays in the system that owns it.' },
  { title: 'A guarantor is brought in', text: 'In Campus Family the guarantor is invited by link, sees only the documents and charges their own relationship covers, and hands off to signing and payment.' },
  { title: 'The unit is made ready', text: 'Campus Crew turn crews work a floor in one phase, and the property team sees each unit’s readiness on the turn board in Campus Insights before the move-in date.' },
  { title: 'A resident moves in and settles', text: 'In Campus Living the resident confirms the checklist, books an arrival hour, inspects the room and meets the household. Repairs, parcels, requests to the office and events follow.' },
  { title: 'A partner sees the same truth', text: 'In Campus Connect a university representative sees an agreed scorecard of bed counts, approved by a second person. Never a resident, and never a count that could identify one.' },
  { title: 'The team sees it all, and acts', text: 'In Campus Insights the team sees pace, occupancy, turns and receivables, works the reviews, ranks findings on the opportunity board and plans the next steps. Mycroft finds what slips, Winston explains it, and a person decides.' },
]

export const SUITE_PROMISES: readonly string[] = [
  'Every figure comes from one certified calculation, so the apps cannot disagree.',
  'Each audience reaches only its own endpoints, and the server decides: hiding a button is never the control.',
  'Each app shows the least it needs. Residents are codes, a vendor sees its own jobs, a partner never sees a count under five.',
  'Payments, signing and applications stay in the systems that own them. The suite hands off and records a reference.',
  'A person decides anything that matters. The intelligence prepares; people confirm.',
  'Everything on screen is fictional, and anything simulated says so.',
]

export { PLATFORM_RULES, SIX_FACES }

const cap = (key: string, title: string, status: Build, lead: string, items: readonly string[], today: string, missing: string): Capability => ({ key, title, status, lead, items, today, missing })
const idea = (key: string, title: string, lead: string, items: readonly string[]): Capability => cap(key, title, 'Proposed', lead, items, '', 'Nothing exists yet.')

export const SUITE_NEXT: readonly Capability[] = [
  cap('O1', 'Working beside a customer’s system of record', 'Proposed', 'Connect Campus One to the systems a customer already runs, rather than replace them.', ['A considerate connection that reads what it needs', 'The customer’s system stays the system of record', 'Every customer-specific fact confirmed with the customer first'], 'The receiving end is built: staging, contracts, lineage, freshness and a change-capture seam, and it is shown on the Entrata page.', 'Any connection to a real system. The demonstration never makes one.'),
  cap('O2', 'Real hand-offs for money, signing and applications', 'Proposed', 'Replace the simulated hand-offs with the real systems, keeping the rule that the suite records a reference and never holds a card or moves money.', ['Payment, signing and application systems chosen by the customer', 'Status moves only when the system reports it'], 'Simulated hand-offs record a reference, and every screen says so.', 'The real systems.'),
  cap('O3', 'Notices that are actually delivered', 'Partly built', 'Notices, reminders and tour reminders reach people by the channel they chose.', ['Choices per audience, with emergencies never switchable off', 'A delivery log a person can read'], 'Choices, quiet hours and a delivery log are worked out and shown; nothing is sent.', 'Real delivery, and reminder and expiry jobs.'),
  cap('O4', 'Partner results linked to project and asset performance', 'Partly built', 'Show a partner how the agreement’s obligations connect to the project and the asset it serves.', ['Obligations, evidence and scorecards are already there', 'A link from partner performance to project and asset results'], 'Agreements, scorecards, obligations and the evidence room are built.', 'The link between partner performance and project or asset results.'),
  cap('O5', 'One sign-in, several apps', 'Proposed', 'A person who plays more than one part, such as a guarantor who is also a prospect, should not need to juggle accounts.', ['One account that switches between its relationships', 'No mixing of what each relationship may see'], 'Each app has its own sign-in, and a person belongs to one access domain.', 'Switching between apps from one sign-in.'),
  cap('O6', 'An assistant in the other apps', 'Proposed', 'A bounded assistant for the people who are not staff, with the same limits: fixed read-only tools, their own scope and a person confirming.', ['Only after approval for each audience', 'Never over another audience’s data'], 'Winston is for Campus Insights staff only. The other five working apps run on rules and approved text.', 'Any assistant outside Campus Insights.'),
]

export const SUITE_NEXT_ROUND: readonly Capability[] = [
  cap('O7', 'Hand-offs left to close', 'Partly built', 'The last steps between apps that were planned and are not there yet.', ['A conduct notice to a resident', 'A lockout entry at the front desk', 'A leasing manager proposing a fee waiver', 'Arrival slots booked in Campus Living on the Move-in days review'], 'Residents can ask, report and confirm; crews record on units; the leasing manager sees late openings.', 'These four hand-offs.'),
  cap('O8', 'Workrooms around the reviews', 'Proposed', 'Digests of counts, incident channels and announcements tied to the new reviews.', ['Counts only, never details, in a digest', 'A temporary channel for a move day'], '', 'Nothing exists yet.'),
  cap('O9', 'Punch items worked in the field', 'Proposed', 'Close an opening’s punch list from Campus Crew, item by item.', ['Each item with an owner and a state'], '', 'The programme holds weekly counts only, with no items to close.'),
]

export const SUITE_FUTURE: readonly Capability[] = [
  idea('F1', 'A shared calendar for the lease year', 'One timeline of what is due: tours, move-in, renewal offers, obligations and inspections, for each person’s own part.', ['Each person sees only their own dates', 'Reminders by the channel they chose']),
  idea('F2', 'Moments that span apps', 'Some moments belong to several people at once, such as move-in day or renewal.', ['A resident, a guarantor and the property team see the same moment from their own side', 'Nothing is shared that a relationship does not allow']),
  idea('F3', 'A partner’s view of student success', 'Aggregated, consented outcomes for a university partner, always above the suppression floor.', ['Agreed measures only', 'Never resident-level data']),
  idea('F4', 'An installable suite launcher', 'Install Campus One once and land on the app that is yours.', ['Remembers your apps on this device', 'Never signs anyone in by itself']),
]
