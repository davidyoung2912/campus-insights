import { execFileSync } from 'node:child_process'
import { readFileSync, readdirSync } from 'node:fs'
import { describe, expect, it } from 'vitest'
import { SITE_PAGES } from '../features/about/domain/content'
import { ABOUT_DRAWERS, appDrawers } from '../features/about/domain/workbench'
import { DRAWERS } from '../features/workbench/domain/sample'
import { TOOL_PLANS } from '../features/about/domain/tools'
import { TOOL_CATALOGUES } from '../features/about/domain/tools/catalogue.gen'
import { constituentPages } from '../features/about/constituent/domain/content'
import { LIVING_SITE_PAGES } from '../features/about/living/domain/content'
import { SUITE_PAGES } from '../features/about/suite/domain/content'
import { SUITE_TOOLS_DIRECTIONS } from '../features/about/suite/domain/tools'
import { APP_IDS, EXTENSION_IDS, PRODUCT_IDS } from '../shared/product/product'

const DIRECTIONS = ['action', 'context', 'helper', 'interaction', 'mycroft', 'navigation']

describe('the Tools pages', () => {
  it('lists the tools the code has', () => {
    expect(() => execFileSync('node', ['scripts/gen-about-tools.mjs', '--check'], { stdio: 'pipe' })).not.toThrow()
  })
  it('puts the Workbench, which holds Tools, right of Collaboration', () => {
    for (const pages of [SITE_PAGES, SUITE_PAGES, LIVING_SITE_PAGES, ...APP_IDS.map((id) => constituentPages(id))]) {
      const at = pages.findIndex((p) => p.path === 'collaboration')
      expect(pages[at + 1]?.path).toBe('workbench')
      expect(pages.filter((p) => p.path === 'tools' || p.path === 'workbench')).toHaveLength(1)
    }
  })
  it('describes every Workbench drawer, and calls one built in part only if it exists', () => {
    for (const d of DRAWERS) expect(ABOUT_DRAWERS.find((a) => a.id === d.id), d.id).toMatchObject({ name: d.name, group: d.group, question: d.question, status: 'Partly built' })
    const built = new Set<string>(DRAWERS.map((d) => d.id))
    for (const a of ABOUT_DRAWERS.filter((x) => !built.has(x.id))) expect(a.status, a.id).toBe('Proposed')
  })
  it('calls every drawer Proposed in the apps that have no Workbench', () => {
    expect(appDrawers.map((d) => d.id)).toEqual(ABOUT_DRAWERS.map((d) => d.id))
    for (const d of appDrawers) expect(d.status, d.id).toBe('Proposed')
  })
  it('gives every app a detailed page of its own', () => {
    for (const id of PRODUCT_IDS) {
      const plan = TOOL_PLANS[id]
      const ways = plan.themes.flatMap((t) => t.ways)
      expect(plan.themes.length, id).toBeGreaterThanOrEqual(3)
      expect(ways.length, id).toBeGreaterThanOrEqual(8)
      for (const w of [...ways, ...plan.directions.flatMap((t) => t.ways)]) expect(w.points.length, `${id}: ${w.title}`).toBeGreaterThanOrEqual(3)
      for (const [name, list] of Object.entries({ why: plan.why, principles: plan.principles, moments: plan.moments, drawer: plan.drawer, walkthroughs: plan.walkthroughs, kits: plan.kits, safeguards: plan.safeguards, next: plan.next, faq: plan.faq })) expect(list.length, `${id} ${name}`).toBeGreaterThanOrEqual(3)
    }
    expect(new Set(PRODUCT_IDS.map((id) => TOOL_PLANS[id].headline)).size).toBe(PRODUCT_IDS.length)
  })
  it('covers all six directions and calls none of them built', () => {
    for (const directions of [SUITE_TOOLS_DIRECTIONS, ...PRODUCT_IDS.map((id) => TOOL_PLANS[id].directions)]) {
      expect(directions.map((d) => d.id).sort()).toEqual(DIRECTIONS)
      expect(directions.flatMap((d) => d.ways).filter((w) => w.status === 'Built')).toEqual([])
    }
  })
  it('names only tools the app has in its kits', () => {
    for (const id of PRODUCT_IDS) {
      const titles = new Set(TOOL_CATALOGUES[id].flatMap((s) => s.tools.map(([, title]) => title)))
      // A list tool may be named for an app that has no list yet: the page marks it "with lists".
      const everyday = new Set(TOOL_CATALOGUES.living.at(-1)!.tools.map(([, title]) => title).concat('Ticked rows'))
      expect(TOOL_PLANS[id].kits.flatMap((k) => k.tools).filter((t) => !titles.has(t) && !everyday.has(t)), id).toEqual([])
    }
  })
  it('claims nothing built for the proposed apps', () => {
    for (const id of EXTENSION_IDS) {
      const plan = TOOL_PLANS[id]
      expect([...plan.themes.flatMap((t) => t.ways), ...plan.next].filter((w) => w.status !== 'Proposed').map((w) => w.title), id).toEqual([])
    }
  })
  it('keeps to the wording we use and says Slack is simulated', () => {
    const dir = 'src/features/about/domain/tools/'
    const files = [...readdirSync(dir).filter((f) => !f.endsWith('.gen.ts')).map((f) => dir + f), 'src/features/about/suite/domain/tools.ts', 'src/features/about/domain/workbench.ts', 'src/features/about/ui/WorkbenchViews.tsx', 'src/features/about/suite/ui/SuiteTools.tsx', 'src/features/about/ui/ToolViews.tsx']
    for (const f of files) {
      const words = readFileSync(f, 'utf8').replace(/\/\*[\s\S]*?\*\//g, '')
      expect(words, f).not.toMatch(/\bAI\b|language model|\bLLM\b|Claude|Campus Apartments|Entrata|Yardi|RealPage/)
      if (/Slack/.test(words)) expect(words, f).toMatch(/simulated/i)
    }
  })
})
