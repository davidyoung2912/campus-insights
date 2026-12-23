import { describe, expect, it } from 'vitest'
import { canPlace, cycleSort, defaultAnalysis, place, readAnalysis, removeField, setFilter, shift, stepInto, toSpec, toggleMeasure, writeAnalysis } from './spec'
import type { Dataset } from './types'

const dim = (code: string) => ({ code, label: code, group: 'WHAT', kind: 'CODE', synonyms: [] })
const measure = (code: string) => ({ code, label: code, unit: 'COUNT', better: 'NONE', addsUp: true, formula: code })
const d: Dataset = {
  code: 'WORK', label: 'Maintenance work', description: '', defaultBasis: 'OPENED', bases: ['OPENED', 'COMPLETED'],
  dimensions: ['REGION', 'CATEGORY', 'VENDOR', 'MONTH'].map(dim), measures: ['ORDERS', 'COST', 'DAYS'].map(measure),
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
    const a = setFilter(start, 'VENDOR', ['v1'])
    expect(setFilter(a, 'VENDOR', ['v2']).filters).toEqual([{ dimension: 'VENDOR', values: ['v2'] }])
    expect(setFilter(a, 'VENDOR', []).filters).toEqual([])
    const s = stepInto(start, 'CATEGORY', 'HVAC', 'VENDOR', limits)
    expect([s.rows, s.filters]).toEqual([['VENDOR'], [{ dimension: 'CATEGORY', values: ['HVAC'] }]])
  })
})
