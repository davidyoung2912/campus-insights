import { readFileSync } from 'node:fs'
import { describe, expect, it } from 'vitest'
import { REVIEW_CARDS } from '../features/about/domain/latest'
import { SAMPLE_GROUPS } from '../features/about/domain/samples'
import { reviewGroups } from '../features/reviews/logic/reviewAreas'
import { JOURNEYS, JOURNEYS_NOTE } from '../features/about/suite/domain/journeys'
import { AUTOMATE, BENCH, LIVE_FORMS, LOOK_DEEPER, PLAN_AND_DECIDE, REVIEW_AREAS } from '../features/about/suite/domain/work'
import { SITE_PAGES } from '../features/about/domain/content'
import { SUITE_APPS, SUITE_FUTURE, SUITE_NEXT, SUITE_NAME, SUITE_PAGES, SUITE_SITE, SUITE_STORY } from '../features/about/suite/domain/content'
import { stillAhead } from '../features/about/suite/domain/stillAhead'
import { NEXT_PLANS } from '../features/about/constituent/domain/next'
import { CONCEPTS } from '../features/about/domain/next'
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
  it('shows under Still ahead every unbuilt item of each app’s What’s Next, and no built one', () => {
    for (const { id } of SUITE_APPS) {
      const listed = stillAhead(id).flatMap((g) => g.items)
      const plan = id === 'insights' ? CONCEPTS.flatMap((c) => c.capabilities) : NEXT_PLANS[id].horizons.flatMap((h) => h.items)
      expect(listed.length, id).toBeGreaterThan(0)
      expect(listed, id).toEqual(plan.filter((i) => i.status !== 'Built').map((i) => ({ title: i.title, status: i.status })))
    }
  })
  it('has Overview, Intelligence, DataScope, Collaboration, two middle pages, The Apps, One Platform, Ecosystem, What’s Next and the North Star, then the other Campus Insights technical pages unchanged', () => {
    const own = SUITE_PAGES.filter((p) => !p.group)
    expect(own.map((p) => p.label)).toEqual(['Overview', 'Intelligence', 'DataScope', 'Collaboration', 'Workbench', 'Reviews', 'Events', 'The Apps', 'One Platform', 'Ecosystem', "What's Next", 'North Star'])
    const tech = SUITE_PAGES.filter((p) => p.group === 'technical')
    expect(tech.map((p) => p.path)).toEqual(SITE_PAGES.filter((p) => p.group === 'technical').map((p) => p.path))
    for (const p of [...own, ...tech]) expect(p.href).toBeUndefined() // drawn inside the Campus One frame at /one/<path>, so /about is untouched
    expect(new Set(SUITE_PAGES.map((p) => p.path)).size).toBe(SUITE_PAGES.length)
    expect(SUITE_SITE.basePath).toBe('/one')
  })
  it('gives every app a Campus One page after its Overview, Intelligence, DataScope and Collaboration', () => {
    expect(Object.keys(SUITE_ROLES).sort()).toEqual([...PRODUCT_IDS].sort())
    const sets = [SITE_PAGES, LIVING_SITE_PAGES, ...APP_IDS.map((id) => constituentPages(id))]
    // Campus Family has no DataScope page, so its Campus One page comes one earlier.
    for (const pages of sets) { const at = pages.some((p) => p.path === 'datascope') ? 5 : 4; expect(pages[at]?.path).toBe(SUITE_ROLE_PATH); expect(pages[at]?.label).toBe('Campus One') }
    for (const r of Object.values(SUITE_ROLES)) { expect(r.gives.length).toBeGreaterThanOrEqual(3); expect(r.with.length).toBeGreaterThanOrEqual(2); expect(JSON.stringify(r)).not.toMatch(/\bAI\b|language model/) }
  })
  it('tells the expansion truthfully: every review listed under an area, and journeys that say what they do not do', () => {
    const catalog = readFileSync('server/CampusInsights.Api/Domain/ReviewCatalog.cs', 'utf8')
    const codes = [...catalog.matchAll(/new\("([a-z]+)", "[^"]+", "[^"]+", PermissionCodes\./g)].map((m) => m[1]!)
    expect(REVIEW_CARDS.map((c) => c.code).sort()).toEqual(codes.sort())
    expect(JSON.stringify(SUITE_ROLES.insights.proof)).toContain(codes.length + ' working reviews')
    for (const j of JOURNEYS) { expect(j.steps.length, j.id).toBeGreaterThanOrEqual(3); expect(j.limits.length, j.id).toBeGreaterThanOrEqual(1) }
    expect(REVIEW_AREAS.flatMap((a) => a.codes).sort()).toEqual(codes.slice().sort())
    expect(reviewGroups(REVIEW_CARDS.map((c) => ({ reviewCode: c.code, title: c.title, subtitle: c.see })), '').map((g) => [g.title, g.reviews.map((x) => x.reviewCode).sort()]))
      .toEqual(REVIEW_AREAS.map((a) => [a.title, [...a.codes].sort()]))
    for (const kind of LIVE_FORMS) expect(SAMPLE_GROUPS.flatMap((g) => g.samples.map((s) => s.kind as string)), kind).toContain(kind)
    const words = JSON.stringify([JOURNEYS, JOURNEYS_NOTE, BENCH, PLAN_AND_DECIDE, LOOK_DEEPER, AUTOMATE])
    expect(words).not.toMatch(/\bAI\b|language model|\bLLM\b|Entrata|Yardi|RealPage/)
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
