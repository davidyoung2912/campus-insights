import { useSyncExternalStore } from 'react'

/**
 * The trend window the page on screen is drawing (12 or 24 months), published by `TrendWindow` so Winston can say what the screen is set to. In memory only; null when the page has no
 * trend window. Framework-free apart from the hook at the bottom.
 */
let current: number | null = null
const listeners = new Set<() => void>()

export function publishTrendWindow(months: number | null): void {
  if (current === months) return
  current = months
  listeners.forEach((l) => l())
}

export const getTrendWindow = (): number | null => current
const subscribe = (l: () => void) => { listeners.add(l); return () => { listeners.delete(l) } }
export const useTrendWindow = (): number | null => useSyncExternalStore(subscribe, getTrendWindow, () => null)
