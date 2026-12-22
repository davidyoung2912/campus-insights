import { describe, expect, it } from 'vitest'
import { CONSTITUENT_IDS } from '../../../shared/product/product'
import { APPS, canReachTab, defaultProfile, findProfile, pagesFor, profileFromServer, tabForPath, tabRoute, tabsFor } from './apps'

describe('the four app definitions', () => {
  it('defines every constituent product, with Home first and Me last', () => {
    expect(Object.keys(APPS).sort()).toEqual([...CONSTITUENT_IDS].sort())
    for (const app of Object.values(APPS)) {
      expect(app.tabs[0]!.key, app.id).toBe('home')
      expect(app.tabs.at(-1)!.key, app.id).toBe('me')
      expect(new Set(app.tabs.map((t) => t.key)).size, app.id).toBe(app.tabs.length)
    }
  })
  it('gives every page its words, its phase and its proposal section', () => {
    for (const app of Object.values(APPS)) for (const tab of app.tabs) {
      expect(tab.pages.length, `${app.id}/${tab.key}`).toBeGreaterThan(0)
      expect(tab.blurb.length).toBeGreaterThan(0)
      expect(new Set(tab.pages.map((p) => p.key)).size).toBe(tab.pages.length)
      for (const p of tab.pages) {
        expect(p.intro.length, p.key).toBeGreaterThan(10)
        expect(p.willDo.length, p.key).toBeGreaterThanOrEqual(2)
        expect(p.phase, p.key).toMatch(new RegExp(`^${{ family: 'FAM', crew: 'CRW', leasing: 'LSG', connect: 'CON' }[app.id as 'family']}\\d+$`))
        expect(p.source, p.key).toMatch(/^(\d|LE0|FA0)/)
        expect(['Preview', 'Planned']).toContain(p.status)
      }
    }
  })
  it('lets only profiles name tabs and pages that exist', () => {
    for (const app of Object.values(APPS)) {
      expect(new Set(app.profiles.map((p) => p.code)).size).toBe(app.profiles.length)
      for (const p of app.profiles) {
        for (const k of p.tabs) expect(app.tabs.some((t) => t.key === k), `${app.id}/${p.code}/${k}`).toBe(true)
        for (const [k, pages] of Object.entries(p.pageAccess ?? {})) {
          const tab = app.tabs.find((t) => t.key === k)
          expect(tab, k).toBeDefined()
          for (const pg of pages) expect(tab!.pages.some((x) => x.key === pg), pg).toBe(true)
        }
        expect(p.includes.length).toBeGreaterThan(0)
        expect(p.excludes.length).toBeGreaterThan(0)
        // A relationship that leaves a tab out must say why.
        expect(p.welcome.intro.length, `${app.id}/${p.code} intro`).toBeGreaterThan(40)
        expect(p.welcome.firstSteps.length, `${app.id}/${p.code} steps`).toBe(3)
        if (app.tabs.some((t) => !canReachTab(p, t.key))) expect(p.lockedNote.length, `${app.id}/${p.code}`).toBeGreaterThan(0)
      }
    }
  })
  it('opens only Campus Leasing without signing in, as its visitor', () => {
    for (const app of Object.values(APPS)) expect(!!defaultProfile(app), app.id).toBe(app.id === 'leasing')
    expect(defaultProfile(APPS.leasing)!.code).toBe('visitor')
  })
  it('shows an emergency contact only the building notices', () => {
    const app = APPS.family
    const p = findProfile(app, 'emergency')!
    expect(tabsFor(app, p).map((t) => t.key)).toEqual(['home', 'move-in', 'contacts', 'me'])
    expect(pagesFor(p, app.tabs.find((t) => t.key === 'move-in')!).map((x) => x.key)).toEqual(['notices'])
    expect(canReachTab(p, 'money')).toBe(false)
  })
  it('gives the supporter and delegate their own sections, all twelve features each, and none of the money or documents', () => {
    const app = APPS.family
    for (const [code, source] of [['supporter', 'FA01'], ['delegate', 'FA04']] as const) {
      const p = findProfile(app, code)!
      const own = tabsFor(app, p).filter((t) => t.key !== 'home' && t.key !== 'me')
      expect(own.map((t) => t.key)).toEqual([...p.tabs])
      const sources = own.flatMap((t) => pagesFor(p, t)).map((x) => x.source)
      expect(new Set(sources).size, code).toBe(12)
      expect(sources.every((s) => s.startsWith(source)), code).toBe(true)
      expect(canReachTab(p, 'money') || canReachTab(p, 'documents') || canReachTab(p, 'move-in'), code).toBe(false)
    }
  })
  it('keeps a technician out of invoices and crew planning', () => {
    const p = findProfile(APPS.crew, 'technician')!
    expect(canReachTab(p, 'invoices')).toBe(false)
    expect(canReachTab(p, 'turns')).toBe(true)
    expect(pagesFor(p, APPS.crew.tabs.find((t) => t.key === 'turns')!).map((x) => x.key)).toEqual(['schedule'])
    expect(canReachTab(p, 'jobs')).toBe(true)
  })
  it('keeps resident-level records out of every Campus Connect profile', () => {
    for (const p of APPS.connect.profiles) expect(p.excludes.join(' ')).toMatch(/Resident-level records/)
  })
  it('maps addresses to tabs and back', () => {
    const app = APPS.family
    expect(tabForPath(app, '/family')?.key).toBe('home')
    expect(tabForPath(app, '/family/money/pay')?.key).toBe('money')
    expect(tabForPath(app, '/family/me')?.key).toBe('me')
    const money = app.tabs.find((t) => t.key === 'money')!
    expect(tabRoute(app, money)).toBe('/family/money')
    expect(tabRoute(app, money, 'pay')).toBe('/family/money/pay')
    expect(tabRoute(app, money, 'charges')).toBe('/family/money')
    expect(tabRoute(app, app.tabs[0]!)).toBe('/family')
  })
  it('names no real company, university or person', () => {
    const text = JSON.stringify(APPS)
    expect(text).not.toMatch(/Entrata|Yardi|RealPage|University of|State University/i)
  })
})

describe('a profile built from the server\'s answer', () => {
  it('keeps the app\'s words and takes the tabs and pages from the server', () => {
    const p = profileFromServer(APPS.family, 'EMERGENCY', ['move-in'], { 'move-in': ['notices'] })!
    expect(p.name).toBe('Emergency contact')
    expect([...p.tabs]).toEqual(['move-in'])
    expect(p.pageAccess).toEqual({ 'move-in': ['notices'] })
    expect(canReachTab(p, 'money')).toBe(false)
  })
  it('lets the server narrow a relationship the client words describe more widely', () => {
    const p = profileFromServer(APPS.crew, 'TECHNICIAN', ['jobs'], {})!
    expect([...p.tabs]).toEqual(['jobs'])
    expect(p.pageAccess).toBeUndefined()
  })
  it('shows nothing for a relationship the client has no words for', () => {
    expect(profileFromServer(APPS.family, 'LANDLORD', ['money'], {})).toBeUndefined()
  })
})
