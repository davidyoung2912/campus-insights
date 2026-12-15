import type { ConnectAgreementData } from '../api/types'

/**
 * Campus Connect evidence room (CON6): framework-free words and checks. The server decides who may see the room, comment or reply (ConnectRoomRules.cs, ConnectRules.cs); this only
 * checks a note before it is sent and says the result plainly.
 */

export const COMMENT_MAX = 200

const permits = (a: Pick<ConnectAgreementData, 'inForce' | 'entitlements'>, action: string) =>
  a.inForce && a.entitlements.some((e) => e.productCode === 'EVIDENCE_ROOM' && e.actionCodes.includes(action))

/** Whether an agreement lets the person open the evidence room (the server decides again when it is asked). */
export const canSeeRoom = (a: Pick<ConnectAgreementData, 'inForce' | 'entitlements'>): boolean => permits(a, 'VIEW')

/** A note problem in plain words, or null. Mirrors the server's rule: required, at most 200 characters, no address or link. */
export function noteProblem(note: string): string | null {
  const t = note.trim()
  if (!t) return 'Write a short note.'
  if (t.length > COMMENT_MAX) return `Keep it to ${COMMENT_MAX} characters or fewer.`
  if (t.includes('@') || t.includes('://') || t.toLowerCase().includes('www.')) return 'Leave out email addresses and links. Use a reference code for a document.'
  return null
}

/** One line on how many comments are waiting for a reply. */
export const waitingText = (n: number): string => (n === 0 ? 'No comments are waiting for a reply.' : n === 1 ? '1 comment is waiting for a reply.' : `${n} comments are waiting for a reply.`)

/** The access trail's counts as a sentence for staff. */
export const trailText = (opens: number, comments: number, days: number): string =>
  `In the last ${days} days the room was opened ${opens} time${opens === 1 ? '' : 's'} and ${comments} comment${comments === 1 ? ' was' : 's were'} added.`
