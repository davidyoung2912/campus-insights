import { describe, expect, it } from 'vitest'
import type { ChartSeriesInput } from './chart'
import { alternatives, buildHandoff, questionFor, readHandoff } from './winstonHandoff'

const months = ['2026-01', '2026-02', '2026-03', '2026-04']
const ts = (ys: number[], target?: number[]): ChartSeriesInput => ({ id: 'a', name: 'Occupancy', unit: 'PERCENT', points: ys.map((y, i) => ({ x: months[i], y, label: `M${i + 1}`, target: target?.[i] })) })
const rank = (): ChartSeriesInput => ({ id: 'r', name: 'Beds', unit: 'BEDS', points: [{ x: 'a', y: 60, label: 'Bay Court' }, { x: 'b', y: 30, label: 'Oak Hall' }] })

describe('buildHandoff', () => {
  it('asks to explain a move across periods', () => {
    const h = buildHandoff('Occupancy trend', { text: 'Occupancy rose from M2 to M3.', marks: [{ label: 'M2' }, { label: 'M3' }] }, [ts([90, 91, 95, 96])])
    expect(h.template).toBe('EXPLAIN')
    expect(questionFor(h)).toBe('Why did Occupancy change between M1 and M4?')
  })
  it('checks a lone point on a time axis', () => {
    const h = buildHandoff('Occupancy trend', { text: 'M3 is the peak.', marks: [{ label: 'M3' }] }, [ts([90, 91, 95, 96])])
    expect(h.template).toBe('CHECK')
    expect(questionFor(h)).toContain('M3')
  })
  it('compares one category and locates several', () => {
    expect(buildHandoff('Beds', { text: 'x', marks: [{ label: 'Bay Court' }] }, [rank()]).template).toBe('COMPARE')
    expect(buildHandoff('Beds', { text: 'x', marks: [{ label: 'Bay Court' }, { label: 'Oak Hall' }] }, [rank()]).template).toBe('LOCATE')
  })
  it('asks about a shortfall only when a point is under target', () => {
    const under = buildHandoff('Occupancy', { text: 'M2 is under target.', marks: [{ label: 'M2' }] }, [ts([90, 80, 95, 96], [92, 92, 92, 92])])
    expect(under.template).toBe('GAP')
    expect(alternatives(buildHandoff('Occupancy', { text: 'M3 is the peak.', marks: [{ label: 'M3' }] }, [ts([90, 91, 95, 96])])).some((q) => /shortfall/.test(q))).toBe(false)
  })
  it('caps and trims labels', () => {
    const marks = Array.from({ length: 9 }, (_, i) => ({ label: `L${i}` }))
    expect(buildHandoff('t', { text: 'x', marks }, [rank()]).labels).toHaveLength(5)
  })
})

describe('readHandoff', () => {
  const good = buildHandoff('Beds', { text: 'x', marks: [{ label: 'Bay Court' }] }, [rank()])
  it('keeps a plain in-app return path', () => expect(readHandoff({ handoff: buildHandoff('Beds', { text: 'x', marks: [{ label: 'Bay Court' }] }, [rank()], 'OCC-004', '/performance') })?.returnTo).toBe('/performance'))
  it('accepts a valid handoff', () => expect(readHandoff({ handoff: good })).toEqual(good))
  it('drops anything else', () => {
    expect(readHandoff(null)).toBeNull()
    expect(readHandoff({ handoff: { ...good, template: 'RUN_SQL' } })).toBeNull()
    expect(readHandoff({ handoff: { ...good, labels: Array(9).fill('x') } })).toBeNull()
    expect(readHandoff({ handoff: { ...good, returnTo: 'https://evil.example' } })).toBeNull()
    expect(readHandoff({ handoff: { ...good, returnTo: '//evil.example' } })).toBeNull()
  })
})
