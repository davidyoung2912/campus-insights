import { describe, expect, it } from 'vitest'
import { slope } from './slope'

const mk = (id: string, ys: (number | null)[]) => ({ id, name: id, unit: 'COUNT', points: ys.map((y, i) => ({ x: `c${i}`, y, label: `P${i}` })) })

describe('slope', () => {
  it('joins two series per category with direction and signed change', () => {
    const s = slope([mk('before', [10, 20, 30]), mk('after', [15, 20, 25])], 300)
    expect(s?.rows.map((r) => r.direction)).toEqual(['up', 'flat', 'down'])
    expect(s?.rows[0].change).toBe('+5')
    expect(s?.rows[2].change).toBe('−5')
    expect(s?.rows[1].text).toContain('level')
  })
  it('is higher on the page for a larger value', () => {
    const s = slope([mk('a', [10, 40]), mk('b', [10, 40])], 300)
    expect(s?.rows[1].ya).toBeLessThan(s?.rows[0].ya ?? 0)
  })
  it('leaves out a category with a missing end and names it', () => {
    const s = slope([mk('a', [1, 2, 3]), mk('b', [2, null, 4])], 300)
    expect(s?.rows).toHaveLength(2)
    expect(s?.skipped).toEqual(['P1'])
  })
  it('needs two series on one unit and two usable categories', () => {
    expect(slope([mk('a', [1, 2])], 300)).toBeNull()
    expect(slope([mk('a', [1, 2]), { ...mk('b', [1, 2]), unit: 'PERCENT' }], 300)).toBeNull()
    expect(slope([mk('a', [1, null]), mk('b', [2, 3])], 300)).toBeNull()
  })
  it('keeps end labels apart', () => {
    const s = slope([mk('a', [10, 10.1, 10.2, 50]), mk('b', [10, 10.1, 10.2, 50])], 300)
    const ys = [...(s?.rows.map((r) => r.labelYa) ?? [])].sort((x, y) => x - y)
    for (let i = 1; i < ys.length; i++) expect(ys[i] - ys[i - 1]).toBeGreaterThanOrEqual(13.99)
  })
})
