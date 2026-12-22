import { readFileSync, readdirSync } from 'node:fs'
import { describe, expect, it } from 'vitest'

/**
 * Widget library guard (docs/home-and-alerts-plan.md, H4): every widget in the server's catalogue is one a builder really sends (or a headline strip the client draws), every role's
 * configured Home widget is in the library, and a widget asks for no less than the dashboard endpoint that carries it.
 */
const read = (path: string) => readFileSync(path, 'utf8')
const api = 'server/CampusInsights.Api'
const catalogue = read(`${api}/Domain/WidgetCatalog.cs`)
const entries = [...catalogue.matchAll(/^\s*W\("(\w+)", "([\w-]+)"/gm)].map((m) => ({ page: m[1]!, key: m[2]! }))
const codes = new Set(entries.map((e) => `${e.page}:${e.key}`))
const builders = readdirSync(`${api}/Services`).filter((f) => f.endsWith('DashboardBuilder.cs') || f.endsWith('Charts.cs')).map((f) => read(`${api}/Services/${f}`)).join('\n')
const HEADLINE = new Set(['regional:regional-kpis', 'leasing:leasing-kpis', 'property:property-kpis'])

const names = (list: string) => [...list.matchAll(/PermissionCodes\.(\w+)/g)].map((m) => m[1]!).sort()
const pagePermissions = new Map([...catalogue.matchAll(/\["([\w-]+)"\] = \("[^"]*", \[([^\]]*)\]\)/g)].map((m) => [m[1]!, names(m[2]!)]))
const endpoints = readdirSync(`${api}/Endpoints`).map((f) => read(`${api}/Endpoints/${f}`))
function endpointPermissions(page: string): string[] {
  for (const source of endpoints) {
    const at = source.indexOf(`"/dashboards/${page}"`)
    if (at < 0) continue
    const used = /\.RequirePermission\(([^)]*)\)/.exec(source.slice(at))![1]!
    return used === 'Permissions' ? names(/string\[\] Permissions = \[([^\]]*)\]/.exec(source)![1]!) : names(used)
  }
  return []
}

describe('widget library', () => {
  it('reads the catalogue', () => {
    expect(entries.length).toBeGreaterThan(60)
    expect(codes.size).toBe(entries.length)
  })
  it('offers only widgets a dashboard builder sends', () => {
    expect(entries.filter((e) => !HEADLINE.has(`${e.page}:${e.key}`) && !builders.includes(`"${e.key}"`))).toEqual([])
  })
  it('holds every configured Home widget under its role’s page', () => {
    const configs = [...read(`${api}/Domain/WorkspaceCatalog.cs`).matchAll(/new\("[A-Z_]+", \d+, "[^"]*", "\/", "(\w+)"[^\n]*\n\s*\[([^\]]*)\]/g)]
    expect(configs.length).toBe(16)
    expect(configs.flatMap((c) => [...c[2]!.matchAll(/"([\w-]+)"/g)].map((k) => `${c[1]}:${k[1]}`)).filter((code) => !codes.has(code))).toEqual([])
  })
  it('asks for what each dashboard endpoint asks for', () => {
    expect(pagePermissions.size).toBe(59)
    for (const [page, needed] of pagePermissions) expect({ page, needed }).toEqual({ page, needed: endpointPermissions(page) })
  })
})
