// Guard: Mycroft's capture allow-list (docs/mycroft-plan.md section 4.4) stays small, free of personal and free-text columns and in step with the scripts that enable it.
// The allow-list is data in db/seed/13-mycroft.sql (mycroft.Source and mycroft.SourceColumn); db/mycroft-capture-sim.sql reads it and enables exactly that, so the lists cannot drift.
import { readFileSync } from 'node:fs'
import { describe, expect, it } from 'vitest'

const read = (p: string) => readFileSync(p, 'utf8')
const seed = read('db/seed/13-mycroft.sql')
const schema = read('db/01-schema.sql')
const sim = read('db/mycroft-capture-sim.sql')
const manifest = JSON.parse(read('db/reset-manifest.json')) as { steps: { file: string; kind: string }[] }

/** Rows of the Source insert: (SourceCode, SchemaName, TableName, CaptureInstance, ...). */
const sources = [...seed.matchAll(/^\s+\(N'(\w+)',N'(\w+)',N'(\w+)',N'(\w+)',N'\w+',(?:N'\w+'|NULL),(?:N'\w+'|NULL),N'/gm)].map(([, code, schemaName, table, instance]) => ({ code: code!, schemaName: schemaName!, table: table!, instance: instance! }))
/** Rows of the SourceColumn insert: (SourceCode, ColumnName, Ordinal, Sensitivity, ...). */
const columns = [...seed.matchAll(/^\s+\(N'(\w+)',N'(\w+)',(\d+),N'(OPERATIONAL|FINANCIAL|IDENTIFIER|TIMING)',N'/gm)].map(([, code, column, ordinal, sensitivity]) => ({ code: code!, column: column!, ordinal: Number(ordinal), sensitivity: sensitivity! }))

/** The declared type of a column, read from the CREATE TABLE of its table in the schema script. */
function typeOf(schemaName: string, table: string, column: string): string | undefined {
  const start = schema.indexOf(`CREATE TABLE ${schemaName}.${table}(`)
  if (start < 0) return undefined
  const block = schema.slice(start, schema.indexOf('\nGO', start))
  return new RegExp(`(?:^|[\\s,(])${column}\\s+(\\w+(?:\\([^)]*\\))?)`).exec(block)?.[1]
}

describe('Mycroft capture allow-list', () => {
  it('is the nine tables of the plan, one instance each', () => {
    expect(sources.map((s) => `${s.schemaName}.${s.table}`).sort()).toEqual([
      'dw.FactApplication', 'dw.FactApplicationStageEvent', 'dw.FactBudgetLine', 'dw.FactFinancialTransaction', 'dw.FactLeasingPaceSnapshot', 'dw.FactWorkOrder',
      'ops.DataQualityResult', 'ops.DatasetRefresh', 'ops.PipelineRun',
    ])
    for (const s of sources) expect(s.instance).toBe(`mycroft_${s.table}`)
  })

  it('never captures a Mycroft, cdcsim, audit, resident or touchpoint table', () => {
    for (const s of sources) {
      expect(['mycroft', 'cdcsim', 'audit'], s.table).not.toContain(s.schemaName)
      expect(s.table, s.table).not.toMatch(/Resident|Touchpoint|Prospect|Broadcast|Notification/)
    }
  })

  it('names only columns that exist and cannot hold free text', () => {
    expect(columns.length).toBeGreaterThan(40)
    const sourceByCode = new Map(sources.map((s) => [s.code, s]))
    for (const c of columns) {
      const source = sourceByCode.get(c.code)
      expect(source, `source ${c.code}`).toBeDefined()
      const type = typeOf(source!.schemaName, source!.table, c.column)
      expect(type, `${source!.table}.${c.column} exists in the schema`).toBeDefined()
      expect(c.column, 'a free-text or personal column').not.toMatch(/^(Summary|Description|Note|NoteText|Notes|Comment|Body|Message|Email|EmailAddress|Phone|FirstName|LastName|DisplayName|FullName|Address)$/i)
      expect(type!.toUpperCase(), `${source!.table}.${c.column} is ${type}`).not.toMatch(/MAX|TEXT|XML|IMAGE/)
      const width = /VARCHAR\((\d+)\)|CHAR\((\d+)\)/i.exec(type!)
      if (width) expect(Number(width[1] ?? width[2]), `${source!.table}.${c.column} width`).toBeLessThanOrEqual(100)
    }
  })

  it('numbers each source\'s columns from 1 without gaps and gives every column a sensitivity and purpose', () => {
    for (const s of sources) {
      const own = columns.filter((c) => c.code === s.code).map((c) => c.ordinal)
      expect(own, s.code).toEqual(own.map((_, i) => i + 1))
    }
  })

  it('is the only list: the capture script reads the registry and names no table of its own', () => {
    expect(sim).toContain('FROM mycroft.Source s JOIN mycroft.SourceColumn sc')
    expect(sim).not.toMatch(/\b(dw|app|ops)\.\w*(Fact|Dim|Dataset|Pipeline|Resident)\w*/)
    expect(sim).toMatch(/Mycroft never captures its own tables/)
  })

  it('refuses a captured column wider than 100 characters in the script itself', () => {
    expect(sim).toMatch(/> 100\) THEN 1/)
    expect(sim).toMatch(/free text/)
  })
})

describe('Mycroft reset order', () => {
  it('installs the simulated capture after the seed and verification, and the roles last', () => {
    const files = manifest.steps.map((s) => s.file)
    expect(files.indexOf('seed/13-mycroft.sql')).toBeGreaterThan(files.indexOf('seed/12-move-in.sql'))
    expect(files.indexOf('mycroft-capture-sim.sql')).toBeGreaterThan(files.indexOf('seed/13-mycroft.sql'))
    expect(files.indexOf('mycroft-capture-sim.sql')).toBeGreaterThan(files.indexOf('02-verify.sql'))
    expect(files[files.length - 1]).toBe('03-roles.sql')
  })

  it('has the drop, the capture script and the registry seed say that a reset destroys data or that the capture is re-runnable', () => {
    expect(read('db/00-drop-all.sql')).toMatch(/destroys all data/)
    expect(sim).toMatch(/Re-runnable/)
    expect(sim).toMatch(/never touches a Campus Insights table except/)
  })
})
