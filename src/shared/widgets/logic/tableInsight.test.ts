import { describe, expect, it } from 'vitest'
import type { ColumnInput } from './table'
import { MAX_TABLE_INSIGHTS, tableInsights, tableSteps, type TableRow } from './tableInsight'

const name: ColumnInput = { key: 'property', label: 'Property', dataType: 'LINK' }
const occ: ColumnInput = { key: 'occ', label: 'Leased occupancy', dataType: 'PERCENT' }
const beds: ColumnInput = { key: 'beds', label: 'Available beds', dataType: 'NUMBER' }
const status: ColumnInput = { key: 'state', label: 'State', dataType: 'STATUS' }
const rows = (items: Record<string, unknown>[]): TableRow[] => items.map((row, id) => ({ id, row }))

describe('tableInsights', () => {
  const data = rows([
    { property: 'Bay Court', occ: 0.97, beds: 12 }, { property: 'Oak Hall', occ: 0.88, beds: 40 },
    { property: 'Elm Row', occ: 0.93, beds: 20 }, { property: 'Pine Yard', occ: 0.9, beds: null },
  ])
  it('names the highest and lowest of the sorted column first', () => {
    const out = tableInsights([name, occ, beds], data, name, 'occ')
    expect(out[0]).toMatchObject({ kind: 'EXTREME', column: 'occ', rows: [0, 1] })
    expect(out[0].text).toBe('Bay Court has the highest Leased occupancy (97.0%); Oak Hall has the lowest (88.0%).')
  })
  it('says a blank is not zero and never counts one as a value', () => {
    const blank = tableInsights([name, occ, beds], data, name).find((i) => i.kind === 'MISSING')
    expect(blank).toMatchObject({ column: 'beds', rows: [3] })
    expect(blank?.text).toBe('1 of 4 rows have no Available beds. A blank is not zero.')
    expect(tableInsights([name, beds], data, name, 'beds')[0].text).toContain('Oak Hall has the highest Available beds (40); Bay Court has the lowest (12).')
  })
  it('says nothing about size from a table too small to rank', () => {
    expect(tableInsights([name, occ], rows([{ property: 'A', occ: 0.9 }, { property: 'B', occ: 0.8 }]), name)).toEqual([])
    expect(tableInsights([name, occ], [], name)).toEqual([])
  })
  it('does not offer highest and lowest when every value is the same', () => {
    expect(tableInsights([name, occ], rows([{ property: 'A', occ: 0.9 }, { property: 'B', occ: 0.9 }, { property: 'C', occ: 0.9 }]), name)).toEqual([])
  })
  it('calls out a value standing apart, with the median and no verdict', () => {
    const many = rows(Array.from({ length: 8 }, (_, i) => ({ property: `P${i}`, occ: i === 7 ? 0.5 : 0.9 + i / 1000 })))
    const out = tableInsights([name, occ], many, name).find((i) => i.kind === 'OUTLIER')
    expect(out?.rows).toEqual([7])
    expect(out?.text).toMatch(/^P7 stands apart on Leased occupancy: 50\.0% against a median of 90\.\d%\.$/)
    expect(out?.text).not.toMatch(/good|bad|poor|strong|weak/i)
  })
  it('counts a status column and marks the rarest value', () => {
    const s = rows([{ property: 'A', state: 'On track' }, { property: 'B', state: 'On track' }, { property: 'C', state: 'Late' }])
    const out = tableInsights([name, status], s, name)
    expect(out).toEqual([{ kind: 'STATUS', column: 'state', columnLabel: 'State', rows: [2], text: 'State: 2 On track, 1 Late.' }])
  })
  it('offers at most the cap', () => {
    const cols: ColumnInput[] = [name, ...Array.from({ length: 6 }, (_, i) => ({ key: `c${i}`, label: `C${i}`, dataType: 'NUMBER' as const }))]
    const wide = rows(Array.from({ length: 5 }, (_, r) => Object.fromEntries([['property', `P${r}`], ...cols.slice(1).map((c, i) => [c.key, r * (i + 1)])])))
    expect(tableInsights(cols, wide, name).length).toBeLessThanOrEqual(MAX_TABLE_INSIGHTS)
  })
})

describe('tableSteps', () => {
  const insight = { kind: 'EXTREME' as const, column: 'occ', columnLabel: 'Leased occupancy', rows: [0], text: 't' }
  it('offers Ask, a sort by the column, and the page of a single row', () => {
    const steps = tableSteps(insight, [{ name: 'Bay Court', row: { route: '/performance/properties/abc' } }], [])
    expect(steps.map((s) => s.kind)).toEqual(['ask', 'sort', 'open'])
    expect(steps[2].route).toBe('/performance/properties/abc')
  })
  it('does not offer a sort that is already applied, a route that is not in-app, or a question about blanks', () => {
    expect(tableSteps(insight, [{ name: 'X', row: { route: '//evil.example' } }], [{ key: 'occ', dir: 'desc' }]).map((s) => s.kind)).toEqual(['ask'])
    expect(tableSteps({ ...insight, kind: 'MISSING' }, [], []).map((s) => s.kind)).toEqual([])
  })
})
