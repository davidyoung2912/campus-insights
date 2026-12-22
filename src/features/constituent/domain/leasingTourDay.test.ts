import { describe, expect, it } from 'vitest'
import { LIVE_PAGES } from './familyTasks'
import { LEASING_PERSONA_TABS } from './leasingPersonas'
import { TOUR_DAY_SLUGS, TOUR_DAY_TABS, tourDayRoute, type TourDayPage } from './leasingTourDay'

const keys = Object.keys(TOUR_DAY_SLUGS) as TourDayPage[]

describe('the tour coordinator pages', () => {
  it('each have a slug the menu has, on its own tab, and each draws', () => {
    const menu = LEASING_PERSONA_TABS.filter((t) => ['today', 'access', 'outcomes', 'closeout'].includes(t.key)).flatMap((t) => t.pages.map((p) => `leasing/${t.key}/${p.key}`))
    const slugs = keys.map((k) => `leasing/${TOUR_DAY_TABS[k]}/${TOUR_DAY_SLUGS[k]}`)
    expect(slugs.sort()).toEqual(menu.sort())
    for (const s of slugs) expect(LIVE_PAGES.has(s), s).toBe(true)
  })
  it('link to the first page of a tab by the tab address, keeping the date', () => {
    for (const k of keys) {
      const tab = LEASING_PERSONA_TABS.find((t) => t.key === TOUR_DAY_TABS[k])!
      const first = tab.pages[0]!.key === TOUR_DAY_SLUGS[k]
      expect(tourDayRoute(k)).toBe(first ? `/leasing/${tab.key}` : `/leasing/${tab.key}/${TOUR_DAY_SLUGS[k]}`)
    }
    expect(tourDayRoute('closeout', '2026-12-21')).toBe('/leasing/closeout/tour-operations-closeout?date=2026-12-21')
  })
})
