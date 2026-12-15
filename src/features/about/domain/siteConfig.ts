import type { ProductId } from '../../../shared/product/product'
import type { SitePage } from './content'
import { SITE_PAGES, SYNTHETIC_NOTE } from './content'

/**
 * What differs between the two About sites (Campus Insights at /about, Campus Living at /living/about) so one layout draws both. Framework-free: the menu icons are passed to
 * the layout separately. Each site's words are data in its own content module.
 */
export interface SiteConfig {
  product: ProductId
  /** A mark of the site's own, for a site that is not one product (Campus One); the brand shows it instead of the product logo. */
  brandLogo?: { logo: string; small: string }
  name: string
  /** The path the site is mounted at, with no trailing slash. */
  basePath: string
  tagline: string
  slogan: string
  pages: readonly SitePage[]
  /** The page the menu's last link ends on (the tour); it has no "next" link. */
  endPath: string
  /** Heading of the second menu group (pages marked group: 'technical'). */
  groupLabel: string
  signIn: { to: string; label: string }
  signedIn: { to: string; label: string }
  footer: { title: string; lead: string; tourLabel: string }
  note: string
}

export const INSIGHTS_SITE: SiteConfig = {
  product: 'insights', name: 'Campus Insights', basePath: '/about', tagline: 'The Insights Engine', slogan: 'See More. Understand More. Do More.',
  pages: SITE_PAGES, endPath: 'demo', groupLabel: 'For technical readers',
  signIn: { to: '/sign-in', label: 'Sign in to the demo' }, signedIn: { to: '/', label: 'Open the app' },
  footer: { title: 'See it for yourself', lead: 'Sixteen roles, one portfolio, every number explained and something to do about it. Pick a role and look around.', tourLabel: 'Take the five-minute tour' },
  note: SYNTHETIC_NOTE,
}

/** The address of a page of a site ('' is the overview). */
export const sitePath = (site: SiteConfig, path: string): string => (path === '' ? site.basePath : `${site.basePath}/${path}`)
