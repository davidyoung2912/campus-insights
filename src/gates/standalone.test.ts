// Guard: the repo stays standalone. The real check runs over the whole tree in `scripts/check-standalone.mjs` (`npm run standalone:check`);
// this test makes sure the front-end source itself never names a real company, so `npm run test` catches it too.
import { readdirSync, readFileSync, statSync } from 'node:fs'
import { join } from 'node:path'
import { describe, expect, it } from 'vitest'

const FORBIDDEN = new RegExp(['campus', '[\\s_-]*', 'apartments'].join(''), 'i')

function walk(dir: string): string[] {
  return readdirSync(dir).flatMap((name) => {
    const path = join(dir, name)
    return statSync(path).isDirectory() ? walk(path) : [path]
  })
}

describe('standalone product', () => {
  it('names no real company in src', () => {
    const offenders = walk('src').filter((file) => FORBIDDEN.test(file) || FORBIDDEN.test(readFileSync(file, 'utf8')))
    expect(offenders).toEqual([])
  })
})
