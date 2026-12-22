// Guard: the roommate and Campus Living staff apps stay in step with the server's catalogue (ConstituentCatalog.cs) and their seeded accounts (db/seed/48-living-personas.sql).
import { readFileSync } from 'node:fs'
import { describe, expect, it } from 'vitest'
import { LIVING_HOUSEHOLD_APP, LIVING_TEAM_APP } from '../features/constituent/domain/livingPersonas'
import { constituentTabIcon } from '../features/constituent/shell/constituentIcons'
import { LIVING_ROLE_ACCOUNTS } from '../shared/living/livingAccounts'
import { productForDomain } from '../shared/product/product'
import { CircleCheck } from '../shared/ui/icons'

const catalogue = readFileSync('server/CampusInsights.Api/Domain/ConstituentCatalog.cs', 'utf8')
const rules = [...catalogue.matchAll(/R\("living", "(\w+)", "([^"]+)", "([^"]*)"\)/g)].map((m) => ({ code: m[1]!, name: m[2]!, tabs: m[3]!.split(',') }))
const seed = readFileSync('db/seed/48-living-personas.sql', 'utf8')
const apps = [LIVING_HOUSEHOLD_APP, LIVING_TEAM_APP]
const profiles = apps.flatMap((app) => app.profiles.map((profile) => ({ app, profile })))

describe('Campus Living personas', () => {
  it('have the same names and tabs on the server and the client', () => {
    expect(rules.map((r) => r.code.toLowerCase()).sort()).toEqual(profiles.map((p) => p.profile.code).sort())
    for (const r of rules) {
      const { app, profile } = profiles.find((p) => p.profile.code === r.code.toLowerCase())!
      expect(profile.name).toBe(r.name)
      expect([...profile.tabs]).toEqual(r.tabs)
      for (const t of r.tabs) expect(app.tabs.some((x) => x.key === t), t).toBe(true)
    }
  })
  it('cover each of the twelve features of each persona once, in at most six tabs', () => {
    for (const { app, profile } of profiles) {
      const sources = app.tabs.filter((t) => profile.tabs.includes(t.key)).flatMap((t) => t.pages.map((p) => p.source))
      expect(sources, profile.code).toHaveLength(12)
      expect(new Set(sources).size, profile.code).toBe(12)
      expect(profile.tabs.length, profile.code).toBeLessThanOrEqual(4)
      for (const t of profile.tabs) expect(constituentTabIcon('living', t), t).not.toBe(CircleCheck)
    }
    for (const app of apps) expect(new Set(app.tabs.map((t) => t.key)).size).toBe(app.tabs.length)
  })
  it('each have a seeded account that signs in to Campus Living', () => {
    expect(LIVING_ROLE_ACCOUNTS).toHaveLength(4)
    for (const a of LIVING_ROLE_ACCOUNTS) {
      const row = new RegExp(`\\(N'${a.username.replace(/\./g, '\\.')}',N'${a.name}',N'(\\w+)',N'\\w+',N'(\\w+)',`).exec(seed)
      expect(productForDomain(row?.[1] ?? ''), a.username).toBe('living')
      expect(rules.find((r) => r.code === row?.[2])?.name, a.username).toBe(a.role)
    }
  })
})
