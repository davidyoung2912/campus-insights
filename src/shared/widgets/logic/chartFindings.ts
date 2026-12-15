import type { MycroftChartMarker } from '../../api/types'
import { formatDate } from './format'

/**
 * Findings on charts (Phase 27 C4), framework-free. A chart shows findings only for a measure that has a monitor linked to it. This list mirrors `mycroft.ChartFindingLink` in
 * `db/seed/13-mycroft.sql` (a gate test keeps the two in step); the server answers only for people already in the finding's audience, so the list is a courtesy that spares
 * every other chart a request.
 */
export const FINDING_METRICS: readonly string[] = ['CRW-004', 'FIN-007', 'LEA-004', 'LEA-005', 'LEA-012', 'MNT-002', 'OCC-004', 'OCC-010']

export const hasFindingMarks = (metricCode: string | undefined | null): boolean => !!metricCode && FINDING_METRICS.includes(metricCode)

const SEVERITY: Record<string, string> = { INFORMATIONAL: 'Informational', LOW: 'Low', MODERATE: 'Moderate', HIGH: 'High', CRITICAL: 'Critical' }
export const severityWord = (code: string): string => SEVERITY[code] ?? code

export interface MarkLine {
  key: string
  findingId: string
  kind: 'OPENED' | 'RECOVERED'
  date: string
  /** The words a person reads: what Mycroft recorded and when, with no claim about cause. */
  text: string
  tone: 'attention' | 'good'
}

/** Marks as lines, newest first (the latest event is the one a person looks for). */
export function markLines(marks: readonly MycroftChartMarker[]): MarkLine[] {
  return [...marks]
    .sort((a, b) => b.atUtc.localeCompare(a.atUtc) || (a.kind === 'RECOVERED' ? -1 : 1))
    .map((m) => {
      const where = m.propertyName ? ` at ${m.propertyName}` : ''
      const kind = m.kind === 'RECOVERED' ? 'RECOVERED' : 'OPENED'
      return {
        key: `${m.findingId}:${kind}`,
        findingId: m.findingId,
        kind,
        date: formatDate(m.atUtc),
        text: kind === 'RECOVERED' ? `Recovered${where}` : `${severityWord(m.severity)} finding opened${where}`,
        tone: kind === 'RECOVERED' ? 'good' : 'attention',
      }
    })
}

/** Follow this is offered for one property: the one every mark belongs to. Marks across several properties offer none (the page's property filter narrows them). */
export function followProperty(marks: readonly MycroftChartMarker[]): { propertyId: string; propertyName: string } | null {
  const ids = new Set(marks.map((m) => m.propertyId ?? ''))
  const first = marks.find((m) => m.propertyId)
  return ids.size === 1 && first?.propertyId ? { propertyId: first.propertyId, propertyName: first.propertyName ?? 'this property' } : null
}
