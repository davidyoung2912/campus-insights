import { useSyncExternalStore } from 'react'
import { deviceStore } from '../data/deviceStorage'
import { useWorkspace } from '../workspace/useWorkspace'
import { readTray, togglePin, trayKey } from './compareTray'

const listeners = new Set<() => void>()
const subscribe = (listener: () => void) => { listeners.add(listener); return () => { listeners.delete(listener) } }

/** The pinned properties, shared by every page and kept on this device. */
export function useCompareTray() {
  const { owner } = useWorkspace()
  const key = trayKey(owner.userId)
  const stored = useSyncExternalStore(subscribe, () => deviceStore()?.getItem(key) ?? '[]')
  const pinned = readTray(stored)
  const toggle = (id: string) => {
    deviceStore()?.setItem(key, JSON.stringify(togglePin(pinned, id)))
    listeners.forEach((l) => l())
  }
  return { pinned, toggle }
}
