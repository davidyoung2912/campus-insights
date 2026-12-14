import { describe, expect, it } from 'vitest'
import { describeView, viewContext } from './viewContext'

describe('viewContext', () => {
  it('carries the term type, comparison and trend window', () => {
    expect(viewContext({ termType: 'FALL', comparison: 'PRIOR_YEAR' }, 24)).toEqual({ termType: 'FALL', comparison: 'PRIOR_YEAR', trendMonths: 24 })
  })
  it('leaves out a trend window the server does not allow, and an unknown term type', () => {
    expect(viewContext({ termType: 'AUTUMN', comparison: 'NONE' }, 6)).toEqual({ comparison: 'NONE' })
  })
  it('is undefined when there is nothing to say', () => {
    expect(viewContext(null, null)).toBeUndefined()
  })
  it('says the same words as the server', () => {
    expect(describeView({ termType: 'FALL', comparison: 'PRIOR_YEAR', trendMonths: 24 })).toBe('Fall term, compared with the same point last year, trend charts show 24 months')
    expect(describeView({ comparison: 'NONE' })).toBe('no comparison')
    expect(describeView(undefined)).toBeNull()
  })
})
