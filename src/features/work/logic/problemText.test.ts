import { describe, expect, it } from 'vitest'
import { ApiError } from '../../../shared/api/errors'
import { problemText, referenceOfError } from './problemText'

describe('problemText', () => {
  it('says what happened, what is safe and what next', () => {
    expect(problemText(new ApiError('offline'), 'the change')).toMatch(/offline.*Nothing was saved/)
    expect(problemText(new ApiError('forbidden'), 'x')).toMatch(/permission.*Nothing was changed/)
    expect(problemText(new Error('boom'), 'the change')).toMatch(/Something went wrong/)
  })
  it('hands back the reference only from an ApiError', () => {
    expect(referenceOfError(new ApiError('server', { reference: 'ABC' }))).toBe('ABC')
    expect(referenceOfError(new Error('x'))).toBeUndefined()
  })
})
