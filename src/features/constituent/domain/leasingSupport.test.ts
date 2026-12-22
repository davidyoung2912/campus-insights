import { describe, expect, it } from 'vitest'
import { LIVE_PAGES } from './familyTasks'
import { LEASING_PERSONA_TABS } from './leasingPersonas'
import { callbackSchema, FAMILY_FAQ, SHARED_TAB_SLUGS, SUPPORT_SLUGS } from './leasingSupport'

describe('the family supporter pages', () => {
  it('each have a slug the menu has, and each draws', () => {
    const pages = LEASING_PERSONA_TABS.filter((t) => t.key === 'shared' || t.key === 'costs').flatMap((t) => t.pages.map((p) => `leasing/${t.key}/${p.key}`))
    const slugs = Object.entries(SUPPORT_SLUGS).map(([k, slug]) => `leasing/${(SHARED_TAB_SLUGS as readonly string[]).includes(k) ? 'shared' : 'costs'}/${slug}`)
    expect(slugs.sort()).toEqual(pages.sort())
    for (const s of slugs) expect(LIVE_PAGES.has(s), s).toBe(true)
  })
  it('promise nothing in the family answers', () => {
    for (const a of FAMILY_FAQ) expect(a.answer).not.toMatch(/guarantee[ds]?\b|will be approved|we promise|discount/i)
  })
  it('asks for a phone number only for a phone callback', () => {
    const base = { propertyId: 'p', topic: 'COSTS', note: '', phone: '', linkShareId: '' }
    expect(callbackSchema.safeParse({ ...base, preference: 'EMAIL' }).success).toBe(true)
    expect(callbackSchema.safeParse({ ...base, preference: 'PHONE' }).success).toBe(false)
  })
})
