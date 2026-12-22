import { describe, expect, it } from 'vitest'
import { closingLine, decisionLine, earlyLine, groupLine, rentChange } from './renewal'

const offer = { earlyBy: '2026-12-30', earlyDaysLeft: 9, earlyRent: 816, standardRent: 836 }

describe('renewal words', () => {
  it('counts down to the closing date', () => {
    expect(closingLine('OPEN', '2027-01-30', 40)).toContain('in 40 days')
    expect(closingLine('OPEN', '2027-01-30', 1)).toContain('in 1 day.')
    expect(closingLine('DECIDED', '2027-01-30', 0)).toContain('closes today')
    expect(closingLine('CLOSED', '2027-01-30', 0)).toContain('closed on')
  })
  it('says which rate applies', () => {
    expect(earlyLine(offer, '2026-12-21')).toContain('9 days left')
    expect(earlyLine({ ...offer, earlyDaysLeft: 0 }, '2026-12-30')).toContain('last day')
    expect(earlyLine(offer, '2026-12-31')).toContain('$836.00')
  })
  it('compares a rent with the current one', () => {
    expect(rentChange(816, 800)).toBe('$816.00 a month, $16.00 more than now')
    expect(rentChange(800, 800)).toContain('the same as now')
    expect(rentChange(780, 800)).toContain('less than now')
    expect(rentChange(null, 800)).toBe('No new rent')
  })
  it('repeats the answer and counts the household', () => {
    expect(decisionLine({ answer: 'LEAVE', answerLabel: 'Move out when my lease ends', monthlyRent: null, reason: null, decidedOn: '2026-12-21' })).toBe('You answered "Move out when my lease ends" on 2026-12-21.')
    expect(groupLine(2, 4)).toBe('2 of 4 in your household have answered.')
    expect(groupLine(0, 1)).toContain('not answered')
  })
})
