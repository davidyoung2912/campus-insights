import { readFileSync, readdirSync } from 'node:fs'
import { describe, expect, it } from 'vitest'
import { APP_PLANS } from '../features/about/domain/agents'
import { REACHES } from '../features/about/domain/agents/types'
import { SITE_PAGES } from '../features/about/domain/content'
import { constituentPages } from '../features/about/constituent/domain/content'
import { LIVING_SITE_PAGES } from '../features/about/living/domain/content'
import { SUITE_PAGES } from '../features/about/suite/domain/content'
import { APP_IDS, PRODUCT_IDS } from '../shared/product/product'

describe('the Intelligence pages', () => {
  it('puts Intelligence right after the Overview on every About site', () => {
    for (const pages of [SITE_PAGES, SUITE_PAGES, LIVING_SITE_PAGES, ...APP_IDS.map((id) => constituentPages(id))]) {
      expect(pages[1]?.path).toBe('intelligence')
      expect(pages[1]?.group).toBeUndefined()
    }
  })
  it('gives every app a full plan with distinct, bounded agents', () => {
    for (const id of PRODUCT_IDS) {
      const plan = APP_PLANS[id]
      expect(plan.agents.length, id).toBeGreaterThanOrEqual(4)
      expect(new Set(plan.agents.map((a) => a.key)).size, id).toBe(plan.agents.length)
      for (const list of [plan.why, plan.tailored, plan.moments, plan.connects, plan.never, plan.rollout, plan.measures, plan.faq]) expect(list.length, id).toBeGreaterThan(0)
      for (const a of plan.agents) {
        expect(REACHES).toContain(a.reach)
        expect(a.never.length, a.name).toBeGreaterThan(10)
        expect(a.does.length, a.name).toBeGreaterThanOrEqual(3)
        // Nothing here is finished, and a foundation is claimed only where it is described.
        expect(a.status, a.name).not.toBe('Built')
        if (a.status === 'Partly built') expect(a.today.length, a.name).toBeGreaterThan(20)
      }
    }
  })
  it('claims no foundation for the proposed apps and keeps to the wording we use', () => {
    for (const id of ['capital', 'projects', 'talent', 'marketplace', 'safety'] as const) expect(APP_PLANS[id].agents.every((a) => a.status === 'Proposed'), id).toBe(true)
    const dir = 'src/features/about/domain/agents/'
    const files = [...readdirSync(dir).map((f) => dir + f), 'src/features/about/suite/domain/intelligence.ts', 'src/features/about/suite/ui/SuiteIntelligence.tsx', 'src/features/about/ui/AgentViews.tsx']
    for (const f of files) expect(readFileSync(f, 'utf8').replace(/\/\*[\s\S]*?\*\//g, ''), f).not.toMatch(/\bAI\b|language model|\bLLM\b|Campus Apartments|Claude/i)
  })
})
