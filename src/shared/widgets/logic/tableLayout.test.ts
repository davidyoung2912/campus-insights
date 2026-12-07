import { describe, expect, it } from 'vitest'
import type { ColumnInput } from './table'
import { applyLayout, fullOrder, layoutKey, moveColumn, moveColumnTo, nextSorts, parseLayout, sortRowsMulti, sortState, toggleColumn, DEFAULT_LAYOUT } from './tableLayout'

const cols: ColumnInput[] = [
  { key: 'a', label: 'A', dataType: 'TEXT' }, { key: 'b', label: 'B', dataType: 'NUMBER' }, { key: 'c', label: 'C', dataType: 'NUMBER' },
]

describe('table layout', () => {
  it('keeps the original order by default and puts new columns last', () => {
    expect(applyLayout(cols, DEFAULT_LAYOUT).map((c) => c.key)).toEqual(['a', 'b', 'c'])
    expect(fullOrder(cols, { order: ['c', 'gone', 'a'], hidden: [] })).toEqual(['c', 'a', 'b'])
  })
  it('moves columns by step and to a target, clamped', () => {
    expect(moveColumn(cols, DEFAULT_LAYOUT, 'c', -1).order).toEqual(['a', 'c', 'b'])
    expect(moveColumn(cols, DEFAULT_LAYOUT, 'a', -5).order).toEqual(['a', 'b', 'c'])
    expect(moveColumnTo(cols, DEFAULT_LAYOUT, 'a', 'c').order).toEqual(['b', 'c', 'a'])
    expect(moveColumn(cols, DEFAULT_LAYOUT, 'zzz', 1).order).toEqual(['a', 'b', 'c'])
  })
  it('hides and shows columns but never the last one', () => {
    let l = toggleColumn(cols, DEFAULT_LAYOUT, 'b')
    l = toggleColumn(cols, l, 'c')
    expect(applyLayout(cols, l).map((c) => c.key)).toEqual(['a'])
    expect(toggleColumn(cols, l, 'a')).toEqual(l)
    expect(applyLayout(cols, toggleColumn(cols, l, 'b')).map((c) => c.key)).toEqual(['a', 'b'])
    expect(applyLayout(cols, { order: [], hidden: ['a', 'b', 'c'] }).map((c) => c.key)).toEqual(['a'])
  })
  it('reads stored data defensively', () => {
    expect(parseLayout(null)).toEqual(DEFAULT_LAYOUT)
    expect(parseLayout({ order: ['a', 3, 'a'], hidden: 'x' })).toEqual({ order: ['a'], hidden: [] })
  })
  it('keys a layout by title', () => { expect(layoutKey('Rent roll: Q1!')).toBe('campus-insights:table:rent-roll-q1') })
  it('cycles a single sort and adds further sorts with shift', () => {
    expect(nextSorts([], 'b', false)).toEqual([{ key: 'b', dir: 'asc' }])
    expect(nextSorts([{ key: 'b', dir: 'asc' }], 'b', false)).toEqual([{ key: 'b', dir: 'desc' }])
    expect(nextSorts([{ key: 'b', dir: 'desc' }], 'b', false)).toEqual([])
    expect(nextSorts([{ key: 'b', dir: 'asc' }], 'c', false)).toEqual([{ key: 'c', dir: 'asc' }])
    const two = nextSorts([{ key: 'b', dir: 'asc' }], 'c', true)
    expect(two).toEqual([{ key: 'b', dir: 'asc' }, { key: 'c', dir: 'asc' }])
    expect(nextSorts(two, 'c', true)).toEqual([{ key: 'b', dir: 'asc' }, { key: 'c', dir: 'desc' }])
    expect(nextSorts([{ key: 'b', dir: 'asc' }, { key: 'c', dir: 'desc' }], 'c', true)).toEqual([{ key: 'b', dir: 'asc' }])
    expect(nextSorts([{ key: 'a', dir: 'asc' }, { key: 'b', dir: 'asc' }, { key: 'c', dir: 'asc' }], 'x', true)).toHaveLength(3)
  })
  it('sorts by several columns, main first, and reports their places', () => {
    const rows = [{ a: 'x', b: 2, c: 1 }, { a: 'y', b: 1, c: 5 }, { a: 'z', b: 2, c: 9 }]
    expect(sortRowsMulti(rows, cols, [{ key: 'b', dir: 'desc' }, { key: 'c', dir: 'desc' }]).map((r) => r.a)).toEqual(['z', 'x', 'y'])
    expect(sortState([{ key: 'b', dir: 'asc' }, { key: 'c', dir: 'desc' }], 'c')).toEqual({ aria: 'descending', place: 2 })
    expect(sortState([{ key: 'b', dir: 'asc' }], 'b')).toEqual({ aria: 'ascending', place: null })
    expect(sortState([], 'b')).toEqual({ aria: 'none', place: null })
  })
})

import { filterRows } from './tableLayout'
describe('row filter', () => {
  const rows = [{ a: 'Aspen Hall', b: 10, c: 1 }, { a: 'Birch Court', b: 20, c: 2 }]
  it('keeps rows containing every word, case ignored, and all rows for an empty query', () => {
    expect(filterRows(rows, cols, 'aspen')).toHaveLength(1)
    expect(filterRows(rows, cols, 'hall ASPEN')).toHaveLength(1)
    expect(filterRows(rows, cols, 'aspen birch')).toHaveLength(0)
    expect(filterRows(rows, cols, '  ')).toHaveLength(2)
  })
})
