import { describe, expect, it } from 'vitest'
import { filterFromSelection, moduleLabel, moduleRoute, selectionFromFilter } from './savedViewModel'
import type { FilterContextData } from '../api/types'
import type { ContextSelection } from './contextModel'

const data = {
  regions: [{ regionId: 'r1', regionName: 'East' }],
  properties: [{ propertyId: 'p1', regionId: 'r1', propertyName: 'Oak' }],
  academicYears: [{ academicYearId: 'y1', academicYearCode: '26' }],
  academicTerms: [{ academicYearId: 'y1', termTypeCode: 'FALL' }],
  defaultAcademicYearId: 'y1',
} as unknown as FilterContextData

const current: ContextSelection = { academicYearId: 'y1', termType: 'FALL', comparison: 'PRIOR_YEAR' }

describe('savedViewModel', () => {
  it('stores only what is chosen', () => {
    expect(filterFromSelection({ ...current, regionId: 'r1' })).toEqual({ termType: 'FALL', comparison: 'PRIOR_YEAR', regionId: 'r1', academicYearId: 'y1' })
    expect(filterFromSelection(current)).not.toHaveProperty('propertyId')
  })
  it('applies a view and keeps the current choice for anything it does not carry', () => {
    const s = selectionFromFilter({ regionId: 'r1', propertyId: 'p1', comparison: 'NONE' }, current, data)
    expect(s).toMatchObject({ regionId: 'r1', propertyId: 'p1', comparison: 'NONE', academicYearId: 'y1', termType: 'FALL' })
  })
  it('drops what this user can no longer choose', () => {
    const s = selectionFromFilter({ regionId: 'gone', propertyId: 'gone', academicYearId: 'gone', comparison: 'BOGUS' }, current, data)
    expect(s.regionId).toBeUndefined()
    expect(s.propertyId).toBeUndefined()
    expect(s.academicYearId).toBe('y1')
    expect(s.comparison).toBe('PRIOR_YEAR')
  })
  it('maps modules to routes and labels', () => {
    expect(moduleRoute('FINANCE')).toBe('/finance')
    expect(moduleRoute('NOPE')).toBe('/')
    expect(moduleLabel('MARKETING')).toBe('Marketing')
  })
})
