import type { DashboardData, Widget } from '../../../shared/api/types'

/**
 * The Home board (Phase 26 H4). A widget is named `page:key`: the composite dashboard that carries it and its key there. The role's list is the default; a person can add others the library
 * offers, hide the role's, remove their own, reorder and set half width. Nothing here calculates a figure.
 */
export type BoardLayout = {
  order: string[]
  /** Role widgets the person hid. */
  hidden: string[]
  /** Widgets the person added beyond the role's list. */
  added: string[]
  /** Widgets drawn half width on a wide screen. */
  half: string[]
}

export const EMPTY_LAYOUT: BoardLayout = { order: [], hidden: [], added: [], half: [] }
export const HOME_LAYOUT_CODE = 'HOME'

/** Used until the library answers; the server's values (untuned there) replace them. */
export const DEFAULT_LIMITS = { maxWidgets: 12, maxSourcePages: 3 }
export type BoardLimits = typeof DEFAULT_LIMITS

export const widgetCode = (page: string, key: string) => `${page}:${key}`
export const pageOf = (code: string) => code.slice(0, code.indexOf(':'))
export const keyOf = (code: string) => code.slice(code.indexOf(':') + 1)

const unique = (list: readonly string[]) => list.filter((x, i) => list.indexOf(x) === i)

/** Reads a stored layout defensively. A bare key (saved before widgets could come from other pages) belongs to the role's own page. */
export function parseLayout(raw: unknown, homePage: string): BoardLayout {
  if (!raw || typeof raw !== 'object') return EMPTY_LAYOUT
  const r = raw as Record<string, unknown>
  const list = (v: unknown): string[] => (Array.isArray(v) ? unique(v.filter((x): x is string => typeof x === 'string' && x !== '').map((x) => (x.includes(':') ? x : widgetCode(homePage, x)))) : [])
  return { order: list(r.order), hidden: list(r.hidden), added: list(r.added), half: list(r.half) }
}

/** Every widget on the board, hidden ones included, in the person's order. An added widget the library no longer offers them is left out. */
export function orderedCodes(role: readonly string[], layout: BoardLayout, library: ReadonlySet<string>): string[] {
  const offered = unique([...role, ...layout.added.filter((c) => library.has(c))])
  const placed = layout.order.filter((c) => offered.includes(c))
  return [...placed, ...offered.filter((c) => !placed.includes(c))]
}

export const visibleCodes = (all: readonly string[], layout: BoardLayout): string[] => all.filter((c) => !layout.hidden.includes(c))

/** The pages to read, the role's own first. It counts even with all its widgets hidden: it is the page Home is built on. */
export const sourcesOf = (homePage: string, shown: readonly string[]): string[] => unique([homePage, ...shown.map(pageOf)])

/** Why a widget cannot be put on the board, or null when it can. */
export function whyNot(code: string, homePage: string, shown: readonly string[], limits: BoardLimits): string | null {
  if (shown.length >= limits.maxWidgets) return `Home holds ${limits.maxWidgets} widgets. Hide or remove one first.`
  const sources = sourcesOf(homePage, shown)
  if (!sources.includes(pageOf(code)) && sources.length >= limits.maxSourcePages) return `Home draws on ${limits.maxSourcePages} pages at most. Remove a widget from another page first.`
  return null
}

/** Moves one widget a step earlier or later in the full list; the ends stay put. */
export function moveWidget(all: readonly string[], layout: BoardLayout, code: string, delta: -1 | 1): BoardLayout {
  const i = all.indexOf(code)
  const j = i + delta
  const order = [...all]
  if (i >= 0 && j >= 0 && j < order.length) [order[i], order[j]] = [order[j] as string, order[i] as string]
  return { ...layout, order }
}

/** Shows or hides one of the role's widgets. The last visible widget cannot be hidden, so Home is never empty. */
export function setWidgetVisible(all: readonly string[], layout: BoardLayout, code: string, visible: boolean): BoardLayout {
  const hidden = new Set(layout.hidden)
  if (visible) hidden.delete(code)
  else if (visibleCodes(all, layout).some((c) => c !== code)) hidden.add(code)
  return { ...layout, order: [...all], hidden: [...hidden] }
}

export const addWidget = (all: readonly string[], layout: BoardLayout, code: string): BoardLayout =>
  all.includes(code) ? layout : { ...layout, order: [...all, code], added: unique([...layout.added, code]), hidden: layout.hidden.filter((c) => c !== code) }

/** Takes an added widget off the board. The last visible widget stays. */
export function removeWidget(all: readonly string[], layout: BoardLayout, code: string): BoardLayout {
  if (!visibleCodes(all, layout).some((c) => c !== code)) return layout
  const without = (list: readonly string[]) => list.filter((c) => c !== code)
  return { order: without(all), hidden: without(layout.hidden), added: without(layout.added), half: without(layout.half) }
}

export const setHalf = (layout: BoardLayout, code: string, half: boolean): BoardLayout =>
  ({ ...layout, half: half ? unique([...layout.half, code]) : layout.half.filter((c) => c !== code) })

/** These pages send their headline cards outside the widget list; the board draws them as one more widget. */
const HEADLINE: Readonly<Record<string, string>> = { regional: 'Regional scorecard', leasing: 'Leasing scorecard', property: 'Property scorecard' }

export function widgetFrom(page: string, key: string, dashboard: DashboardData): Widget | undefined {
  if (key === `${page}-kpis` && HEADLINE[page] && dashboard.kpis.length > 0) return { key, widgetType: 'KPI_STRIP', title: HEADLINE[page], kpis: dashboard.kpis }
  return dashboard.widgets.find((w) => w.key === key)
}
