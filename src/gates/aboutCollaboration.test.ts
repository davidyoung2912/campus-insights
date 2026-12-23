import { readFileSync, readdirSync } from 'node:fs'
import { describe, expect, it } from 'vitest'
import { COLLAB_PLANS } from '../features/about/domain/collaboration'
import { SITE_PAGES } from '../features/about/domain/content'
import { constituentPages } from '../features/about/constituent/domain/content'
import { LIVING_SITE_PAGES } from '../features/about/living/domain/content'
import { SUITE_PAGES } from '../features/about/suite/domain/content'
import { APP_IDS, PRODUCT_IDS } from '../shared/product/product'

describe('the Collaboration pages', () => {
  it('puts Collaboration in the top row, after Intelligence and DataScope', () => {
    for (const pages of [SITE_PAGES, SUITE_PAGES, LIVING_SITE_PAGES, ...APP_IDS.map((id) => constituentPages(id))]) {
      const at = pages.findIndex((p) => p.path === 'collaboration')
      // Campus Family has no DataScope page.
      expect(at).toBe(pages.some((p) => p.path === 'datascope') ? 3 : 2)
      expect(pages[at]?.group).toBeUndefined()
    }
  })
  it('gives every app a detailed page of its own', () => {
    for (const id of PRODUCT_IDS) {
      const plan = COLLAB_PLANS[id]
      expect(plan.themes.length, id).toBeGreaterThanOrEqual(3)
      expect(plan.themes.flatMap((t) => t.ways).length, id).toBeGreaterThanOrEqual(8)
      for (const w of plan.themes.flatMap((t) => t.ways)) expect(w.points.length, `${id}: ${w.title}`).toBeGreaterThanOrEqual(3)
      expect(plan.walkthroughs.length, id).toBeGreaterThanOrEqual(2)
      for (const [name, list] of Object.entries({ why: plan.why, principles: plan.principles, moments: plan.moments, links: plan.links, people: plan.people, safeguards: plan.safeguards, next: plan.next, faq: plan.faq })) expect(list.length, `${id} ${name}`).toBeGreaterThanOrEqual(3)
    }
    expect(new Set(PRODUCT_IDS.map((id) => COLLAB_PLANS[id].headline)).size).toBe(PRODUCT_IDS.length)
  })
  it('claims nothing built for the proposed apps', () => {
    for (const id of ['capital', 'projects', 'talent', 'marketplace', 'safety'] as const) {
      const plan = COLLAB_PLANS[id]
      expect([...plan.themes.flatMap((t) => t.ways), ...plan.next].every((w) => w.status === 'Proposed'), id).toBe(true)
    }
  })
  it('keeps to the wording we use and says Slack is simulated', () => {
    const dir = 'src/features/about/domain/collaboration/'
    const files = [...readdirSync(dir).map((f) => dir + f), 'src/features/about/suite/domain/collaboration.ts', 'src/features/about/suite/ui/SuiteCollaboration.tsx', 'src/features/about/ui/CollaborationViews.tsx']
    for (const f of files) {
      const words = readFileSync(f, 'utf8').replace(/\/\*[\s\S]*?\*\//g, '')
      expect(words, f).not.toMatch(/\bAI\b|language model|\bLLM\b|Claude|Campus Apartments|Entrata|Yardi|RealPage/)
      if (/Slack/.test(words)) expect(words, f).toMatch(/simulated/i)
    }
  })
})
