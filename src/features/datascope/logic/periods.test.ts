import { describe, expect, it } from 'vitest'
import { quickPeriods } from './periods'

const range = (monthGrain: boolean, asOf: string) => Object.fromEntries(quickPeriods(monthGrain, asOf).map((p) => [p.id, `${p.from} ${p.to}`]))

describe('quick periods', () => {
  it('counts days back from the as-of date, both ends included', () => {
    expect(range(false, '2026-12-23')).toEqual({
      '30d': '2026-11-24 2026-12-23', '90d': '2026-09-25 2026-12-23', '12m': '2025-12-24 2026-12-23', year: '2026-01-01 2026-12-23',
    })
    expect(range(false, '2028-02-29')['12m']).toBe('2027-03-01 2028-02-29')
  })
  it('gives whole months ending with the last complete one', () => {
    expect(range(true, '2026-12-23')).toEqual({
      '3m': '2026-09-01 2026-11-30', '6m': '2026-06-01 2026-11-30', '12m': '2025-12-01 2026-11-30', year: '2026-01-01 2026-11-30',
    })
    expect(range(true, '2026-11-30')['3m']).toBe('2026-09-01 2026-11-30')
  })
  it('offers no "this year" before January is complete', () => {
    expect(quickPeriods(true, '2027-01-15').map((p) => p.id)).toEqual(['3m', '6m', '12m'])
  })
})
