import { describe, expect, it } from 'vitest'
import { asOfSteps, methodRequest, methodSettings, methodsFor } from './method'
import { defaultAnalysis, readAnalysis, writeAnalysis } from './spec'
import type { Dataset } from './types'

const dim = (code: string, kind = 'CODE') => ({ code, label: code, group: 'WHAT', kind, synonyms: [] })
const measure = (code: string, over: Partial<Dataset['measures'][number]> = {}) => ({ code, label: code, unit: 'COUNT', better: 'NONE', addsUp: true, formula: code, comparable: true, ...over })
const results: Dataset = {
  code: 'RESULTS', label: 'Operating results', description: '', defaultBasis: 'MONTH', bases: ['MONTH'],
  dimensions: [dim('PROPERTY', 'ID'), dim('CATEGORY'), dim('MONTH', 'TIME')], measures: [measure('EXPENSE'), measure('MARGIN', { addsUp: false })],
  monthGrain: true, compares: ['BUDGET', 'PRIOR_YEAR'], lenses: [],
}
const limits = { maxRowDimensions: 3, maxColumnDimensions: 2, maxMeasures: 8, maxRows: 500, maxColumns: 24 }
const start = defaultAnalysis(results)

describe('methods', () => {
  it('offers the funnel and the pace only where they read true', () => {
    expect(methodsFor(results)).toEqual(['COMPARE', 'TREND', 'BRIDGE', 'CONTRIBUTION', 'RELATIONSHIP'])
    expect(methodsFor({ ...results, code: 'FUNNEL', compares: [] })).toEqual(['COMPARE', 'TREND', 'PACE', 'CONTRIBUTION', 'FUNNEL', 'RELATIONSHIP', 'COHORT', 'WHATIF'])
  })
  it('starts a bridge against budget by category, and keeps a rate out of contributions', () => {
    expect(methodSettings(results, start, 'BRIDGE')).toMatchObject({ field: 'CATEGORY', compare: 'BUDGET' })
    expect(methodSettings(results, { ...start, of: 'MARGIN' }, 'CONTRIBUTION').measure).toBe('EXPENSE')
  })
  it('asks with the filters and period, not the pivot arrangement', () => {
    const r = methodRequest(results, { ...start, rows: ['PROPERTY'], asOf: '2026-09-30', compare: 'PRIOR_YEAR' }, 'COMPARE')
    expect(r.spec).toMatchObject({ rows: [], columns: [], measures: ['EXPENSE'], asOfDate: '2026-09-30' })
    expect(r.spec.compare).toBeUndefined()
    expect(r.field).toBe('PROPERTY')
  })
  it('offers a spread only for a figure that has one, and sets two different figures against each other', () => {
    const turns = { ...results, code: 'TURNS', measures: [measure('TURNS'), measure('DAYS', { addsUp: false, hasSpread: true })] }
    expect(methodsFor(turns)).toContain('DISTRIBUTION')
    expect(methodSettings(turns, defaultAnalysis(turns), 'DISTRIBUTION')).toMatchObject({ measure: 'DAYS', field: 'PROPERTY' })
    const r = methodRequest(turns, { ...defaultAnalysis(turns), of: 'DAYS', against: 'DAYS' }, 'RELATIONSHIP')
    expect([r.measure, r.against]).toEqual(['DAYS', 'TURNS'])
  })
  it('keeps the method and its settings in the address', () => {
    const a = { ...start, method: 'COMPARE' as const, of: 'MARGIN', field: 'PROPERTY', peers: 'TYPE', against: 'EXPENSE', asOf: '2026-09-30' }
    expect(readAnalysis(writeAnalysis(a), results, limits)).toEqual(a)
    expect(readAnalysis(new URLSearchParams('m=EXPENSE&x=FUNNEL'), results, limits).method).toBeUndefined()
  })
  it('offers the what-if on leasing and the outlook on occupancy, and keeps the changes in the address', () => {
    const funnel = { ...results, code: 'FUNNEL', compares: [] }
    expect(methodsFor(funnel)).toContain('WHATIF')
    expect(methodsFor({ ...results, code: 'OCCUPANCY' })).toContain('OUTLOOK')
    expect(methodsFor(results)).not.toContain('WHATIF')
    const a = { ...defaultAnalysis(funnel), method: 'WHATIF' as const, paceShift: -5, offlineBeds: 25 }
    expect(readAnalysis(writeAnalysis(a), funnel, limits)).toMatchObject({ method: 'WHATIF', paceShift: -5, offlineBeds: 25 })
    expect(methodRequest(funnel, a, 'WHATIF')).toMatchObject({ paceShiftPoints: -5, rentChangePercent: 0, offlineBeds: 25 })
  })
  it('steps the time machine over month ends up to today', () => {
    expect(asOfSteps('2026-03-15', 3)).toEqual(['2025-12-31', '2026-01-31', '2026-02-28', '2026-03-15'])
  })
})
