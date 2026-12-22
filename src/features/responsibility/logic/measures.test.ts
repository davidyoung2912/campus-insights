import { describe, expect, it } from 'vitest'
import { measureText } from './measures'

describe('process measures', () => {
  it('never shows a missing measure as zero', () => {
    const m = { code: 'X', label: 'x', definition: 'x', unit: 'RATIO', numerator: 0, denominator: 0 }
    expect(measureText(m)).toBe('Unavailable')
    expect(measureText({ ...m, value: 0.625 })).toBe('63%')
  })
})
