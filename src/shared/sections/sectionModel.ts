/**
 * Page sections: headed groups on a long page, each collapsible and (with the others) re-orderable. Framework-free. A person's choices are kept in `/me/preferences`
 * under one name, `ui.sections`, as `{ [page]: { order, collapsed } }`: the section ids only. Nothing here calculates a figure.
 */
export type SectionIconName = 'overview' | 'pace' | 'funnel' | 'occupancy' | 'compare' | 'renewals' | 'scenarios' | 'variance' | 'properties' | 'receivables' | 'forecast' | 'watchlist' | 'investment' | 'backlog' | 'channels' | 'vendors' | 'expenses' | 'more'
  | 'datasets' | 'quality' | 'rules' | 'demo' | 'notices' | 'ownership' | 'definitions' | 'integrations' | 'scorecard' | 'access' | 'requests' | 'views' | 'reports' | 'approvals' | 'lifecycle' | 'parties' | 'targets' | 'records' | 'baseline' | 'versions' | 'accuracy' | 'notes' | 'meaning' | 'queue' | 'balances' | 'movement' | 'equipment' | 'rates' | 'work'

/** One section of a page's plan: which widgets (by key) belong in it. A section with no widgets is kept only when the screen supplies an extra block under its id. */
export interface SectionPlan { id: string; title: string; icon: SectionIconName; keys: readonly string[]; /** Show how many rows or items this widget holds beside the section's name. */ badge?: { key: string; noun: string; attention?: boolean } }

export interface PlannedSection { id: string; title: string; icon: SectionIconName; keys: string[]; extra: boolean; badge?: { key: string; noun: string; attention?: boolean } }

export const SECTIONS_KEY = 'ui.sections'
/** Starting values, untuned: how many pages' choices are kept, and how many sections one page may name. */
export const MAX_PAGES = 40
export const MAX_SECTIONS = 12

export interface SectionPrefs { order: string[]; collapsed: string[] }
/** Takes every saved section choice off the preferences (Settings, Reset page sections); everything else is sent back as it was. */
export function withoutSectionPrefs(preferences: Readonly<Record<string, unknown>>): Record<string, unknown> {
  const { [SECTIONS_KEY]: _dropped, ...rest } = preferences
  return rest
}

/** The key a page's choices are saved under: the page, plus a scope (one property, say) when each scope remembers its own. */
export const pageKey = (page: string, scope?: string) => (scope ? `${page}@${scope}` : page)

/** The id of a section's element, and so its link: `#sect-finance-variance`. */
export const sectionAnchor = (page: string, id: string) => `sect-${page}-${id}`

/** The section a link fragment names, if it is one of this page's. */
export function sectionFromHash(hash: string, page: string, ids: readonly string[]): string | undefined {
  const prefix = `#sect-${page}-`
  return hash.startsWith(prefix) ? ids.find((id) => id === hash.slice(prefix.length)) : undefined
}

/** True when the person has changed anything on this page from the default (so Reset has something to do). */
export const isCustomised = (prefs: SectionPrefs) => prefs.order.length > 0 || prefs.collapsed.length > 0

/** A small figure beside a section's name in the jump bar: a count, with the word that says what it counts, and whether it needs a look. */
export interface SectionBadge { count: number; noun: string; attention?: boolean }

export const NO_PREFS: SectionPrefs = { order: [], collapsed: [] }

/** A headline strip, briefing or basis line belongs with the first section ("overview") whatever its exact key. */
const isHeadline = (key: string) => /-(kpis|basis|briefing)$/.test(key)

/**
 * Sorts a page's widgets (in the server's priority order) and supplied extras into the plan's sections. A widget the plan does not name goes to a closing "More" section, so nothing is
 * lost when the server adds one. Sections with nothing to show are dropped.
 */
export function groupSections(plan: readonly SectionPlan[], widgetKeys: readonly string[], extraIds: readonly string[] = []): PlannedSection[] {
  const named = new Set(plan.flatMap((s) => s.keys))
  const first = plan[0]?.id === 'overview' ? 'overview' : null
  const owns = (s: SectionPlan, k: string) => s.keys.includes(k) || (s.id === first && !named.has(k) && isHeadline(k))
  const sections: PlannedSection[] = plan.map((s) => ({ id: s.id, title: s.title, icon: s.icon, keys: widgetKeys.filter((k) => owns(s, k)), extra: extraIds.includes(s.id), ...(s.badge ? { badge: s.badge } : {}) }))
  const placed = new Set(sections.flatMap((s) => s.keys))
  const rest = widgetKeys.filter((k) => !placed.has(k))
  if (rest.length > 0) sections.push({ id: 'more', title: 'More', icon: 'more', keys: rest, extra: false })
  return sections.filter((s) => s.keys.length > 0 || s.extra)
}

const strings = (v: unknown): string[] => (Array.isArray(v) ? v.filter((x): x is string => typeof x === 'string').slice(0, MAX_SECTIONS) : [])

/** Reads the saved choices for one page defensively; anything unexpected reads as "no choices". */
export function readSectionPrefs(preferences: Readonly<Record<string, unknown>> | undefined, page: string): SectionPrefs {
  const all = preferences?.[SECTIONS_KEY]
  const mine = all && typeof all === 'object' ? (all as Record<string, unknown>)[page] : undefined
  if (!mine || typeof mine !== 'object') return NO_PREFS
  const m = mine as Record<string, unknown>
  return { order: strings(m.order), collapsed: strings(m.collapsed) }
}

/** The whole preference set with one page's choices replaced; every other preference, and every other page, is sent back as it was. The oldest pages go first past the limit. */
export function withSectionPrefs(preferences: Readonly<Record<string, unknown>>, page: string, prefs: SectionPrefs): Record<string, unknown> {
  const current = preferences[SECTIONS_KEY]
  const all = current && typeof current === 'object' ? { ...(current as Record<string, unknown>) } : {}
  delete all[page]
  const kept = Object.entries(all).slice(-(MAX_PAGES - 1))
  const empty = prefs.order.length === 0 && prefs.collapsed.length === 0
  return { ...preferences, [SECTIONS_KEY]: Object.fromEntries(empty ? kept : [...kept, [page, { order: prefs.order.slice(0, MAX_SECTIONS), collapsed: prefs.collapsed.slice(0, MAX_SECTIONS) }]]) }
}

/** The page's section ids in the person's order. Ids they have not placed (a new section) follow in the default order; ids no longer on the page are ignored. */
export function arrange(ids: readonly string[], order: readonly string[]): string[] {
  const placed = order.filter((id, i) => ids.includes(id) && order.indexOf(id) === i)
  return [...placed, ...ids.filter((id) => !placed.includes(id))]
}

/** Moves one section a step earlier or later; the ends stay put. Returns the whole order, so it is saved complete. */
export function moveSection(ids: readonly string[], order: readonly string[], id: string, delta: -1 | 1): string[] {
  const all = arrange(ids, order)
  const i = all.indexOf(id)
  const j = i + delta
  if (i < 0 || j < 0 || j >= all.length) return all
  const next = [...all]
  ;[next[i], next[j]] = [next[j] as string, next[i] as string]
  return next
}

export const isDefaultOrder = (ids: readonly string[], order: readonly string[]) => arrange(ids, order).every((id, i) => id === ids[i])

export const toggleCollapsed = (collapsed: readonly string[], id: string): string[] => (collapsed.includes(id) ? collapsed.filter((c) => c !== id) : [...collapsed, id])

/**
 * How far to scroll up after opening a section so that it can be seen: enough to bring its end above `bottom`, but never so far that its heading goes under what is stuck at `top`.
 * All in viewport pixels; 0 when it already fits.
 */
export const revealScroll = (section: { top: number; bottom: number }, top: number, bottom: number): number => Math.max(0, Math.min(section.bottom - bottom, section.top - top))

/** Collapses every section, or expands them all. */
export const setAllCollapsed = (ids: readonly string[], collapse: boolean): string[] => (collapse ? [...ids] : [])

/** A page earns headers only when it has enough to group: two or more sections and at least this many blocks. Starting value, untuned. */
export const MIN_BLOCKS = 5
export const worthSections = (sections: readonly PlannedSection[]) => sections.length >= 2 && sections.reduce((n, s) => n + s.keys.length + (s.extra ? 1 : 0), 0) >= MIN_BLOCKS
