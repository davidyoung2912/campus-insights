import { describe, expect, it } from 'vitest'
import { PRODUCT_IDS, PRODUCTS } from '../../../shared/product/product'
import { LAUNCHER_ACCENTS, LAUNCHER_CARDS } from './launcher'

describe('launcher cards', () => {
  it('shows all six products with Campus Leasing second, each card leading to its sign-in', () => {
    expect(LAUNCHER_CARDS.map((c) => c.id)).toEqual(['insights', 'leasing', 'living', 'family', 'crew', 'connect'])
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
    expect(byId('family')).toMatchObject({ name: 'CAMPUS FAMILY', tagline: 'PEACE OF MIND, SIMPLIFIED', slogan: 'Connected. Informed. Assured.', closing: 'From move-in day to milestones. From milestones to peace of mind. From peace of mind to home.' })
    expect(byId('crew')).toMatchObject({ name: 'CAMPUS CREW', tagline: 'PROPERTY OPS, SIMPLIFIED', slogan: 'Tap. Complete. Done.', closing: 'From walk-throughs to work orders. From work orders to fixes. From fixes to five-star living.' })
    expect(byId('leasing')).toMatchObject({ name: 'CAMPUS LEASING', tagline: 'FINDING YOUR PLACE, SIMPLIFIED', slogan: 'Browse. Tour. Apply.', closing: 'From live availability to tours. From tours to your application. From application to home.' })
    expect(byId('connect')).toMatchObject({ name: 'CAMPUS CONNECT', tagline: 'PARTNER INSIGHT, SIMPLIFIED', slogan: 'Align. Govern. Report.', closing: 'From shared metrics to clarity. From clarity to alignment. From alignment to student success.' })
  })
  const insights = LAUNCHER_CARDS.find((c) => c.id === 'insights')
  const living = LAUNCHER_CARDS.find((c) => c.id === 'living')
  it('has the specified Campus Insights words', () => {
    expect(insights).toMatchObject({ name: 'CAMPUS INSIGHTS', tagline: 'THE INSIGHTS ENGINE', slogan: 'See More. Understand More. Do More.', to: '/sign-in' })
    expect(insights!.closing).toBe('From data to discovery. From discovery to decisions. From decisions to results.')
  })
  it('has the specified Campus Living words', () => {
    expect(living).toMatchObject({ name: 'CAMPUS LIVING', tagline: 'YOUR PLACE, SIMPLIFIED', slogan: 'Tap. Solve. Relax.', to: '/living/sign-in' })
    expect(living!.closing).toBe('From keys to comfort. From comfort to community. From community to home.')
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
