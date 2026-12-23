import { PRODUCTS, type AppId } from '../../../../shared/product/product'
import { EXTENDED_OVERVIEWS, EXTENDED_TECHNICAL } from './extended'
import { suiteRolePage } from '../../suite/domain/role'
import { isVisionApp, visionAppPage } from '../../suite/domain/vision'
import { APP_PLANS, intelligenceAppPage } from '../../domain/agents'
import { collaborationAppPage, COLLAB_PLANS } from '../../domain/collaboration'
import { toolsAppPage, TOOL_PLANS } from '../../domain/tools'
import type { SitePage } from '../../domain/content'
import { dataScopeAppPage, SCOPE_PLANS } from '../../domain/datascope'
import type { SiteConfig } from '../../domain/siteConfig'
import { PRODUCT_PAGES } from './pages'

/**
 * The words of the About sites for Campus Family, Crew, Leasing and Connect (/<app>/about), as data. One shared page draws all four. Each says only what the demonstration does
 * today and labels the rest Preview or Planned (CLAUDE.md). Every person, company, university and figure is fictional, and every connection to another system is simulated.
 * Each site is its Overview, four product pages (`domain/pages.ts`), What's Next (`domain/next.ts`), Try it, then the technical pages below.
 */
export const CONSTITUENT_SITE_PAGES: readonly SitePage[] = [
  { path: '', label: 'Overview', title: '', summary: '' },
  { path: 'architecture', label: 'Architecture', title: 'How it is built', summary: 'One platform, one API and one database, with an address space, install and audience of its own.', group: 'technical' },
  { path: 'trust', label: 'Trust', title: 'Words you can rely on', summary: 'What each page says is what it does, with the date and the source, and an honest gap where there is no data.', group: 'technical' },
  { path: 'security', label: 'Security', title: 'Access that the server decides', summary: 'What your relationship allows is enforced on the server, never by hiding a button.', group: 'technical' },
  { path: 'status', label: 'Status', title: 'Honest about where it stands', summary: 'What works today, what is a preview and what is planned.', group: 'technical' },
] as const

/** Per-app words for the technical pages, beside the shared ones in ConstituentPages. */
export const TECHNICAL: Readonly<Record<AppId, { audienceNote: string; trust: readonly string[] }>> = {
  ...EXTENDED_TECHNICAL,
  family: { audienceNote: 'Family accounts are their own access domain: a family account cannot reach the property team\'s screens, and no staff account reaches Family.', trust: ['A task, document or charge always says its status and where that status came from.', 'A payment page is a simulated stand-in that records a reference. It never shows a card or bank field.', 'A notice says who it is from and when, and an emergency is never mixed with an offer.'] },
  crew: { audienceNote: 'Crew accounts are their own access domain, and a company sees only its own jobs, workers and batches. A technician sees only the jobs assigned to them.', trust: ['A scorecard measure is a ratio of sums, and one with nothing behind it says so instead of showing zero.', 'Evidence is a sample code in this demonstration, never a file.', 'Review decisions are kept with a reason, so a measure can be traced to what happened.'] },
  leasing: { audienceNote: 'A visitor needs no account and reaches only public pages. Saved choices need a verified email, and no resident or lease data is ever shown.', trust: ['Availability and rent carry an as-of date and a label for how recent the count is.', 'An unknown count is shown as unknown, never as zero, and rent is the rate card alone, never an all-in price.', 'Approved answers never promise a price, discount or lease term, and a person is always offered.'] },
  connect: { audienceNote: 'Connect accounts are their own access domain, reach only the agreements they are party to, and never see resident-level records.', trust: ['Each measure shows its definition, source and last refresh.', 'A group too small to be anonymous is hidden, and a measure with no data says so instead of showing zero.', 'A report is visible to a partner only after someone other than its author approved it.'] },
}

export type Availability = 'Working' | 'Preview' | 'Planned'
export interface Item { title: string; text: string; status: Availability }

export interface ConstituentOverview {
  /** The banner's one-line summary. */
  summary: string
  /** What the app is for, in two sentences. */
  intro: string
  points: readonly { title: string; text: string }[]
  /** The fictional demonstration people, as the sign-in page offers them. */
  people: readonly { name: string; story: string }[]
  items: readonly Item[]
  /** What the app never does, as promises about its limits. */
  limits: readonly string[]
  faq: readonly { q: string; a: string }[]
}

export const OVERVIEWS: Readonly<Record<AppId, ConstituentOverview>> = {
  ...EXTENDED_OVERVIEWS,
  family: {
    summary: 'The tasks, payments and move-in news a guarantor, payer or emergency contact is asked for, and nothing more than their relationship allows.',
    intro: 'Campus Family is for the people behind a resident. What you see depends on your relationship: a guarantor, an authorized payer and an emergency contact each get a different, smaller view.',
    points: [
      { title: 'Connected', text: 'You are invited by a link, activate once and see only what your own relationship covers.' },
      { title: 'Informed', text: 'Move-in steps and property notices reach you in plain words, and you choose which ones you receive.' },
      { title: 'Assured', text: 'Every document, payment and notice says what it is and who it is for. Nothing happens on your behalf.' },
    ],
    people: [{ name: 'Guarantor', story: 'Guarantor on one lease' }, { name: 'Authorized payer', story: 'Pays specific charges only' }, { name: 'Emergency contact', story: 'Hears about emergencies only' }, { name: 'Family supporter', story: 'Supports, with no contract' }, { name: 'Move-in delegate', story: 'Helps with arrival only' }],
    items: [
      { title: 'Family supporter', text: 'A role the resident gives, with what is shared, for how long and by whom in their hands. Shared move-in progress, tasks, property guides and notices, choices, questions and approved answers. Nothing is sent.', status: 'Working' },
      { title: 'Move-in delegate', text: 'A second role the resident gives, for arrival only: the appointment and a text pass, tasks, a simulated pickup by task code at the front desk, shared status, delay reports, contact details and notices. No key or door access.', status: 'Working' },
      { title: 'Invitation and activation', text: 'A person from the property team offers an invitation; the invitee opens the link, checks the details and activates. The offer can be revoked.', status: 'Working' },
      { title: 'Your tasks and documents', text: 'A task centre for a guarantor: what to sign and what proof to send, each by status and reference code. Signing is a simulated dialog and no document content is stored.', status: 'Working' },
      { title: 'Your guaranty record', text: 'For a guarantor: the matched obligation in plain words with its dated changes, your own history and receipts, a question tied to your guaranty, and an insurance expiry reminder. When the guaranty ends, its task, payment and move-in pages close. The records come from a simulated source.', status: 'Working' },
      { title: 'Charges and payment', text: 'See the charges your relationship covers and pay through a simulated hosted page that records a reference. No card or bank detail is asked for anywhere, and an amount is never sent by the page.', status: 'Working' },
      { title: 'Move-in and notices', text: 'A move-in checklist and property notices. An emergency contact sees emergency notices only, and emergencies cannot be turned off. Nothing is actually sent.', status: 'Working' },
      { title: 'Review of proof, appointments', text: 'Staff review of the proof a guarantor sends, and booking an appointment. Not built.', status: 'Planned' },
    ],
    limits: [
      'A relationship decides what is shown. Hiding a button is never the control: the server decides.',
      'Resident records, account details and lease documents are shown only where your relationship makes you a party to them.',
      'No payment is real. The hosted page is a stand-in that records a reference.',
    ],
    faq: [
      { q: 'Can I see my student\'s whole account?', a: 'No. A guarantor, a payer and an emergency contact each see only the part their relationship covers, and an emergency contact sees emergency notices only.' },
      { q: 'Does anything here move money?', a: 'No. Payment goes to a simulated page that records a reference, and the demonstration connects to no payment system.' },
      { q: 'Who are the people in it?', a: 'Fictional. Every person, property and figure is synthetic.' },
    ],
  },
  crew: {
    summary: 'Work for vendors and turn crews: an assigned queue, the visit in the field, the property\'s review and the scorecard that follows.',
    intro: 'Campus Crew is for the companies and people who do the work. A vendor sees only the jobs assigned to it, and a technician only the work they lead.',
    points: [
      { title: 'Tap', text: 'Accept or decline a job, or ask one fixed-topic question, from the queue.' },
      { title: 'Complete', text: 'Arrive, tick the checklist, add materials and labour, attach sample evidence and hand over.' },
      { title: 'Done', text: 'The property reviews the work. It is accepted, sent back for rework or rejected with a reason.' },
    ],
    people: [{ name: 'Vendor administrator', story: 'Runs the company account' }, { name: 'Dispatcher', story: 'Accepts and assigns work' }, { name: 'Field technician', story: 'Does the work on site' }],
    items: [
      { title: 'Company and workers', text: 'Your company, its coverage and documents, and whether it and each worker can take new work, worked out from dates and a hand-set suspension.', status: 'Working' },
      { title: 'The work queue', text: 'Offers that expire, accept, decline, assign to a worker and ask a question with a fixed topic and a short note.', status: 'Working' },
      { title: 'The visit in the field', text: 'Arrive, a fixed checklist, material and labour lines, an exception with a reason and complete. Evidence is a sample picture code; nothing is uploaded.', status: 'Working' },
      { title: 'Property review', text: 'The property team accepts, sends back for rework (at most twice) or rejects, and every decision is audited.', status: 'Working' },
      { title: 'Record on the unit', text: 'On an accepted job for a unit, say it was treated, needs something replaced, had a part used or had a door repaired. The property office sees it and closes it; the work order does not change.', status: 'Working' },
      { title: 'Unit checks', text: 'The assigned person records a pest, water or unit inspection check once they have arrived, as fixed answers only: no photos, files or free text.', status: 'Working' },
      { title: 'Turn crews', text: 'A crew lead\'s day on one floor of one building in one phase, with each unit marked done or for rework.', status: 'Working' },
      { title: 'Scorecards', text: 'Seven measures of the company\'s own work, with no worker named. The starting values are untuned.', status: 'Working' },
      { title: 'Invoices and door credentials', text: 'Not built.', status: 'Planned' },
    ],
    limits: [
      'A vendor sees only its own company and the jobs assigned to it.',
      'Evidence is a sample code, never a file, and no door credential is issued.',
      'A job that has a visit cannot be quietly reassigned.',
    ],
    faq: [
      { q: 'Can a technician see every job?', a: 'No. A technician sees only the batch or job they lead or are assigned.' },
      { q: 'Is anyone ranked?', a: 'Scorecards describe the company\'s work and name no worker.' },
      { q: 'Are the companies real?', a: 'No. Every company and person is fictional.' },
    ],
  },
  leasing: {
    summary: 'Browse what is open with the time it was checked, ask a question, book a tour and hand off to the application, without having to sign in first.',
    intro: 'Campus Leasing is for people looking for a place. It opens to a visitor, shows what is known and when, and leaves every promise to a person.',
    points: [
      { title: 'Browse', text: 'Properties, amenities and rent from the rate card, with open beds and how recent the count is.' },
      { title: 'Tour', text: 'Book a staffed tour for a time that is free, and move or cancel it with your reference.' },
      { title: 'Apply', text: 'Hand off to the application, which is simulated, and carry your details into Campus Living if you sign a lease.' },
    ],
    people: [{ name: 'Visitor', story: 'Just looking, not signed in' }, { name: 'Verified prospect', story: 'Verified, with saved choices' }, { name: 'Applicant', story: 'Completing an application' }, { name: 'Co-applicant', story: 'Invited to someone’s application' }, { name: 'Guarantor', story: 'Guaranteeing someone’s lease' }, { name: 'Family supporter', story: 'Helping a student choose' }, { name: 'Leasing consultant', story: 'Follows up and books tours' }, { name: 'Tour coordinator', story: 'Runs tour day' }, { name: 'Leasing manager', story: 'Leads leasing results' }, { name: 'Marketing manager', story: 'Creates qualified demand' }],
    items: [
      { title: 'Browse properties', text: 'Public pages with amenities, rate-card rent and open beds shown with an as-of date and a confidence label. An unknown count is never shown as zero.', status: 'Working' },
      { title: 'Fees beside the rent', text: 'A property page lists the monthly fees every lease carries, on top of rent, when any are recorded.', status: 'Working' },
      { title: 'Group or summer stay', text: 'A verified prospect or applicant asks for 1 to 500 beds for a summer, intern or group stay. The leasing team sees it; nothing is held or priced until they answer.', status: 'Working' },
      { title: 'For the leasing team', text: 'A consultant records why a lead did not go ahead, from six reasons, and a leasing manager sees signed beds in units that will not be ready for an opening.', status: 'Working' },
      { title: 'Ask a question', text: 'Fourteen approved answers, and a hand-off to a person with your consent. Nothing in an answer promises a price or a place.', status: 'Working' },
      { title: 'Book a tour', text: 'Pick a time that is free for the next two weeks, find your booking by reference, move it twice at most, or cancel. Reminders are worked out but never sent.', status: 'Working' },
      { title: 'Your prospect profile', text: 'Verify an email or phone by a simulated code, save up to five places and hand off to a simulated application. Nothing moves unless the application reports it.', status: 'Working' },
      { title: 'Applicant, supporter and leasing team sign-ins', text: 'Accounts for an applicant, co-applicant, family supporter, consultant, tour coordinator, leasing manager and marketing manager, each with its own menu and, for staff, their assigned properties. An applicant has a working application with a checklist, sample documents, status, fees, signatures and the hand-over to Campus Living, checked by simulated services. A co-applicant or guarantor joins by an invitation link and sees only their own steps. A prospect can share saved places and a tour with a family supporter, who has read-only pages, a cost estimate from published values and a callback form, all simulated. A leasing consultant has a working lead desk over the same public inquiries, tours and questions: one lead per person, a queue with its reason, ownership, contacts that are recorded and never sent, tours, hand-offs and their own measures. A tour coordinator has a working tour day: a roster with capacity, check-in and walk-ins, the property’s route and talking points, readiness checks, outcomes, missed tours, exceptions, recorded messages and a close-out, with a simulated self-guided credential that opens nothing and a matching check for the visitor. A leasing manager has working funnel, coverage, conversion, response, capacity, fallout, offer policy, source and peer pages, a review of Mycroft’s leasing findings, recovery plans with a server-read baseline, and a weekly brief built by fixed rules and approved by the manager. A marketing manager has working listing words that a second person publishes, a campaign and source registry, landing pages and title trials, listing checks, counts of lead quality, simulated spend, review themes and sends, and a signed-off pack.', status: 'Preview' },
      { title: 'Roommate search', text: 'Not built.', status: 'Planned' },
    ],
    limits: [
      'Rent is the rate card alone, never an all-in price. Monthly fees on every lease are listed beside it, not folded in.',
      'A repeat lead and a new lead get the same words, so the form never says whether an address was seen.',
      'The application system is simulated, and a verification code is shown on screen.',
    ],
    faq: [
      { q: 'Do I need an account to look?', a: 'No. Browsing, questions and booking a tour open to any visitor. Saving places and the application hand-off need a verified email.' },
      { q: 'Can I ask about a group or summer stay?', a: 'Yes, as a verified prospect or applicant, from the Me page. It goes to the leasing team and holds nothing until they answer.' },
      { q: 'Are fees shown?', a: 'Monthly fees that apply to every lease show on the property page when recorded. One-off fees and other costs are not listed there.' },
      { q: 'Is the availability live?', a: 'It is a synthetic count with the date it was taken, and the page says how recent it is.' },
      { q: 'Is this a real property?', a: 'No. Every property, price and person is fictional.' },
    ],
  },
  connect: {
    summary: 'An agreed view for university and partnership representatives: shared measures, obligations and approved reports, at the level an agreement allows.',
    intro: 'Campus Connect is for the people on the other side of a partnership agreement. It shows the measures both sides agreed and nothing at resident level.',
    points: [
      { title: 'Align', text: 'Four agreed bed-count measures, each with its definition and source, shown through a small-number rule.' },
      { title: 'Govern', text: 'Obligations, evidence and an evidence room, with every opening and comment recorded by role and time.' },
      { title: 'Report', text: 'Reporting packages that a second person approved before a partner sees them.' },
    ],
    people: [{ name: 'Housing director', story: 'Agreed aggregate measures and reports' }, { name: 'Facilities representative', story: 'Project milestones and building conditions' }],
    items: [
      { title: 'Agreements and entitlements', text: 'What each agreement lets you see, and for which property. A feature outside the agreement is not shown.', status: 'Working' },
      { title: 'Property summary', text: 'Aggregate counts with small numbers suppressed, so no person can be picked out.', status: 'Working' },
      { title: 'Scorecard and packages', text: 'Four agreed measures and approved reporting packages. A measure with no data says so and is never zero.', status: 'Working' },
      { title: 'Obligations and evidence', text: 'An obligation is complete only with its evidence, given as a title and a reference code, never a link.', status: 'Working' },
      { title: 'Resource links and relayed notices', text: 'Approved https links and emergency notices relayed in the source\'s own words, labelled with source, time and freshness.', status: 'Working' },
      { title: 'Evidence room', text: 'Approved packages and accepted evidence, with short plain comments and a reply from the property\'s staff. What was read is never recorded.', status: 'Working' },
      { title: 'Link to project and asset results', text: 'Not built.', status: 'Planned' },
    ],
    limits: [
      'Nothing resident-level ever reaches a partner.',
      'A package is visible to a partner only after someone other than its author approved it.',
      'A relayed notice is never a service notice and always says where it came from.',
    ],
    faq: [
      { q: 'Can a partner see individual residents?', a: 'No. The summary is aggregate, and small numbers are suppressed.' },
      { q: 'Who approves a report?', a: 'Someone with approval rights who is not its author.' },
      { q: 'Are the universities real?', a: 'No. Every agreement, partner and figure is fictional.' },
    ],
  },
}

export const CONSTITUENT_NOTE = 'is a standalone demonstration. Every person, company, property, university and figure in it is fictional and synthetic, every connection to another system is simulated, and it connects to no real company or system.'

/** The pages of one app's About site, in menu order: Overview, product pages, What's Next, Try it, then the technical group. */
export function constituentPages(id: AppId): readonly SitePage[] {
  const p = PRODUCTS[id]
  const [overview, ...technical] = CONSTITUENT_SITE_PAGES
  return [
    { ...overview!, title: p.tagline.charAt(0) + p.tagline.slice(1).toLowerCase(), summary: OVERVIEWS[id].summary },
    intelligenceAppPage(p.name, APP_PLANS[id]),
    ...(id === 'family' ? [] : [dataScopeAppPage(p.name, SCOPE_PLANS[id])]),
    collaborationAppPage(p.name, COLLAB_PLANS[id]),
    toolsAppPage(p.name, TOOL_PLANS[id]),
    suiteRolePage(id, p.name),
    ...PRODUCT_PAGES[id].map(({ path, label, title, summary }) => ({ path, label, title, summary })),
    { path: 'next', label: "What's Next", title: 'What is built, and what comes after', summary: 'Every idea is labelled Built, Partly built or Proposed against what the demonstration does today.' },
    { path: 'try', label: 'Try it', title: 'Meet the people', summary: 'Each fictional person, what they see and what they never see.' },
    ...(isVisionApp(id) ? [visionAppPage(p.name)] : []),
    ...technical,
  ]
}

export function constituentSite(id: AppId): SiteConfig {
  const p = PRODUCTS[id]
  return {
    product: id, name: p.name, basePath: p.aboutPath, tagline: p.tagline, slogan: p.slogan,
    pages: constituentPages(id),
    endPath: 'try', groupLabel: 'For technical readers',
    signIn: { to: p.signInPath, label: p.id === 'leasing' ? 'Open the preview' : 'Try the preview' }, signedIn: { to: p.homePath, label: 'Open the app' },
    footer: { title: 'See it for yourself', lead: `${p.audience}. Pick a demonstration person and look around.`, tourLabel: 'Meet the people' },
    note: `${p.name} ${CONSTITUENT_NOTE}`,
  }
}
