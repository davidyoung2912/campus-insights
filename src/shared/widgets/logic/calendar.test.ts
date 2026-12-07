import { describe, expect, it } from 'vitest'
import { calendar, isDailyAxis } from './calendar'

const days = (n: number, from = '2026-03-02') => Array.from({ length: n }, (_, i) => new Date(Date.parse(from) + i * 86400000).toISOString().slice(0, 10))
const mk = (xs: string[], f: (i: number) => number | null) => ({ id: 'a', name: 'Tours', unit: 'COUNT', points: xs.map((x, i) => ({ x, y: f(i) })) })

describe('calendar', () => {
  it('lays days out Monday to Sunday in week columns', () => {
    const c = calendar(mk(days(21), (i) => i))
    expect(c?.weeks).toBe(3)
    expect(c?.cells[0]).toMatchObject({ date: '2026-03-02', col: 0, row: 0 })
    expect(c?.cells[6]).toMatchObject({ col: 0, row: 6 })
    expect(c?.cells[7]).toMatchObject({ col: 1, row: 0 })
  })
  it('starts the first column on the Monday of the first date', () => {
    const c = calendar(mk(days(20, '2026-03-04'), (i) => i)) // a Wednesday
    expect(c?.cells[0]).toMatchObject({ col: 0, row: 2 })
  })
  it('grades levels from 1 (lowest) to 4 (highest) and leaves a missing day empty', () => {
    const c = calendar(mk(days(14), (i) => (i === 3 ? null : i)))
    expect(c?.cells[0].level).toBe(1)
    expect(c?.cells[13].level).toBe(4)
    expect(c?.cells[3]).toMatchObject({ value: null, level: null })
    expect(c?.cells[3].text).toContain('no value')
  })
  it('labels each month once at its first column', () => {
    const c = calendar(mk(days(60, '2026-03-20'), (i) => i))
    expect(c?.months.map((m) => m.label)).toEqual(['Mar', 'Apr', 'May'])
  })
  it('recognises a daily axis and refuses short, monthly or oversized data', () => {
    expect(isDailyAxis([mk(days(20), () => 1)])).toBe(true)
    expect(isDailyAxis([mk(['2026-01', '2026-02'], () => 1)])).toBe(false)
    expect(calendar(mk(days(5), () => 1))).toBeNull()
    expect(calendar(mk(days(14), () => null))).toBeNull()
    expect(calendar(mk([...days(14), '2028-01-01'], () => 1))).toBeNull()
  })
})
