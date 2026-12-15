import { readFileSync } from 'node:fs'
import { describe, expect, it } from 'vitest'
import { CONTACTS, FIRST_48 } from '../features/living/domain/moveIn'

const read = (p: string) => readFileSync(new URL(`../../${p}`, import.meta.url), 'utf8')
const catalogue = read('server/CampusInsights.Api/Domain/LivingStageCatalog.cs')
const rules = read('server/CampusInsights.Api/Domain/MoveInRules.cs')
const tabPage = read('src/features/living/ui/LivingTabPage.tsx')
const seed = read('db/seed/12-move-in.sql')
const schema = read('db/01-schema.sql')
const verify = read('db/02-verify.sql')

const live = [...(/LivePages = new HashSet<string>\s*\{([\s\S]*?)\};/.exec(catalogue)?.[1] ?? '').matchAll(/"([^"]+)"/g)].map((m) => m[1])

describe('Campus Living CL8 move-in stays in step', () => {
  it('draws every live page the server lists, and only those', () => {
    const drawn = [...(/const LIVE_PAGES[\s\S]*?\n}\n/.exec(tabPage)?.[0] ?? '').matchAll(/^\s+'?([a-z0-9-]+)'?: \(p\)/gm)].map((m) => m[1])
    expect(drawn.sort()).toEqual([...live].sort())
    expect(live.length).toBe(28)
  })

  it('has one checklist catalogue: the codes in the rules are the codes the schema script and verify accept', () => {
    const codes = [...rules.matchAll(/new\("([a-z-]+)", Group/g)].map((m) => m[1])
    expect(codes.length).toBe(8)
    for (const c of codes) expect(verify, c).toContain(`N'${c}'`)
    for (const m of seed.matchAll(/N'([a-z]+(?:-[a-z]+)+)'/g)) if (!/^(entry-door|walls-floor|lights-power)$/.test(m[1]) && !['demo-living'].includes(m[1])) expect(codes.concat(['entry-door', 'walls-floor', 'lights-power']), m[1]).toContain(m[1])
  })

  it('has the eight inspection areas in the rules, the seed and the schema check', () => {
    const areas = [...rules.matchAll(/\("([a-z-]+)", "[^"]+"\)/g)].map((m) => m[1]).filter((a) => ['entry-door', 'walls-floor', 'windows', 'bedroom', 'bathroom', 'kitchen', 'appliances', 'lights-power'].includes(a))
    expect(areas.length).toBe(8)
    for (const a of areas) expect(seed, a).toContain(`N'${a}'`)
    expect(schema).toContain("CK_ResidentInspection_Defect")
  })

  it('keeps an identifier out of every route: slots by public id, items and areas by code', () => {
    const endpoints = read('server/CampusInsights.Api/Endpoints/MoveInEndpoints.cs')
    expect([...endpoints.matchAll(/"(\/[^"]+)"/g)].map((m) => m[1]).filter((r) => r.includes('{'))).toEqual(['/readiness/{itemCode}/act', '/inspection/{areaCode}'])
    expect(schema).toMatch(/app\.MoveInSlot[\s\S]*PublicId UNIQUEIDENTIFIER/)
  })

  it('keeps the guide and contacts free of company names and Insights words', () => {
    const words = JSON.stringify([FIRST_48, CONTACTS])
    for (const bad of ['Campus Insights', 'portfolio', 'Mycroft', 'Winston', 'KPI', 'NOI']) expect(words, bad).not.toContain(bad)
  })
})
