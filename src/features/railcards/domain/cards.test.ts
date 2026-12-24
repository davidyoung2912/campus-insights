import { describe, expect, it } from 'vitest'
import type { DeviceStore } from '../../../shared/data/deviceStorage'
import { RAIL_CARDS, keepRailCard, readRailCard } from './cards'

function memory(): DeviceStore {
  const kept = new Map<string, string>()
  return { getItem: (k) => kept.get(k) ?? null, setItem: (k, v) => { kept.set(k, v) }, removeItem: (k) => { kept.delete(k) } }
}

describe('the chosen rail card', () => {
  it('keeps every card', () => {
    const store = memory()
    for (const { id } of RAIL_CARDS) {
      keepRailCard(id, store)
      expect(readRailCard(store)).toBe(id)
    }
  })

  it('opens At a Glance for an unknown code or no store', () => {
    const store = memory()
    store.setItem('ci.rail.card', 'toString')
    expect(readRailCard(store)).toBe('glance')
    expect(readRailCard(null)).toBe('glance')
  })
})
