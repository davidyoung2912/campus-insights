import { readFileSync } from 'node:fs'
import { describe, expect, it } from 'vitest'
import { APPS } from '../features/constituent/domain/apps'
import { APP_TOOL_ROUTES, VISITOR_TOOL_ROUTE } from '../shared/tools/appToolRoute'

const read = (path: string) => readFileSync(path, 'utf8')
const endpoints = read('server/CampusInsights.Api/Endpoints/AppToolEndpoints.cs')
const catalogue = read('server/CampusInsights.Api/Domain/Tools/AppToolCatalog.cs')

describe('the other apps’ tools', () => {
  it('asks only for routes the server has, and the server has no others', () => {
    const served = [...endpoints.matchAll(/MapGet\("([^"]+)"/g)].map((m) => m[1]!)
    expect([...Object.values(APP_TOOL_ROUTES), VISITOR_TOOL_ROUTE].sort()).toEqual(served.sort())
  })

  it('puts a tool only on pages the app has', () => {
    const lists = [...catalogue.matchAll(/\[AppToolAudiences\.(\w+)\] = \[Shared\("[^"]+", \[([^\]]*)\]\)\]/g)]
    expect(lists.length).toBeGreaterThan(0)
    const pages = new Set(APPS.leasing.tabs.flatMap((t) => t.pages.map((p) => p.key)))
    for (const [, audience, keys] of lists) {
      // Every list so far is Campus Leasing's; another app's list needs its registry named here.
      expect(audience).toMatch(/^Leasing/)
      for (const key of [...keys!.matchAll(/"([^"]+)"/g)].map((m) => m[1]!)) expect(pages, `${audience}: ${key}`).toContain(key)
    }
  })
})
