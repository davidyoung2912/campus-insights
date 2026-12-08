import { describe, expect, it } from 'vitest'
import { figuresFromHash, figuresToHash, formatMoney, startingInputs, VALUE_LEVERS, valueLines } from './value'

const by = (inputs = startingInputs()) => Object.fromEntries(valueLines(inputs).map((l) => [l.key, l.value]))

describe('About value calculator', () => {
  it('matches hand-calculated figures for the starting values', () => {
    const v = by()
    expect(v.occupancy).toBe(1_122_000) // 110 beds x 850 x 12
    expect(Math.round(v.turns!)).toBe(139_726) // 5000 x 1 x (850 x 12 / 365)
    expect(v.collections).toBe(60_000)
    expect(v.time).toBe(76_800) // 20 x 2 x 48 x 40
  })

  it('gives no value, never zero, for a blank or impossible input', () => {
    for (const bad of ['', 'abc', '-1', '101']) expect(by({ ...startingInputs(), points: bad }).occupancy, bad).toBeNull()
    expect(by({ ...startingInputs(), points: '0' }).occupancy).toBe(0)
    expect(formatMoney(null)).toBe('Not available')
  })

  it('carries the figures in a link and reads back only sound ones', () => {
    const mine = { ...startingInputs(), beds: '2400', rent: '910.5', hours: '' }
    expect(figuresFromHash(figuresToHash(mine))).toEqual(mine)
    expect(figuresFromHash('#beds=<script>&rent=1e9&other=5')).toEqual(startingInputs())
  })

  it('names what in the product works on every line', () => {
    for (const l of valueLines(startingInputs())) expect(VALUE_LEVERS[l.key]?.length, l.key).toBeGreaterThan(1)
  })
})
