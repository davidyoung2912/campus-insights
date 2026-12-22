import { describe, expect, it } from 'vitest'
import { PRODUCT_IDS, PRODUCTS } from '../../../shared/product/product'
import { LAUNCHER_ACCENTS, LAUNCHER_CARDS, LAUNCHER_SECTIONS } from './launcher'

describe('launcher cards', () => {
  it('groups the apps by who uses them, Campus Insights first', () => {
    expect(LAUNCHER_SECTIONS.map((s) => [s.title, s.cards.map((c) => c.id)])).toEqual([
      ['Our Team', ['insights', 'projects', 'talent', 'safety']],
      ['Residents & Families', ['leasing', 'living', 'family', 'marketplace']],
      ['Partners', ['crew', 'connect', 'capital']],
    ])
  })
  it('shows every product once, each card leading to its sign-in', () => {
    expect([...LAUNCHER_CARDS.map((c) => c.id)].sort()).toEqual([...PRODUCT_IDS].sort())
    for (const c of LAUNCHER_CARDS) {
      expect(c.to).toBe(PRODUCTS[c.id].signInPath)
      expect(c.slogan).toBe(PRODUCTS[c.id].slogan)
      expect(c.closing).toBe(PRODUCTS[c.id].closing)
      expect(c.preview).toBe(PRODUCTS[c.id].preview)
    }
  })
  it('has the specified words for the four new products', () => {
    const byId = (id: string) => LAUNCHER_CARDS.find((c) => c.id === id)!
    expect(byId('family')).toMatchObject({ name: 'Campus Family', tagline: 'PEACE OF MIND, SIMPLIFIED', slogan: 'Connected. Informed. Assured.', closing: 'Stay informed. Step in when needed. Support their success.' })
    expect(byId('crew')).toMatchObject({ name: 'Campus Crew', tagline: 'PROPERTY OPS, SIMPLIFIED', slogan: 'Tap. Complete. Done.', closing: 'Claim the job. Complete it right. Close it out.' })
    expect(byId('leasing')).toMatchObject({ name: 'Campus Leasing', tagline: 'FINDING YOUR PLACE, SIMPLIFIED', slogan: 'Browse. Tour. Apply.', closing: 'Find what fits. Feel the place. Finish your application.' })
    expect(byId('connect')).toMatchObject({ name: 'Campus Connect', tagline: 'PARTNER INSIGHT, SIMPLIFIED', slogan: 'Align. Govern. Report.', closing: 'Agree what counts. Account for commitments. Advance together.' })
  })
  const insights = LAUNCHER_CARDS.find((c) => c.id === 'insights')
  const living = LAUNCHER_CARDS.find((c) => c.id === 'living')
  it('has the specified Campus Insights words', () => {
    expect(insights).toMatchObject({ name: 'Campus Insights', tagline: 'THE INSIGHTS ENGINE', slogan: 'See More. Understand More. Do More.', to: '/sign-in' })
    expect(insights!.closing).toBe('Detect what matters. Decide what’s next. Deliver results.')
  })
  it('has the specified Campus Living words', () => {
    expect(living).toMatchObject({ name: 'Campus Living', tagline: 'YOUR PLACE, SIMPLIFIED', slogan: 'Tap. Solve. Relax.', to: '/living/sign-in' })
    expect(living!.closing).toBe('Settle in with ease. Sort what’s due. Stay connected.')
  })
  it('gives every card the same parts, so the cards are the same height', () => {
    for (const c of LAUNCHER_CARDS) expect(Object.keys(c).sort()).toEqual(['accent', 'audience', 'closing', 'id', 'name', 'preview', 'slogan', 'tagline', 'to'])
  })
  it('gives each app its own colour', () => {
    const accents = LAUNCHER_CARDS.map((c) => c.accent)
    expect(new Set(accents).size).toBe(accents.length)
    for (const a of accents) expect(a).toMatch(/^#[0-9a-f]{6}$/i)
    expect(Object.keys(LAUNCHER_ACCENTS).sort()).toEqual([...PRODUCT_IDS].sort())
  })
  it('leads each card to its product sign-in and agrees with the brand table', () => {
    expect(insights!.to).toBe(PRODUCTS.insights.signInPath)
    expect(living!.to).toBe(PRODUCTS.living.signInPath)
    expect(insights!.slogan).toBe(PRODUCTS.insights.slogan)
    expect(living!.slogan).toBe(PRODUCTS.living.slogan)
    expect(living!.tagline.toLowerCase()).toBe(PRODUCTS.living.tagline.toLowerCase())
  })
})
