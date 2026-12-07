import { describe, expect, it } from 'vitest'
import { sunburst } from './sunburst'

const rows = [
  { group: 'A', part: '1BR', value: 30 }, { group: 'A', part: '2BR', value: 10 },
  { group: 'B', part: '1BR', value: 60 }, { group: 'B', part: '3BR', value: 0 },
]
describe('sunburst', () => {
  it('makes one outer arc per group and one inner arc per positive part, with shares of the whole', () => {
    const a = sunburst(rows, 100)!
    expect(a.filter((x) => x.depth === 1).map((x) => [x.label, x.share])).toEqual([['A', 0.4], ['B', 0.6]])
    expect(a.filter((x) => x.depth === 2).map((x) => `${x.group}/${x.label}`)).toEqual(['A/1BR', 'A/2BR', 'B/1BR'])
    expect(a.every((x) => x.path.startsWith('M'))).toBe(true)
  })
  it('is null when nothing is positive', () => {
    expect(sunburst([{ group: 'A', part: 'x', value: 0 }], 100)).toBeNull()
    expect(sunburst([], 100)).toBeNull()
  })
})
