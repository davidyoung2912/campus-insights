import { describe, expect, it } from 'vitest'
import { SITE_PAGES } from '../features/about/domain/content'
import { SUITE_APPS, SUITE_FUTURE, SUITE_NEXT, SUITE_NAME, SUITE_PAGES, SUITE_SITE, SUITE_STORY } from '../features/about/suite/domain/content'
import { LAUNCHER_CARDS } from '../features/launcher/domain/launcher'
import { LIVING_SITE_PAGES } from '../features/about/living/domain/content'
import { constituentPages } from '../features/about/constituent/domain/content'
import { SUITE_ROLES, SUITE_ROLE_PATH } from '../features/about/suite/domain/role'
import { APP_IDS, CHOOSE_ORDER, PRODUCT_IDS, isSuitePath, productForPath, themeProductForPath } from '../shared/product/product'

describe('the Campus One About site', () => {
  it('lists every app in the order the choose-your-app page shows them', () => {
    expect(SUITE_APPS.map((a) => a.id)).toEqual(LAUNCHER_CARDS.map((c) => c.id))
    expect([...CHOOSE_ORDER].sort()).toEqual([...PRODUCT_IDS].sort())
  })
  it('has Overview, Intelligence, two middle pages, What’s Next and the North Star, then the other Campus Insights technical pages unchanged', () => {
    const own = SUITE_PAGES.filter((p) => !p.group)
    expect(own.map((p) => p.label)).toEqual(['Overview', 'Intelligence', 'The Apps', 'One Platform', "What's Next", 'North Star'])
    const tech = SUITE_PAGES.filter((p) => p.group === 'technical')
    expect(tech.map((p) => p.path)).toEqual(SITE_PAGES.filter((p) => p.group === 'technical').map((p) => p.path))
    for (const p of [...own, ...tech]) expect(p.href).toBeUndefined() // drawn inside the Campus One frame at /one/<path>, so /about is untouched
    expect(new Set(SUITE_PAGES.map((p) => p.path)).size).toBe(SUITE_PAGES.length)
    expect(SUITE_SITE.basePath).toBe('/one')
  })
  it('gives every app a Campus One page after its Overview and Intelligence', () => {
    expect(Object.keys(SUITE_ROLES).sort()).toEqual([...PRODUCT_IDS].sort())
    const sets = [SITE_PAGES, LIVING_SITE_PAGES, ...APP_IDS.map((id) => constituentPages(id))]
    for (const pages of sets) { expect(pages[2]?.path).toBe(SUITE_ROLE_PATH); expect(pages[2]?.label).toBe('Campus One') }
    for (const r of Object.values(SUITE_ROLES)) { expect(r.gives.length).toBeGreaterThanOrEqual(3); expect(r.with.length).toBeGreaterThanOrEqual(2); expect(JSON.stringify(r)).not.toMatch(/\bAI\b|language model/) }
  })
  it('wears the Campus Living colours without becoming Campus Living', () => {
    expect(isSuitePath('/one')).toBe(true)
    expect(isSuitePath('/oneness')).toBe(false)
    expect(themeProductForPath('/one/apps')).toBe('living')
    expect(productForPath('/one/apps')).toBe('insights')
    expect(themeProductForPath('/about')).toBe('insights')
  })
  it('labels the roadmap and keeps to the wording we use', () => {
    for (const c of SUITE_FUTURE) expect(c.status).toBe('Proposed')
    expect(SUITE_NEXT.length).toBeGreaterThanOrEqual(6)
    expect(SUITE_NEXT.filter((c) => c.status === 'Built')).toEqual([])
    expect(SUITE_STORY.length).toBe(7)
    const words = JSON.stringify([SUITE_APPS, SUITE_NEXT, SUITE_FUTURE, SUITE_STORY, SUITE_NAME])
    expect(words).not.toMatch(/\bAI\b|language model|\bLLM\b/)
  })
})
