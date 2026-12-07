import { describe, expect, it } from 'vitest'
import type { ChartSeriesInput } from './chart'
import { flowLayout } from './sankey'

const s = (id: string, ys: (number | null)[]): ChartSeriesInput => ({ id, name: id, unit: 'COUNT', points: ys.map((y, i) => ({ x: `c${i}`, y })) })

describe('flowLayout', () => {
  it('makes one link per positive source and outcome pair and conserves the total', () => {
    const f = flowLayout([s('leased', [5, 0]), s('lost', [15, 10])], 600, 200)!
    expect(f.links).toHaveLength(3)
    expect(f.total).toBe(30)
    expect(f.nodes.filter((n) => n.side === 'source').map((n) => n.value)).toEqual([20, 10])
  })
  it('leaves out a missing or zero value and a node with no flow', () => {
    const f = flowLayout([s('a', [null, 4]), s('b', [0, 6])], 600, 200)!
    expect(f.links.map((l) => l.label)).toEqual(['c1 to a', 'c1 to b'])
    expect(f.nodes.map((n) => n.label)).toEqual(['c1', 'a', 'b'])
  })
  it('is null with nothing to flow', () => {
    expect(flowLayout([s('a', [null, 0])], 600, 200)).toBeNull()
  })
})
