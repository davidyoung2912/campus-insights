import type { ConnectAgreementData, ConnectObligationData } from '../api/types'

/**
 * Campus Connect obligations (CON4): framework-free words and checks. Whether an obligation is complete, when it is due and who may submit are the server's decisions
 * (ConnectObligationRules.cs); this only says the result plainly and keeps the form's own checks in step with the server's so a mistake is caught before it is sent.
 */

export const REFERENCE_MIN = 3
export const REFERENCE_MAX = 40
export const TITLE_MAX = 120
export const NOTE_MAX = 200

const permits = (a: Pick<ConnectAgreementData, 'inForce' | 'entitlements'>, action: string) =>
  a.inForce && a.entitlements.some((e) => e.productCode === 'OBLIGATIONS' && e.actionCodes.includes(action))

/** Whether an agreement lets the person open the register (the server decides again when it is asked). */
export const canSeeObligations = (a: Pick<ConnectAgreementData, 'inForce' | 'entitlements'>): boolean => permits(a, 'VIEW')

/** A reference code names a document held elsewhere: letters, digits, dots, dashes and underscores. Never a link. Null when it is fine. */
export function referenceProblem(code: string): string | null {
  const t = code.trim()
  if (!t) return 'Give the reference code of the document.'
  if (t.length < REFERENCE_MIN || t.length > REFERENCE_MAX) return `The reference code must be ${REFERENCE_MIN} to ${REFERENCE_MAX} characters.`
  return /^[A-Za-z0-9][A-Za-z0-9._-]*$/.test(t) ? null : 'A reference code uses letters, numbers, dots, dashes and underscores only. It is a code, not a link.'
}

export function titleProblem(title: string): string | null {
  const t = title.trim()
  if (!t) return 'Give it a title.'
  return t.length > TITLE_MAX ? `The title can be at most ${TITLE_MAX} characters.` : null
}

/** A note is optional, at most 200 characters, with no email address or link. */
export function noteProblem(note: string): string | null {
  const t = note.trim()
  if (!t) return null
  if (t.length > NOTE_MAX) return `The note can be at most ${NOTE_MAX} characters.`
  return /@|:\/\/|www\./i.test(t) ? 'Leave out email addresses and links. Use a reference code for a document.' : null
}

export type Tone = 'good' | 'watch' | 'bad' | 'neutral'

export const timingTone = (timing: ConnectObligationData['timing']): Tone =>
  timing === 'DONE' ? 'good' : timing === 'OVERDUE' ? 'bad' : timing === 'DUE_SOON' ? 'watch' : 'neutral'

/** The one-line summary at the head of the register. */
export function countsText(c: { total: number; complete: number; overdue: number; dueSoon: number; waitingForReview: number; openRecords: number }): string {
  if (c.total === 0) return 'The agreement lists no obligations.'
  const parts = [`${c.complete} of ${c.total} complete`]
  if (c.overdue > 0) parts.push(`${c.overdue} overdue`)
  if (c.dueSoon > 0) parts.push(`${c.dueSoon} due soon`)
  if (c.waitingForReview > 0) parts.push(`${c.waitingForReview} evidence waiting for review`)
  if (c.openRecords > 0) parts.push(`${c.openRecords} open ${c.openRecords === 1 ? 'record' : 'records'}`)
  return parts.join(', ') + '.'
}

export const RETURN_REASONS = [
  { value: 'NOT_READABLE', label: 'The reference could not be read' },
  { value: 'WRONG_ITEM', label: 'It is not the item the obligation asks for' },
  { value: 'INCOMPLETE', label: 'It does not cover everything the obligation asks for' },
  { value: 'OUT_OF_DATE', label: 'It is out of date' },
] as const

export const RECORD_KINDS = [
  { value: 'MINUTES', label: 'Minutes' },
  { value: 'DECISION', label: 'Decision' },
  { value: 'REMEDIATION', label: 'Remediation step' },
] as const

export const RECORD_OWNERS = [
  { value: 'CAMPUS', label: 'Campus' },
  { value: 'PARTNER', label: 'Partner' },
] as const
