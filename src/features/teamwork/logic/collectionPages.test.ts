import { describe, expect, it } from 'vitest'
import { isShareRoute } from '../../../shared/share/shareRoutes'
import { COLLECTION_PAGES, roleLabel } from './collectionPages'

describe('collection pages', () => {
  it('offers only routes that can be shared', () => {
    expect(COLLECTION_PAGES.filter((p) => !isShareRoute(p.route))).toEqual([])
  })
  it('names a role', () => {
    expect(roleLabel('FACILITIES')).toBe('Facilities')
    expect(roleLabel('SOME_ROLE')).toBe('some role')
  })
})
