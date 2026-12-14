import { describe, expect, it } from 'vitest'
import { starterChips } from './starters'

const built = (text: string, propertyId?: string) => ({ text, propertyId, rule: 'A rule.' })

describe('starterChips', () => {
  it('keeps the fixed starters as they were when nothing is built', () => {
    expect(starterChips(['a', 'b', 'c', 'd'], undefined).map((c) => c.text)).toEqual(['a', 'b', 'c', 'd'])
    expect(starterChips(['a'], []).map((c) => c.text)).toEqual(['a'])
  })
  it('puts built questions first, with their property and reason, and fills the rest from the fixed text', () => {
    const chips = starterChips(['a', 'b', 'c'], [built('x', 'p1')])
    expect(chips.map((c) => c.text)).toEqual(['x', 'a', 'b'])
    expect(chips[0]).toEqual({ text: 'x', propertyId: 'p1', reason: 'A rule.' })
    expect(chips[1].reason).toBeUndefined()
  })
  it('never shows more than three or repeats a question', () => {
    expect(starterChips(['a', 'b'], [built('x'), built('y'), built('z'), built('w')]).map((c) => c.text)).toEqual(['x', 'y', 'z'])
    expect(starterChips(['x', 'b'], [built('x')]).map((c) => c.text)).toEqual(['x', 'b'])
  })
})
