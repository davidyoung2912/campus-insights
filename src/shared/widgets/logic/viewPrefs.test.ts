import { describe, expect, it } from 'vitest'
import { filterCapabilities } from './viewFilters'
import { hasViewPrefs, MAX_VIEWS, readViewPrefs, viewKey, VIEWS_KEY, withoutViewPrefs, withViewPrefs } from './viewPrefs'

const series = [{ id: 's', name: 'S', unit: 'COUNT', points: Array.from({ length: 9 }, (_, i) => ({ x: `c${i}`, label: `C${i}`, y: i + 1 })) }]
const caps = filterCapabilities('BAR', series)
const known = { seriesIds: ['s'], views: [] as never[] }

describe('view prefs', () => {
  it('builds a safe key', () => expect(viewKey('/me/Kpi s', 'Repair cost by system')).toBe('/me/Kpis#repair-cost-by-system'))
  it('saves and reads non-default filters only', () => {
    const p = withViewPrefs({ other: 1 }, 'a#b', { order: 'desc', top: 5 })
    expect(p.other).toBe(1)
    expect(readViewPrefs(p, 'a#b', caps, known)).toEqual({ order: 'desc', top: 5 })
    expect(hasViewPrefs(withViewPrefs(p, 'a#b', {}), 'a#b')).toBe(false)
    expect(VIEWS_KEY in withViewPrefs(p, 'a#b', null)).toBe(false)
  })
  it('drops saved choices that no longer apply', () => {
    const p = withViewPrefs({}, 'a#b', { top: 5 })
    expect(readViewPrefs(p, 'a#b', filterCapabilities('BAR', series.map((s) => ({ ...s, points: s.points.slice(0, 3) }))), known)).toBeUndefined()
  })
  it('ignores malformed stored data', () => {
    expect(readViewPrefs({ [VIEWS_KEY]: 'x' }, 'a', caps, known)).toBeUndefined()
    expect(readViewPrefs({ [VIEWS_KEY]: { a: [1] } }, 'a', caps, known)).toBeUndefined()
  })
  it('keeps the newest charts when over the limit', () => {
    let p: Record<string, unknown> = {}
    for (let i = 0; i < MAX_VIEWS + 5; i++) p = withViewPrefs(p, `k${i}`, { top: 5 })
    expect(Object.keys(p[VIEWS_KEY] as object)).toHaveLength(MAX_VIEWS)
    expect(hasViewPrefs(p, 'k0')).toBe(false)
    expect(hasViewPrefs(p, `k${MAX_VIEWS + 4}`)).toBe(true)
  })
  it('resets all', () => expect(withoutViewPrefs({ a: 1, [VIEWS_KEY]: {} })).toEqual({ a: 1 }))
})
