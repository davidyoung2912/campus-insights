import { describe, expect, it } from 'vitest'
import { comparisonBasis } from './chartBasis'
import { chartInsights } from './chartInsight'

const line = (id: string, name: string, ys: (number | null)[], unit = 'PERCENT') => ({ id, name, unit, points: ys.map((y, i) => ({ x: `2026-${String(i + 8).padStart(2, '0')}`, y, label: `M${i + 8}` })) })

describe('comparisonBasis', () => {
  it('states the gap and each change as separate, named facts', () => {
    const b = comparisonBasis([line('t', 'This term', [0.9, 0.94, 0.95]), line('l', 'Last term', [0.95, 0.96, 0.96])])
    expect(b?.gap).toBe(-0.01)
    expect(b?.text).toBe('At M10, This term is 1.0 points behind Last term (95.0% against 96.0%). Since M9, This term is up 1.0 points and Last term is unchanged. The gap has narrowed by 1.0 points.')
  })
  it('does not call a gap good, bad or caused', () => {
    const t = comparisonBasis([line('t', 'A', [0.5, 0.6]), line('l', 'B', [0.4, 0.5])])?.text ?? ''
    expect(t).toContain('ahead of')
    expect(t).not.toMatch(/good|bad|because|due to|problem/i)
  })
  it('says level when the values match', () => {
    expect(comparisonBasis([line('t', 'A', [0.5, 0.6]), line('l', 'B', [0.4, 0.6])])?.text).toMatch(/^At M9, A and B are level/)
  })
  it('notes when the order has swapped', () => {
    expect(comparisonBasis([line('t', 'A', [0.4, 0.6]), line('l', 'B', [0.5, 0.5])])?.text).toContain('swapped since M8')
  })
  it('uses only points where both have a value, never zero', () => {
    const b = comparisonBasis([line('t', 'A', [0.5, 0.6, null]), line('l', 'B', [0.4, 0.5, 0.7])])
    expect(b?.at).toBe('M9')
  })
  it('states the gap alone when there is one common point, and writes non-percent in the unit', () => {
    expect(comparisonBasis([line('t', 'A', [null, 5], 'COUNT'), line('l', 'B', [3, 3], 'COUNT')])?.text).toBe('At M9, A is 2 ahead of B (5 against 3).')
  })
  it('has no basis for other shapes', () => {
    expect(comparisonBasis([line('t', 'A', [1, 2])])).toBeNull()
    expect(comparisonBasis([line('t', 'A', [1, 2], 'COUNT'), line('l', 'B', [1, 2], 'PERCENT')])).toBeNull()
    expect(comparisonBasis([line('t', 'A', [null, null]), line('l', 'B', [1, 2])])).toBeNull()
  })
  it('leads the chart observations for two series on a time axis', () => {
    const [first] = chartInsights('LINE', [line('t', 'This term', [0.9, 0.94, 0.95]), line('l', 'Last term', [0.95, 0.96, 0.96])])
    expect(first.text).toMatch(/^At M10, This term is 1\.0 points behind Last term/)
    expect(first.marks).toEqual([{ label: 'M10' }, { label: 'M9' }])
  })
})
