/**
 * The two products served by one app: Campus Insights (staff) and Campus Living (residents). Framework-free, so it runs in node tests.
 * The URL decides the product (everything Living is under /living), so the brand can never disagree with the page. Logo files are in `productLogos.ts`.
 */
export type ProductId = 'insights' | 'living'

export interface Product {
  id: ProductId
  name: string
  shortName: string
  tagline: string
  slogan: string
  /** Where the top-left mark and Learn More lead. */
  aboutPath: string
  signInPath: string
  homePath: string
  /** The browser chrome colour (`theme-color`) and the install manifest for the product. */
  themeColor: string
  manifest: string
  /** Who keeps the person company in tips, introductions and empty states. */
  companion: 'owl' | 'hudson'
}

export const PRODUCTS: Readonly<Record<ProductId, Product>> = {
  insights: {
    id: 'insights', name: 'Campus Insights', shortName: 'Insights', tagline: 'The Insights Engine', slogan: 'See More. Understand More. Do More.',
    aboutPath: '/about', signInPath: '/sign-in', homePath: '/', themeColor: '#003595', manifest: '/manifest.webmanifest', companion: 'owl',
  },
  living: {
    id: 'living', name: 'Campus Living', shortName: 'Living', tagline: 'Your Place, Simplified', slogan: 'Tap. Solve. Relax.',
    aboutPath: '/living/about', signInPath: '/living/sign-in', homePath: '/living', themeColor: '#14284b', manifest: '/living.webmanifest', companion: 'hudson',
  },
}

/** The product an address belongs to: /living and everything under it is Campus Living, every other address is Campus Insights. */
export function productForPath(pathname: string): ProductId {
  return pathname === '/living' || pathname.startsWith('/living/') ? 'living' : 'insights'
}

/** The product an account belongs to, from the access domain the server reports at sign-in. Residents use Campus Living; every other domain uses Campus Insights. */
export const productForDomain = (accessDomain: string): ProductId => (accessDomain === 'RESIDENT' ? 'living' : 'insights')
