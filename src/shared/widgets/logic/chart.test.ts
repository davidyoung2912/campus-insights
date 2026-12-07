import { describe, expect, it } from 'vitest'
import { areaPath, categories, funnelSteps, groupedBars, labelStride, linePath, niceTicks, segments, stackedBars, stackedSeriesForScale, textAlternative, xPositions, yScale, type ChartSeriesInput } from './chart'

const box = { width: 400, height: 200, left: 40, right: 10, top: 10, bottom: 30 }
const s = (id: string, ys: (number | null)[], unit = 'COUNT'): ChartSeriesInput => ({ id, name: id, unit, points: ys.map((y, i) => ({ x: `W${i + 1}`, y })) })

describe('niceTicks', () => {
  it('rounds to 1, 2 or 5 steps and covers the range', () => {
    const t = niceTicks(3, 97)
    expect(t[0]).toBeLessThanOrEqual(3)
    expect(t[t.length - 1]).toBeGreaterThanOrEqual(97)
    expect(t).toEqual([0, 50, 100])
  })
  it('copes with a flat series', () => {
    const t = niceTicks(5, 5)
    expect(t[0]).toBeLessThan(5)
    expect(t[t.length - 1]).toBeGreaterThan(5)
  })
})

describe('lines', () => {
  it('breaks the line at a null instead of drawing zero', () => {
    const series = s('a', [1, 2, null, 4, 5])
    const y = yScale([series], box, false)
    const segs = segments([1, 2, null, 4, 5], xPositions(5, box), y.at)
    expect(segs.map((g) => g.points.length)).toEqual([2, 2])
    expect(linePath(segs[0]).startsWith('M')).toBe(true)
  })
  it('has no area for a lone point', () => {
    const y = yScale([s('a', [1])], box, true)
    expect(areaPath(segments([1], [100], y.at)[0], 170)).toBe('')
  })
  it('puts larger values higher on screen', () => {
    const y = yScale([s('a', [0, 10])], box, true)
    expect(y.at(10)).toBeLessThan(y.at(0))
  })
})

describe('bars', () => {
  it('draws no bar for a missing value', () => {
    const series = [s('a', [5, null, 3])]
    const cats = categories(series)
    const y = yScale(series, box, true)
    const bars = groupedBars(series, cats, box, y)
    expect(bars.map((b) => b.category)).toEqual([0, 2])
    expect(bars.every((b) => b.height > 0)).toBe(true)
  })
  it('stacks parts upward and skips missing parts', () => {
    const series = [s('a', [2, 2]), s('b', [3, null])]
    const cats = categories(series)
    const y = yScale(stackedSeriesForScale(series, cats), box, true)
    const bars = stackedBars(series, cats, box, y)
    expect(bars.filter((b) => b.category === 0)).toHaveLength(2)
    expect(bars.filter((b) => b.category === 1)).toHaveLength(1)
    const [a, b] = bars.filter((x) => x.category === 0)
    expect(b.y + b.height).toBeCloseTo(a.y, 1)
  })
})

describe('funnel', () => {
  it('scales to the first step and gives the share of the previous step', () => {
    const steps = funnelSteps({ id: 'f', name: 'f', points: [{ x: 'Lead', y: 100 }, { x: 'Tour', y: 50 }, { x: 'App', y: null }, { x: 'Lease', y: 25 }] })
    expect(steps.map((x) => x.width)).toEqual([1, 0.5, 0, 0.25])
    expect(steps[1].share).toBe(0.5)
    expect(steps[2].value).toBeNull()
    expect(steps[3].share).toBe(0.5)
  })
  it('is empty without a series', () => expect(funnelSteps(undefined)).toEqual([]))
})

describe('text alternative', () => {
  it('states range, latest value and missing points', () => {
    const t = textAlternative('LINE', 'Occupancy', [s('Current', [0.9, null, 0.95], 'PERCENT')])
    expect(t).toContain('line chart')
    expect(t).toContain('from 90.0% to 95.0%')
    expect(t).toContain('1 missing')
  })
  it('says so when there is nothing', () => expect(textAlternative('BAR', 'Beds', [s('a', [null])])).toBe('Beds. No values to show.'))
  it('thins x labels', () => {
    expect(labelStride(12, 6)).toBe(2)
    expect(labelStride(3, 6)).toBe(1)
  })
})

describe('targetAt', () => {
  it('reads a target and ignores a missing one', async () => {
    const { targetAt } = await import('./chart')
    const s = { id: 'a', name: 'a', points: [{ x: 'p', y: 1, target: 5 }, { x: 'q', y: 2 }] }
    expect(targetAt(s, 'p')).toBe(5)
    expect(targetAt(s, 'q')).toBeNull()
    expect(targetAt(s, 'zz')).toBeNull()
  })
})
