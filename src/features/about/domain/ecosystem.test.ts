import { describe, expect, it } from 'vitest'
import { isExtension, PRODUCT_IDS, PRODUCTS } from '../../../shared/product/product'
import { ECOSYSTEM, ECOSYSTEM_ACCESS, ECOSYSTEM_RULES } from './ecosystem'

describe('About ecosystem data', () => {
  it('covers every product once, in the chooser order', () => {
    expect(ECOSYSTEM.map((a) => a.id)).toEqual(PRODUCT_IDS)
  })
  it('labels a preview product as at most partly built, and a proposed app as proposed', () => {
    for (const a of ECOSYSTEM) if (PRODUCTS[a.id].preview) expect(a.status, a.id).toBe(isExtension(a.id) ? 'Proposed' : 'Partly built')
    for (const a of ECOSYSTEM) if (!PRODUCTS[a.id].preview) expect(a.status, a.id).toBe('Built')
  })
  it('gives every row a full set of words and a table that lines up', () => {
    for (const a of ECOSYSTEM) { expect(a.who.length).toBeGreaterThan(5); expect(a.today.length).toBeGreaterThan(20); expect(a.first.length).toBeGreaterThan(20) }
    for (const r of ECOSYSTEM_ACCESS.rows) expect(r.length).toBe(ECOSYSTEM_ACCESS.head.length)
    expect(ECOSYSTEM_RULES.length).toBeGreaterThanOrEqual(5)
  })
  it('names no real company, university or person', () => {
    expect(JSON.stringify([ECOSYSTEM, ECOSYSTEM_ACCESS, ECOSYSTEM_RULES])).not.toMatch(/Entrata|Yardi|RealPage|Campus Apartments|University of|State University/i)
  })
})
