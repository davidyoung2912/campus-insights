import { describe, expect, it } from 'vitest'
import { normaliseFilters, queryKeys } from './queryKeys'

const owner = { userId: 'u1', persona: 'ANALYST' }

describe('queryKeys', () => {
  it('starts every key with the user and persona', () => {
    for (const key of [queryKeys.me(owner), queryKeys.workspace(owner), queryKeys.filterContext(owner), queryKeys.analytics(owner, 'leasing.summary')]) {
      expect(key.slice(0, 4)).toEqual(['u', 'u1', 'p', 'ANALYST'])
    }
  })

  it('never lets two users or two personas share a key', () => {
    expect(queryKeys.me(owner)).not.toEqual(queryKeys.me({ ...owner, userId: 'u2' }))
    expect(queryKeys.me(owner)).not.toEqual(queryKeys.me({ ...owner, persona: null }))
    expect(queryKeys.me({ userId: 'u1', persona: null })[3]).toBe('default')
  })

  it('includes scope, term and filters, whatever order they were given in', () => {
    const a = queryKeys.analytics(owner, 'leasing.pace', { regionId: 'r', academicTermId: 't', comparison: 'PRIOR_YEAR' })
    const b = queryKeys.analytics(owner, 'leasing.pace', { comparison: 'PRIOR_YEAR', academicTermId: 't', regionId: 'r' })
    expect(a).toEqual(b)
    expect(a).not.toEqual(queryKeys.analytics(owner, 'leasing.pace', { regionId: 'r2', academicTermId: 't', comparison: 'PRIOR_YEAR' }))
  })

  it('treats an undefined or empty filter as absent', () => {
    expect(normaliseFilters({ regionId: undefined, propertyId: '', academicTermId: 't' })).toEqual({ academicTermId: 't' })
  })
})
