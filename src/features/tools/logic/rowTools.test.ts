import { describe, expect, it } from 'vitest'
import type { RowTable } from '../../../shared/tools/pageRows'
import { additive, changes, chaseText, listSummary, rowChoices, sortDayText } from './rowTools'

const table: RowTable = {
  title: 'Actions',
  columns: [
    { key: 'title', label: 'Title', dataType: 'TEXT' },
    { key: 'priorityCode', label: 'Priority', dataType: 'STATUS' },
    { key: 'statusCode', label: 'Status', dataType: 'STATUS' },
    { key: 'dueDate', label: 'Due', dataType: 'DATE' },
    { key: 'assignedToName', label: 'Assigned to', dataType: 'TEXT' },
    { key: 'balanceAmount', label: 'Balance', dataType: 'CURRENCY' },
    { key: 'monthlyRent', label: 'Rent', dataType: 'CURRENCY' },
  ],
  rows: [
    { title: 'Low one', priorityCode: 'LOW', statusCode: 'OPEN', dueDate: '2026-03-01', assignedToName: 'Sam', balanceAmount: 100, monthlyRent: 900 },
    { title: 'High one', priorityCode: 'HIGH', statusCode: 'OPEN', dueDate: '2026-03-01', assignedToName: 'Alex', balanceAmount: 250, monthlyRent: 900 },
    { title: 'Finished', priorityCode: 'HIGH', statusCode: 'COMPLETED', dueDate: '2026-01-01', assignedToName: 'Alex', balanceAmount: null, monthlyRent: 900 },
  ],
  total: 5,
}

describe('list summary', () => {
  it('totals amounts, never a rent, and says what is not covered', () => {
    expect(additive(table.columns).map((c) => c.key)).toEqual(['balanceAmount'])
    const lines = listSummary(table)
    expect(lines[0]).toContain('3 rows shown of 5')
    expect(lines[1]).toMatch(/\$350.*1 without a value.*High one/)
    expect(lines[2]).toMatch(/Earliest due.*Finished/)
  })
})

describe('chase list and sort my day', () => {
  it('groups the overdue, unfinished rows by owner', () => {
    const text = chaseText(table, 'dueDate', 'assignedToName', '2026-04-01')!
    expect(text).toContain('2 overdue')
    expect(text.indexOf('Alex')).toBeLessThan(text.indexOf('Sam'))
    expect(text).not.toContain('Finished')
    expect(chaseText(table, 'dueDate', 'assignedToName', '2026-03-01')).toBeNull()
  })
  it('orders by date then priority', () => {
    const lines = sortDayText(table, 'dueDate', '2026-02-01').split('\n')
    expect(lines.slice(1).map((l) => l.slice(4, l.indexOf(' (')))).toEqual(['High one', 'Low one'])
  })
})

describe('rows', () => {
  it('puts the selected row first', () => {
    const choices = rowChoices({ title: 'Actions', columns: table.columns, cells: table.rows[1]!, actions: ['Complete'] }, [table])
    expect(choices.map((c) => c.key).slice(0, 2)).toEqual(['selected', '0-0'])
    expect(choices[0]!.name).toBe('High one')
  })
  it('lists what is new, changed and gone', () => {
    const now = { ...table, rows: [{ ...table.rows[0]!, statusCode: 'BLOCKED' }, table.rows[1]!, { title: 'Fresh' }] }
    expect(changes(table, now)).toEqual(['Changed: Low one (Status OPEN to BLOCKED)', 'New: Fresh', 'No longer listed: Finished'])
  })
})
