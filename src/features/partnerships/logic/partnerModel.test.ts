import { describe, expect, it } from 'vitest'
import { deliveredText, isIsoDate, issueProblems, packCompletion, packStatusText } from './partnerModel'

describe('partner model', () => {
  it('words pack status and completion', () => {
    expect(packStatusText('APPROVED')).toBe('approved')
    expect(packStatusText('DRAFT')).toMatch(/waiting/)
    expect(packCompletion(4, 3)).toBe('3 of 4 obligations completed in the period (75%).')
    expect(packCompletion(0, 0)).toMatch(/No obligation/)
  })
  it('validates dates', () => {
    expect(isIsoDate('2026-12-31')).toBe(true)
    expect(isIsoDate('2026-02-30')).toBe(false)
    expect(isIsoDate('31/12/2026')).toBe(false)
  })
  it('checks the issue form', () => {
    expect(issueProblems({ title: 'Evidence late', severity: 'HIGH', due: '' }, '2026-12-07')).toEqual({})
    expect(issueProblems({ title: ' ', severity: 'LOW', due: 'x' }, '2026-12-07')).toHaveProperty('title')
    expect(issueProblems({ title: 't', severity: 'LOW', due: 'x' }, '2026-12-07')).toHaveProperty('due')
    expect(issueProblems({ title: 't', severity: 'LOW', due: '2026-12-01' }, '2026-12-07').due).toMatch(/past/)
  })
  it('shows a dash when nothing is committed', () => {
    expect(deliveredText(0.5)).toBe('50%')
    expect(deliveredText(null)).toBe('–')
  })
})
