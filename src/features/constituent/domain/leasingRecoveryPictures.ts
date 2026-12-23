import type { ManagerBrief, ManagerFinding, ManagerPlan, ManagerTable } from '../../../shared/api/types'
import type { Mark, MarkState, PictureData } from '../../../shared/visual/logic/model'
import { managerRoute } from './leasingManager'

/**
 * The leasing manager's recovery pages as pictures (docs/visual-pages-plan.md, VP9). Every word, date and figure is the server's; the tiles are one for each item, so nothing
 * is counted here. The nine measure pages draw the series the server sends beside a table's words.
 */

export const findingRowId = (id: string) => `mg-finding-${id}`

const dayOf = (utc: string) => utc.slice(0, 10)
const sentence = (code: string) => code.charAt(0) + code.slice(1).toLowerCase().replaceAll('_', ' ')
const percent = (v: number | null) => (v == null ? 'Not available' : `${v.toFixed(1)}%`)
const SEVERITIES = ['CRITICAL', 'HIGH', 'MEDIUM', 'LOW']
const rank = (severity: string) => { const n = SEVERITIES.indexOf(severity); return n < 0 ? SEVERITIES.length : n }
const severityState = (severity: string): MarkState => (rank(severity) === 0 ? 'bad' : rank(severity) === 1 ? 'watch' : 'neutral')
const bySeverity = (findings: readonly ManagerFinding[]) => [...findings].sort((a, b) => rank(a.severity) - rank(b.severity) || a.openedAtUtc.localeCompare(b.openedAtUtc))

/** A measure table's figures as bars. A figure the server does not have is hatched and keeps its words. */
export function measureSeriesPicture(series: NonNullable<ManagerTable['series']>): PictureData {
  return {
    kind: 'bars', title: series.title, ...(series.limit != null ? { limit: series.limit } : {}), limitWord: 'similar',
    marks: series.points.map((p, i): Mark => ({
      id: `${i}:${p.label}`, label: p.label, value: p.value, valueText: p.valueText, hidden: p.value == null,
      ...(p.target != null ? { target: p.target, targetText: p.targetText ?? '' } : {}),
    })),
  }
}

export function findingTilesPicture(findings: readonly ManagerFinding[]): PictureData {
  return {
    kind: 'tiles', title: 'Findings by severity',
    marks: bySeverity(findings).map((f): Mark => ({
      id: f.id, label: f.title, group: sentence(f.severity), state: severityState(f.severity), stateText: f.propertyName, row: findingRowId(f.id),
    })),
  }
}

export function findingRailPicture(findings: readonly ManagerFinding[], today: string): PictureData {
  return {
    kind: 'rail', title: 'When each was opened', today,
    marks: bySeverity(findings).map((f): Mark => ({
      id: f.id, label: f.title, date: dayOf(f.openedAtUtc), state: severityState(f.severity), stateText: sentence(f.severity), row: findingRowId(f.id), detail: [f.propertyName],
    })),
  }
}

/** Where it started and where it is, each against the target. A value the server does not have is hatched, never 0. */
export function planBarsPicture(plan: ManagerPlan): PictureData {
  const bar = (id: string, label: string, value: number | null, state: MarkState): Mark => ({
    id, label, value, valueText: percent(value), hidden: value === null, state, target: plan.target, targetText: `target ${percent(plan.target)}`,
  })
  const now: MarkState = plan.verdict === 'TARGET_MET' || plan.verdict === 'IMPROVING' ? 'good' : plan.verdict === 'WORSE' ? 'bad' : 'neutral'
  return { kind: 'bars', title: 'Baseline, now and target', limit: 100, marks: [bar('baseline', 'Baseline', plan.baseline, 'neutral'), bar('now', 'Now', plan.current, now)] }
}

export function planRailPicture(plan: ManagerPlan, today: string): PictureData {
  const open = plan.status === 'OPEN'
  return {
    kind: 'rail', title: 'Milestones and review', today,
    marks: [
      ...plan.milestones.flatMap((m): Mark[] => {
        if (!m.dueOn) return []
        const [state, stateText]: [MarkState, string] = m.done ? ['done', 'Done'] : open && m.dueOn < today ? ['bad', 'Overdue'] : ['later', 'Not done']
        return [{ id: m.id, label: m.title, date: m.dueOn, state, stateText }]
      }),
      { id: 'review', label: 'Review', date: plan.reviewOn, state: 'next', stateText: 'Review day' },
    ],
  }
}

const BRIEF_PARTS = [
  ['facts', 'Recorded', 'done'], ['interpretations', 'Possible readings', 'neutral'], ['missing', 'Missing', 'later'], ['openItems', 'Still open', 'watch'],
] as const

export function briefTilesPicture(brief: ManagerBrief): PictureData {
  return {
    kind: 'tiles', title: 'What the brief holds',
    marks: BRIEF_PARTS.flatMap(([key, group, state]) => brief.content[key].map((line, i): Mark => ({ id: `${key}-${i}`, group, label: line.text, state, stateText: group, href: managerRoute(line.page) }))),
  }
}
