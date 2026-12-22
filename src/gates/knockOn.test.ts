// Guard: every knock-on rule in the code has its switch row in seed 80, and the schema's words match the rules (collaboration C5).
import { readFileSync } from 'node:fs'
import { describe, expect, it } from 'vitest'

const rules = readFileSync('server/CampusInsights.Api/Domain/EarlyWarningRules.cs', 'utf8')
const seed = readFileSync('db/seed/80-early-warning.sql', 'utf8')
const codes = [...rules.matchAll(/^\s+new\("([A-Z_]+)", "[^"]+", \[/gm)].map((m) => m[1]!)

describe('knock-on rules', () => {
  it('each have a switch row', () => {
    expect(codes.length).toBe(11)
    expect(codes.filter((c) => !seed.includes(`(N'${c}')`))).toEqual([])
  })

  it('each have wording and a finding query', () => {
    const store = readFileSync('server/CampusInsights.Api/Data/EarlyWarningStore.cs', 'utf8')
    expect(codes.filter((c) => !rules.includes(`"${c}" => `) || !store.includes(`N'${c}'`))).toEqual([])
  })
})
