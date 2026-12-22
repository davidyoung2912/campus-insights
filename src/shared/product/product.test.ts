import { describe, expect, it } from 'vitest'
import { APP_SECTIONS, helperName, PRODUCT_IDS, PRODUCTS, productForDomain, productForPath } from './product'

describe('productForPath', () => {
  it('treats /living and everything under it as Campus Living', () => {
    for (const p of ['/living', '/living/', '/living/sign-in', '/living/about/privacy', '/living/pay']) expect(productForPath(p)).toBe('living')
  })
  it('gives each new product its own address space, matched on a whole path segment', () => {
    for (const id of ['family', 'crew', 'leasing', 'connect', 'capital', 'projects', 'talent', 'marketplace', 'safety'] as const) {
      expect(productForPath(`/${id}`)).toBe(id)
      expect(productForPath(`/${id}/sign-in`)).toBe(id)
      expect(productForPath(`/${id}x`)).toBe('insights')
    }
  })
  it('treats every other address as Campus Insights, including look-alikes', () => {
    for (const p of ['/', '/sign-in', '/about', '/performance', '/livingroom', '/me/living']) expect(productForPath(p)).toBe('insights')
  })
})

describe('brand table', () => {
  it('keeps each product inside its own address space', () => {
    expect(PRODUCTS.living.aboutPath.startsWith('/living/')).toBe(true)
    expect(PRODUCTS.living.signInPath.startsWith('/living/')).toBe(true)
    expect(PRODUCTS.insights.aboutPath.startsWith('/living')).toBe(false)
  })
  it('names each product and its companion', () => {
    expect(PRODUCTS.insights.name).toBe('Campus Insights')
    expect(PRODUCTS.living.name).toBe('Campus Living')
    expect(PRODUCTS.living.companion).toBe('hudson')  })
})

describe('helpers', () => {
  it('gives the team apps Winston and every other app Hudson', () => {
    const team = APP_SECTIONS.find((s) => s.id === 'team')!.apps
    for (const id of PRODUCT_IDS) expect(helperName(id)).toBe(team.includes(id) ? 'Winston' : 'Hudson')
  })
})

describe('productForDomain', () => {
  it('sends residents to Campus Living and everyone else to Campus Insights', () => {
    expect(productForDomain('RESIDENT')).toBe('living')
    expect(productForDomain('FAMILY')).toBe('family')
    expect(productForDomain('VENDOR')).toBe('crew')
    expect(productForDomain('PROSPECT')).toBe('leasing')
    expect(productForDomain('LEASING_STAFF')).toBe('leasing')
    for (const d of ['EMPLOYEE', 'INVESTOR', 'UNIVERSITY_PARTNER', 'PLATFORM_ADMIN', '']) expect(productForDomain(d)).toBe('insights')
  })
})
