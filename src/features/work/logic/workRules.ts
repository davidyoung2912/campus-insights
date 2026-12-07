import type { ActionItem, ActionStatus, ExceptionStatus } from '../../../shared/api/types'

/**
 * Display rules for the Work tab. The server owns the lifecycle and every permission (`Lifecycle.cs`, `ActionService`); these tables only decide
 * which buttons to offer, so a person is not shown a move the server would refuse. A refused move still comes back as an error and is shown.
 */

const ACTION_MOVES: Readonly<Record<ActionStatus, readonly ActionStatus[]>> = {
  OPEN: ['IN_PROGRESS', 'BLOCKED', 'COMPLETED', 'CANCELLED'],
  IN_PROGRESS: ['OPEN', 'BLOCKED', 'COMPLETED', 'CANCELLED'],
  BLOCKED: ['OPEN', 'IN_PROGRESS', 'CANCELLED'],
  COMPLETED: ['OPEN'],
  CANCELLED: ['OPEN'],
}

const EXCEPTION_MOVES: Readonly<Record<ExceptionStatus, readonly ExceptionStatus[]>> = {
  OPEN: ['IN_PROGRESS', 'RESOLVED', 'DISMISSED'],
  IN_PROGRESS: ['OPEN', 'RESOLVED', 'DISMISSED'],
  RESOLVED: ['OPEN'],
  DISMISSED: ['OPEN'],
}

export const nextActionStatuses = (from: string): readonly ActionStatus[] => ACTION_MOVES[from as ActionStatus] ?? []
export const nextExceptionStatuses = (from: string): readonly ExceptionStatus[] => EXCEPTION_MOVES[from as ExceptionStatus] ?? []

const VERBS: Readonly<Record<string, string>> = {
  OPEN: 'Reopen',
  IN_PROGRESS: 'Start work',
  BLOCKED: 'Mark blocked',
  COMPLETED: 'Complete',
  CANCELLED: 'Cancel action',
  RESOLVED: 'Resolve',
  DISMISSED: 'Dismiss',
}
/** The button words for a move. "Reopen" only when coming back from a closed state; otherwise "Move to open". */
export function moveLabel(from: string, to: string): string {
  if (to === 'OPEN' && !['RESOLVED', 'DISMISSED', 'COMPLETED', 'CANCELLED'].includes(from)) return 'Move back to open'
  return VERBS[to] ?? words(to)
}

/** The kinds of exception a person can raise by hand. Mirrors `Lifecycle.ExceptionTypes` in the API, which is the authority. */
export const EXCEPTION_TYPES = ['LEASING_PACE', 'FINANCIAL_VARIANCE', 'RENEWAL', 'UNIT_TURN', 'UTILITY_ANOMALY', 'DATA_QUALITY', 'OTHER'] as const

export const words = (code: string): string => code.replaceAll('_', ' ').toLowerCase().replace(/^./, (c) => c.toUpperCase())

export const isClosedAction = (status: string): boolean => status === 'COMPLETED' || status === 'CANCELLED'

export type ActionViewKey = 'mine' | 'property' | 'overdue' | 'blocked' | 'done'

export interface ActionView {
  key: ActionViewKey
  label: string
  /** Asks the server for only the caller's own actions. */
  assignedToMe: boolean
}

export const ACTION_VIEWS: readonly ActionView[] = [
  { key: 'mine', label: 'Assigned to me', assignedToMe: true },
  { key: 'property', label: 'All in my scope', assignedToMe: false },
  { key: 'overdue', label: 'Overdue', assignedToMe: false },
  { key: 'blocked', label: 'Blocked', assignedToMe: false },
  { key: 'done', label: 'Recently completed', assignedToMe: false },
]

export const actionViewFrom = (value: string | null): ActionView => ACTION_VIEWS.find((v) => v.key === value) ?? ACTION_VIEWS[0]

const PRIORITY_ORDER: Readonly<Record<string, number>> = { CRITICAL: 0, HIGH: 1, MEDIUM: 2, LOW: 3 }

/** The rows of one view: open work for "mine" and "all", closed work only for "done"; overdue first, then priority, then earliest due date. */
export function applyActionView(view: ActionViewKey, items: readonly ActionItem[]): ActionItem[] {
  const keep = items.filter((a) => {
    switch (view) {
      case 'overdue': return a.isOverdue === true
      case 'blocked': return a.statusCode === 'BLOCKED'
      case 'done': return a.statusCode === 'COMPLETED'
      default: return !isClosedAction(a.statusCode)
    }
  })
  if (view === 'done') return keep.sort((a, b) => (b.completedAtUtc ?? '').localeCompare(a.completedAtUtc ?? ''))
  return keep.sort((a, b) =>
    Number(b.isOverdue === true) - Number(a.isOverdue === true) ||
    (PRIORITY_ORDER[a.priorityCode] ?? 9) - (PRIORITY_ORDER[b.priorityCode] ?? 9) ||
    (a.dueDate ?? '9999-12-31').localeCompare(b.dueDate ?? '9999-12-31'))
}

/** True when a due date is a real calendar date no earlier than today (`today` as `YYYY-MM-DD`). Empty is allowed: no due date. */
export function isValidDueDate(value: string, today: string): boolean {
  if (value === '') return true
  if (!/^\d{4}-\d{2}-\d{2}$/.test(value)) return false
  const d = new Date(`${value}T00:00:00Z`)
  return !Number.isNaN(d.getTime()) && d.toISOString().startsWith(value) && value >= today
}

export const COMMENT_MAX = 2000

/** An optional amount a person typed: blank means none, a finite number is the value, anything else is not valid. The server checks the range. */
export function parseAmount(text: string): { ok: true; value: number | undefined } | { ok: false } {
  const t = text.trim().replaceAll(',', '')
  if (t === '') return { ok: true, value: undefined }
  if (!/^-?\d+(\.\d{1,4})?$/.test(t)) return { ok: false }
  return { ok: true, value: Number(t) }
}

/** An initiative code is 1 to 60 letters, digits, hyphens or underscores. Blank is allowed (no initiative). */
export const isInitiativeCode = (text: string): boolean => text.trim() === '' || /^[A-Za-z0-9_-]{1,60}$/.test(text.trim())

const GUID = /^[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}$/i
/** Only a GUID may appear in a record address. */
export const isGuid = (s: string | undefined): s is string => !!s && GUID.test(s)
