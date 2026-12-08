import type { BuilderResult } from '../../../shared/api/types'
import { formatValue, type MetricUnit } from '../../../shared/widgets/logic/format'

/** The builder's choices as a query string; the same string makes the page a bookmark. */
export const builderQuery = (measures: readonly string[], groupBy: string, compare: string): Record<string, string> => ({ measures: measures.join(','), groupBy, compare })

export const readBuilder = (params: URLSearchParams): { measures: string[]; groupBy: string; compare: string } => ({
  measures: (params.get('measures') ?? '').split(',').filter(Boolean),
  groupBy: params.get('groupBy') ?? 'PROPERTY',
  compare: params.get('compare') ?? 'NONE',
})

export const cellText = (value: number | null | undefined, unit: string): string => (value === null || value === undefined ? 'No figure' : formatValue(value, unit as MetricUnit))

export const builderRows = (result: BuilderResult): { name: string; cells: string[] }[] =>
  result.rows.map((r) => ({ name: r.name, cells: result.columns.map((c) => cellText(r.values[c.key], c.unit)) }))

export interface PackLayout { code: string; title: string; dashboards: readonly string[] }

/** Printable packs: each is a fixed set of dashboards, drawn by the app and printed or saved as PDF by the browser. */
export const PACK_LAYOUTS: readonly PackLayout[] = [
  { code: 'board', title: 'Board pack', dashboards: ['executive', 'finance'] },
  { code: 'investor', title: 'Investor pack', dashboards: ['investor'] },
  { code: 'partner', title: 'Partner pack', dashboards: ['partnerships'] },
  { code: 'lender', title: 'Lender pack', dashboards: ['capital', 'finance'] },
  { code: 'property', title: 'Property review pack', dashboards: ['property'] },
]
