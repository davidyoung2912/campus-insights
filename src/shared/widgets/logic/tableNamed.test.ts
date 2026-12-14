import { describe, expect, it } from 'vitest'
import { DEFAULT_VIEW, MAX_NAMED, sanitiseView, storedView, type ColumnFilters, type TableView } from './tableFilters'
import type { ColumnInput } from './table'
import { applyNamed, removeNamed, saveNamed, setOpening } from './tableNamed'

const cols: ColumnInput[] = [{ key: 's', label: 'Status', dataType: 'TEXT' }, { key: 'n', label: 'Days', dataType: 'NUMBER', sortable: true }]
const late: TableView = { ...DEFAULT_VIEW, sorts: [{ key: 'n', dir: 'desc' as const }], filters: { s: { kind: 'values', values: ['Late'] } } as ColumnFilters, rows: 10 }

describe('named views', () => {
  it('saves the present choices under a clean name and replaces the same name', () => {
    const a = saveNamed(late, '  My   late\x07 items ')
    expect(a.problem).toBeNull()
    expect(a.view.named.map((n) => n.name)).toEqual(['My late items'])
    const b = saveNamed({ ...a.view, rows: 25 }, 'my LATE items')
    expect(b.view.named).toHaveLength(1)
    expect(b.view.named[0]?.rows).toBe(25)
  })
  it('refuses an empty name and a sixth view', () => {
    expect(saveNamed(late, '   ').problem).toMatch(/name/)
    let v = late
    for (let i = 0; i < MAX_NAMED; i++) v = saveNamed(v, `v${i}`).view
    expect(saveNamed(v, 'one more').problem).toMatch(/at most 5/)
    expect(saveNamed(v, 'v1').problem).toBeNull()
  })
  it('applies a named view without touching the remembered flag or the others', () => {
    const v = saveNamed(late, 'Late').view
    const back = applyNamed({ ...v, sorts: [], filters: {}, rows: null, keep: true }, 'late')
    expect(back).toMatchObject({ rows: 10, keep: true, sorts: [{ key: 'n', dir: 'desc' }] })
    expect(back.named).toHaveLength(1)
  })
  it('opens first only for a name the table holds, and deleting it clears that', () => {
    const v = saveNamed(late, 'Late').view
    expect(setOpening(v, 'nothing').opening).toBeNull()
    const o = setOpening(v, 'Late')
    expect(o.opening).toBe('Late')
    expect(removeNamed(o, 'LATE')).toMatchObject({ named: [], opening: null })
  })
  it('survives storage: kept without the table being remembered, and the opening view applies', () => {
    const v = setOpening(saveNamed(late, 'Late').view, 'Late')
    const stored = storedView({ ...v, sorts: [], filters: {}, rows: null })
    expect(stored).toMatchObject({ opening: 'Late' })
    const read = sanitiseView(JSON.parse(JSON.stringify(stored)), cols)
    expect(read).toMatchObject({ keep: false, opening: 'Late', rows: 10, sorts: [{ key: 'n', dir: 'desc' }] })
  })
  it('reads stored named views defensively', () => {
    const read = sanitiseView({ named: [{ name: 'A', sorts: [{ key: 'gone', dir: 'asc' }, { key: 'n', dir: 'asc' }], rows: 7 }, { name: 'a' }, { name: 5 }, 'x', ...Array.from({ length: 9 }, (_, i) => ({ name: `n${i}` }))], opening: 'zzz' }, cols)
    expect(read.named).toHaveLength(MAX_NAMED)
    expect(read.named[0]).toMatchObject({ name: 'A', rows: null, sorts: [{ key: 'n', dir: 'asc' }] })
    expect(read.opening).toBeNull()
  })
})
