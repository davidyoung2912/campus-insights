import { describe, expect, it } from 'vitest'
import { auditLine, demoStepLabel, depositLine, depositTone, needsAnswer } from './moveOut'

describe('move-out words', () => {
  it('says what is left on the self-audit and what it could cost', () => {
    expect(auditLine({ done: 6, total: 10, estimateOpen: 255 })).toContain('6 of 10 done.')
    expect(auditLine({ done: 10, total: 10, estimateOpen: 0 })).toBe('10 of 10 done. Nothing on this list is left.')
  })
  it('never treats a held amount as agreed', () => {
    expect(depositLine({ held: 600, agreed: 0, onHold: 145, toReturn: 455 }, false)).toContain('not treated as agreed')
    expect(depositLine({ held: 600, agreed: 85, onHold: 0, toReturn: 515 }, true)).toMatch(/^Returned to you/)
  })
  it('knows which lines still wait for an answer', () => {
    expect(needsAnswer({ status: 'SEEN' })).toBe(true)
    expect(needsAnswer({ status: 'DISPUTED' })).toBe(false)
    expect(depositTone('DISPUTED')).toBe('warning')
  })
  it('offers the demonstration step only when there is one', () => {
    expect(demoStepLabel({ keysReturned: false, refunded: false, bookings: [] })).toBeNull()
    expect(demoStepLabel({ keysReturned: false, refunded: false, bookings: [{ kind: 'KEYS', date: '2027-01-01', startMinute: 540 }] })).toMatch(/keys/i)
    expect(demoStepLabel({ keysReturned: true, refunded: true, bookings: [] })).toBeNull()
  })
})
