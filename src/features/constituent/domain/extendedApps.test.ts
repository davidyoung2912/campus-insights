import { describe, expect, it } from 'vitest'
import { EXTENSION_IDS, PRODUCTS } from '../../../shared/product/product'
import { canReachTab, pagesFor, tabsFor } from './apps'
import { EXTENDED_APPS } from '../../../domain/constituentApps'

const COUNTS = { capital: 7, projects: 10, talent: 9, marketplace: 8, safety: 9 } as const

describe('the five proposed apps', () => {
  it('has Home, three or four areas and Me, in that order', () => {
    for (const id of EXTENSION_IDS) {
      const app = EXTENDED_APPS[id]
      expect(app.id).toBe(id)
      expect(app.tabs[0]!.key).toBe('home')
      expect(app.tabs.at(-1)!.key).toBe('me')
      expect(app.tabs.length, id).toBeGreaterThanOrEqual(5)
      expect(app.tabs.length, id).toBeLessThanOrEqual(6)
      for (const t of app.tabs) expect(new Set(t.pages.map((p) => p.key)).size, `${id}/${t.key}`).toBe(t.pages.length)
    }
  })
  it('offers every persona in the requirements document', () => {
    for (const id of EXTENSION_IDS) expect(EXTENDED_APPS[id].profiles, id).toHaveLength(COUNTS[id])
  })
  it('gives every persona a full introduction and pages that exist', () => {
    for (const id of EXTENSION_IDS) {
      const app = EXTENDED_APPS[id]
      expect(new Set(app.profiles.map((p) => p.code)).size).toBe(app.profiles.length)
      for (const p of app.profiles) {
        const where = `${id}/${p.code}`
        expect(p.welcome.firstSteps, where).toHaveLength(3)
        expect(p.goals?.length, where).toBeGreaterThanOrEqual(2)
        expect(p.includes.length, where).toBeGreaterThan(0)
        expect(p.excludes.length, where).toBeGreaterThan(0)
        for (const k of p.tabs) expect(app.tabs.some((t) => t.key === k), `${where}/${k}`).toBe(true)
        for (const [k, pages] of Object.entries(p.pageAccess ?? {})) {
          expect(p.tabs, `${where} narrows a tab it does not reach`).toContain(k)
          for (const pg of pages) expect(app.tabs.find((t) => t.key === k)?.pages.some((x) => x.key === pg), `${where}/${k}/${pg}`).toBe(true)
        }
        for (const t of tabsFor(app, p)) expect(pagesFor(p, t).length, `${where}/${t.key}`).toBeGreaterThan(0)
        if (app.tabs.some((t) => !canReachTab(p, t.key))) expect(p.lockedNote.length, where).toBeGreaterThan(0)
      }
    }
  })
  it('leaves no page that no persona can open', () => {
    for (const id of EXTENSION_IDS) {
      const app = EXTENDED_APPS[id]
      for (const t of app.tabs) for (const page of t.pages) {
        expect(app.profiles.some((p) => canReachTab(p, t.key) && pagesFor(p, t).includes(page)), `${id}/${t.key}/${page.key}`).toBe(true)
      }
    }
  })
  it('says Campus Safety is not emergency dispatch, and names no real company', () => {
    expect(PRODUCTS.safety.preview).toBe(true)
    expect(EXTENDED_APPS.safety.summary[0]).toMatch(/911/)
    expect(JSON.stringify(EXTENDED_APPS)).not.toMatch(/Entrata|Yardi|RealPage|Campus Apartments|University of|State University/i)
  })
})
