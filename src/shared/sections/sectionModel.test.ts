import { describe, expect, it } from 'vitest'
import { SECTION_PLANS } from './sectionPlans'
import { isCustomised, pageKey, sectionAnchor, sectionFromHash, arrange, groupSections, revealScroll, isDefaultOrder, moveSection, readSectionPrefs, setAllCollapsed, toggleCollapsed, withSectionPrefs, worthSections, SECTIONS_KEY, MAX_PAGES } from './sectionModel'

const plan = SECTION_PLANS.FINANCE!

describe('groupSections', () => {
  it('sorts widgets into the plan, keeping the server order inside each section', () => {
    const s = groupSections(plan, ['finance-kpis', 'finance-trend', 'noi-bridge', 'property-noi', 'receivables-aging'])
    expect(s.map((x) => [x.id, x.keys])).toEqual([['overview', ['finance-kpis', 'finance-trend']], ['variance', ['noi-bridge']], ['properties', ['property-noi']], ['receivables', ['receivables-aging']]])
  })
  it('puts an unlisted headline strip first and any other unknown widget in More', () => {
    const s = groupSections(plan, ['new-kpis', 'noi-bridge', 'something-new'])
    expect(s[0]).toMatchObject({ id: 'overview', keys: ['new-kpis'] })
    expect(s.at(-1)).toMatchObject({ id: 'more', keys: ['something-new'] })
  })
  it('keeps an empty section only when an extra block is supplied for it', () => {
    expect(groupSections(plan, ['noi-bridge']).map((x) => x.id)).toEqual(['variance'])
    expect(groupSections(plan, ['noi-bridge'], ['scenarios']).map((x) => x.id)).toEqual(['variance', 'scenarios'])
  })
  it('does not section a short page', () => {
    expect(worthSections(groupSections(plan, ['finance-kpis', 'noi-bridge']))).toBe(false)
    expect(worthSections(groupSections(plan, ['finance-kpis', 'finance-basis', 'noi-bridge', 'property-noi'], ['scenarios']))).toBe(true)
  })
  it('names each widget key in at most one section of a plan', () => {
    for (const [code, p] of Object.entries(SECTION_PLANS)) {
      const keys = p.flatMap((s) => s.keys)
      expect(new Set(keys).size, code).toBe(keys.length)
      expect(new Set(p.map((s) => s.id)).size, code).toBe(p.length)
    }
  })
})

describe('order and collapse', () => {
  const ids = ['a', 'b', 'c', 'd']
  it('places saved ids first, ignores stale ones and appends new ones', () => {
    expect(arrange(ids, ['c', 'x', 'a', 'c'])).toEqual(['c', 'a', 'b', 'd'])
    expect(arrange(ids, [])).toEqual(ids)
  })
  it('moves a section a step and stops at the ends', () => {
    expect(moveSection(ids, [], 'b', -1)).toEqual(['b', 'a', 'c', 'd'])
    expect(moveSection(ids, [], 'a', -1)).toEqual(ids)
    expect(moveSection(ids, ['b', 'a', 'c', 'd'], 'd', 1)).toEqual(['b', 'a', 'c', 'd'])
    expect(isDefaultOrder(ids, ['b', 'a'])).toBe(false)
    expect(isDefaultOrder(ids, ['a', 'b'])).toBe(true)
  })
  it('toggles and sets all', () => {
    expect(toggleCollapsed(['a'], 'b')).toEqual(['a', 'b'])
    expect(toggleCollapsed(['a', 'b'], 'a')).toEqual(['b'])
    expect(setAllCollapsed(ids, true)).toEqual(ids)
    expect(setAllCollapsed(ids, false)).toEqual([])
  })
})

describe('preferences', () => {
  it('reads defensively', () => {
    expect(readSectionPrefs(undefined, 'finance')).toEqual({ order: [], collapsed: [] })
    expect(readSectionPrefs({ [SECTIONS_KEY]: 'x' }, 'finance')).toEqual({ order: [], collapsed: [] })
    expect(readSectionPrefs({ [SECTIONS_KEY]: { finance: { order: ['a', 1], collapsed: 'no' } } }, 'finance')).toEqual({ order: ['a'], collapsed: [] })
  })
  it('replaces one page and returns every other preference unchanged', () => {
    const before = { 'tools.pinned': ['x'], [SECTIONS_KEY]: { leasing: { order: ['a'], collapsed: [] } } }
    const after = withSectionPrefs(before, 'finance', { order: ['b', 'a'], collapsed: ['a'] })
    expect(after['tools.pinned']).toEqual(['x'])
    expect(after[SECTIONS_KEY]).toEqual({ leasing: { order: ['a'], collapsed: [] }, finance: { order: ['b', 'a'], collapsed: ['a'] } })
    expect(before[SECTIONS_KEY]).toEqual({ leasing: { order: ['a'], collapsed: [] } })
  })
  it('forgets a page whose choices are all back to the default, and caps the pages kept', () => {
    const one = withSectionPrefs({}, 'finance', { order: ['a'], collapsed: [] })
    expect(withSectionPrefs(one, 'finance', { order: [], collapsed: [] })[SECTIONS_KEY]).toEqual({})
    let p: Record<string, unknown> = {}
    for (let i = 0; i < MAX_PAGES + 5; i++) p = withSectionPrefs(p, 'p' + i, { order: [], collapsed: ['a'] })
    expect(Object.keys(p[SECTIONS_KEY] as object)).toHaveLength(MAX_PAGES)
    expect(Object.keys(p[SECTIONS_KEY] as object)).toContain('p' + (MAX_PAGES + 4))
  })
})

describe('links and scope', () => {
  it('keys a page by scope and names each section\'s anchor', () => {
    expect(pageKey('property')).toBe('property')
    expect(pageKey('property', 'abc')).toBe('property@abc')
    expect(sectionAnchor('finance', 'variance')).toBe('sect-finance-variance')
  })
  it('reads a section from a link fragment only when it is this page\'s', () => {
    const ids = ['overview', 'variance']
    expect(sectionFromHash('#sect-finance-variance', 'finance', ids)).toBe('variance')
    expect(sectionFromHash('#sect-finance-nope', 'finance', ids)).toBeUndefined()
    expect(sectionFromHash('#sect-leasing-variance', 'finance', ids)).toBeUndefined()
    expect(sectionFromHash('', 'finance', ids)).toBeUndefined()
  })
  it('says when anything has been changed', () => {
    expect(isCustomised({ order: [], collapsed: [] })).toBe(false)
    expect(isCustomised({ order: [], collapsed: ['a'] })).toBe(true)
  })
})

describe('revealScroll', () => {
  it('scrolls only as far as the opened section needs, keeping its heading below the bar', () => {
    expect(revealScroll({ top: 200, bottom: 500 }, 100, 600)).toBe(0)
    expect(revealScroll({ top: 500, bottom: 700 }, 100, 600)).toBe(100)
    expect(revealScroll({ top: 500, bottom: 1400 }, 100, 600)).toBe(400)
  })
})
