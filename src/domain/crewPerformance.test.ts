import { describe, expect, it } from 'vitest'
import { measureCounts, measureValue, performanceSummary, scorecardHeading } from './crewPerformance'

describe('crew performance words', () => {
  it('never shows an unavailable measure as 0', () => {
    expect(measureValue({ value: null, unit: 'percent', status: 'UNAVAILABLE' })).toBe('No data')
    expect(measureCounts({ numerator: 0, denominator: 0, unit: 'percent' })).toBe('Nothing to measure yet.')
  })
  it('says hours and percent plainly', () => {
    expect(measureValue({ value: 4.5, unit: 'hours', status: 'AVAILABLE' })).toBe('4.5 hours')
    expect(measureValue({ value: 1, unit: 'hours', status: 'AVAILABLE' })).toBe('1 hour')
    expect(measureValue({ value: 33.3, unit: 'percent', status: 'AVAILABLE' })).toBe('33.3%')
    expect(measureValue({ value: 0, unit: 'percent', status: 'AVAILABLE' })).toBe('0%')
  })
  it('shows the counts behind a figure', () => {
    expect(measureCounts({ numerator: 1, denominator: 3, unit: 'percent' })).toBe('1 of 3.')
    expect(measureCounts({ numerator: 2, denominator: 2, unit: 'hours' })).toBe('Over 2 accepted jobs.')
  })
  it('summarises the window', () => {
    expect(performanceSummary({ overall: { jobs: 0 }, windowDays: 90 })).toBe('No jobs were offered in the last 90 days.')
    expect(performanceSummary({ overall: { jobs: 1 }, windowDays: 90 })).toBe('1 job offered in the last 90 days.')
    expect(scorecardHeading({ companyName: 'Alpha', jobs: 4 })).toBe('Alpha (4 jobs)')
  })
})
