import { readdirSync, readFileSync } from 'node:fs'
import { describe, expect, it } from 'vitest'

/** Winston everywhere (X0): every routed screen has a page-catalogue entry on the server, and the catalogue names no route that does not exist. */
const app = readFileSync('src/app/App.tsx', 'utf8')
const catalogue = readFileSync('server/CampusInsights.Api/Domain/WinstonPageCatalogue.cs', 'utf8')

// Not Insights pages: the two About sites, the catch-all, the dev gallery, and the redirects that send a signed-in person away from the sign-in pages and the Living app.
const NOT_PAGES = new Set(['/about/*', '/living/about/*', '/living/*', '/sign-in', '/*', '/dev/widgets'])

const appRoutes = [...app.matchAll(/<Route path="([^"]+)"(?! element=\{<KeepStateRedirect)/g)].map((m) => `/${m[1]}`).filter((r) => !NOT_PAGES.has(r))
const catalogueRoutes = [...catalogue.matchAll(/P\("[\w-]+", "[^"]*", "([^"]+)"/g)].map((m) => m[1]!)

describe('Winston page catalogue', () => {
  it('reads both lists', () => {
    expect(appRoutes.length).toBeGreaterThan(20)
    expect(catalogueRoutes.length).toBeGreaterThan(20)
  })
  it('has an entry for every routed screen', () => {
    const wanted = new Set(['/', ...appRoutes])
    expect([...wanted].filter((r) => !catalogueRoutes.includes(r))).toEqual([])
  })
  it('names no route that does not exist', () => {
    // A review may have a page of its own inside /reviews/:reviewCode.
    const reviews = [...readFileSync('server/CampusInsights.Api/Domain/ReviewCatalog.cs', 'utf8').matchAll(/new\("([a-z]+)", "[^"]+", "[^"]+", PermissionCodes\./g)].map((m) => `/reviews/${m[1]}`)
    const real = new Set(['/', ...appRoutes, ...reviews])
    expect(catalogueRoutes.filter((r) => !real.has(r))).toEqual([])
  })

  it('names, for page_snapshot, only table widgets a builder sends', () => {
    const policy = readFileSync('server/CampusInsights.Api/Domain/AiPolicy.cs', 'utf8')
    const block = /class AiTableWidgets[\s\S]*?ByPage = [\s\S]*?\n    };/.exec(policy)![0]
    const keys = [...block.matchAll(/"([a-z][a-z0-9-]+)"(?=[,\]])/g)].map((m) => m[1]!).filter((k) => !['performance', 'finance', 'facilities', 'marketing', 'procurement', 'asset', 'development', 'partnerships'].includes(k))
    const builders = readdirSync('server/CampusInsights.Api/Services').filter((f) => f.endsWith('DashboardBuilder.cs')).map((f) => readFileSync(`server/CampusInsights.Api/Services/${f}`, 'utf8')).join('\n')
    expect(keys.length).toBeGreaterThan(15)
    expect(keys.filter((k) => !builders.includes(`Widget("${k}", "TABLE"`))).toEqual([])
  })
})
