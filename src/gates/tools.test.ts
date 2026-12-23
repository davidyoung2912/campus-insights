import { readdirSync, readFileSync } from 'node:fs'
import { describe, expect, it } from 'vitest'
import { CATEGORISED } from '../shared/tools/toolCategory'
import { PAGE_TABS } from '../shared/tools/toolContext'
import { PAGE_TOOLS } from '../shared/tools/toolModel'
import { seededGrants, toolCatalogueText } from '../testing/toolSources'

/**
 * Tool drawer catalogue guard (docs/tool-drawer-plan.md, section 3): every page a tool names exists, every persona is a seeded role, a persona that lists a tool holds its
 * permissions, and every tool is one the service runs and the drawer can picture.
 */
const read = (path: string) => readFileSync(path, 'utf8')
const catalogue = toolCatalogueText()
const pages = new Set([
  ...[...read('server/CampusInsights.Api/Domain/WinstonPageCatalogue.cs').matchAll(/P\("([\w-]+)"/g)].map((m) => m[1]!),
  // Each review is its own page to the drawer (shared/tools/toolContext.ts).
  ...[...read('server/CampusInsights.Api/Domain/ReviewCatalog.cs').matchAll(/new\("([a-z]+)", "[^"]+", "[^"]+", PermissionCodes\./g)].map((m) => `review-${m[1]}`),
])
// One tab of a tabbed page is named `page:tab`.
for (const [key, { tabs }] of Object.entries(PAGE_TABS)) for (const tab of tabs) pages.add(`${key}:${tab}`)
const codeOf = new Map([...read('server/CampusInsights.Api/Auth/Permissions.cs').matchAll(/const string (\w+) = "([A-Z.]+)"/g)].map((m) => [m[1]!, m[2]!]))
const grants = seededGrants()

const sets = new Map([...catalogue.matchAll(/IReadOnlyList<string> (\w+) = \[([^\]]*)\]/g)].map((m) => [m[1]!, [...m[2]!.matchAll(/PermissionCodes\.(\w+)/g)].map((p) => codeOf.get(p[1]!)!)]))
const list = (text: string) => [...text.matchAll(/"([\w:-]+)"/g)].map((m) => m[1]!)
const tools = [...catalogue.matchAll(/T\("([\w-]+)",[^\n]*\n\s*\[([^\]]*)\],\s*\n\s*\[([^\]]*)\],\s*\n\s*\[([^\]]*)\],/g)].map((m) => ({
  code: m[1]!,
  permissions: [...m[2]!.matchAll(/PermissionCodes\.(\w+)/g)].map((p) => codeOf.get(p[1]!)!),
  personas: list(m[3]!),
  pages: list(m[4]!),
  // The entry's own text, to the next one: a tool over several sources lists sets, one of which must be held.
  anyOf: [...(catalogue.slice(m.index).split(/\bT\("/)[1]!.match(/anyOf: \[([^\]]*)\]/)?.[1] ?? '').matchAll(/(\w+)/g)].map((n) => sets.get(n[1]!)!),
}))

describe('tool catalogue', () => {
  it('reads the catalogue and the seeded grants', () => {
    expect(tools.length).toBe([...catalogue.matchAll(/\bT\("/g)].length)
    expect(tools.length).toBeGreaterThanOrEqual(5)
    expect(grants.get('LEASING_MANAGER')).toContain('FORECAST.MANAGE')
  })
  it('names only real pages', () => {
    expect(tools.flatMap((t) => t.pages.filter((p) => !pages.has(p)).map((p) => `${t.code}: ${p}`))).toEqual([])
  })
  it('lists a tool only for seeded roles that may use it', () => {
    const wrong = tools.flatMap((t) => t.personas.flatMap((role) => t.permissions.filter((p) => !grants.get(role)?.has(p)).map((p) => `${t.code}: ${role} lacks ${p}`)))
    expect(wrong).toEqual([])
    const noSet = tools.filter((t) => t.anyOf.length > 0).flatMap((t) => t.personas.filter((role) => !t.anyOf.some((set) => set.every((p) => grants.get(role)?.has(p)))).map((role) => `${t.code}: ${role}`))
    expect(noSet).toEqual([])
  })
  it('sorts by kind only tools that exist', () => {
    const known = new Set([...tools.map((t) => t.code), ...PAGE_TOOLS.map((t) => t.code)])
    expect(Object.values(CATEGORISED).flat().filter((code) => !known.has(code))).toEqual([])
  })
  it('runs and pictures every tool it lists', () => {
    const parts = 'server/CampusInsights.Api/Services/Tools'
    const service = [read('server/CampusInsights.Api/Services/ToolService.cs'), ...readdirSync(parts).map((f) => read(`${parts}/${f}`))].join('\n')
    const views = read('src/shared/tools/toolIcon.ts')
    expect(tools.filter((t) => !service.includes(`"${t.code}" =>`)).map((t) => t.code)).toEqual([])
    expect(tools.filter((t) => !new RegExp(`['\\s]${t.code}'?: [A-Z]`).test(views)).map((t) => t.code)).toEqual([])
  })
})
