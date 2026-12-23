import { describe, expect, it } from 'vitest'
import type { ColumnInput, Row } from './table'
import { DEFAULT_VIEW } from './tableFilters'
import { applyChange, findColumn, interpretTableRequest, isEmptyChange, parseNumber, TABLE_COMMAND, toWireView } from './tableIntent'

const cols: ColumnInput[] = [
  { key: 'property', label: 'Property', dataType: 'TEXT' },
  { key: 'status', label: 'Status', dataType: 'STATUS' },
  { key: 'cost', label: 'Repair cost', dataType: 'CURRENCY' },
  { key: 'due', label: 'Due', dataType: 'DATE' },
  { key: 'open', label: 'Open', dataType: 'LINK' },
]
const rows: Row[] = [
  { property: 'Oak Hall', status: 'Late', cost: 900, due: '2026-12-01' },
  { property: 'Elm Court', status: 'Open', cost: 400, due: '2026-12-20' },
  { property: 'Pine Lodge', status: 'In progress', cost: 1200, due: '2026-12-10' },
  { property: 'Birch & Ash', status: 'Late', cost: 300, due: '2026-11-30' },
]
const read = (text: string) => interpretTableRequest(text, cols, rows)

describe('reading a request against the table', () => {
  it('finds a column by label, with or without a plural', () => {
    expect(findColumn('sort by repair costs', cols)?.key).toBe('cost')
    expect(findColumn('nothing here', cols)).toBeNull()
  })

  it('reads a money word as the only money column, or the one called Total, and never guesses between others', () => {
    expect(read('sort by cost').change.sorts).toEqual([{ key: 'cost', dir: 'desc' }])
    const money: ColumnInput[] = [{ key: 'short', label: 'Short', dataType: 'CURRENCY' }, { key: 'total', label: 'Total', dataType: 'CURRENCY' }]
    expect(interpretTableRequest('sort by cost', money, []).change.sorts).toEqual([{ key: 'total', dir: 'desc' }])
    expect(interpretTableRequest('sort by cost', [money[0]!, { key: 'owed', label: 'Owed', dataType: 'CURRENCY' }], []).unmatched).toEqual(['sort by cost'])
  })

  it('sorts, with the direction as said or the natural one', () => {
    expect(read('sort by repair cost, highest first').change.sorts).toEqual([{ key: 'cost', dir: 'desc' }])
    expect(read('sort by repair cost low to high').change.sorts).toEqual([{ key: 'cost', dir: 'asc' }])
    expect(read('sort by property').change.sorts).toEqual([{ key: 'property', dir: 'asc' }])
    expect(read('sort by repair cost').change.sorts).toEqual([{ key: 'cost', dir: 'desc' }])
    expect(read('largest repair cost first').change.sorts).toEqual([{ key: 'cost', dir: 'desc' }])
  })

  it('keeps only the rows with a named value, in the column that holds it', () => {
    const r = read('only late')
    expect(r.change.filters).toEqual({ status: { kind: 'values', values: ['Late'] } })
    expect(r.unmatched).toEqual([])
    expect(read('show late or open').change.filters).toEqual({ status: { kind: 'values', values: ['Late', 'Open'] } })
    expect(read('everything except late').change.filters).toEqual({ status: { kind: 'values', values: ['In progress', 'Open'] } })
  })

  it('prefers the longer value over one inside it', () => {
    expect(read('only in progress').change.filters).toEqual({ status: { kind: 'values', values: ['In progress'] } })
  })

  it('reads numbers and dates', () => {
    expect(read('repair cost over 500').change.filters).toEqual({ cost: { kind: 'range', min: 500 } })
    expect(read('repair cost under $1,000').change.filters).toEqual({ cost: { kind: 'range', max: 1000 } })
    expect(read('repair cost between 300 and 900').change.filters).toEqual({ cost: { kind: 'range', min: 300, max: 900 } })
    expect(read('due after 2026-12-05').change.filters).toEqual({ due: { kind: 'dates', from: '2026-12-05' } })
    expect(read('due between 2026-12-01 and 2026-12-15').change.filters).toEqual({ due: { kind: 'dates', from: '2026-12-01', to: '2026-12-15' } })
  })

  it('reads rows shown, hidden and shown columns, and clearing', () => {
    expect(read('show 10 rows').change.rows).toBe(10)
    expect(read('first 25').change.rows).toBe(25)
    expect(read('show all rows').change.rows).toBeNull()
    expect(read('hide due and repair cost').change.hide).toEqual(['due', 'cost'])
    expect(read('show the due column').change.show).toEqual(['due'])
    expect(read('clear the filters').change.clearFilters).toBe(true)
  })

  it('puts several clauses together and keeps a name', () => {
    const r = read('Sort by repair cost highest first, only late and show 10 rows, save as My late items')
    expect(r.change.sorts).toEqual([{ key: 'cost', dir: 'desc' }])
    expect(r.change.filters).toEqual({ status: { kind: 'values', values: ['Late'] } })
    expect(r.change.rows).toBe(10)
    expect(r.change.name).toBe('My late items')
    expect(r.unmatched).toEqual([])
  })

  it('keeps a value that holds "and" whole', () => {
    expect(read('only birch & ash').change.filters).toEqual({ property: { kind: 'values', values: ['Birch & Ash'] } })
    const withAnd: Row[] = [{ property: 'Oak', status: 'Waiting and ready' }, { property: 'Elm', status: 'Late' }]
    expect(interpretTableRequest('only waiting and ready', cols, withAnd).change.filters).toEqual({ status: { kind: 'values', values: ['Waiting and ready'] } })
  })

  it('says what it could not use instead of guessing', () => {
    expect(read('only the blue ones').unmatched).toEqual(['only the blue ones'])
    expect(read('sort by salary').unmatched).toEqual(['sort by salary'])
    expect(read('show 7 rows').unmatched[0]).toContain('10, 25 or all')
    expect(read('late first').unmatched[0]).toContain('only late')
    expect(isEmptyChange(read('gibberish').change)).toBe(true)
  })

  it('does not take a link column for a filter or a sort target it cannot sort', () => {
    const noSort: ColumnInput[] = [{ key: 'a', label: 'Alpha', dataType: 'TEXT', sortable: false }, { key: 'b', label: 'Beta', dataType: 'NUMBER' }]
    expect(interpretTableRequest('sort by alpha', noSort, []).unmatched[0]).toContain('cannot be sorted')
  })

  it('parses numbers with symbols and suffixes', () => {
    expect(parseNumber('$1,200')).toBe(1200)
    expect(parseNumber('2k')).toBe(2000)
    expect(parseNumber('-5')).toBe(-5)
    expect(parseNumber('abc')).toBeNull()
  })

  it('recognises a command at the start of a sentence only', () => {
    for (const ok of ['sort by cost', 'only late', 'show only late', 'show 10 rows', 'hide due', 'clear the filters', 'filter by status', 'limit to 10']) expect(TABLE_COMMAND.test(ok)).toBe(true)
    for (const no of ['how do I sort a table?', 'show me why occupancy fell', 'what is only late', 'why are repairs late']) expect(TABLE_COMMAND.test(no)).toBe(false)
  })
})

describe('applying a change', () => {
  it('sets sorts, filters and rows and leaves the layout and named views alone', () => {
    const base = { ...DEFAULT_VIEW, order: ['cost'], keep: true }
    const next = applyChange(base, read('sort by repair cost, only late, show 10 rows').change, cols)
    expect(next.sorts).toEqual([{ key: 'cost', dir: 'desc' }])
    expect(next.filters.status).toEqual({ kind: 'values', values: ['Late'] })
    expect(next.rows).toBe(10)
    expect(next.order).toEqual(['cost'])
    expect(next.keep).toBe(true)
  })

  it('drops a column the table does not have and a filter of the wrong kind', () => {
    const next = applyChange(DEFAULT_VIEW, { sorts: [{ key: 'salary', dir: 'asc' }], filters: { cost: { kind: 'values', values: ['x'] } }, rows: 7 }, cols)
    expect(next.sorts).toEqual([])
    expect(next.filters).toEqual({})
    expect(next.rows).toBeNull()
  })

  it('never hides the last column, and clearing removes only the filters', () => {
    const all = applyChange(DEFAULT_VIEW, { hide: cols.map((c) => c.key) }, cols)
    expect(all.hidden).toEqual([])
    const hidden = applyChange(DEFAULT_VIEW, { hide: ['due'] }, cols)
    expect(hidden.hidden).toEqual(['due'])
    expect(applyChange(hidden, { show: ['due'] }, cols).hidden).toEqual([])
    const filtered = applyChange(DEFAULT_VIEW, read('only late, sort by repair cost').change, cols)
    expect(applyChange(filtered, { clearFilters: true }, cols)).toMatchObject({ filters: {}, sorts: [{ key: 'cost', dir: 'desc' }] })
  })
})

describe('the proposal Winston sends', () => {
  it('carries the table columns, kinds that fit them and no row data beyond the chosen values', () => {
    const wire = toWireView(read('sort by repair cost, only late, repair cost over 500, due after 2026-12-01, show all rows, hide open').change, cols, 'Late')
    expect(wire.columns.map((c) => c.key)).toEqual(['property', 'status', 'cost', 'due', 'open'])
    expect(wire.sorts).toEqual([{ key: 'cost', dir: 'desc' }])
    expect(wire.filters).toEqual(expect.arrayContaining([
      { key: 'status', kind: 'VALUES', values: ['Late'] },
      { key: 'cost', kind: 'RANGE', min: 500 },
      { key: 'due', kind: 'DATES', from: '2026-12-01' },
    ]))
    expect(wire.rows).toBe(0)
    expect(wire.hidden).toEqual(['open'])
    expect(wire.name).toBe('Late')
    expect(JSON.stringify(wire)).not.toContain('Oak Hall')
  })
})
