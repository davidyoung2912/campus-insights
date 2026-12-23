import { describe, expect, it } from 'vitest'
import { turnBoardPicture, turnBoardPoints } from '../features/constituent/domain/crewPictures'
import { chargeFacts, chargeRailPicture, chargeSplitPicture } from '../features/constituent/domain/familyPictures'
import { capacityPicture, minutesOf, tourLanesPicture, tourPoints } from '../features/constituent/domain/tourPictures'
import { noiBridgeRows, noiPoints, noiTreePicture } from '../features/finance/logic/noiPictures'
import { skylinePicture } from '../shared/widgets/logic/skyline'
import { depositSplitPicture, depositStepsPicture, journeyPicture, journeyPoints } from '../features/living/domain/pictures'
import { terrainPicture } from '../features/work/logic/aheadPictures'
import { showMePoints } from '../shared/visual/logic/showMe'
import type { CrewBatchData, FamilyChargesData, Horizon, NoiTreeNode, TourDay } from '../shared/api/types'

// The VP1 showcase mappings: each picture says only what the response said.

describe('Living pictures', () => {
  it('walks the six phases and marks where the resident is', () => {
    const data = journeyPicture({ code: 'DAILY' }, { leaseStart: '2026-08-15', leaseEnd: '2027-07-31' }, '2026-12-22')
    expect(data.marks.map((m) => m.state)).toEqual(['done', 'done', 'current', 'next', 'later', 'later'])
    expect(journeyPoints(data).map((p) => p.text)).toEqual(['You are here: Daily Routine. Lease 15 Aug to 31 Jul.', 'Next: Community.'])
  })
  it('splits the deposit and marks the next step', () => {
    const split = depositSplitPicture({ held: 500, agreed: 50, onHold: 25, toReturn: 425, lines: [] }, false)
    expect(split.marks.map((m) => m.value)).toEqual([425, 50, 25])
    expect(depositStepsPicture([{ code: 'a', label: 'A', done: true }, { code: 'b', label: 'B', done: false }, { code: 'c', label: 'C', done: false }]).marks.map((m) => m.state)).toEqual(['done', 'next', 'later'])
  })
})

describe('Family pictures', () => {
  const data = {
    asOfDate: '2026-12-22', currency: 'USD', balanceDue: 70,
    charges: [{ id: 'a', title: 'Deposit', amount: 30, dueDate: '2026-11-01', state: 'PAID' }, { id: 'b', title: 'Parking', amount: 70, dueDate: '2026-12-01', state: 'OVERDUE' }],
  } as unknown as FamilyChargesData
  it('places each charge and takes the balance from the server', () => {
    expect(chargeRailPicture(data).marks.map((m) => [m.state, m.row])).toEqual([['done', 'charge-a'], ['bad', 'charge-b']])
    expect(chargeSplitPicture(data).title).toBe('Paid and due: $70.00 still to pay')
    expect(showMePoints(chargeFacts(data))[0]!.text).toBe('Parking is overdue. It was due 1 Dec.')
  })
})

describe('Crew turn board', () => {
  const batch = (id: string, floor: number, workDate: string, state: string) => ({
    id, propertyName: 'P', buildingCode: 'B', floorNumber: floor, workDate, phaseTitle: 'Paint',
    units: [{ turnId: `t${id}`, unitCode: `${floor}01`, state, stateLabel: state, readinessLabel: 'Ready' }],
  }) as unknown as CrewBatchData
  it('rows units by floor and marks those past their day', () => {
    const board = turnBoardPicture([batch('2', 10, '2026-12-20', 'PENDING'), batch('1', 2, '2026-12-22', 'REWORK')], '2026-12-22')
    expect(board.marks.map((m) => [m.group, m.state])).toEqual([['P B, floor 2', 'bad'], ['P B, floor 10', 'watch']])
    expect(turnBoardPoints(board).map((p) => p.text)).toEqual(['Unit 201 was sent back for rework.', 'Unit 1001 is past its day.'])
  })
})

describe('Tour day', () => {
  const day = {
    dayLabel: 'Tue 22 Dec',
    capacity: [{ propertyId: 'p', propertyName: 'P', startTime: '14:30', timeLabel: '2:30 pm', capacity: 2, booked: 2, hostName: 'Sam' }],
    tours: [{ id: 'x', propertyId: 'p', propertyName: 'P', givenName: 'Ana', timeLabel: '2:30 pm', status: 'BOOKED', statusLabel: 'Booked', hostName: null, partySize: 1, flags: [], arrivedAtUtc: null }],
  } as unknown as TourDay
  it('places tours by the time of their capacity row', () => {
    expect(minutesOf('14:30')).toBe(870)
    const lanes = tourLanesPicture(day)
    expect(lanes.marks[0]).toMatchObject({ lane: 'No host', start: 870, state: 'next' })
    expect(tourPoints(lanes)[0]!.text).toBe('Ana at 2:30 pm has no host.')
    expect(capacityPicture(day).marks[0]).toMatchObject({ value: 2, target: 2, valueText: '2 of 2 booked' })
  })
})

describe('Insights pictures', () => {
  const item = (label: string, value: number) => ({ label, value, unit: 'PERCENT', route: `/properties/${label}` })
  const propertyOf = (i: { label: string }) => ({ propertyId: i.label, propertyCode: i.label.toUpperCase(), regionName: 'North' })
  it('draws a skyline from zero only', () => {
    expect(skylinePicture('t', [item('a', 0.9), item('b', 0.8), item('c', 0.7)], propertyOf)!.marks.map((m) => [m.label, m.valueText])).toEqual([['A', '90.0%'], ['B', '80.0%'], ['C', '70.0%']])
    expect(skylinePicture('t', [item('a', 0.9), item('b', -0.1), item('c', 0.7)], propertyOf)).toBeNull()
    expect(skylinePicture('t', [item('a', 0.9)], propertyOf)).toBeNull()
  })
  const node = (level: string, label: string, impact: number, children: NoiTreeNode[] = []): NoiTreeNode =>
    ({ level, label, impact, actual: impact, budget: 0, favorability: impact < 0 ? 'UNFAVORABLE' : 'FAVORABLE', children, related: [] })
  const root = node('NOI', 'NOI', -10, [node('LINE', 'Revenue', -15, [node('ACCOUNT', 'Rent', -15)]), node('LINE', 'Expense', 8)])
  it('opens one branch and keeps the unexplained part apart', () => {
    const gap = { reconciles: false, unexplained: -3 }
    expect(noiTreePicture(gap, root, null).marks.map((m) => m.label)).toEqual(['NOI', 'Revenue', 'Expense', 'Not explained'])
    const open = noiTreePicture(gap, root, 'Revenue')
    expect(open.marks.map((m) => m.label)).toEqual(['NOI', 'Revenue', 'Rent', 'Expense', 'Not explained'])
    expect(noiBridgeRows(gap, root).map((r) => r.step)).toEqual(['Revenue', 'Expense', 'Not explained', 'NOI'])
    expect(noiPoints(open).map((p) => p.markId)[0]).toBe('unexplained')
  })
  it('counts late items in this week and hatches projected columns', () => {
    const horizon = {
      asOf: '2026-12-22', load: [{ dutyCode: 'T', dutyLabel: 'Turns', weekStart: '2026-12-21', count: 2 }],
      items: [{ dutyCode: 'T', label: 'Late one', date: '2026-12-01', projected: true }, { dutyCode: 'T', label: 'This week', date: '2026-12-23', projected: true }],
    } as unknown as Horizon
    expect(terrainPicture(horizon).marks[0]).toMatchObject({ value: 2, projected: true, detail: ['Late one, 1 Dec', 'This week, 23 Dec'] })
  })
})
