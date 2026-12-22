import { readFileSync } from 'node:fs'
import { join } from 'node:path'
import { describe, expect, it } from 'vitest'
import { LIVING_ACCOUNTS, LIVING_ROLE_ACCOUNTS } from '../../shared/living/livingAccounts'
import { DEMO_ACCOUNTS, DEMO_PASSWORD } from './demoAccounts'

const doc = readFileSync(join(__dirname, '..', '..', '..', 'docs', 'demo-accounts.md'), 'utf8')

describe('demo accounts', () => {
  it('lists the same sixteen users, and the same password, as docs/demo-accounts.md', () => {
    const documented = [...doc.matchAll(/^\| `(demo\.[a-z0-9.]+)` \|/gm)].map((m) => m[1]).filter((u) => !/^demo\.(living|family|crew|leasing|connect)\./.test(u))
    expect(DEMO_ACCOUNTS.map((a) => a.username)).toEqual(documented)
    expect(DEMO_ACCOUNTS).toHaveLength(16)
    expect(doc).toContain(`\`${DEMO_PASSWORD}\``)
  })

  it('lists the six Campus Living residents, in the order of the journey, as docs/demo-accounts.md does', () => {
    // The roommate and Living staff accounts (LVP1) are listed apart; src/gates/livingPersonas.test.ts keeps those.
    const documented = [...doc.matchAll(/^\| `(demo\.living\.[a-z0-9]+)` \|/gm)].map((m) => m[1]).filter((u) => !LIVING_ROLE_ACCOUNTS.some((a) => a.username === u))
    expect(LIVING_ACCOUNTS.map((a) => a.username)).toEqual(documented)
    expect(LIVING_ACCOUNTS).toHaveLength(6)
  })

  it('has no duplicate users', () => {
    expect(new Set(DEMO_ACCOUNTS.map((a) => a.username)).size).toBe(DEMO_ACCOUNTS.length)
  })
})
