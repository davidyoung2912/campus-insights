import { describe, expect, it } from 'vitest'
import { stepDate } from './demoDate'

describe('stepDate', () => {
  it('moves a week and stops at the edges of the data', () => {
    expect(stepDate('2026-12-28', 7, '2026-12-01', '2027-09-30')).toBe('2027-01-04')
    expect(stepDate('2027-09-28', 7, '2026-12-01', '2027-09-30')).toBe('2027-09-30')
    expect(stepDate('2026-12-03', -7, '2026-12-01', '2027-09-30')).toBe('2026-12-01')
  })
})
