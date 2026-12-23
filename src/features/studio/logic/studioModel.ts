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

export interface PackSection {
  /** The page's title, or the dashboard's name when it did not load. */
  title: string
  /** Absent while it loads or when the person may not see it. */
  dataStatus?: string
  asOfUtc?: string | null
  warnings?: readonly string[] | null
  /** Figures on it not marked certified. */
  uncertified?: number
}

/** What stands between a pack and sending it, section by section. The statuses are the server's; nothing is worked out from the figures. */
export function packReadiness(sections: readonly PackSection[]): string {
  const lines = sections.map((s) => {
    if (s.dataStatus === undefined) return `${s.title}: not in the pack.`
    const notes = [
      s.dataStatus === 'CURRENT' ? null : `data ${s.dataStatus.toLowerCase()}`,
      s.uncertified ? `${s.uncertified} ${s.uncertified === 1 ? 'figure' : 'figures'} not certified` : null,
      ...(s.warnings ?? []),
    ].filter(Boolean)
    return `${s.title}: ${notes.length ? notes.join('; ') : 'nothing flagged'}${s.asOfUtc ? ` (as of ${s.asOfUtc.slice(0, 10)})` : ''}.`
  })
  const flagged = sections.filter((s) => s.dataStatus !== 'CURRENT' || !!s.uncertified || !!s.warnings?.length).length
  const head = flagged === 0 ? 'Nothing is flagged on any section.' : `Check ${flagged} of ${sections.length} ${sections.length === 1 ? 'section' : 'sections'} before you send this.`
  return [head, '', ...lines].join('\n')
}

export interface PackLayout { code: string; title: string; dashboards: readonly string[] }

/** Printable packs: each is a fixed set of dashboards, drawn by the app and printed or saved as PDF by the browser. */
export const PACK_LAYOUTS: readonly PackLayout[] = [
  { code: 'board', title: 'Board pack', dashboards: ['executive', 'finance'] },
  { code: 'investor', title: 'Investor pack', dashboards: ['investor'] },
  { code: 'partner', title: 'Partner pack', dashboards: ['partnerships'] },
  { code: 'lender', title: 'Lender pack', dashboards: ['capital', 'finance'] },
  { code: 'property', title: 'Property review pack', dashboards: ['property'] },
]
