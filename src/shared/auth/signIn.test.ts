import { describe, expect, it } from 'vitest'
import { signInErrorMessage, signInSchema } from './signIn'

describe('signInSchema', () => {
  it('accepts a user name and password and trims the identifier', () => {
    const r = signInSchema.safeParse({ identifier: '  demo.analyst ', password: 'x', remember: true })
    expect(r.success).toBe(true)
    if (r.success) expect(r.data.identifier).toBe('demo.analyst')
  })

  it('asks for each missing half', () => {
    const r = signInSchema.safeParse({ identifier: '   ', password: '', remember: false })
    expect(r.success).toBe(false)
    if (!r.success) {
      const byField = Object.fromEntries(r.error.issues.map((i) => [String(i.path[0]), i.message]))
      expect(byField.identifier).toMatch(/Enter your email/)
      expect(byField.password).toBe('Enter your password.')
    }
  })

  it('refuses absurd lengths', () => {
    expect(signInSchema.safeParse({ identifier: 'a'.repeat(255), password: 'x', remember: false }).success).toBe(false)
    expect(signInSchema.safeParse({ identifier: 'a', password: 'x'.repeat(201), remember: false }).success).toBe(false)
  })
})

describe('signInErrorMessage', () => {
  it('never says which half was wrong', () => {
    expect(signInErrorMessage('badCredentials')).toMatch(/email address, user name or password/)
  })
  it('says something distinct for every code', () => {
    const codes = ['badCredentials', 'rateLimited', 'offline', 'invalid', 'unavailable', 'wrongProduct'] as const
    expect(new Set(codes.map((c) => signInErrorMessage(c))).size).toBe(codes.length)
  })
  it('names the other product when an account belongs to it', () => {
    expect(signInErrorMessage('wrongProduct', 'insights')).toMatch(/Campus Living/)
    expect(signInErrorMessage('wrongProduct', 'living')).toMatch(/Campus Insights/)
    expect(signInErrorMessage('wrongProduct', 'crew')).toMatch(/different Campus app/)
  })
})
