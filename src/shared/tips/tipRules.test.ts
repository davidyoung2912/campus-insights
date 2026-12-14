import { readFileSync } from 'node:fs'
import { describe, expect, it } from 'vitest'
import { TIP_CATALOGUE } from './tipCatalogue'
import { TIP_ROUTES, dismissIn, nextTip, parseProgress, tipIdForPath } from './tipRules'

describe('tipIdForPath', () => {
  it('matches a route pattern, most specific first', () => {
    expect(tipIdForPath('/')).toBe('/')
    expect(tipIdForPath('/performance/properties/abc')).toBe('/performance/properties/:propertyId')
    expect(tipIdForPath('/performance/properties/abc/structure')).toBe('/performance/properties/:propertyId/structure')
    expect(tipIdForPath('/me/settings')).toBe('/me/settings')
  })
  it('has no tips for pages that are not listed', () => {
    expect(tipIdForPath('/welcome')).toBeNull()
    expect(tipIdForPath('/dev/widgets')).toBeNull()
    expect(tipIdForPath('/nowhere')).toBeNull()
  })
})

describe('catalogue', () => {
  it('gives every listed page six tips and lists every page with tips', () => {
    expect(Object.keys(TIP_CATALOGUE).sort()).toEqual([...TIP_ROUTES].sort())
    for (const [id, tips] of Object.entries(TIP_CATALOGUE)) {
      expect(tips, id).toHaveLength(6)
      for (const t of tips) expect(t.trim().length, id).toBeGreaterThan(10)
    }
  })
  it('covers every routed page that has a header, apart from the two without tips', () => {
    const app = readFileSync(new URL('../../app/App.tsx', import.meta.url), 'utf8')
    const paths = [...app.matchAll(/<Route path="([^"*]+)" element=(?!\{<KeepStateRedirect)/g)].map((m) => `/${m[1]}`.replace(/^\/\//, '/'))
    const missing = paths.filter((p) => p !== '/' && !['/welcome', '/dev/widgets', '/sign-in'].includes(p) && !TIP_ROUTES.includes(p))
    expect(missing).toEqual([])
  })
})

describe('progress', () => {
  const tips = ['a', 'b', 'c']
  it('shows the next undismissed tip and none when all are dismissed', () => {
    expect(nextTip(tips, {}, 'x')).toEqual({ n: 1, total: 3, text: 'a' })
    expect(nextTip(tips, { x: 2 }, 'x')).toEqual({ n: 3, total: 3, text: 'c' })
    expect(nextTip(tips, { x: 3 }, 'x')).toBeNull()
    expect(nextTip(undefined, {}, 'x')).toBeNull()
  })
  it('never counts past the last tip', () => {
    expect(dismissIn({ x: 3 }, 'x', 3)).toEqual({ x: 3 })
    expect(dismissIn({}, 'x', 3)).toEqual({ x: 1 })
  })
  it('ignores damaged stored text', () => {
    expect(parseProgress('not json')).toEqual({})
    expect(parseProgress('[1]')).toEqual({})
    expect(parseProgress('{"a":2,"b":"x","c":-1}')).toEqual({ a: 2 })
    expect(parseProgress(null)).toEqual({})
  })
})
