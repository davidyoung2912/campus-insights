import { deviceStore, type DeviceStore } from '../../../shared/data/deviceStorage'
import type { BenchDrawer } from './sample'

/** The drawer the person last had open, kept per device so that Workbench reopens on it. Only its code is stored; no entry means the picker. */
const KEY = 'ci.workbench.drawer'

// Listed here, not read from sample.ts, so the app frame does not pull the mocks' content into the first load. The type keeps it complete.
const IDS: Record<BenchDrawer, true> = { work: true, signals: true, context: true, brief: true, case: true, collaborate: true, explore: true, watch: true, outcomes: true, whatif: true, compare: true, trust: true }

export function readLastDrawer(store: DeviceStore | null = deviceStore()): BenchDrawer | null {
  try {
    const kept = store?.getItem(KEY)
    return kept && Object.hasOwn(IDS, kept) ? (kept as BenchDrawer) : null
  } catch {
    return null
  }
}

export function keepLastDrawer(drawer: BenchDrawer | null, store: DeviceStore | null = deviceStore()): void {
  try {
    if (drawer) store?.setItem(KEY, drawer)
    else store?.removeItem(KEY)
  } catch { /* a blocked or full store just means the picker next time */ }
}
