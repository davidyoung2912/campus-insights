import { describe, expect, it } from 'vitest'
import { errorFor, referenceOf } from './errors'

describe('errorFor', () => {
  it('maps the server problem code first', () => {
    const e = errorFor(400, { code: 'rate_limited', title: 'Too many requests.', correlationId: '1b4e28ba-2fa1-11d2-883f-0016d3cca427' })
    expect(e.code).toBe('rateLimited')
    expect(e.retryable).toBe(true)
    expect(e.reference).toBe('1B4E28BA-2FA1-11D2-883F-0016D3CCA427')
  })

  it('falls back on the status', () => {
    expect(errorFor(401, null).code).toBe('unauthenticated')
    expect(errorFor(404, {}).code).toBe('notFound')
    expect(errorFor(503, undefined).code).toBe('server')
    expect(errorFor(418, 'text').code).toBe('invalid')
  })

  it('uses the correlation header when the body has none', () => {
    expect(errorFor(500, {}, 'abc-123').reference).toBe('ABC-123')
  })

  it('keeps field errors and drops anything that is not a list of strings', () => {
    const e = errorFor(400, { code: 'validation_failed', errors: { password: ['Required.'], odd: 'x' } })
    expect(e.fieldErrors).toEqual({ password: ['Required.'] })
    expect(errorFor(400, { code: 'validation_failed' }).fieldErrors).toBeUndefined()
  })
})

describe('referenceOf', () => {
  it('cleans and shortens', () => {
    expect(referenceOf('a b!c')).toBe('ABC')
    expect(referenceOf('x'.repeat(60))).toHaveLength(40)
    expect(referenceOf(5)).toBeUndefined()
    expect(referenceOf('!!!')).toBeUndefined()
  })
})
