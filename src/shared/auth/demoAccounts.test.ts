import { readFileSync } from 'node:fs'
import { join } from 'node:path'
import { describe, expect, it } from 'vitest'
import { DEMO_ACCOUNTS, DEMO_PASSWORD } from './demoAccounts'

const doc = readFileSync(join(__dirname, '..', '..', '..', 'docs', 'demo-accounts.md'), 'utf8')

describe('demo accounts', () => {
  it('lists the same sixteen users, and the same password, as docs/demo-accounts.md', () => {
    const documented = [...doc.matchAll(/^\| `(demo\.[a-z0-9.]+)` \|/gm)].map((m) => m[1])
    expect(DEMO_ACCOUNTS.map((a) => a.username)).toEqual(documented)
    expect(DEMO_ACCOUNTS).toHaveLength(16)
    expect(doc).toContain(`\`${DEMO_PASSWORD}\``)
  })

  it('has no duplicate users', () => {
    expect(new Set(DEMO_ACCOUNTS.map((a) => a.username)).size).toBe(DEMO_ACCOUNTS.length)
  })
})
