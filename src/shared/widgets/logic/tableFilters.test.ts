import { describe, expect, it } from 'vitest'
import type { ColumnInput, Row } from './table'
import { exportViewJson, applyColumnFilters, canFilter, describeColumnFilters, distinctValues, filterKind, limitRows, sanitiseView, storedView, withColumnFilter, DEFAULT_VIEW } from './tableFilters'

const cols: ColumnInput[] = [
  { key: 's', label: 'Status', dataType: 'STATUS' }, { key: 'n', label: 'Cost', dataType: 'CURRENCY' }, { key: 'd', label: 'Due', dataType: 'DATE' }, { key: 'l', label: 'Open', dataType: 'LINK' },
]
const rows: Row[] = [
  { s: 'Open', n: 100, d: '2026-01-05' }, { s: 'Late', n: 500, d: '2026-02-10' }, { s: 'Open', n: null, d: '2026-03-01' }, { s: 'Done', n: 900, d: null },
]

describe('table filters', () => {
  it('picks a filter kind from the column type', () => {
    expect(cols.map(filterKind)).toEqual(['values', 'range', 'dates', null])
    expect(canFilter(rows, cols[0])).toBe(true)
    expect(canFilter(rows, cols[3])).toBe(false)
    expect(distinctValues(rows, cols[0])).toEqual(['Done', 'Late', 'Open'])
    expect(distinctValues([{ s: 'A' }, { s: 'A' }], cols[0])).toEqual([])
  })
  it('filters by values, range and dates, dropping rows with no value', () => {
    expect(applyColumnFilters(rows, cols, { s: { kind: 'values', values: ['Open'] } })).toHaveLength(2)
    expect(applyColumnFilters(rows, cols, { n: { kind: 'range', min: 200 } }).map((r) => r.n)).toEqual([500, 900])
    expect(applyColumnFilters(rows, cols, { n: { kind: 'range', max: 500 } }).map((r) => r.n)).toEqual([100, 500])
    expect(applyColumnFilters(rows, cols, { d: { kind: 'dates', from: '2026-02-01' } })).toHaveLength(2)
    expect(applyColumnFilters(rows, cols, { s: { kind: 'values', values: ['Open'] }, n: { kind: 'range', min: 1 } })).toHaveLength(1)
    expect(applyColumnFilters(rows, cols, {})).toHaveLength(4)
  })
  it('removes an emptied filter and describes the active ones', () => {
    const f = withColumnFilter({}, 'n', { kind: 'range', min: 200 })
    expect(describeColumnFilters(f, cols)).toBe('Cost from 200')
    expect(withColumnFilter(f, 'n', { kind: 'range' })).toEqual({})
  })
  it('builds the export view only from what differs from the dashboard table', () => {
    expect(exportViewJson(DEFAULT_VIEW, ['s', 'n', 'd', 'l'], ['s', 'n', 'd', 'l'])).toBeNull()
    const v = { ...DEFAULT_VIEW, sorts: [{ key: 'n', dir: 'desc' as const }], rows: 10, filters: { n: { kind: 'range' as const, min: 5 }, s: { kind: 'values' as const, values: [] } } }
    expect(JSON.parse(exportViewJson(v, ['n', 's'], ['s', 'n', 'd', 'l'])!)).toEqual({ columns: ['n', 's'], sorts: [{ key: 'n', dir: 'desc' }], filters: { n: { min: 5 } }, rows: 10 })
  })
  it('limits rows and says how many are hidden', () => {
    expect(limitRows([1, 2, 3], 2)).toEqual({ shown: [1, 2], hidden: 1 })
    expect(limitRows([1, 2], null)).toEqual({ shown: [1, 2], hidden: 0 })
  })
  it('reads a stored view defensively', () => {
    expect(sanitiseView('x', cols)).toEqual(DEFAULT_VIEW)
    const v = sanitiseView({ order: ['n'], keep: true, rows: 7, sorts: [{ key: 'gone', dir: 'asc' }, { key: 'n', dir: 'desc' }], filters: { n: { kind: 'values', values: ['x'] }, s: { kind: 'values', values: ['Open', 4] }, d: { kind: 'dates', from: 'bad' } } }, cols)
    expect(v.rows).toBeNull()
    expect(v.sorts).toEqual([{ key: 'n', dir: 'desc' }])
    expect(v.filters).toEqual({ s: { kind: 'values', values: ['Open'] } })
  })
  it('ignores sorts and filters unless the view is kept, and stores the layout always', () => {
    expect(sanitiseView({ sorts: [{ key: 'n', dir: 'asc' }], order: ['n'] }, cols).sorts).toEqual([])
    const view = { ...DEFAULT_VIEW, order: ['n'], sorts: [{ key: 'n', dir: 'asc' as const }] }
    expect(storedView(view)).toEqual({ order: ['n'], hidden: [] })
    expect(storedView({ ...view, keep: true })).toMatchObject({ keep: true, sorts: [{ key: 'n', dir: 'asc' }] })
    expect(storedView(DEFAULT_VIEW)).toBeNull()
  })
})
