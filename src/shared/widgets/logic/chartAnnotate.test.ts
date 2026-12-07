import { describe, expect, it } from 'vitest'
import { endLabels, extremes } from './chartAnnotate'

describe('end labels', () => {
  it('keeps labels apart and inside the plot', () => {
    const out = endLabels([{ id: 'a', name: 'A', y: 100 }, { id: 'b', name: 'B', y: 102 }, { id: 'c', name: 'C', y: 104 }], 10, 250)
    const ys = out.map((o) => o.y)
    expect(ys[1] - ys[0]).toBeGreaterThanOrEqual(13)
    expect(ys[2] - ys[1]).toBeGreaterThanOrEqual(13)
    expect(Math.min(...ys)).toBeGreaterThanOrEqual(10)
  })
  it('pulls labels back up from the bottom edge', () => {
    const out = endLabels([{ id: 'a', name: 'A', y: 248 }, { id: 'b', name: 'B', y: 250 }], 10, 250)
    expect(out.map((o) => o.y)).toEqual([237, 250])
  })
  it('skips a series with no last value and shortens a long name', () => {
    const out = endLabels([{ id: 'a', name: 'A very long series name', y: 50 }, { id: 'b', name: 'B', y: null }], 10, 250)
    expect(out).toHaveLength(1)
    expect(out[0].text.endsWith('…')).toBe(true)
    expect(out[0].text.length).toBe(10)
  })
})

describe('extremes', () => {
  const s = (ys: (number | null)[]) => ({ id: 's', name: 's', points: ys.map((y, i) => ({ x: `2026-0${i + 1}`, y, label: `M${i + 1}` })) })
  it('finds the peak and the low', () => {
    const e = extremes(s([3, 9, 1, 5]))
    expect(e?.peak).toMatchObject({ index: 1, value: 9, label: 'M2' })
    expect(e?.low).toMatchObject({ index: 2, value: 1 })
  })
  it('says nothing for a short, flat or empty series', () => {
    expect(extremes(s([1, 2, 3]))).toBeNull()
    expect(extremes(s([4, 4, 4, 4]))).toBeNull()
    expect(extremes(undefined)).toBeNull()
    expect(extremes(s([1, null, null, 2]))).toBeNull()
  })
})

describe('spreadY', () => {
  it('keeps order and spacing', async () => {
    const { spreadY } = await import('./chartAnnotate')
    const out = spreadY([50, 52, 10], 0, 200, 14)
    expect(out[2]).toBe(10)
    expect(out[1] - out[0]).toBeGreaterThanOrEqual(0)
    expect(out[0]).toBeGreaterThanOrEqual(24)
    expect(Math.abs(out[1] - out[0])).toBeGreaterThanOrEqual(14)
  })
})
