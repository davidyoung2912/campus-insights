import type { Widget } from '../../api/types'

/** The table widgets of a dashboard that can be exported, in display order. */
export function exportableTables(widgets: readonly Widget[]): { key: string; title: string }[] {
  return widgets.filter((w) => w.table && w.visible !== false).sort((a, b) => (a.priority ?? 999) - (b.priority ?? 999)).map((w) => ({ key: w.key, title: w.table?.title ?? w.title }))
}

/** The filters the export endpoint accepts, taken from a dashboard query (anything else is left out). */
const ALLOWED = ['regionId', 'marketId', 'campusId', 'propertyId', 'academicYearId', 'termType', 'fromDate', 'toDate', 'asOfDate', 'agreementId']
export function exportFilters(filters: Record<string, string>): Record<string, string> {
  return Object.fromEntries(Object.entries(filters).filter(([k, v]) => ALLOWED.includes(k) && v !== ''))
}

/** A safe download file name from the page and widget keys. */
export function exportFileName(page: string, widget: string, asOf: string, format = 'CSV'): string {
  const clean = (s: string) => s.toLowerCase().replace(/[^a-z0-9-]+/g, '-').replace(/^-+|-+$/g, '')
  return `campus-insights-${clean(page)}-${clean(widget)}-${clean(asOf)}.${clean(format)}`
}

/** The module a report made from this dashboard belongs to. */
export const reportModule = (page: string): string => (({ leasing: 'LEASING', finance: 'FINANCE', facilities: 'FACILITIES', marketing: 'MARKETING', procurement: 'PROCUREMENT', development: 'DEVELOPMENT', partnerships: 'PARTNERSHIPS', investor: 'INVESTOR', legal: 'LEGAL' }) as Record<string, string>)[page] ?? 'PORTFOLIO'
