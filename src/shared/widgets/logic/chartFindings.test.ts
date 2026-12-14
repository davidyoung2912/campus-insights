import { describe, expect, it } from 'vitest'
import { readFileSync } from 'node:fs'
import type { MycroftChartMarker } from '../../api/types'
import { FINDING_METRICS, followProperty, hasFindingMarks, markLines } from './chartFindings'

const mark = (over: Partial<MycroftChartMarker>): MycroftChartMarker => ({ findingId: 'f1', kind: 'OPENED', atUtc: '2026-11-02T08:00:00Z', severity: 'HIGH', title: 'Pace shortfall', state: 'ACTIVE', propertyId: 'p1', propertyName: 'Test Hall', ...over })

describe('chart findings', () => {
  it('asks only for a measure that has a monitor', () => {
    expect(hasFindingMarks('LEA-012')).toBe(true)
    expect(hasFindingMarks('OCC-001')).toBe(false)
    expect(hasFindingMarks(undefined)).toBe(false)
  })
  it('lists the newest event first, recovery before its own opening, and says nothing about cause', () => {
    const lines = markLines([mark({}), mark({ kind: 'RECOVERED', atUtc: '2026-11-20T08:00:00Z', state: 'RECOVERED' }), mark({ findingId: 'f2', atUtc: '2026-12-01T08:00:00Z', severity: 'CRITICAL' })])
    expect(lines.map((l) => l.text)).toEqual(['Critical finding opened at Test Hall', 'Recovered at Test Hall', 'High finding opened at Test Hall'])
    expect(lines.map((l) => l.tone)).toEqual(['attention', 'good', 'attention'])
    expect(new Set(lines.map((l) => l.key)).size).toBe(3)
    for (const l of lines) expect(l.text).not.toMatch(/because|caused|due to/i)
  })
  it('offers Follow only when every mark is one property', () => {
    expect(followProperty([mark({}), mark({ kind: 'RECOVERED' })])).toEqual({ propertyId: 'p1', propertyName: 'Test Hall' })
    expect(followProperty([mark({}), mark({ propertyId: 'p2' })])).toBeNull()
    expect(followProperty([])).toBeNull()
    expect(followProperty([mark({ propertyId: null, propertyName: null })])).toBeNull()
  })
  it('keeps the list in step with the seeded chart links', () => {
    const seed = readFileSync('db/seed/13-mycroft.sql', 'utf8')
    const block = seed.slice(seed.indexOf('INSERT INTO mycroft.ChartFindingLink'))
    const rows = [...block.slice(0, block.indexOf('JOIN')).matchAll(/N'([A-Z]{2,4}-\d{3})'/g)].map((m) => m[1])
    // the VALUES list holds (metric, rule) pairs: metrics are the first of each pair
    const metrics = rows.filter((_, i) => i % 2 === 0)
    expect([...metrics].sort()).toEqual([...FINDING_METRICS].sort())
  })
})
