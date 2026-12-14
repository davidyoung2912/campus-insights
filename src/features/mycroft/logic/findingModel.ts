import type { MycroftFindingDetail } from '../../../shared/api/types'

/** The words for a history reason code (the server's fixed codes). An unknown code is shown plainly rather than hidden. */
const REASONS: Readonly<Record<string, string>> = {
  BREACH_DETECTED: 'Mycroft found the condition',
  BREACH_RETURNED: 'The condition came back',
  SEVERITY_RAISED: 'It got worse',
  SEVERITY_LOWERED: 'It eased',
  RECONFIRMED: 'Checked again and still there',
  CLEAR_OBSERVED: 'A clear reading; checking it stays clear',
  RECOVERED: 'It stayed clear long enough: recovered',
  TRUST_QUALIFIED: 'Raised on data that is not current',
  TRUST_RESTORED: 'The data is current again',
  TRUST_SUPPRESSED: 'Held back: the data cannot support it',
  ACKNOWLEDGED_BY_PERSON: 'Acknowledged by a person',
  ASSIGNED_BY_PERSON: 'Handed to a colleague',
  BASELINE: 'There when Mycroft was switched on',
}
export const reasonText = (code: string): string => REASONS[code] ?? code.replaceAll('_', ' ').toLowerCase().replace(/^./, (c) => c.toUpperCase())

type Evidence = MycroftFindingDetail['evidence'][number]

const UNIT_WORD: Readonly<Record<string, string>> = { DAYS: 'days', COUNT: '', PERCENT: '%', RATIO: '', USD: 'USD' }

/** A reading with its unit, as a person says it: "5 days", "92.5 %". No value is shown as a dash, never as zero. */
export function readingText(value: number | null | undefined, unit: string): string {
  if (value === null || value === undefined) return '-'
  const shown = Number.isInteger(value) ? String(value) : String(Math.round(value * 100) / 100)
  const word = UNIT_WORD[unit] ?? unit.toLowerCase()
  return word ? `${shown} ${word}` : shown
}

/** The line under an evidence row: how current it is, in the server's words, and any limit it states. */
export function evidenceNote(e: Pick<Evidence, 'freshness' | 'completeness' | 'limitation'>): string {
  const parts = [e.freshness && e.freshness !== 'CURRENT' ? `Data ${e.freshness.toLowerCase()}` : '', e.completeness && e.completeness !== 'COMPLETE' ? `${e.completeness.toLowerCase()} data` : '', e.limitation ?? ''].filter(Boolean)
  return parts.join('. ')
}

/** When the finding recovered, from its history (newest first), or null while it is live. */
export const recoveredAt = (d: Pick<MycroftFindingDetail, 'finding' | 'history'>): string | null =>
  d.finding.state === 'RECOVERED' ? (d.history.find((h) => h.toState === 'RECOVERED')?.occurredAtUtc ?? null) : null

/** The sentence under the title: who has it, in one line. */
export function standing(d: Pick<MycroftFindingDetail, 'you'>): string {
  const cls = d.you.audienceClass
  const role = cls === 'OWNER' ? 'You own this finding.' : cls === 'ACTION' ? 'You are asked to act on this finding.' : cls === 'ESCALATE' ? 'This reached you because it was escalated.' : 'You are being kept informed.'
  return d.you.acknowledged ? `${role} You have acknowledged it.` : role
}

/** Whether Acknowledge still means something: not yet done by this person, and the finding is still live. */
export const canAcknowledge = (d: Pick<MycroftFindingDetail, 'finding' | 'you'>): boolean => !d.you.acknowledged && !['RECOVERED', 'RESOLVED', 'BASELINED'].includes(d.finding.state)

/** The question the Ask Winston button on the finding page sends. */
export const FINDING_QUESTION = 'What is this finding, and what is the evidence?'

/** The title an "Open as action" draft starts with: short, and about the finding in the person's words. */
export const actionDraftTitle = (title: string): string => `Follow up: ${title}`.slice(0, 200)

export const COMMENT_MAX = 500
export const textProblem = (text: string, required: boolean): string | null => {
  const t = text.trim()
  if (t === '') return required ? 'Write something first.' : null
  return t.length > COMMENT_MAX ? `Keep it to ${COMMENT_MAX} characters.` : null
}
