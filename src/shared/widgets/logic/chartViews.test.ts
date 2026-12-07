import { describe, expect, it } from 'vitest'
import type { ChartSeriesInput } from './chart'
import { compatibleKinds, cumulativeSeries, donutSlices, hbarRows, heatGrid } from './chartViews'

const s = (id: string, ys: (number | null)[], unit = 'COUNT', xs?: string[]): ChartSeriesInput => ({ id, name: id, unit, points: ys.map((y, i) => ({ x: xs?.[i] ?? `c${i}`, y })) })
const months = ['2026-01', '2026-02', '2026-03']

describe('chart views', () => {
  it('offers only readings that are true', () => {
    expect(compatibleKinds('LINE', [s('a', [1, 2, 3], 'COUNT', months)])).toEqual(['LINE', 'AREA', 'BAR'])
    expect(compatibleKinds('LINE', [s('a', [1, 2, 3], 'PERCENT', months), s('b', [1, 2, 3], 'PERCENT', months)])).toEqual(['LINE', 'AREA', 'BAR', 'HEATMAP', 'MULTIPLES'])
    expect(compatibleKinds('LINE', [s('a', [1, 2, 3], 'CURRENCY', months), s('b', [1, 2, 3], 'CURRENCY', months)])).toEqual(['LINE', 'AREA', 'BAR', 'STACKED_BAR', 'STACKED_AREA', 'HEATMAP', 'MULTIPLES'])
    expect(compatibleKinds('LINE', [s('a', [1, -2, 3], 'CURRENCY', months), s('b', [1, 2, 3], 'CURRENCY', months)])).not.toContain('STACKED_AREA')
  })
  it('offers a donut only for a few positive parts of an additive unit', () => {
    expect(compatibleKinds('BAR', [s('a', [1, 2, 3])])).toEqual(['BAR', 'HBAR', 'DONUT', 'TREEMAP'])
    expect(compatibleKinds('BAR', [s('a', [0.1, 0.2, 0.3], 'PERCENT')])).toEqual(['BAR', 'HBAR'])
    expect(compatibleKinds('BAR', [s('a', Array.from({ length: 6 }, (_, i) => i + 1))])).not.toContain('DONUT')
    expect(compatibleKinds('FUNNEL', [s('a', [10, 5, 2])])).toEqual(['FUNNEL', 'HBAR', 'BAR'])
    expect(compatibleKinds('BAR', [s('a', [null, null])])).toEqual(['BAR'])
  })
  it('offers a treemap for three or more positive parts of one additive series, never for a time axis or a percentage', () => {
    expect(compatibleKinds('BAR', [s('a', [5, 4, 3, 2, 1, 1, 1])])).toContain('TREEMAP')
    expect(compatibleKinds('BAR', [s('a', [1, 2])])).not.toContain('TREEMAP')
    expect(compatibleKinds('BAR', [s('a', [0.1, 0.2, 0.3], 'PERCENT')])).not.toContain('TREEMAP')
    expect(compatibleKinds('LINE', [s('a', [1, 2, 3], 'COUNT', months)])).not.toContain('TREEMAP')
  })
  it('sizes horizontal bars to the largest value and leaves a missing one empty', () => {
    expect(hbarRows(s('a', [10, null, 5])).map((r) => r.width)).toEqual([1, 0, 0.5])
    expect(hbarRows(undefined)).toEqual([])
  })
  it('slices a donut by share and skips missing and zero values', () => {
    const sl = donutSlices(s('a', [1, null, 0, 3]), 100, 100, 80, 50)
    expect(sl.map((x) => x.share)).toEqual([0.25, 0.75])
    expect(sl.every((x) => x.path.startsWith('M'))).toBe(true)
    expect(donutSlices(s('a', [5]), 100, 100, 80, 50)[0].path).toContain('A80 80')
    expect(donutSlices(s('a', [null, 0]), 100, 100, 80, 50)).toEqual([])
  })
  it('grades each heat map row on its own scale, with gaps for missing values', () => {
    const g = heatGrid([s('big', [100, 200, 300]), s('small', [1, null, 3])])
    expect(g.rows[0].cells.map((c) => c.level)).toEqual([0, 0.5, 1])
    expect(g.rows[1].cells.map((c) => c.value)).toEqual([1, null, 3])
    expect(heatGrid([s('flat', [4, 4])]).rows[0].cells[0].level).toBe(0.5)
  })
  it('stacks running totals and breaks the stack where a part is missing', () => {
    const cats = ['c0', 'c1']
    const out = cumulativeSeries([s('a', [1, 2]), s('b', [10, null]), s('c', [100, 200])], cats)
    expect(out[0].points.map((p) => p.y)).toEqual([1, 2])
    expect(out[1].points.map((p) => p.y)).toEqual([11, null])
    expect(out[2].points.map((p) => p.y)).toEqual([111, null])
  })
})

describe('drill targets', () => {
  it('lists each in-app route once and ignores anything else', async () => {
    const { drillTargets } = await import('./chart')
    const pts = [{ x: 'a', y: 1, label: 'A', route: '/performance/properties/1' }, { x: 'b', y: 2, route: '/performance/properties/1' }, { x: 'c', y: 3, route: 'https://x.test' }, { x: 'd', y: 4, route: '//x.test' }, { x: 'e', y: 5 }]
    expect(drillTargets([{ id: 's', name: 's', points: pts }])).toEqual([{ label: 'A', route: '/performance/properties/1' }])
  })
})

describe('zoom', () => {
  const months = Array.from({ length: 14 }, (_, i) => `2025-${String((i % 12) + 1).padStart(2, '0')}-${i < 12 ? '01' : '02'}`)
  const ser = (id: string): ChartSeriesInput => ({ id, name: id, unit: 'COUNT', points: months.map((x, i) => ({ x, y: i })) })
  it('offers only ranges shorter than the data, and none off a time axis', async () => {
    const { zoomChoices } = await import('./chartViews')
    expect(zoomChoices([ser('a')])).toEqual([12, 6])
    expect(zoomChoices([{ ...ser('a'), points: ser('a').points.slice(0, 8) }])).toEqual([6])
    expect(zoomChoices([{ id: 'a', name: 'a', points: [{ x: 'Alpha', y: 1 }, { x: 'Beta', y: 2 }] }])).toEqual([])
  })
  it('cuts every series at the same place', async () => {
    const { zoomSeries } = await import('./chartViews')
    const z = zoomSeries([ser('a'), ser('b')], 6)
    expect(z.map((s) => s.points.length)).toEqual([6, 6])
    expect(z[0].points[0].x).toBe(months[8])
    expect(zoomSeries([ser('a')], null)[0].points).toHaveLength(14)
  })
})

describe('propertyIdFromRoute', () => {
  it('reads a property page route and nothing else', async () => {
    const { propertyIdFromRoute } = await import('./chart')
    const g = '3F2504E0-4F89-11D3-9A0C-0305E82C3301'
    expect(propertyIdFromRoute(`/performance/properties/${g}`)).toBe(g.toLowerCase())
    expect(propertyIdFromRoute('/performance/properties/12')).toBeNull()
    expect(propertyIdFromRoute(`/work/${g}`)).toBeNull()
  })
})

describe('brush', () => {
  it('maps a drag on the current view to the full axis and ignores a short one', async () => {
    const { brushRange } = await import('./chartViews')
    expect(brushRange(null, 2, 6, 20)).toEqual({ from: 2, to: 6 })
    expect(brushRange({ from: 10, to: 19 }, 1, 5, 20)).toEqual({ from: 11, to: 15 })
    expect(brushRange(null, 4, 3, 20)).toBeNull()
    expect(brushRange({ from: 10, to: 19 }, 8, 3, 20)).toEqual({ from: 13, to: 18 })
  })
  it('cuts every series to the same index range', async () => {
    const { zoomRange } = await import('./chartViews')
    const mk = (id: string): ChartSeriesInput => ({ id, name: id, unit: 'COUNT', points: Array.from({ length: 10 }, (_, i) => ({ x: `2025-0${i}-01`.replace('0' + i, String(i + 1).padStart(2, '0')), y: i })) })
    const z = zoomRange([mk('a'), mk('b')], { from: 2, to: 5 })
    expect(z.map((s) => s.points.length)).toEqual([4, 4])
    expect(zoomRange([mk('a')], null)[0].points).toHaveLength(10)
  })
})

describe('new views', () => {
  const days = Array.from({ length: 20 }, (_, i) => new Date(Date.parse('2026-03-02') + i * 86400000).toISOString().slice(0, 10))
  const withTarget = (ys: number[]): ChartSeriesInput => ({ id: 'a', name: 'a', unit: 'PERCENT', points: ys.map((y, i) => ({ x: `c${i}`, y, target: 0.9 })) })
  it('offers a bullet only when points carry targets', () => {
    expect(compatibleKinds('BAR', [withTarget([0.8, 0.9, 0.95])])).toContain('BULLET')
    expect(compatibleKinds('BAR', [s('a', [0.8, 0.9], 'PERCENT')])).not.toContain('BULLET')
  })
  it('offers a slope for exactly two series on one unit', () => {
    expect(compatibleKinds('BAR', [s('a', [1, 2, 3]), s('b', [2, 3, 4])])).toContain('SLOPE')
    expect(compatibleKinds('BAR', [s('a', [1, 2, 3]), s('b', [2, 3, 4]), s('c', [3, 4, 5])])).not.toContain('SLOPE')
    expect(compatibleKinds('BAR', [s('a', [1, 2, 3]), s('b', [2, 3, 4], 'PERCENT')])).not.toContain('SLOPE')
  })
  it('offers a profile for several non-negative series over three to eight categories', () => {
    expect(compatibleKinds('BAR', [s('a', [1, 2, 3]), s('b', [2, 3, 4])])).toContain('RADAR')
    expect(compatibleKinds('BAR', [s('a', [1, 2]), s('b', [2, 3])])).not.toContain('RADAR')
    expect(compatibleKinds('BAR', [s('a', [1, -2, 3]), s('b', [2, 3, 4])])).not.toContain('RADAR')
  })
  it('offers small charts for several series over time, and a calendar for one daily series', () => {
    expect(compatibleKinds('LINE', [s('a', [1, 2, 3], 'COUNT', months), s('b', [1, 2, 3], 'COUNT', months)])).toContain('MULTIPLES')
    expect(compatibleKinds('LINE', [s('a', [1, 2, 3], 'COUNT', months)])).not.toContain('MULTIPLES')
    expect(compatibleKinds('LINE', [s('a', days.map((_, i) => i), 'COUNT', days)])).toContain('CALENDAR')
    expect(compatibleKinds('LINE', [s('a', [1, 2, 3], 'COUNT', months)])).not.toContain('CALENDAR')
  })
})
