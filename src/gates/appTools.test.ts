import { readFileSync } from 'node:fs'
import { describe, expect, it } from 'vitest'
import { APPS } from '../features/constituent/domain/apps'
import { LIVING_HOUSEHOLD_APP, LIVING_TEAM_APP } from '../features/constituent/domain/livingPersonas'
import { FAMILY_TOOL_LINKS } from '../features/tools/logic/familyLinks'
import { TEAM_TOOL_LINKS } from '../features/tools/logic/teamLinks'
import { LEASING_TEAM_TOOL_LINKS, LEASING_TOOL_LINKS } from '../features/tools/logic/leasingLinks'
import { LIVING_TOOL_PAGES } from '../features/tools/logic/livingLinks'
import { APP_TOOL_ROUTES, VISITOR_TOOL_ROUTE } from '../shared/tools/appToolRoute'

const read = (path: string) => readFileSync(path, 'utf8')
const endpoints = read('server/CampusInsights.Api/Endpoints/AppToolEndpoints.cs')
const catalogue = read('server/CampusInsights.Api/Domain/Tools/AppToolCatalog.cs')

describe('the other apps’ tools', () => {
  it('asks only for routes the server has, and the server has no others', () => {
    const served = [...endpoints.matchAll(/MapGet\("([^"]+)"/g)].map((m) => m[1]!)
    expect([...Object.values(APP_TOOL_ROUTES), VISITOR_TOOL_ROUTE].sort()).toEqual(served.sort())
  })

  it('puts a resident tool only where a Living address ends', () => {
    const living = read('server/CampusInsights.Api/Domain/Tools/LivingToolSpecs.cs')
    const stages = read('server/CampusInsights.Api/Domain/LivingStageCatalog.cs')
    // A landing page's address ends with its tab's word; any other with its own key. The front page is "home".
    const words = new Set(['home', 'me', 'updates', 'family', 'privacy', 'words', 'records', 'notifications'])
    for (const [, tab, key, rest] of stages.matchAll(/P\("[^"]+", "([^"]+)", "([^"]+)", "[^"]+"([^)]*)\)/g)) words.add(/true, true|false, true/.test(rest!) ? tab! : key!)
    const specs = [...living.matchAll(/L\("(living-[a-z-]+)", "[^"]+", "[^"]+", \[([^\]]*)\]/g)]
    expect(specs.length).toBeGreaterThan(30)
    for (const [, code, pages] of specs) {
      for (const [, word] of pages!.matchAll(/"([^"]+)"/g)) expect(words, `${code}: ${word}`).toContain(word)
    }
  })

  it('links a resident tool only to a page the navigation has', () => {
    const living = read('server/CampusInsights.Api/Domain/Tools/LivingToolSpecs.cs')
    const stages = read('server/CampusInsights.Api/Domain/LivingStageCatalog.cs')
    for (const [code, page] of Object.entries(LIVING_TOOL_PAGES)) {
      expect(living, code).toContain(`L("${code}"`)
      expect(stages, `${code}: ${page}`).toContain(`"${page}"`)
    }
  })

  it('puts a roommate or team tool only where an address ends, and links only to a page', () => {
    const specs = read('server/CampusInsights.Api/Domain/Tools/TeamToolSpecs.cs')
    const lists = [
      { app: LIVING_HOUSEHOLD_APP, prefix: /^house-/ },
      { app: LIVING_TEAM_APP, prefix: /^(desk|assistant|manager|team)-/ },
    ]
    const tools = [...specs.matchAll(/(?:H\(|D\(|A\(|M\(|Spec\(P\.LivingTeamUse, )"([a-z-]+)", "[^"]+", "[^"]+", \[([^\]]*)\]/g)]
    expect(tools.length).toBeGreaterThan(30)
    for (const { app, prefix } of lists) {
      // A landing page's address ends with its tab's word; any other with its own key.
      const words = new Set(app.tabs.flatMap((t) => [t.key, ...t.pages.slice(1).map((p) => p.key)]))
      const routes = new Set(app.tabs.flatMap((t) => t.pages.map((p, i) => (i === 0 ? `${app.base}/${t.key}` : `${app.base}/${t.key}/${p.key}`))))
      for (const [, code, pages] of tools.filter((m) => prefix.test(m[1]!))) {
        for (const [, word] of pages!.matchAll(/"([^"]+)"/g)) expect(words, `${code}: ${word}`).toContain(word)
        const link = TEAM_TOOL_LINKS[code!]
        if (link) expect(routes, code).toContain(link.route)
      }
    }
    for (const code of Object.keys(TEAM_TOOL_LINKS)) expect(tools.map((m) => m[1]), code).toContain(code)
  })

  it('puts a family tool only where an address ends, and links only to a page', () => {
    const specs = read('server/CampusInsights.Api/Domain/Tools/FamilyToolSpecs.cs')
    const words = new Set(['home', 'me', ...APPS.family.tabs.flatMap((t) => [t.key, ...t.pages.slice(1).map((p) => p.key)])])
    const routes = new Set(APPS.family.tabs.flatMap((t) => t.pages.map((p, i) => (i === 0 ? `/family/${t.key}` : `/family/${t.key}/${p.key}`))))
    const tools = [...specs.matchAll(/F\("(family-[a-z-]+)", "[^"]+", "[^"]+", (?:Money|\[[^\]]*\]),\s+\[([^\]]*)\]/g)]
    expect(tools).toHaveLength(27)
    for (const [, code, pages] of tools) {
      for (const [, word] of pages!.matchAll(/"([^"]+)"/g)) expect(words, `${code}: ${word}`).toContain(word)
    }
    for (const [code, link] of Object.entries(FAMILY_TOOL_LINKS)) {
      expect(tools.map((m) => m[1]), code).toContain(code)
      expect(routes, code).toContain(link.route)
    }
  })

  it('puts a leasing tool only where an address ends, and links only to a page', () => {
    const specs = read('server/CampusInsights.Api/Domain/Tools/LeasingToolSpecs.cs')
    const words = new Set(['home', ...APPS.leasing.tabs.flatMap((t) => [t.key, ...t.pages.slice(1).map((p) => p.key)])])
    const routes = new Set(APPS.leasing.tabs.flatMap((t) => t.pages.map((p, i) => (i === 0 ? `/leasing/${t.key}` : `/leasing/${t.key}/${p.key}`))))
    const tools = [...specs.matchAll(/L\("(lease-[a-z-]+)", "[^"]+", "[^"]+", (?:\w+|\[[^\]]*\]), \[([^\]]*)\]/g)]
    expect(tools).toHaveLength(23)
    for (const [, code, pages] of tools) {
      for (const [, word] of pages!.matchAll(/"([^"]+)"/g)) expect(words, `${code}: ${word}`).toContain(word)
    }
    for (const [code, link] of Object.entries(LEASING_TOOL_LINKS)) {
      expect(tools.map((m) => m[1]), code).toContain(code)
      expect(routes, code).toContain(link.route)
    }
  })

  it('puts a leasing team tool only where an address ends, and links only to a page', () => {
    const specs = read('server/CampusInsights.Api/Domain/Tools/LeasingTeamToolSpecs.cs')
    const words = new Set(['home', ...APPS.leasing.tabs.flatMap((t) => [t.key, ...t.pages.slice(1).map((p) => p.key)])])
    const routes = new Set(APPS.leasing.tabs.flatMap((t) => t.pages.map((p, i) => (i === 0 ? `/leasing/${t.key}` : `/leasing/${t.key}/${p.key}`))))
    const tools = [...specs.matchAll(/(?:D|V|M|K)\("(leasing-[a-z-]+)", "[^"]+", "[^"]+", \[([^\]]*)\]/g)]
    expect(tools).toHaveLength(31)
    for (const [, code, pages] of tools) {
      for (const [, word] of pages!.matchAll(/"([^"]+)"/g)) expect(words, `${code}: ${word}`).toContain(word)
    }
    for (const [code, link] of Object.entries(LEASING_TEAM_TOOL_LINKS)) {
      expect(tools.map((m) => m[1]), code).toContain(code)
      expect(routes, code).toContain(link.route)
    }
  })

  it('puts a tool only on pages the app has', () => {
    const lists = [...catalogue.matchAll(/\[AppToolAudiences\.(\w+)\] = \[Shared\("[^"]+", \[([^\]]*)\]\)/g)]
    expect(lists.length).toBeGreaterThan(0)
    const pages = new Set(APPS.leasing.tabs.flatMap((t) => t.pages.map((p) => p.key)))
    for (const [, audience, keys] of lists) {
      // Every list so far is Campus Leasing's; another app's list needs its registry named here.
      expect(audience).toMatch(/^Leasing/)
      for (const key of [...keys!.matchAll(/"([^"]+)"/g)].map((m) => m[1]!)) expect(pages, `${audience}: ${key}`).toContain(key)
    }
  })
})
