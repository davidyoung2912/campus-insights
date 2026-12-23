// Guard (industry expansion V7a): facts change during a season only through the procedures of db/sim-procedures.sql, which only SeasonStore calls, and every one of them journals.
import { readdirSync, readFileSync, statSync } from 'node:fs'
import { join, sep } from 'node:path'
import { describe, expect, it } from 'vitest'

const walk = (dir: string): string[] => readdirSync(dir).flatMap((n) => (statSync(join(dir, n)).isDirectory() ? walk(join(dir, n)) : [join(dir, n)]))
const api = walk('server/CampusInsights.Api').filter((f) => f.endsWith('.cs') && !f.includes(`${sep}bin${sep}`) && !f.includes(`${sep}obj${sep}`))
const procedures = readFileSync('db/sim-procedures.sql', 'utf8')
const roles = readFileSync('db/03-roles.sql', 'utf8')
const names = [...procedures.matchAll(/^CREATE OR ALTER PROCEDURE (app\.\w+)/gm)].map((m) => m[1]!)

describe('living simulation writer', () => {
  it('has the three procedures, each granted to the API role', () => {
    expect(names).toEqual(['app.usp_SimStartSeason', 'app.usp_SimAdvanceWeek', 'app.usp_SimReset'])
    for (const name of names) expect(roles).toContain(`GRANT EXECUTE ON OBJECT::${name} TO ci_api`)
  })

  it('is called by SeasonStore and nothing else', () => {
    const callers = api.filter((f) => /usp_Sim(StartSeason|AdvanceWeek|Reset)\b/.test(readFileSync(f, 'utf8'))).map((f) => f.split(sep).pop())
    expect(callers).toEqual(['SeasonStore.cs'])
  })

  it('journals every fact table it writes, and puts each back', () => {
    const written = [...new Set([...procedures.matchAll(/\b(?:INSERT|UPDATE|DELETE)\s+(?:t\s+FROM\s+|s\s+SET[\s\S]*?FROM\s+@rows r JOIN\s+)?(dw\.\w+)/g)].map((m) => m[1]!.slice(3)))]
    expect(written.length).toBeGreaterThan(0)
    const reset = procedures.slice(procedures.indexOf('PROCEDURE app.usp_SimReset'))
    for (const table of ['FactLeasingPaceSnapshot', 'FactFinancialTransaction', 'FactWorkOrder', 'FactUnitTurn']) {
      expect(procedures).toContain(`N'${table}'`)
      expect(reset).toContain(`dw.${table}`)
    }
    expect(written.filter((t) => !['FactLeasingPaceSnapshot', 'FactFinancialTransaction', 'FactWorkOrder', 'FactUnitTurn'].includes(t))).toEqual([])
  })
})
