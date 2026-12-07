import { describe, expect, it } from 'vitest'
import type { ChartSeriesInput } from './chart'
import { tileFitsLabel, treemapTiles } from './treemap'

const s = (ys: (number | null)[]): ChartSeriesInput => ({ id: 's', name: 's', unit: 'COUNT', points: ys.map((y, i) => ({ x: `c${i}`, y })) })

describe('treemap', () => {
  it('sizes each tile by its share and covers the box without overlap', () => {
    const tiles = treemapTiles(s([50, 30, 20]), 400, 200)
    expect(tiles.map((t) => t.share)).toEqual([0.5, 0.3, 0.2])
    const area = tiles.reduce((a, t) => a + t.width * t.height, 0)
    expect(area).toBeGreaterThan(400 * 200 * 0.9)
    expect(area).toBeLessThanOrEqual(400 * 200)
    for (const t of tiles) { expect(t.x).toBeGreaterThanOrEqual(0); expect(t.x + t.width).toBeLessThanOrEqual(400); expect(t.y + t.height).toBeLessThanOrEqual(200) }
  })
  it('skips missing, zero and negative values and keeps the source index', () => {
    const tiles = treemapTiles(s([null, 0, -5, 10, 5]), 300, 150)
    expect(tiles.map((t) => t.index).sort()).toEqual([3, 4])
  })
  it('has no tiles when there is nothing to size', () => {
    expect(treemapTiles(s([null, 0]), 300, 150)).toEqual([])
    expect(treemapTiles(undefined, 300, 150)).toEqual([])
  })
  it('prints a label inside only a big enough tile', () => {
    expect(tileFitsLabel({ label: 'a', value: 1, share: 1, x: 0, y: 0, width: 80, height: 40, index: 0 })).toBe(true)
    expect(tileFitsLabel({ label: 'a', value: 1, share: 1, x: 0, y: 0, width: 30, height: 40, index: 0 })).toBe(false)
  })
})
