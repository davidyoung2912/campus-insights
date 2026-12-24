/**
 * The methods (docs/datascope-plan.md, DS5): which each dataset offers, their settings, and the request. The server works out every figure.
 */
import type { DataScopeMethodRequest } from '../../../shared/api/types'
import { compareChoices, toSpec, type Analysis } from './spec'
import type { Dataset } from './types'

export type MethodCode = DataScopeMethodRequest['method']

export const METHOD_LABELS: Readonly<Record<MethodCode, string>> = {
  COMPARE: 'Compare with peers', TREND: 'Trend', PACE: 'Leasing pace', BRIDGE: 'Bridge', CONTRIBUTION: 'What makes it up', FUNNEL: 'Funnel and flow',
  DISTRIBUTION: 'Spread', RELATIONSHIP: 'Moving together', COHORT: 'Cohorts', WHATIF: 'What if', OUTLOOK: 'Outlook',
}

const STAGES = ['LEASED', 'APPLIED', 'TOURED']

/** A what-if's choices. The server holds the limits. */
export const WHAT_IF_CHOICES = {
  paceShift: [-10, -5, -2, 0, 2, 5, 10],
  rentChange: [-5, -3, -1, 0, 1, 3, 5],
  offlineBeds: [0, 10, 25, 50, 100],
} as const

/** The permissions a what-if needs beside its dataset's, as on the scenario pages. The server enforces them; this only hides the choice. */
export const WHAT_IF_PERMISSIONS = ['PORTFOLIO.READ', 'LEASING.READ', 'FORECAST.MANAGE']

export function figuresFor(d: Dataset, method: MethodCode) {
  if (method === 'BRIDGE') return d.measures.filter((m) => m.comparable && d.compares.length > 0)
  if (method === 'CONTRIBUTION') return d.measures.filter((m) => m.addsUp)
  if (method === 'DISTRIBUTION') return d.measures.filter((m) => m.hasSpread)
  // It takes two figures to move together.
  if (method === 'RELATIONSHIP') return d.measures.length > 1 ? d.measures : []
  // A cohort of prospects is followed to a stage; renewal cohorts show every figure at once.
  if (method === 'COHORT') return d.code === 'FUNNEL' ? d.measures.filter((m) => STAGES.includes(m.code)) : []
  // The funnel and the pace have their own figures.
  if (method === 'FUNNEL' || method === 'PACE' || method === 'WHATIF' || method === 'OUTLOOK') return []
  return d.measures
}

export function fieldsFor(d: Dataset, method: MethodCode) {
  if (method === 'PACE' || method === 'WHATIF' || method === 'OUTLOOK') return []
  if (method === 'COHORT') return d.code === 'FUNNEL' ? d.dimensions.filter((x) => x.code === 'MONTH' || x.code === 'QUARTER') : []
  return d.dimensions.filter((x) => (method === 'TREND' ? x.kind === 'TIME' : x.kind !== 'TIME'))
}

export function methodsFor(d: Dataset): MethodCode[] {
  return (Object.keys(METHOD_LABELS) as MethodCode[]).filter((m) => {
    if (m === 'FUNNEL') return d.code === 'FUNNEL'
    if (m === 'COHORT') return d.code === 'FUNNEL' || d.code === 'RENEWALS'
    if (m === 'PACE' || m === 'WHATIF') return d.code === 'FUNNEL' || d.code === 'LEASES'
    if (m === 'OUTLOOK') return d.code === 'OCCUPANCY'
    return figuresFor(d, m).length > 0 && fieldsFor(d, m).length > 0
  })
}

const pick = (wanted: readonly (string | undefined)[], offered: readonly string[]) => wanted.find((c) => c && offered.includes(c)) ?? offered[0]

/** The settings in force: what was chosen where the method offers it, and otherwise a sensible start. */
export function methodSettings(d: Dataset, a: Analysis, method: MethodCode) {
  const figures = figuresFor(d, method).map((m) => m.code)
  const fields = fieldsFor(d, method).map((x) => x.code)
  // A cohort of prospects is usually followed to a lease, whatever the pivot was showing.
  const measure = pick(method === 'COHORT' ? [a.of, 'LEASED'] : [a.of, ...a.measures], figures) ?? d.measures[0]?.code
  const usual = method === 'TREND' || method === 'COHORT' ? ['MONTH'] : method === 'FUNNEL' ? ['SOURCE'] : method === 'COMPARE' || method === 'DISTRIBUTION' || method === 'RELATIONSHIP' ? ['PROPERTY'] : ['CATEGORY', 'PROPERTY']
  const field = pick([a.field, ...usual], fields)
  const by = method === 'CONTRIBUTION' && a.by && a.by !== field && fields.includes(a.by) ? a.by : undefined
  const peers = method === 'COMPARE' && field === 'PROPERTY' && a.peers === 'TYPE' ? 'TYPE' : undefined
  const compares = method === 'BRIDGE' && measure ? compareChoices(d, { ...a, rows: [], columns: [], filters: a.filters, measures: [measure] }) : []
  const compare = pick([a.compare], compares)
  const others = method === 'RELATIONSHIP' ? figures.filter((c) => c !== measure) : []
  const against = pick([a.against, ...a.measures], others)
  return { measure, field, by, peers, compare, compares, against }
}

export function methodRequest(d: Dataset, a: Analysis, method: MethodCode): DataScopeMethodRequest {
  const s = methodSettings(d, a, method)
  const spec = toSpec({ ...a, rows: [], columns: [], measures: s.measure ? [s.measure] : [], sort: undefined, keep: undefined, lens: undefined, compare: s.compare })
  const request: DataScopeMethodRequest = { spec, method, measure: s.measure, field: s.field, by: s.by, peers: s.peers, against: s.against }
  return method === 'WHATIF' ? { ...request, paceShiftPoints: a.paceShift ?? 0, rentChangePercent: a.rentChange ?? 0, offlineBeds: a.offlineBeds ?? 0 } : request
}

/** The steps of the time machine: the month ends before `today`, oldest first, then today. */
export function asOfSteps(today: string, months = 12): string[] {
  const [y, m] = today.split('-').map(Number) as [number, number]
  const ends = Array.from({ length: months }, (_, i) => new Date(Date.UTC(y, m - 1 - (months - 1 - i), 0)).toISOString().slice(0, 10))
  return [...ends, today]
}
