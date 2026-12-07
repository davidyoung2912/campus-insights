import { describe, expect, it } from 'vitest'
import { coverageView, hoursText, isIsoDate, isRunbookCode, isoDate, parseHours, rateText, reviewView } from './governanceModel'

describe('governance model', () => {
  it('words review and coverage status, and shows an unknown one as it came', () => {
    expect(reviewView('OVERDUE')).toEqual({ label: 'Overdue', tone: 'bad' })
    expect(reviewView('NEVER_REVIEWED').tone).toBe('watch')
    expect(reviewView('ODD')).toEqual({ label: 'ODD', tone: 'neutral' })
    expect(coverageView('COMPLETE').tone).toBe('good')
    expect(coverageView('MISSING').tone).toBe('bad')
  })
  it('words hours', () => {
    expect(hoursText(1)).toBe('1 hour')
    expect(hoursText(36)).toBe('1 day 12 hours')
    expect(hoursText(840)).toBe('35 days')
  })
  it('reads hours', () => {
    expect(parseHours('36')).toBe(36)
    expect(parseHours(' 87600 ')).toBe(87600)
    expect(parseHours('0')).toBeNull()
    expect(parseHours('87601')).toBeNull()
    expect(parseHours('1.5')).toBeNull()
    expect(parseHours('')).toBeNull()
  })
  it('never shows no results as zero percent', () => {
    expect(rateText(null)).toBe('No results')
    expect(rateText(0)).toBe('0%')
    expect(rateText(87.5)).toBe('87.5%')
  })
  it('checks dates and runbook codes', () => {
    expect(isIsoDate('2026-02-28')).toBe(true)
    expect(isIsoDate('2026-02-30')).toBe(false)
    expect(isIsoDate('26-02-28')).toBe(false)
    expect(isoDate(new Date('2026-12-07T23:00:00Z'))).toBe('2026-12-07')
    expect(isRunbookCode('')).toBe(true)
    expect(isRunbookCode('data-feed-failure')).toBe(true)
    expect(isRunbookCode('Has Space')).toBe(false)
  })
})
