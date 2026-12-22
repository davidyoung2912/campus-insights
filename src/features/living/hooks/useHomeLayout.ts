import { useState } from 'react'
import { deviceStore } from '../../../shared/data/deviceStorage'
import { DEFAULT_LAYOUT, HOME_LAYOUT_KEY, parseLayout, type HomeLayout } from '../domain/homeLayout'

/** The Home arrangement kept on this device. */
export function useHomeLayout() {
  const [layout, setLayout] = useState<HomeLayout>(() => parseLayout(deviceStore()?.getItem(HOME_LAYOUT_KEY) ?? null))
  const save = (next: HomeLayout) => {
    setLayout(next)
    try { deviceStore()?.setItem(HOME_LAYOUT_KEY, JSON.stringify(next)) } catch { /* a blocked store only means the arrangement is not remembered */ }
  }
  return { layout, save, reset: () => save(DEFAULT_LAYOUT) }
}
