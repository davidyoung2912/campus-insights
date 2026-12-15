// Guard: the Mycroft Simulator (docs/mycroft-plan.md section 9) changes demonstration facts only through eight fixed procedures, installed only on a demonstration database, and the API's list of what
// a scenario can use is the same rule as the procedure's. A free-text parameter, a write from C# to a fact table or a drifted list fails here.
import { readFileSync } from 'node:fs'
import { describe, expect, it } from 'vitest'

const read = (p: string) => readFileSync(p, 'utf8')
const proc = read('db/mycroft-simulator.sql')
const store = read('server/CampusInsights.Api/Data/SimulatorStore.cs')
const seed = read('db/seed/13-mycroft.sql')
const manifest = JSON.parse(read('db/reset-manifest.json')) as { steps: { file: string; kind: string }[] }
const runAll = read('db/run-all.sql')
const roles = read('db/03-roles.sql')

const PROCS = ['usp_Sim_StallApplications', 'usp_Sim_RecoverApplications', 'usp_Sim_CriticalWorkOrder', 'usp_Sim_RecoverWorkOrder', 'usp_Sim_SlipPace', 'usp_Sim_RecoverPace', 'usp_Sim_ExpenseOverrun', 'usp_Sim_RecoverExpense']
const inList = (sql: string, column: string): string[] | undefined => {
  const m = new RegExp(column + ' (?:NOT )?IN \\(([^)]*)\\)').exec(sql)
  return m ? [...m[1]!.matchAll(/N'([A-Z_]+)'/g)].map((x) => x[1]!).sort() : undefined
}

describe('Mycroft simulator procedures', () => {
  it('are exactly the eight fixed procedures, each running as its owner', () => {
    const found = [...proc.matchAll(/CREATE OR ALTER PROCEDURE mycroft\.(\w+)/g)].map((m) => m[1])
    expect(found).toEqual(PROCS)
    expect([...proc.matchAll(/^WITH EXECUTE AS OWNER AS$/gm)]).toHaveLength(8)
  })

  it('take codes, counts and times only, never free text or a statement', () => {
    const params = [...proc.matchAll(/CREATE OR ALTER PROCEDURE mycroft\.\w+ ([^\n]*)\n/g)].map((m) => m[1]!)
    for (const p of params) expect(p, p).not.toMatch(/NVARCHAR\((MAX|\d{3,})\)/)
    expect(proc).not.toMatch(/\bEXEC(UTE)?\s*\(|sp_executesql/i)
  })

  it('are called from C# by name and nothing in C# writes a fact table itself', () => {
    for (const p of PROCS) expect(store, p).toContain('mycroft.' + p)
    expect(store).not.toMatch(/\b(INSERT|UPDATE|DELETE)\s+(INTO\s+)?dw\./)
  })

  it('are installed after the capture, in the manifest and in run-all, and only on a demonstration database', () => {
    const files = manifest.steps.map((s) => s.file)
    expect(files.indexOf('mycroft-simulator.sql')).toBe(files.indexOf('mycroft-capture-sim.sql') + 1)
    expect(manifest.steps.find((s) => s.file === 'mycroft-simulator.sql')?.kind).toBe('capture')
    expect(runAll).toContain('mycroft-simulator.sql')
    expect(proc).toMatch(/DEMONSTRATION DATABASES ONLY/)
    expect(proc).toMatch(/CampusInsightsDatabase/)
    // The API may run each simulator procedure and nothing else in the schema: no schema-wide EXECUTE (docs/sql-design-review.md, 4c).
    const procs = [...proc.matchAll(/CREATE OR ALTER PROCEDURE mycroft\.(usp_Sim_\w+)/g)].map((m) => m[1]!)
    expect(procs.length).toBeGreaterThanOrEqual(8)
    for (const p of procs) {
      expect(roles).toContain(`IF OBJECT_ID(N'mycroft.${p}', N'P') IS NOT NULL EXEC(N'GRANT EXECUTE ON OBJECT::mycroft.${p} TO ci_api');`)
    }
    expect(roles).not.toMatch(/GRANT EXECUTE ON SCHEMA::mycroft/)
    expect(roles).toMatch(/REVOKE EXECUTE ON SCHEMA::mycroft FROM ci_api/)
  })
})

describe('what a scenario can use', () => {
  const leasing = /N'LEAS-001'[\s\S]*?N'(\{"untuned":true,"stageSlaHours"[^']*)'/.exec(seed)![1]!
  const params = JSON.parse(leasing) as { stageSlaHours: Record<string, number>; closedStatuses: string[] }

  it('is the stages the rule watches and the statuses it ignores, in the procedure and in the API list', () => {
    const stages = Object.keys(params.stageSlaHours).sort()
    const closed = [...params.closedStatuses].sort()
    expect(inList(proc, 'a.CurrentStageCode'), 'procedure stages').toEqual(stages)
    expect(inList(store, 'a.CurrentStageCode'), 'API stages').toEqual(stages)
    expect(inList(proc, 'a.ApplicationStatusCode'), 'procedure statuses').toEqual(closed)
    expect(inList(store, 'a.ApplicationStatusCode'), 'API statuses').toEqual(closed)
  })

  it('puts the stalled applications in a stage the rule has a service level for', () => {
    expect(Object.keys(params.stageSlaHours)).toContain('APPLICATION_SUBMITTED')
    expect(Object.keys(params.stageSlaHours)).toContain('APPROVED')
  })
})
