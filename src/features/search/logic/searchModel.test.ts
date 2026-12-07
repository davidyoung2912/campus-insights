import { describe, expect, it } from 'vitest'
import { groupHits, kindText, normaliseQuery, safeRoute } from './searchModel'

describe('search model', () => {
  it('normalises the query and refuses short or long text', () => {
    expect(normaliseQuery('  harbor   stone ')).toBe('harbor stone')
    expect(normaliseQuery('a')).toBeNull()
    expect(normaliseQuery('x'.repeat(81))).toBeNull()
  })
  it('groups hits in a fixed order and keeps unknown kinds last', () => {
    const g = groupHits([
      { kind: 'REPORT', title: 'r', route: '/me/reports' }, { kind: 'PROPERTY', title: 'p', route: '/x' }, { kind: 'MYSTERY', title: 'm', route: '/' }, { kind: 'PROPERTY', title: 'q', route: '/y' },
    ])
    expect(g.map((x) => x.kind)).toEqual(['PROPERTY', 'REPORT', 'MYSTERY'])
    expect(g[0]?.hits).toHaveLength(2)
    expect(kindText('MYSTERY')).toBe('MYSTERY')
  })
  it('follows only in-app routes', () => {
    expect(safeRoute('/performance/properties/abc')).toBe('/performance/properties/abc')
    expect(safeRoute('//evil.example')).toBe('/')
    expect(safeRoute('https://evil.example')).toBe('/')
    expect(safeRoute('javascript:alert(1)')).toBe('/')
  })
})
