// Guard: the Campus Living About site quotes counts, preview pages, notification limits and the demonstration residents. This reads the code they describe, so a change fails
// here until the words catch up.
import { readFileSync } from 'node:fs'
import { describe, expect, it } from 'vitest'
import { LIVING_ACCOUNTS } from '../shared/living/livingAccounts'
import { LIVING_INTROS } from '../shared/living/livingIntros'
import { ASK_OPTIONS, CATALOGUE_COUNTS, CHANNELS, LIVE_ROUTES, LIVING_SITE_PAGES, NOTIFICATION_CATEGORIES, PREVIEW_ROUTES, QUIET_HOURS } from '../features/about/living/domain/content'
import { PRODUCTS } from '../shared/product/product'

const read = (p: string) => readFileSync(p, 'utf8')
const catalogue = read('server/CampusInsights.Api/Domain/LivingStageCatalog.cs')
const rules = read('server/CampusInsights.Api/Domain/NotificationRules.cs')
const pages = [...catalogue.matchAll(/P\("([^"]+)", "([^"]+)", "([^"]+)", "([^"]+)"(?:, (true|false))?(?:, (true|false))?\)/g)].map((m) => ({
  route: m[6] === 'true' ? `/living/${m[1]}/${m[2]}` : `/living/${m[1]}/${m[2]}/${m[3]}`, preview: m[5] === 'true', key: m[3],
}))
const live = new Set([...(/LivePages = new HashSet<string>\s*\{([\s\S]*?)\};/.exec(catalogue)?.[1] ?? '').matchAll(/"([^"]+)"/g)].map((m) => m[1]))
const hhmm = (min: number) => `${String(Math.floor(min / 60)).padStart(2, '0')}:${String(min % 60).padStart(2, '0')}`

describe('Campus Living About site claims match the code', () => {
  it('quotes the catalogue counts', () => {
    expect(CATALOGUE_COUNTS.phases).toBe([...catalogue.matchAll(/new\(LivingStages\.\w+, "[^"]+", "[^"]+"/g)].length)
    expect(CATALOGUE_COUNTS.tabs).toBe([...catalogue.matchAll(/T\("[^"]+", "[^"]+", "[^"]+", "\w+"/g)].length)
    expect(CATALOGUE_COUNTS.pages).toBe(pages.length)
    expect(CATALOGUE_COUNTS.previews).toBe(pages.filter((p) => p.preview && !live.has(p.key)).length)
    expect(CATALOGUE_COUNTS.live).toBe(pages.filter((p) => live.has(p.key)).length)
  })
  it('lists exactly the preview pages the server has', () => {
    expect([...PREVIEW_ROUTES].sort()).toEqual(pages.filter((p) => p.preview && !live.has(p.key)).map((p) => p.route).sort())
  })
  it('lists exactly the working pages the server has', () => {
    expect([...LIVE_ROUTES].sort()).toEqual(pages.filter((p) => live.has(p.key)).map((p) => p.route).sort())
  })
  it('calls only real pages Preview or Planned in the journey', () => {
    const known = new Set([...pages.map((p) => p.route), '/living/updates', '/living/me'])
    for (const i of LIVING_INTROS) for (const f of i.features) expect(known.has(f.route), f.route).toBe(true)
  })
  it('names every demonstration resident the sign-in page offers, and seeds them', () => {
    const seed = read('db/seed/09-living.sql')
    for (const a of LIVING_ACCOUNTS) expect(seed, a.username).toContain(a.username)
    expect(LIVING_ACCOUNTS).toHaveLength(6)
  })
  it('quotes the notification limits as the rules have them', () => {
    expect(rules).toContain(`CommunityWeeklyCap = 3`)
    expect(rules).toContain(`PromotionWeeklyCap = 1`)
    expect(NOTIFICATION_CATEGORIES.find((c) => c.label === 'Community')?.text).toContain('three a week')
    expect(NOTIFICATION_CATEGORIES.find((c) => c.label === 'Offers')?.text).toContain('one a week')
    const start = Number(/DefaultQuietStart = (\d+) \* 60/.exec(rules)?.[1])
    const end = Number(/DefaultQuietEnd = (\d+) \* 60/.exec(rules)?.[1])
    expect(QUIET_HOURS).toEqual({ start: hhmm(start * 60), end: hhmm(end * 60) })
    expect(CHANNELS.filter((c) => c.real).map((c) => c.label)).toEqual(['In the app'])
    expect(rules).toContain('In-app is the only channel that is real')
  })
  it('has unique pages that the app routes', () => {
    expect(new Set(LIVING_SITE_PAGES.map((p) => p.path)).size).toBe(LIVING_SITE_PAGES.length)
    expect(LIVING_SITE_PAGES).toHaveLength(20)
    expect(PRODUCTS.living.aboutPath).toBe('/living/about')
    expect(read('src/app/App.tsx')).toContain('living/about/*')
    expect(read('src/app/LivingApp.tsx')).toContain('living/about/*')
  })
  it('lists the things a resident can ask exactly as the server offers them', () => {
    const asks = [...read('server/CampusInsights.Api/Domain/AskCatalog.cs').matchAll(/new\("[A-Z_]+", "([^"]+)", "([a-z]+)"/g)].map((m) => [m[1], m[2]] as const)
    const reviews = new Map([...read('server/CampusInsights.Api/Domain/ReviewCatalog.cs').matchAll(/new\("([a-z]+)", "([^"]+)"/g)].map((m) => [m[1]!, m[2]!]))
    expect(ASK_OPTIONS.map((a) => [a.label, a.goesTo])).toEqual(asks.map(([label, code]) => [label, reviews.get(code)]))
  })
  it('says nothing about a real company', () => {
    const text = read('src/features/about/living/domain/content.ts') + read('src/features/about/living/ui/LivingPages.tsx')
    expect(text).not.toMatch(/\b(Yardi|RealPage|Entrata|AppFolio|DocuSign|Stripe|PayPal)\b/)
  })
})
