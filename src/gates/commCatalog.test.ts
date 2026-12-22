// Guard: every notice goes through the communication hub (collaboration C1, HUB-01 and 06). Only CommHub inserts bell rows, and every event it is asked for is in the catalogue.
import { readdirSync, readFileSync, statSync } from 'node:fs'
import { join, sep } from 'node:path'
import { describe, expect, it } from 'vitest'

const walk = (dir: string): string[] => readdirSync(dir).flatMap((n) => (statSync(join(dir, n)).isDirectory() ? walk(join(dir, n)) : [join(dir, n)]))
const api = walk('server/CampusInsights.Api').filter((f) => f.endsWith('.cs') && !f.includes(`${sep}bin${sep}`) && !f.includes(`${sep}obj${sep}`))
const sources = new Map(api.map((f) => [f, readFileSync(f, 'utf8')]))
const catalogue = [...readFileSync('server/CampusInsights.Api/Domain/CommCatalog.cs', 'utf8').matchAll(/\bE\("([A-Z0-9_]+)"/g)].map((m) => m[1]!)

describe('communication hub', () => {
  it('is the only writer of bell rows', () => {
    const direct = api.filter((f) => !f.endsWith('CommHub.cs') && /INSERT\s+(INTO\s+)?app\.AppNotification/i.test(sources.get(f)!))
    expect(direct).toEqual([])
  })

  it('has every event code written in the code in its catalogue', () => {
    expect(catalogue.length).toBeGreaterThan(20)
    const raised = new Set<string>()
    for (const [path, text] of sources) {
      for (const m of text.matchAll(/new CommMessage\(([^\n]*?),\s*\[/g)) for (const code of m[1]!.matchAll(/"([A-Z0-9_]+)"/g)) raised.add(code[1]!)
      for (const m of text.matchAll(/NotifyAsync\([^\n]*?"([A-Z]+_[A-Z_]+)"/g)) raised.add(m[1]!)
      if (path.endsWith('FollowThroughStore.cs')) for (const m of text.matchAll(/RecordAsync\([^\n]*?userKey, "([A-Z_]+)"/g)) raised.add(m[1]!)
      if (path.endsWith('FollowThroughStore.cs')) for (const m of text.matchAll(/accept \? "([A-Z_]+)" : "([A-Z_]+)"/g)) raised.add(m[1]!).add(m[2]!)
      for (const m of text.matchAll(/new ExceptionNotice\([^,]+,\s*"([A-Z_]+)"/g)) raised.add(m[1]!)
    }
    const activityOnly = ['MEASURE_SET', 'TEAM_SET', 'CLAIMED']
    expect(raised.size).toBeGreaterThan(12)
    expect([...raised].filter((c) => !activityOnly.includes(c) && !catalogue.includes(c))).toEqual([])
  })
})
