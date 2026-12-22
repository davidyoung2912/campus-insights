import { describe, expect, it } from 'vitest'
import { APPS } from './apps'
import { isLivePage } from './familyTasks'
import { landingPropertyRoute, MARKETING_SLUGS, MARKETING_TABS, money, type MarketingPage } from './leasingMarketing'

describe('the marketing manager pages', () => {
  const pages = Object.keys(MARKETING_SLUGS) as MarketingPage[]
  it('are all twelve real pages of their tab, and live', () => {
    expect(pages).toHaveLength(12)
    for (const p of pages) {
      const tab = APPS.leasing.tabs.find((t) => t.key === MARKETING_TABS[p])!
      expect(tab.pages.map((x) => x.key), p).toContain(MARKETING_SLUGS[p])
      expect(isLivePage('leasing', MARKETING_TABS[p], MARKETING_SLUGS[p]), p).toBe(true)
    }
  })
  it('keeps the campaign and title on the way to the lead form', () => {
    expect(landingPropertyRoute('p1', 'FALL-SEARCH', 'B')).toBe('/leasing/property?property=p1&c=FALL-SEARCH&v=B')
    expect(landingPropertyRoute('p1', 'X', null)).toBe('/leasing/property?property=p1&c=X')
    expect(money(1250.4)).toBe('$1,250')
  })
})
