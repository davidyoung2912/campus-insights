import type { AnalyticsFilters } from '../api/queryKeys'
import type { DataStatus, FilterContextData } from '../api/types'

/** How a screen compares with an earlier cycle. Display choice only; the figures come from the server. */
export type Comparison = 'PRIOR_YEAR' | 'NONE'

export const COMPARISONS: readonly { value: Comparison; label: string }[] = [
  { value: 'PRIOR_YEAR', label: 'Same point last year' },
  { value: 'NONE', label: 'No comparison' },
]

/** What the context bar has chosen. Every id is a public GUID. Region and property narrow the scope; neither means everything the user may see. */
export interface ContextSelection {
  regionId?: string
  propertyId?: string
  academicYearId?: string
  /** FALL, SPRING or SUMMER, as the API names them. */
  termType: string
  comparison: Comparison
}

export const DEFAULT_TERM_TYPE = 'FALL'

const TERM_LABELS: Readonly<Record<string, string>> = { FALL: 'Fall', SPRING: 'Spring', SUMMER: 'Summer', WINTER: 'Winter' }
export const termTypeLabel = (code: string): string => TERM_LABELS[code] ?? code.charAt(0) + code.slice(1).toLowerCase()

export interface Option {
  value: string
  label: string
}

/** The starting selection for a user: the server's default academic year and the type of its default term. */
export function defaultSelection(data: FilterContextData): ContextSelection {
  const term = data.academicTerms.find((t) => t.academicTermId === data.defaultAcademicTermId)
  return { academicYearId: data.defaultAcademicYearId, termType: term?.termTypeCode ?? DEFAULT_TERM_TYPE, comparison: 'PRIOR_YEAR' }
}

/**
 * A persona's starting values from the server's workspace configuration (`defaultFilters`). Only values this app understands are applied; anything else is ignored, so a
 * configuration the client does not know cannot break the context bar.
 */
export function withDefaults(selection: ContextSelection, defaults: Readonly<Record<string, string>> | undefined): ContextSelection {
  const comparison = defaults?.comparison
  return comparison === 'PRIOR_YEAR' || comparison === 'NONE' ? { ...selection, comparison } : selection
}

export const regionOptions = (data: FilterContextData): Option[] => data.regions.map((r) => ({ value: r.regionId, label: r.regionName }))

/** Properties the user may pick, narrowed to the chosen region. */
export function propertyOptions(data: FilterContextData, regionId?: string): Option[] {
  return data.properties.filter((p) => !regionId || p.regionId === regionId).map((p) => ({ value: p.propertyId, label: p.propertyName }))
}

export const yearOptions = (data: FilterContextData): Option[] => data.academicYears.map((y) => ({ value: y.academicYearId, label: y.academicYearName ?? y.academicYearCode }))

/** The term types that exist in the chosen year (all years when none is chosen), in a fixed order. */
export function termTypeOptions(data: FilterContextData, academicYearId?: string): Option[] {
  const present = new Set(data.academicTerms.filter((t) => !academicYearId || t.academicYearId === academicYearId).map((t) => t.termTypeCode))
  const order = ['FALL', 'SPRING', 'SUMMER', 'WINTER']
  const codes = [...order.filter((c) => present.has(c)), ...[...present].filter((c) => !order.includes(c)).sort()]
  return (codes.length ? codes : [DEFAULT_TERM_TYPE]).map((c) => ({ value: c, label: termTypeLabel(c) }))
}

/**
 * Brings a selection back into line with what the user may choose: a property outside the chosen region, an unknown year or a term type the
 * year does not have is replaced. Used when the filter data loads and after every change, so the bar never shows an impossible combination.
 */
export function reconcile(selection: ContextSelection, data: FilterContextData): ContextSelection {
  const regionId = selection.regionId && data.regions.some((r) => r.regionId === selection.regionId) ? selection.regionId : undefined
  const property = data.properties.find((p) => p.propertyId === selection.propertyId)
  const propertyId = property && (!regionId || property.regionId === regionId) ? property.propertyId : undefined
  const academicYearId = selection.academicYearId && data.academicYears.some((y) => y.academicYearId === selection.academicYearId) ? selection.academicYearId : data.defaultAcademicYearId
  const types = termTypeOptions(data, academicYearId).map((o) => o.value)
  const termType = types.includes(selection.termType) ? selection.termType : types[0] ?? DEFAULT_TERM_TYPE
  return { regionId, propertyId, academicYearId, termType, comparison: selection.comparison }
}

/** The scope in words: the property, else the region, else everything the user may see. */
export function scopeLabel(selection: ContextSelection, data: FilterContextData): string {
  const property = data.properties.find((p) => p.propertyId === selection.propertyId)
  if (property) return property.propertyName
  const region = data.regions.find((r) => r.regionId === selection.regionId)
  if (region) return region.regionName
  return data.regions.length === 1 ? data.regions[0].regionName : 'All properties in scope'
}

export function termLabel(selection: ContextSelection, data: FilterContextData): string {
  const year = data.academicYears.find((y) => y.academicYearId === selection.academicYearId)
  const type = termTypeLabel(selection.termType)
  return year ? `${type} ${year.academicYearName ?? year.academicYearCode}` : type
}

export const comparisonLabel = (c: Comparison): string => COMPARISONS.find((x) => x.value === c)?.label ?? c

export interface ContextItem {
  key: 'scope' | 'term' | 'comparison'
  label: string
  value: string
}

/** The chips of the context bar, in order. */
export function contextItems(selection: ContextSelection, data: FilterContextData): ContextItem[] {
  return [
    { key: 'scope', label: 'Scope', value: scopeLabel(selection, data) },
    { key: 'term', label: 'Term', value: termLabel(selection, data) },
    { key: 'comparison', label: 'Compare', value: comparisonLabel(selection.comparison) },
  ]
}

/** The one-line summary the phone's single chip shows. */
export const contextSummary = (selection: ContextSelection, data: FilterContextData): string => `${scopeLabel(selection, data)} · ${termLabel(selection, data)}`

/** The filters an analytics request and its query key carry. */
export function toAnalyticsFilters(selection: ContextSelection): AnalyticsFilters {
  return { regionId: selection.regionId, propertyId: selection.propertyId, academicYearId: selection.academicYearId, termType: selection.termType, comparison: selection.comparison }
}

const STATUS_WORDS: Readonly<Record<DataStatus, string>> = {
  CURRENT: 'Current',
  STALE: 'Stale',
  PARTIAL: 'Partial',
  UNCERTIFIED: 'Not certified',
  UNAVAILABLE: 'Unavailable',
  ILLUSTRATIVE: 'Illustrative demo data',
}

/** The freshness text beside the bar: the status in words, and the as-of time when there is one. Status is never colour alone. */
export function freshnessLabel(status: DataStatus, asOfUtc: string | undefined, timeZone: string | undefined = undefined): string {
  const words = STATUS_WORDS[status]
  const when = asOfText(asOfUtc, timeZone)
  return when ? `${words} · as of ${when}` : words
}

/** The as-of time for reading, or null when there is none. */
export function asOfText(asOfUtc: string | undefined, timeZone: string | undefined = undefined): string | null {
  const at = asOfUtc ? new Date(asOfUtc) : null
  if (!at || Number.isNaN(at.getTime())) return null
  return new Intl.DateTimeFormat('en-US', { dateStyle: 'medium', timeStyle: 'short', timeZone }).format(at)
}
