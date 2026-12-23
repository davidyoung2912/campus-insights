import { describe, expect, it } from 'vitest'
import { ALL_APPS } from '../features/constituent/domain/allApps'
import { onHome, planFlow, routeOfPage, sectionTiles, tabPathFlow } from '../features/constituent/domain/homePictures'
import { EXTENSION_IDS } from '../shared/product/product'

// The VP12 mappings: flows are the app's own words, and a Home picture never leads to a page the person may not open.

describe('shared frame pictures', () => {
  it('gives every page of a proposed app a path of three to five steps with no figures', () => {
    for (const id of EXTENSION_IDS) {
      for (const page of ALL_APPS[id].tabs.filter((t) => t.key !== 'home' && t.key !== 'me').flatMap((t) => t.pages)) {
        const marks = planFlow(page).marks
        expect(marks.length, `${id}/${page.key}`).toBeGreaterThanOrEqual(3)
        expect(marks.length, `${id}/${page.key}`).toBeLessThanOrEqual(5)
        expect(marks.every((m) => m.value === undefined)).toBe(true)
      }
    }
  })
  it('marks every page of a proposed app as a preview', () => {
    const app = ALL_APPS.capital
    const profile = app.profiles[0]!
    expect(sectionTiles(app, profile).marks.every((m) => m.stateText === 'Preview')).toBe(true)
    expect(tabPathFlow(app, profile).marks.map((m) => m.id)).not.toContain('me')
  })
  it('gives no route to a page outside the relationship', () => {
    const app = ALL_APPS.family
    const payer = app.profiles.find((p) => p.code === 'payer')!
    expect(routeOfPage(app, payer, 'charges')).toBe('/family/money')
    expect(routeOfPage(app, payer, 'tasks')).toBeNull()
  })
  it('points a Home mark at its tab page', () => {
    const marks = onHome({ kind: 'ring', title: 'T', marks: [{ id: 'a', label: 'A', row: 'r' }] }, '/family/money').marks
    expect(marks).toEqual([{ id: 'a', label: 'A', row: undefined, href: '/family/money' }])
  })
})
