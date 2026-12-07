import { describe, expect, it } from 'vitest'
import { DEMO_ACCOUNTS } from '../../../shared/auth/demoAccounts'
import { CAPABILITIES, ROLE_BLURBS, ROLE_GROUPS, SITE_PAGES, STATS, TOUR, pageFor } from './content'

describe('About site content', () => {
  it('has unique page paths, starting with the overview', () => {
    expect(SITE_PAGES[0]?.path).toBe('')
    expect(new Set(SITE_PAGES.map((p) => p.path)).size).toBe(SITE_PAGES.length)
    expect(pageFor('trust')?.label).toBe('Trust')
  })

  it('describes every demonstration role exactly once', () => {
    const grouped = ROLE_GROUPS.flatMap((g) => g.usernames)
    expect([...grouped].sort()).toEqual(DEMO_ACCOUNTS.map((a) => a.username).sort())
    for (const a of DEMO_ACCOUNTS) expect(ROLE_BLURBS[a.username], a.username).toBeTruthy()
  })

  it('keeps the role count in step with the sign-in list', () => {
    expect(STATS.find((s) => s.label === 'role workspaces')?.value).toBe(String(DEMO_ACCOUNTS.length))
  })

  it('tours only real demonstration accounts', () => {
    const names = new Set(DEMO_ACCOUNTS.map((a) => a.username))
    for (const s of TOUR) expect(names.has(s.username), s.username).toBe(true)
  })

  it('gives every capability something to say', () => {
    for (const c of CAPABILITIES) expect(c.items.length, c.title).toBeGreaterThan(1)
  })
})
