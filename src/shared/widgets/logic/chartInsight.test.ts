import { describe, expect, it } from 'vitest'
import { chartInsights, isMarked, moveText } from './chartInsight'

const s = (ys: (number | null)[], extra: Partial<{ id: string; name: string; unit: string }> = {}, target?: number) => ({
  id: 'a', name: 'Occupancy', unit: 'PERCENT', ...extra,
  points: ys.map((y, i) => ({ x: `2026-0${i + 1}`, y, label: `M${i + 1}`, ...(target !== undefined ? { target } : {}) })),
})
const cat = (id: string, vals: [string, number | null][], unit = 'COUNT') => ({ id, name: id, unit, points: vals.map(([x, y]) => ({ x, y })) })
const texts = (k: Parameters<typeof chartInsights>[0], series: Parameters<typeof chartInsights>[1]) => chartInsights(k, series).map((i) => i.text)

describe('time charts', () => {
  it('says nothing for fewer than three values', () => {
    expect(chartInsights('LINE', [s([0.9, 0.91])])).toEqual([])
    expect(chartInsights('LINE', [])).toEqual([])
  })
  it('reports the change with its size, and marks the end points', () => {
    const [first] = chartInsights('LINE', [s([0.8, 0.7, 0.95, 0.9])])
    expect(first.text).toBe('Occupancy rose 10.0 points, from 80.0% in M1 to 90.0% in M4.')
    expect(first.marks).toEqual([{ label: 'M1', seriesId: 'a' }, { label: 'M4', seriesId: 'a' }])
  })
  it('finds peak and low in the middle', () => {
    expect(texts('LINE', [s([0.8, 0.7, 0.95, 0.9])]).join(' ')).toContain('peak of 95.0% in M3 and a low of 70.0% in M2')
  })
  it('calls a small move steady', () => {
    expect(texts('LINE', [s([0.9, 0.91, 0.9, 0.905])])[0]).toContain('held steady')
  })
  it('spots a run of rises', () => {
    expect(texts('LINE', [s([0.5, 0.6, 0.65, 0.7, 0.8])]).join(' ')).toContain('risen 4 periods in a row')
  })
  it('flags the biggest single move when it dwarfs the rest', () => {
    expect(texts('LINE', [s([0.8, 0.81, 0.82, 0.6, 0.61])]).join(' ')).toContain('biggest single move was down')
  })
  it('flags an outlier', () => {
    expect(texts('LINE', [s([0.8, 0.8, 0.81, 0.8, 0.8, 0.2, 0.8, 0.81])]).join(' ')).toContain('M6 stands well apart')
  })
  it('compares with target and counts periods that met it', () => {
    const t = texts('LINE', [s([0.8, 0.85, 0.96], {}, 0.95)]).join(' ')
    expect(t).toContain('above its target of 95.0%')
    expect(t).toContain('met in 1 of 3')
  })
  it('names the leader across series, or the largest share when stacked', () => {
    const two = [s([1, 2, 3], { id: 'a', name: 'A', unit: 'COUNT' }), s([3, 3, 5], { id: 'b', name: 'B', unit: 'COUNT' })]
    expect(texts('LINE', two).join(' ')).toContain('A is 2 behind B')
    expect(texts('STACKED_BAR', two).join(' ')).toContain('B is the largest part at M3, 62.5% of the total')
  })
  it('mentions gaps, never treating them as zero', () => {
    expect(texts('LINE', [s([0.8, null, 0.85, 0.9])]).join(' ')).toContain('1 period has no value')
  })
  it('never offers more than five', () => {
    expect(chartInsights('LINE', [s([0.5, 0.6, 0.62, 0.9, 0.2, 0.21, 0.22, 0.8, 0.9], {}, 0.7)]).length).toBeLessThanOrEqual(5)
  })
})

describe('other chart kinds', () => {
  const parts = cat('a', [['A', 50], ['B', 30], ['C', 12], ['D', 6], ['E', 2]])
  it('ranks items and notes concentration and small items', () => {
    const t = texts('HBAR', [parts])
    expect(t[0]).toBe('A leads at 50, 50.0% of the total; E is lowest at 2, 25 times smaller.')
    expect(t.join(' ')).toContain('The top 2 make up 80.0%')
    expect(t.join(' ')).toContain('E is under 5.0%')
    expect(chartInsights('DONUT', [parts]).map((i) => i.text).join(' ')).toContain('too small to read easily')
  })
  it('marks only the items it talks about', () => {
    expect(chartInsights('HBAR', [parts])[0].marks).toEqual([{ label: 'A' }, { label: 'E' }])
  })
  it('finds the weakest funnel step', () => {
    const f = cat('a', [['Lead', 100], ['Tour', 50], ['Apply', 45], ['Lease', 40]])
    const t = texts('FUNNEL', [f])
    expect(t[0]).toContain('40.0% make it from Lead')
    expect(t[1]).toContain('biggest drop is Lead to Tour: only 50.0%')
  })
  it('describes scatter slope and outliers', () => {
    const sc = { id: 'a', name: 'a', unit: 'COUNT', points: [1, 2, 3, 4, 5, 6].map((x) => ({ x, y: x * 2, label: `P${x}` })) }
    expect(texts('SCATTER', [sc]).join(' ')).toContain('slope upward')
  })
  it('finds the hottest and coldest heat cell', () => {
    const rows = [cat('r1', [['x', 1], ['y', 9]]), cat('r2', [['x', 4], ['y', 6]])]
    expect(texts('HEATMAP', rows)[0]).toContain('hottest cell is r1 in y at 9; the coldest is r1 in x at 1')
  })
  it('names the largest flow', () => {
    const rows = [cat('Won', [['Web', 8], ['Walk', 2]]), cat('Lost', [['Web', 1], ['Walk', 4]])]
    const out = chartInsights('SANKEY', rows)
    expect(out[0].text).toContain('largest flow is Web to Won')
    expect(out[0].marks).toEqual([{ label: 'Web', seriesId: 'Won' }])
  })
})

describe('helpers', () => {
  it('matches marks by label and series, with undefined meaning any', () => {
    expect(isMarked([{ label: 'A' }], 'A', 'x')).toBe(true)
    expect(isMarked([{ label: 'A' }], 'B')).toBe(false)
    expect(isMarked([{ seriesId: 'x' }], 'Q', 'x')).toBe(true)
    expect(isMarked([{ seriesId: 'x' }], 'Q', 'y')).toBe(false)
    expect(isMarked([], 'A')).toBe(false)
  })
  it('words a change in points for a percentage and percent otherwise', () => {
    expect(moveText(0.8, 0.9, 'PERCENT')).toBe('10.0 points')
    expect(moveText(50, 75, 'COUNT')).toBe('50.0%')
  })
})

describe('smarter comparisons', () => {
  const m = (ys: number[], id: string, unit = 'COUNT') => ({ id, name: id.toUpperCase(), unit, points: ys.map((y, i) => ({ x: `2025-${String(i + 1).padStart(2, '0')}`, y, label: `M${i + 1}` })) })
  it('detects a crossover between two series', () => {
    const t = texts('LINE', [m([5, 6, 7, 8], 'a'), m([9, 8, 6, 5], 'b')]).join(' ')
    expect(t).toContain('A overtook B at M3')
  })
  it('notes a widening gap when nobody crossed', () => {
    const t = texts('LINE', [m([5, 6, 7, 8], 'a'), m([4, 4, 4, 3], 'b')]).join(' ')
    expect(t).toContain('gap between A and B has widened')
  })
  it('compares with the same month a year earlier', () => {
    const ys = Array.from({ length: 13 }, (_, i) => 50 + i)
    const long = { id: 'a', name: 'A', unit: 'COUNT', points: ys.map((y, i) => ({ x: `${2025 + Math.floor(i / 12)}-${String((i % 12) + 1).padStart(2, '0')}`, y, label: `L${i}` })) }
    expect(texts('LINE', [long]).join(' ')).toContain('same month a year earlier (L0, 50)')
  })
})
