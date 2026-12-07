import { describe, expect, it } from 'vitest'
import { sparkline } from './sparkline'

describe('sparkline', () => {
  it('draws one line, lowest value at the bottom and highest at the top', () => {
    const s = sparkline([1, 2, 3], 100, 20, 0)!
    expect(s.path).toBe('M0 20L50 10L100 0')
    expect(s.first).toBe(1)
    expect(s.latest).toBe(3)
  })
  it('breaks the line at a missing value instead of drawing zero', () => {
    expect(sparkline([1, null, 3], 100, 20, 0)!.path).toBe('M0 20M100 0')
  })
  it('draws a flat line mid-way and nothing for fewer than two values', () => {
    expect(sparkline([5, 5], 10, 10, 0)!.path).toBe('M0 10L10 10')
    expect(sparkline([5, null], 10, 10)).toBeNull()
  })
})
