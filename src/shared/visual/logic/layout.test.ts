import { describe, expect, it } from 'vitest'
import { arcPath, barScale, flowLevels, groupBy, packLanes, placeNames, railExtent, ringFraction, splitShares, HIDDEN_SHARE, MIN_SHARE, wrapWords } from './layout'

const total = (a: number[]) => a.reduce((x, y) => x + y, 0)

describe('layout', () => {
  it('splits a bar and keeps a small part visible', () => {
    const s = splitShares([{ value: 999 }, { value: 1 }, { value: 0 }])
    expect(total(s)).toBeCloseTo(1)
    expect(s[1]).toBeGreaterThanOrEqual(MIN_SHARE * 0.9)
    expect(s[2]).toBe(0)
  })
  it('gives a hidden part a width that says nothing about its value', () => {
    const a = splitShares([{ value: 10 }, { value: 1, hidden: true }])
    const b = splitShares([{ value: 10 }, { value: 500, hidden: true }])
    expect(a).toEqual(b)
    expect(a[1]).toBeCloseTo(HIDDEN_SHARE)
    expect(total(a)).toBeCloseTo(1)
  })
  it('scales bars from zero, ignoring hidden values', () => {
    const scale = barScale([{ value: 50, target: 80 }, { value: 900, hidden: true }], 100)
    expect(scale(50)).toBe(0.5)
    expect(scale(0)).toBe(0)
    expect(scale(null)).toBe(0)
  })
  it('fills a ring against the server total when there is one', () => {
    const marks = [{ state: 'done' }, { state: 'later' }]
    expect(ringFraction(marks)).toBe(0.5)
    expect(ringFraction(marks, 4)).toBe(0.25)
    expect(ringFraction([])).toBe(0)
  })
  it('packs overlapping intervals into rows', () => {
    expect(packLanes([{ from: 0, to: 10 }, { from: 5, to: 15 }, { from: 10, to: 20 }])).toEqual([0, 1, 0])
    expect(packLanes([])).toEqual([])
  })
  it('gives a label that runs back from the right its own row when it would cover its neighbour', () => {
    // The second is flipped to run leftwards, over the first, though its date is later.
    expect(packLanes([0.5, 0.95].map(railExtent))).toEqual([0, 1])
    expect(packLanes([0.1, 0.55].map(railExtent))).toEqual([0, 0])
  })
  it('drops a name to the next row when it would run into the one before, and keeps it inside', () => {
    const placed = placeNames([{ x: 230, text: 'Listing information' }, { x: 300, text: 'The property' }], 320)
    expect(placed.map((p) => p.row)).toEqual([0, 1])
    expect(placed[1]!.x).toBeLessThan(300)
  })
  it('groups in first-seen order', () => {
    expect(groupBy(['b1', 'a1', 'b2'], (s) => s[0]!)).toEqual([['b', ['b1', 'b2']], ['a', ['a1']]])
  })
  it('puts each step of a flow after what leads to it, and survives a loop', () => {
    const levels = flowLevels([{ id: 'a', to: ['b', 'c'] }, { id: 'b', to: ['c'] }, { id: 'c' }])
    expect([...levels.values()]).toEqual([0, 1, 2])
    expect(Math.max(...flowLevels([{ id: 'a', to: ['b'] }, { id: 'b', to: ['a'] }]).values())).toBeLessThan(2)
  })
  it('draws a full turn as an arc that still closes', () => {
    expect(arcPath(50, 50, 40, 0, 360)).toContain('A 40 40 0 1 1')
  })
})

describe('wrapWords', () => {
  it('breaks between words and leaves a long word whole', () => {
    expect(wrapWords('✕ Concessions and rent credits', 20)).toEqual(['✕ Concessions and', 'rent credits'])
    expect(wrapWords('✕ Revenue', 20)).toEqual(['✕ Revenue'])
    expect(wrapWords('Supercalifragilistic cost', 10)).toEqual(['Supercalifragilistic', 'cost'])
  })
})
