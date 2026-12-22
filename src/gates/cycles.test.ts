// Guard: every kind of evidence has a branch in the evidence query, and seed 81's month close matches the template (collaboration C7).
import { readFileSync } from 'node:fs'
import { describe, expect, it } from 'vitest'

const rules = readFileSync('server/CampusInsights.Api/Domain/CycleRules.cs', 'utf8')
const store = readFileSync('server/CampusInsights.Api/Data/CycleStore.cs', 'utf8')
const seed = readFileSync('db/seed/81-cycles-commentary.sql', 'utf8')

describe('operating cycles', () => {
  it('can check every kind of evidence', () => {
    const codes = [...rules.matchAll(/public const string \w+ = "([A-Z_]+)";/g)].map((m) => m[1]!).filter((c) => c.includes('_') || c === 'DATA_CURRENT')
    const evidence = rules.slice(rules.indexOf('class Evidence'), rules.indexOf('IReadOnlyList<string> All'))
    const mine = codes.filter((c) => evidence.includes(`"${c}"`))
    expect(mine.length).toBe(14)
    expect(mine.filter((c) => !store.includes(`N'${c}'`))).toEqual([])
  })

  it('seeds the month close the code describes', () => {
    const block = rules.slice(rules.indexOf('new("MONTH_CLOSE"'), rules.indexOf('new("LEASING_REVIEW"'))
    const steps = [...block.matchAll(/(?:Org|Each)\("([A-Z_]+)", "([^"]+)", (?:"[A-Z_]+"|null), (?:\w+|null), (-?\d+)/g)]
    expect(steps.length).toBe(8)
    for (const [, code, title, day] of steps) expect(seed).toMatch(new RegExp(`N'${code}',N'${title}',[^)]*?,${day},[01],`))
  })
})
