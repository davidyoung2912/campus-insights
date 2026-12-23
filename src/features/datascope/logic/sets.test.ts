import { describe, expect, it } from 'vitest'
import { appliedSet, applySet } from './sets'
import type { Analysis } from './spec'

const a: Analysis = { dataset: 'WORK', rows: [], columns: [], measures: ['ORDERS'], filters: [{ dimension: 'CATEGORY', values: ['HVAC'] }, { dimension: 'PROPERTY', values: ['z'] }], view: 'table' }
const set = { setId: 's', name: 'Two', properties: [{ propertyId: 'a', name: 'A' }, { propertyId: 'b', name: 'B' }] }

describe('property sets', () => {
  it('replaces the property filter and keeps the others', () => {
    expect(applySet(a, set).filters).toEqual([{ dimension: 'CATEGORY', values: ['HVAC'] }, { dimension: 'PROPERTY', values: ['a', 'b'] }])
  })
  it('knows the set in force only when the filter is exactly it', () => {
    expect(appliedSet(applySet(a, set), [set])).toBe(set)
    expect(appliedSet(a, [set])).toBeUndefined()
  })
})
