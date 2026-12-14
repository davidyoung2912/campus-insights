import { describe, expect, it } from 'vitest'
import { sortChoices, tableCopyText } from './tableCopy'
import type { ColumnInput } from './table'

const cols: ColumnInput[] = [
  { key: 'name', label: 'Property', dataType: 'TEXT', sortable: true },
  { key: 'occ', label: 'Occupancy', dataType: 'PERCENT', sortable: true },
  { key: 'note', label: 'Note', dataType: 'TEXT' },
]

describe('table copy', () => {
  it('writes the heading and the rows as drawn, with Not available for a missing value', () => {
    const text = tableCopyText(cols, [{ name: 'Hall A', occ: 0.9 }, { name: 'Hall B', occ: null }])
    const lines = text.split('\n')
    expect(lines[0]).toBe('Property\tOccupancy\tNote')
    expect(lines[2]).toContain('Not available')
    expect(lines).toHaveLength(3)
  })
  it('offers only sortable columns to Sort by', () => expect(sortChoices(cols).map((c) => c.key)).toEqual(['name', 'occ']))
})
