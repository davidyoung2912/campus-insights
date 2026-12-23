import { useSyncExternalStore } from 'react'
import { deviceStore } from '../../data/deviceStorage'
import { readFlag, writeFlag } from '../logic/prefs'

/** The flat-or-depth switch: one choice for the device, shared by every picture and chart on the page. */
const FLAT_KEY = 'campus.visuals.flat'
const listeners = new Set<() => void>()
const subscribe = (listener: () => void) => { listeners.add(listener); return () => { listeners.delete(listener) } }
// A blocked store keeps nothing, so the choice is also held for the visit.
let held: boolean | null = null
const read = () => held ?? readFlag(deviceStore(), FLAT_KEY)

export function useFlat(): [boolean, () => void] {
  const flat = useSyncExternalStore(subscribe, read, () => false)
  const toggle = () => {
    held = !flat
    writeFlag(deviceStore(), FLAT_KEY, held)
    listeners.forEach((l) => l())
  }
  return [flat, toggle]
}
