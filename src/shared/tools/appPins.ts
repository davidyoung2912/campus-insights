import { deviceStore, type DeviceStore } from '../data/deviceStorage'

/** Pinned tools of the apps with no Insights workspace. Kept on the device, as codes only, so no account or schema is involved. */
const key = (app: string): string => `ci.toolPins.${app}`

export function readAppPins(app: string, store: DeviceStore | null = deviceStore()): string[] {
  try {
    const value: unknown = JSON.parse(store?.getItem(key(app)) ?? '[]')
    return Array.isArray(value) ? value.filter((v): v is string => typeof v === 'string') : []
  } catch {
    return []
  }
}

export function toggleAppPin(app: string, code: string, store: DeviceStore | null = deviceStore()): string[] {
  const pins = readAppPins(app, store)
  const next = pins.includes(code) ? pins.filter((c) => c !== code) : [...pins, code]
  try { store?.setItem(key(app), JSON.stringify(next)) } catch { /* a full or blocked store keeps the old pins */ }
  return next
}
