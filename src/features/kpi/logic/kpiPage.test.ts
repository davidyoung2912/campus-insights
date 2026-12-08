import { describe, expect, it } from 'vitest'
import type { ActionItem, ExceptionSummary, KpiDetailData } from '../../../shared/api/types'
import { relatedWork, trendChart } from './kpiPage'

const detail: KpiDetailData = {
  definition: { code: 'OCC-005', name: 'Physical occupancy', definition: '', formula: '', unit: 'PERCENT', ownerRoleCode: 'COO', certificationStatus: 'CERTIFIED', version: '1.0' },
  trend: [{ label: '2026-10-31', value: 0.9, compare: 0.94 }, { label: '2026-11-30', compare: 0.94 }],
  properties: [], compareLabel: 'Approved target',
}

describe('KPI page', () => {
  it('charts the history with its comparison and keeps a gap a gap', () => {
    const chart = trendChart(detail)!
    expect(chart.series.map((s) => s.name)).toEqual(['Physical occupancy', 'Approved target'])
    expect(chart.series[0]!.points[1]!.y).toBeNull()
  })
  it('draws no chart from one point', () => {
    expect(trendChart({ ...detail, trend: detail.trend.slice(0, 1) })).toBeNull()
  })
  it('finds the work on this measure only', () => {
    const exceptions = [{ exceptionId: 'a', metricCode: 'OCC-005' }, { exceptionId: 'b', metricCode: 'FIN-003' }] as ExceptionSummary[]
    const actions = [{ actionId: '1', exceptionId: 'a' }, { actionId: '2', exceptionId: 'b' }, { actionId: '3' }] as ActionItem[]
    const work = relatedWork('OCC-005', exceptions, actions)
    expect(work.exceptions.map((e) => e.exceptionId)).toEqual(['a'])
    expect(work.actions.map((a) => a.actionId)).toEqual(['1'])
  })
})
