/**
 * The resident's own arrangement of Home (framework-free): the order of the blocks under the phase card, which are hidden, and up to four pinned pages. Kept on this
 * device only, so it holds page addresses and block names, never anything from the resident's record. The phase card is always first and is not listed; Needs you can be
 * moved but never hidden, so nothing that waits on the resident can be put out of sight.
 */

export const HOME_LAYOUT_KEY = 'campus-living:home'
export const MAX_PINS = 4

export const HOME_BLOCKS = [
  { id: 'needs', label: 'Needs you', canHide: false },
  { id: 'pins', label: 'Pinned pages', canHide: true },
  { id: 'university', label: 'From your university', canHide: true },
  { id: 'phase', label: 'In this phase', canHide: true },
] as const

export type HomeBlockId = (typeof HOME_BLOCKS)[number]['id']

export interface HomeLayout {
  order: readonly HomeBlockId[]
  hidden: readonly HomeBlockId[]
  pins: readonly string[]
}

const IDS = HOME_BLOCKS.map((b) => b.id)
const isBlock = (v: unknown): v is HomeBlockId => (IDS as readonly unknown[]).includes(v)
const canHide = (id: HomeBlockId) => HOME_BLOCKS.some((b) => b.id === id && b.canHide)
const strings = (v: unknown): string[] => (Array.isArray(v) ? [...new Set(v.filter((x): x is string => typeof x === 'string'))] : [])

export const DEFAULT_LAYOUT: HomeLayout = { order: IDS, hidden: [], pins: [] }

/** A stored arrangement, tolerant of anything: unknown names are dropped and a block that is not named keeps its usual place at the end. */
export function parseLayout(raw: string | null): HomeLayout {
  let v: Partial<Record<keyof HomeLayout, unknown>> | null = null
  try { v = raw ? (JSON.parse(raw) as Partial<Record<keyof HomeLayout, unknown>>) : null } catch { v = null }
  const order = strings(v?.order).filter(isBlock)
  return {
    order: [...order, ...IDS.filter((id) => !order.includes(id))],
    hidden: strings(v?.hidden).filter(isBlock).filter(canHide),
    pins: strings(v?.pins).filter((p) => p.startsWith('/living/')).slice(0, MAX_PINS),
  }
}

/** Moves a block one place up (-1) or down (1); at either end nothing changes. */
export function moveBlock(layout: HomeLayout, id: HomeBlockId, by: -1 | 1): HomeLayout {
  const from = layout.order.indexOf(id)
  const to = from + by
  if (from < 0 || to < 0 || to >= layout.order.length) return layout
  const order = [...layout.order]
  order[from] = order[to]!
  order[to] = id
  return { ...layout, order }
}

export function toggleHidden(layout: HomeLayout, id: HomeBlockId): HomeLayout {
  if (!canHide(id)) return layout
  return { ...layout, hidden: layout.hidden.includes(id) ? layout.hidden.filter((h) => h !== id) : [...layout.hidden, id] }
}

/** Pins or unpins a page. A fifth pin is refused (the layout comes back unchanged). */
export function togglePagePin(layout: HomeLayout, route: string): HomeLayout {
  if (layout.pins.includes(route)) return { ...layout, pins: layout.pins.filter((p) => p !== route) }
  return layout.pins.length >= MAX_PINS ? layout : { ...layout, pins: [...layout.pins, route] }
}
