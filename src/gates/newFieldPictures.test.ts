import { describe, expect, it } from 'vitest'
import { evidenceBars } from '../features/assistant/logic/evidenceTable'
import { fireHistory } from '../features/automations/logic/pictures'
import { missHistory } from '../features/predictions/logic/pictures'
import { propertyBars } from '../features/season/logic/pictures'
import { measureSharesPicture } from '../features/constituent/domain/livingManagerPictures'
import { measureSeriesPicture } from '../features/constituent/domain/leasingRecoveryPictures'
import { stageJourneyPicture } from '../features/constituent/domain/leasingApplicantPictures'
import { eventPlacesPicture } from '../features/living/domain/residentLaterPictures'
import { unitPicture } from '../features/turns/logic/pictures'
import { tourDay } from '../shared/coordination/logic/pictures'
import { skylinePicture } from '../shared/widgets/logic/skyline'

/** The pictures that needed new fields (docs/visual-pages-plan.md, VP13a). Every figure comes from the response. */
describe('Pictures drawn from the new fields', () => {
  it('places a visit across its window, and lists one without minutes', () => {
    const marks = tourDay({ tours: [], visits: [
      { workOrderCode: 'W1', window: 'MORNING', status: 'ACCEPTED', startMinute: 480, endMinute: 720 },
      { workOrderCode: 'W2', window: 'ANYTIME', status: 'ACCEPTED' },
    ] }).marks
    expect(marks[0]).toMatchObject({ lane: 'Visits', time: 'Morning', start: 480, finish: 720 })
    expect(marks[1]!.start).toBeUndefined()
  })

  it('draws places left only for events to come with a limit', () => {
    const event = (id: string, spotsLeft: number | null, capacity: number | null, status = 'OPEN') =>
      ({ id, kind: 'SOCIAL', kindLabel: 'Social', title: id, detail: '', place: 'Lobby', date: '2026-12-30', startMinute: 0, endMinute: 60, spotsLeft, capacity, status, dietOffered: [], myDiet: [], canRsvp: true, interested: false })
    const marks = eventPlacesPicture({ today: '2026-12-23', items: [event('a', 3, 20), event('b', null, null), event('c', 1, 5, 'PAST')], diets: [], maxUpcoming: 3, maxDiet: 3, note: '', kinds: [], interests: [] }).marks
    expect(marks).toMatchObject([{ id: 'a', value: 3, target: 20, valueText: '3 of 20 left' }])
  })

  it('draws a share only where the server sent its figures', () => {
    const measures = [
      { label: 'Repairs completed', value: '80%', definition: 'd', percent: 80, numerator: 12, denominator: 15 },
      { label: 'Question response rate', value: 'Unavailable', definition: 'd', percent: null },
    ]
    expect(measureSharesPicture({ measures } as unknown as Parameters<typeof measureSharesPicture>[0]).marks).toMatchObject([{ value: 80, valueText: '80% (12 of 15)' }])
  })

  it('follows the reported stages with those that can still come, undated', () => {
    const marks = stageJourneyPicture([{ status: 'SUBMITTED', label: 'Sent', observedAtUtc: '2026-12-20T10:00:00Z' }] as Parameters<typeof stageJourneyPicture>[0], [{ code: 'APPROVED', label: 'Decision' }]).marks
    expect(marks.map((m) => [m.label, m.state, m.date])).toEqual([['Sent', 'current', '2026-12-20'], ['Decision', 'later', undefined]])
  })

  it('stacks turn units by building and floor', () => {
    const unit = (unitCode: string, floorNumber: number) => ({ turnId: unitCode, unitCode, buildingCode: 'A', stageCode: 'CLEAN', daysInStage: 1, moveInDate: '2026-12-30', daysToMoveIn: 7, riskCode: 'ON_TRACK', failedInspections: 0, floorNumber })
    const marks = unitPicture({ items: [unit('201', 2), unit('101', 1)] } as unknown as Parameters<typeof unitPicture>[0]).marks
    expect(marks.map((m) => m.group)).toEqual(['Building A, floor 1', 'Building A, floor 2'])
  })

  it('gives a tower a footprint from the property beds, and says the figure', () => {
    const items = ['a', 'b', 'c'].map((id) => ({ label: id, value: 1, unit: 'PERCENT', route: id }))
    const marks = skylinePicture('t', items as Parameters<typeof skylinePicture>[1], (i) => ({ propertyId: i.label, propertyCode: i.label, regionName: 'North', rentableBeds: 400 }))!.marks
    expect(marks[0]).toMatchObject({ footprint: 400 })
    expect(marks[0]!.detail).toContain('400 rentable beds')
  })

  it('hatches a manager figure the server does not have', () => {
    const marks = measureSeriesPicture({ title: 't', limit: 100, points: [{ label: 'a', value: null, valueText: 'Not available' }, { label: 'b', value: 40, valueText: '40.0%', target: 50, targetText: 'similar 50.0%' }] }).marks
    expect(marks).toMatchObject([{ hidden: true, value: null, valueText: 'Not available' }, { value: 40, target: 50 }])
  })

  it('replays a season week from the running totals the server sent', () => {
    const property = (simulatedLeases: number) => ({ propertyId: 'p', propertyName: 'P', seededLeases: 9, simulatedLeases, workOpened: 0, workDone: 0 })
    const run = { weekNo: 2, properties: [property(8)], weeks: [{ weekNo: 1, properties: [property(3)] }, { weekNo: 2, properties: [property(8)] }] } as unknown as Parameters<typeof propertyBars>[0]
    expect(propertyBars(run, false, 1)).toMatchObject({ title: 'Leases this season, by property, to the end of week 1', marks: [{ value: 3 }] })
    expect(propertyBars(run, false, 2).marks[0]!.value).toBe(8)
  })

  it('draws the miss history and the dates drafts were made', () => {
    const p = { code: 'turns', relativeLimit: true, unit: 'PERCENT', misses: [{ period: 'Jan 2026', miss: 0.1 }, { period: 'Feb 2026', miss: null }] } as unknown as Parameters<typeof missHistory>[0]
    expect(missHistory(p).marks.map((m) => [m.label, m.hidden])).toEqual([['Jan 2026', false], ['Feb 2026', true]])
    expect(fireHistory([{ automationTitle: 'A', propertyName: 'P', createdAtUtc: '2026-12-01T08:00:00Z', state: 'USED' }]).marks[0]).toMatchObject({ lane: 'A', date: '2026-12-01', state: 'done' })
  })

  it('charts evidence only when every row has a figure at or above zero', () => {
    const row = (item: string, number: number | null) => ({ label: 'KNOWN', item, value: String(number), number })
    const table = (rows: ReturnType<typeof row>[]) => ({ title: 't', rows }) as unknown as Parameters<typeof evidenceBars>[0]
    expect(evidenceBars(table([row('a', 1), row('b', 2)]))!.marks).toHaveLength(2)
    expect(evidenceBars(table([row('a', 1), row('b', -2)]))).toBeNull()
    expect(evidenceBars(table([row('a', 1), row('b', null)]))).toBeNull()
    expect(evidenceBars(table([row('a', 1)]))).toBeNull()
  })
})
