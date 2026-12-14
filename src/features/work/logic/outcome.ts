import type { ActionOutcome } from '../../../shared/api/types'

/**
 * Outcome verification on an action (Phase 27 C6), framework-free. The verdict is about the measure, never about the action or the person, and it never says why: a recovery is not credit and
 * a worse gap is not blame. The server decides the verdict; this module only words it.
 */
export const VERDICT_WORDS: Record<string, string> = {
  RECOVERED: 'Recovered',
  IMPROVING: 'Improving',
  NO_CHANGE: 'No change',
  WORSE: 'Worse',
  UNKNOWN: 'Not measurable',
}

export type VerdictTone = 'good' | 'neutral' | 'bad'
export const verdictTone = (code: string | null | undefined): VerdictTone => (code === 'RECOVERED' || code === 'IMPROVING' ? 'good' : code === 'WORSE' ? 'bad' : 'neutral')
export const verdictWord = (code: string | null | undefined): string => (code ? (VERDICT_WORDS[code] ?? code) : 'Waiting for the observation date')

export const FEEDBACK_REASONS: readonly { code: string; label: string }[] = [
  { code: 'HELPFUL', label: 'It helped' },
  { code: 'ALREADY_KNEW', label: 'I already knew this' },
  { code: 'NOT_RELEVANT', label: 'Not relevant here' },
  { code: 'WRONG_STEP', label: 'The step was wrong' },
  { code: 'TOO_VAGUE', label: 'Too vague to act on' },
  { code: 'OTHER', label: 'Something else' },
]

export const reasonWord = (code: string | null | undefined): string => FEEDBACK_REASONS.find((r) => r.code === code)?.label ?? ''

/** A gap in percentage points as words, with its sign in the word: "3.0 points behind last year" or "0.4 points ahead of last year". */
export function gapWords(points: number): string {
  const n = Math.abs(points).toFixed(1)
  if (Math.abs(points) < 0.05) return 'level with last year'
  return `${n} points ${points < 0 ? 'behind' : 'ahead of'} last year`
}

export const canGiveFeedback = (o: Pick<ActionOutcome, 'verdictCode' | 'feedbackReasonCode'>): boolean => !!o.verdictCode && !o.feedbackReasonCode

/** One line saying where the watch stands. */
export function watchLine(o: Pick<ActionOutcome, 'baselineValue' | 'baselineDate' | 'observeOnDate' | 'verdictCode' | 'verdictText'>): string {
  if (o.verdictCode && o.verdictText) return o.verdictText
  return `When this action was drafted on ${o.baselineDate}, leasing pace was ${gapWords(o.baselineValue)}. It is re-measured on ${o.observeOnDate}.`
}
