/**
 * "Break Down" (the dig-in link): from a figure elsewhere in Campus One to the DataScope analysis of the same figure (docs/datascope-plan.md, DS3). Which measure a figure is comes
 * from the dataset catalogue the server sends, by metric code, so a figure never opens a measure the registry does not tie to it, nor one the person may not see.
 */
import type { DataScopeDatasetData } from '../api/types'

/** Where the figure was: the filters and the month that go with the person. */
export interface DigPlace { regionId?: string; propertyId?: string; month?: string }

/** How a figure is measured where the dataset's default would read differently. `standing`: a state today, so work opened at any time counts. */
export const DIG_SETTINGS: Readonly<Record<string, { basis?: string; standing?: boolean }>> = {
  'MNT-001': { standing: true },
  'MNT-002': { standing: true },
  'MNT-003': { basis: 'COMPLETED' },
  'MNT-004': { basis: 'COMPLETED' },
  'MNT-006': { basis: 'READY' },
  'MNT-007': { basis: 'READY' },
  'MNT-008': { basis: 'READY' },
}

/** Ranking widgets that list one governed figure; the widget itself carries no metric code. */
export const DIG_RANKINGS: Readonly<Record<string, string>> = { 'finance-margin-map': 'FIN-004' }

const BY_SOURCE = ['FUNNEL', 'MARKETING']
const UNDER_PROPERTY: Readonly<Record<string, string>> = { WORK: 'CATEGORY', RESULTS: 'CATEGORY', TURNS: 'FLOOR_PLAN', RECEIVABLES: 'AGING' }

/** Inside the server's longest period (1,830 days), and before the demonstration data begins. */
const STANDING_DAYS = 1800

const MONTH = /^(\d{4})-(\d{2})(-\d{2})?$/

/** The first and last day of the month a chart point stands for, or null when it stands for something else. */
export function monthRange(x: string | number): { from: string; to: string } | null {
  const found = MONTH.exec(String(x))
  const month = found ? Number(found[2]) : 0
  if (!found || month < 1 || month > 12) return null
  const last = new Date(Date.UTC(Number(found[1]), month, 0)).getUTCDate()
  return { from: `${found[1]}-${found[2]}-01`, to: `${found[1]}-${found[2]}-${last}` }
}

/** The DataScope address for a figure, or null when no dataset the person may open measures it. `asOfUtc` is the server's time, never the device's. */
export function digInAddress(datasets: readonly DataScopeDatasetData[], metricCode: string | null | undefined, place: DigPlace, asOfUtc?: string): string | null {
  if (!metricCode) return null
  const d = datasets.find((x) => x.measures.some((m) => m.metricCode === metricCode))
  const measure = d?.measures.find((m) => m.metricCode === metricCode)
  if (!d || !measure) return null
  const setting = DIG_SETTINGS[metricCode]
  // Broken down by what is under the place: one property by what it is made of, more than one by property.
  const rows = BY_SOURCE.includes(d.code) ? 'SOURCE' : place.propertyId ? UNDER_PROPERTY[d.code] ?? 'MONTH' : 'PROPERTY'
  const p = new URLSearchParams({ d: d.code, m: measure.code, r: rows })
  if (place.propertyId) p.set('f', `PROPERTY~${place.propertyId.toLowerCase()}`)
  else if (place.regionId) p.set('f', `REGION~${place.regionId.toLowerCase()}`)
  if (setting?.basis) p.set('b', setting.basis)
  const month = place.month && !setting?.standing ? monthRange(place.month) : null
  if (month) {
    p.set('from', month.from)
    p.set('to', month.to)
  } else if (setting?.standing && asOfUtc) {
    const from = new Date(Date.parse(asOfUtc) - STANDING_DAYS * 86_400_000)
    if (!Number.isNaN(from.getTime())) p.set('from', from.toISOString().slice(0, 10))
  }
  return `/datascope?${p.toString()}`
}
