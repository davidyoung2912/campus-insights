import { deviceStore, type DeviceStore } from './deviceStorage'

/** Which groups of each sign-in page were open at the last sign-in on this device. Every group starts closed; only group names are kept, never anything about a person. */
export const EXPANDED_GROUPS_KEY = 'ci.signin.expanded'

function readAll(storage: Pick<DeviceStore, 'getItem'> | null): Record<string, string[]> {
  try {
    const raw: unknown = JSON.parse(storage?.getItem(EXPANDED_GROUPS_KEY) ?? '{}')
    if (!raw || typeof raw !== 'object' || Array.isArray(raw)) return {}
    return Object.fromEntries(Object.entries(raw).filter((e): e is [string, string[]] => Array.isArray(e[1]) && e[1].every((k) => typeof k === 'string')))
  } catch {
    return {}
  }
}

export const loadExpandedGroups = (page: string, storage: Pick<DeviceStore, 'getItem'> | null = deviceStore()): readonly string[] => readAll(storage)[page] ?? []

export function saveExpandedGroups(page: string, open: Iterable<string>, storage: Pick<DeviceStore, 'getItem' | 'setItem'> | null = deviceStore()): void {
  try {
    storage?.setItem(EXPANDED_GROUPS_KEY, JSON.stringify({ ...readAll(storage), [page]: [...open] }))
  } catch { /* a full or blocked store just forgets */ }
}
