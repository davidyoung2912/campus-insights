import { describe, expect, it } from 'vitest'
import { bandIndex, nearestIndex, pinNext, readoutAt, reconcileHidden, stepIndex, toggleSeries, toViewX } from './chartInteraction'
import type { ChartSeriesInput } from './chart'

const box = { width: 400, height: 200, left: 40, right: 10, top: 10, bottom: 30 }
const a: ChartSeriesInput = { id: 'a', name: 'This year', unit: 'COUNT', points: [{ x: 'W1', y: 10, label: 'Week 1' }, { x: 'W2', y: null, label: 'Week 2' }, { x: 'W3', y: 30, label: 'Week 3' }] }
const b: ChartSeriesInput = { id: 'b', name: 'Last year', unit: 'COUNT', points: [{ x: 'W1', y: 8 }, { x: 'W2', y: 9 }, { x: 'W3', y: 12 }] }

describe('hit testing', () => {
  it('finds the nearest point', () => {
    expect(nearestIndex(0, [50, 100, 150])).toBe(0)
    expect(nearestIndex(120, [50, 100, 150])).toBe(1)
    expect(nearestIndex(500, [50, 100, 150])).toBe(2)
    expect(nearestIndex(10, [])).toBeNull()
  })
  it('finds the band under the pointer and nothing outside the plot', () => {
    expect(bandIndex(41, box, 3)).toBe(0)
    expect(bandIndex(200, box, 3)).toBe(1)
    expect(bandIndex(389, box, 3)).toBe(2)
    expect(bandIndex(10, box, 3)).toBeNull()
    expect(bandIndex(395, box, 3)).toBeNull()
    expect(bandIndex(100, box, 0)).toBeNull()
  })
  it('scales client pixels to view units', () => {
    expect(toViewX(150, 50, 200, 640)).toBe(320)
    expect(toViewX(10, 0, 0, 640)).toBe(0)
  })
})

describe('keyboard', () => {
  it('steps, clamps and starts sensibly', () => {
    expect(stepIndex(null, 'ArrowRight', 5)).toBe(0)
    expect(stepIndex(null, 'ArrowLeft', 5)).toBe(4)
    expect(stepIndex(4, 'ArrowRight', 5)).toBe(4)
    expect(stepIndex(0, 'ArrowLeft', 5)).toBe(0)
    expect(stepIndex(2, 'Home', 5)).toBe(0)
    expect(stepIndex(2, 'End', 5)).toBe(4)
    expect(stepIndex(2, 'x', 5)).toBeNull()
    expect(stepIndex(null, 'ArrowRight', 0)).toBeNull()
  })
})

describe('series toggles', () => {
  it('hides and shows, but never hides the last visible series', () => {
    const ids = ['a', 'b']
    const one = toggleSeries(new Set(), 'a', ids)
    expect([...one]).toEqual(['a'])
    expect([...toggleSeries(one, 'b', ids)]).toEqual(['a'])
    expect([...toggleSeries(one, 'a', ids)]).toEqual([])
  })
  it('forgets ids that are gone', () => {
    expect([...reconcileHidden(new Set(['a', 'z']), ['a', 'b'])]).toEqual(['a'])
  })
})

describe('pinning', () => {
  it('pins a tap, moves the pin, and unpins on a second tap', () => {
    expect(pinNext(null, 1)).toBe(1)
    expect(pinNext(1, 2)).toBe(2)
    expect(pinNext(2, 2)).toBeNull()
    expect(pinNext(2, null)).toBeNull()
  })
})

describe('readout', () => {
  it('says "No value" for a missing point, never 0', () => {
    const r = readoutAt([a, b], ['W1', 'W2', 'W3'], 1, new Set())
    expect(r?.title).toBe('Week 2')
    expect(r?.rows[0].value).toBe('No value')
    expect(r?.rows[1].value).toBe('9')
  })
  it('leaves hidden series out and carries the as-of time', () => {
    const r = readoutAt([a, b], ['W1', 'W2', 'W3'], 0, new Set(['b']), 'Dec 6, 2026')
    expect(r?.rows.map((x) => x.seriesId)).toEqual(['a'])
    expect(r?.text).toContain('As of Dec 6, 2026')
    expect(r?.text).toContain('This year: 10')
  })
  it('returns null for an index outside the data', () => {
    expect(readoutAt([a], ['W1'], 5, new Set())).toBeNull()
  })
})
