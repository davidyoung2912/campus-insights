import { describe, expect, it } from 'vitest'
import { canSeeSummary, countText, occupancyText } from './connectAgreements'

describe('connect property summary words', () => {
  it('opens only for an agreement in force that permits viewing the summary', () => {
    const e = [{ productCode: 'PROPERTY_SUMMARY', productTitle: '', actionCodes: ['VIEW'], actionTitles: [] }]
    expect(canSeeSummary({ inForce: true, entitlements: e })).toBe(true)
    expect(canSeeSummary({ inForce: false, entitlements: e })).toBe(false)
    expect(canSeeSummary({ inForce: true, entitlements: [{ ...e[0]!, productCode: 'SCORECARD' }] })).toBe(false)
  })
  it('says a hidden count plainly and formats a shown one', () => {
    expect(countText({ value: 1250, suppressed: false }, 5)).toBe('1,250')
    expect(countText({ value: null, suppressed: true }, 5)).toBe('Fewer than 5, or hidden')
  })
  it('rounds the ratio and explains a hidden one', () => {
    expect(occupancyText(0.8349, 5)).toBe('83%')
    expect(occupancyText(null, 5)).toContain('fewer than 5')
  })
})
