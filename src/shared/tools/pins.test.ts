import { describe, expect, it } from 'vitest'
import { MAX_PINS, PINNED_KEY, readPins, withPin } from './pins'

describe('pinned tools', () => {
  it('reads codes and ignores anything else', () => {
    expect(readPins(undefined)).toEqual([])
    expect(readPins({ [PINNED_KEY]: 'calc' })).toEqual([])
    expect(readPins({ [PINNED_KEY]: ['calc', 3, 'dates'] })).toEqual(['calc', 'dates'])
  })
  it('keeps the other preferences when it adds or removes a pin', () => {
    const before = { theme: { dark: true }, [PINNED_KEY]: ['calc'] }
    expect(withPin(before, 'dates', true)).toEqual({ theme: { dark: true }, [PINNED_KEY]: ['calc', 'dates'] })
    expect(withPin(before, 'calc', false)).toEqual({ theme: { dark: true }, [PINNED_KEY]: [] })
    expect(withPin(before, 'calc', true)[PINNED_KEY]).toEqual(['calc'])
  })
  it('drops the oldest past the limit', () => {
    const full = { [PINNED_KEY]: Array.from({ length: MAX_PINS }, (_, i) => `t${i}`) }
    const pins = readPins(withPin(full, 'new', true))
    expect(pins).toHaveLength(MAX_PINS)
    expect(pins[0]).toBe('t1')
    expect(pins.at(-1)).toBe('new')
  })
})
