import { describe, expect, it } from 'vitest'
import { nextVisit, sinceGroups, sinceLine } from './sinceModel'

describe('since your last visit', () => {
  it('leaves out empty groups and keeps wins separate', () => {
    const groups = sinceGroups({ sinceUtc: '2026-12-01T00:00:00Z', nowYours: [], moved: [{ title: 'Pace fell' }], decided: [], wins: [{ title: 'Won' }] })
    expect(groups.map((g) => g.key)).toEqual(['moved'])
  })
})

describe('the short line', () => {
  it('counts each group and says nothing when there is nothing', () => {
    const none = { sinceUtc: '2026-12-01T00:00:00Z', nowYours: [], moved: [], decided: [], wins: [] }
    expect(sinceLine(none)).toBeNull()
    expect(sinceLine({ ...none, nowYours: [{ title: 'a' }, { title: 'b' }], moved: [{ title: 'c' }] })).toBe('2 now yours, 1 new exception')
  })
})

describe('visits', () => {
  it('starts a new visit after half an hour, and keeps the old start within it', () => {
    expect(nextVisit(null, '2026-12-01T10:00:00Z')).toEqual({ seen: '2026-12-01T10:00:00Z' })
    const later = nextVisit(JSON.stringify({ seen: '2026-12-01T10:00:00Z' }), '2026-12-01T12:00:00Z')
    expect(later.since).toBe('2026-12-01T10:00:00Z')
    expect(nextVisit(JSON.stringify(later), '2026-12-01T12:05:00Z').since).toBe('2026-12-01T10:00:00Z')
    expect(nextVisit('not json', '2026-12-01T12:00:00Z')).toEqual({ seen: '2026-12-01T12:00:00Z' })
  })
})

