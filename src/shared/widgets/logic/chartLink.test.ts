import { describe, expect, it } from 'vitest'
import { linkedIndex, NO_LINK, reduceLink, sameLabel } from './chartLink'

describe('chart link', () => {
  it('matches labels without case and on the name before a colon', () => {
    expect(sameLabel('Bay Court', 'bay court')).toBe(true)
    expect(sameLabel('Lease Offered: 290 completed', 'Lease Offered')).toBe(true)
    expect(sameLabel('A', 'B')).toBe(false)
    expect(sameLabel(null, 'A')).toBe(false)
  })
  it('previews on hover and clears when the pointer leaves', () => {
    const s = reduceLink(NO_LINK, { type: 'hover', label: 'Jan' })
    expect(s).toEqual({ label: 'Jan', pinned: false })
    expect(reduceLink(s, { type: 'hover', label: null })).toEqual(NO_LINK)
  })
  it('keeps a pinned label against hover, unpins on the same label, and clears', () => {
    const pinned = reduceLink(NO_LINK, { type: 'pin', label: 'Jan' })
    expect(pinned.pinned).toBe(true)
    expect(reduceLink(pinned, { type: 'hover', label: 'Feb' })).toBe(pinned)
    expect(reduceLink(pinned, { type: 'hover', label: null })).toBe(pinned)
    expect(reduceLink(pinned, { type: 'pin', label: 'JAN' })).toEqual(NO_LINK)
    expect(reduceLink(pinned, { type: 'pin', label: 'Feb' })).toEqual({ label: 'Feb', pinned: true })
    expect(reduceLink(pinned, { type: 'clear' })).toEqual(NO_LINK)
  })
  it('finds the linked index', () => {
    expect(linkedIndex({ label: 'feb', pinned: false }, ['Jan', 'Feb'])).toBe(1)
    expect(linkedIndex({ label: 'Mar', pinned: false }, ['Jan', 'Feb'])).toBeNull()
    expect(linkedIndex(NO_LINK, ['Jan'])).toBeNull()
  })
})
