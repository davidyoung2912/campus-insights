import { describe, expect, it } from 'vitest'
import { promisePicture, rollChart } from '../features/collections/logic/collectionsModel'
import { forecastStairs } from '../features/finance/logic/forecastPictures'
import { PLAN_LANE_CARDS, planPicture } from '../features/planners/logic/pictures'
import { capGauge } from '../features/pricing/logic/pricingModel'
import { noticePicture } from '../features/alerts/logic/pictures'
import { myWeekPicture } from '../features/home/logic/myWeek'
import { targetGauge } from '../features/kpi/logic/pictures'
import { buildingPicture, waitingPicture } from '../features/performance/logic/pictures'
import { qualityPicture, runsPicture, RUNS_DRAWN } from '../features/dataops/logic/pictures'
import { checklistPicture, crewDayPicture } from '../features/facilities/logic/pictures'
import { BUILDING_UNITS, moveOutPicture, queuePicture, unitPicture } from '../features/turns/logic/pictures'
import { expiryPicture, lifecyclePicture, sharesPicture } from '../features/portfolio/logic/pictures'
import { compareChart } from '../features/studio/logic/compareChart'
import { weekPicture } from '../features/teamwork/logic/weekPicture'
import { countStairs, moneyStairs } from '../features/value/logic/pictures'
import { actionLanes, blockerFlow, caseSteps, checkGauge, commentaryBars, cycleRiver, fieldTiles, STEPS_DRAWN, thresholdGauge, voteGauge } from '../features/work/logic/pictures'
import { jobRail, tableRows } from '../domain/pictures'
import { documentRail } from '../features/access/logic/pictures'
import { gapTiles, shareGauges } from '../features/responsibility/logic/pictures'
import { milestoneRiver } from '../features/development/logic/pictures'
import { vehicleStairs } from '../features/investor/logic/pictures'
import { deliveryGauges } from '../features/partnerships/logic/pictures'
import { agendaRing } from '../features/meetings/logic/pictures'
import { ownerLanes } from '../features/teamwork/logic/pictures'
import { quietDial } from '../features/work/logic/noticePictures'
import { coveragePicture, tourDay } from '../shared/coordination/logic/pictures'
import type { CommentaryPlace, CycleBoard, DecisionAskDetail, ExceptionDetail, CrewBatchesPropertyData, CrewReviewQueueData, DataHealthData, MaintenanceData, TurnBoardData, ActionItem, DashboardData, InventoryMixData, KpiDetailData, LeasingFunnelWorkData, Notification, PropertyStructureData, ValueQuarter, CollectionsForecastData, PlanData, PricingData, ResidentCollectionsData } from '../shared/api/types'

type KpiCard = DashboardData['kpis'][number]

// The VI1 mappings: each picture says only what the response said.

const action = (over: Partial<ActionItem>): ActionItem => ({ actionId: 'a', title: 'T', priorityCode: 'LOW', statusCode: 'OPEN', createdAtUtc: '2026-12-01T00:00:00Z', ...over })

describe('Home and Weekly', () => {
  it('puts open dated actions on the calendar, overdue by the server flag', () => {
    const p = myWeekPicture([action({ actionId: '1', dueDate: '2026-12-20', isOverdue: true }), action({ actionId: '2' }), action({ actionId: '3', dueDate: '2026-12-24', statusCode: 'COMPLETED' })], '2026-12-22T00:00:00Z')
    expect(p.today).toBe('2026-12-22')
    expect(p.marks.map((m) => [m.id, m.state])).toEqual([['1', 'bad']])
  })
  it('orders the week from dated items only', () => {
    const p = weekPicture([action({ dueDate: '2026-12-20' })], [action({ actionId: 'b', completedAtUtc: '2026-12-21T10:00:00Z' })], [])
    expect(p.marks.map((m) => m.date)).toEqual(['2026-12-20', '2026-12-21'])
    expect(p.today).toBeUndefined()
  })
})

describe('Performance and property', () => {
  it('lanes the waiting work and marks only what the server calls overdue', () => {
    const work = { leads: [{ leadId: 'l', givenName: 'A', propertyName: 'P', createdAtUtc: '2026-12-01T00:00:00Z', overdue: true }], questions: [], tours: [{ bookingId: 't', givenName: 'B', propertyName: 'P', slotDate: '2026-12-10' }] }
    const p = waitingPicture(work as unknown as LeasingFunnelWorkData)
    expect(p.marks.map((m) => [m.lane, m.state])).toEqual([['New leads', 'bad'], ['Tours with no outcome', 'neutral']])
  })
  it('sizes a building block by beds and fills the leased ones', () => {
    const p = buildingPicture({ rows: [{ buildingCode: 'B', buildingName: 'North', floorPlanCode: 'F', floorPlanName: '4x4', beds: 40, leasedBeds: 30 }] } as unknown as InventoryMixData)
    expect(p.marks[0]).toMatchObject({ group: 'North', value: 40, target: 30, valueText: '30 of 40 beds leased' })
  })
})

describe('Property structure', () => {
  const d = {
    asOfDate: '2026-12-22',
    lifecycle: [{ stateCode: 'STABILIZED', effectiveStartDate: '2024-01-01', inEffect: true }, { stateCode: 'LEASE_UP', effectiveStartDate: '2023-01-01', effectiveEndDate: '2023-12-31', inEffect: false }],
    parties: [{ roleCode: 'OWNER', name: 'A', ownershipPercent: 100, inEffect: true, effectiveStartDate: '2024-01-01' }],
    documents: [{ documentTypeCode: 'X', title: 'D', referenceCode: 'R', validToDate: '2026-01-01', expired: true }, { documentTypeCode: 'X', title: 'E', referenceCode: 'S', expired: false }],
  } as unknown as PropertyStructureData
  it('runs the lifecycle in date order, an open state up to the as-of date', () => {
    const marks = lifecyclePicture(d).marks
    expect(marks.map((m) => m.end)).toEqual(['2023-12-31', '2026-12-22'])
    expect(marks[0]!.to).toEqual([marks[1]!.id])
  })
  it('draws no shares for one owner, and only dated documents', () => {
    expect(sharesPicture(d).marks).toEqual([])
    expect(expiryPicture(d).marks.map((m) => m.id)).toEqual(['R'])
  })
})

describe('Measure, compare, alerts and value', () => {
  it('has a gauge only with a value and a target', () => {
    const detail = (targetValue?: number) => ({ definition: { code: 'C', name: 'N' }, metric: { value: 90, targetValue, unit: 'PERCENT' } }) as unknown as KpiDetailData
    expect(targetGauge(detail())).toBeNull()
    expect(targetGauge(detail(95))?.marks[0]!.target).toBe(95)
  })
  it('compares percentages every property has, and nothing else', () => {
    const kpi = (key: string, value: number | null, unit = 'PERCENT') => ({ key, title: key, metric: { value, unit } }) as unknown as KpiCard
    const a = { id: 'a', name: 'A', kpis: [kpi('x', 1), kpi('y', 2), kpi('z', 3, 'COUNT'), kpi('w', 4)] }
    const b = { id: 'b', name: 'B', kpis: [kpi('x', 5), kpi('y', 6), kpi('z', 7, 'COUNT'), kpi('w', null)] }
    const chart = compareChart([a, b])
    expect(chart?.widgetType).toBe('DUMBBELL')
    expect(chart?.series[0]!.points.map((p) => p.x)).toEqual(['x', 'y'])
    expect(compareChart([a])).toBeNull()
  })
  it('lanes notices by whether they ask for something', () => {
    const n = { notificationId: 'n', typeCode: 'REPORT_READY', title: 'T', summary: 'S', isRead: true, createdAtUtc: '2026-12-20T00:00:00Z' } as Notification
    expect(noticePicture([n]).marks[0]).toMatchObject({ date: '2026-12-20', state: 'done', stateText: 'Read' })
  })
  it('keeps measured and estimated apart and leaves out a basis with no finding', () => {
    const q = [{ quarter: 'Q1', found: 3, acted: 1, measuredCount: 0, measuredAmount: 0, estimatedCount: 2, estimatedAmount: 500, notKnown: 1 }] as ValueQuarter[]
    expect(countStairs(q).marks.map((m) => m.value)).toEqual([3, 1])
    expect(moneyStairs(q).marks.map((m) => m.group)).toEqual(['Estimated'])
  })
})

// The VI2 mappings.

describe('Finance, collections, pricing and planners', () => {
  it('keeps received, tested and forecast apart and skips a month with no cash', () => {
    const d = {
      history: [{ month: '2026-09-01', netReceived: 0, hasData: false }, { month: '2026-10-01', netReceived: 10, hasData: true }],
      backtests: [{ month: '2026-10-01', predicted: 9, actual: 10 }], forecast: [{ month: '2026-12-01', amount: 11 }],
    } as CollectionsForecastData
    expect(forecastStairs(d).marks.map((m) => [m.group, m.value])).toEqual([['Received', 10], ['Tested forecast', 9], ['Forecast', 11]])
    expect(forecastStairs({ ...d, forecast: [] }).marks).toEqual([])
  })
  const collections = {
    asOfDate: '2026-12-22', worklistTotal: 3,
    rollRates: [{ fromBucketCode: 'CURRENT', toBucketCode: '1_30', accounts: 4 }, { fromBucketCode: '1_30', toBucketCode: '1_30', accounts: 0 }],
    worklist: [{ accountId: 'a', accountCode: 'A', unitCode: '1', promiseDate: '2026-12-20', promiseBroken: true }, { accountId: 'b', accountCode: 'B', unitCode: '2', promiseBroken: false }],
  } as unknown as ResidentCollectionsData
  it('flows only the moves that happened and dates only the promises', () => {
    expect(rollChart(collections).series.map((s) => [s.seriesId, s.points.length])).toEqual([['1_30', 1]])
    const p = promisePicture(collections)
    expect(p.marks.map((m) => [m.id, m.state])).toEqual([['a', 'bad']])
    expect(p.title).toContain('largest')
  })
  it('gauges beds used against the cap', () => {
    const d = { concessions: [{ concessionId: 'c', programName: 'N', bedsUsed: 12, bedCap: 10, overCap: true, statusCode: 'ACTIVE' }] } as unknown as PricingData
    expect(capGauge(d).marks[0]).toMatchObject({ value: 12, target: 10, state: 'bad' })
  })
  it('lanes a proposal by what is ticked and caps each lane', () => {
    const lines = Array.from({ length: PLAN_LANE_CARDS + 2 }, (_, i) => ({ key: `k${i}`, cells: [`L${i}`] }))
    const p = planPicture({ goal: 'g', constraints: [], columns: ['Unit'], lines, unmet: [{ label: 'U', reason: 'Why' }] } as PlanData['proposal'], new Set(['k0']))
    expect(p.marks.filter((m) => m.lane === 'Proposed')).toHaveLength(PLAN_LANE_CARDS)
    expect(p.marks.filter((m) => m.lane === 'Left out').map((m) => m.id)).toEqual(['k0'])
    expect(p.marks.at(-1)?.detail).toEqual(['Why'])
  })
})

// The VI3 mappings (operations).

describe('operations', () => {
  const unit = (n: number, over: object = {}) => ({ turnId: `t${n}`, unitCode: `U${n}`, buildingCode: 'A', riskCode: 'ON_TRACK', moveInDate: '2027-01-10', daysToMoveIn: 19, ...over })
  it('draws the riskiest units of each building, all one size', () => {
    const items = [...Array.from({ length: BUILDING_UNITS }, (_, i) => unit(i)), unit(99, { riskCode: 'LATE' }), unit(100, { buildingCode: 'B', riskCode: 'READY' })]
    const p = unitPicture({ items } as unknown as TurnBoardData)
    expect(p.marks).toHaveLength(BUILDING_UNITS + 1)
    expect(p.marks[0]).toMatchObject({ id: 't99', state: 'bad', group: 'Building A' })
    expect(p.marks.at(-1)).toMatchObject({ group: 'Building B', state: 'done' })
    expect(p.marks.every((m) => m.value === undefined)).toBe(true)
  })
  it('dates move-outs and says where the keys are', () => {
    const p = moveOutPicture({ note: '', items: [{ unitCode: '1', leaseEnd: '2026-12-31', keysReturned: false, keysBookedOn: '2026-12-30', inspectionOn: null }] }, '2026-12-22')
    expect(p.marks[0]).toMatchObject({ date: '2026-12-31', stateText: 'Key return booked' })
  })
  it('lanes the queue by priority, oldest first', () => {
    const w = (id: string, priorityCode: string, ageDays: number) => ({ workOrderId: id, workOrderCode: id, priorityCode, ageDays, statusCode: 'OPEN', categoryCode: 'PLUMBING' })
    const p = queuePicture({ queue: [w('a', 'LOW', 9), w('b', 'CRITICAL', 1), w('c', 'LOW', 20)] } as unknown as MaintenanceData)
    expect(p.marks.map((m) => [m.id, m.lane])).toEqual([['b', 'Critical'], ['c', 'Low'], ['a', 'Low']])
  })
  it('gauges checklists and dates crew batches', () => {
    const job = (jobId: string, checklistDone: number, checklistTotal: number) => ({ jobId, workOrderCode: jobId, propertyName: 'P', checklistDone, checklistTotal })
    const g = checklistPicture({ awaiting: [job('a', 2, 3), job('b', 0, 0)] } as unknown as CrewReviewQueueData)
    expect(g.marks.map((m) => [m.id, m.value, m.target, m.state])).toEqual([['a', 2, 3, 'watch']])
    const c = crewDayPicture({ asOfDate: '2026-12-22', batches: [{ id: 'x', workDate: '2026-12-23', state: 'LATE', stateLabel: 'Late', units: [] }] } as unknown as CrewBatchesPropertyData)
    expect(c.marks[0]).toMatchObject({ date: '2026-12-23', state: 'bad' })
  })
  it('keeps the latest runs and gauges only what was read', () => {
    const run = (day: number) => ({ pipelineCode: 'P', startedAtUtc: `2026-12-${String(day).padStart(2, '0')}T01:00:00Z`, statusCode: 'SUCCEEDED' as const, rowsRead: 0, rowsWritten: 0, rowsRejected: 0 })
    const p = runsPicture(Array.from({ length: RUNS_DRAWN + 2 }, (_, i) => run(i + 1)))
    expect(p.marks).toHaveLength(RUNS_DRAWN)
    expect(p.marks[0]!.date).toBe('2026-12-03')
    const q = qualityPicture({ qualityRules: 5, qualityFailures: 1, latestRun: run(1) } as unknown as DataHealthData)
    expect(q.marks.map((m) => m.id)).toEqual(['rules'])
  })
})

describe('Work and coordination', () => {
  it('lanes open actions by priority and marks only what the server calls overdue', () => {
    const p = actionLanes([action({ actionId: '1', priorityCode: 'LOW' }), action({ actionId: '2', priorityCode: 'CRITICAL', isOverdue: true }), action({ actionId: '3', statusCode: 'COMPLETED' })])
    expect(p.marks.map((m) => [m.id, m.lane, m.state])).toEqual([['2', 'Critical', 'bad'], ['1', 'Low', 'neutral']])
  })
  it('points each blocker at what it holds up', () => {
    const p = blockerFlow([{ blockerId: 'a', itemId: 'me', onId: 'x', kind: 'ACTION', first: false }, { blockerId: 'b', itemId: 'x', kind: 'PERSON', first: true }], 'me')
    expect(p.marks.map((m) => m.to)).toEqual([['this'], ['a'], undefined])
  })
  it('draws no gauge without both figures', () => {
    expect(thresholdGauge({ title: 'T', observedValue: 1 } as ExceptionDetail).marks).toEqual([])
    expect(checkGauge({ asked: 0, answered: 0, mineWaiting: false, waiting: [] }).marks).toEqual([])
    expect(voteGauge({ summary: { isCommittee: false }, views: [] } as unknown as DecisionAskDetail).marks).toEqual([])
    expect(commentaryBars([{ placeId: 'p', name: 'P', slots: [{ subjectCode: 's', actual: 1 }] }] as unknown as CommentaryPlace[]).marks).toEqual([])
  })
  it('walks the case stages', () => {
    expect(caseSteps({ stage: 'DECIDING' }).marks.map((m) => m.state)).toEqual(['done', 'done', 'current', 'later', 'later', 'later'])
  })
  it('keeps late steps when the cycle is cut to the cap', () => {
    const step = (id: string, over: object) => ({ id, title: id, state: 'DONE', late: false, dueDate: '2026-12-01', holdsUp: [], ...over })
    const steps = [...Array.from({ length: STEPS_DRAWN }, (_, i) => step(`d${i}`, {})), step('late', { state: 'OPEN', late: true, dueDate: '2026-12-20', expectedDate: '2026-12-28' })]
    const p = cycleRiver({ steps, asOf: '2026-12-22' } as unknown as CycleBoard)
    expect(p.marks).toHaveLength(STEPS_DRAWN)
    expect(p.marks.at(-1)).toMatchObject({ id: 'late', end: '2026-12-28', state: 'bad' })
  })
  it('keeps one tile for each unit and kind, the latest', () => {
    const check = (checkId: string, checkedOn: string) => ({ checkId, propertyName: 'P', unitCode: '1', kindCode: 'PEST', kindLabel: 'Pest', checkedOn, byName: 'A', findings: [] })
    expect(fieldTiles([check('old', '2026-12-01'), check('new', '2026-12-20')]).marks.map((m) => m.id)).toEqual(['new'])
  })
  it('places tours at their times, and coverage by the server percent', () => {
    expect(tourDay({ tours: [{ time: '14:30:00', visitors: 2 }], visits: [] }).marks[0]).toMatchObject({ start: 870, time: '14:30', label: '2 visitors' })
    expect(coveragePicture([{ placeName: 'P', asked: 4, confirmed: 1, percent: 25 }], true).marks[0]!.value).toBe(25)
    expect(coveragePicture([{ placeName: 'P', asked: 4, confirmed: 1, percent: 25 }], false).marks).toEqual([])
  })
})

describe('Oversight and personal pages', () => {
  it('reads dashboard table rows by widget key', () => {
    expect(tableRows({ widgets: [] }, 'x')).toEqual([])
  })
  it('spans a milestone from the earlier date to the later one', () => {
    const p = milestoneRiver([{ project: 'P', milestone: 'M', baseline: '2026-12-10', forecast: '2026-12-01', state: 'Open', slip: -9 }])
    expect(p.marks[0]).toMatchObject({ date: '2026-12-01', end: '2026-12-10', state: 'next' })
  })
  it('draws no staircase across two currencies', () => {
    const row = { vehicle: 'V', currency: 'USD', committed: 10, contributed: 5, distributed: 1 }
    expect(vehicleStairs([row]).marks).toHaveLength(3)
    expect(vehicleStairs([row, { ...row, currency: 'GBP' }]).marks).toEqual([])
  })
  it('gauges only what has something due', () => {
    expect(deliveryGauges([{ agreement: 'A', property: 'P', due: 0, completed: 0 }, { agreement: 'B', property: 'Q', due: 4, completed: 3, overdue: 1 }]).marks.map((m) => [m.value, m.target, m.state])).toEqual([[3, 4, 'bad']])
  })
  it('keeps nobody and no backup apart, and gauges shares only', () => {
    const tiles = gapTiles({ duties: [], gaps: [{ propertyId: 'p', propertyName: 'One', dutyCode: 'TURNS', noPrimary: true }] })
    expect(tiles.marks[0]).toMatchObject({ group: 'One', state: 'bad', stateText: 'Nobody' })
    const measure = { code: 'a', label: 'A', value: 0.5, numerator: 1, denominator: 2 }
    expect(shareGauges('t', [{ ...measure, unit: 'RATIO' }, { ...measure, code: 'b', unit: 'HOURS' }]).marks.map((m) => m.id)).toEqual(['a'])
  })
  it('lanes open work by owner and marks covered agenda items', () => {
    expect(ownerLanes([action({ actionId: '1' }), action({ actionId: '2', statusCode: 'COMPLETED' })]).marks.map((m) => m.lane)).toEqual(['Not assigned'])
    expect(agendaRing([{ position: 1, title: 'A' }, { position: 2, title: 'B' }] as never, [2]).marks.map((m) => m.state)).toEqual(['later', 'done'])
  })
  it('draws quiet hours only with both ends, and dates files by the day asked for', () => {
    expect(quietDial(1320, null, '22:00', '').marks).toEqual([])
    expect(jobRail([{ jobId: 'j', exportType: 'CSV', status: 'FAILED', createdAtUtc: '2026-12-22T10:00:00Z' }], (s) => s).marks[0]).toMatchObject({ date: '2026-12-22', state: 'bad' })
    expect(documentRail({ vendors: [] }).marks).toEqual([])
  })
})
