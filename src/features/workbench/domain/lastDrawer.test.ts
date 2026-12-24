import { describe, expect, it } from 'vitest'
import type { DeviceStore } from '../../../shared/data/deviceStorage'
import { keepLastDrawer, readLastDrawer } from './lastDrawer'
import { DRAWERS } from './sample'

function memory(): DeviceStore {
  const kept = new Map<string, string>()
  return { getItem: (k) => kept.get(k) ?? null, setItem: (k, v) => { kept.set(k, v) }, removeItem: (k) => { kept.delete(k) } }
}

describe('the last Workbench drawer', () => {
  it('keeps every drawer, and forgets it for the picker', () => {
    const store = memory()
    expect(readLastDrawer(store)).toBeNull()
    for (const { id } of DRAWERS) {
      keepLastDrawer(id, store)
      expect(readLastDrawer(store)).toBe(id)
    }
    keepLastDrawer(null, store)
    expect(readLastDrawer(store)).toBeNull()
  })

  it('opens the picker for an unknown code or no store', () => {
    const store = memory()
    store.setItem('ci.workbench.drawer', 'toString')
    expect(readLastDrawer(store)).toBeNull()
    expect(readLastDrawer(null)).toBeNull()
  })
})
