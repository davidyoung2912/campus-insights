import type { MycroftChartMarker, Recommendation, RecommendedStep } from '../../api/types'
import { formatDate } from './format'
import { roleWords } from './recommendation'

/**
 * The shared insight card (Phase 27 C9, design section 2.2), framework-free. Every chart that offers next steps answers the same nine questions in the same order, whatever the measure:
 * what was seen, how much it matters, what supports it, how sure we are of any explanation, what to do next, who owns it, what will be re-measured, what limits it and where it stands.
 * It only arranges what the server sent and what Mycroft recorded; it calculates nothing and never adds a cause, a promise or a judgement of good and bad.
 */
export type CardKey = 'observation' | 'significance' | 'evidence' | 'interpretation' | 'nextStep' | 'ownership' | 'expectedOutcome' | 'caveats' | 'actionState'

export const CARD_LABELS: Readonly<Record<CardKey, string>> = {
  observation: 'Observation',
  significance: 'Significance',
  evidence: 'Evidence',
  interpretation: 'Interpretation',
  nextStep: 'Next step',
  ownership: 'Ownership',
  expectedOutcome: 'Expected outcome',
  caveats: 'Confidence and caveats',
  actionState: 'Action state',
}

/** The order the card always reads in. */
export const CARD_ORDER: readonly CardKey[] = ['observation', 'significance', 'evidence', 'interpretation', 'nextStep', 'ownership', 'expectedOutcome', 'caveats', 'actionState']

/** Fact only, indicated by a measured relationship, a possible explanation to check, or unknown. A confirmed cause is never offered: nothing here can establish one. */
export type Interpretation = 'OBSERVED' | 'INDICATED' | 'POSSIBLE' | 'UNKNOWN'
export type MonitorState = 'OPEN' | 'RECOVERED' | 'NONE' | 'NOT_MONITORED'

export interface CardRow { key: CardKey; label: string; text: string; tone?: 'attention' | 'good' | 'quiet' }

export interface InsightCard {
  rows: CardRow[]
  interpretation: Interpretation
  monitor: MonitorState
  /** At most three steps, as the server ordered them. */
  steps: readonly RecommendedStep[]
}

const UNIT_WORDS: Record<string, string> = { POINTS: 'points', BEDS: 'beds', COUNT: '', CURRENCY: '', PERCENT: 'points' }

/** The size of the gap as the server measured it, with its unit and without a verdict. */
export function significanceText(type: string, value: number | null | undefined, unit: string): string {
  if (value === null || value === undefined || !Number.isFinite(value)) return 'There is no comparison to measure against, so no size is given. That is unknown, not zero.'
  const words = UNIT_WORDS[unit] ?? unit.toLowerCase()
  const n = Math.abs(value) >= 100 ? Math.round(value).toLocaleString('en-US') : (Math.round(value * 10) / 10).toString()
  const signed = value > 0 ? `+${n}` : n
  const what = type === 'COMPARISON_GAP' ? 'Gap against the comparison on screen' : type.toLowerCase().replaceAll('_', ' ')
  return `${what[0].toUpperCase()}${what.slice(1)}: ${signed}${words ? ` ${words}` : ''}. The sign shows direction; whether it is good or bad depends on the measure.`
}

export function interpretationOf(r: Pick<Recommendation, 'status' | 'evidence' | 'hypotheses'>): Interpretation {
  if (r.status === 'NEEDS_DATA') return 'UNKNOWN'
  if (r.hypotheses.length > 0) return 'POSSIBLE'
  if (r.evidence.some((e) => e.label === 'INDICATED')) return 'INDICATED'
  return 'OBSERVED'
}

const INTERPRETATION_TEXT: Record<Interpretation, string> = {
  OBSERVED: 'Observed fact. The data does not say why.',
  INDICATED: 'A measured relationship is indicated. It is not proof of cause.',
  POSSIBLE: 'Possible explanations to check, none confirmed. The cause is not established.',
  UNKNOWN: 'Unknown. The figures do not give a comparison to act on.',
}
export const interpretationText = (i: Interpretation): string => INTERPRETATION_TEXT[i]

/** Where Mycroft's record of this measure stands, from the marks the person is allowed to see. Newest mark decides; a measure no monitor watches says so. */
export function monitorState(monitored: boolean, marks: readonly Pick<MycroftChartMarker, 'kind' | 'atUtc'>[] | null | undefined): MonitorState {
  if (!monitored) return 'NOT_MONITORED'
  if (!marks || marks.length === 0) return 'NONE'
  const latest = [...marks].sort((a, b) => b.atUtc.localeCompare(a.atUtc) || (a.kind === 'RECOVERED' ? -1 : 1))[0]
  return latest.kind === 'OPENED' ? 'OPEN' : 'RECOVERED'
}

const MONITOR_TEXT: Record<MonitorState, string> = {
  OPEN: 'A Mycroft finding on this measure is open.',
  RECOVERED: 'The latest Mycroft finding on this measure has recovered.',
  NONE: 'Mycroft watches this measure. No finding you hear about is recorded.',
  NOT_MONITORED: 'No Mycroft monitor watches this measure.',
}

export function buildInsightCard(rec: Recommendation, marks: readonly MycroftChartMarker[] | null | undefined, monitored: boolean): InsightCard {
  const steps = rec.steps.slice(0, 3)
  const first = steps[0]
  const known = rec.evidence.filter((e) => e.label === 'KNOWN').length
  const indicated = rec.evidence.filter((e) => e.label === 'INDICATED').length
  const interpretation = interpretationOf(rec)
  const monitor = monitorState(monitored, marks)
  const text: Record<CardKey, string> = {
    observation: `${rec.observation} As of ${formatDate(rec.asOfDate)}.`,
    significance: significanceText(rec.significanceType, rec.significanceValue, rec.significanceUnit),
    evidence: rec.evidence.length === 0 ? 'No evidence lines: the figures did not support any.' : `${rec.evidence.length} lines (${known} known${indicated > 0 ? `, ${indicated} indicated` : ''}), each labelled below.`,
    interpretation: interpretationText(interpretation),
    nextStep: first ? `${first.title}. ${first.stepText}` : 'No step is offered, because there is no comparison to act on.',
    ownership: first ? `${roleWords(first.ownerRoleCode)} (a role, not a named person; whoever drafts the action can assign one).` : 'No owner, because no step is offered.',
    expectedOutcome: rec.expectedOutcome
      ? rec.expectedOutcome
      : first ? `No improvement is estimated. ${first.expectedMetricCode} is re-measured by ${formatDate(first.dueDate)}. ${first.dueReason}` : 'No improvement is estimated.',
    caveats: rec.limitations.length > 0 ? rec.limitations.join(' ') : 'No further caveats were recorded.',
    actionState: `${MONITOR_TEXT[monitor]} Action: not started. Drafting one is yours to review and save.`,
  }
  const tone = (k: CardKey): CardRow['tone'] => (k === 'actionState' ? (monitor === 'OPEN' ? 'attention' : monitor === 'RECOVERED' ? 'good' : 'quiet') : undefined)
  return { rows: CARD_ORDER.map((key) => ({ key, label: CARD_LABELS[key], text: text[key], tone: tone(key) })), interpretation, monitor, steps }
}
