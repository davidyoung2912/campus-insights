// Guard: Winston's destination registry (server Domain/WinstonDestinations.cs) matches the front end's sections and the page catalogue. Section ids are a contract.
import { readdirSync, readFileSync, statSync } from 'node:fs'
import { join } from 'node:path'
import { describe, expect, it } from 'vitest'
import { SECTION_PLANS } from '../shared/sections/sectionPlans'

const read = (f: string) => readFileSync(f, 'utf8')
const walk = (dir: string): string[] => readdirSync(dir).flatMap((n) => { const p = join(dir, n); return statSync(p).isDirectory() ? walk(p) : [p] })

const registry = read('server/CampusInsights.Api/Domain/WinstonDestinations.cs')
const entries = [...registry.matchAll(/S\("([a-z-]+)", "([a-z-]+)", "([a-z-]+)", "([^"]+)"/g)].map((m) => ({ page: m[1], section: m[2], anchor: m[3], title: m[4] }))
const catalogue = read('server/CampusInsights.Api/Domain/WinstonPageCatalogue.cs')
const pageKeys = new Set([...catalogue.matchAll(/^\s+P\("([a-z-]+)"/gm)].map((m) => m[1]))

const dashboardOf: Record<string, string> = { leasing: 'LEASING', property: 'PROPERTY', finance: 'FINANCE', asset: 'ASSET', facilities: 'FACILITIES', marketing: 'MARKETING', procurement: 'PROCUREMENT' }
const screens = walk('src/features').filter((f) => f.endsWith('.tsx')).map((f) => read(f))
const handBuilt = (anchor: string): string[] => {
  const files = screens.filter((s) => s.includes(`<SectionedPage page="${anchor}"`))
  return files.flatMap((s) => [...s.matchAll(/\bid: '([a-z-]+)', title: '([^']*)'/g)].map((m) => `${m[1]}|${m[2]}`))
}

describe('winston destinations', () => {
  it('lists at least the pages that have sections', () => { expect(entries.length).toBeGreaterThan(60) })

  it('names only pages in the Winston page catalogue', () => {
    expect(entries.filter((e) => !pageKeys.has(e.page)).map((e) => e.page)).toEqual([])
  })

  it('has no repeated code', () => {
    const codes = entries.map((e) => `${e.page}/${e.section}`)
    expect(codes.length).toBe(new Set(codes).size)
  })

  it('names a section the page really has, with the same title', () => {
    const missing: string[] = []
    for (const e of entries) {
      const dash = dashboardOf[e.anchor]
      if (dash) {
        const plan = SECTION_PLANS[dash]?.find((s) => s.id === e.section)
        if (!plan || plan.title !== e.title && !(e.title === 'Summary' && plan.id === 'overview')) missing.push(`${e.page}/${e.section}`)
      } else if (e.anchor === 'home') {
        // Home's sections are built in CockpitHome.
        if (!handBuilt('home').some((x) => x.startsWith(`${e.section}|`))) missing.push(`${e.page}/${e.section}`)
      } else if (!handBuilt(e.anchor).some((x) => x === `${e.section}|${e.title}`)) missing.push(`${e.page}/${e.section}`)
    }
    expect(missing).toEqual([])
  })

  it('covers every section of every sectioned page', () => {
    const covered = new Set(entries.map((e) => `${e.anchor}/${e.section}`))
    const absent: string[] = []
    for (const [anchor, dash] of Object.entries(dashboardOf)) for (const s of SECTION_PLANS[dash] ?? []) if (!covered.has(`${anchor}/${s.id}`)) absent.push(`${anchor}/${s.id}`)
    for (const anchor of ['data-health', 'governance', 'access', 'reports', 'pricing', 'collections', 'maintenance', 'analysis', 'structure', 'kpi']) {
      for (const x of handBuilt(anchor)) if (!covered.has(`${anchor}/${x.split('|')[0]}`)) absent.push(`${anchor}/${x.split('|')[0]}`)
    }
    expect(absent).toEqual([])
  })

  it('builds routes only in the registry: no other server file writes a section fragment', () => {
    const offenders = walk('server/CampusInsights.Api').filter((f) => f.endsWith('.cs') && !f.endsWith('WinstonDestinations.cs') && !f.endsWith('WinstonBriefing.cs')).filter((f) => /#sect-/.test(read(f)))
    expect(offenders).toEqual([])
  })

  it('has briefing section links that name real sections', () => {
    const codes = new Set(entries.map((e) => `${e.anchor}-${e.section}`))
    const used = [...read('server/CampusInsights.Api/Domain/WinstonBriefing.cs').matchAll(/#sect-([a-z-]+)/g)].map((m) => m[1])
    expect(used.length).toBeGreaterThan(0)
    expect(used.filter((u) => !codes.has(u))).toEqual([])
  })
})
