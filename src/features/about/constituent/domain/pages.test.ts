import { describe, expect, it } from 'vitest'
import { APP_IDS, PRODUCTS } from '../../../../shared/product/product'
import { constituentPages, constituentSite } from './content'
import { ALL_APPS as APPS } from '../../../constituent/domain/allApps'
import { PRODUCT_PAGES, TRY_PEOPLE } from './pages'
import { PRODUCT_LOGOS } from '../../ui/heroLogos'
import { isVisionApp } from '../../suite/domain/vision'

const REAL = /Entrata|Yardi|RealPage|University of|State University|FERPA/i

describe('Campus Family, Crew, Leasing and Connect product pages', () => {
  it('gives each app its product pages, What\'s Next and Try it before the technical pages', () => {
    for (const id of APP_IDS) {
      // Crew and Leasing gained pages with the industry expansion (unit records; group stays and the leasing team).
      expect(PRODUCT_PAGES[id], id).toHaveLength(id === 'crew' ? 5 : id === 'leasing' ? 6 : 4)
      const paths = constituentPages(id).map((p) => p.path)
      expect(new Set(paths).size).toBe(paths.length)
      const own = paths.slice(0, -4)
      expect(own.slice(isVisionApp(id) ? -3 : -2)).toEqual(isVisionApp(id) ? ['next', 'try', 'north-star'] : ['next', 'try'])
      expect(paths.slice(-4)).toEqual(['architecture', 'trust', 'security', 'status'])
      expect(constituentSite(id).endPath).toBe('try')
      expect(constituentSite(id).basePath).toBe(PRODUCTS[id].aboutPath)
    }
  })
  it('has a badge for every product page', () => {
    for (const id of APP_IDS) expect(Object.keys(PRODUCT_LOGOS[id]).sort(), id).toEqual(PRODUCT_PAGES[id].map((p) => p.path).sort())
  })
  it('gives every band something to show, and every item an honest label', () => {
    for (const id of APP_IDS) for (const page of PRODUCT_PAGES[id]) {
      expect(page.bands.length, page.path).toBeGreaterThan(1)
      for (const b of page.bands) {
        expect([b.items, b.steps, b.table, b.list].filter(Boolean).length, `${id}/${page.path}/${b.id}`).toBeGreaterThan(0)
        for (const i of b.items ?? []) expect(['Working', 'Preview', 'Planned']).toContain(i.status)
      }
    }
  })
  it('offers the same people as the app does', () => {
    for (const id of APP_IDS) expect(TRY_PEOPLE[id].map((p) => p.name), id).toEqual(APPS[id].profiles.map((p) => p.name))
  })
  it('names no real company, university or person', () => {
    expect(JSON.stringify([PRODUCT_PAGES, TRY_PEOPLE])).not.toMatch(REAL)
  })
})
