import { describe, expect, it } from 'vitest'
import { controlPoints, dayText, formSummary, formTable, grid, paretoRows, rangeRows, stateOf, steps, timeline } from './forms'

const s = (points: { x: string; y: number | null; low?: number; high?: number; label?: string }[], id = 'a') => ({ id, name: id, unit: 'COUNT', points })

describe('chart forms', () => {
  it('orders a Pareto and runs its share, leaving out nothing-values', () => {
    const rows = paretoRows(s([{ x: 'b', y: 20 }, { x: 'a', y: 70 }, { x: 'c', y: 10 }, { x: 'd', y: null }]))
    expect(rows.map((r) => r.label)).toEqual(['a', 'b', 'c'])
    expect(rows.map((r) => r.running)).toEqual([0.7, 0.9, 1])
  })
  it('puts ranges on one scale and drops a row without both ends', () => {
    const rows = rangeRows(s([{ x: 'a', y: 5, low: 0, high: 10 }, { x: 'b', y: 15, low: 10, high: 20 }, { x: 'c', y: 1, low: 1 }]))
    expect(rows.map((r) => [r.lowAt, r.midAt, r.highAt])).toEqual([[0, 0.25, 0.5], [0.5, 0.75, 1]])
  })
  it('keeps a middle value outside its own range on the scale', () => {
    const [row] = rangeRows(s([{ x: 'a', y: 20, low: 0, high: 10 }]))
    expect([row!.highAt, row!.midAt]).toEqual([0.5, 1])
  })
  it('reads timeline days as dates', () => {
    const t = timeline(s([{ x: 'a', y: 10, low: 20_000, high: 20_010 }]))
    expect(dayText(0)).toBe('1970-01-01')
    expect(t.rows[0]).toMatchObject({ left: 0, width: 1 })
  })
  it('grades a grid on one scale across rows', () => {
    const g = grid([s([{ x: 'x', y: 0 }]), s([{ x: 'x', y: 10 }], 'b')])
    expect(g.rows.map((r) => r.cells[0]!.level)).toEqual([0, 1])
  })
  it('marks a period outside its band', () => {
    const points = controlPoints(s([{ x: 'Jan', y: 5, low: 4, high: 6 }, { x: 'Feb', y: 9, low: 4, high: 6 }, { x: 'Mar', y: null, low: 4, high: 6 }]))
    expect(points.map((p) => p.outside)).toEqual([false, true, false])
    expect(formSummary('CONTROL', 'Use', [s([{ x: 'Feb', y: 9, low: 4, high: 6 }])])).toContain('1 periods are outside')
  })
  it('draws a bridge on one scale from zero', () => {
    const rows = steps(s([{ x: 'Before', y: 100, low: 0, high: 100 }, { x: 'Price', y: -25, low: 75, high: 100 }]))
    expect(rows.map((r) => [r.left, r.width, r.down])).toEqual([[0, 1, false], [0.75, 0.25, true]])
  })
  it('says states in words in the table', () => {
    expect(stateOf(null).word).toBe('Not applicable')
    expect(formTable('STACK', [s([{ x: '1', y: 0, label: 'Unit 101' }])]).rows).toEqual([['a', 'Unit 101', 'Problem']])
    expect(formTable('STATUS', [s([{ x: 'Accruals', y: 2, label: 'Done 3 Dec' }])]).rows).toEqual([['a', 'Done 3 Dec']])
  })
})
