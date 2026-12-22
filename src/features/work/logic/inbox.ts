import type { Inbox, InboxRow } from '../../../shared/api/types'

/** The inbox's presentation rules, framework-free. The server decides the lane, the order, the reason and which actions a row has. */
export type LaneKey = 'me' | 'waiting' | 'coming' | 'info' | 'snoozed'

export const LANES: readonly { key: LaneKey; label: string; field: keyof Inbox; empty: string }[] = [
  { key: 'me', label: 'Needs me', field: 'needsMe', empty: 'Nothing needs you.' },
  { key: 'waiting', label: 'Waiting on others', field: 'waiting', empty: 'You are not waiting on anyone.' },
  { key: 'coming', label: 'Coming up', field: 'comingUp', empty: 'Nothing is coming up.' },
  { key: 'info', label: 'For information', field: 'info', empty: 'No unread updates.' },
  { key: 'snoozed', label: 'Snoozed', field: 'snoozed', empty: 'Nothing is snoozed.' },
]

export const laneFrom = (value: string | null): LaneKey => LANES.find((l) => l.key === value)?.key ?? 'me'

/** One action as a button. `key` says which call the screen makes; `open` goes to the record. */
export type RowActionKey = 'acknowledge' | 'acknowledgeFinding' | 'acceptDuty' | 'finishDuty' | 'returnDuty' | 'answer' | 'acceptHandoff' | 'returnHandoff' | 'returnException' | 'handOff' | 'snooze' | 'unsnooze' | 'remind' | 'read' | 'open'
export interface RowAction { key: RowActionKey; label: string }

export function rowActions(row: InboxRow): RowAction[] {
  const out: RowAction[] = []
  for (const code of row.actions) {
    switch (code) {
      case 'ACKNOWLEDGE': out.push(row.sourceCode === 'DUTY_FOR_ME' ? { key: 'acceptDuty', label: 'Accept' } : { key: row.sourceCode === 'FINDING_FOR_ME' ? 'acknowledgeFinding' : 'acknowledge', label: 'Acknowledge' }); break
      case 'DONE': out.push({ key: 'finishDuty', label: 'Done' }); break
      case 'ANSWER': out.push({ key: 'answer', label: 'Answer' }); break
      case 'APPROVE': out.push({ key: 'acceptHandoff', label: 'Accept' }); break
      case 'RETURN': out.push(row.sourceCode === 'DUTY_FOR_ME' ? { key: 'returnDuty', label: 'Return' } : row.sourceCode === 'HANDOFF_FOR_ME' ? { key: 'returnHandoff', label: 'Return' } : { key: 'returnException', label: 'Not mine' }); break
      case 'HAND_OFF': out.push({ key: 'handOff', label: 'Hand off' }); break
      case 'SNOOZE': out.push({ key: 'snooze', label: 'Snooze' }); break
      case 'UNSNOOZE': out.push({ key: 'unsnooze', label: 'Wake' }); break
      case 'REMIND': out.push({ key: 'remind', label: 'Remind' }); break
      case 'MARK_READ': out.push({ key: 'read', label: 'Mark read' }); break
      case 'OPEN': out.push({ key: 'open', label: 'Open' }); break
    }
  }
  return out
}

export { inAppRoute } from '../../../shared/handoffs/handoff'

export const rowKey = (row: InboxRow): string => `${row.sourceCode}:${row.rowId ?? row.subjectId ?? row.title}:${row.sinceUtc}`

/** The most notices one request marks read; the server refuses more. */
export const MAX_READ = 100
export const unreadIds = (rows: readonly InboxRow[]): string[] => rows.flatMap((r) => r.notificationIds).slice(0, MAX_READ)

export const SNOOZE_CHOICES: readonly { value: string; label: string; days: number }[] = [
  { value: '1', label: 'Until tomorrow', days: 1 },
  { value: '3', label: 'For three days', days: 3 },
  { value: '7', label: 'For a week', days: 7 },
]

/** The moment a snooze ends, counted from now; an unknown choice is one day. */
export const snoozeUntil = (choice: string, nowMs: number): string =>
  new Date(nowMs + (SNOOZE_CHOICES.find((c) => c.value === choice)?.days ?? 1) * 86_400_000).toISOString()
