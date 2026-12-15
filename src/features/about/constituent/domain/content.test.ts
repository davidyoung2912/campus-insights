import { describe, expect, it } from 'vitest'
import { CONSTITUENT_IDS, PRODUCTS } from '../../../../shared/product/product'
import { APPS } from '../../../constituent/domain/apps'
import { constituentSite, OVERVIEWS } from './content'

describe('Campus Family, Crew, Leasing and Connect About content', () => {
  it('has an overview for each app, mounted under its own address', () => {
    for (const id of CONSTITUENT_IDS) {
      const site = constituentSite(id)
      expect(site.basePath, id).toBe(`/${id}/about`)
      expect(site.basePath).toBe(PRODUCTS[id].aboutPath)
      expect(site.pages[0]?.path).toBe('')
      expect(site.pages[0]?.summary.length).toBeGreaterThan(20)
    }
  })
  it('names the same demonstration people as the app does', () => {
    for (const id of CONSTITUENT_IDS) expect(OVERVIEWS[id].people.map((p) => p.name), id).toEqual(APPS[id].profiles.map((p) => p.name))
  })
  it('labels every item and names no real company, university or person', () => {
    for (const id of CONSTITUENT_IDS) for (const i of OVERVIEWS[id].items) expect(['Working', 'Preview', 'Planned']).toContain(i.status)
    expect(JSON.stringify(OVERVIEWS)).not.toMatch(/Entrata|Yardi|RealPage|University of|State University/i)
  })
})
