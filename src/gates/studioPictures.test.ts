import { describe, expect, it } from 'vitest'
import { activityTimeline, evidenceGauges, findingTerrain, findingTimeline, overviewMap, ruleMap } from '../features/mycroft/logic/pictures'
import { builderCharts } from '../features/studio/logic/builderCharts'
import type { MycroftFindingDetail, MycroftOverview, MycroftRuleDetail } from '../shared/api/types'
import { shouldDraw } from '../shared/visual/logic/model'

describe('Mycroft, Winston and studio pictures', () => {
  it('leads capture through the waiting events to every worker', () => {
    const o = { capture: { agentState: 'RUNNING', pendingChanges: 3 }, eventsAwaiting: 2, quarantined: 0, workers: [{ workerCode: 'a', stageCode: 'PLAN', stateCode: 'RUNNING', tickCount: 1 }, { workerCode: 'b', stageCode: 'SEND', stateCode: 'FAILING', tickCount: 1 }] } as unknown as MycroftOverview
    expect(overviewMap(o).marks.map((m) => m.to)).toEqual([['waiting'], ['worker-a', 'worker-b'], undefined, undefined])
    expect(overviewMap({ ...o, workers: [] }).marks).toEqual([])
  })
  it('draws the server count for each severity and state, and no empty pair', () => {
    expect(findingTerrain([{ stateCode: 'ACTIVE', severityCode: 'HIGH', count: 4 }, { stateCode: 'RECOVERED', severityCode: 'LOW', count: 0 }]).marks).toMatchObject([{ group: 'Active', lane: 'High', value: 4 }])
  })
  it('orders a history oldest first and draws none from one change', () => {
    const p = findingTimeline([{ toState: 'RECOVERED', occurredAtUtc: '2026-12-02T10:00:00Z' }, { toState: 'ACTIVE', occurredAtUtc: '2026-12-01T10:00:00Z' }])
    expect(p.marks.map((m) => m.label)).toEqual(['Active', 'Recovered'])
    expect(shouldDraw(findingTimeline([{ toState: 'ACTIVE', occurredAtUtc: '2026-12-01T10:00:00Z' }]))).toBe(false)
    expect(activityTimeline([]).marks).toEqual([])
  })
  it('gauges only readings that have a limit', () => {
    const e = [{ sequence: 1, label: 'Open', actual: 5, threshold: 3, unit: 'COUNT' }, { sequence: 2, label: 'Age', actual: 2, threshold: null, unit: 'COUNT' }] as unknown as MycroftFindingDetail['evidence']
    expect(evidenceGauges(e).marks).toMatchObject([{ value: 5, target: 3 }])
  })
  it('draws no monitor map without a captured source', () => {
    const d = { rule: { ruleCode: 'R1', ruleName: 'R', evaluating: true }, dependencies: [], recentRuns: [] } as unknown as MycroftRuleDetail
    expect(ruleMap(d).marks).toEqual([])
  })
  it('gives each unit its own chart and leaves out a missing value', () => {
    const charts = builderCharts({
      columns: [{ key: 'occ', label: 'Occupancy', unit: 'PERCENT' }, { key: 'noi', label: 'NOI', unit: 'CURRENCY' }],
      rows: [{ name: 'A', values: { occ: 90, noi: null } }, { name: 'B', values: { occ: null, noi: null } }],
    })
    expect(charts.map((c) => c.title)).toEqual(['Occupancy'])
    expect(charts[0]!.series[0]!.points).toEqual([{ x: 'A', y: 90 }])
  })
})
