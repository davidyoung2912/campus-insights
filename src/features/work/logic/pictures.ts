import type {
  ActionItem, ApprovalInboxData, CaseDetail, CommentaryPlace, CycleBoard, CycleList, DecisionAskDetail, ExceptionDetail, ExchangeData, FieldChecksData, HandoverSummary,
  Horizon, IncidentDetail, IncidentSummary, Inbox, KnowledgeNoteData, PlacePage, PublicationTarget, RollOutDetail, RollOutSummary,
} from '../../../shared/api/types'
import { incidentState } from '../../../shared/coordination/logic/incidents'
import type { Mark, MarkState, PictureData } from '../../../shared/visual/logic/model'
import { formatValue, isNumber } from '../../../shared/widgets/logic/format'
import { STAGES, kindLabel as timelineKind, waitingOn } from './cases'
import { BLOCK_STATES, STEP_STATES } from './cycles'
import { STATUS_LABEL } from './decisions'
import { inAppRoute } from './inbox'
import { words } from './workRules'

/** The pictures of the Work pages (docs/visual-pages-plan.md, VI4). Each says only what its response said. The caps are starting values, untuned. */
export const LANE_CARDS = 8
export const TIMELINE_DRAWN = 10
export const STEPS_DRAWN = 12
export const RAIL_MARKS = 10
export const GAUGES_DRAWN = 8

const day = (iso: string) => iso.slice(0, 10)
const dated = (iso: string | null | undefined) => (iso ? { date: day(iso) } : {})
const linked = (route: string | null | undefined) => {
  const href = route ? inAppRoute(route) : null
  return href ? { href } : {}
}
const byDate = (a: { date?: string }, b: { date?: string }) => (a.date ?? '9999').localeCompare(b.date ?? '9999')

const PRIORITIES = ['CRITICAL', 'HIGH', 'MEDIUM', 'LOW'] as const

/** Open actions in a lane per priority, soonest due first. Overdue is the server's flag. */
export function actionLanes(items: readonly ActionItem[]): PictureData {
  const open = items.filter((a) => a.statusCode !== 'COMPLETED' && a.statusCode !== 'CANCELLED')
  return {
    kind: 'swimlanes', title: `Open actions by priority, up to ${LANE_CARDS} each`,
    marks: PRIORITIES.flatMap((p) => open.filter((a) => a.priorityCode === p)
      .sort((a, b) => (a.dueDate ?? '9999').localeCompare(b.dueDate ?? '9999')).slice(0, LANE_CARDS)
      .map((a): Mark => ({
        id: a.actionId, label: a.title, lane: words(p), ...dated(a.dueDate),
        ...(a.isOverdue ? { state: 'bad' as const, stateText: 'Overdue' } : { state: 'neutral' as const, stateText: words(a.statusCode) }),
        href: `/work/actions/${a.actionId}`,
      }))),
  }
}

export function inboxLanes(inbox: Inbox): PictureData {
  const lanes = [['Needs me', inbox.needsMe], ['Waiting on others', inbox.waiting], ['Coming up', inbox.comingUp]] as const
  return {
    kind: 'swimlanes', title: `The inbox by lane, up to ${LANE_CARDS} each`,
    marks: lanes.flatMap(([lane, rows]) => rows.slice(0, LANE_CARDS).map((r, i): Mark => ({
      id: `${r.sourceCode}-${r.rowId ?? r.subjectId ?? i}-${lane}`, label: r.title, lane, ...dated(r.dueDate),
      detail: [r.reason], ...linked(r.route),
    }))),
  }
}

/** Actual outcome against the expected one, only when the action has both. */
export function outcomeGauge(a: ActionItem): PictureData {
  const { actualOutcomeAmount: actual, expectedOutcomeAmount: expected } = a
  return {
    kind: 'gauge', title: 'Actual outcome against expected', limitWord: 'expected',
    marks: isNumber(actual) && isNumber(expected)
      ? [{ id: 'outcome', label: 'Outcome', value: actual, valueText: formatValue(actual, 'CURRENCY'), target: expected, targetText: formatValue(expected, 'CURRENCY') }]
      : [],
  }
}

export function actionRiver(a: ActionItem): PictureData {
  const closed = a.completedAtUtc ? [{ id: 'closed', label: 'Closed', date: day(a.completedAtUtc), state: 'done' as const, stateText: words(a.statusCode) }] : []
  const due = a.dueDate ? [{ id: 'due', label: 'Due', date: day(a.dueDate), state: a.isOverdue ? ('bad' as const) : ('next' as const), stateText: a.isOverdue ? 'Overdue' : 'Due' }] : []
  const marks: Mark[] = [{ id: 'created', label: 'Created', date: day(a.createdAtUtc), state: 'done' as const, stateText: 'Created' }, ...due, ...closed].sort(byDate)
  return { kind: 'river', title: 'This action against its dates', marks: marks.length > 1 ? marks : [] }
}

export interface BlockerLike { blockerId: string; itemId: string; onId?: string; kind: string; onTitle?: string; onName?: string; note?: string; first: boolean }

/** What holds up what: each blocker leads to the thing it holds up. */
export function blockerFlow(blockers: readonly BlockerLike[], itemId: string): PictureData {
  return {
    kind: 'flowmap', title: 'What this is waiting on',
    marks: blockers.length === 0 ? [] : [
      ...blockers.map((b): Mark => ({
        id: b.blockerId, label: waitingOn(b), ...(b.first && blockers.length > 1 ? { state: 'bad' as const, stateText: 'Unstick this first' } : { state: 'watch' as const, stateText: 'Waiting' }),
        to: [b.itemId === itemId ? 'this' : blockers.find((o) => o.onId === b.itemId)?.blockerId ?? 'this'],
      })),
      { id: 'this', label: 'This item', state: 'current', stateText: 'Held up' },
    ],
  }
}

export function thresholdGauge(e: ExceptionDetail): PictureData {
  return {
    kind: 'gauge', title: 'Observed against threshold', limitWord: 'threshold',
    marks: isNumber(e.observedValue) && isNumber(e.thresholdValue)
      ? [{
          id: 'observed', label: e.ruleName ?? e.metricCode ?? e.title, value: e.observedValue, valueText: String(e.observedValue), target: e.thresholdValue, targetText: String(e.thresholdValue),
          ...(isNumber(e.estimatedExposure) ? { detail: [`Exposure ${formatValue(e.estimatedExposure, 'CURRENCY')}`] } : {}),
        }]
      : [],
  }
}

export function caseSteps(c: Pick<CaseDetail, 'stage'>): PictureData {
  const at = STAGES.findIndex((s) => s.code === c.stage)
  return {
    kind: 'steps', title: 'Where the case is',
    marks: at < 0 ? [] : STAGES.map((s, i): Mark => ({ id: s.code, label: s.label, state: i < at || c.stage === 'CLOSED' ? 'done' : i === at ? 'current' : 'later' })),
  }
}

export function caseRiver(c: Pick<CaseDetail, 'timeline'>): PictureData {
  const latest = [...c.timeline].sort((a, b) => a.atUtc.localeCompare(b.atUtc)).slice(-TIMELINE_DRAWN)
  return {
    kind: 'river', title: `The latest of the case, up to ${TIMELINE_DRAWN}`,
    marks: latest.length < 2 ? [] : latest.map((e, i): Mark => ({ id: `${e.atUtc}-${i}`, label: e.text, date: day(e.atUtc), stateText: timelineKind(e.kind), state: 'neutral', detail: [e.byName] })),
  }
}

export function approvalLanes(data: ApprovalInboxData, kindWord: (code: string) => string): PictureData {
  const oldest = [...data.items].sort((a, b) => a.requestedAtUtc.localeCompare(b.requestedAtUtc))
  return {
    kind: 'swimlanes', title: `Waiting for your decision, oldest first, up to ${LANE_CARDS} of each kind`,
    marks: [...new Set(oldest.map((i) => i.kindCode))].flatMap((k) => oldest.filter((i) => i.kindCode === k).slice(0, LANE_CARDS).map((i, n): Mark => ({
      id: `${k}-${n}`, label: i.title, lane: kindWord(k), date: day(i.requestedAtUtc), ...(i.ageDays ? { valueText: `${i.ageDays} days` } : {}),
      detail: [`Asked by ${i.requestedByName}`, ...(i.dueDate ? [`Due ${i.dueDate}`] : [])], ...linked(i.route),
    }))),
  }
}

type FieldCheck = FieldChecksData['recent'][number]
const found = (c: FieldCheck) => (c.findings.length > 0 ? { state: 'watch' as const, stateText: 'Needs attention' } : { state: 'good' as const, stateText: 'Nothing found' })

export function fieldCalendar(recent: readonly FieldCheck[]): PictureData {
  return {
    kind: 'calendar', title: 'Recent checks by day',
    marks: recent.map((c): Mark => ({ id: c.checkId, label: `${c.unitCode}: ${c.kindLabel}`, date: day(c.checkedOn), ...found(c), detail: [c.propertyName, c.byName], row: `field-${c.checkId}` })),
  }
}

/** One tile per unit and kind of check: the latest one. */
export function fieldTiles(recent: readonly FieldCheck[]): PictureData {
  const latest = new Map<string, FieldCheck>()
  for (const c of [...recent].sort((a, b) => b.checkedOn.localeCompare(a.checkedOn))) {
    const key = `${c.propertyName}|${c.unitCode}|${c.kindCode}`
    if (!latest.has(key)) latest.set(key, c)
  }
  return {
    kind: 'tiles', title: 'Latest recent check of each unit',
    marks: [...latest.values()].map((c): Mark => ({ id: c.checkId, label: `${c.unitCode}: ${c.kindLabel}`, group: c.propertyName, ...found(c), row: `field-${c.checkId}` })),
  }
}

export function horizonRail(h: Pick<Horizon, 'items' | 'asOf'>): PictureData {
  const soonest = [...h.items].sort((a, b) => a.date.localeCompare(b.date)).slice(0, RAIL_MARKS)
  return {
    kind: 'rail', title: `The next items, up to ${RAIL_MARKS}`, today: day(h.asOf),
    marks: soonest.map((i, n): Mark => ({
      id: `${i.route}-${n}`, label: i.label, date: day(i.date), stateText: words(i.readiness), state: 'next', projected: i.projected,
      detail: [i.dutyLabel, ...(i.propertyName ? [i.propertyName] : []), i.readinessRule], ...linked(i.route),
    })),
  }
}

export function placeRail(dates: PlacePage['dates']): PictureData {
  return { kind: 'rail', title: 'Coming up here', marks: dates.map((d, i): Mark => ({ id: `${d.route}-${i}`, label: d.title, date: day(d.date), ...linked(d.route) })) }
}

const INCIDENT_STATE: Readonly<Record<string, MarkState>> = { OPEN: 'current', STOOD_DOWN: 'watch' }

export function incidentsRiver(items: readonly IncidentSummary[]): PictureData {
  const latest = [...items].sort((a, b) => a.declaredAtUtc.localeCompare(b.declaredAtUtc)).slice(-TIMELINE_DRAWN)
  return {
    kind: 'river', title: `The latest incidents by when they were declared, up to ${TIMELINE_DRAWN}`,
    marks: latest.map((i): Mark => ({ id: i.id, label: i.title, date: day(i.declaredAtUtc), state: INCIDENT_STATE[i.state] ?? 'done', stateText: incidentState(i.state), detail: [i.reference], href: `/work/incidents/${i.id}` })),
  }
}

export function incidentLogRiver(log: IncidentDetail['log']): PictureData {
  const latest = [...log].sort((a, b) => a.atUtc.localeCompare(b.atUtc)).slice(-TIMELINE_DRAWN)
  return {
    kind: 'river', title: `The latest of the incident log, up to ${TIMELINE_DRAWN}`,
    marks: latest.length < 2 ? [] : latest.map((l, i): Mark => ({ id: `${l.atUtc}-${i}`, label: l.text, date: day(l.atUtc), detail: [l.by ?? 'Campus One'] })),
  }
}

export function checkGauge(check: IncidentDetail['check']): PictureData {
  return {
    kind: 'gauge', title: 'Check-ins received', limitWord: 'out of',
    marks: check.asked > 0 ? [{ id: 'check', label: 'Reachable and safe', value: check.answered, valueText: `${check.answered} answered`, target: check.asked, targetText: `${check.asked} asked` }] : [],
  }
}

export function cycleGauges(items: CycleList['items']): PictureData {
  return {
    kind: 'gauge', title: `Steps done by cycle, up to ${GAUGES_DRAWN}`, limitWord: 'out of',
    marks: items.filter((c) => c.total > 0).slice(0, GAUGES_DRAWN).map((c): Mark => ({
      id: c.id, label: `${c.label}, ${c.periodLabel}`, value: c.done, valueText: `${c.done} done`, target: c.total, targetText: `${c.total} steps`,
      ...(c.late > 0 ? { state: 'bad' as const, stateText: `${c.late} late` } : c.complete ? { state: 'done' as const, stateText: 'Complete' } : { state: 'current' as const, stateText: 'Running' }),
      href: `/work/cycles/${c.id}`,
    })),
  }
}

/** Late steps first, then those still open, up to the cap; drawn by due date. */
export function cycleRiver(board: Pick<CycleBoard, 'steps' | 'asOf'>): PictureData {
  const rank = (s: CycleBoard['steps'][number]) => (s.late ? 0 : s.state === 'DONE' ? 2 : 1)
  const picked = [...board.steps].sort((a, b) => rank(a) - rank(b) || a.dueDate.localeCompare(b.dueDate)).slice(0, STEPS_DRAWN)
  return {
    kind: 'river', title: `Steps by due date, late ones first, up to ${STEPS_DRAWN}`, today: day(board.asOf),
    marks: picked.sort((a, b) => a.dueDate.localeCompare(b.dueDate)).map((s): Mark => ({
      id: s.id, label: `${s.title}, ${s.propertyName ?? 'Company-wide'}`, date: day(s.dueDate),
      ...(s.late && s.expectedDate && s.expectedDate > s.dueDate ? { end: day(s.expectedDate) } : {}),
      state: s.late ? 'bad' : s.state === 'DONE' ? 'done' : s.state === 'OPEN' ? 'current' : 'later',
      stateText: s.late ? 'Late' : STEP_STATES[s.state]?.label ?? s.state,
      ...(s.late && s.holdsUp.length > 0 ? { detail: [`Holds up: ${s.holdsUp.join(', ')}`] } : {}),
      row: `cycle-step-${s.id}`,
    })),
  }
}

export function commentaryBars(places: readonly CommentaryPlace[]): PictureData {
  return {
    kind: 'bars', title: `Actual against budget, up to ${GAUGES_DRAWN}`, limitWord: 'budget',
    marks: places.flatMap((p) => p.slots.flatMap((s): Mark[] => (isNumber(s.actual) && isNumber(s.budget)
      ? [{
          id: `${p.placeId}-${s.subjectCode}`, label: `${p.name}: ${s.subjectLabel}`, value: s.actual, valueText: formatValue(s.actual, 'CURRENCY'), target: s.budget, targetText: `budget ${formatValue(s.budget, 'CURRENCY')}`,
          stateText: s.status ? BLOCK_STATES[s.status]?.label ?? s.status : s.required ? 'Needed' : 'Not written',
          row: `commentary-${p.placeId}-${s.subjectCode}`,
        }]
      : []))).slice(0, GAUGES_DRAWN),
  }
}

type DecisionSummary = { id: string; title: string; neededBy: string; late: boolean; status: string; deciderName: string }

export function decisionRail(items: readonly DecisionSummary[]): PictureData {
  const open = items.filter((d) => d.status === 'OPEN' || d.status === 'RETURNED').sort((a, b) => a.neededBy.localeCompare(b.neededBy)).slice(0, RAIL_MARKS)
  return {
    kind: 'rail', title: `Undecided requests by the date needed, up to ${RAIL_MARKS}`,
    marks: open.map((d): Mark => ({
      id: d.id, label: d.title, date: day(d.neededBy), state: d.late ? 'bad' : 'next', stateText: d.late ? 'Late' : STATUS_LABEL[d.status] ?? d.status,
      detail: [`${d.deciderName} decides`], href: `/work/decision-requests/${d.id}`,
    })),
  }
}

export function voteGauge(d: DecisionAskDetail): PictureData {
  return {
    kind: 'gauge', title: 'Votes received', limitWord: 'out of',
    marks: d.summary.isCommittee && d.views.length > 0
      ? [{ id: 'votes', label: 'Votes', value: d.votesIn, valueText: `${d.votesIn} in`, target: d.views.length, targetText: `${d.views.length} voters`, detail: [`${d.votesNeeded} needed`] }]
      : [],
  }
}

/** Actual against projected for the chosen option, once actuals are recorded. */
export function figureBars(d: DecisionAskDetail): PictureData {
  return {
    kind: 'bars', title: 'Actual against projected', limitWord: 'projected',
    marks: d.figures.flatMap((f): Mark[] => (f.option === d.chosenOption && isNumber(f.actual)
      ? [{ id: `figure-${f.figureNo}`, label: f.label, value: f.actual, valueText: formatValue(f.actual, f.unit), target: f.projected, targetText: `projected ${formatValue(f.projected, f.unit)}` }]
      : [])),
  }
}

export function replyRail(targets: readonly PublicationTarget[]): PictureData {
  return {
    kind: 'rail', title: `Replies due, up to ${RAIL_MARKS}`,
    marks: targets.filter((t) => t.replyDueUtc).sort((a, b) => a.replyDueUtc!.localeCompare(b.replyDueUtc!)).slice(0, RAIL_MARKS).map((t): Mark => ({
      id: `${t.kind}-${t.id}`, label: t.title, date: day(t.replyDueUtc!), state: t.late ? 'bad' : 'next', stateText: t.late ? 'Late' : 'Reply due', detail: [t.audienceName],
    })),
  }
}

export function exchangeTimeline(items: ExchangeData['items']): PictureData {
  return {
    kind: 'timeline', title: 'The exchange in order',
    marks: [...items].sort((a, b) => a.atUtc.localeCompare(b.atUtc)).slice(-TIMELINE_DRAWN).map((p, i): Mark => ({
      id: p.id ?? `${p.atUtc}-${i}`, label: p.title ?? p.text, date: day(p.atUtc), stateText: p.withdrawn ? 'Withdrawn' : p.fromStaff ? 'Sent' : 'Received', state: 'neutral', detail: [p.fromName],
    })),
  }
}

export function handoverLanes(packs: readonly HandoverSummary[]): PictureData {
  return {
    kind: 'swimlanes', title: `Handovers by state, up to ${LANE_CARDS} each`,
    marks: [...new Set(packs.map((p) => p.status))].flatMap((status) => packs.filter((p) => p.status === status).slice(0, LANE_CARDS).map((p): Mark => ({
      id: p.id, label: `${p.fromName} to ${p.toName}`, lane: words(status), date: day(p.createdAtUtc), detail: [p.propertyName, ...(p.dutyCode ? [words(p.dutyCode)] : [])],
    }))),
  }
}

export function reviewRail(notes: readonly KnowledgeNoteData[]): PictureData {
  return {
    kind: 'rail', title: `Answers by review date, up to ${RAIL_MARKS}`,
    marks: notes.filter((n) => !n.retired).sort((a, b) => a.reviewDate.localeCompare(b.reviewDate)).slice(0, RAIL_MARKS).map((n): Mark => ({
      id: n.id, label: n.title, date: day(n.reviewDate), state: n.reviewDue ? 'watch' : 'later', stateText: n.reviewDue ? 'Due for review' : 'Review by', detail: [n.ownerName],
    })),
  }
}

export function rollOutGauges(rows: readonly RollOutSummary[]): PictureData {
  return {
    kind: 'gauge', title: `Done by roll-out, up to ${GAUGES_DRAWN}`, limitWord: 'out of',
    marks: rows.filter((r) => r.total > 0).slice(0, GAUGES_DRAWN).map((r): Mark => ({
      id: r.id, label: r.title, value: r.done, valueText: `${r.done} done`, target: r.total, targetText: String(r.total),
      ...(r.blocked > 0 || r.late > 0 ? { state: 'bad' as const, stateText: 'Attention' } : {}), href: `/work/roll-outs/${r.id}`,
    })),
  }
}

export function rollOutTiles(rows: RollOutDetail['rows']): PictureData {
  return {
    kind: 'tiles', title: 'Properties by status',
    marks: rows.map((r): Mark => ({
      id: r.actionId, label: r.propertyName, group: words(r.statusCode),
      state: r.statusCode === 'COMPLETED' ? 'done' : r.statusCode === 'BLOCKED' || r.late ? 'bad' : 'current', stateText: r.late ? 'Late' : words(r.statusCode), href: `/work/actions/${r.actionId}`,
    })),
  }
}
