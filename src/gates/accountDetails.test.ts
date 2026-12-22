import { describe, expect, it } from 'vitest'
import { EXTENDED_APPS } from '../domain/constituentApps'
import { PREVIEW_PERSONAS } from '../domain/constituentApps/preview/personas'
import { DEMO_ACCOUNTS } from '../shared/auth/demoAccounts'
import { CONSTITUENT_ACCOUNTS } from '../shared/constituent/accounts'
import { LIVING_ACCOUNTS, LIVING_ROLE_ACCOUNTS } from '../shared/living/livingAccounts'
import { ACCOUNT_DETAILS } from '../shared/persona/accountDetails'

describe('persona details', () => {
  it('describes every card on every sign-in page, and nothing else', () => {
    const cards = [
      ...[...DEMO_ACCOUNTS, ...LIVING_ACCOUNTS, ...LIVING_ROLE_ACCOUNTS, ...CONSTITUENT_ACCOUNTS].map((a) => a.username),
      ...PREVIEW_PERSONAS.map((p) => `preview:${p.code}`),
      ...Object.values(EXTENDED_APPS).flatMap((app) => app.profiles.map((p) => `${app.id}:${p.code}`)),
    ]
    expect(Object.keys(ACCOUNT_DETAILS).sort()).toEqual(cards.sort())
    for (const [key, d] of Object.entries(ACCOUNT_DETAILS)) expect(d.covers.length > 0 && d.why.length > 0, key).toBe(true)
  })
})
