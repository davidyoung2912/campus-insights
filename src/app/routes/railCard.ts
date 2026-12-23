/** Pure rules for the card under the left rail: the date and scope on screen, and the pages a person pinned and visited lately (docs/left-rail-card-plan.md, L1 and L2). */
import { formatDate } from '../../shared/widgets/logic/format'

export interface RailEntry { key: string; title: string; path: string }
export interface RailMemory { pins: readonly RailEntry[]; recent: readonly RailEntry[] }
export interface RailRow extends RailEntry { pinned: boolean }

export const MAX_RAIL_PINS = 3
/** Rows the card shows, pins included. */
export const RAIL_ROWS = 5
/** Kept beyond what is shown, so pinned and current pages can be left out and the list stays full. */
export const RECENT_KEPT = 8

export const EMPTY_RAIL: RailMemory = { pins: [], recent: [] }

export const railStorageKey = (userId: string, persona: string): string => `rail-card:${userId}:${persona}`

/** The card's first line, from whichever of the as-of date and the scope in words is known. */
export function railScopeLine(today: string | undefined, scope: string | undefined): string | null {
  return [today ? `As of ${formatDate(today)}` : undefined, scope].filter(Boolean).join(' · ') || null
}

const isEntry = (v: unknown): v is RailEntry => {
  const e = v as Partial<Record<keyof RailEntry, unknown>> | null
  return !!e && typeof e === 'object' && typeof e.key === 'string' && typeof e.title === 'string' && typeof e.path === 'string' && e.path.startsWith('/') && !e.path.startsWith('//')
}

const entries = (v: unknown, max: number): RailEntry[] =>
  Array.isArray(v) ? v.filter(isEntry).filter((e, i, all) => all.findIndex((o) => o.key === e.key) === i).slice(0, max) : []

/** The saved memory, tolerating anything stored. */
export function parseRailMemory(raw: string | null): RailMemory {
  if (!raw) return EMPTY_RAIL
  try {
    const value = JSON.parse(raw) as { pins?: unknown; recent?: unknown } | null
    return { pins: entries(value?.pins, MAX_RAIL_PINS), recent: entries(value?.recent, RECENT_KEPT) }
  } catch {
    return EMPTY_RAIL
  }
}

const same = (a: RailEntry | undefined, b: RailEntry): boolean => !!a && a.key === b.key && a.title === b.title && a.path === b.path

/** Puts the page first among the recent ones and refreshes its pin. Returns the same object when nothing changes. */
export function withRailVisit(memory: RailMemory, entry: RailEntry): RailMemory {
  const pin = memory.pins.find((p) => p.key === entry.key)
  if (same(memory.recent[0], entry) && (!pin || same(pin, entry))) return memory
  return {
    pins: memory.pins.map((p) => (p.key === entry.key ? entry : p)),
    recent: [entry, ...memory.recent.filter((r) => r.key !== entry.key)].slice(0, RECENT_KEPT),
  }
}

export const isRailPinned = (memory: RailMemory, key: string): boolean => memory.pins.some((p) => p.key === key)

export function toggleRailPin(memory: RailMemory, entry: RailEntry): RailMemory {
  if (isRailPinned(memory, entry.key)) return { ...memory, pins: memory.pins.filter((p) => p.key !== entry.key) }
  return memory.pins.length >= MAX_RAIL_PINS ? memory : { ...memory, pins: [...memory.pins, entry] }
}

/** Pins in the order they were made, then recent pages other than the current one. Only pages in the person's catalogue are shown. */
export function railRows(memory: RailMemory, currentKey: string | null, allowed: ReadonlySet<string>): RailRow[] {
  const pins = memory.pins.filter((p) => allowed.has(p.key)).map((p) => ({ ...p, pinned: true }))
  const recent = memory.recent
    .filter((r) => r.key !== currentKey && allowed.has(r.key) && !isRailPinned(memory, r.key))
    .map((r) => ({ ...r, pinned: false }))
  return [...pins, ...recent].slice(0, RAIL_ROWS)
}
