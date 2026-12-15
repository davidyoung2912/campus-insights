import { describe, expect, it } from 'vitest'
import { coverageSummary, documentTone, offerSummary, rosterSummary, stateTone } from './crewCompany'

describe('crew company words', () => {
  it('tones follow the state', () => {
    expect(stateTone('ACTIVE')).toBe('good')
    expect(stateTone('SUSPENDED')).toBe('bad')
    expect(stateTone('EXPIRED')).toBe('warn')
    expect(documentTone('VALID')).toBe('good')
    expect(documentTone('ENDING_SOON')).toBe('warn')
    expect(documentTone('EXPIRED')).toBe('bad')
    expect(documentTone('MISSING')).toBe('bad')
  })
  it('says why new work is blocked', () => {
    expect(offerSummary({ canBeAssigned: true, blockReason: null })).toBe('New work can be offered to you.')
    expect(offerSummary({ canBeAssigned: false, blockReason: 'Your company is suspended.' })).toBe('Your company is suspended.')
  })
  it('counts approved properties and assignable workers', () => {
    expect(coverageSummary([])).toBe('No properties are approved yet.')
    expect(coverageSummary([{ approved: true }, { approved: false }])).toBe('1 of 2 approved')
    expect(rosterSummary([{ canBeAssigned: true }, { canBeAssigned: false }, { canBeAssigned: true }])).toBe('2 of 3 can be offered new work')
  })
})
