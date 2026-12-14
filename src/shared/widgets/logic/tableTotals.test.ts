import { describe, expect, it } from 'vitest'
import { hasTotals, totalCells } from './tableTotals'
import type { ColumnInput } from './table'

const cols: ColumnInput[] = [
  { key: 'name', label: 'Name', dataType: 'TEXT' },
  { key: 'open', label: 'Open', dataType: 'NUMBER' },
  { key: 'rate', label: 'Rate', dataType: 'PERCENT' },
]

describe('totalCells', () => {
  it('shows only the columns the server marked', () => {
    const cells = totalCells(cols, new Set(['open']), { open: 7, rate: 0.5 })
    expect(cells.map((c) => c.text)).toEqual([null, '7', null])
    expect(hasTotals(cells)).toBe(true)
  })
  it('says not available for a null total, never zero', () => {
    expect(totalCells(cols, new Set(['open']), { open: null })[1]?.text).toBe('Not available')
  })
  it('has nothing without totals or without a marked visible column', () => {
    expect(totalCells(cols, new Set(['open']), undefined)).toEqual([])
    expect(hasTotals(totalCells(cols, new Set(['gone']), { gone: 1 }))).toBe(false)
  })
})
