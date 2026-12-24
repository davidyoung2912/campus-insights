import { describe, expect, it } from 'vitest'
import type { ReportDefinition } from '../../../shared/api/types'
import { definitionFor, hasFixedPeriod, isConfirmed, reportFor } from './analysisSchedule'

const report = (definition: Record<string, unknown>): ReportDefinition =>
  ({ reportId: 'r', reportCode: 'c', reportName: 'n', moduleCode: 'PORTFOLIO', definition }) as unknown as ReportDefinition

describe('scheduling a saved analysis', () => {
  it('only a chosen end date repeats the same period', () => {
    expect(hasFixedPeriod('d=WORK&m=ORDERS&from=2026-01-01&to=2026-02-01')).toBe(true)
    expect(hasFixedPeriod('d=WORK&m=ORDERS&from=2026-01-01')).toBe(false)
    expect(hasFixedPeriod(null)).toBe(false)
  })

  it('finds the report over an analysis and whether its dates are confirmed', () => {
    const plain = report(definitionFor('a1', false))
    expect(reportFor([report({ dashboard: 'finance', filters: {} }), plain], 'a1')).toBe(plain)
    expect(reportFor([plain], 'a2')).toBeUndefined()
    expect(isConfirmed(plain)).toBe(false)
    expect(isConfirmed(report(definitionFor('a1', true)))).toBe(true)
  })
})
