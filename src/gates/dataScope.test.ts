// Guard (docs/datascope-plan.md, DS3): every "Dig in" target exists in the server's registry and opens the measure tied to the figure's metric code, and every
// starter question is one the registry can answer. The registry is read from the C# source, so a code renamed there fails here.
import { readFileSync } from 'node:fs'
import { describe, expect, it } from 'vitest'
import { readAnalysis } from '../features/datascope/logic/spec'
import { STARTERS, starterAnalysis } from '../features/datascope/logic/starters'
import { TEAM_STARTERS, teamStarterAnalysis } from '../features/datascope/logic/teamStarters'
import type { Dataset } from '../features/datascope/logic/types'
import { DIG_RANKINGS, DIG_SETTINGS, digInAddress } from '../shared/datascope/digIn'

const server = 'server/CampusInsights.Api'
const registry = readFileSync(`${server}/Domain/DataScope/DataScopeRegistry.cs`, 'utf8')
const metricCodes = new Map([...readFileSync(`${server}/Metrics/MetricRegistry.cs`, 'utf8').matchAll(/const string (\w+) = "([A-Z]+-\d+)"/g)].map((m) => [m[1]!, m[2]!]))

const dimensionCodes = (source: string) => [...source.matchAll(/\b(?:Id|Coded|Time|Named)\("([A-Z_]+)"/g)].map((m) => m[1]!)
const shared = dimensionCodes(registry.slice(registry.indexOf('PlaceAndTime() =>'), registry.indexOf('private static DimensionDef Named')))

const datasets: Dataset[] = registry.split('public static readonly DatasetDef ').slice(1).flatMap((block) => {
  const code = /new\(\s*"([A-Z_]+)"/.exec(block)?.[1]
  const measures = [...block.matchAll(/new\("([A-Z_]+)", "[^"]*", \w+, "\w+", "\w+", (?:"\w+"|null), (?:MetricRegistry\.(\w+)|null)/g)]
    .map((m) => ({ code: m[1]!, label: m[1]!, unit: 'COUNT', better: 'NONE', addsUp: true, comparable: true, formula: '', metricCode: m[2] ? metricCodes.get(m[2]) : null }))
  // The team datasets (DS10) are read apart: they are not in the staff catalogue.
  if (!code || measures.length === 0) return []
  const place = block.includes('PropertyAndTime()') ? shared.filter((c) => !['REGION', 'MARKET', 'CAMPUS'].includes(c)) : block.includes('PlaceAndTime()') ? shared : []
  const dimensions = [...place, ...dimensionCodes(block)].map((c) => ({ code: c, label: c, group: 'WHAT', kind: 'CODE' }))
  return [{ code, label: code, dimensions, measures, bases: [...block.matchAll(/\("([A-Z_]+)", "\w+Date"\)|\["([A-Z_]+)"\] = "\w+Date"/g)].map((m) => m[1] ?? m[2]!), compares: ['BUDGET', 'FORECAST', 'PRIOR_YEAR', 'PRIOR_PERIOD'], lenses: [] } as unknown as Dataset]
})

const TEAM_ONLY = ['EVENTS', 'AMENITY', 'CREW_JOBS', 'CONNECT_PACKAGES', 'CONNECT_OBLIGATIONS']
const staff = datasets.filter((d) => !TEAM_ONLY.includes(d.code))
const limits = { maxRowDimensions: 3, maxColumnDimensions: 2, maxMeasures: 8, maxRows: 500, maxColumns: 24 }
const linked = datasets.flatMap((d) => d.measures.flatMap((m) => (m.metricCode ? [m.metricCode] : [])))

describe('DataScope entry points', () => {
  it('reads the registry', () => {
    expect(staff.map((d) => d.code)).toEqual(['WORK', 'RESULTS', 'FUNNEL', 'RENEWALS', 'SERVICE', 'FEEDBACK', 'TURNS', 'OCCUPANCY', 'LEASES', 'CANCELLATIONS', 'RECEIVABLES', 'MARKETING', 'PROJECTS', 'MILESTONES', 'STAFFING', 'INCIDENTS', 'INSPECTIONS'])
    expect(linked.length).toBeGreaterThanOrEqual(9)
  })

  it('opens the measure tied to the figure, at a property and across them', () => {
    for (const code of linked) {
      for (const place of [{}, { propertyId: 'abc' }, { regionId: 'abc', month: '2026-06' }]) {
        const params = new URLSearchParams(digInAddress(staff, code, place, '2026-12-23T00:00:00Z')!.split('?')[1])
        const d = staff.find((x) => x.code === params.get('d'))!
        const a = readAnalysis(params, d, limits)
        expect(a.measures.map((c) => d.measures.find((m) => m.code === c)?.metricCode), code).toEqual([code])
        expect(a.rows, code).toHaveLength(1)
        expect(a.filters, code).toHaveLength(Object.keys(place).filter((k) => k !== 'month').length)
      }
    }
  })

  it('only tunes and maps figures the registry holds', () => {
    for (const code of [...Object.keys(DIG_SETTINGS), ...Object.values(DIG_RANKINGS)]) expect(linked).toContain(code)
    const services = readFileSync(`${server}/Services/FinanceCharts.cs`, 'utf8')
    for (const key of Object.keys(DIG_RANKINGS)) expect(services).toContain(`"${key}"`)
  })

  it('asks only team questions the team datasets can answer', () => {
    for (const starter of TEAM_STARTERS) {
      const made = teamStarterAnalysis(starter, datasets)
      expect(made?.rows, starter.id).toEqual(starter.rows)
      expect(made?.measures, starter.id).toEqual(starter.measures)
    }
  })

  it('asks only questions the registry can answer', () => {
    for (const starter of STARTERS) {
      const made = starterAnalysis(starter, staff)
      expect(made, starter.id).not.toBeNull()
      expect(made!.a.compare, starter.id).toBe(starter.compare)
      expect(made!.a.measures, starter.id).toEqual(starter.measures)
    }
  })
})
