import { describe, expect, it } from 'vitest'
import { formatAge, formatDate, formatValue, formatVariance, NOT_AVAILABLE, unavailableText } from './format'

describe('formatValue', () => {
  it('writes a missing value as Not available, never 0', () => {
    expect(formatValue(null, 'PERCENT')).toBe(NOT_AVAILABLE)
    expect(formatValue(undefined, 'COUNT')).toBe(NOT_AVAILABLE)
    expect(formatValue(Number.NaN, 'COUNT')).toBe(NOT_AVAILABLE)
  })
  it('reads PERCENT as a ratio and PERCENT_POINTS as points', () => {
    expect(formatValue(0.925, 'PERCENT')).toBe('92.5%')
    expect(formatValue(4, 'PERCENT_POINTS')).toBe('4.0 pp')
  })
  it('formats counts, money, days and compact forms', () => {
    expect(formatValue(11000, 'BEDS')).toBe('11,000')
    expect(formatValue(1234.4, 'CURRENCY')).toBe('$1,234')
    expect(formatValue(1, 'DAYS')).toBe('1.0 day')
    expect(formatValue(12400, 'COUNT', { compact: true })).toBe('12.4K')
    expect(formatValue(0, 'COUNT')).toBe('0')
  })
})

describe('formatVariance', () => {
  it('always writes the sign', () => {
    expect(formatVariance(0.021, 'PERCENT')).toBe('+2.1%')
    expect(formatVariance(-3, 'PERCENT_POINTS')).toBe('−3.0 pp')
    expect(formatVariance(0, 'COUNT')).toBe('0')
    expect(formatVariance(120, undefined, 'COUNT')).toBe('+120')
  })
  it('treats a ratio unit without a variance unit as points', () => {
    expect(formatVariance(0.04, undefined, 'PERCENT')).toBe('+4.0 pp')
    expect(formatVariance(null)).toBe(NOT_AVAILABLE)
  })
})

describe('dates and age', () => {
  it('does not shift a date-only value by time zone', () => {
    expect(formatDate('2026-11-23')).toBe('Nov 23, 2026')
    expect(formatDate('nonsense')).toBe(NOT_AVAILABLE)
  })
  it('words the age', () => {
    const now = Date.parse('2026-12-06T12:00:00Z')
    expect(formatAge('2026-12-06T11:59:40Z', now)).toBe('just now')
    expect(formatAge('2026-12-06T11:15:00Z', now)).toBe('45 min ago')
    expect(formatAge('2026-12-06T06:00:00Z', now)).toBe('6 h ago')
    expect(formatAge('2026-12-01T12:00:00Z', now)).toBe('5 days ago')
    expect(formatAge(undefined, now)).toBe('time unknown')
  })
  it('explains why a value is unavailable', () => {
    expect(unavailableText('ZeroDenominator')).toMatch(/nothing to measure/)
    expect(unavailableText('Other')).toMatch(/No value/)
  })
})
