import { describe, expect, it } from 'vitest'
import { promisePicture, rollChart } from '../features/collections/logic/collectionsModel'
import { forecastStairs } from '../features/finance/logic/forecastPictures'
import { PLAN_LANE_CARDS, planPicture } from '../features/planners/logic/pictures'
import { capGauge } from '../features/pricing/logic/pricingModel'
import { noticePicture } from '../features/alerts/logic/pictures'
import { myWeekPicture } from '../features/home/logic/myWeek'
import { targetGauge } from '../features/kpi/logic/pictures'
import { buildingPicture, waitingPicture } from '../features/performance/logic/pictures'
import { expiryPicture, lifecyclePicture, sharesPicture } from '../features/portfolio/logic/pictures'
import { compareChart } from '../features/studio/logic/compareChart'
import { weekPicture } from '../features/teamwork/logic/weekPicture'
import { countStairs, moneyStairs } from '../features/value/logic/pictures'
import type { ActionItem, DashboardData, InventoryMixData, KpiDetailData, LeasingFunnelWorkData, Notification, PropertyStructureData, ValueQuarter, CollectionsForecastData, PlanData, PricingData, ResidentCollectionsData } from '../shared/api/types'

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
