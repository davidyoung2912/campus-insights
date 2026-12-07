import { describe, expect, it } from 'vitest'
import { addItem, emptyPack, MAX_ITEMS, packProblems, removeItem, setItem, viewText } from './meetingsModel'

const good = { title: 'Monday review', cadence: 'WEEKLY', next: '2026-12-14', items: [{ title: 'Occupancy', route: '/performance' }] }

describe('meetings model', () => {
  it('accepts a complete pack', () => expect(packProblems(good, '2026-12-07')).toEqual({}))
  it('names each problem', () => {
    expect(Object.keys(packProblems(emptyPack(), '2026-12-07')).sort()).toEqual(['items', 'next', 'title'])
    expect(packProblems({ ...good, next: '2026-12-01' }, '2026-12-07').next).toMatch(/past/)
    expect(packProblems({ ...good, items: [{ title: 'x', route: '' }] }, '2026-12-07').items).toMatch(/view/)
    expect(packProblems({ ...good, items: [] }, '2026-12-07').items).toMatch(/at least one/)
  })
  it('adds up to the limit and keeps one item', () => {
    let items = emptyPack().items
    for (let i = 0; i < 20; i++) items = addItem(items)
    expect(items).toHaveLength(MAX_ITEMS)
    expect(removeItem([{ title: 'a', route: '/' }], 0)).toHaveLength(1)
    expect(removeItem([{ title: 'a', route: '/' }, { title: 'b', route: '/' }], 0)[0]?.title).toBe('b')
  })
  it('edits one item without changing the others', () => {
    const items = setItem([{ title: 'a', route: '' }, { title: 'b', route: '' }], 1, { route: '/finance' })
    expect(items[0]?.route).toBe('')
    expect(items[1]?.route).toBe('/finance')
  })
  it('words views', () => {
    expect(viewText('/finance')).toBe('Finance')
    expect(viewText(null)).toBe('')
  })
})
