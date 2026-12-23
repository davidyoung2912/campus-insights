import { describe, expect, it } from 'vitest'
import { relatedRows } from './relatedPages'

const page = (key: string, route: string) => ({ key, title: key.toUpperCase(), route })
const pages = [page('home', '/'), page('work', '/work'), page('alerts', '/alerts'), page('performance', '/performance'), page('reports', '/me/reports')]

describe('relatedRows', () => {
  it('gives at most three, in the listed order, with paths from the catalogue', () => {
    expect(relatedRows('home', pages, new Set()).map((r) => r.path)).toEqual(['/work', '/alerts', '/performance'])
  })
  it('leaves out pages already on the card and fills from the rest of the list', () => {
    expect(relatedRows('home', pages, new Set(['work'])).map((r) => r.key)).toEqual(['alerts', 'performance', 'reports'])
  })
  it('offers only pages in the catalogue', () => {
    expect(relatedRows('home', [page('alerts', '/alerts')], new Set()).map((r) => r.key)).toEqual(['alerts'])
  })
  it('has nothing for an unknown or missing page', () => {
    expect(relatedRows('nope', pages, new Set())).toEqual([])
    expect(relatedRows(null, pages, new Set())).toEqual([])
  })
})
