import { describe, expect, it } from 'vitest'
import { portfolioMap, type MapItem } from './portfolioMap'

const it_ = (label: string, value: number | null, route?: string): MapItem => ({ label, value, unit: 'PERCENT', route })
const region = (m: MapItem) => ({ A: 'North', B: 'North', C: 'South' })[m.label[0]]

describe('portfolio map', () => {
  it('groups by region in first-seen order and sends the unplaced to Other', () => {
    const g = portfolioMap([it_('A1', 0.9), it_('C1', 0.8), it_('B1', 0.7), it_('Z1', 0.6)], region)
    expect(g.map((x) => x.region)).toEqual(['North', 'South', 'Other'])
    expect(g[0].hexes.map((h) => h.label)).toEqual(['A1', 'B1'])
  })
  it('shades by position between the lowest and highest value, and outlines a missing one', () => {
    const g = portfolioMap([it_('A1', 0.5), it_('A2', 1), it_('A3', null)], region)
    const [a, b, c] = g[0].hexes
    expect(a.level).toBe(0)
    expect(b.level).toBe(1)
    expect(c.level).toBeNull()
    expect(c.shown).toBe('n/a')
    expect(c.text).toBe('A3: no value')
  })
  it('never lets two tiles overlap and keeps each inside its panel', () => {
    const items = Array.from({ length: 11 }, (_, i) => it_(`A${i}`, i / 10))
    const [g] = portfolioMap(items, region)
    for (let i = 0; i < g.hexes.length; i++) {
      expect(g.hexes[i].cx).toBeLessThan(g.width)
      expect(g.hexes[i].cy).toBeLessThan(g.height)
      for (let k = i + 1; k < g.hexes.length; k++) expect(Math.hypot(g.hexes[i].cx - g.hexes[k].cx, g.hexes[i].cy - g.hexes[k].cy)).toBeGreaterThanOrEqual(40)
    }
  })
  it('gives every tile a flat-width value of 0.5 when all values are equal', () => {
    expect(portfolioMap([it_('A1', 1), it_('A2', 1)], region)[0].hexes.map((h) => h.level)).toEqual([0.5, 0.5])
  })
})
