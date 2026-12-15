import { describe, expect, it } from 'vitest'
import { acceptSchema, daysLeft, invitationNotice, serverFieldErrors } from './familyInvite'

const good = { displayName: 'Dana', password: 'a-long-enough-password', confirmPassword: 'a-long-enough-password', verificationCode: '246810', confirmed: true }

describe('the acceptance form', () => {
  it('accepts a complete form', () => expect(acceptSchema.safeParse(good).success).toBe(true))
  it('asks for a name, a long password, the code and the confirmation', () => {
    const r = acceptSchema.safeParse({ displayName: ' ', password: 'short', confirmPassword: 'short', verificationCode: '', confirmed: false })
    expect(r.success).toBe(false)
    const fields = r.success ? [] : r.error.issues.map((i) => i.path[0])
    expect(fields).toEqual(expect.arrayContaining(['displayName', 'password', 'verificationCode', 'confirmed']))
  })
  it('needs the two passwords to match, and says so on the second', () => {
    const r = acceptSchema.safeParse({ ...good, confirmPassword: 'something-else-entirely' })
    expect(r.success ? [] : r.error.issues.map((i) => i.path[0])).toEqual(['confirmPassword'])
  })
})

describe('the invitation notice', () => {
  it('lets only a pending invitation be accepted', () => {
    expect(invitationNotice('PENDING').open).toBe(true)
    for (const s of ['ACCEPTED', 'EXPIRED', 'REVOKED'] as const) expect(invitationNotice(s).open).toBe(false)
  })
  it('never blames the person and always says nothing was lost', () => {
    expect(invitationNotice('EXPIRED').body).toContain('Nothing was changed')
    expect(invitationNotice('REVOKED').body).toContain('Nothing was changed')
  })
})

describe('days left', () => {
  const now = new Date('2026-12-14T12:00:00Z')
  it('rounds up to whole days', () => expect(daysLeft('2026-12-16T00:00:00Z', now)).toBe(2))
  it('is never negative', () => expect(daysLeft('2026-12-01T00:00:00Z', now)).toBe(0))
})

describe('server field errors', () => {
  it('keeps the first message of each known field and ignores the rest', () => {
    expect(serverFieldErrors({ password: ['Use at least 12 characters.', 'x'], other: ['y'] })).toEqual({ password: 'Use at least 12 characters.' })
    expect(serverFieldErrors(undefined)).toEqual({})
  })
})
