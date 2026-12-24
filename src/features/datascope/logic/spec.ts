/**
 * The analysis as the person is arranging it: registry codes and member keys only, kept in the address so Back undoes a step. Every edit returns a new
 * value. The server checks the spec again; the limits here only stop the screen offering what the server would refuse.
 */
import type { DataScopeAnalysisSpec, DataScopeLimits } from '../../../shared/api/types'
import { methodsFor, type MethodCode } from './method'
import type { Dataset } from './types'

export type Zone = 'rows' | 'columns'
export type ViewKind = 'table' | 'chart'
export interface Filter { dimension: string; values: string[]; exclude?: boolean }
/** Keeps the first row field's members whose figure is within these limits; a percentage is a ratio. */
export interface Keep { measure: string; min?: number; max?: number }
export const MAX_KEEPS = 3
export type CompareCode = 'BUDGET' | 'FORECAST' | 'PRIOR_YEAR' | 'PRIOR_PERIOD'
export type LensCode = 'SHARE' | 'RANK' | 'RUNNING' | 'INDEX' | 'PER_BED' | 'PER_OCCUPIED_BED'
export interface Analysis {
  dataset: string
  rows: string[]
  columns: string[]
  measures: string[]
  filters: Filter[]
  basis?: string
  from?: string
  to?: string
  sort?: { measure: string; direction: 'ASC' | 'DESC' }
  keep?: Keep[]
  /** What the figures are set against. One comparison or one lens at a time. */
  compare?: string
  lens?: string
  /** A method in place of the pivot, with its own figure (`of`), field, split and peer group. */
  method?: MethodCode
  of?: string
  field?: string
  by?: string
  peers?: string
  /** The figure across, where two figures are set against each other. */
  against?: string
  /** A what-if's changes: points of pace, percent of rent, beds out of use. */
  paceShift?: number
  rentChange?: number
  offlineBeds?: number
  /** The date the figures are read at; today when absent. */
  asOf?: string
  view: ViewKind
}

export const COMPARE_LABELS: Readonly<Record<string, string>> = { BUDGET: 'Budget', FORECAST: 'Forecast', PRIOR_YEAR: 'Year before', PRIOR_PERIOD: 'Period before' }
export const LENS_LABELS: Readonly<Record<string, string>> = {
  SHARE: 'Share of total', RANK: 'Rank', RUNNING: 'Running total', INDEX: 'First period = 100', PER_BED: 'Per bed', PER_OCCUPIED_BED: 'Per occupied bed',
}
/** The place fields every dataset has, so a filter on one can go with the person to another dataset. */
const PLACE = ['REGION', 'MARKET', 'CAMPUS', 'PROPERTY', 'PROPERTY_TYPE']
const TIME = ['YEAR', 'QUARTER', 'MONTH']

/** The comparisons and lenses that make sense for this analysis, as the server would accept them. */
export function compareChoices(d: Dataset, a: Analysis): string[] {
  if (a.measures.some((c) => d.measures.find((m) => m.code === c)?.comparable === false)) return []
  const byTime = [...a.rows, ...a.columns, ...a.filters.map((f) => f.dimension)].some((c) => TIME.includes(c))
  return d.compares.filter((c) => c !== 'PRIOR_PERIOD' || !byTime)
}

export function lensChoices(d: Dataset, a: Analysis): string[] {
  const addUp = a.measures.every((c) => d.measures.find((m) => m.code === c)?.addsUp !== false)
  const overTime = a.rows.some((c) => TIME.includes(c)) || (a.columns.length === 1 && TIME.includes(a.columns[0]!))
  return d.lenses.filter((l) => (l === 'RANK' || l === 'INDEX' || addUp) && ((l !== 'RUNNING' && l !== 'INDEX') || overTime))
}

/** Drops a comparison or lens the analysis can no longer carry, such as a running total once time is taken out. */
export function tidy(d: Dataset, a: Analysis): Analysis {
  // A method reads none of the rows or columns, so they cannot rule its comparison out.
  const offered = a.method ? d.compares : compareChoices(d, a)
  const compare = a.compare && offered.includes(a.compare) ? a.compare : undefined
  const lens = !compare && a.lens && lensChoices(d, a).includes(a.lens) ? a.lens : undefined
  const kept = canKeep(d, { ...a, lens }) ? a.keep?.filter((k) => a.measures.includes(k.measure)) : undefined
  return { ...a, compare, lens, keep: kept?.length ? kept : undefined }
}

/** Rows can be kept by a figure where there are rows, no lens, and no small groups to protect. */
export const canKeep = (d: Dataset, a: Analysis): boolean => a.rows.length > 0 && !a.lens && !d.minimumGroup

/** Sets or, with neither limit, removes the filter on one figure. */
export function setKeep(a: Analysis, measure: string, min?: number, max?: number): Analysis {
  const others = (a.keep ?? []).filter((k) => k.measure !== measure)
  const next = min === undefined && max === undefined ? others : [...others, { measure, ...(min !== undefined && { min }), ...(max !== undefined && { max }) }].slice(0, MAX_KEEPS)
  return { ...a, keep: next.length > 0 ? next : undefined }
}

/** `cmp:CODE`, `lens:CODE` or nothing, from one list. */
export const setShown = (a: Analysis, value: string): Analysis => ({
  ...a,
  compare: value.startsWith('cmp:') ? value.slice(4) : undefined,
  lens: value.startsWith('lens:') ? value.slice(5) : undefined,
})
export const shownValue = (a: Analysis): string => (a.compare ? `cmp:${a.compare}` : a.lens ? `lens:${a.lens}` : '')

/** Another dataset, taking the place filters and the dates with it. */
export function carry(a: Analysis, to: Dataset): { analysis: Analysis; carried: string[] } {
  const filters = a.filters.filter((f) => PLACE.includes(f.dimension))
  return { analysis: { ...defaultAnalysis(to), filters, from: a.from, to: a.to }, carried: filters.map((f) => f.dimension) }
}

const OPENS_ON: Readonly<Record<string, { row: string; measures: string[] }>> = {
  WORK: { row: 'CATEGORY', measures: ['ORDERS', 'COST', 'DAYS'] },
  RESULTS: { row: 'PROPERTY', measures: ['NOI', 'REVENUE', 'EXPENSE'] },
  FUNNEL: { row: 'SOURCE', measures: ['PROSPECTS', 'LEASED', 'LEASE_RATE'] },
  TURNS: { row: 'PROPERTY', measures: ['TURNS', 'DAYS', 'ON_TIME'] },
  OCCUPANCY: { row: 'PROPERTY', measures: ['PHYSICAL', 'RENTABLE', 'AVAILABLE'] },
  LEASES: { row: 'PROPERTY', measures: ['LEASES', 'BEDS', 'RENT_PER_BED'] },
  CANCELLATIONS: { row: 'PROPERTY', measures: ['CANCEL_RATE', 'CANCELLED', 'CANCELLED_BEDS'] },
  RECEIVABLES: { row: 'PROPERTY', measures: ['BALANCE', 'PAST_DUE', 'DELINQUENT_RATE'] },
  MARKETING: { row: 'SOURCE', measures: ['SPEND', 'COST_PER_LEAD', 'COST_PER_LEASE'] },
  SERVICE: { row: 'TOPIC', measures: ['REQUESTS', 'REPLY_HOURS', 'REPLIED_RATE'] },
  FEEDBACK: { row: 'PROPERTY', measures: ['SCORE', 'SERVICE_RATING', 'RESPONSES'] },
  RENEWALS: { row: 'COHORT', measures: ['ELIGIBLE', 'ACCEPT_RATE', 'SIGNED_RATE'] },
  EVENTS: { row: 'KIND', measures: ['EVENTS', 'PER_EVENT', 'TURNOUT'] },
  AMENITY: { row: 'AMENITY', measures: ['BOOKED_RATE', 'UNUSED_RATE', 'BOOKED'] },
}

/** What the screen opens on: a question with an answer, not an empty grid. */
export function defaultAnalysis(d: Dataset): Analysis {
  const has = (code: string) => d.dimensions.some((x) => x.code === code)
  const preferred = (OPENS_ON[d.code]?.measures ?? []).filter((c) => d.measures.some((m) => m.code === c))
  const first = OPENS_ON[d.code]?.row ?? 'PROPERTY'
  return {
    dataset: d.code,
    rows: has(first) ? [first] : d.dimensions.slice(0, 1).map((x) => x.code),
    columns: [],
    measures: preferred.length > 0 ? preferred : d.measures.slice(0, 1).map((m) => m.code),
    filters: [],
    view: 'table',
  }
}

const DATE = /^\d{4}-\d{2}-\d{2}$/

/** Reads the address against the dataset: unknown codes are dropped, and an address with no analysis gives the default. */
export function readAnalysis(params: URLSearchParams, d: Dataset, limits: DataScopeLimits): Analysis {
  if (!params.has('m')) return defaultAnalysis(d)
  const list = (key: string) => (params.get(key) ?? '').split(',').filter(Boolean)
  const dims = (codes: string[]) => [...new Set(codes)].filter((c) => d.dimensions.some((x) => x.code === c))
  const measures = [...new Set(list('m'))].filter((c) => d.measures.some((m) => m.code === c)).slice(0, limits.maxMeasures)
  const rows = dims(list('r')).slice(0, limits.maxRowDimensions)
  const filters: Filter[] = []
  for (const raw of params.getAll('f')) {
    // A leading ! is a filter that leaves its members out.
    const [name = '', ...values] = raw.split('~')
    const exclude = name.startsWith('!')
    const dimension = exclude ? name.slice(1) : name
    if (dimension && values.length > 0 && d.dimensions.some((x) => x.code === dimension) && !filters.some((f) => f.dimension === dimension)) filters.push(exclude ? { dimension, values, exclude } : { dimension, values })
  }
  const keep: Keep[] = []
  for (const raw of params.getAll('k')) {
    const [measure = '', low = '', high = ''] = raw.split('~')
    const limit = (v: string) => (v !== '' && Number.isFinite(Number(v)) ? Number(v) : undefined)
    const min = limit(low), max = limit(high)
    if ((min === undefined && max === undefined) || (min !== undefined && max !== undefined && min > max) || keep.some((k) => k.measure === measure)) continue
    keep.push({ measure, ...(min !== undefined && { min }), ...(max !== undefined && { max }) })
  }
  const basis = params.get('b')
  const date = (key: string) => { const v = params.get(key); return v && DATE.test(v) ? v : undefined }
  const [measure, direction] = (params.get('s') ?? '').split(':')
  const amount = (key: string) => { const v = Number(params.get(key)); return Number.isFinite(v) && v !== 0 ? v : undefined }
  return tidy(d, {
    dataset: d.code,
    rows,
    columns: dims(list('c')).filter((c) => !rows.includes(c)).slice(0, limits.maxColumnDimensions),
    measures: measures.length > 0 ? measures : defaultAnalysis(d).measures,
    filters,
    basis: basis && d.bases.includes(basis) ? basis : undefined,
    from: date('from'),
    to: date('to'),
    sort: measure && measures.includes(measure) ? { measure, direction: direction === 'ASC' ? 'ASC' : 'DESC' } : undefined,
    keep: keep.slice(0, MAX_KEEPS),
    compare: params.get('cmp') ?? undefined,
    lens: params.get('lens') ?? undefined,
    method: methodsFor(d).find((m) => m === params.get('x')),
    of: params.get('xm') ?? undefined,
    field: params.get('xf') ?? undefined,
    by: params.get('xb') ?? undefined,
    peers: params.get('xp') ?? undefined,
    against: params.get('xa') ?? undefined,
    paceShift: amount('ws'),
    rentChange: amount('wr'),
    offlineBeds: amount('wo'),
    asOf: date('asof'),
    view: params.get('v') === 'chart' ? 'chart' : 'table',
  })
}

export function writeAnalysis(a: Analysis): URLSearchParams {
  const p = new URLSearchParams()
  p.set('d', a.dataset)
  p.set('m', a.measures.join(','))
  if (a.rows.length > 0) p.set('r', a.rows.join(','))
  if (a.columns.length > 0) p.set('c', a.columns.join(','))
  for (const f of a.filters) p.append('f', [f.exclude ? `!${f.dimension}` : f.dimension, ...f.values].join('~'))
  for (const k of a.keep ?? []) p.append('k', [k.measure, k.min ?? '', k.max ?? ''].join('~'))
  if (a.basis) p.set('b', a.basis)
  if (a.from) p.set('from', a.from)
  if (a.to) p.set('to', a.to)
  if (a.sort) p.set('s', `${a.sort.measure}:${a.sort.direction}`)
  if (a.compare) p.set('cmp', a.compare)
  if (a.lens) p.set('lens', a.lens)
  if (a.view === 'chart') p.set('v', 'chart')
  if (a.method) {
    p.set('x', a.method)
    if (a.of) p.set('xm', a.of)
    if (a.field) p.set('xf', a.field)
    if (a.by) p.set('xb', a.by)
    if (a.peers) p.set('xp', a.peers)
    if (a.against) p.set('xa', a.against)
    if (a.paceShift) p.set('ws', String(a.paceShift))
    if (a.rentChange) p.set('wr', String(a.rentChange))
    if (a.offlineBeds) p.set('wo', String(a.offlineBeds))
  }
  if (a.asOf) p.set('asof', a.asOf)
  // Written even when empty, so "no rows" is kept and not read back as the default.
  return p
}

/** The request. The view is how the answer is drawn, so it is not sent. */
export function toSpec(a: Analysis): DataScopeAnalysisSpec {
  return {
    dataset: a.dataset,
    method: 'PIVOT',
    rows: a.rows,
    columns: a.columns,
    measures: a.measures,
    filters: a.filters,
    period: a.basis || a.from || a.to ? { basis: a.basis, from: a.from, to: a.to } : undefined,
    sort: a.sort,
    compare: a.compare,
    lens: a.lens,
    keep: a.keep,
    asOfDate: a.asOf,
  }
}

const zoneMax = (zone: Zone, limits: DataScopeLimits) => (zone === 'rows' ? limits.maxRowDimensions : limits.maxColumnDimensions)

export const zoneOf = (a: Analysis, code: string): Zone | undefined => (a.rows.includes(code) ? 'rows' : a.columns.includes(code) ? 'columns' : undefined)
export const canPlace = (a: Analysis, code: string, zone: Zone, limits: DataScopeLimits): boolean => zoneOf(a, code) !== zone && a[zone].length < zoneMax(zone, limits)

export const removeField = (a: Analysis, code: string): Analysis => ({ ...a, rows: a.rows.filter((c) => c !== code), columns: a.columns.filter((c) => c !== code) })

/** Puts a field at the end of rows or columns, taking it out of the other. A full zone changes nothing. */
export function place(a: Analysis, code: string, zone: Zone, limits: DataScopeLimits): Analysis {
  if (!canPlace(a, code, zone, limits)) return a
  const without = removeField(a, code)
  return { ...without, [zone]: [...without[zone], code] }
}

/** Moves a field one place earlier (-1) or later (1) within its zone. */
export function shift(a: Analysis, code: string, by: -1 | 1): Analysis {
  const zone = zoneOf(a, code)
  if (!zone) return a
  const list = [...a[zone]]
  const i = list.indexOf(code)
  const j = i + by
  if (j < 0 || j >= list.length) return a
  ;[list[i], list[j]] = [list[j]!, list[i]!]
  return { ...a, [zone]: list }
}

/** Adds or removes a figure. The last one stays, and a removed figure can no longer be the sort. */
export function toggleMeasure(a: Analysis, code: string, limits: DataScopeLimits): Analysis {
  if (!a.measures.includes(code)) return a.measures.length < limits.maxMeasures ? { ...a, measures: [...a.measures, code] } : a
  if (a.measures.length === 1) return a
  return { ...a, measures: a.measures.filter((c) => c !== code), sort: a.sort?.measure === code ? undefined : a.sort }
}

export function setFilter(a: Analysis, dimension: string, values: readonly string[], exclude = false): Analysis {
  const others = a.filters.filter((f) => f.dimension !== dimension)
  if (values.length === 0) return { ...a, filters: others }
  const next = { dimension, values: [...values], ...(exclude && { exclude }) }
  return { ...a, filters: others.length === a.filters.length ? [...others, next] : a.filters.map((f) => (f.dimension === dimension ? next : f)) }
}

/** Sorting by a figure: largest first, then smallest first, then back to the server's own order. */
export function cycleSort(a: Analysis, measure: string): Analysis {
  if (a.sort?.measure !== measure) return { ...a, sort: { measure, direction: 'DESC' } }
  return { ...a, sort: a.sort.direction === 'DESC' ? { measure, direction: 'ASC' } : undefined }
}

/** Narrows to one member of a row field and breaks it down by another field in its place. */
export function stepInto(a: Analysis, dimension: string, key: string, by: string, limits: DataScopeLimits): Analysis {
  const filtered = setFilter(a, dimension, [key])
  if (!filtered.rows.includes(dimension) || by === dimension) return filtered
  const rows = [...new Set(filtered.rows.map((c) => (c === dimension ? by : c)))].slice(0, limits.maxRowDimensions)
  return { ...filtered, rows, columns: filtered.columns.filter((c) => c !== by) }
}
