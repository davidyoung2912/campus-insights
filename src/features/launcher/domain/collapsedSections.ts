import { deviceStore, type DeviceStore } from '../../../shared/data/deviceStorage'

/** Which sections of the choose-app page are closed on this device. Every section starts open, so only the closed ones are kept and a new section shows. */
export const COLLAPSED_SECTIONS_KEY = 'ci.launcher.collapsed'

export function loadCollapsedSections(storage: Pick<DeviceStore, 'getItem'> | null = deviceStore()): ReadonlySet<string> {
  try {
    const raw: unknown = JSON.parse(storage?.getItem(COLLAPSED_SECTIONS_KEY) ?? '[]')
    return new Set(Array.isArray(raw) ? raw.filter((id): id is string => typeof id === 'string') : [])
  } catch {
    return new Set()
  }
}

export function saveCollapsedSections(closed: ReadonlySet<string>, storage: Pick<DeviceStore, 'setItem'> | null = deviceStore()): void {
  try {
    storage?.setItem(COLLAPSED_SECTIONS_KEY, JSON.stringify([...closed]))
  } catch { /* a full or blocked store just forgets */ }
}
