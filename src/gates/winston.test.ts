import { readFileSync } from 'node:fs'
import { describe, expect, it } from 'vitest'

/** Winston everywhere (X0): every routed screen has a page-catalogue entry on the server, and the catalogue names no route that does not exist. */
const app = readFileSync('src/app/App.tsx', 'utf8')
const catalogue = readFileSync('server/CampusInsights.Api/Domain/WinstonPageCatalogue.cs', 'utf8')

const NOT_PAGES = new Set(['/about/*', '/*', '/dev/widgets'])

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
    const real = new Set(['/', ...appRoutes])
    expect(catalogueRoutes.filter((r) => !real.has(r))).toEqual([])
  })
})
