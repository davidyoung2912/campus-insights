import { describe, expect, it } from 'vitest'
import { PRODUCTS } from '../../../shared/product/product'
import { LAUNCHER_CARDS } from './launcher'

describe('launcher cards', () => {
  const [insights, living] = LAUNCHER_CARDS
  it('has the specified Campus Insights words', () => {
    expect(insights).toMatchObject({ name: 'CAMPUS INSIGHTS', tagline: 'THE INSIGHTS ENGINE', slogan: 'See More. Understand More. Do More.', to: '/sign-in' })
    expect(insights!.lines.map((l) => `${l.name}: ${l.text}`)).toEqual(['MYCROFT: Intelligence & Detection', 'INSIGHT CHARTS: Analytics & Decisions', 'WINSTON: Guidance & Assistance'])
    expect(insights!.closing).toBe('From data to discovery. From discovery to decisions. From decisions to results.')
  })
  it('has the specified Campus Living words', () => {
    expect(living).toMatchObject({ name: 'CAMPUS LIVING', tagline: 'YOUR PLACE, SIMPLIFIED', slogan: 'Tap. Solve. Relax.', to: '/living/sign-in' })
    expect(living!.lines.map((l) => `${l.name}: ${l.text}`)).toEqual(['HUDSON: Service & Support'])
    expect(living!.closing).toBe('From keys to comfort. From comfort to community. From community to home.')
  })
  it('leads each card to its product sign-in and agrees with the brand table', () => {
    expect(insights!.to).toBe(PRODUCTS.insights.signInPath)
    expect(living!.to).toBe(PRODUCTS.living.signInPath)
    expect(insights!.slogan).toBe(PRODUCTS.insights.slogan)
    expect(living!.slogan).toBe(PRODUCTS.living.slogan)
    expect(living!.tagline.toLowerCase()).toBe(PRODUCTS.living.tagline.toLowerCase())
  })
})
