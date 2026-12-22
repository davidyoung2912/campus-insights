import { describe, expect, it } from 'vitest'
import { markOf, notesFor } from './chartNotes'

describe('chart notes', () => {
  it('finds the commented points of one chart by series and period', () => {
    const mark = markOf('Occupancy', 'actual', 'Nov 2026')
    expect(mark).toBe('Occupancy|actual|Nov 2026')
    expect(notesFor('Occupancy', [{ mark, count: 2 }, { mark: markOf('Rent', 'actual', 'Nov 2026'), count: 1 }]))
      .toEqual([{ mark, count: 2, seriesId: 'actual', label: 'Nov 2026' }])
  })

  it('keeps the separator out of the parts and the whole within the column', () => {
    expect(markOf('A|B', 's', 'x')).toBe('A/B|s|x')
    expect(notesFor('A|B', [{ mark: markOf('A|B', 's', 'x'), count: 1 }])).toHaveLength(1)
    expect(markOf('c'.repeat(300), 's', 'x').length).toBe(200)
  })
})
