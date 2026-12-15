import { describe, expect, it } from 'vitest'
import type { PublicPropertySummary } from '../../../shared/api/types'
import { bedroomLabel, EMPTY_FILTER, EMPTY_LEAD, filterProperties, isFiltered, leadSchema, LEASING_LIVE_PAGES, resultCount, serverLeadErrors, termLabel } from './leasingBrowse'
import { isLivePage } from './familyTasks'

const p = (name: string, campus: string, amenities: string[], beds: number[]): PublicPropertySummary => ({
  id: name, name, campusName: campus, universityName: campus + ' University', marketName: 'Market', propertyType: 'Mid Rise', headline: 'h',
  amenities: amenities.map((code) => ({ code, label: code })), bedroomOptions: beds,
})
const list = [p('Maple Row', 'Eastbridge', ['POOL', 'LAUNDRY'], [1, 2]), p('Cedar Commons', 'River City', ['LAUNDRY'], [0, 4]), p('Oak Terrace', 'Grand Mesa', ['POOL'], [2])]

describe('filtering the properties', () => {
  it('shows all with no filter', () => expect(filterProperties(list, EMPTY_FILTER)).toHaveLength(3))
  it('matches text on property, campus, university or market, ignoring case', () => {
    expect(filterProperties(list, { ...EMPTY_FILTER, text: 'EASTBRIDGE' }).map((x) => x.name)).toEqual(['Maple Row'])
    expect(filterProperties(list, { ...EMPTY_FILTER, text: 'market' })).toHaveLength(3)
  })
  it('needs every chosen amenity and an offered bedroom count', () => {
    expect(filterProperties(list, { ...EMPTY_FILTER, amenities: ['POOL', 'LAUNDRY'] }).map((x) => x.name)).toEqual(['Maple Row'])
    expect(filterProperties(list, { ...EMPTY_FILTER, bedrooms: 2 }).map((x) => x.name)).toEqual(['Maple Row', 'Oak Terrace'])
    expect(filterProperties(list, { ...EMPTY_FILTER, bedrooms: 3 })).toEqual([])
  })
  it('knows when a filter is on and says how many match', () => {
    expect(isFiltered(EMPTY_FILTER)).toBe(false)
    expect(isFiltered({ ...EMPTY_FILTER, bedrooms: 0 })).toBe(true)
    expect(resultCount(3, 3)).toBe('3 properties')
    expect(resultCount(1, 3)).toBe('1 property of 3')
    expect(resultCount(0, 3)).toMatch(/No property matches/)
  })
})

describe('words', () => {
  it('names bedroom counts and terms', () => {
    expect([0, 1, 3].map(bedroomLabel)).toEqual(['Studio', '1 bedroom', '3 bedrooms'])
    expect(termLabel('FALL_2027')).toBe('Fall 2027')
    expect(termLabel('FLEXIBLE')).toBe('Flexible')
  })
})

describe('the lead form', () => {
  const ok = { ...EMPTY_LEAD, givenName: 'Dana', email: 'dana@example.com', consent: true }
  it('accepts a complete form', () => expect(leadSchema.safeParse(ok).success).toBe(true))
  it('needs a name, an email and the consent tick', () => {
    const r = leadSchema.safeParse({ ...EMPTY_LEAD })
    expect(r.success).toBe(false)
    expect(r.error?.issues.map((i) => i.path[0]).sort()).toEqual(['consent', 'email', 'givenName'])
  })
  it('needs a phone number only when a call is chosen, and checks one when given', () => {
    expect(leadSchema.safeParse({ ...ok, followUp: 'PHONE' }).success).toBe(false)
    expect(leadSchema.safeParse({ ...ok, followUp: 'PHONE', phone: '+1 (555) 010-2030' }).success).toBe(true)
    expect(leadSchema.safeParse({ ...ok, phone: 'call me' }).success).toBe(false)
  })
  it('reads the server messages for its own fields, any letter case', () => {
    expect(serverLeadErrors({ email: ['Enter a valid email address.'], challenge: ['Wait.'], other: ['x'] })).toEqual({ email: 'Enter a valid email address.', challenge: 'Wait.' })
    expect(serverLeadErrors(undefined)).toEqual({})
  })
})

describe('live pages', () => {
  it('are registered so the page draws data instead of its plan', () => {
    for (const k of LEASING_LIVE_PAGES) { const [a, t, g] = k.split('/'); expect(isLivePage(a!, t!, g!)).toBe(true) }
  })
})
