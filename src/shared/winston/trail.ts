import { useSyncExternalStore } from 'react'

/**
 * The activity trail (docs/winston-context-plan.md, W2): the last few pages, and the section last in view on each, that the person visited. In memory only: never stored, sent only with a
 * question, shown to the person, cleared on sign-out. Entries are codes plus the words shown on screen; only the codes are sent, and the server checks them against its own lists.
 * Framework-free apart from the hook at the bottom.
 */
export interface TrailEntry { pageCode: string; sectionId?: string; label: string }
export interface TrailContextEntry { pageCode: string; sectionId?: string }

/** Starting values, untuned: pages remembered (one more than is sent, for the page the person is on) and pages sent. The server keeps the same five. */
export const TRAIL_SENT = 5
const CAPACITY = TRAIL_SENT + 1

/** The trail after arriving on a page. Arriving again where the person already is changes nothing. */
export function withVisit(entries: readonly TrailEntry[], pageCode: string, label: string): readonly TrailEntry[] {
  if (entries.at(-1)?.pageCode === pageCode) return entries
  return [...entries, { pageCode, label }].slice(-CAPACITY)
}

/** The trail after a section comes into view on the page the person is on; a section of some other page is ignored. */
export function withSection(entries: readonly TrailEntry[], pageCode: string, sectionId: string | null, label: string): readonly TrailEntry[] {
  const last = entries.at(-1)
  if (!last || last.pageCode !== pageCode || (last.sectionId ?? null) === sectionId) return entries
  const next: TrailEntry = { pageCode, label, ...(sectionId ? { sectionId } : {}) }
  return [...entries.slice(0, -1), next]
}

/** The pages before the one the person is on, oldest first, at most five. */
export function before(entries: readonly TrailEntry[], currentPageCode: string): readonly TrailEntry[] {
  const earlier = entries.at(-1)?.pageCode === currentPageCode ? entries.slice(0, -1) : entries
  return earlier.slice(-TRAIL_SENT)
}

/** The codes to send; undefined when there is nothing to say. */
export const trailContext = (entries: readonly TrailEntry[]): TrailContextEntry[] | undefined =>
  entries.length ? entries.map((e) => ({ pageCode: e.pageCode, ...(e.sectionId ? { sectionId: e.sectionId } : {}) })) : undefined

/** The words shown under the question box: "Receivables › Aging, Collections". */
export const describeTrail = (entries: readonly TrailEntry[]): string | null => entries.length ? entries.map((e) => e.label).join(', ') : null

let current: readonly TrailEntry[] = []
const listeners = new Set<() => void>()
const set = (next: readonly TrailEntry[]) => { if (next !== current) { current = next; listeners.forEach((l) => l()) } }

export const visitPage = (pageCode: string, label: string): void => set(withVisit(current, pageCode, label))
export const seeSection = (pageCode: string, sectionId: string | null, label: string): void => set(withSection(current, pageCode, sectionId, label))
export const clearTrail = (): void => set(current.length ? [] : current)

export const getTrail = (): readonly TrailEntry[] => current
const subscribe = (l: () => void) => { listeners.add(l); return () => { listeners.delete(l) } }
export const useTrail = (): readonly TrailEntry[] => useSyncExternalStore(subscribe, getTrail, () => [])
