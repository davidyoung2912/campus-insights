import { readFileSync } from 'node:fs'
import { describe, expect, it } from 'vitest'
import { isShareRoute, SHARE_AREAS } from './shareRoutes'

describe('share routes', () => {
  it('match the server’s list', () => {
    const rules = readFileSync('server/CampusInsights.Api/Domain/CollaborationRules.cs', 'utf8')
    const list = /SharePrefixes =\s*\[([^\]]*)\]/.exec(rules)![1]!
    expect([...list.matchAll(/"([^"]+)"/g)].map((m) => m[1])).toEqual([...SHARE_AREAS])
  })
  it('accept a plain in-app path only', () => {
    expect(isShareRoute('/performance/properties/3f2b')).toBe(true)
    for (const bad of ['//evil.test', 'https://x', '/work?x=1', '/work/../me', '/me/access', '/performancex']) expect(isShareRoute(bad)).toBe(false)
  })
})
