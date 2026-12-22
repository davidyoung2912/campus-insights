// Guard: staff conversations never reach another audience (collaboration C2d). Only the thread code and the staff comment stores read or write comm threads; no
// resident, family, vendor, applicant or partner store does.
import { readdirSync, readFileSync, statSync } from 'node:fs'
import { basename, join, sep } from 'node:path'
import { describe, expect, it } from 'vitest'

const walk = (dir: string): string[] => readdirSync(dir).flatMap((n) => (statSync(join(dir, n)).isDirectory() ? walk(join(dir, n)) : [join(dir, n)]))
const api = walk('server/CampusInsights.Api').filter((f) => f.endsWith('.cs') && !f.includes(`${sep}bin${sep}`) && !f.includes(`${sep}obj${sep}`))

describe('conversation sides', () => {
  it('keeps staff threads in the staff stores', () => {
    const allowed = ['ActionStore.cs', 'DemoResetStore.cs', 'MycroftFindingReadStore.cs', 'PlaceStore.cs', 'TeamworkStore.cs', 'ThreadShared.cs', 'ThreadSql.cs', 'ThreadStore.cs']
    const users = api.filter((f) => /\bcomm\.(Thread|ThreadRead|Message|MessageRevision|Mention|Reaction)\b|ThreadSql\./.test(readFileSync(f, 'utf8'))).map((f) => basename(f))
    expect(users.filter((f) => !allowed.includes(f))).toEqual([])
    expect(users).toContain('ThreadStore.cs')
  })
})
