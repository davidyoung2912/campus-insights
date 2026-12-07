// Guard: the front end never reads or sends an internal database key. Internal keys are BIGINT `...Key` fields (see CLAUDE.md); the API only ever carries public GUIDs.
import { readdirSync, readFileSync, statSync } from 'node:fs'
import { join, sep } from 'node:path'
import { describe, expect, it } from 'vitest'

const walk = (dir: string): string[] => readdirSync(dir).flatMap((n) => (statSync(join(dir, n)).isDirectory() ? walk(join(dir, n)) : [join(dir, n)]))
const production = walk('src').filter((f) => /\.(ts|tsx)$/.test(f) && !/\.test\.tsx?$/.test(f) && !f.includes(`${sep}gates${sep}`))

describe('internal identifiers', () => {
  it('no production source names a database key field', () => {
    const offenders = production.filter((f) => /\b(?!monkey\b|hotkey\b|key\b|Key\b)[a-z]+(?:Property|Lease|Prospect|Vendor|Region|Market|Campus|Resident|User|Action|Exception)Key\b/.test(readFileSync(f, 'utf8')))
    expect(offenders).toEqual([])
  })

  it('the generated API schema declares no internal key property', () => {
    const schema = readFileSync('src/shared/api/schema.d.ts', 'utf8')
    expect(schema.match(/^\s+\w+Key\??: (number|string);$/gm)?.filter((l) => !/idempotencyKey|nextCursor|cacheKey|widgetKey|\bkey\b/.test(l)) ?? []).toEqual([])
  })
})
