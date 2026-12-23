import { describe, expect, it } from 'vitest'
import { madeInSeason } from './inSeason'

describe('season marks', () => {
  it('marks what was made while a season was held, including one still held', () => {
    const periods = [{ startedAtUtc: '2026-01-02T00:00:00', resetAtUtc: '2026-01-03T00:00:00' }, { startedAtUtc: '2026-02-01T00:00:00Z' }]
    expect(madeInSeason('2026-01-02T12:00:00Z', periods)).toBe(true)
    expect(madeInSeason('2026-01-04T00:00:00', periods)).toBe(false)
    expect(madeInSeason('2026-03-01T00:00:00', periods)).toBe(true)
  })
})
