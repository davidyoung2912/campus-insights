import { productForPath, type ProductId } from '../../shared/product/product'

/** What a signed-out address shows. The About sites are matched by their own routes (they route inside themselves), so they are not listed here. */
export type SignedOutPage = 'launcher' | 'insights-sign-in' | 'living-sign-in'

export type RouteDecision = { kind: 'show'; page: SignedOutPage } | { kind: 'redirect'; to: string }

const clean = (pathname: string): string => (pathname.length > 1 ? pathname.replace(/\/+$/, '') : pathname) || '/'

/**
 * The signed-out route table: the launcher at `/`, each product's sign-in under its own address, and anything unknown back to the right start (an unknown Living
 * address to Living's sign-in, every other to the launcher). Convenience only: the server decides what anyone may do.
 */
export function signedOutRoute(pathname: string): RouteDecision {
  const p = clean(pathname)
  if (p === '/') return { kind: 'show', page: 'launcher' }
  if (p === '/sign-in') return { kind: 'show', page: 'insights-sign-in' }
  if (p === '/living/sign-in') return { kind: 'show', page: 'living-sign-in' }
  if (productForPath(p) === 'living') return { kind: 'redirect', to: '/living/sign-in' }
  return { kind: 'redirect', to: '/' }
}

/**
 * Where someone already signed in is sent from an address that is not theirs, or null to stay. `product` is the product the account belongs to.
 * Both sign-in pages lead into the app; the other product's app addresses lead home; the About sites stay open to everyone.
 */
export function signedInRedirect(pathname: string, product: ProductId): string | null {
  const p = clean(pathname)
  const home = product === 'living' ? '/living' : '/'
  if (p === '/sign-in' || p === '/living/sign-in') return home
  if (p === '/living/about' || p.startsWith('/living/about/')) return null
  if (product === 'insights' && productForPath(p) === 'living') return '/'
  if (product === 'living' && productForPath(p) === 'insights' && !(p === '/about' || p.startsWith('/about/'))) return '/living'
  return null
}
