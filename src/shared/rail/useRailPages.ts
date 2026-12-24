import { useEffect, useState } from 'react'
import { deviceStore } from '../data/deviceStorage'
import { MAX_RAIL_PINS, isRailPinned, parseRailMemory, railRows, toggleRailPin, withRailVisit, type RailEntry, type RailMemory } from './railCard'

const load = (key: string): RailMemory => parseRailMemory(deviceStore()?.getItem(key) ?? null)

/** The pinned and recent pages under one storage key: records the page on screen and keeps the list on this device. Only pages in `allowed` are listed. */
export function useRailPages(storageKey: string, entry: RailEntry | null, allowed: ReadonlySet<string>) {
  const [state, setState] = useState(() => ({ storageKey, memory: load(storageKey) }))
  const saved = state.storageKey === storageKey ? state.memory : load(storageKey)
  const memory = entry ? withRailVisit(saved, entry) : saved
  if (memory !== state.memory || storageKey !== state.storageKey) setState({ storageKey, memory })
  useEffect(() => {
    try { deviceStore()?.setItem(state.storageKey, JSON.stringify(state.memory)) } catch { /* a blocked store only means nothing is remembered */ }
  }, [state])

  const rows = railRows(memory, entry?.key ?? null, allowed)
  const pinned = !!entry && isRailPinned(memory, entry.key)
  return {
    rows,
    entry,
    pinned,
    full: !pinned && memory.pins.length >= MAX_RAIL_PINS,
    empty: !entry && rows.length === 0,
    toggle: () => { if (entry) setState({ storageKey, memory: toggleRailPin(memory, entry) }) },
  }
}

export type RailPagesState = ReturnType<typeof useRailPages>
