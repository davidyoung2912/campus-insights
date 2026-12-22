import { describe, expect, it } from 'vitest'
import type { PublicPropertySummary } from '../../../shared/api/types'
import { EMPTY_FILTER, filterFromParams, filterProperties, filterToParams, leaseFitsTerm, matchReasons, type BrowseFilter } from './leasingBrowse'
import { tourCalendar } from './leasingCalendar'
import { EMPTY_SHORTLIST, MAX_COMPARE, parseShortlist, setPlaceText, togglePlace, togglePlan } from './leasingShortlist'

const p: PublicPropertySummary = {
  id: 'a', name: 'Maple Row', campusName: 'c', universityName: 'u', marketName: 'm', propertyType: 'Garden', headline: 'h', amenities: [], bedroomOptions: [2], availabilityStatus: 'OPEN',
  fromMonthlyRate: 850, roomTypes: ['PRIVATE'], leaseMonths: [10, 12], features: ['PETS_ALLOWED'],
}

describe('the discovery filters', () => {
  const f: BrowseFilter = { ...EMPTY_FILTER, term: 'FALL', maxRent: 900, roomType: 'PRIVATE', features: ['PETS_ALLOWED'] }
  it('meet every part, and a property without a published rent is not within a budget', () => {
    expect(filterProperties([p], f)).toHaveLength(1)
    expect(filterProperties([{ ...p, fromMonthlyRate: null }], f)).toHaveLength(0)
    expect(filterProperties([p], { ...f, term: 'SPRING' })).toHaveLength(0)
    expect(filterProperties([p], { ...f, features: ['LIFT'] })).toHaveLength(0)
  })
  it('says why a property matches, and nothing when nothing was asked', () => {
    expect(matchReasons(p, f)).toContain('Published rent from $850 a month per bed')
    expect(matchReasons(p, EMPTY_FILTER)).toEqual([])
  })
  it('matches a term to lease lengths', () => {
    expect(leaseFitsTerm([5, 12], 'SPRING')).toBe(true)
    expect(leaseFitsTerm([5], 'FALL')).toBe(false)
  })
  it('survives the address and ignores what it does not offer', () => {
    expect(filterFromParams(filterToParams(f))).toEqual(f)
    expect(filterFromParams(new URLSearchParams('term=SUMMER&max=abc&has=POOL,<x>'))).toEqual(EMPTY_FILTER)
  })
})

describe('the device shortlist', () => {
  it('keeps and drops places, with a label and note', () => {
    let s = togglePlace(EMPTY_SHORTLIST, 'a', 'Maple Row')
    s = setPlaceText(s, 'a', 'First choice', 'Near the bus')
    expect(parseShortlist(JSON.stringify(s))).toEqual(s)
    expect(togglePlace(s, 'a', 'Maple Row').places).toEqual([])
  })
  it('compares no more than three plans', () => {
    let s = EMPTY_SHORTLIST
    for (const planCode of ['A', 'B', 'C', 'D']) s = togglePlan(s, { propertyId: 'a', planCode })
    expect(s.plans).toHaveLength(MAX_COMPARE)
  })
  it('drops anything unexpected', () => {
    expect(parseShortlist('nonsense')).toEqual(EMPTY_SHORTLIST)
    expect(parseShortlist('{"places":[{"propertyId":1}],"plans":"x"}')).toEqual(EMPTY_SHORTLIST)
  })
})

describe('the calendar file', () => {
  it('holds the local start and end', () => {
    const ics = tourCalendar({ reference: 'r', propertyName: 'Maple Row, East', slotDate: '2026-12-31', startTime: '23:45', minutes: 30, hostName: null })
    expect(ics).toContain('DTSTART:20261231T234500\r\n')
    expect(ics).toContain('DTEND:20270101T001500')
    expect(ics).toContain('SUMMARY:Tour of Maple Row\\, East')
  })
})
