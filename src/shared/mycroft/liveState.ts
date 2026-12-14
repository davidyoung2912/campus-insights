import { useSyncExternalStore } from 'react'

/** Whether Mycroft's live connection is up. In memory only. Screens that used to poll every few seconds poll slowly while it is up and quickly while it is not. */
export type LiveStatus = 'off' | 'connecting' | 'live' | 'down'

let status: LiveStatus = 'off'
let since = Date.now()
const listeners = new Set<() => void>()

export function setLiveStatus(next: LiveStatus): void {
  if (next === status) return
  status = next
  since = Date.now()
  for (const l of listeners) l()
}

export const liveStatus = (): LiveStatus => status
/** How long the connection has been in its present state, in milliseconds. */
export const liveFor = (): number => Date.now() - since
const subscribe = (l: () => void) => { listeners.add(l); return () => { listeners.delete(l) } }

export const useLiveStatus = (): LiveStatus => useSyncExternalStore(subscribe, liveStatus, liveStatus)

/** Starting values, untuned: how often a Mycroft screen reads again while live hints do the work, and while they cannot. */
export const POLL_LIVE_MS = 30_000
export const POLL_DOWN_MS = 5_000
export const pollInterval = (status: LiveStatus): number => (status === 'live' ? POLL_LIVE_MS : POLL_DOWN_MS)
