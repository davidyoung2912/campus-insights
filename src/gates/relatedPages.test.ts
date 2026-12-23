import { readFileSync } from 'node:fs'
import { describe, expect, it } from 'vitest'
import { RELATED_PAGES } from '../app/routes/relatedPages'

/** The rail card's related pages name only pages in the server catalogue, and link only to ones that need no id. */
const catalogue = readFileSync('server/CampusInsights.Api/Domain/WinstonPageCatalogue.cs', 'utf8')
const routes = new Map([...catalogue.matchAll(/P\("([\w-]+)", "[^"]*", "([^"]+)"/g)].map((m) => [m[1]!, m[2]!]))

describe('related pages', () => {
  it('are listed only for catalogue pages', () => {
    expect(routes.size).toBeGreaterThan(100)
    expect(Object.keys(RELATED_PAGES).filter((k) => !routes.has(k))).toEqual([])
  })
  it('link to catalogue pages with a fixed route, never to themselves or twice', () => {
    const bad = Object.entries(RELATED_PAGES).flatMap(([key, targets]) =>
      targets.filter((t, i) => t === key || targets.indexOf(t) !== i || !routes.has(t) || routes.get(t)!.includes(':')).map((t) => `${key} → ${t}`))
    expect(bad).toEqual([])
  })
})
