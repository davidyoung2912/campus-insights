import { describe, expect, it } from 'vitest'
import { addDays, covers, dateAxis, dayNumber, monthGrid, partialGrid, weekStart, PARTIAL_WEEKS } from './dates'

describe('dates', () => {
  it('reads dates only', () => {
    expect(dayNumber('1970-01-02')).toBe(1)
    expect(dayNumber('2026-02-30')).toBeNull()
    expect(dayNumber('soon')).toBeNull()
    expect(addDays('2026-12-31', 1)).toBe('2027-01-01')
  })
  it('places dates on an axis, clamped, with one date in the middle', () => {
    const axis = dateAxis(['2026-12-01', '2026-12-11', undefined])!
    expect(axis.at('2026-12-06')).toBe(0.5)
    expect(axis.at('2027-01-01')).toBe(1)
    expect(axis.at(undefined)).toBeNull()
    expect(dateAxis(['2026-12-01'])!.at('2026-12-01')).toBe(0.5)
    expect(dateAxis([])).toBeNull()
  })
  it('starts weeks on Monday', () => {
    expect(weekStart('2026-12-22')).toBe('2026-12-21')
    expect(weekStart('2026-12-27')).toBe('2026-12-21')
    expect(weekStart('2026-12-21')).toBe('2026-12-21')
  })
  it('covers a month in whole weeks', () => {
    const grid = monthGrid('2026-12-22')
    expect(grid[0]![0]).toBe('2026-11-30')
    expect(grid.at(-1)![6]).toBe('2027-01-03')
    expect(grid.every((w) => w.length === 7)).toBe(true)
  })
  it('shows the weeks around today', () => {
    const grid = partialGrid('2026-12-22')
    expect(grid).toHaveLength(PARTIAL_WEEKS)
    expect(grid[1]).toContain('2026-12-22')
  })
  it('knows which days a span covers', () => {
    expect(covers({ date: '2026-12-01', end: '2026-12-03' }, '2026-12-02')).toBe(true)
    expect(covers({ date: '2026-12-01' }, '2026-12-02')).toBe(false)
    expect(covers({}, '2026-12-02')).toBe(false)
  })
})
