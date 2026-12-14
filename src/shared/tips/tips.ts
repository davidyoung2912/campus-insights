import { deviceStore } from '../data/deviceStorage'
import { TIP_CATALOGUE } from './tipCatalogue'
import { dismissIn, parseProgress, type TipProgress } from './tipRules'

/** How many of each page's tips have been dismissed on this device. A display preference, so it lives with the other device settings. */
export const TIPS_KEY = 'campus-insights:tips-progress'

const listeners = new Set<() => void>()
let cache: { raw: string | null; value: TipProgress } | null = null

/** A stable snapshot (same object until the stored text changes), as useSyncExternalStore needs. */
export function loadTipProgress(): TipProgress {
  let raw: string | null = null
  try { raw = deviceStore()?.getItem(TIPS_KEY) ?? null } catch { /* blocked storage: tips show each visit */ }
  if (!cache || cache.raw !== raw) cache = { raw, value: parseProgress(raw) }
  return cache.value
}

function save(next: TipProgress): void {
  try {
    if (Object.keys(next).length === 0) deviceStore()?.removeItem(TIPS_KEY)
    else deviceStore()?.setItem(TIPS_KEY, JSON.stringify(next))
  } catch { /* blocked storage: the tip shows again next visit */ }
  cache = null
  listeners.forEach((l) => l())
}

export function subscribeTips(listener: () => void): () => void {
  listeners.add(listener)
  return () => { listeners.delete(listener) }
}

/** Got It!: remembers the tip now showing on a page as read, so its next one (if any) shows. */
export function dismissTip(id: string, total: number = TIP_CATALOGUE[id]?.length ?? 0): void {
  save(dismissIn(loadTipProgress(), id, total))
}

/** Brings every tip back. */
export function resetTips(): void { save({}) }
