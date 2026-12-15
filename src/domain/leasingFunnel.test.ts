import { describe, expect, it } from 'vitest'
import { followUpLabel, funnelSummary, measureCounts, measureValue, moreWaitingNote, scorecardHeading, shortDate, workSummary } from './leasingFunnel'

describe('leasing funnel words', () => {
  it('says No data, never 0, for a measure with nothing to divide', () => {
    expect(measureValue({ value: null, status: 'UNAVAILABLE' })).toBe('No data')
    expect(measureValue({ value: 0, status: 'AVAILABLE' })).toBe('0%')
    expect(measureValue({ value: 33.3, status: 'AVAILABLE' })).toBe('33.3%')
  })

  it('shows the counts behind a figure', () => {
    expect(measureCounts({ numerator: 2, denominator: 6 })).toBe('2 of 6.')
    expect(measureCounts({ numerator: 0, denominator: 0 })).toBe('Nothing to measure yet.')
  })

  it('names a scorecard with its lead count', () => {
    expect(scorecardHeading({ name: 'Alpha', leads: 1 })).toBe('Alpha (1 lead)')
    expect(scorecardHeading({ name: 'Alpha', leads: 6 })).toBe('Alpha (6 leads)')
  })

  it('summarises the window and the response time', () => {
    expect(funnelSummary({ overall: { leads: 0 }, windowDays: 90, responseHours: 24 })).toBe('No leads were made in the last 90 days.')
    expect(funnelSummary({ overall: { leads: 18 }, windowDays: 90, responseHours: 24 })).toContain('within 24 hours')
  })

  it('summarises the waiting list', () => {
    expect(workSummary({ leadsWaiting: 0, toursWaiting: 0 })).toMatch(/^Nothing is waiting/)
    expect(workSummary({ leadsWaiting: 1, toursWaiting: 2 })).toBe('1 new lead to answer and 2 tours with no outcome.')
    expect(workSummary({ leadsWaiting: 3, toursWaiting: 0 })).toBe('3 new leads to answer.')
    expect(workSummary({ leadsWaiting: 1, toursWaiting: 1, questionsWaiting: 2 })).toBe('1 new lead to answer, 2 questions to answer and 1 tour with no outcome.')
  })

  it('notes when more are waiting than shown', () => {
    expect(moreWaitingNote(20, 20)).toBeNull()
    expect(moreWaitingNote(20, 31)).toBe('Showing the oldest 20 of 31.')
  })

  it('labels the follow-up choice', () => {
    expect(followUpLabel('PHONE')).toBe('Phone')
    expect(followUpLabel('NONE')).toBe('No follow-up')
  })

  it('reads only the date part of a date or date-time', () => {
    expect(shortDate('2026-12-14')).toBe('Dec 14')
    expect(shortDate('2026-12-14T23:30:00Z')).toBe('Dec 14')
  })
})
