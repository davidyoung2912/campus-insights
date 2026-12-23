import { describe, expect, it } from 'vitest'
import { inboxSplitPicture, measureBarsPicture, nextStepCalendarPicture, ownerTilesPicture, shareTilesPicture } from '../features/constituent/domain/leasingDeskPictures'
import { closeoutSplitPicture, readinessRingPicture, routeJourneyPicture } from '../features/constituent/domain/leasingTourDayPictures'
import type { DeskLeadCard, DeskLeadSummary, DeskQualityData, DeskShareCard, TourDayProperty } from '../shared/api/types'

// The VP8 mappings: each picture says only what the response said.

const lead = (id: string, owner: string | null, mine: boolean, contacted: boolean) => ({ id, givenName: id, owner, mine, contacted, propertyName: 'P' }) as unknown as DeskLeadSummary

describe('leasing desk and tour day pictures', () => {
  it('gives each lead one equal part, unowned first, then yours', () => {
    const leads = [lead('c', 'Cam', false, true), lead('a', 'Me', true, false), lead('b', null, false, false)]
    expect(inboxSplitPicture(leads).marks.map((m) => [m.id, m.value, m.valueText])).toEqual([['b', 1, 'No owner, not replied'], ['a', 1, 'You, not replied'], ['c', 1, 'Cam, replied']])
    expect(ownerTilesPicture(leads).marks.map((m) => m.group)).toEqual(['No owner', 'You', 'Cam'])
  })
  it('hatches a measure with no value, never 0', () => {
    const q = { measures: [{ code: 'A', title: 'A', value: null, numerator: 0, denominator: 0, basis: 'b' }] } as unknown as DeskQualityData
    expect(measureBarsPicture(q).marks[0]).toMatchObject({ hidden: true, value: null, valueText: 'Not available' })
  })
  it('marks a step past its day as overdue against the server’s today', () => {
    const card = { today: '2026-12-22', latestDueOn: '2027-01-05', lead: { nextStep: 'Call', nextDueOn: '2026-12-20' } } as unknown as DeskLeadCard
    expect(nextStepCalendarPicture(card).marks.map((m) => m.state)).toEqual(['bad', 'later'])
  })
  it('leaves out a bed count the card did not send', () => {
    const card = { monthlyRatePerBed: null, openBeds: null, termLabel: 'Fall', availabilityLabel: 'Ask' } as unknown as DeskShareCard
    expect(shareTilesPicture(card).marks.map((m) => [m.id, m.stateText])).toEqual([['rate', 'No published rate'], ['availability', 'Ask']])
  })
  it('numbers the route and says which stop is closed', () => {
    const p = { propertyId: 'p', name: 'P', stops: [{ kind: 'TOPIC', name: 'T' }, { kind: 'STOP', name: 'Gym', closed: 'Works' }] } as unknown as TourDayProperty
    expect(routeJourneyPicture(p).marks.map((m) => [m.label, m.state])).toEqual([['1. Gym', 'bad']])
  })
  it('draws readiness only for a checked property, matching failures by label', () => {
    const items = [{ code: 'A', label: 'Keys' }, { code: 'B', label: 'Lights' }]
    expect(readinessRingPicture({ readiness: null } as unknown as TourDayProperty, items).marks).toEqual([])
    const checked = { propertyId: 'p', readiness: { failed: ['Lights'] } } as unknown as TourDayProperty
    expect(readinessRingPicture(checked, items).marks.map((m) => m.state)).toEqual(['done', 'bad'])
  })
  it('splits a closed day by the server’s counts, without the overlapping ones', () => {
    const p = { closeout: { attended: 2, noShow: 0, cancelled: 1, moved: 3, unrecorded: 0 } } as unknown as TourDayProperty
    expect(closeoutSplitPicture(p).marks.map((m) => [m.id, m.value])).toEqual([['attended', 2], ['cancelled', 1]])
  })
})
