import { describe, expect, it } from 'vitest'
import type { ChartSeriesInput } from './chart'
import { alternatives, buildHandoff, buildTableHandoff, chartContext, questionFor, readHandoff } from './winstonHandoff'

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

describe('questions about dates and names', () => {
  const base = { template: 'LOCATE', series: 'NOI actual', from: '2026-01-01', to: '2026-11-01' } as const
  const full = (labels: string[], from: string = base.from) => ({ ...base, from, labels, chartTitle: 't', observation: 'o', metricCode: null, returnTo: null })
  it('says dates in words and never compares a date with properties', () => {
    const asked = alternatives(full(['2026-01-01']))
    expect(asked[0]).toBe('Which properties drove NOI actual between Jan 1, 2026 and Nov 1, 2026?')
    expect(asked).toContain('Is Jan 1, 2026 a one-off or part of a trend?')
    expect(asked.some((q) => /compare with other properties/.test(q))).toBe(false)
  })
  it('does not ask whether a property is a one-off', () => {
    const asked = alternatives(full(['Bay Court'], 'Bay Court'))
    expect(asked).toContain('How does Bay Court compare with other properties?')
    expect(asked.some((q) => /one-off/.test(q))).toBe(false)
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

describe('table handoff', () => {
  const insight = { kind: 'OUTLIER' as const, text: 'Oak Hall stands apart on NOI.', rows: [3], column: 'noi', columnLabel: 'NOI' }
  it('asks about the whole table, or one row against the others, in fixed words', () => {
    expect(questionFor(buildTableHandoff('Property NOI', 'property-noi', null, []))).toBe('What stands out in Property NOI?')
    const h = buildTableHandoff('Property NOI', 'property-noi', insight, ['Oak Hall'], '/finance')
    expect(h).toMatchObject({ source: 'TABLE', template: 'CHECK', series: 'NOI', labels: ['Oak Hall'], widgetKey: 'property-noi', returnTo: '/finance' })
    expect(questionFor(h)).toBe('Is Oak Hall an outlier on NOI, or part of a pattern?')
    expect(alternatives(h)).toEqual(['Is Oak Hall an outlier on NOI, or part of a pattern?', 'What stands out in Property NOI?', 'Why is Oak Hall different from the others on NOI?', 'How does Oak Hall compare with the others on NOI?', 'Which rows drive NOI in Property NOI?'])
  })
  it('sends the widget key, the column and row names only', () => {
    const ctx = chartContext(buildTableHandoff('Property NOI', 'property-noi', insight, ['Oak Hall']))
    expect(ctx).toEqual({ source: 'TABLE', widgetKey: 'property-noi', labels: ['Oak Hall'] })
  })
  it('drops a widget key that is not plain, and survives the router-state round trip', () => {
    expect(buildTableHandoff('t', 'a b; DROP', null, []).widgetKey).toBeNull()
    const h = buildTableHandoff('Property NOI', 'property-noi', insight, ['Oak Hall'], '/finance')
    expect(readHandoff({ handoff: h })).toEqual(h)
    expect(readHandoff({ handoff: { ...h, widgetKey: 'x y' } })).toBeNull()
  })
})

describe('the comparison that travels with the question', () => {
  const two = (second: string): ChartSeriesInput[] => [
    { id: 't', name: 'This term', unit: 'PERCENT', points: months.map((x, i) => ({ x, y: [0.9, 0.93, 0.94, 0.95][i], label: `M${i + 1}` })) },
    { id: 'l', name: second, unit: 'PERCENT', points: months.map((x, i) => ({ x, y: [0.92, 0.95, 0.96, 0.96][i], label: `M${i + 1}` })) },
  ]
  const insight = { text: 'x', marks: [{ label: 'M4' }] }
  it('names a prior-term comparator from its series name, and the selected point', () => {
    const ctx = chartContext(buildHandoff('Leasing pace', insight, two('Last term'), 'LEA-001'))
    expect(ctx).toMatchObject({ selected: 'M4', comparison: 'PRIOR_TERM', subject: 'This term', comparator: 'Last term', metricCode: 'LEA-001' })
  })
  it('recognises a year earlier', () => {
    expect(buildHandoff('Pace', insight, two('Same point last year')).comparison).toBe('PRIOR_YEAR')
  })
  it('does not guess when the second series name says nothing about the basis', () => {
    const h = buildHandoff('Pace', insight, two('Plan B'))
    expect(h.comparison).toBeUndefined()
    expect(h.subject).toBe('This term')
  })
  it('says target for one series with a target, and none for one without', () => {
    expect(buildHandoff('Occ', { text: 'x', marks: [{ label: 'M2' }] }, [ts([90, 80, 95, 96], [92, 92, 92, 92])]).comparison).toBe('TARGET')
    expect(buildHandoff('Occ', { text: 'x', marks: [{ label: 'M2' }] }, [ts([90, 80, 95, 96])]).comparison).toBe('NONE')
  })
  it('rejects a comparison outside the fixed list', () => {
    const h = buildHandoff('Pace', insight, two('Last term'))
    expect(readHandoff({ handoff: { ...h, comparison: 'WHATEVER' } })).toBeNull()
  })
})
