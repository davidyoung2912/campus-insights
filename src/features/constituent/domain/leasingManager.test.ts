import { describe, expect, it } from 'vitest'
import { APPS } from './apps'
import { MANAGER_SLUGS, MANAGER_TABS, managerRoute, type ManagerPage } from './leasingManager'
import { isLivePage } from './familyTasks'

describe('the leasing manager pages', () => {
  const pages = Object.keys(MANAGER_SLUGS) as ManagerPage[]
  it('are all twelve real pages of their tab, and live', () => {
    expect(pages).toHaveLength(12)
    for (const p of pages) {
      const tab = APPS.leasing.tabs.find((t) => t.key === MANAGER_TABS[p])!
      expect(tab.pages.map((x) => x.key), p).toContain(MANAGER_SLUGS[p])
      expect(isLivePage('leasing', MANAGER_TABS[p], MANAGER_SLUGS[p]), p).toBe(true)
    }
  })
  it('address the first page of a tab by the tab alone', () => {
    expect(managerRoute('funnel')).toBe('/leasing/funnel')
    expect(managerRoute('peers', 'a b')).toBe('/leasing/offers/property-and-peer-cohort-benchmarking?property=a%20b')
    expect(managerRoute('nonsense')).toBe('/leasing/funnel')
  })
})
