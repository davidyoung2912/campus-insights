import { describe, expect, it } from 'vitest'
import { canPlace, carry, compareChoices, cycleSort, defaultAnalysis, lensChoices, place, readAnalysis, removeField, setFilter, setShown, shift, shownValue, stepInto, toSpec, toggleMeasure, writeAnalysis } from './spec'
import type { Dataset } from './types'

const dim = (code: string) => ({ code, label: code, group: 'WHAT', kind: 'CODE', synonyms: [] })
const measure = (code: string) => ({ code, label: code, unit: 'COUNT', better: 'NONE', addsUp: true, formula: code, comparable: true })
const d: Dataset = {
  code: 'WORK', label: 'Maintenance work', description: '', defaultBasis: 'OPENED', bases: ['OPENED', 'COMPLETED'],
  dimensions: ['REGION', 'CATEGORY', 'VENDOR', 'MONTH'].map(dim), measures: ['ORDERS', 'COST', 'DAYS'].map(measure),
  monthGrain: false, compares: ['PRIOR_YEAR', 'PRIOR_PERIOD'], lenses: ['SHARE', 'RANK', 'RUNNING', 'INDEX'],
}
const limits = { maxRowDimensions: 3, maxColumnDimensions: 2, maxMeasures: 8, maxRows: 500, maxColumns: 24 }
const start = defaultAnalysis(d)

describe('the analysis in the address', () => {
  it('opens on a question', () => {
    expect(readAnalysis(new URLSearchParams(), d, limits)).toEqual(start)
    expect(start.rows).toEqual(['CATEGORY'])
  })
  it('round-trips, including no rows', () => {
    const a = { ...start, rows: ['VENDOR'], columns: ['MONTH'], filters: [{ dimension: 'CATEGORY', values: ['HVAC', 'PLUMBING'] }], basis: 'COMPLETED', from: '2026-06-01', to: undefined, sort: { measure: 'COST', direction: 'ASC' as const }, view: 'chart' as const }
    expect(readAnalysis(writeAnalysis(a), d, limits)).toEqual(a)
    expect(readAnalysis(writeAnalysis({ ...start, rows: [] }), d, limits).rows).toEqual([])
  })
  it('drops what the dataset does not have', () => {
    const a = readAnalysis(new URLSearchParams('m=COST,NOPE&r=CATEGORY,NOPE&c=CATEGORY,MONTH&f=NOPE~x&b=NOPE&from=yesterday&s=NOPE:ASC'), d, limits)
    expect(a).toEqual({ dataset: 'WORK', rows: ['CATEGORY'], columns: ['MONTH'], measures: ['COST'], filters: [], view: 'table' })
  })
  it('sends no view', () => {
    expect(toSpec({ ...start, view: 'chart' })).not.toHaveProperty('view')
    expect(toSpec(start).period).toBeUndefined()
  })
})

describe('edits', () => {
  it('moves a field between zones and within one, inside the limits', () => {
    const a = place(start, 'CATEGORY', 'columns', limits)
    expect([a.rows, a.columns]).toEqual([[], ['CATEGORY']])
    const two = place(start, 'VENDOR', 'rows', limits)
    expect(shift(two, 'VENDOR', -1).rows).toEqual(['VENDOR', 'CATEGORY'])
    expect(shift(two, 'VENDOR', 1)).toBe(two)
    const full = place(place(two, 'REGION', 'rows', limits), 'MONTH', 'columns', limits)
    expect(canPlace(full, 'MONTH', 'rows', limits)).toBe(false)
    expect(removeField(full, 'MONTH').columns).toEqual([])
  })
  it('keeps at least one figure and forgets a sort with it', () => {
    expect(toggleMeasure({ ...start, measures: ['COST'] }, 'COST', limits).measures).toEqual(['COST'])
    expect(toggleMeasure({ ...start, sort: { measure: 'COST', direction: 'DESC' } }, 'COST', limits).sort).toBeUndefined()
  })
  it('cycles the sort', () => {
    const down = cycleSort(start, 'COST')
    const up = cycleSort(down, 'COST')
    expect([down.sort?.direction, up.sort?.direction, cycleSort(up, 'COST').sort]).toEqual(['DESC', 'ASC', undefined])
  })
  it('sets, replaces and clears a filter, and steps into a member', () => {
    const out = setFilter(start, 'VENDOR', ['v1'], true)
    expect(writeAnalysis(out).getAll('f')).toEqual(['!VENDOR~v1'])
    expect(readAnalysis(writeAnalysis(out), d, limits).filters).toEqual([{ dimension: 'VENDOR', values: ['v1'], exclude: true }])
    const a = setFilter(start, 'VENDOR', ['v1'])
    expect(setFilter(a, 'VENDOR', ['v2']).filters).toEqual([{ dimension: 'VENDOR', values: ['v2'] }])
    expect(setFilter(a, 'VENDOR', []).filters).toEqual([])
    const s = stepInto(start, 'CATEGORY', 'HVAC', 'VENDOR', limits)
    expect([s.rows, s.filters]).toEqual([['VENDOR'], [{ dimension: 'CATEGORY', values: ['HVAC'] }]])
  })
})

describe('comparisons and lenses', () => {
  it('offers only what the server would accept', () => {
    expect(compareChoices(d, start)).toEqual(['PRIOR_YEAR', 'PRIOR_PERIOD'])
    expect(compareChoices(d, { ...start, rows: ['MONTH'] })).toEqual(['PRIOR_YEAR'])
    expect(lensChoices(d, start)).toEqual(['SHARE', 'RANK'])
    expect(lensChoices(d, { ...start, rows: ['MONTH'] })).toEqual(['SHARE', 'RANK', 'RUNNING', 'INDEX'])
  })
  it('holds one at a time and drops one that no longer fits', () => {
    const compared = setShown(start, 'cmp:PRIOR_YEAR')
    expect(shownValue(compared)).toBe('cmp:PRIOR_YEAR')
    expect(setShown(compared, 'lens:SHARE')).toMatchObject({ compare: undefined, lens: 'SHARE' })
    expect(readAnalysis(writeAnalysis({ ...start, lens: 'RUNNING' }), d, limits).lens).toBeUndefined()
    expect(readAnalysis(writeAnalysis(compared), d, limits).compare).toBe('PRIOR_YEAR')
  })
  it('takes only place filters to another dataset', () => {
    const narrowed = setFilter(setFilter(start, 'REGION', ['r1']), 'CATEGORY', ['HVAC'])
    expect(carry(narrowed, d).carried).toEqual(['REGION'])
  })
})

describe('keeping rows by a figure', () => {
  const work = { code: 'WORK', bases: [], compares: [], lenses: ['SHARE'], dimensions: [{ code: 'CATEGORY' }], measures: [{ code: 'ORDERS', addsUp: true }] } as unknown as Parameters<typeof readAnalysis>[1]
  const caps = { maxRowDimensions: 3, maxColumnDimensions: 2, maxMeasures: 8, maxRows: 500, maxColumns: 24 }
  const read = (query: string, d = work) => readAnalysis(new URLSearchParams(query), d, caps)

  it('goes round the address', () => {
    const a = read('d=WORK&m=ORDERS&r=CATEGORY&k=ORDERS~5~')
    expect(a.keep).toEqual([{ measure: 'ORDERS', min: 5 }])
    expect(read(writeAnalysis(a).toString()).keep).toEqual(a.keep)
  })

  it('is dropped where the server would refuse it', () => {
    for (const query of ['d=WORK&m=ORDERS&k=ORDERS~5~', 'd=WORK&m=ORDERS&r=CATEGORY&lens=SHARE&k=ORDERS~5~', 'd=WORK&m=ORDERS&r=CATEGORY&k=COST~5~', 'd=WORK&m=ORDERS&r=CATEGORY&k=ORDERS~9~1'])
      expect(read(query).keep, query).toBeUndefined()
    expect(read('d=WORK&m=ORDERS&r=CATEGORY&k=ORDERS~5~', { ...work, minimumGroup: 5 }).keep).toBeUndefined()
  })
})
