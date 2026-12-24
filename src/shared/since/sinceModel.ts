import type { SinceData, SinceItem } from '../api/types'

export interface SinceGroup { key: string; title: string; items: SinceItem[] }

/** The groups worth showing, in the order a person acts on them. An empty group is left out. */
export const sinceGroups = (d: SinceData): SinceGroup[] =>
  [
    { key: 'yours', title: 'Now yours', items: d.nowYours },
    { key: 'moved', title: 'New exceptions', items: d.moved },
    { key: 'decided', title: 'Decided', items: d.decided },
  ].filter((g) => g.items.length > 0)

/** The same groups as one short line of counts, or null when there is nothing new. */
export function sinceLine(d: SinceData): string | null {
  const parts = [
    d.nowYours.length > 0 ? `${d.nowYours.length} now yours` : null,
    d.moved.length > 0 ? `${d.moved.length} new exception${d.moved.length === 1 ? '' : 's'}` : null,
    d.decided.length > 0 ? `${d.decided.length} decided` : null,
  ].filter(Boolean)
  return parts.length > 0 ? parts.join(', ') : null
}

/** Where the last visit is remembered. One time per person on this device. */
export const lastVisitKey = (userId: string): string => `last-visit:${userId}`

/** Coming back within this many minutes is the same visit, so moving around the app does not empty the card. Untuned. */
export const SAME_VISIT_MINUTES = 30

export interface Visit { since?: string; seen: string }

export function nextVisit(stored: string | null, nowIso: string): Visit {
  let last: Partial<Visit> = {}
  try { last = stored ? (JSON.parse(stored) as Partial<Visit>) : {} } catch { /* a damaged value is treated as a first visit */ }
  if (typeof last.seen !== 'string' || Number.isNaN(Date.parse(last.seen))) return { seen: nowIso }
  const newVisit = Date.parse(nowIso) - Date.parse(last.seen) > SAME_VISIT_MINUTES * 60_000
  return { since: newVisit ? last.seen : last.since, seen: nowIso }
}
