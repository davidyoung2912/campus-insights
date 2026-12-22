import { useSyncExternalStore } from 'react'
import { deviceStore } from '../data/deviceStorage'

/**
 * The persona chosen on the sign-in page of a proposed app (Capital, Projects, Talent, Marketplace, Safety), one per app, kept on this device. It is not a session and grants
 * nothing: these apps have no accounts or server data yet. Reset Demonstration clears it with the rest.
 */
export const PERSONA_KEY = 'campus-insights:preview-persona'

/** The key a preview persona of an app with accounts is kept under, apart from the proposed apps' own. */
export const previewKey = (appId: string): string => `${appId}-preview`

type ReadStore = Pick<Storage, 'getItem'>
type WriteStore = Pick<Storage, 'getItem' | 'setItem'>

function read(storage: ReadStore | null): Record<string, string> {
  try {
    const parsed: unknown = JSON.parse(storage?.getItem(PERSONA_KEY) ?? '{}')
    return parsed && typeof parsed === 'object' ? (parsed as Record<string, string>) : {}
  } catch { return {} }
}

/** Kept in memory too, so choosing still works when the device blocks storage. */
const memory = new Map<string, string | null>()
const listeners = new Set<() => void>()

export function chosenPersona(appId: string, storage: ReadStore | null = deviceStore()): string | null {
  if (memory.has(appId)) return memory.get(appId) ?? null
  const value = read(storage)[appId]
  return typeof value === 'string' ? value : null
}

export function choosePersona(appId: string, code: string | null, storage: WriteStore | null = deviceStore()): void {
  memory.set(appId, code)
  try {
    const all = read(storage)
    if (code === null) delete all[appId]
    else all[appId] = code
    storage?.setItem(PERSONA_KEY, JSON.stringify(all))
  } catch { /* blocked storage: the choice lasts while the page is open */ }
  for (const l of listeners) l()
}

/** Forgets the in-memory copy after the device data is cleared. */
export function forgetPersonas(): void {
  memory.clear()
  for (const l of listeners) l()
}

const subscribe = (l: () => void) => { listeners.add(l); return () => { listeners.delete(l) } }

export const useChosenPersona = (appId: string): string | null => useSyncExternalStore(subscribe, () => chosenPersona(appId), () => null)
