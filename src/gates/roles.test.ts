// Guard: db/03-roles.sql grants the API role exactly the writes the API makes. A new write without a grant fails at run time for anyone connecting as ci_api, and a grant nothing uses is excess.
import { readdirSync, readFileSync, statSync } from 'node:fs'
import { join, sep } from 'node:path'
import { describe, expect, it } from 'vitest'

const walk = (dir: string): string[] => readdirSync(dir).flatMap((n) => (statSync(join(dir, n)).isDirectory() ? walk(join(dir, n)) : [join(dir, n)]))
const api = walk('server/CampusInsights.Api').filter((f) => f.endsWith('.cs') && !f.includes(`${sep}bin${sep}`) && !f.includes(`${sep}obj${sep}`))
const SCHEMAS = 'ref|stg|dw|sem|app|ops|audit|mycroft|cdcsim|comm'

/** "INSERT ops.AiUsage" and the like, from the SQL in the C# source. A MERGE needs both INSERT and UPDATE (and DELETE if it deletes). */
function writes(source: string): string[] {
  const found: string[] = []
  const direct = new RegExp(`\\b(INSERT(?:\\s+INTO)?|UPDATE|DELETE(?:\\s+FROM)?|MERGE(?:\\s+INTO)?)\\s+((?:${SCHEMAS})\\.\\w+)`, 'g')
  for (const [, verb, table] of source.matchAll(direct)) {
    const v = verb!.split(/\s+/)[0]!
    for (const needed of v === 'MERGE' ? ['INSERT', 'UPDATE'] : [v]) found.push(`${needed} ${table}`)
  }
  // "UPDATE x SET ... FROM schema.Table x": resolve the alias inside the same raw string.
  for (const [, sql] of source.matchAll(/"""([\s\S]*?)"""/g)) {
    for (const [, verb, alias] of sql!.matchAll(/\b(UPDATE|DELETE)\s+([a-z]\w*)\s+(?:SET|FROM)\b/g)) {
      const table = new RegExp(`\\b(?:FROM|JOIN)\\s+((?:${SCHEMAS})\\.\\w+)\\s+(?:AS\\s+)?${alias}\\b`).exec(sql!)?.[1]
      if (table) found.push(`${verb} ${table}`)
    }
  }
  return found
}

const roles = readFileSync('db/03-roles.sql', 'utf8')
const grants = [...roles.matchAll(/^GRANT ([A-Z, ]+) ON (SCHEMA|OBJECT)::([\w.]+) TO ci_api;/gm)].map(([, verbs, kind, name]) => ({ verbs: verbs!.split(',').map((v) => v.trim()), kind: kind!, name: name! }))
const needed = [...new Set(api.flatMap((f) => writes(readFileSync(f, 'utf8'))))].sort()

describe('database role of the API', () => {
  it('finds the writes it is meant to check', () => {
    expect(needed).toEqual(expect.arrayContaining(['INSERT ops.AiUsage', 'INSERT audit.AuditEvent', 'UPDATE dw.MappingEntry', 'UPDATE app.ForecastVersion']))
  })

  it('grants every write the API makes', () => {
    const missing = needed.filter((w) => {
      const [verb, table] = w.split(' ') as [string, string]
      return !grants.some((g) => g.verbs.includes(verb) && (g.kind === 'SCHEMA' ? table.startsWith(`${g.name}.`) : g.name === table))
    })
    expect(missing).toEqual([])
  })

  it('grants no table write the API does not make', () => {
    const excess = grants.filter((g) => g.kind === 'OBJECT').flatMap((g) => g.verbs.map((v) => `${v} ${g.name}`)).filter((w) => !needed.includes(w))
    expect(excess).toEqual([])
  })

  it('never lets the API write a fact or dimension table', () => {
    expect(needed.filter((w) => /\sdw\.(Fact|Dim)/.test(w))).toEqual([])
  })
})
