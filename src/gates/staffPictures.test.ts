import { describe, expect, it } from 'vitest'
import { concernTilesPicture, dutyRingPicture } from '../features/constituent/domain/livingAssistantPictures'
import { arrivalLanesPicture, sharedDueRailPicture, sharedRingPicture } from '../features/constituent/domain/livingHouseholdPictures'
import { patternBarsPicture, pulseRatingPicture } from '../features/constituent/domain/livingManagerPictures'
import { countMark } from '../features/constituent/domain/serverCounts'
import { inboxLanesPicture, INBOX_CARDS } from '../features/constituent/domain/teamPictures'
import { headsUpRail, teamIncidentRiver } from '../shared/coordination/logic/pictures'
import type { AssistantWorkspace, HeadsUpData, HouseholdWorkspace, Inbox, IncidentSummary, LivingManagerWorkspace } from '../shared/api/types'

// The VP11 mappings: each picture says only what the response said.

describe('campus living roommate and staff pictures', () => {
  const household = {
    tasks: [
      { id: 'a', title: 'Bins', assignee: 'Sam', due: '2027-01-02', done: false, private: false, notes: [] },
      { id: 'b', title: 'Mine only', assignee: null, due: '2027-01-03', done: false, private: true, notes: [] },
    ],
    arrivals: [{ name: 'Sam', isMe: false, date: null, when: null }, { name: 'Ari', isMe: true, date: '2027-01-05', when: 'Morning' }],
  } as unknown as HouseholdWorkspace

  it('leaves a private task out of the shared pictures', () => {
    expect(sharedRingPicture(household).marks.map((m) => m.id)).toEqual(['a'])
    expect(sharedDueRailPicture(household).marks.map((m) => m.id)).toEqual(['a'])
  })
  it('places only booked arrivals', () => {
    expect(arrivalLanesPicture(household).marks).toMatchObject([{ label: 'Ari (you)', lane: '5 Jan', time: 'Morning' }])
  })
  it('draws a count only when the server wrote a number', () => {
    expect(countMark('a', 'A', '12')).toMatchObject({ value: 12, hidden: false })
    expect(countMark('b', 'B', 'Fewer than 5')).toMatchObject({ value: null, hidden: true, valueText: 'Fewer than 5' })
    const d = { patterns: [{ source: 'Desk', label: 'Keys', count: 'Fewer than 5' }] } as unknown as LivingManagerWorkspace
    expect(patternBarsPicture(d).marks[0]).toMatchObject({ hidden: true })
  })
  it('hatches a rating the server withheld', () => {
    const d = { pulses: [{ id: 'p', question: 'Q', averageRating: null }] } as unknown as LivingManagerWorkspace
    expect(pulseRatingPicture(d).marks[0]).toMatchObject({ hidden: true, value: null })
  })
  it('gives one ring mark to each duty step, and one tile to each concern', () => {
    const d = {
      duties: [{ id: 't', title: 'T', steps: [{ id: '1', text: 'One', done: true }, { id: '2', text: 'Two', done: false }] }],
      concerns: [{ id: 'c', category: 'Lighting', place: 'Lobby', danger: true, urgency: 'Today', routeTo: 'Maintenance' }],
    } as unknown as AssistantWorkspace
    expect(dutyRingPicture(d).marks.map((m) => m.state)).toEqual(['done', 'later'])
    expect(concernTilesPicture(d).marks).toMatchObject([{ group: 'Lobby', state: 'bad' }])
  })
})

describe('team pictures', () => {
  it('keeps the oldest inbox rows in each lane', () => {
    const rows = Array.from({ length: INBOX_CARDS + 2 }, (_, n) => ({ sourceCode: 'S', rowId: String(n), title: String(n), sinceUtc: `2026-12-${String(20 - n).padStart(2, '0')}T00:00:00Z`, reason: 'r' }))
    const marks = inboxLanesPicture({ needsMe: rows, waiting: [], comingUp: [], info: [] } as unknown as Inbox).marks
    expect(marks).toHaveLength(INBOX_CARDS)
    expect(marks[0]!.label).toBe(String(INBOX_CARDS + 1))
  })
  it('marks a late incident report and a closed heads-up', () => {
    const incident = { id: 'i', title: 'Leak', state: 'OPEN', reportLate: true, declaredAtUtc: '2026-12-20T10:00:00Z', reference: 'INC-1' } as IncidentSummary
    expect(teamIncidentRiver([incident]).marks[0]).toMatchObject({ state: 'bad', stateText: 'Report late' })
    const headsUp = { id: 'h', text: 'Freeze', expectedDate: '2026-12-28', outcome: 'PREVENTED', propertyName: 'P' } as HeadsUpData
    expect(headsUpRail([headsUp]).marks[0]).toMatchObject({ state: 'done', detail: ['P', 'Nobody named'] })
  })
})
