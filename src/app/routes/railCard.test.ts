import { describe, expect, it } from 'vitest'
import { formatDate } from '../../shared/widgets/logic/format'
import { EMPTY_RAIL, MAX_RAIL_PINS, RAIL_ROWS, RECENT_KEPT, parseRailMemory, railRows, railScopeLine, railStorageKey, toggleRailPin, withRailVisit, type RailMemory } from './railCard'

const page = (key: string) => ({ key, title: key.toUpperCase(), path: `/${key}` })
const visit = (...keys: string[]): RailMemory => keys.reduce((m, k) => withRailVisit(m, page(k)), EMPTY_RAIL)
const all = new Set('abcdefghij'.split(''))

describe('rail card memory', () => {
  it('lists recent pages newest first without the current one', () => {
    expect(railRows(visit('a', 'b', 'c'), 'c', all).map((r) => r.key)).toEqual(['b', 'a'])
  })

  it('keeps one entry a page and returns the same object when nothing changes', () => {
    const memory = visit('a', 'b', 'a')
    expect(memory.recent.map((r) => r.key)).toEqual(['a', 'b'])
    expect(withRailVisit(memory, page('a'))).toBe(memory)
  })

  it('caps what is kept, shown and pinned', () => {
    let memory = visit(...'abcdefghij'.split(''))
    expect(memory.recent).toHaveLength(RECENT_KEPT)
    for (const k of 'abcd') memory = toggleRailPin(memory, page(k))
    expect(memory.pins).toHaveLength(MAX_RAIL_PINS)
    expect(railRows(memory, 'j', all)).toHaveLength(RAIL_ROWS)
  })

  it('puts pins first and unpins', () => {
    const pinned = toggleRailPin(visit('a', 'b', 'c'), page('a'))
    expect(railRows(pinned, 'c', all).map((r) => [r.key, r.pinned])).toEqual([['a', true], ['b', false]])
    expect(toggleRailPin(pinned, page('a')).pins).toEqual([])
  })

  it('shows only pages the person can open', () => {
    expect(railRows(toggleRailPin(visit('a', 'b'), page('a')), null, new Set(['b'])).map((r) => r.key)).toEqual(['b'])
  })

  it('tolerates anything stored and drops links that leave the app', () => {
    for (const raw of [null, 'x', '7', 'null', '{"pins":3}']) expect(parseRailMemory(raw)).toEqual(EMPTY_RAIL)
    const raw = JSON.stringify({ pins: [{ key: 'a', title: 'A', path: '//example.com' }], recent: [page('b'), page('b'), { key: 'c' }] })
    expect(parseRailMemory(raw)).toEqual({ pins: [], recent: [page('b')] })
  })

  it('is kept for each person and persona', () => {
    expect(railStorageKey('u1', 'a')).not.toBe(railStorageKey('u1', 'b'))
  })
})

describe('rail card scope line', () => {
  it('joins the as-of date and the scope, or shows the one that is known', () => {
    expect(railScopeLine('2026-12-23', 'Northeast')).toBe(`As of ${formatDate('2026-12-23')} · Northeast`)
    expect(railScopeLine(undefined, 'Northeast')).toBe('Northeast')
    expect(railScopeLine('2026-12-23', undefined)).toBe(`As of ${formatDate('2026-12-23')}`)
    expect(railScopeLine(undefined, undefined)).toBeNull()
  })
})
