import { readFileSync } from 'node:fs'
import { describe, expect, it } from 'vitest'
import { incomingContext, isShareLink, isShareRoute, SHARE_AREAS, SHARE_PARAMS, shareLink } from './shareRoutes'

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

describe('share links', () => {
  const id = '0f8fad5b-d9cb-469f-a165-70867728950e'
  it('match the server’s context list', () => {
    const rules = readFileSync('server/CampusInsights.Api/Domain/CollaborationRules.cs', 'utf8')
    for (const key of SHARE_PARAMS) expect(rules).toContain(`"${key}"`)
  })
  it('carry only the allowed context', () => {
    expect(isShareLink(`/finance?propertyId=${id}&termType=FALL`)).toBe(true)
    for (const bad of ['/finance?termType=AUTUMN', '/finance?note=x', `/finance?propertyId=${id}&propertyId=${id}`, '/finance?', '/me/access?termType=FALL']) expect(isShareLink(bad)).toBe(false)
  })
  it('are built from the sender’s choices, without repeating the property in the path', () => {
    expect(shareLink('/finance', { propertyId: id, termType: 'FALL' })).toBe(`/finance?propertyId=${id}&termType=FALL`)
    expect(shareLink(`/performance/properties/${id}`, { propertyId: id, termType: 'FALL' })).toBe(`/performance/properties/${id}?termType=FALL`)
    expect(shareLink('/finance', null)).toBe('/finance')
  })
  it('are read on arrival and taken out of the address', () => {
    expect(incomingContext('/finance', `?termType=SPRING&tab=a`)).toEqual({ context: { termType: 'SPRING' }, rest: '/finance?tab=a' })
    expect(incomingContext('/finance', '?tab=a')).toBeNull()
  })
})
