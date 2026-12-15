import { describe, expect, it } from 'vitest'
import { inviteLink, offerProblems, revokeAction, statusLabel } from './familyInvitations'

describe('the offer form', () => {
  const ok = { residentAccountCode: 'RA-0001', relationshipCode: 'GUARANTOR', inviteeEmail: 'dana@example.com' }
  it('accepts a complete offer', () => expect(offerProblems(ok)).toEqual({}))
  it('names each missing or wrong field', () => {
    expect(Object.keys(offerProblems({ residentAccountCode: ' ', relationshipCode: 'ADMIN', inviteeEmail: 'nope' })).sort()).toEqual(['inviteeEmail', 'relationshipCode', 'residentAccountCode'])
  })
})

describe('the link and the row', () => {
  it('joins the site address and the relative link without a double slash', () => expect(inviteLink('https://x.test/', '/family/invite/abc')).toBe('https://x.test/family/invite/abc'))
  it('labels every state', () => expect((['PENDING', 'ACCEPTED', 'EXPIRED', 'REVOKED'] as const).map(statusLabel)).toEqual(['Open', 'Accepted', 'Expired', 'Revoked']))
  it('lets only open and accepted rows be revoked', () => {
    expect(revokeAction('PENDING')?.label).toBe('Withdraw')
    expect(revokeAction('ACCEPTED')?.label).toBe('End relationship')
    expect(revokeAction('EXPIRED')).toBeNull()
    expect(revokeAction('REVOKED')).toBeNull()
  })
})
