import { describe, expect, it } from 'vitest'
import { helpFor, PAGE_BLURBS, PREVIEWS, previewFacts } from './livingCopy'

const profile = { firstName: 'Maya', propertyName: 'Harborstone', propertyCode: 'E-001', unitCode: '2B', leaseStart: '2027-01-01', leaseEnd: '2027-12-31', moveInDate: '2027-01-02', daysToMoveIn: 2, daysToLeaseEnd: 360 }

describe('previewFacts', () => {
  it('reads the resident\'s own dates from what the server sent', () => {
    expect(previewFacts(['home', 'moveIn', 'moveInCountdown'], profile)).toEqual([
      { label: 'Your home', value: 'Harborstone, unit 2B' },
      { label: 'Move-in date', value: '2 January 2027' },
      { label: 'Move-in', value: 'in 2 days' },
    ])
  })
})

describe('previews', () => {
  it('describe what a page will do, never claim that it does', () => {
    for (const [key, spec] of Object.entries(PREVIEWS)) {
      expect(spec.willDo.length, key).toBeGreaterThan(1)
      expect(spec.intro, key).toMatch(/will/)
      expect(PAGE_BLURBS[key], key).toBeTruthy()
    }
  })
})

describe('helpFor', () => {
  it('uses the frame text, then the page description, then a plain default', () => {
    expect(helpFor('/living', undefined)).toMatch(/Home/)
    expect(helpFor('/living/daily/pay', 'balance')).toBe(PAGE_BLURBS.balance)
    expect(helpFor('/living/x/y', undefined)).toMatch(/current lease phase/)
  })
})
