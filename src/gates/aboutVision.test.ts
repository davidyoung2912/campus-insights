import { describe, expect, it } from 'vitest'
import { SITE_PAGES } from '../features/about/domain/content'
import { constituentPages } from '../features/about/constituent/domain/content'
import { LIVING_SITE_PAGES } from '../features/about/living/domain/content'
import { SUITE_PAGES } from '../features/about/suite/domain/content'
import * as vision from '../features/about/suite/domain/vision'
import { APP_IDS } from '../shared/product/product'

const { VISION_APPS, VISION_APP_IDS, VISION_BETS, VISION_NOTICE, VISION_PATH } = vision

/** The last page of a site's main menu row (the technical pages sit apart). */
const lastMain = (pages: readonly { path: string; group?: string; summary: string }[]) => pages.filter((p) => !p.group).at(-1)!

describe('the North Star pages', () => {
  it('end the main menu of Campus One and the six working apps, and no proposed app', () => {
    expect([...VISION_APP_IDS].sort()).toEqual(['connect', 'crew', 'family', 'insights', 'leasing', 'living'])
    const sites = [SUITE_PAGES, SITE_PAGES, LIVING_SITE_PAGES, ...APP_IDS.filter(vision.isVisionApp).map((id) => constituentPages(id))]
    expect(sites).toHaveLength(7)
    for (const pages of sites) {
      expect(lastMain(pages).path).toBe(VISION_PATH)
      expect(lastMain(pages).summary).toContain(VISION_NOTICE)
    }
    for (const id of APP_IDS.filter((x) => !vision.isVisionApp(x))) expect(constituentPages(id).map((p) => p.path), id).not.toContain(VISION_PATH)
  })
  it('has ten bets, and every app idea belongs to one', () => {
    expect(Object.keys(VISION_BETS)).toHaveLength(10)
    for (const id of VISION_APP_IDS) for (const i of VISION_APPS[id].ideas) expect(Object.keys(VISION_BETS), id).toContain(i.bet)
  })
  it('never reads as built, and names no company, date range or wording we avoid', () => {
    const words = JSON.stringify(vision)
    expect(words).not.toMatch(/Partly built|Proposed"|"Working"|"Preview"|"Planned"/)
    expect(words).not.toMatch(/\bAI\b|language model|\bLLM\b|Claude|\bagents?\b|autonomous/i)
    expect(words).not.toMatch(/Entrata|Yardi|RealPage|Cardinal|Campus Apartments|\d+ ?(months|years)/i)
  })
  it('speaks to residents, families and partners without business language', () => {
    for (const id of ['leasing', 'living', 'family', 'connect'] as const) expect(JSON.stringify(VISION_APPS[id]), id).not.toMatch(/revenue|portfolio|occupancy|monetiz/i)
  })
})
