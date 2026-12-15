import { describe, expect, it } from 'vitest'
import { accessSummary, actionsText, agreementTone, reviewSummary } from './connectAgreements'

describe('connect agreements words', () => {
  it('chooses a tone from the state', () => {
    expect(agreementTone('ACTIVE')).toBe('good')
    expect(agreementTone('REVIEW_DUE')).toBe('warn')
    for (const s of ['REVIEW_OVERDUE', 'SUSPENDED', 'ENDED'] as const) expect(agreementTone(s)).toBe('bad')
  })
  it('says why nothing is shown, or how much is permitted', () => {
    expect(accessSummary({ inForce: false, reason: 'Suspended.', entitlements: [] })).toBe('Suspended.')
    expect(accessSummary({ inForce: false, reason: null, entitlements: [] })).toMatch(/Nothing/)
    expect(accessSummary({ inForce: true, reason: null, entitlements: [] })).toMatch(/no data product/)
    const e = { productCode: 'A', productTitle: 'A', actionCodes: [], actionTitles: [] }
    expect(accessSummary({ inForce: true, reason: null, entitlements: [e] })).toBe('1 data product is permitted for your role.')
    expect(accessSummary({ inForce: true, reason: null, entitlements: [e, e] })).toBe('2 data products are permitted for your role.')
  })
  it('lists actions in plain words', () => {
    expect(actionsText(['View', 'Comment', 'Submit evidence'])).toBe('View, comment, submit evidence')
    expect(actionsText([])).toBe('No actions')
  })
  it('names the review date', () => {
    const f = (d: string) => d
    expect(reviewSummary({ state: 'REVIEW_OVERDUE', nextReviewDate: '2026-11-24' }, f)).toBe('The access review was due 2026-11-24.')
    expect(reviewSummary({ state: 'REVIEW_DUE', nextReviewDate: '2027-01-01' }, f)).toBe('The access review is due 2027-01-01.')
    expect(reviewSummary({ state: 'ACTIVE', nextReviewDate: '2027-05-13' }, f)).toBe('Next access review 2027-05-13.')
  })
})
