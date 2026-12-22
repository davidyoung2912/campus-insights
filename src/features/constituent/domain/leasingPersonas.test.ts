import { describe, expect, it } from 'vitest'
import { APPS, canReachTab, findProfile, homeTab, pagesFor, tabsFor } from './apps'
import { LEASING_PERSONA_PROFILES, LEASING_PERSONA_TABS } from './leasingPersonas'

const app = APPS.leasing

describe('the Campus Leasing personas', () => {
  it('give every one of the 72 features of LE02 to LE07 one page', () => {
    const sources = LEASING_PERSONA_TABS.flatMap((t) => t.pages.map((p) => p.source))
    expect(sources).toHaveLength(72)
    expect(new Set(sources).size).toBe(72)
  })
  it('keeps every page key unique in its tab', () => {
    for (const t of LEASING_PERSONA_TABS) expect(new Set(t.pages.map((p) => p.key)).size, t.key).toBe(t.pages.length)
  })
  it('never lets one persona reach another\'s sections, except the public ones', () => {
    const open = new Set(['tour', 'ask', 'apply', 'application'])
    for (const a of LEASING_PERSONA_PROFILES) for (const b of LEASING_PERSONA_PROFILES) {
      if (a === b) continue
      for (const t of a.tabs) if (!open.has(t)) expect(canReachTab(b, t), `${b.code} ${t}`).toBe(false)
    }
  })
  it('gives a staff account a Home with no public browsing pages', () => {
    for (const p of app.profiles) {
      const home = tabsFor(app, p)[0]!
      expect(pagesFor(p, home).map((x) => x.key).includes('search'), p.code).toBe(!p.team)
      expect(homeTab(app, p)).toBe(home)
    }
    expect(findProfile(app, 'consultant')!.team).toBe(true)
  })
  it('keeps the phone menu to at most six entries', () => {
    for (const p of app.profiles) expect(tabsFor(app, p).length, p.code).toBeLessThanOrEqual(6)
  })
})
