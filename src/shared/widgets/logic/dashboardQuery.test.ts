import type { DashboardData } from '../../api/types'
import { describe, expect, it } from 'vitest'
import { applyComparison, dashboardQuery } from './dashboardQuery'

describe('dashboardQuery', () => {
  it('sends scope, year and term type, never the comparison', () => {
    const q = dashboardQuery({ regionId: 'r1', academicYearId: 'y1', termType: 'FALL', comparison: 'PRIOR_YEAR' })
    expect(q).toEqual({ academicYearId: 'y1', regionId: 'r1', termType: 'FALL' })
  })
  it('drops an unset property', () => {
    expect(dashboardQuery({ termType: 'SPRING', comparison: 'NONE' })).toEqual({ termType: 'SPRING' })
  })
})

describe('applyComparison', () => {
  const d = { kpis: [], widgets: [{ key: 'k', widgetType: 'KPI_STRIP', title: 'K', kpis: [{ key: 'a', title: 'A', metric: { value: 5, unit: 'COUNT', variance: 2, priorValue: 3, trend: 'UP', comparisonLabel: 'last year' } }] }, { key: 't', widgetType: 'TABLE', title: 'T' }] } as unknown as DashboardData
  it('removes variance and trend from every card when comparison is off', () => {
    const m = applyComparison(d, { termType: 'FALL', comparison: 'NONE' }).widgets[0].kpis?.[0].metric
    expect(m?.value).toBe(5)
    expect(m?.variance).toBeUndefined()
    expect(m?.trend).toBe('UNKNOWN')
  })
  it('leaves the dashboard alone when comparison is on', () => {
    expect(applyComparison(d, { termType: 'FALL', comparison: 'PRIOR_YEAR' })).toBe(d)
  })
})
