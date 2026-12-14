import { describe, expect, it } from 'vitest'
import type { TableHandle } from '../widgets/logic/tableBridge'
import { DEFAULT_VIEW } from '../widgets/logic/tableFilters'
import { describeTableContext, tableContext, tableToTell } from './tableContext'

const columns = [
  { key: 'name', label: 'Property', dataType: 'TEXT' },
  { key: 'balance', label: 'Balance', dataType: 'CURRENCY' },
  { key: 'status', label: 'Status', dataType: 'STATUS' },
] as TableHandle['columns']
const rows = [
  { name: 'A', balance: 10, status: 'Late' },
  { name: 'B', balance: 200, status: 'Open' },
  { name: 'C', balance: 300, status: 'Late' },
]
const handle = (view: Partial<TableHandle['view']>, widgetKey: string | undefined = 'receivables-aging'): TableHandle =>
  ({ title: 'T', widgetKey, columns, rows, view: { ...DEFAULT_VIEW, ...view }, canKeep: false, setView: () => {} })

describe('tableContext', () => {
  it('says nothing for a table with no widget key or as it opens', () => {
    expect(tableContext(null)).toBeUndefined()
    expect(tableContext(handle({}, undefined))).toBeUndefined()
    expect(tableContext(handle({}))).toBeUndefined()
  })
  it('sends sorts, active filters and the rows that pass them, never row data', () => {
    const t = tableContext(handle({ sorts: [{ key: 'balance', dir: 'desc' }], filters: { status: { kind: 'values', values: ['Late'] }, balance: { kind: 'range', min: 100 } } }))!
    expect(t.sorts).toEqual([{ key: 'balance', label: 'Balance', dir: 'desc' }])
    expect(t.filters.map((f) => f.key)).toEqual(['balance', 'status'])
    expect(t.shown).toBe(1)
    expect(t.of).toBe(3)
    expect(JSON.stringify(t)).not.toContain('"A"')
  })
  it('counts the rows limit as shown', () => {
    expect(tableContext(handle({ rows: 2 }))).toMatchObject({ shown: 2, of: 3 })
  })
  it('describes what the server will say', () => {
    const t = tableContext(handle({ sorts: [{ key: 'balance', dir: 'desc' }], filters: { status: { kind: 'values', values: ['Late'] } } }))
    expect(describeTableContext(t)).toBe('sorted by Balance descending; Status is "Late"; showing 2 of 3 rows')
    expect(describeTableContext(undefined)).toBeNull()
  })
})

describe('tableToTell', () => {
  const a = { id: '1', title: 'A', widgetKey: 'x' }
  const b = { id: '2', title: 'B', widgetKey: 'y' }
  it('prefers the table the chart handoff named, else the only keyed one, else none', () => {
    expect(tableToTell([a, b], 'y')).toBe(b)
    expect(tableToTell([a])).toBe(a)
    expect(tableToTell([a, b])).toBeNull()
    expect(tableToTell([{ id: '3', title: 'C' }])).toBeNull()
  })
})
