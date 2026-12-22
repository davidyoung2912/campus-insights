import { describe, expect, it } from 'vitest'
import { LIVE_PAGES } from './familyTasks'
import { DESK_SLUGS, DESK_TABS, deskRoute, filterLeads, measureText, queueOf } from './leasingDesk'
import { LEASING_PERSONA_TABS } from './leasingPersonas'

const keys = Object.keys(DESK_SLUGS) as (keyof typeof DESK_SLUGS)[]

describe('the leasing consultant pages', () => {
  it('each have a slug the menu has, on its own tab, and each draws', () => {
    const menu = LEASING_PERSONA_TABS.filter((t) => ['leads', 'followup', 'desk', 'quality'].includes(t.key)).flatMap((t) => t.pages.map((p) => `leasing/${t.key}/${p.key}`))
    const slugs = keys.map((k) => `leasing/${DESK_TABS[k]}/${DESK_SLUGS[k]}`)
    expect(slugs.sort()).toEqual(menu.sort())
    for (const s of slugs) expect(LIVE_PAGES.has(s), s).toBe(true)
  })
  it('link to the first page of a tab by the tab address', () => {
    for (const k of keys) {
      const tab = LEASING_PERSONA_TABS.find((t) => t.key === DESK_TABS[k])!
      const first = tab.pages[0]!.key === DESK_SLUGS[k]
      expect(deskRoute(k)).toBe(first ? `/leasing/${tab.key}` : `/leasing/${tab.key}/${DESK_SLUGS[k]}`)
    }
  })
  it('filter and order leads without deciding anything about them', () => {
    const leads = [
      { id: 1, mine: true, owner: 'A', queueRank: 2, firstAtUtc: '2026-12-02' },
      { id: 2, mine: false, owner: null, queueRank: null, firstAtUtc: '2026-12-01' },
      { id: 3, mine: false, owner: null, queueRank: 1, firstAtUtc: '2026-12-03' },
    ]
    expect(filterLeads(leads, 'mine').map((l) => l.id)).toEqual([1])
    expect(filterLeads(leads, 'unowned').map((l) => l.id)).toEqual([2, 3])
    expect(queueOf(leads).map((l) => l.id)).toEqual([3, 1])
  })
  it('never show a ratio that has no value as zero', () => {
    expect(measureText({ value: null, numerator: 0, denominator: 0 })).toBe('Not available')
    expect(measureText({ value: 50, numerator: 1, denominator: 2 })).toBe('50% (1 of 2)')
  })
})
