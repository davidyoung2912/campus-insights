import { readFileSync } from 'node:fs'
import { describe, expect, it } from 'vitest'
import { OUTSIDE_STEPS, TOPICS, WALKTHROUGHS, WALK_PATH } from '../features/about/domain/expansion'
import { SITE_PAGES } from '../features/about/domain/content'
import { REVIEW_CARDS, TOOL_SHELVES } from '../features/about/domain/latest'
import { SAMPLE_GROUPS } from '../features/about/domain/samples'
import { MORE_KINDS } from '../shared/widgets/logic/formsMore'
import { DEMO_ACCOUNTS } from '../shared/auth/demoAccounts'

/** The pages about the industry expansion name parts of the server; this reads them so a change there fails here until the words catch up. */
const read = (path: string) => readFileSync(path, 'utf8')
const domain = (file: string) => read(`server/CampusInsights.Api/Domain/${file}`)
const areas = TOPICS.flatMap((t) => t.areas)
const titlesOf = (path: string) => TOPICS.find((t) => t.path === path)!.areas.map((a) => a.title)
/** The reviews that were there before the expansion; they are told on the Products page. */
const EARLIER = ['contracts', 'utilities', 'market', 'experience', 'capital', 'close', 'people', 'risk']

describe('the About pages for the industry expansion', () => {
  it('has a page in the menu for every topic and the walkthroughs', () => {
    expect(SITE_PAGES.filter((p) => p.group === 'work').map((p) => p.path)).toEqual([...TOPICS.map((t) => t.path), WALK_PATH])
  })

  it('shows every newer chart form on one of the topic pages', () => {
    const shown = new Set<string | undefined>(areas.flatMap((a) => [a.chart, a.also]))
    expect(MORE_KINDS.filter((k) => !shown.has(k))).toEqual([])
  })

  it('tells every newer review exactly once', () => {
    const told = areas.filter((a) => a.route?.startsWith('/reviews/')).map((a) => a.id)
    expect([...told].sort()).toEqual(REVIEW_CARDS.map((r) => r.code).filter((c) => !EARLIER.includes(c)).sort())
  })

  it('names every planner, season and prediction as the server does', () => {
    for (const m of domain('PlannerCatalog.cs').matchAll(/new\(\w+, "([^"]+)", "/g)) expect(titlesOf('planners'), m[1]).toContain(m[1])
    const words = JSON.stringify(TOPICS).toLowerCase()
    for (const m of domain('SeasonCatalog.cs').matchAll(/new\(\w+, "([^"]+)", "[^"]+\.", \d/g)) expect(words, m[1]).toContain(m[1]!.toLowerCase())
    const predictions = read('server/CampusInsights.Api/Metrics/Predictions.cs')
    for (const m of predictions.matchAll(/new\(\w+, "([^"]+)", "[^"]+", "[A-Z_.]+"/g)) expect(words, m[1]).toContain(m[1]!.toLowerCase())
  })

  it('counts the kinds of record page', () => {
    const kinds = [...domain('RecordCatalog.cs').matchAll(/new\(\w+, "[A-Za-z]+", ThreadSubjects/g)]
    expect(kinds.length).toBe(9)
  })

  it('shelves every tool the server offers', () => {
    const shelved: string[] = TOOL_SHELVES.flatMap((s) => [...s.tools])
    for (const m of domain('ToolCatalog.cs').matchAll(/^\s*T\("[a-z0-9-]+", "([^"]+)"/gm)) expect(shelved, m[1]).toContain(m[1])
  })

  it('links only to screens the app has, and draws only samples the gallery has', () => {
    const routes = read('src/app/App.tsx')
    for (const a of areas) {
      if (a.route) expect(routes, a.route).toContain(`path="${a.route.startsWith('/reviews/') ? 'reviews/:reviewCode' : a.route.slice(1)}"`)
      if (a.chart) expect(SAMPLE_GROUPS.flatMap((g) => g.samples).map((s) => s.kind), a.chart).toContain(a.chart)
    }
    for (const t of TOPICS) expect(new Set(t.areas.map((a) => a.id)).size, t.path).toBe(t.areas.length)
  })

  it('walks only with real demonstration accounts', () => {
    const names = new Set(DEMO_ACCOUNTS.map((a) => a.username))
    for (const w of WALKTHROUGHS) for (const s of w.steps) expect(names.has(s.username), s.username).toBe(true)
  })

  it('keeps to the wording we use', () => {
    expect(JSON.stringify([TOPICS, WALKTHROUGHS, OUTSIDE_STEPS])).not.toMatch(/\bAI\b|language model|\bLLM\b/i)
  })
})
