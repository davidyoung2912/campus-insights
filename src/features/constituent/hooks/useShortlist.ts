import { useSyncExternalStore } from 'react'
import { deviceStore } from '../../../shared/data/deviceStorage'
import { EMPTY_SHORTLIST, parseShortlist, type Shortlist } from '../domain/leasingShortlist'

const KEY = 'ci.leasing.shortlist'
const listeners = new Set<() => void>()
let cached: { raw: string | null; value: Shortlist } | null = null
/** Holds the list for this visit when the browser blocks storage. */
let memory: string | null = null

function read(): Shortlist {
  let raw = memory
  try { raw = deviceStore()?.getItem(KEY) ?? memory } catch { /* a blocked store */ }
  if (!cached || cached.raw !== raw) cached = { raw, value: parseShortlist(raw) }
  return cached.value
}

function write(next: Shortlist): void {
  memory = JSON.stringify(next)
  try { deviceStore()?.setItem(KEY, memory) } catch { /* a blocked store keeps it for the visit only */ }
  listeners.forEach((l) => l())
}

const subscribe = (l: () => void) => { listeners.add(l); return () => { listeners.delete(l) } }

/** The shortlist kept on this device, shared by every component that shows it. */
export function useShortlist(): [Shortlist, (change: (s: Shortlist) => Shortlist) => void] {
  const value = useSyncExternalStore(subscribe, read, () => EMPTY_SHORTLIST)
  return [value, (change) => write(change(read()))]
}
