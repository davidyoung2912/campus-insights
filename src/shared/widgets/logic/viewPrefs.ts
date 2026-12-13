/**
 * A person's remembered chart filters, kept in `/me/preferences` under one name, `ui.views`, as `{ [page/widget]: ViewFilters }`. Framework-free (docs/chart-filters-plan.md).
 * Only non-default fields are stored, and only ids and numbers: no labels or values. Stored data is untrusted, so reading goes through `sanitise`.
 */
import { isDefaultFilters, sanitise, type FilterCapabilities, type ViewFilters } from './viewFilters'
import type { ChartKind } from './chart'

export const VIEWS_KEY = 'ui.views'
/** Starting value, untuned: how many charts' choices are kept; the oldest are dropped first. */
export const MAX_VIEWS = 60

type Prefs = Readonly<Record<string, unknown>>

/** The key a chart's choices are saved under: its page path and an id (the chart's own id, else its title). */
export const viewKey = (path: string, id: string) => `${path.replace(/[^A-Za-z0-9/_-]/g, '').slice(0, 60)}#${id.toLowerCase().replace(/[^a-z0-9]+/g, '-').replace(/^-|-$/g, '').slice(0, 60)}`

const table = (prefs: Prefs | undefined): Record<string, unknown> => {
  const raw = prefs?.[VIEWS_KEY]
  return raw && typeof raw === 'object' && !Array.isArray(raw) ? (raw as Record<string, unknown>) : {}
}

/** The saved filters for one chart that still apply to its data, or undefined when nothing is saved (or nothing saved applies any more). */
export function readViewPrefs(prefs: Prefs | undefined, key: string, caps: FilterCapabilities, known: { seriesIds: readonly string[]; views: readonly ChartKind[] }): ViewFilters | undefined {
  const raw = table(prefs)[key]
  if (raw === undefined) return undefined
  const f = sanitise(raw, caps, known)
  return isDefaultFilters(f) ? undefined : f
}

/** The raw saved entry for a key (a table reads it through its own sanitiser). */
export const rawViewEntry = (prefs: Prefs | undefined, key: string): unknown => table(prefs)[key]

/** Whether anything is saved for this chart, whether or not it still applies. */
export const hasViewPrefs = (prefs: Prefs | undefined, key: string) => table(prefs)[key] !== undefined

/** The preferences with this chart's entry set (or taken off when the filters are the default). Everything else is sent back as it was. */
export const withViewPrefs = (prefs: Prefs, key: string, filters: ViewFilters | null): Record<string, unknown> => withViewEntry(prefs, key, filters && !isDefaultFilters(filters) ? filters : null)

/** Sets (or, with null, removes) one entry of `ui.views`: a chart's filters or a table's view. Only the entry named changes. */
export function withViewEntry(prefs: Prefs, key: string, entry: object | null): Record<string, unknown> {
  const { [key]: _old, ...others } = table(prefs)
  const next = entry ? { ...others, [key]: entry } : others
  const keys = Object.keys(next)
  const kept = keys.length > MAX_VIEWS ? Object.fromEntries(keys.slice(keys.length - MAX_VIEWS).map((k) => [k, next[k]])) : next
  const { [VIEWS_KEY]: _views, ...rest } = prefs
  return Object.keys(kept).length ? { ...rest, [VIEWS_KEY]: kept } : rest
}

/** Takes every remembered chart filter off the preferences (Settings, Reset all chart filters). */
export function withoutViewPrefs(prefs: Prefs): Record<string, unknown> {
  const { [VIEWS_KEY]: _dropped, ...rest } = prefs
  return rest
}
