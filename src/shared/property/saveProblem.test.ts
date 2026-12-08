import { describe, expect, it } from 'vitest'
import { ApiError } from '../api/errors'
import { saveProblem } from './saveProblem'

describe('saveProblem', () => {
  it('uses the server’s field messages first', () => {
    expect(saveProblem(new ApiError('invalid', { fieldErrors: { amount: ['Enter an amount above zero.'] } }))).toBe('Enter an amount above zero.')
  })
  it('has words for a conflict and for anything unknown', () => {
    expect(saveProblem(new ApiError('conflict'))).toContain('already')
    expect(saveProblem(new Error('x'))).toContain('Nothing was changed')
  })
})
