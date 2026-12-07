import { useCallback, useState } from 'react'
import { deviceStore } from '../../data/deviceStorage'
import { DEFAULT_LAYOUT, layoutKey, parseLayout, type TableLayout } from '../logic/tableLayout'

function load(key: string): TableLayout {
  try {
    const text = deviceStore()?.getItem(key)
    return text ? parseLayout(JSON.parse(text)) : DEFAULT_LAYOUT
  } catch { return DEFAULT_LAYOUT }
}

/** A table's column order and visibility, kept on this device only (a display preference, never business data). */
export function useTableLayout(title: string): [TableLayout, (next: TableLayout) => void] {
  const key = layoutKey(title)
  const [layout, setLayout] = useState<TableLayout>(() => load(key))
  const save = useCallback((next: TableLayout) => {
    setLayout(next)
    try {
      const store = deviceStore()
      if (next.order.length === 0 && next.hidden.length === 0) store?.removeItem(key)
      else store?.setItem(key, JSON.stringify(next))
    } catch { /* a blocked store only means the arrangement is not remembered */ }
  }, [key])
  return [layout, save]
}
