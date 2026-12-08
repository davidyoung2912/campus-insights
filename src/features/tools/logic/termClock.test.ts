import { describe, expect, it } from 'vitest'
import type { FilterContextData } from '../../../shared/api/types'
import { addDays, daysBetween, termsInScope, todayIso, untilText } from './termClock'

describe('calendar arithmetic', () => {
  it('counts days across months and leap years', () => {
    expect(daysBetween('2028-02-28', '2028-03-01')).toBe(2)
    expect(daysBetween('2026-12-07', '2026-12-01')).toBe(-6)
    expect(addDays('2026-12-25', 10)).toBe('2027-01-04')
    expect(addDays('2026-03-01', -1)).toBe('2026-02-28')
  })
  it('refuses dates that do not exist', () => {
    expect(daysBetween('2026-02-30', '2026-03-01')).toBeNull()
    expect(addDays('soon', 1)).toBeNull()
    expect(addDays('2026-01-01', 1.5)).toBeNull()
  })
  it('says how long', () => {
    expect(untilText(0)).toBe('today')
    expect(untilText(1)).toBe('in 1 day')
    expect(untilText(23)).toBe('in 23 days (3 weeks and 2 days)')
    expect(untilText(-14)).toBe('14 days (2 weeks) ago')
    expect(todayIso(new Date(2026, 0, 5, 23, 30))).toBe('2026-01-05')
  })
})

describe('terms in scope', () => {
  const filters = {
    properties: [{ propertyId: 'p1', regionId: 'n', campusId: 'c1' }, { propertyId: 'p2', regionId: 's', campusId: 'c2' }],
    academicTerms: [
      { campusId: 'c2', academicYearId: 'y', termTypeCode: 'FALL', startDate: '2027-08-30' },
      { campusId: 'c1', academicYearId: 'y', termTypeCode: 'FALL', startDate: '2027-08-23' },
      { campusId: 'c1', academicYearId: 'y', termTypeCode: 'SPRING', startDate: '2028-01-10' },
    ],
  } as unknown as FilterContextData
  it('follows the property, else the region, else everything', () => {
    const starts = (scope: object) => termsInScope(filters, { academicYearId: 'y', termType: 'FALL', ...scope }).map((t) => t.startDate)
    expect(starts({ propertyId: 'p2' })).toEqual(['2027-08-30'])
    expect(starts({ regionId: 'n' })).toEqual(['2027-08-23'])
    expect(starts({})).toEqual(['2027-08-23', '2027-08-30'])
  })
})
