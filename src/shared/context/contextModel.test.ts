import { describe, expect, it } from 'vitest'
import type { FilterContextData } from '../api/types'
import { withDefaults, comparisonLabel, contextItems, contextSummary, defaultSelection, freshnessLabel, propertyOptions, reconcile, regionOptions, scopeLabel, termLabel, termTypeLabel, termTypeOptions, toAnalyticsFilters, yearOptions } from './contextModel'

const term = (id: string, yearId: string, type: string) => ({ academicTermId: id, academicTermCode: id, academicYearId: yearId, campusId: 'c', termTypeCode: type, startDate: '2026-08-01', endDate: '2026-12-01' })
const prop = (id: string, name: string, regionId: string) => ({ propertyId: id, propertyCode: id, propertyName: name, regionId, marketId: 'm', bedCapacity: 100 })

const data: FilterContextData = {
  regions: [{ regionId: 'east', regionCode: 'E', regionName: 'East' }, { regionId: 'west', regionCode: 'W', regionName: 'West' }],
  properties: [prop('p1', 'Harborstone', 'east'), prop('p2', 'Mesa Court', 'west')],
  academicYears: [{ academicYearId: 'y26', academicYearCode: 'AY26', academicYearName: '2026-27', startDate: '2026-07-01', endDate: '2027-06-30' }, { academicYearId: 'y25', academicYearCode: 'AY25', startDate: '2025-07-01', endDate: '2026-06-30' }],
  academicTerms: [term('t1', 'y26', 'FALL'), term('t2', 'y26', 'SPRING'), term('t3', 'y25', 'SUMMER')],
  defaultAcademicYearId: 'y26',
  defaultAcademicTermId: 't2',
}

describe('defaultSelection', () => {
  it('uses the default year and the type of the default term', () => {
    expect(defaultSelection(data)).toEqual({ academicYearId: 'y26', termType: 'SPRING', comparison: 'PRIOR_YEAR' })
  })
  it('falls back to Fall when the server names no default term', () => {
    expect(defaultSelection({ ...data, defaultAcademicTermId: undefined }).termType).toBe('FALL')
  })
})

describe('withDefaults', () => {
  const base = defaultSelection(data)
  it('applies a known comparison from the workspace configuration', () => {
    expect(withDefaults(base, { comparison: 'NONE' }).comparison).toBe('NONE')
    expect(withDefaults({ ...base, comparison: 'NONE' }, { comparison: 'PRIOR_YEAR' }).comparison).toBe('PRIOR_YEAR')
  })
  it('ignores a missing configuration and values it does not know', () => {
    expect(withDefaults(base, undefined)).toBe(base)
    expect(withDefaults(base, {})).toBe(base)
    expect(withDefaults(base, { comparison: 'SOMETHING_ELSE', other: 'x' })).toBe(base)
  })
})

describe('options', () => {
  it('lists regions, years and properties narrowed by region', () => {
    expect(regionOptions(data).map((o) => o.label)).toEqual(['East', 'West'])
    expect(propertyOptions(data).map((o) => o.label)).toEqual(['Harborstone', 'Mesa Court'])
    expect(propertyOptions(data, 'west').map((o) => o.label)).toEqual(['Mesa Court'])
    expect(yearOptions(data).map((o) => o.label)).toEqual(['2026-27', 'AY25'])
  })
  it('lists the term types the year has, in a fixed order', () => {
    expect(termTypeOptions(data, 'y26').map((o) => o.value)).toEqual(['FALL', 'SPRING'])
    expect(termTypeOptions(data, 'y25').map((o) => o.value)).toEqual(['SUMMER'])
    expect(termTypeOptions(data).map((o) => o.value)).toEqual(['FALL', 'SPRING', 'SUMMER'])
    expect(termTypeOptions({ ...data, academicTerms: [] }).map((o) => o.value)).toEqual(['FALL'])
  })
})

describe('reconcile', () => {
  const base = { academicYearId: 'y26', termType: 'FALL', comparison: 'NONE' as const }
  it('keeps a valid selection', () => {
    const s = { ...base, regionId: 'east', propertyId: 'p1' }
    expect(reconcile(s, data)).toEqual(s)
  })
  it('drops a property outside the chosen region and an unknown region', () => {
    expect(reconcile({ ...base, regionId: 'east', propertyId: 'p2' }, data).propertyId).toBeUndefined()
    expect(reconcile({ ...base, regionId: 'nowhere' }, data).regionId).toBeUndefined()
  })
  it('replaces an unknown year with the default, and a term type the year lacks with its first', () => {
    expect(reconcile({ ...base, academicYearId: 'gone' }, data).academicYearId).toBe('y26')
    expect(reconcile({ ...base, academicYearId: 'y25', termType: 'FALL' }, data).termType).toBe('SUMMER')
  })
})

describe('labels', () => {
  const s = { academicYearId: 'y26', termType: 'FALL', comparison: 'PRIOR_YEAR' as const }
  it('names the scope by property, region, or everything', () => {
    expect(scopeLabel({ ...s, propertyId: 'p1' }, data)).toBe('Harborstone')
    expect(scopeLabel({ ...s, regionId: 'west' }, data)).toBe('West')
    expect(scopeLabel(s, data)).toBe('All properties in scope')
    expect(scopeLabel(s, { ...data, regions: [data.regions[0]] })).toBe('East')
  })
  it('names the term', () => {
    expect(termLabel(s, data)).toBe('Fall 2026-27')
    expect(termLabel({ ...s, academicYearId: undefined }, data)).toBe('Fall')
    expect(termTypeLabel('OTHER')).toBe('Other')
  })
  it('builds the chips and the one-line summary', () => {
    expect(contextItems(s, data).map((i) => [i.key, i.value])).toEqual([['scope', 'All properties in scope'], ['term', 'Fall 2026-27'], ['comparison', 'Same point last year']])
    expect(contextSummary({ ...s, regionId: 'east' }, data)).toBe('East · Fall 2026-27')
    expect(comparisonLabel('NONE')).toBe('No comparison')
  })
})

describe('toAnalyticsFilters', () => {
  it('carries the whole selection', () => {
    expect(toAnalyticsFilters({ regionId: 'east', academicYearId: 'y26', termType: 'FALL', comparison: 'NONE' })).toEqual({ regionId: 'east', propertyId: undefined, academicYearId: 'y26', termType: 'FALL', comparison: 'NONE' })
  })
})

describe('freshnessLabel', () => {
  it('says the status in words, with the time when there is one', () => {
    expect(freshnessLabel('ILLUSTRATIVE', undefined)).toBe('Illustrative demo data')
    expect(freshnessLabel('STALE', 'not a date')).toBe('Stale')
    expect(freshnessLabel('CURRENT', '2026-12-06T15:30:00Z', 'UTC')).toBe('Current · as of Dec 6, 2026, 3:30 PM')
  })
})
