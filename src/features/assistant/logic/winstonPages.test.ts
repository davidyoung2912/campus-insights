import { describe, expect, it } from 'vitest'
import type { WinstonPageData } from '../../../shared/api/types'
import { pageFor } from './winstonPages'

const page = (key: string, route: string): WinstonPageData => ({ key, title: key, route, starters: ['x'], proposals: [], guide: [] })
const pages = [page('home', '/'), page('performance', '/performance'), page('property', '/performance/properties/:propertyId'), page('structure', '/performance/properties/:propertyId/structure'), page('work', '/work'), page('action', '/work/actions/:actionId')]

describe('pageFor', () => {
  it('matches the home page only at the root', () => {
    expect(pageFor('/', pages)?.key).toBe('home')
    expect(pageFor('/nowhere', pages)).toBeUndefined()
  })
  it('matches a parameterised route and prefers the longer one', () => {
    expect(pageFor('/performance/properties/abc', pages)?.key).toBe('property')
    expect(pageFor('/performance/properties/abc/structure', pages)?.key).toBe('structure')
  })
  it('does not match a prefix or an empty parameter', () => {
    expect(pageFor('/performance/properties', pages)).toBeUndefined()
    expect(pageFor('/work/actions/', pages)).toBeUndefined()
  })
  it('ignores a trailing slash', () => {
    expect(pageFor('/performance/', pages)?.key).toBe('performance')
  })
})
