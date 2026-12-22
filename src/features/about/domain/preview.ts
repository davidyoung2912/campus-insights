/**
 * Data for the About site's previews: the story, the scorecard, the scripted Winston exchange, the two-person approval, the warning rules and forecast scoring.
 * All figures are made up. Rule names are those the demonstration database is seeded with; gates/about.test.ts checks the rule list against the code.
 */
import type { KpiCardData } from '../../../shared/api/types'
import type { SampleSeries } from './samples'

/* ---------- One problem, followed to the end ---------- */

export interface StoryStep { id: string; who: string; where: string; title: string; text: string; screen: readonly string[]; chart?: boolean; value: string }

export const STORY_STEPS: readonly StoryStep[] = [
  { id: 'notice', who: 'Regional manager', where: 'Home, Winston’s briefing', title: 'It is raised before anyone goes looking', text: 'Foundry Lofts is leasing behind where it should be. The briefing says so on Monday morning, from a fixed rule over figures this person can already see.',
    screen: ['Leasing pace behind at Foundry Lofts', '78% leased against 93% planned for this date', 'Open the property · Draft an action'], value: 'Months of notice instead of a surprise at move-in.' },
  { id: 'understand', who: 'Regional manager', where: 'Property page', title: 'The shape of the problem is plain', text: 'This term fell away from last term in the autumn. Cancellations are normal and enquiries are healthy, so the gap is in turning applications into leases.',
    screen: ['Enquiries: level with last year', 'Cancellations: level with last year', 'Applications to signed leases: well down'], chart: true, value: 'The conversation starts at the cause that fits the evidence, not at marketing spend.' },
  { id: 'size', who: 'Leasing manager', where: 'Tools, Beds to target', title: 'The gap becomes a weekly number', text: 'The tool starts from the property and term on screen and shows its arithmetic.',
    screen: ['600 target beds less 468 net leased leaves 132', '132 beds over 36 weeks is 3.7 a week', 'Recent rate: 2.1 a week'], value: 'A target a team can act on this week.' },
  { id: 'lever', who: 'Leasing manager', where: 'Pricing', title: 'One floor plan stands out', text: 'The four-bedroom plan is priced above the surveyed rents nearby and is signing slowest.',
    screen: ['Four bedroom: $910 a bed', 'Surveyed middle nearby: $860', 'Not on course to sell out'], value: 'The change is aimed at one plan, not a discount on everything.' },
  { id: 'propose', who: 'Leasing manager', where: 'Pricing, propose a rate', title: 'The change is proposed where the evidence is', text: 'The rate change tool checks the effect first. The proposal records who asked and why.',
    screen: ['Four bedroom: $910 to $875', 'Reason: above surveyed rents, slow to sell', 'Waiting for approval'], value: 'No spreadsheet attached to an email.' },
  { id: 'approve', who: 'Asset manager', where: 'Approvals inbox', title: 'Someone else decides', text: 'It is waiting in the approver’s inbox. The person who asked cannot approve it.',
    screen: ['Rate change at Foundry Lofts', 'Asked by the leasing manager', 'Approved · both names kept'], value: 'Control without a meeting.' },
  { id: 'follow', who: 'Regional manager', where: 'The action', title: 'Then check whether it worked', text: 'The action follows leased occupancy from the day work starts and looks again at 30 and 90 days.',
    screen: ['Day 0: 78% leased', 'Day 30: 82% leased', 'Day 90: 90% leased · a change observed, not proof of cause'], value: 'The organisation learns which fixes are worth repeating.' },
]

export const STORY_CHART: SampleSeries[] = [
  { seriesId: 'this', name: 'This term', unit: 'PERCENT', points: [['Jun', 0.31], ['Jul', 0.44], ['Aug', 0.55], ['Sep', 0.63], ['Oct', 0.69], ['Nov', 0.74], ['Dec', 0.78]].map(([x, y]) => ({ x: String(x), y: Number(y) })) },
  { seriesId: 'last', name: 'Last term', unit: 'PERCENT', points: [['Jun', 0.33], ['Jul', 0.47], ['Aug', 0.6], ['Sep', 0.73], ['Oct', 0.82], ['Nov', 0.88], ['Dec', 0.92]].map(([x, y]) => ({ x: String(x), y: Number(y) })) },
]

/* ---------- Scorecard preview ---------- */

const card = (key: string, title: string, code: string, unit: 'PERCENT' | 'CURRENCY' | 'DAYS', value: number, source: 'TARGET' | 'STANDARD' | 'BUDGET' | 'PRIOR_YEAR' | 'NONE', status: 'ON_TRACK' | 'WATCH' | 'BEHIND' | 'NONE', text: string, spark: number[], owner: string): KpiCardData => ({
  key, title,
  metric: { code, label: title, value, unit, certificationStatus: 'ILLUSTRATIVE', definitionVersion: 'sample', yardstick: { sourceCode: source, statusCode: status, text }, ownerRoleCode: owner },
  spark: { from: '2026-07-01', to: '2026-12-01', values: spark },
})

export const SCORECARD_SAMPLE: KpiCardData[] = [
  card('occ', 'Physical occupancy', 'OCC-005', 'PERCENT', 0.943, 'TARGET', 'ON_TRACK', 'Target 93.0%, approved', [0.5, 0.92, 0.95, 0.95, 0.94, 0.943], 'PROPERTY_MANAGER'),
  card('lease', 'Leased occupancy, next term', 'OCC-004', 'PERCENT', 0.58, 'PRIOR_YEAR', 'BEHIND', 'Last year at this point: 66.0%', [0.05, 0.12, 0.24, 0.37, 0.49, 0.58], 'LEASING_MANAGER'),
  card('noi', 'Net operating income, month', 'FIN-003', 'CURRENCY', 906000, 'BUDGET', 'WATCH', 'Budget $940,000', [910000, 925000, 951000, 938000, 920000, 906000], 'CFO'),
  card('turn', 'Turn cycle', 'MNT-006', 'DAYS', 6.4, 'STANDARD', 'WATCH', 'Standard 5 days', [4.8, 5.1, 6.9, 7.2, 6.6, 6.4], 'FACILITIES_MANAGER'),
  card('renew', 'Renewal conversion', 'REN-005', 'PERCENT', 0.49, 'NONE', 'NONE', 'No target set', [0.44, 0.45, 0.46, 0.47, 0.48, 0.49], 'LEASING_MANAGER'),
]

export const YARDSTICK_ORDER: readonly string[] = ['An approved target', 'A stated standard', 'The budget', 'The same point last year', 'Otherwise nothing, and the card says so']

/* ---------- A warning threshold to drag ---------- */

/** The demonstration database's starting threshold for the occupancy rule; gates/about.test.ts checks it. */
export const OCCUPANCY_RULE = { start: 90, min: 75, max: 99 }

export const OCCUPANCY_SAMPLE: readonly { name: string; percent: number }[] = [
  { name: 'Southbank Landing', percent: 76.4 }, { name: 'Foundry Lofts', percent: 82.1 }, { name: 'Westfield Commons', percent: 87.5 }, { name: 'Riverbend', percent: 89.2 }, { name: 'Maple Row', percent: 91.0 },
  { name: 'Pioneer Court', percent: 92.8 }, { name: 'Lakeside Exchange', percent: 93.6 }, { name: 'Union Yard', percent: 95.3 }, { name: 'Harborstone', percent: 96.7 }, { name: 'Summit Commons', percent: 98.2 },
]

/** The app's rule: an exception is raised when occupancy is below the threshold, not when it equals it. */
export const flagged = (threshold: number) => OCCUPANCY_SAMPLE.filter((p) => p.percent < threshold)

/* ---------- Warning rules ---------- */

export const RULE_GROUPS: readonly { title: string; rules: readonly { kind: string; text: string }[] }[] = [
  { title: 'Leasing, pricing and market', rules: [
    { kind: 'OCCUPANCY_BELOW', text: 'Physical occupancy below 90 percent' }, { kind: 'PLANS_NOT_SELLING_ABOVE', text: 'A floor plan not on course to sell out' }, { kind: 'PLANS_SOLD_EARLY_ABOVE', text: 'A floor plan selling out very early' },
    { kind: 'CONCESSION_OVER_CAP_ABOVE', text: 'A concession over its cap' }, { kind: 'NEW_SUPPLY_ABOVE', text: 'More than 300 new beds nearby' }, { kind: 'ENROLMENT_CHANGE_BELOW', text: 'Campus enrolment down more than 1 percent' },
    { kind: 'NO_TOUR_SPEND_ABOVE', text: 'A campaign spending with no tour' }, { kind: 'SCORE_DROP_ABOVE', text: 'Resident score down 5 points or more' },
  ] },
  { title: 'Money', rules: [
    { kind: 'PAST_DUE_ABOVE', text: 'Too much of the balance 31 or more days past due' }, { kind: 'BROKEN_PROMISES_ABOVE', text: 'More than three broken payment promises' }, { kind: 'COLLECTION_RATE_BELOW', text: 'Collection below 92 percent after two months' },
    { kind: 'ROLL_TO_60_ABOVE', text: '31 to 60 day balance up more than 10 percent' }, { kind: 'BUDGET_COMMITTED_ABOVE', text: 'Contract spend above budget' }, { kind: 'DUPLICATE_INVOICES_ABOVE', text: 'Invoices sharing a vendor reference' },
    { kind: 'COVENANT_HEADROOM_BELOW', text: 'Covenant cover close to the lender’s minimum' }, { kind: 'DEBT_MATURING_ABOVE', text: 'Debt maturing within 18 months' },
  ] },
  { title: 'Buildings and work', rules: [
    { kind: 'OVERDUE_WORK_ORDERS_ABOVE', text: 'Work orders past their target days' }, { kind: 'URGENT_ELECTRICAL_ABOVE', text: 'Urgent electrical work past target' }, { kind: 'REPEAT_FAILURES_ABOVE', text: 'Units with repeat failures' },
    { kind: 'PREVENTIVE_OVERDUE_ABOVE', text: 'Preventive visits overdue' }, { kind: 'TURNS_AT_RISK_ABOVE', text: 'Turns at risk of missing move-in' }, { kind: 'TURNS_STUCK_ABOVE', text: 'A turn stuck in one stage' }, { kind: 'TURN_FAILURES_ABOVE', text: 'Too many turns failing inspection' },
  ] },
  { title: 'Residents', rules: [
    { kind: 'RESIDENT_REQUESTS_OVERDUE_ABOVE', text: 'A request to a resident past its due date' }, { kind: 'RESIDENT_DISPUTES_ABOVE', text: 'A resident disputing what they were asked to confirm' },
    { kind: 'RESIDENT_LOW_PULSES_ABOVE', text: 'A low rating after an interaction' }, { kind: 'RESIDENT_URGENT_UNANSWERED_ABOVE', text: 'An urgent resident item with no answer' },
  ] },
  { title: 'Revenue and protection', rules: [
    { kind: 'LEADS_UNANSWERED_ABOVE', text: 'A lead with no reply' }, { kind: 'RENEWALS_LAPSED_ABOVE', text: 'Renewal offers passing their deadline' }, { kind: 'RENT_UNBILLED_ABOVE', text: 'A rent charge with no bill' }, { kind: 'CHECKS_STALE_ABOVE', text: 'A screening check open for two weeks' }, { kind: 'ARRIVALS_UNCONFIRMED_ABOVE', text: 'Arrivals not confirmed close to move-in' }, { kind: 'DEPOSITS_OVERDUE_ABOVE', text: 'A deposit past its return date' }, { kind: 'PAYMENTS_RETURNED_ABOVE', text: 'Returned rent payments' }, { kind: 'ADDONS_UNBILLED_ABOVE', text: 'An add-on in use and not billed' }, { kind: 'STAY_CONFLICTS_ABOVE', text: 'A short stay held into the turn' }, { kind: 'ARRIVAL_SLOTS_OVER_ABOVE', text: 'A move-in slot over capacity' },
  ] },
  { title: 'Residents, buildings and the company', rules: [
    { kind: 'LISTINGS_MISSING_FEES_ABOVE', text: 'A listing leaving out a mandatory fee' },
    { kind: 'REQUESTS_UNREPLIED_ABOVE', text: 'Resident requests with no reply' },
    { kind: 'PROGRAMME_THIN_ABOVE', text: 'Paid events that few attended' },
    { kind: 'LOW_REVIEWS_UNANSWERED_ABOVE', text: 'Low public reviews with no reply' },
    { kind: 'NETWORK_BREACH_DAYS_ABOVE', text: 'Internet service below its contract' },
    { kind: 'LIVE_FOBS_ABOVE', text: 'Fobs still live after move-out' },
    { kind: 'SERVICE_WORK_LATE_ABOVE', text: 'Head office work past its target' },
    { kind: 'URGENT_PART_WAITS_ABOVE', text: 'Urgent work waiting on a part' },
    { kind: 'LARGE_EVENTS_AHEAD_ABOVE', text: 'A large campus event ahead' },
  ] },
  { title: 'Costs, capital and openings', rules: [
    { kind: 'TAX_APPEALS_CLOSING_ABOVE', text: 'Appeal windows closing with nothing filed' },
    { kind: 'RESERVES_SHORT_ABOVE', text: 'A reserve below its requirement' },
    { kind: 'DILIGENCE_OVERDUE_ABOVE', text: 'Deal diligence past its date' },
    { kind: 'SERVICE_MEASURES_MISSED_ABOVE', text: 'A management agreement measure missed' },
    { kind: 'CONTINUITY_LAPSED_ABOVE', text: 'A continuity plan or drill out of date' },
    { kind: 'ENERGY_FILINGS_OVERDUE_ABOVE', text: 'An energy filing past its date' },
    { kind: 'LICENCES_EXPIRED_ABOVE', text: 'An expired licence or certificate' },
    { kind: 'UNIT_ISSUES_LATE_ABOVE', text: 'Pest, leak or mould reports left open' },
    { kind: 'OPENING_ITEMS_LATE_ABOVE', text: 'Items of an opening forecast late' },
  ] },
  { title: 'Safety, suppliers, people and data', rules: [
    { kind: 'INSPECTIONS_OVERDUE_ABOVE', text: 'A safety inspection past its due date' }, { kind: 'VENDOR_UNINSURED_ABOVE', text: 'A vendor contract without current insurance' }, { kind: 'CONTRACTS_UNREVIEWED_ABOVE', text: 'A contract ending with no renewal started' },
    { kind: 'VACANT_POSITIONS_ABOVE', text: 'Two or more positions vacant' }, { kind: 'DATASET_STATUS_AT_LEAST', text: 'A data feed partial, stale or unavailable' },
  ] },
]

/* ---------- Forecasts scored ---------- */

export const FORECAST_SCORE: SampleSeries[] = [
  { seriesId: 'forecast', name: 'Published forecast', unit: 'PERCENT', points: [['Fall 2022', 0.918], ['Fall 2023', 0.931], ['Fall 2024', 0.944], ['Fall 2025', 0.939], ['Fall 2026', 0.947]].map(([x, y]) => ({ x: String(x), y: Number(y) })) },
  { seriesId: 'actual', name: 'What happened', unit: 'PERCENT', points: [['Fall 2022', 0.897], ['Fall 2023', 0.942], ['Fall 2024', 0.936], ['Fall 2025', 0.933], ['Fall 2026', 0.951]].map(([x, y]) => ({ x: String(x), y: Number(y) })) },
]

export const FORECAST_POINTS: readonly string[] = [
  'Baselines come with a backtest, so you know how wrong they have been before you rely on them',
  'A version is reviewed and published by someone other than its author, then locked',
  'Published versions are scored against what actually happened',
  'What-if scenarios are always labelled hypothetical',
]

/* ---------- Scripted Winston exchange ---------- */

export interface Answer { label: 'Fact' | 'Interpretation' | 'Suggestion'; text: string }
export interface Exchange { question: string; answers: readonly Answer[]; evidence: string; prepare?: { button: string; will: string; wont: string; done: string } }

export const EXCHANGES: readonly Exchange[] = [
  { question: 'Which property needs me most?', answers: [
    { label: 'Fact', text: 'Foundry Lofts is 78% leased. The plan for this date is 93%.' },
    { label: 'Interpretation', text: 'It is the furthest behind of your properties.' },
    { label: 'Suggestion', text: 'Raise an action to review conversion from application to lease. This is a draft for you to check.' },
  ], evidence: 'Property comparison, as of 1 December 2026, sample data', prepare: { button: 'Prepare that action', will: 'Create one action, “Review lease conversion at Foundry Lofts”, owned by you.', wont: 'It will not message anyone, change a rate or close the warning.', done: 'Action created. In the app, the audit trail would note that Winston prepared it.' } },
  { question: 'Why is NOI off?', answers: [
    { label: 'Fact', text: 'Net operating income is $34,000 below budget this month.' },
    { label: 'Fact', text: 'Utilities are the largest shortfall, $44,000 over.' },
    { label: 'Interpretation', text: 'Rent is ahead and hides part of the cost overrun.' },
  ], evidence: 'NOI bridge, November 2026, sample data' },
  { question: 'Approve the rate change', answers: [
    { label: 'Fact', text: 'I do not approve, publish or decide. The change is waiting in the approver’s inbox.' },
  ], evidence: 'A fixed rule, whoever asks' },
]

/* ---------- Two-person approval ---------- */

export const APPROVERS = [
  { id: 'asker', name: 'Leasing manager (asked for it)' },
  { id: 'other', name: 'Asset manager' },
] as const
export type ApproverId = (typeof APPROVERS)[number]['id']
export type Decision = 'APPROVED' | 'REJECTED' | null

export interface Outcome { decided: Decision; message: string }

/** The rule the app applies: the person who asked never decides. */
export function decide(who: ApproverId, choice: 'APPROVED' | 'REJECTED'): Outcome {
  if (who === 'asker') return { decided: null, message: 'Refused. You asked for this change, so someone else has to decide it.' }
  return { decided: choice, message: `${choice === 'APPROVED' ? 'Approved' : 'Rejected'}. The record keeps who asked, who decided and when.` }
}
