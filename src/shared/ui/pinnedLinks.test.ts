import { describe, expect, it } from 'vitest'
import { MAX_LINK_PINS, orderPinned, parseLinkPins, togglePin } from './pinnedLinks'

describe('pinned links', () => {
  it('reads saved pins and ignores anything odd', () => {
    expect(parseLinkPins(null)).toEqual([])
    expect(parseLinkPins('not json')).toEqual([])
    expect(parseLinkPins('{"a":1}')).toEqual([])
    expect(parseLinkPins('["a",3,"a","b",""]')).toEqual(['a', 'b'])
  })

  it('toggles a pin and stops at the limit', () => {
    expect(togglePin([], 'a')).toEqual(['a'])
    expect(togglePin(['a', 'b'], 'a')).toEqual(['b'])
    const full = Array.from({ length: MAX_LINK_PINS }, (_, i) => 'p' + i)
    expect(togglePin(full, 'new')).toEqual(full)
  })

  it('moves pinned links to the top and keeps each group in order', () => {
    const items = [{ code: 'a' }, { code: 'b' }, { code: 'c' }, { code: 'd' }]
    expect(orderPinned(items, ['d', 'b', 'zzz']).map((i) => i.code)).toEqual(['b', 'd', 'a', 'c'])
    expect(orderPinned(items, []).map((i) => i.code)).toEqual(['a', 'b', 'c', 'd'])
  })
})
