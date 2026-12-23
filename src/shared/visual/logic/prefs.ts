/** Small on/off choices kept per device (folded headline pictures, the flat view, a hidden companion line). A blocked store reads as off. */
import type { DeviceStore } from '../../data/deviceStorage'

export function readFlag(store: DeviceStore | null, key: string): boolean {
  try { return store?.getItem(key) === '1' } catch { return false }
}

export function writeFlag(store: DeviceStore | null, key: string, on: boolean): void {
  try { if (on) store?.setItem(key, '1'); else store?.removeItem(key) } catch { /* a blocked store keeps nothing */ }
}
