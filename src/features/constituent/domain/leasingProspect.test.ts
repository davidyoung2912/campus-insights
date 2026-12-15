import { describe, expect, it } from 'vitest'
import { codeSchema, contactSchema, formatDay, handoffTone, leadLine, PROSPECT_LIVE_PAGES, savedSummary, serverProspectErrors, verificationSummary } from './leasingProspect'
import { isLivePage } from './familyTasks'

describe('verification code', () => {
  it('needs exactly six digits', () => {
    expect(codeSchema.safeParse({ code: '123456' }).success).toBe(true)
    expect(codeSchema.safeParse({ code: ' 123456 ' }).success).toBe(true)
    for (const bad of ['', '12345', '1234567', '12a456']) expect(codeSchema.safeParse({ code: bad }).success).toBe(false)
  })
})

describe('contact choices', () => {
  it('needs consent and, for a call, a phone number', () => {
    expect(contactSchema.safeParse({ followUp: 'EMAIL', phone: '', consent: true }).success).toBe(true)
    expect(contactSchema.safeParse({ followUp: 'EMAIL', phone: '', consent: false }).success).toBe(false)
    expect(contactSchema.safeParse({ followUp: 'PHONE', phone: '', consent: true }).success).toBe(false)
    expect(contactSchema.safeParse({ followUp: 'PHONE', phone: '555 010 2030', consent: true }).success).toBe(true)
    expect(contactSchema.safeParse({ followUp: 'NONE', phone: '12', consent: true }).success).toBe(false)
  })
})

describe('words', () => {
  it('says whether the address is verified', () => {
    expect(verificationSummary({ emailVerified: true, emailMasked: 't***@x.test' })).toBe('t***@x.test is verified.')
    expect(verificationSummary({ emailVerified: false, emailMasked: 't***@x.test' })).toContain('not verified yet')
  })
  it('counts saved places', () => {
    expect(savedSummary({ saved: [], maxSaved: 5 })).toBe('You have not saved a place yet.')
    expect(savedSummary({ saved: [{ propertyId: 'a', propertyName: 'A', savedAtUtc: '2026-12-01T00:00:00Z' }], maxSaved: 5 })).toBe('1 of 5 places saved.')
  })
  it('words an earlier lead with its choice and wording', () => {
    const line = leadLine({ propertyName: 'Fall House', createdAtUtc: '2026-11-20T00:00:00Z', followUp: 'EMAIL', consentVersion: 'LSG-CONSENT-1' })
    expect(line).toContain('Fall House')
    expect(line).toContain('20 Nov 2026')
    expect(line).toContain('Email me')
    expect(line).toContain('LSG-CONSENT-1')
  })
  it('formats a day without the time zone moving it', () => {
    expect(formatDay('2026-12-01')).toBe('1 Dec 2026')
    expect(formatDay('nonsense')).toBe('nonsense')
  })
  it('tones the application status', () => {
    expect(handoffTone('LEASE_SIGNED')).toBe('good')
    expect(handoffTone('WITHDRAWN')).toBe('bad')
    expect(handoffTone('HANDED_OFF')).toBe('neutral')
  })
  it('keeps the first field message per field', () => {
    expect(serverProspectErrors({ code: ['Wrong.', 'Other.'], phone: [] })).toEqual({ code: 'Wrong.' })
    expect(serverProspectErrors(undefined)).toEqual({})
  })
})

describe('live pages', () => {
  it('are the Apply tab pages and are known to the page router', () => {
    for (const p of PROSPECT_LIVE_PAGES) { const [app, tab, page] = p.split('/'); expect(isLivePage(app!, tab!, page!)).toBe(true) }
  })
})
