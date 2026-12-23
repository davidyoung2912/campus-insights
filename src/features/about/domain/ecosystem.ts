import { PRODUCTS, type ProductId } from '../../../shared/product/product'
import type { Build } from './next'

/**
 * The Campus apps as data for the About "Ecosystem" page, from docs/Campus_Ecosystem_Constituent_Audience_Expansion_Proposal.md and docs/campus-ecosystem-plan.md.
 * Each app carries a Build label against what the demonstration does today, and src/features/about/domain/ecosystem.test.ts keeps it honest. Describe only what is built;
 * every connection to another system is Proposed. Never name a real company, university or person here.
 */

export interface EcosystemApp {
  id: ProductId
  who: string
  status: Build
  /** What the demonstration does for it today. */
  today: string
  /** What its first real version is meant to do. */
  first: string
}

export const ECOSYSTEM: readonly EcosystemApp[] = [
  { id: 'insights', who: 'Corporate, regional and property teams, and leadership', status: 'Built', today: 'The full analytics, work and intelligence product you are reading about.', first: 'Already running on fictional data.' },
  { id: 'living', who: 'Residents', status: 'Built', today: 'Resident sign-in and pages for all 6 lease phases, with 10 demonstration accounts, on fictional data.', first: 'Daily living, community, renewal and move-out follow, one lease phase at a time.' },
  { id: 'family', who: 'Guarantors, authorized payers and emergency contacts', status: 'Partly built', today: 'Working pages and 5 demonstration profiles (guarantor, payer, emergency contact, supporter, delegate) that show what each relationship does and does not include, on fictional data.', first: 'Guarantor tasks, documents and payments handed off to simulated systems, and move-in logistics.' },
  { id: 'crew', who: 'Vendors, contractors and turn crews', status: 'Partly built', today: 'A work queue, on-site checklists, turn crews and reviews, with 3 demonstration roles (administrator, dispatcher, technician), on fictional data.', first: 'An assigned work queue, accept or decline, checklists and evidence, then turn crews. Invoices and door credentials come later.' },
  { id: 'leasing', who: 'Prospects, applicants and touring families', status: 'Partly built', today: 'Browsing and tour booking without signing in, applications and the leasing team’s desk, with 9 demonstration accounts, on fictional data.', first: 'Browse availability and pricing with when it was last checked, book a tour, ask a question and hand off to the application.' },
  { id: 'connect', who: 'University and partnership representatives', status: 'Partly built', today: 'A scorecard, obligations, approved packages and an evidence room, with 2 demonstration roles. Nothing resident-level.', first: 'An agreed scorecard, obligations, milestones and approved reports, always at the level an agreement allows.' },
  { id: 'capital', who: 'Investors, joint-venture partners, lenders and capital teams', status: 'Proposed', today: 'A preview: seven personas with introductions and placeholder pages. No accounts, no data.', first: 'Partner access, an approved report library, a reporting calendar and inquiries. It is not the ledger.' },
  { id: 'projects', who: 'Development, construction and receiving-operations teams', status: 'Proposed', today: 'A preview: ten personas with introductions and placeholder pages. No accounts, no data.', first: 'A project register, stage gates, milestones, change requests and a handover checklist.' },
  { id: 'talent', who: 'Candidates, employees, managers, HR and trainers', status: 'Proposed', today: 'A preview: nine personas with introductions and placeholder pages. No employee data is held.', first: 'An employee workspace, onboarding, role learning, knowledge search and manager readiness.' },
  { id: 'marketplace', who: 'Residents, supporters, service providers and community partners', status: 'Proposed', today: 'A preview: eight personas with introductions and placeholder pages. Nothing is bought or sold.', first: 'A curated catalog, provider approval, booking or referral, order status and support.' },
  { id: 'safety', who: 'Residents, staff, responders, liaisons and emergency contacts', status: 'Proposed', today: 'A preview: nine personas with introductions and placeholder pages. No reports are accepted.', first: 'Safety information, preparedness, non-emergency intake and corrective actions. Never emergency dispatch.' },
]

export const ECOSYSTEM_RULES: readonly string[] = [
  'One address, one install and one audience for each app, so a vendor, a family member or a partner never lands in an internal product.',
  'Access follows a relationship, not a label: a guarantor, a payer and an emergency contact each see only what their own relationship allows.',
  'The server decides access. Hiding a button is never the control, and a person can hold more than one relationship without mixing them.',
  'Each app shows the least it needs. Resident-level records never reach a partner, and a vendor sees only the jobs assigned to it.',
  'Existing systems stay the system of record. The apps hand off to payment, signing, application and accounting systems and never copy them.',
  'A person decides anything consequential: leases, payments, refunds, vendor commitments, partner reports and door access.',
]

/** A few rows of who may see what, in plain words (a starting point from the proposal, to be confirmed with the owners of each data set). */
export const ECOSYSTEM_ACCESS = {
  caption: 'What each audience may see, in plain words',
  head: ['', 'Leasing', 'Family', 'Crew', 'Connect'],
  rows: [
    ['Resident account and ledger', 'Never', 'Only the charges their relationship covers', 'Never', 'Never'],
    ['Work orders', 'Never', 'Never', 'Only jobs assigned to them', 'Approved summaries only'],
    ['Lease documents', 'Never', 'Only a document they are a party to', 'Never', 'Never'],
    ['Availability and pricing', 'With the time it was checked', 'Never', 'Never', 'Aggregate, as agreed'],
    ['Internal findings and analysis', 'Never', 'Never', 'Never', 'Only published, approved reports'],
  ],
} as const

export const ecosystemName = (id: ProductId): string => PRODUCTS[id].name
