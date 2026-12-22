import { describe, expect, it } from 'vitest'
import { EXTENDED_APPS } from '../domain/constituentApps'
import { APPS } from '../features/constituent/domain/apps'
import { DEMO_ACCOUNT_GROUPS, DEMO_ACCOUNTS } from '../shared/auth/demoAccounts'
import { CONSTITUENT_ACCOUNTS } from '../shared/constituent/accounts'

/** Every account on a sign-in page is in exactly one titled, described group, so none can drop off the page. */
describe('sign-in account groups', () => {
  it('groups every Campus Insights account once', () => {
    expect(DEMO_ACCOUNT_GROUPS.flatMap((g) => g.usernames).sort()).toEqual(DEMO_ACCOUNTS.map((a) => a.username).sort())
    for (const g of DEMO_ACCOUNT_GROUPS) expect(g.title && g.blurb, g.title).toBeTruthy()
  })

  it.each([...Object.values(APPS), ...Object.values(EXTENDED_APPS)].map((app) => [app.id, app] as const))('groups every persona of %s once', (id, app) => {
    const codes = (app.groups ?? []).flatMap((g) => g.codes)
    expect(new Set(codes).size).toBe(codes.length)
    for (const p of app.profiles) expect(codes, p.code).toContain(p.code)
    for (const c of codes) expect(app.profiles.map((p) => p.code), c).toContain(c)
    for (const a of CONSTITUENT_ACCOUNTS.filter((x) => x.app === id)) expect(codes, a.username).toContain(a.profile)
    for (const g of app.groups ?? []) expect(g.title && g.blurb, g.title).toBeTruthy()
  })
})
