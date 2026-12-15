import type { HouseholdAgreementData } from '../../../shared/api/types'

/**
 * Framework-free helpers for the household pages (Campus Living CL10). The server decides who is shown, who has confirmed and whose turn a chore is; these turn its answers into words
 * and mirror its text limits so a form can say what is wrong before it is sent. The server repeats every check.
 */

export const INTRO_MAX = 120
export const INTERESTS_MAX = 4

/** Mirrors the server: plain words only, no web or email address. */
export function introProblem(text: string): string | null {
  const t = text.trim()
  if (t.length > INTRO_MAX) return `Keep your intro to ${INTRO_MAX} characters.`
  if (t && (/[@]/.test(t) || /http|www\./i.test(t))) return 'Use plain words only: no web or email addresses.'
  return null
}

/** Adds or removes an interest, never holding more than the limit. */
export function toggleInterest(current: readonly string[], code: string): string[] {
  if (current.includes(code)) return current.filter((c) => c !== code)
  return current.length >= INTERESTS_MAX ? [...current] : [...current, code]
}

export const AGREEMENT_LABELS: Readonly<Record<string, string>> = { NONE: 'Not agreed yet', WAITING: 'Waiting for everyone', IN_FORCE: 'Agreed by everyone' }
export const AGREEMENT_TONES: Readonly<Record<string, 'good' | 'watch' | 'neutral'>> = { NONE: 'neutral', WAITING: 'watch', IN_FORCE: 'good' }

/** One plain sentence about where the agreement stands, from the server's own people list. */
export function agreementLine(a: Pick<HouseholdAgreementData, 'status' | 'version' | 'people'>): string {
  if (a.status === 'NONE' || a.version == null) return 'Your household has not written an agreement yet.'
  const waiting = a.people.filter((p) => !p.confirmed).map((p) => (p.isMe ? 'you' : p.name))
  if (a.status === 'IN_FORCE') return `Version ${a.version} is agreed by everyone.`
  return `Version ${a.version} is waiting for ${waiting.join(' and ')}.`
}

/** The chore line: whose turn and whether it is done. */
export function choreLine(assignee: string, mine: boolean, done: boolean): string {
  if (done) return mine ? 'You did this one.' : `${assignee} did this one.`
  return mine ? 'Your turn this week.' : `${assignee}'s turn this week.`
}

/** How many roommates have not shared, in words. */
export function notSharedLine(n: number): string {
  if (n === 0) return ''
  return n === 1 ? '1 roommate has not shared yet.' : `${n} roommates have not shared yet.`
}
