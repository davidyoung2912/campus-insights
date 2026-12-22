// Guard: the four Campus apps' client stays in step with the server's relationship catalogue (ConstituentCatalog.cs) and the seeded demonstration accounts (db/seed/15-constituents.sql and 39-leasing-personas.sql, 54-family-personas.sql).
import { readFileSync } from 'node:fs'
import { describe, expect, it } from 'vitest'
import { APPS } from '../features/constituent/domain/apps'
import { CONSTITUENT_ACCOUNTS } from '../shared/constituent/accounts'
import { CONSTITUENT_IDS, PRODUCTS, productForDomain } from '../shared/product/product'

const catalogue = readFileSync('server/CampusInsights.Api/Domain/ConstituentCatalog.cs', 'utf8')
const rules = [...catalogue.matchAll(/R\("(\w+)", "(\w+)", "([^"]+)", "([^"]*)"(?:, "([^"]*)")?\)/g)].filter((m) => m[1] !== 'living').map((m) => ({
  product: m[1]!, code: m[2]!, name: m[3]!, tabs: m[4]!.split(',').filter(Boolean),
  pages: Object.fromEntries((m[5] ?? '').split(';').filter(Boolean).map((x) => [x.split('=')[0]!, x.split('=')[1]!.split('|')])) as Record<string, string[]>,
}))
const seed = readFileSync('db/seed/15-constituents.sql', 'utf8')
const leasingSeed = readFileSync('db/seed/39-leasing-personas.sql', 'utf8')
const marketingSeed = readFileSync('db/seed/47-leasing-marketing.sql', 'utf8')
const familySeed = readFileSync('db/seed/54-family-personas.sql', 'utf8')

describe('the server catalogue is read', () => {
  it('finds a rule for every profile of every app, and no other', () => {
    expect(rules).toHaveLength(19)
    const client = CONSTITUENT_IDS.flatMap((id) => APPS[id].profiles.filter((p) => !(APPS[id].publicEntry && p.code === 'visitor')).map((p) => `${id}:${p.code}`)).sort()
    expect(rules.map((r) => `${r.product}:${r.code.toLowerCase()}`).sort()).toEqual(client)
  })
})

describe('client words and server access agree', () => {
  for (const r of rules) {
    it(`${r.product} ${r.code}: same name, tabs and pages`, () => {
      const p = APPS[r.product as keyof typeof APPS].profiles.find((x) => x.code === r.code.toLowerCase())!
      expect(p.name).toBe(r.name)
      expect([...p.tabs]).toEqual(r.tabs)
      expect(Object.fromEntries(Object.entries(p.pageAccess ?? {}).map(([k, v]) => [k, [...v]]))).toEqual(r.pages)
    })
  }
  it('names only tabs the app has, and only pages those tabs have', () => {
    for (const r of rules) {
      const app = APPS[r.product as keyof typeof APPS]
      for (const t of r.tabs) expect(app.tabs.some((x) => x.key === t), `${r.product} ${t}`).toBe(true)
      for (const [t, pages] of Object.entries(r.pages)) for (const pg of pages) expect(app.tabs.find((x) => x.key === t)?.pages.some((x) => x.key === pg), `${r.product} ${t}/${pg}`).toBe(true)
    }
  })
})

describe('the demonstration accounts', () => {
  it('are all seeded, each with the relationship the client expects', () => {
    expect(CONSTITUENT_ACCOUNTS).toHaveLength(19)
    for (const a of CONSTITUENT_ACCOUNTS) {
      // The marketing reviewer (LSG16) is a second account of the marketing relationship, made by its own seed.
      if (a.username === 'demo.leasing.reviewer') {
        expect(marketingSeed).toContain(`N'${a.username}'`)
        expect(marketingSeed).toContain(`N'${a.profile.toUpperCase()}'`)
        continue
      }
      // The family supporter and move-in delegate (FAM5): their own seed, one access domain.
      if (familySeed.includes(`N'${a.username}'`)) {
        expect(a.app, a.username).toBe('family')
        expect(familySeed, a.username).toContain(`(N'${a.username}',N'${a.profile.toUpperCase()}',`)
        continue
      }
      const persona = new RegExp(`\\(N'${a.username.replace(/\./g, '\\.')}',N'\\w+',N'(\\w+)',N'\\w+',N'(\\w+)',`).exec(leasingSeed)
      if (persona) {
        expect(a.app, a.username).toBe('leasing')
        expect(persona[2], a.username).toBe(a.profile.toUpperCase())
        expect(productForDomain(persona[1]!), a.username).toBe('leasing')
        continue
      }
      expect(seed, a.username).toContain(`N'${a.username}'`)
      const row = new RegExp(`\\(N'${a.username.replace(/\./g, '\\.')}',N'(family|crew|leasing|connect)',N'(\\w+)',`).exec(seed)
      expect(row?.[1], a.username).toBe(a.app)
      expect(row?.[2], a.username).toBe(a.profile.toUpperCase())
    }
  })
  it('belong to the product whose sign-in they use, by access domain', () => {
    for (const a of CONSTITUENT_ACCOUNTS.filter((x) => !leasingSeed.includes(`N'${x.username}'`) && !marketingSeed.includes(`N'${x.username}'`) && !familySeed.includes(`N'${x.username}'`) && x.username !== 'demo.leasing.reviewer')) {
      const domain = new RegExp(`\\(N'${a.username.replace(/\./g, '\\.')}',N'\\w+',N'(\\w+)'\\)`).exec(seed)?.[1]
      expect(productForDomain(domain!), a.username).toBe(a.app)
    }
  })
  it('seeds the FAM5 accounts in the family domain', () => {
    expect(familySeed).toContain("v.GivenName,v.Subject+N'@campusinsights.local',1,N'FAMILY'")
  })
  it('never use Campus Living or Insights people, and only the app that has them', () => {
    expect(CONSTITUENT_ACCOUNTS.every((a) => PRODUCTS[a.app].preview)).toBe(true)
    expect(new Set(CONSTITUENT_ACCOUNTS.map((a) => a.username)).size).toBe(19)
  })
})
