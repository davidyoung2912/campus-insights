import { readFileSync, readdirSync } from 'node:fs'
import { describe, expect, it } from 'vitest'
import { COLLAB_FUTURE, SUITE_COLLAB_FUTURE } from '../features/about/domain/future/collaboration'
import { SCOPE_FUTURE, SUITE_SCOPE_FUTURE } from '../features/about/domain/future/datascope'
import { SCOPE_PLANS, type ScopeAppId } from '../features/about/domain/datascope'
import { DEMOS, METHODS } from '../features/about/domain/datascope/showcase'
import { SITE_PAGES } from '../features/about/domain/content'
import { constituentPages } from '../features/about/constituent/domain/content'
import { LIVING_SITE_PAGES } from '../features/about/living/domain/content'
import { SUITE_PAGES } from '../features/about/suite/domain/content'
import { SUITE_SCOPE_STATS } from '../features/about/suite/domain/datascope'
import { METHOD_LABELS } from '../features/datascope/logic/method'
import { APP_IDS, PRODUCT_IDS } from '../shared/product/product'

const read = (f: string) => readFileSync(f, 'utf8')
const registry = read('server/CampusInsights.Api/Domain/DataScope/DataScopeRegistry.cs')
/** The staff datasets' names, as the server lists them. */
const staffNames = /Datasets =\s*\[([^\]]*)\]/.exec(registry)![1]!.split(',').map((v) => new RegExp(`DatasetDef ${v.trim()} = new\\(\\s*"\\w+", "([^"]+)"`).exec(registry)![1]!)

describe('the DataScope pages', () => {
  it('puts DataScope right after Intelligence on every About site but Campus Family', () => {
    for (const pages of [SITE_PAGES, SUITE_PAGES, LIVING_SITE_PAGES, ...APP_IDS.filter((id) => id !== 'family').map((id) => constituentPages(id))]) {
      expect(pages[2]?.path).toBe('datascope')
      expect(pages[2]?.group).toBeUndefined()
    }
    expect(constituentPages('family').some((p) => p.path === 'datascope')).toBe(false)
    expect(Object.keys(SCOPE_PLANS).sort()).toEqual(PRODUCT_IDS.filter((id) => id !== 'family').sort())
  })
  it('names the datasets and methods the product has', () => {
    expect(SCOPE_PLANS.insights.datasets.map((d) => d.name).sort()).toEqual([...staffNames].sort())
    expect(METHODS.length).toBe(Object.keys(METHOD_LABELS).length)
    // Staff datasets, and the five that only teams, vendors and partners have.
    expect(SUITE_SCOPE_STATS[0]!.value).toBe(String(staffNames.length + 5))
  })
  it('has a detailed page for every app, with real examples', () => {
    for (const [id, plan] of Object.entries(SCOPE_PLANS)) {
      expect(plan.themes.length, id).toBeGreaterThanOrEqual(3)
      for (const w of plan.themes.flatMap((t) => t.ways)) expect(w.points.length, `${id}: ${w.title}`).toBeGreaterThanOrEqual(3)
      expect(plan.walkthroughs.length, id).toBeGreaterThanOrEqual(2)
      for (const d of plan.demos) expect(DEMOS[d], `${id}: ${d}`).toBeDefined()
    }
  })
  it('claims nothing built for the proposed apps', () => {
    for (const id of ['capital', 'projects', 'talent', 'marketplace', 'safety'] as ScopeAppId[]) {
      expect(SCOPE_PLANS[id].themes.flatMap((t) => t.ways).every((w) => w.status === 'Proposed'), id).toBe(true)
      expect(SCOPE_PLANS[id].demos, id).toEqual([])
    }
  })
  it('gives each app design thoughts for both features', () => {
    for (const plan of [SUITE_COLLAB_FUTURE, SUITE_SCOPE_FUTURE, ...Object.values(COLLAB_FUTURE), ...Object.values(SCOPE_FUTURE)]) expect(plan.ideas.length).toBeGreaterThanOrEqual(3)
  })
  it('keeps to the wording we use', () => {
    const dirs = ['src/features/about/domain/datascope/', 'src/features/about/domain/future/']
    const files = [...dirs.flatMap((d) => readdirSync(d).map((f) => d + f)), 'src/features/about/suite/domain/datascope.ts', 'src/features/about/suite/ui/SuiteDataScope.tsx', 'src/features/about/ui/DataScopeViews.tsx', 'src/features/about/ui/FutureBands.tsx', 'src/shared/datascope/DataScopePromo.tsx']
    for (const f of files) {
      const words = read(f).replace(/\/\*[\s\S]*?\*\//g, '')
      expect(words, f).not.toMatch(/\bAI\b|language model|\bLLM\b|Claude|Campus Apartments|Entrata|Yardi|RealPage/)
      if (/Slack/.test(words)) expect(words, f).toMatch(/simulated/i)
    }
  })
})
