import type { ReviewAction, ReviewActionRequest, ReviewList, ReviewListRow } from '../../../shared/api/types'
import { sameLabel } from '../../../shared/widgets/logic/chartLink'

/** Rows shown in a list before the person asks for the rest. */
export const FIRST_ROWS = 6

/** What a form starts with: nothing, except a choice that has only one answer (the one property in scope, say). */
export function startValues(action: ReviewAction): Record<string, string> {
  return Object.fromEntries(action.fields.map((f) => [f.key, f.type === 'CHOICE' && f.options?.length === 1 ? f.options[0]!.value : '']))
}

/** True while a required field is still empty. The server checks the values themselves. */
export function incomplete(action: ReviewAction, values: Readonly<Record<string, string>>): boolean {
  return action.fields.some((f) => f.required && !values[f.key]?.trim())
}

/** The request for one action: the page's property filter, the row if there is one, and only the inputs that were filled in. */
export function actionRequest(propertyId: string | undefined, rowRef: string | undefined, values: Readonly<Record<string, string>>): ReviewActionRequest {
  const filled = Object.fromEntries(Object.entries(values).filter(([, v]) => v.trim() !== '').map(([k, v]) => [k, v.trim()]))
  return { propertyId, rowRef, values: filled }
}

/** The work lists a person can narrow a review to. The server says which rows are in each. */
export const QUEUES = [
  { code: 'MINE', label: 'Mine' },
  { code: 'APPROVAL', label: 'Waiting for approval' },
  { code: 'DUE_WEEK', label: 'Due this week' },
  { code: 'NOTHING_OPEN', label: 'Nothing open' },
] as const

const inQueue = (row: ReviewListRow, queue: string | null): boolean => queue === null || (row.queues ?? []).includes(queue)

/** Only the queues with at least one row, each with how many. */
export function queueCounts(lists: readonly ReviewList[]) {
  return QUEUES.map((q) => ({ ...q, count: lists.reduce((n, l) => n + l.rows.filter((r) => inQueue(r, q.code)).length, 0) })).filter((q) => q.count > 0)
}

/** Whether a row is about what was picked on a chart: one of its cells names it. */
export const rowNames = (row: ReviewListRow, label: string): boolean => Object.values(row.cells).some((v) => typeof v === 'string' && sameLabel(v, label))

/** A list's rows narrowed to a queue and, where this list has rows naming it, to what was picked on a chart. */
export function shownRows(list: ReviewList, queue: string | null, label: string | null): { rows: ReviewListRow[]; byLabel: boolean } {
  const queued = list.rows.filter((r) => inQueue(r, queue))
  const named = label === null ? [] : queued.filter((r) => rowNames(r, label))
  return named.length > 0 ? { rows: named, byLabel: true } : { rows: queued, byLabel: false }
}

/** The chart categories that some row names, for choosing without a pointer. */
export function pickable(lists: readonly ReviewList[], labels: readonly string[]): string[] {
  const rows = lists.flatMap((l) => l.rows)
  return [...new Set(labels)].filter((label) => rows.some((r) => rowNames(r, label))).toSorted((a, b) => a.localeCompare(b))
}

/** The actions that can be applied to every selected row at once: each row offers it and the server allows it in bulk. */
export function bulkActions(rows: readonly ReviewListRow[], selected: ReadonlySet<string>): ReviewAction[] {
  const [first, ...rest] = rows.filter((r) => selected.has(r.rowRef))
  return (first?.actions ?? []).filter((a) => a.bulk && rest.every((r) => r.actions.some((b) => b.actionCode === a.actionCode)))
}

export const canSelect = (row: ReviewListRow): boolean => row.actions.some((a) => a.bulk)
