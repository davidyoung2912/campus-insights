import { useState } from 'react'
import { useLocation } from 'react-router'
import { deviceStore } from '../../data/deviceStorage'
import { useViewPrefs } from '../ui/useViewPrefs'
import { rawViewEntry, viewKey } from '../logic/viewPrefs'
import { layoutKey, parseLayout } from '../logic/tableLayout'
import { DEFAULT_VIEW, sanitiseView, storedView, type TableView } from '../logic/tableFilters'
import type { ColumnInput } from '../logic/table'

function deviceLayout(title: string) {
  try {
    const text = deviceStore()?.getItem(layoutKey(title))
    return text ? parseLayout(JSON.parse(text)) : null
  } catch { return null }
}

/**
 * A table's view: column layout (always remembered), and sorts, filters and rows shown (remembered only when the person keeps the view).
 * Signed in, it lives in `/me/preferences` (`ui.views`) and follows the person; a layout saved on this device before is read once as a fallback and moved on the next change.
 * Signed out, the layout stays on this device as before.
 */
export function useTableView(title: string, cols: readonly ColumnInput[], tableId?: string): [TableView, (next: TableView) => void, { canKeep: boolean }] {
  const { pathname } = useLocation()
  const prefs = useViewPrefs()
  const key = viewKey(pathname, `table ${tableId ?? title}`)
  // A table with a stable id moves a view saved under its title to the id the first time it is read (the title can change; the id does not).
  const titleKey = tableId ? viewKey(pathname, `table ${title}`) : key
  const [draft, setDraft] = useState<TableView | null>(null)
  const own = rawViewEntry(prefs.preferences, key)
  const old = titleKey !== key ? rawViewEntry(prefs.preferences, titleKey) : undefined
  const raw = own ?? old
  const stored = raw !== undefined ? sanitiseView(raw, cols) : null
  const legacy = stored ? null : deviceLayout(title)
  const view = draft ?? stored ?? (legacy ? { ...DEFAULT_VIEW, ...legacy } : DEFAULT_VIEW)
  const update = (next: TableView) => {
    setDraft(next)
    if (prefs.canRemember) {
      prefs.saveEntry(key, storedView(next))
      if (old !== undefined) prefs.saveEntry(titleKey, null)
      try { deviceStore()?.removeItem(layoutKey(title)) } catch { /* nothing to clear */ }
      return
    }
    try {
      if (next.order.length === 0 && next.hidden.length === 0) deviceStore()?.removeItem(layoutKey(title))
      else deviceStore()?.setItem(layoutKey(title), JSON.stringify({ order: next.order, hidden: next.hidden }))
    } catch { /* a blocked store only means the arrangement is not remembered */ }
  }
  return [view, update, { canKeep: prefs.canRemember }]
}
