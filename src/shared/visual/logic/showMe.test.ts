import { describe, expect, it } from 'vitest'
import { choose, nextIndex, togglePin, NOTHING } from './select'
import { factsFromMarks, showMePoints, FACT_KINDS, SHOW_ME_MAX, type Fact } from './showMe'

const facts: Fact[] = [
  { markId: 'd', kind: 'done', name: 'Deposit' }, { markId: 'n', kind: 'next', name: 'Keys', date: '2027-01-04' },
  { markId: 'o2', kind: 'overdue', name: 'Fee', date: '2026-12-10' }, { markId: 's', kind: 'due-soon', name: 'Rent', date: '2026-12-31' },
  { markId: 'o1', kind: 'overdue', name: 'Utilities', date: '2026-12-01' }, { markId: 'c', kind: 'current', name: 'Daily life' },
]

describe('show me', () => {
  it('orders overdue, due soon, here, next, done, and caps the walk', () => {
    const points = showMePoints(facts)
    expect(points.map((p) => p.markId)).toEqual(['o1', 'o2', 's', 'c', 'n'])
    expect(points).toHaveLength(SHOW_ME_MAX)
    expect(points[0]!.text).toBe('Utilities is overdue. It was due 1 Dec.')
  })
  it('keeps to states, dates and names: no cause, promise, total or model wording', () => {
    for (const kind of FACT_KINDS) {
      const [point] = showMePoints([{ markId: 'x', kind, name: 'Item', date: '2026-12-01' }])
      expect(point!.text).not.toMatch(/because|will|should|total|average|\bAI\b|language model/i)
    }
  })
  it('takes facts from mark states, never from hidden values or against the server word', () => {
    expect(factsFromMarks([
      { id: 'a', label: 'A', state: 'bad' }, { id: 'b', label: 'B', state: 'bad', hidden: true },
      { id: 'c', label: 'C', state: 'bad', stateText: 'Declined' }, { id: 'd', label: 'D', state: 'later' },
    ]).map((f) => f.markId)).toEqual(['a'])
  })
})

describe('choosing marks', () => {
  it('pins at most two', () => {
    const s = ['a', 'b', 'c'].reduce(togglePin, NOTHING)
    expect(s.pinned).toEqual(['b', 'c'])
    expect(togglePin(s, 'b').pinned).toEqual(['c'])
    expect(choose(s, 'a').chosen).toBe('a')
  })
  it('moves with the arrows and stops at the ends', () => {
    expect(nextIndex('ArrowRight', 0, 3)).toBe(1)
    expect(nextIndex('ArrowDown', 2, 3)).toBe(2)
    expect(nextIndex('ArrowLeft', 0, 3)).toBe(0)
    expect(nextIndex('End', 0, 3)).toBe(2)
    expect(nextIndex('a', 0, 3)).toBeNull()
    expect(nextIndex('Home', 0, 0)).toBeNull()
  })
})
