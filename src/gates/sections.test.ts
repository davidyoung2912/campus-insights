import { readdirSync, readFileSync } from 'node:fs'
import { describe, expect, it } from 'vitest'
import { SECTION_PLANS } from '../shared/sections/sectionPlans'

/** Page sections guard: every widget key a section plan names is one the server really sends (or a headline strip the catalogue lists), so a renamed widget cannot silently drop into More. */
const api = 'server/CampusInsights.Api'
const source = [...readdirSync(`${api}/Services`).filter((f) => f.endsWith('Builder.cs')).map((f) => readFileSync(`${api}/Services/${f}`, 'utf8')), readFileSync(`${api}/Domain/WidgetCatalog.cs`, 'utf8')].join('\n')

describe('section plans', () => {
  for (const [code, plan] of Object.entries(SECTION_PLANS)) {
    it(`${code} names only widgets the server sends`, () => {
      for (const key of plan.flatMap((s) => s.keys)) expect(source, key).toContain(`"${key}"`)
    })
  }
})
