/**
 * Ready analyses, asked as questions (docs/datascope-plan.md, DS3). Registry codes only: the figures are whatever the server answers for this person. A starter
 * whose dataset or figures the person may not see is not offered.
 */
import type { MethodCode } from './method'
import { tidy, writeAnalysis, type Analysis } from './spec'
import type { Dataset } from './types'

export interface Starter {
  id: string
  question: string
  dataset: string
  rows: string[]
  columns?: string[]
  /** In order of preference; the ones the person may not see are left out. */
  measures: string[]
  compare?: string
  basis?: string
  /** The answer is "Explain this number", opened on the first figure. */
  explain?: boolean
  method?: MethodCode
  field?: string
  peers?: string
}

export const STARTERS: readonly Starter[] = [
  { id: 'expense-why', question: 'Why did operating expense differ from budget?', dataset: 'RESULTS', rows: ['PROPERTY'], measures: ['EXPENSE'], compare: 'BUDGET', explain: true },
  { id: 'noi-bridge', question: 'What moved NOI against budget?', dataset: 'RESULTS', rows: ['PROPERTY'], measures: ['NOI'], compare: 'BUDGET', method: 'BRIDGE', field: 'CATEGORY' },
  { id: 'expense-makeup', question: 'What makes up operating expense?', dataset: 'RESULTS', rows: ['CATEGORY'], measures: ['EXPENSE'], method: 'CONTRIBUTION', field: 'CATEGORY' },
  { id: 'turn-peers', question: 'Which properties turn units slower than others of their type?', dataset: 'TURNS', rows: ['PROPERTY'], measures: ['DAYS'], method: 'COMPARE', field: 'PROPERTY', peers: 'TYPE' },
  { id: 'pace', question: 'Is leasing on pace against last year and target?', dataset: 'FUNNEL', rows: ['SOURCE'], measures: ['PROSPECTS'], method: 'PACE' },
  { id: 'turn-tail', question: 'Is the average hiding slow turns?', dataset: 'TURNS', rows: ['PROPERTY'], measures: ['DAYS'], method: 'DISTRIBUTION', field: 'PROPERTY' },
  { id: 'turn-together', question: 'Do slow turns and missed ready dates go together?', dataset: 'TURNS', rows: ['PROPERTY'], measures: ['ON_TIME', 'DAYS'], method: 'RELATIONSHIP', field: 'PROPERTY' },
  { id: 'renewal-cohorts', question: 'Is this year’s renewal cohort weaker than the ones before?', dataset: 'RENEWALS', rows: ['COHORT'], measures: ['ACCEPT_RATE'], method: 'COHORT' },
  { id: 'renewal-where', question: 'Whose renewals have slipped?', dataset: 'RENEWALS', rows: ['PROPERTY'], columns: ['COHORT'], measures: ['ACCEPT_RATE'] },
  { id: 'lead-cohorts', question: 'How quickly does each month of inquiries turn into leases?', dataset: 'FUNNEL', rows: ['MONTH'], measures: ['LEASED'], method: 'COHORT', field: 'MONTH' },
  { id: 'slow-replies', question: 'Where do residents wait longest for a reply?', dataset: 'SERVICE', rows: ['PROPERTY'], columns: ['TOPIC'], measures: ['REPLY_HOURS'] },
  { id: 'satisfaction', question: 'How has the survey score moved?', dataset: 'FEEDBACK', rows: ['PROPERTY'], columns: ['QUARTER'], measures: ['SCORE'] },
  { id: 'drop-off', question: 'Where do prospects drop away?', dataset: 'FUNNEL', rows: ['SOURCE'], measures: ['PROSPECTS'], method: 'FUNNEL', field: 'SOURCE' },
  { id: 'expense-accounts', question: 'Which accounts are furthest from budget?', dataset: 'RESULTS', rows: ['CATEGORY', 'ACCOUNT'], measures: ['EXPENSE'], compare: 'BUDGET' },
  { id: 'noi-year', question: 'How has NOI moved against the year before?', dataset: 'RESULTS', rows: ['REGION', 'PROPERTY'], measures: ['NOI'], compare: 'PRIOR_YEAR' },
  { id: 'vendor-trade', question: 'Which vendor is slow, and on which trade?', dataset: 'WORK', rows: ['VENDOR'], columns: ['CATEGORY'], measures: ['DAYS'], basis: 'COMPLETED' },
  { id: 'cost-trade', question: 'What does maintenance cost, trade by trade?', dataset: 'WORK', rows: ['CATEGORY'], columns: ['QUARTER'], measures: ['COST'] },
  { id: 'open-work', question: 'Where is work still open?', dataset: 'WORK', rows: ['PROPERTY', 'CATEGORY'], measures: ['OPEN', 'OPEN_AGE'] },
  { id: 'sources', question: 'Which lead sources turn into leases?', dataset: 'FUNNEL', rows: ['SOURCE'], columns: ['PROPERTY_TYPE'], measures: ['LEASE_RATE'] },
  { id: 'inquiries', question: 'How are inquiries arriving, month by month?', dataset: 'FUNNEL', rows: ['MONTH'], columns: ['CHANNEL'], measures: ['PROSPECTS'] },
  { id: 'late-turns', question: 'Which floor plans are late to turn?', dataset: 'TURNS', rows: ['PROPERTY', 'FLOOR_PLAN'], measures: ['ON_TIME', 'DAYS'], basis: 'READY' },
  { id: 'turn-delays', question: 'Why are turns running late?', dataset: 'TURNS', rows: ['DELAY_REASON'], columns: ['FLOOR_PLAN'], measures: ['TURNS'] },
  { id: 'repeats', question: 'Which vendors are called back?', dataset: 'WORK', rows: ['VENDOR'], columns: ['CATEGORY'], measures: ['REPEAT_RATE'] },
  { id: 'tours', question: 'Which kind of tour turns into a lease?', dataset: 'FUNNEL', rows: ['TOUR_FORMAT'], columns: ['PROPERTY_TYPE'], measures: ['LEASE_RATE'] },
  { id: 'occupancy', question: 'How has occupancy moved, month by month?', dataset: 'OCCUPANCY', rows: ['PROPERTY'], columns: ['MONTH'], measures: ['PHYSICAL'] },
  { id: 'renewal-rent', question: 'What rent are new leases and renewals signed at?', dataset: 'LEASES', rows: ['PROPERTY'], columns: ['RENEWAL'], measures: ['RENT_PER_BED'] },
  { id: 'overdue', question: 'Where is money overdue, and how old is it?', dataset: 'RECEIVABLES', rows: ['PROPERTY'], columns: ['AGING'], measures: ['BALANCE'] },
  { id: 'cost-to-win', question: 'What does a lease cost to win, by source?', dataset: 'MARKETING', rows: ['SOURCE'], measures: ['COST_PER_LEASE', 'SPEND'] },
]

/** The analysis a starter opens, or null when this person cannot have it. */
export function starterAnalysis(s: Starter, datasets: readonly Dataset[]): { d: Dataset; a: Analysis } | null {
  const d = datasets.find((x) => x.code === s.dataset)
  if (!d) return null
  const measures = s.measures.filter((c) => d.measures.some((m) => m.code === c))
  const fields = [...s.rows, ...(s.columns ?? [])]
  if (measures.length === 0 || !fields.every((c) => d.dimensions.some((x) => x.code === c))) return null
  const a = tidy(d, { dataset: d.code, rows: s.rows, columns: s.columns ?? [], measures, filters: [], basis: s.basis, compare: s.compare, method: s.method, field: s.field, peers: s.peers, view: 'table' })
  return { d, a }
}

export const startersFor = (datasets: readonly Dataset[]) =>
  STARTERS.flatMap((s) => {
    const made = starterAnalysis(s, datasets)
    return made ? [{ starter: s, address: writeAnalysis(made.a).toString() }] : []
  })
