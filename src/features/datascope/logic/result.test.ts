import { describe, expect, it } from 'vitest'
import type { DataScopeResult } from '../../../shared/api/types'
import { cellText, parentIds, toChart, visibleRows, type Row } from './result'
import type { Dataset } from './types'

const row = (keys: string[], value: number | null): Row => ({ depth: keys.length, path: keys.map((key) => ({ key, label: key })), isOther: false, cells: [], total: [{ value }] })
const rows = [row(['a'], 3), row(['a', 'x'], 1), row(['a', 'y'], 2), row(['b'], null)]
const dataset = { code: 'WORK', label: 'Work', description: '', defaultBasis: 'OPENED', bases: ['OPENED'], dimensions: [{ code: 'CATEGORY', label: 'Category', group: 'WHAT', kind: 'CODE', synonyms: [] }], measures: [{ code: 'ORDERS', label: 'Work orders', unit: 'COUNT', better: 'NONE', addsUp: true, formula: '', comparable: true }], monthGrain: false, compares: [], lenses: [] } as Dataset
const result = { rows, rowFields: ['CATEGORY'], columnFields: [], columns: [], columnTotals: [], measures: dataset.measures } as unknown as DataScopeResult

describe('reading a result', () => {
  it('hides what is under a closed row', () => {
    expect(visibleRows(rows, new Set(['a'])).map((v) => v.row.path.length)).toEqual([1, 1])
    expect(visibleRows(rows, new Set())).toHaveLength(4)
    expect(parentIds(rows)).toEqual(['a'])
  })
  it('never writes a missing value as zero', () => {
    expect(cellText({ value: null, reason: 'ZeroDenominator' }, 'DAYS')).not.toContain('0')
    expect(cellText({ value: 0 }, 'COUNT')).toBe('0')
    expect(cellText({ value: null, reason: 'MixedCurrency' }, 'CURRENCY')).toBe('Mixed currencies')
  })
  it('charts the first row level and keeps a gap as a gap', () => {
    const c = toChart(result, dataset, 0)!
    expect(c.series[0]!.points.map((p) => p.y)).toEqual([3, null])
    expect(c.title).toBe('Work orders by Category')
    expect(c.widgetType).toBe('BAR')
  })
  it('puts time columns along the axis', () => {
    const cross = { ...result, columnFields: ['MONTH'], columns: [{ path: [{ key: '2026-01', label: '2026-01' }], isOther: false }], columnTotals: [[{ value: 3 }]] } as unknown as DataScopeResult
    const c = toChart(cross, dataset, 0)!
    expect(c.widgetType).toBe('LINE')
    expect(c.series.map((s) => s.name)).toEqual(['a', 'b'])
  })
})
