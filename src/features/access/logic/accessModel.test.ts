import { describe, expect, it } from 'vitest'
import { delegationProblems, domainText, expiryInstant, flagText, isIsoDate, statusView } from './accessModel'

const ok = { delegate: 'a', scope: 'region:b', reason: 'Covering for planned leave', expires: '2026-12-20' }

describe('access model', () => {
  it('accepts a complete request', () => expect(delegationProblems(ok, '2026-12-07')).toEqual({}))
  it('names each missing field', () => {
    const p = delegationProblems({ delegate: '', scope: '', reason: 'short', expires: '' }, '2026-12-07')
    expect(Object.keys(p).sort()).toEqual(['delegate', 'expires', 'reason', 'scope'])
  })
  it('limits the expiry to after today and within 30 days', () => {
    expect(delegationProblems({ ...ok, expires: '2026-12-07' }, '2026-12-07').expires).toMatch(/after today/)
    expect(delegationProblems({ ...ok, expires: '2027-01-06' }, '2026-12-07')).toEqual({})
    expect(delegationProblems({ ...ok, expires: '2027-01-07' }, '2026-12-07').expires).toMatch(/at most 30/)
  })
  it('checks real dates', () => {
    expect(isIsoDate('2026-02-30')).toBe(false)
    expect(expiryInstant('2026-12-20')).toBe('2026-12-20T23:59:59.000Z')
    expect(expiryInstant('soon')).toBeNull()
  })
  it('words statuses, flags and domains, and falls back to the code', () => {
    expect(statusView('REQUESTED').label).toBe('Waiting for approval')
    expect(statusView('X').label).toBe('X')
    expect(flagText('USER_INACTIVE')).toMatch(/90 days/)
    expect(domainText('INVESTOR')).toBe('Investors')
  })
})
