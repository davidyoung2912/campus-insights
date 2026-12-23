import { describe, expect, it } from 'vitest'
import { rowDraft } from './rowDraft'

describe('row draft', () => {
  it('says what the row holds and what can be done, leaving out empty cells', () => {
    const columns = [{ key: 'unit', label: 'Unit', dataType: 'TEXT' as const }, { key: 'days', label: 'Days open', dataType: 'NUMBER' as const }, { key: 'note', label: 'Note', dataType: 'TEXT' as const }]
    expect(rowDraft('Turns', columns, { unit: 'A-101', days: 4, note: '' }, [{ label: 'Assign crew' }])).toBe('Turns, A-101. Days open: 4. Next step to decide: assign crew.')
  })
})
