import { describe, expect, it } from 'vitest'
import type { LeasingPlanAvailability, PublicPropertySummary } from '../../../shared/api/types'
import { asOfText, availabilityWords, bedroomLabel, EMPTY_FILTER, EMPTY_LEAD, filterProperties, isFiltered, leadHeading, leadSchema, LEASING_LIVE_PAGES, openBedsText, rateText, resultCount, serverLeadErrors, termLabel } from './leasingBrowse'
import { isLivePage } from './familyTasks'

const p = (name: string, campus: string, amenities: string[], beds: number[], availabilityStatus: PublicPropertySummary['availabilityStatus'] = 'UNKNOWN'): PublicPropertySummary => ({
  id: name, name, campusName: campus, universityName: campus + ' University', marketName: 'Market', propertyType: 'Mid Rise', headline: 'h',
  amenities: amenities.map((code) => ({ code, label: code })), bedroomOptions: beds, availabilityStatus, fromMonthlyRate: null, roomTypes: [], leaseMonths: [], features: [],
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

describe('availability', () => {
  const plan = (o: Partial<LeasingPlanAvailability>): LeasingPlanAvailability => ({ floorPlanCode: 'A', status: 'OPEN', statusLabel: '', openBeds: 12, monthlyRatePerBed: 850, rateAsOf: '2026-08-01', ...o })
  it('keeps only places that look open when asked, and an unknown place is not open', () => {
    const l = [p('A', 'x', [], [1], 'OPEN'), p('B', 'x', [], [1], 'FEW'), p('C', 'x', [], [1], 'NONE'), p('D', 'x', [], [1], 'UNKNOWN')]
    expect(filterProperties(l, { ...EMPTY_FILTER, openOnly: true }).map((x) => x.name)).toEqual(['A', 'B'])
    expect(isFiltered({ ...EMPTY_FILTER, openOnly: true })).toBe(true)
  })
  it('says unknown is unknown, never none', () => {
    expect(availabilityWords('UNKNOWN')).toBe('Availability unknown')
    expect(availabilityWords('NONE')).toBe('No beds open')
  })
  it('shows a count only when the server sent one', () => {
    expect(openBedsText(plan({}))).toBe('About 12 beds open')
    expect(openBedsText(plan({ openBeds: 1 }))).toBe('About 1 bed open')
    expect(openBedsText(plan({ openBeds: 0 }))).toBe('No beds open')
    expect(openBedsText(plan({ openBeds: null }))).toBe('Ask a person')
  })
  it('shows a rate per bed or says price on request, never a total', () => {
    expect(rateText(plan({}))).toBe('$850 a month per bed')
    expect(rateText(plan({ monthlyRatePerBed: null }))).toBe('Price on request')
  })
  it('reads the count date as written and says when there is none', () => {
    expect(asOfText({ asOf: '2026-12-01' })).toBe('Count dated 1 Dec 2026')
    expect(asOfText({ asOf: null })).toBe('No recent property count')
  })
  it('asks about the waitlist when nothing is known to be open', () => {
    expect(leadHeading('Maple Row', 'WAITLIST')).toBe('Ask a person about the waitlist at Maple Row')
    expect(leadHeading('Maple Row', 'ASK')).toBe('Ask a person about Maple Row')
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
