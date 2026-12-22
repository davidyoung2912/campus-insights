import type { ExceptionOwnership } from '../../../shared/api/types'

/** The server enforces the same limit (ResponsibilityRules.MinReasonLength). */
export const reasonOk = (reason: string): boolean => reason.trim().length >= 5 && reason.trim().length <= 300

const HOW: Readonly<Record<string, string>> = { ROUTED: 'Routed to', TAKEN: 'Taken by', REASSIGNED: 'Reassigned to', RETURNED: 'Passed on to', ESCALATED: 'No answer in time, so passed to' }

export function ownerHistoryText(h: ExceptionOwnership['history'][number]): string {
  const line = `${h.assignedAtUtc.slice(0, 10)}: ${HOW[h.sourceCode] ?? 'Assigned to'} ${h.ownerName}`
  if (h.endCode !== 'NOT_MINE') return line
  return `${line}, who said it was not theirs${h.reason ? `: ${h.reason}` : ''}`
}
