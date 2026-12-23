/** From finding to follow-up (DS9): the words an action starts with, and the watch a figure becomes. Neither carries a figure the server worked out. */
import type { AutomationWatch } from '../../../shared/api/types'
import { describeAnalysis, fieldLabel, memberName } from './result'
import type { Analysis } from './spec'
import type { Dataset } from './types'

export type Measure = Dataset['measures'][number]

const PROPERTY = 'PROPERTY'
/** The server's limits on an action's title and details. */
const MAX_TITLE = 180
const MAX_DETAILS = 1000

const clip = (text: string, max: number) => (text.length > max ? `${text.slice(0, max - 1)}…` : text)

/** What a new action starts with: what was looked at and over what, with a property chosen only where the analysis is about one. */
export function followUp(d: Dataset, a: Analysis, names: ReadonlyMap<string, string>, period?: string): { title: string; details: string; propertyId?: string } {
  const what = describeAnalysis(d, a.rows, a.columns, a.measures)
  const filters = a.filters.map((f) => `${fieldLabel(d, f.dimension)}: ${f.values.map((v) => memberName(names, f.dimension, v)).join(', ')}`)
  const details = [
    `From DataScope, ${d.label}: ${what}.`,
    period ? `Period: ${period}.` : '',
    filters.length > 0 ? `Filtered to ${filters.join('; ')}.` : '',
  ].filter(Boolean).join(' ')
  const only = a.filters.find((f) => f.dimension === PROPERTY)?.values
  return { title: clip(`Follow up: ${what}`, MAX_TITLE), details: clip(details, MAX_DETAILS), propertyId: only?.length === 1 ? only[0] : undefined }
}

/** The figures of this analysis that can be read for each property month by month. */
export function watchable(d: Dataset, a: Analysis): Measure[] {
  if (!d.dimensions.some((x) => x.code === PROPERTY)) return []
  return d.measures.filter((m) => a.measures.includes(m.code) && (m.comparable || d.snapshot))
}

/** The typed limit in the server's units: a percentage is kept as a ratio. Nothing where it is not a number. */
export function limitFrom(unit: string, text: string): number | undefined {
  const cleaned = text.replace(/[,%\s]/g, '')
  const value = cleaned === '' ? Number.NaN : Number(cleaned)
  if (!Number.isFinite(value)) return undefined
  return unit === 'PERCENT' ? value / 100 : value
}

export function toWatch(a: Analysis, measure: string, direction: 'ABOVE' | 'BELOW', threshold: number, address: string): AutomationWatch {
  return { dataset: a.dataset, measure, filters: a.filters, basis: a.basis, direction, threshold, address }
}
