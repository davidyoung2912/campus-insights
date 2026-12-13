import { describe, expect, it } from 'vitest'
import type { ChartSeriesInput } from './chart'
import { applyFilters, describeFilters, filterCapabilities, hasDataFilters, isDefaultFilters, NO_CAPABILITIES, sanitise } from './viewFilters'

const cat = (vals: (number | null)[], unit = 'CURRENCY', id = 'a'): ChartSeriesInput => ({ id, name: id, unit, points: vals.map((y, i) => ({ x: 'C' + i, y, label: 'Item ' + String.fromCharCode(65 + i) })) })
const months = (n: number): ChartSeriesInput => ({ id: 't', name: 't', unit: 'COUNT', points: Array.from({ length: n }, (_, i) => ({ x: `2026-${String(i + 1).padStart(2, '0')}`, y: i })) })
const known = (s: ChartSeriesInput[]) => ({ seriesIds: s.map((x) => x.id), views: ['BAR', 'HBAR'] as const })

describe('filterCapabilities', () => {
  it('offers order, top and rest for a long additive category chart', () => {
    const c = filterCapabilities('BAR', [cat([5, 9, 1, 7, 3, 8, 2, 0])])
    expect(c.orders).toEqual(['desc', 'asc', 'label'])
    expect(c.top).toEqual([5, 10].filter((n) => n < 8))
    expect(c.rest).toBe(true)
    expect(c.hideEmpty).toBe(true)
  })
  it('never offers a "rest" for a percentage', () => {
    const c = filterCapabilities('BAR', [cat([5, 9, 1, 7, 3, 8, 2], 'PERCENT')])
    expect(c.top.length).toBeGreaterThan(0)
    expect(c.rest).toBe(false)
  })
  it('offers no top for a short list', () => {
    expect(filterCapabilities('BAR', [cat([1, 2, 3])]).top).toEqual([])
  })
  it('offers no order on a time axis, only a range', () => {
    const c = filterCapabilities('LINE', [months(24)])
    expect(c.orders).toEqual([])
    expect(c.last).toEqual([12, 6])
  })
  it('offers nothing for forms, funnels and scatter', () => {
    for (const k of ['WATERFALL', 'FUNNEL', 'SCATTER', 'SANKEY', 'CONTROL', 'RADAR'] as const) expect(filterCapabilities(k, [cat([1, 2, 3, 4, 5, 6, 7, 8])])).toEqual(NO_CAPABILITIES)
  })
  it('keeps a Pareto largest first: no order control', () => {
    expect(filterCapabilities('PARETO', [cat([9, 8, 7, 6, 5, 4, 3, 2])]).orders).toEqual([])
  })
  it('does not rank many series that cannot be added', () => {
    const c = filterCapabilities('BAR', [cat([1, 2, 3], 'PERCENT', 'a'), cat([1, 2, 3], 'PERCENT', 'b')])
    expect(c.orders).toEqual(['label'])
    expect(c.series).toBe(true)
  })
})

describe('applyFilters', () => {
  const s = [cat([5, 9, 1, 7, 3, 8, 2, 0])]
  const caps = filterCapabilities('BAR', s)
  it('orders largest first and puts missing values last', () => {
    const r = applyFilters([cat([5, null, 9])], { order: 'desc' }, filterCapabilities('BAR', [cat([5, null, 9])]))
    expect(r.series[0].points.map((p) => p.y)).toEqual([9, 5, null])
  })
  it('keeps the top 5 and adds the rest as Other', () => {
    const r = applyFilters(s, { order: 'desc', top: 5, rest: true }, caps)
    expect(r.series[0].points.map((p) => p.y)).toEqual([9, 8, 7, 5, 3, 3])
    expect(r.series[0].points.at(-1)?.label).toBe('Other (3 items)')
    expect(r.notes.join(' ')).toContain('largest 5 of 8')
  })
  it('a top without an order takes the largest', () => {
    expect(applyFilters(s, { top: 5 }, caps).series[0].points.map((p) => p.y)).toEqual([9, 8, 7, 5, 3])
  })
  it('smallest first with top is the smallest', () => {
    expect(applyFilters(s, { order: 'asc', top: 5 }, caps).series[0].points.map((p) => p.y)).toEqual([0, 1, 2, 3, 5])
  })
  it('ignores a rest the data cannot honestly have', () => {
    const p = [cat([5, 9, 1, 7, 3, 8, 2], 'PERCENT')]
    const r = applyFilters(p, { order: 'desc', top: 5, rest: true }, filterCapabilities('BAR', p))
    expect(r.series[0].points).toHaveLength(5)
  })
  it('hides empty categories', () => {
    expect(applyFilters(s, { hideEmpty: true }, caps).series[0].points).toHaveLength(7)
  })
  it('sorts A to Z by label', () => {
    const r = applyFilters([cat([1, 2, 3])], { order: 'label' }, filterCapabilities('BAR', [cat([1, 2, 3])]))
    expect(r.series[0].points.map((p) => p.label)).toEqual(['Item A', 'Item B', 'Item C'])
  })
  it('cuts every series at the same categories', () => {
    const two = [cat([5, 9, 1, 7, 3, 8, 2, 0], 'COUNT', 'a'), cat([1, 1, 1, 1, 1, 1, 1, 1], 'COUNT', 'b')]
    const r = applyFilters(two, { order: 'desc', top: 5 }, filterCapabilities('BAR', two))
    expect(r.series[0].points.map((p) => p.x)).toEqual(r.series[1].points.map((p) => p.x))
  })
  it('keeps the last n of a time axis, and ignores order there', () => {
    const m = [months(24)]
    const r = applyFilters(m, { last: 12, order: 'desc' }, filterCapabilities('LINE', m))
    expect(r.series[0].points).toHaveLength(12)
    expect(r.series[0].points[0].x).toBe('2026-13')
  })
  it('does not change the input', () => {
    const before = JSON.stringify(s)
    applyFilters(s, { order: 'desc', top: 5, rest: true }, caps)
    expect(JSON.stringify(s)).toBe(before)
  })
})

describe('sanitise', () => {
  const s = [cat([5, 9, 1, 7, 3, 8, 2, 0], 'CURRENCY', 'a'), cat([1, 1, 1, 1, 1, 1, 1, 1], 'CURRENCY', 'b')]
  const caps = filterCapabilities('BAR', s)
  it('keeps what applies and drops the rest', () => {
    const r = sanitise({ order: 'desc', top: 7, rest: true, last: 12, view: 'HBAR', junk: 1, hidden: ['a', 'zzz'] }, caps, known(s))
    // top 7 is not a choice here (only 5 is), so it and the rest go with it.
    expect(r).toEqual({ order: 'desc', view: 'HBAR', hidden: ['a'] })
  })
  it('rejects hiding every series', () => {
    expect(sanitise({ hidden: ['a', 'b'] }, caps, known(s)).hidden).toBeUndefined()
  })
  it('survives malformed input', () => {
    for (const bad of [null, 5, 'x', [], { order: 3, top: '5', hidden: 'a' }]) expect(sanitise(bad, caps, known(s))).toEqual({})
  })
})

describe('describe', () => {
  it('is empty at default', () => {
    expect(isDefaultFilters({})).toBe(true)
    expect(describeFilters({})).toBe('')
    expect(hasDataFilters({ view: 'BAR' })).toBe(false)
  })
  it('reads in words', () => {
    expect(describeFilters({ order: 'desc', top: 5, rest: true })).toBe('Largest first · Top 5 · Rest as Other')
  })
})
