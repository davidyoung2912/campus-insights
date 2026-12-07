import { describe, expect, it } from 'vitest'
import { ApiError } from './errors'
import { shouldRetry } from './queryClient'

describe('shouldRetry', () => {
  it('retries a retryable failure at most twice', () => {
    expect(shouldRetry(0, new ApiError('network'))).toBe(true)
    expect(shouldRetry(1, new ApiError('server'))).toBe(true)
    expect(shouldRetry(2, new ApiError('server'))).toBe(false)
  })
  it('does not retry a refusal, a missing item, a rate limit or an unknown error', () => {
    for (const code of ['forbidden', 'notFound', 'invalid', 'unauthenticated', 'rateLimited'] as const) expect(shouldRetry(0, new ApiError(code))).toBe(false)
    expect(shouldRetry(0, new Error('x'))).toBe(false)
  })
})
