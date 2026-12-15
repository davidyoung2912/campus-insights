/**
 * The products served by one app: Campus Insights (staff), Campus Living (residents) and the four constituent products (Family, Crew, Leasing, Connect). Framework-free,
 * so it runs in node tests. The URL decides the product (everything Living is under /living, and so on), so the brand can never disagree with the page. Logo files are in `productLogos.ts`.
 */
export type ProductId = 'insights' | 'living' | 'family' | 'crew' | 'leasing' | 'connect'

/** Every product, in the order the choose-your-app page shows them. */
export const PRODUCT_IDS: readonly ProductId[] = ['insights', 'living', 'family', 'crew', 'leasing', 'connect']

/** The four products stood up after Campus Insights and Campus Living (docs/campus-ecosystem-plan.md). Each has its own address space under /<id>. */
export type ConstituentId = 'family' | 'crew' | 'leasing' | 'connect'
export const CONSTITUENT_IDS: readonly ConstituentId[] = ['family', 'crew', 'leasing', 'connect']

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
  /** Who the product is for, in a few words (shown on the choose-your-app page). */
  audience: string
  /** The closing line of the choose-your-app card. */
  closing: string
  /** True until the product has real accounts behind its sign-in (CE4): its pages are placeholders and say so. */
  preview: boolean
  /** True while the product borrows another product's marks. All six have their own now. */
  placeholderArt: boolean
}

/** The browser chrome colour of each constituent product: its primary colour in themes.css (a test keeps them equal). */
export const CONSTITUENT_THEME_COLORS: Readonly<Record<ConstituentId, string>> = {
  family: '#8e2e2a',
  crew: '#2d5918',
  leasing: '#0f5854',
  connect: '#415168',
}

/** A constituent product's entry. Every one lives under /<id>, installs on its own, has its own colour and marks and is a preview until CE4. */
function constituent(id: ConstituentId, name: string, shortName: string, tagline: string, slogan: string, audience: string, closing: string): Product {
  return {
    id, name, shortName, tagline, slogan, audience, closing, aboutPath: `/${id}/about`, signInPath: `/${id}/sign-in`, homePath: `/${id}`,
    themeColor: CONSTITUENT_THEME_COLORS[id], manifest: `/${id}.webmanifest`, companion: 'hudson', preview: true, placeholderArt: false,
  }
}

export const PRODUCTS: Readonly<Record<ProductId, Product>> = {
  insights: {
    id: 'insights', name: 'Campus Insights', shortName: 'Insights', tagline: 'The Insights Engine', slogan: 'See More. Understand More. Do More.',
    aboutPath: '/about', signInPath: '/sign-in', homePath: '/', themeColor: '#003595', manifest: '/manifest.webmanifest', companion: 'owl',
    audience: 'For the team', closing: 'From data to discovery. From discovery to decisions. From decisions to results.', preview: false, placeholderArt: false,
  },
  living: {
    id: 'living', name: 'Campus Living', shortName: 'Living', tagline: 'Your Place, Simplified', slogan: 'Tap. Solve. Relax.',
    aboutPath: '/living/about', signInPath: '/living/sign-in', homePath: '/living', themeColor: '#14284b', manifest: '/living.webmanifest', companion: 'hudson',
    audience: 'For residents', closing: 'From keys to comfort. From comfort to community. From community to home.', preview: false, placeholderArt: false,
  },
  family: constituent('family', 'Campus Family', 'Family', 'PEACE OF MIND, SIMPLIFIED', 'Connected. Informed. Assured.', 'For families and guarantors',
    'From move-in day to milestones. From milestones to peace of mind. From peace of mind to home.'),
  crew: constituent('crew', 'Campus Crew', 'Crew', 'PROPERTY OPS, SIMPLIFIED', 'Tap. Complete. Done.', 'For vendors and turn crews',
    'From walk-throughs to work orders. From work orders to fixes. From fixes to five-star living.'),
  leasing: constituent('leasing', 'Campus Leasing', 'Leasing', 'FINDING YOUR PLACE, SIMPLIFIED', 'Browse. Tour. Apply.', 'For prospects and touring families',
    'From live availability to tours. From tours to your application. From application to home.'),
  connect: constituent('connect', 'Campus Connect', 'Connect', 'PARTNER INSIGHT, SIMPLIFIED', 'Align. Govern. Report.', 'For university and P3 partners',
    'From shared metrics to clarity. From clarity to alignment. From alignment to student success.'),
}

/** The address prefix of every product but Campus Insights, which owns every other address. */
const PREFIXES: readonly { prefix: string; id: ProductId }[] = PRODUCT_IDS.filter((id) => id !== 'insights').map((id) => ({ prefix: `/${id}`, id }))

/** The product an address belongs to: /living, /family, /crew, /leasing and /connect (matched on a whole path segment) and everything under them, every other address is Campus Insights. */
export function productForPath(pathname: string): ProductId {
  for (const { prefix, id } of PREFIXES) if (pathname === prefix || pathname.startsWith(`${prefix}/`)) return id
  return 'insights'
}

/** The order the choose-your-app page shows the six apps in; every list of the apps (the About sites, the launcher) follows it. Campus Leasing is second, because a visitor with no account is the likeliest to arrive. */
export const CHOOSE_ORDER: readonly ProductId[] = ['insights', 'leasing', 'living', 'family', 'crew', 'connect']

/** One colour per app, spread around the colour wheel (the launcher cards and the suite pages use them). */
export const LAUNCHER_ACCENTS: Readonly<Record<ProductId, string>> = {
  insights: '#2a5bd7', leasing: '#0f8f8a', living: '#c9972f', family: '#d9473f', crew: '#4c9a2a', connect: '#5f7a99',
}

/** The Campus One suite pages (the About site for all six apps) live at /one and wear the Campus Living colours. */
export const SUITE_PATH = '/one'
export const isSuitePath = (pathname: string): boolean => pathname === SUITE_PATH || pathname.startsWith(`${SUITE_PATH}/`)

/** The product whose colours an address wears: its own, except the suite pages, which use Campus Living's. */
export const themeProductForPath = (pathname: string): ProductId => (isSuitePath(pathname) ? 'living' : productForPath(pathname))

/** True for a product whose pages are placeholders until it has real accounts (CE4). */
export const isPreviewProduct = (id: ProductId): boolean => PRODUCTS[id].preview

/**
 * The product an account belongs to, from the access domain the server reports at sign-in: RESIDENT is Campus Living, FAMILY, VENDOR (Crew), PROSPECT (Leasing) and CONNECT
 * their own apps, and every other domain, including UNIVERSITY_PARTNER (which keeps using the Insights Partnerships screens, decision D6), is Campus Insights.
 */
const DOMAIN_PRODUCT: Readonly<Record<string, ProductId>> = { RESIDENT: 'living', FAMILY: 'family', VENDOR: 'crew', PROSPECT: 'leasing', CONNECT: 'connect' }

export const productForDomain = (accessDomain: string): ProductId => DOMAIN_PRODUCT[accessDomain] ?? 'insights'
