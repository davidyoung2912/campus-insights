import { describe, expect, it } from 'vitest'
import { TREND_WINDOWS, trendOverride } from './trendWindow'

describe('trend window', () => {
  it('sends nothing for the default so the cache is shared', () => {
    expect(trendOverride(12)).toEqual({})
    expect(trendOverride(24)).toEqual({ trendMonths: '24' })
    expect(TREND_WINDOWS).toEqual([12, 24])
  })
})
