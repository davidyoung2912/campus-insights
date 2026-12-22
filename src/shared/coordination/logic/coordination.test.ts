import { describe, expect, it } from 'vitest'
import { ApiError } from '../../api/errors'
import { coordinationProblem, placeRoute } from './coordination'

describe('coordination wording and routes', () => {
  it('says what the server said about a field', () => {
    expect(coordinationProblem(new ApiError('invalid', { fieldErrors: { title: ['Give it a title.'] } }))).toBe('Give it a title.')
    expect(coordinationProblem(new ApiError('offline'))).toMatch(/offline/)
  })

  it('names a duty place by code and the others by public id', () => {
    expect(placeRoute({ kind: 'DUTY', dutyCode: 'TURNS' })).toBe('/work/places/duty/TURNS')
    expect(placeRoute({ kind: 'PROPERTY', id: 'abc' })).toBe('/work/places/property/abc')
  })
})
