import { describe, expect, it } from 'vitest'
import { signedInRedirect, signedOutRoute } from './productRoutes'

describe('signed-out route table', () => {
  it('shows the launcher at the root, with or without a trailing slash', () => {
    expect(signedOutRoute('/')).toEqual({ kind: 'show', page: 'launcher' })
  })
  it('shows each product its own sign-in', () => {
    expect(signedOutRoute('/sign-in')).toEqual({ kind: 'show', page: 'insights-sign-in' })
    expect(signedOutRoute('/living/sign-in/')).toEqual({ kind: 'show', page: 'living-sign-in' })
  })
  it('sends an unknown Living address to the Living sign-in and every other unknown address to the launcher', () => {
    expect(signedOutRoute('/living')).toEqual({ kind: 'redirect', to: '/living/sign-in' })
    expect(signedOutRoute('/living/pay')).toEqual({ kind: 'redirect', to: '/living/sign-in' })
    for (const p of ['/search', '/performance', '/me', '/welcome', '/livingroom']) expect(signedOutRoute(p)).toEqual({ kind: 'redirect', to: '/' })
  })
})

describe('signed-in redirects', () => {
  it('leads both sign-in pages into the app', () => {
    expect(signedInRedirect('/sign-in', 'insights')).toBe('/')
    expect(signedInRedirect('/living/sign-in', 'insights')).toBe('/')
    expect(signedInRedirect('/sign-in', 'living')).toBe('/living')
  })
  it('keeps staff out of the Living app but lets anyone read its About site', () => {
    expect(signedInRedirect('/living/pay', 'insights')).toBe('/')
    expect(signedInRedirect('/living', 'insights')).toBe('/')
    expect(signedInRedirect('/living/about/privacy', 'insights')).toBeNull()
    expect(signedInRedirect('/performance', 'insights')).toBeNull()
  })
  it('keeps a resident out of the Insights app but lets them read its About site', () => {
    expect(signedInRedirect('/performance', 'living')).toBe('/living')
    expect(signedInRedirect('/about/trust', 'living')).toBeNull()
    expect(signedInRedirect('/living/pay', 'living')).toBeNull()
  })
})
