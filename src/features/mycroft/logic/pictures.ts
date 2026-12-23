/** The pictures of Mycroft and Winston administration (docs/visual-pages-plan.md, VI7). Each says only what its response said. */
import type { MycroftDeliveryCount, MycroftFindingDetail, MycroftOverview, MycroftRuleDetail, MycroftSource, MycroftActivityItem, MycroftActivitySummary, WinstonOutcomeRow } from '../../../shared/api/types'
import { dayText, type Mark, type MarkState, type PictureData } from '../../../shared/visual/logic/model'
import { channelLabel, deliveryStatus } from './consoleModel'
import { readingText } from './findingModel'
import { activityKindLabel, agentView, findingStateView, outcomeText, ruleStateText, severityView, sourceStateView, workerView, type Tone } from './mycroftModel'

/** The most marks each picture draws. Starting values, untuned. */
export const SOURCE_BARS = 12
export const HISTORY_DRAWN = 8
export const ACTIVITY_DRAWN = 12
export const EVIDENCE_GAUGES = 4
export const OUTCOME_BARS = 10
export const DEPENDENCIES_DRAWN = 6

const STATE: Readonly<Record<Tone, MarkState>> = { good: 'good', watch: 'watch', bad: 'bad', info: 'neutral', neutral: 'neutral' }
const toned = (v: { label: string; tone: Tone }) => ({ state: STATE[v.tone], stateText: v.label })

/** A moment as the local day and time, the same clock the page's own text uses. */
function moment(iso: string): { date: string; time: string } {
  const d = new Date(iso)
  const two = (n: number) => String(n).padStart(2, '0')
  return { date: `${d.getFullYear()}-${two(d.getMonth() + 1)}-${two(d.getDate())}`, time: d.toLocaleTimeString('en-US', { timeStyle: 'short' }) }
}

/** Captured changes go to the events waiting, which the workers take up. No order among workers is claimed. */
export function overviewMap(o: MycroftOverview): PictureData {
  const workers = o.workers.map((w) => ({ id: `worker-${w.workerCode}`, label: w.stageCode, ...toned(workerView(w.stateCode)), valueText: workerView(w.stateCode).label, detail: [`Runs: ${w.tickCount}`] }))
  return {
    kind: 'flowmap', title: 'From capture to the workers',
    marks: workers.length === 0 ? [] : [
      { id: 'capture', label: 'Capture', ...toned(agentView(o.capture.agentState)), valueText: `${o.capture.pendingChanges} to be read`, to: ['waiting'] },
      { id: 'waiting', label: 'Events', valueText: `${o.eventsAwaiting} to be processed`, to: workers.map((w) => w.id), detail: [`Set aside: ${o.quarantined}`] },
      ...workers,
    ],
  }
}

/** Events accepted from each source, the busiest first, by the server's count. */
export function sourceBars(sources: readonly MycroftSource[]): PictureData {
  return {
    kind: 'bars', title: 'Accepted events by source',
    marks: [...sources].sort((a, b) => b.eventCount - a.eventCount).filter((s) => s.eventCount > 0).slice(0, SOURCE_BARS).map((s) => ({
      id: s.sourceCode, label: s.sourceCode, value: s.eventCount, valueText: String(s.eventCount), ...toned(sourceStateView(s.stateCode)), detail: [s.tableName],
    })),
  }
}

/** Every finding by severity and state, with the server's count for each pair. */
export function findingTerrain(rows: MycroftActivitySummary['findings']): PictureData {
  return {
    kind: 'terrain', title: 'All findings by severity and state',
    marks: rows.filter((r) => r.count > 0).map((r) => {
      const state = findingStateView(r.stateCode).label
      const severity = severityView(r.severityCode).label
      return { id: `${r.severityCode}-${r.stateCode}`, label: `${severity}, ${state}`, group: state, lane: severity, value: r.count, valueText: String(r.count) }
    }),
  }
}

/** A finding's changes of state, oldest first. One change alone draws nothing (the timeline needs two). */
export function findingTimeline(history: readonly { toState: string; occurredAtUtc: string }[]): PictureData {
  const entries = [...history].sort((a, b) => a.occurredAtUtc.localeCompare(b.occurredAtUtc)).slice(-HISTORY_DRAWN)
  return {
    kind: 'timeline', title: 'How the finding changed',
    marks: entries.map((h, i) => ({ id: String(i), label: findingStateView(h.toState).label, ...moment(h.occurredAtUtc), state: STATE[findingStateView(h.toState).tone], stateText: '' })),
  }
}

/** Each reading that has a limit, against that limit. No judgement of which side is good. */
export function evidenceGauges(evidence: MycroftFindingDetail['evidence']): PictureData {
  const marks: Mark[] = evidence.flatMap((e) => (e.actual != null && e.threshold != null && e.actual >= 0 && e.threshold >= 0
    ? [{ id: String(e.sequence), label: e.period ? `${e.label}, ${e.period}` : e.label, value: e.actual, valueText: readingText(e.actual, e.unit), target: e.threshold, targetText: readingText(e.threshold, e.unit) }]
    : []))
  return { kind: 'gauge', title: 'Readings against their limits', marks: marks.slice(0, EVIDENCE_GAUGES) }
}

/** The newest things Mycroft did, in time order. */
export function activityTimeline(items: readonly MycroftActivityItem[]): PictureData {
  return {
    kind: 'timeline', title: 'The latest activity',
    marks: items.slice(0, ACTIVITY_DRAWN).reverse().map((i, n) => ({
      id: String(n), label: i.title, ...moment(i.atUtc), valueText: activityKindLabel(i.kind),
      ...(i.severityCode ? toned(severityView(i.severityCode)) : {}), ...(i.detail ? { detail: [i.detail] } : {}),
    })),
  }
}

/** What can change the monitor's answer, the monitor, and its latest check. */
export function ruleMap(d: MycroftRuleDetail): PictureData {
  const sources = [...new Set(d.dependencies.map((x) => x.sourceCode))].slice(0, DEPENDENCIES_DRAWN)
  const run = d.recentRuns[0]
  const state = ruleStateText(d.rule)
  return {
    kind: 'flowmap', title: 'What the monitor reads and finds',
    marks: sources.length === 0 ? [] : [
      ...sources.map((s) => ({ id: `source-${s}`, label: s, valueText: 'Source', to: ['monitor'] })),
      { id: 'monitor', label: d.rule.ruleCode, state: STATE[state.tone], stateText: state.text, valueText: state.text, ...(run ? { to: ['check'] } : {}), detail: [d.rule.ruleName] },
      ...(run ? [{ id: 'check', label: 'Latest check', valueText: outcomeText(run.outcomeCode), detail: [dayText(moment(run.completedAtUtc).date)] }] : []),
    ],
  }
}

export function ruleStateBars(rows: MycroftRuleDetail['findingsByState']): PictureData {
  return {
    kind: 'bars', title: 'Findings by state',
    marks: rows.map((r) => ({ id: r.stateCode, label: findingStateView(r.stateCode).label, value: r.total, valueText: String(r.total), state: STATE[findingStateView(r.stateCode).tone], stateText: '' })),
  }
}

/** The server's count for each channel and state. */
export function deliveryBars(counts: readonly MycroftDeliveryCount[]): PictureData {
  return {
    kind: 'bars', title: 'Sent, by channel and state',
    marks: counts.map((c) => ({
      id: `${c.channelCode}-${c.statusCode}`, label: `${channelLabel(c.channelCode)}, ${deliveryStatus(c.statusCode).label.toLowerCase()}`, value: c.total, valueText: String(c.total),
      state: STATE[deliveryStatus(c.statusCode).tone], stateText: '',
    })),
  }
}

/** What people did with prepared steps, one bar for each step and outcome as the server counted it. */
export function outcomeBars(rows: readonly WinstonOutcomeRow[]): PictureData {
  return {
    kind: 'bars', title: 'What people did with prepared steps',
    marks: [...rows].sort((a, b) => b.total - a.total).slice(0, OUTCOME_BARS).map((r) => ({
      id: `${r.kindCode}-${r.outcomeCode}`, label: `${r.title}, ${r.outcomeCode.toLowerCase()}`, value: r.total, valueText: String(r.total),
    })),
  }
}
