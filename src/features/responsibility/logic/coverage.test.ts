import { describe, expect, it } from 'vitest'
import type { ResponsibilityOverview } from '../../../shared/api/types'
import { groupGaps, nameList, rowsFor } from './coverage'

const overview: ResponsibilityOverview = {
  duties: [{ dutyCode: 'LEASING', label: 'Leasing' }, { dutyCode: 'TURNS', label: 'Turns' }, { dutyCode: 'DATA', label: 'Data feeds' }],
  scopes: [],
  assignments: [{ dutyCode: 'TURNS', scopeTypeCode: 'PROPERTY', scopeId: 'p1', primaryUserId: 'u1', primaryName: 'A' }],
  gaps: [
    { propertyId: 'p1', propertyName: 'One', dutyCode: 'TURNS', noPrimary: false },
    { propertyId: 'p1', propertyName: 'One', dutyCode: 'LEASING', noPrimary: true },
  ],
}

describe('responsibility coverage', () => {
  it('lists duties with a gap, those with nobody first', () => {
    expect(groupGaps(overview).map((d) => [d.dutyCode, d.nobody, d.noBackup])).toEqual([['LEASING', ['One'], []], ['TURNS', [], ['One']]])
  })
  it('shows only who is named at the place itself', () => {
    expect(rowsFor(overview, 'p1').map((r) => r.assignment?.primaryName)).toEqual([undefined, 'A', undefined])
  })
  it('shortens a long list of names', () => {
    expect(nameList(['a', 'b'])).toBe('a, b')
    expect(nameList(['a', 'b', 'c', 'd', 'e', 'f'])).toBe('a, b, c, d and 2 more')
  })
})
