import { describe, expect, it } from 'vitest'
import { portfolioMap, type MapItem } from './portfolioMap'

const it_ = (label: string, value: number | null, route?: string): MapItem => ({ label, value, unit: 'PERCENT', route })
const region = (m: MapItem) => ({ A: 'North', B: 'North', C: 'South' })[m.label[0]]

describe('portfolio map', () => {
  it('groups by region in first-seen order and sends the unplaced to Other', () => {
    const g = portfolioMap([it_('A1', 0.9), it_('C1', 0.8), it_('B1', 0.7), it_('Z1', 0.6)], region)
    expect(g.map((x) => x.region)).toEqual(['North', 'South', 'Other'])
    expect(g[0].tiles.map((t) => t.label)).toEqual(['A1', 'B1'])
  })
  it('shades by position between the lowest and highest value, and outlines a missing one', () => {
    const [a, b, c] = portfolioMap([it_('A1', 0.5), it_('A2', 1), it_('A3', null)], region)[0].tiles
    expect(a.level).toBe(0)
    expect(b.level).toBe(1)
    expect(c.level).toBeNull()
    expect(c.shown).toBe('No value')
    expect(c.text).toBe('A3: no value')
  })
  it('gives every tile the middle shade when all values are equal', () => {
    expect(portfolioMap([it_('A1', 1), it_('A2', 1)], region)[0].tiles.map((t) => t.level)).toEqual([0.5, 0.5])
  })
  it('writes a negative amount with the sign before the currency', () => {
    const [t] = portfolioMap([{ label: 'A1', value: -247_303, unit: 'CURRENCY' }], region)[0].tiles
    expect(t.shown).toBe('-$247.3K')
  })
})
