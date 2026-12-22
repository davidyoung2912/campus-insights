import type { DepositData, DepositLineData, MoveOutAuditData, MoveOutData } from '../../../shared/api/types'
import { money } from './daily'

/** Words and small rules for the move-out pages (Campus Living CL12). The server decides every amount, date and status. */

export interface DropOff { place: string; takes: string; when: string }

/** Fictional drop-off points, the same for every demonstration building. */
export const DROP_OFFS: readonly DropOff[] = [
  { place: 'Lobby donation bins', takes: 'Clean clothes, bedding and unopened food that keeps.', when: 'The last two weeks of the lease, during front desk hours.' },
  { place: 'Mail room shelf', takes: 'Small working appliances and kitchen things. Label anything that needs a part.', when: 'The last week of the lease.' },
  { place: 'Loading dock bulk bay', takes: 'Furniture and other large items that are yours, never the furniture that came with the room.', when: 'The last three days of the lease, 9 AM to 5 PM.' },
  { place: 'Trash room', takes: 'Bagged household trash and flattened boxes. No electronics or batteries.', when: 'Any time.' },
]

export const DEPOSIT_STATUS_LABELS: Readonly<Record<string, string>> = {
  CREATED: 'Waiting for you', DELIVERED: 'Waiting for you', SEEN: 'Waiting for you', ACKNOWLEDGED: 'You agreed', DISPUTED: 'You disputed it',
  DECLINED: 'You did not agree', EXPIRED: 'Not answered', WITHDRAWN: 'Withdrawn',
}

export const depositTone = (status: string): 'good' | 'warning' | 'neutral' => (status === 'ACKNOWLEDGED' ? 'good' : status === 'WITHDRAWN' ? 'neutral' : 'warning')

export const needsAnswer = (l: Pick<DepositLineData, 'status'>): boolean => ['CREATED', 'DELIVERED', 'SEEN'].includes(l.status)

export function auditLine(a: Pick<MoveOutAuditData, 'done' | 'total' | 'estimateOpen'>): string {
  const done = `${a.done} of ${a.total} done.`
  return a.estimateOpen > 0 ? `${done} What is left could cost about ${money(a.estimateOpen)} if it is not done.` : `${done} Nothing on this list is left.`
}

export function depositLine(d: Pick<DepositData, 'held' | 'agreed' | 'onHold' | 'toReturn'>, refunded: boolean): string {
  const held = d.onHold > 0 ? ` ${money(d.onHold)} is on hold until it is settled, and is not treated as agreed.` : ''
  return `${refunded ? 'Returned to you' : 'To be returned'}: ${money(d.toReturn)} of ${money(d.held)}.${held}`
}

/** What the demonstration button would do next, or null when there is nothing left to do. */
export function demoStepLabel(d: Pick<MoveOutData, 'keysReturned' | 'refunded' | 'bookings'>): string | null {
  if (d.refunded) return null
  if (d.keysReturned) return 'Return the deposit (demonstration)'
  return d.bookings.some((b) => b.kind === 'KEYS') ? 'Hand keys back (demonstration)' : null
}
