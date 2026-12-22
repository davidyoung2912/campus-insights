/**
 * The products served by one app: Campus Insights (staff), Campus Living (residents) and the four constituent products (Family, Crew, Leasing, Connect). Framework-free,
 * so it runs in node tests. The URL decides the product (everything Living is under /living, and so on), so the brand can never disagree with the page. Logo files are in `productLogos.ts`.
 */
export type ProductId = 'insights' | 'living' | ConstituentId | ExtensionId

/** Every product, in the order the choose-your-app page shows them. */
export const PRODUCT_IDS: readonly ProductId[] = ['insights', 'living', 'family', 'crew', 'leasing', 'connect', 'capital', 'projects', 'talent', 'marketplace', 'safety']

/** The four products stood up after Campus Insights and Campus Living (docs/campus-ecosystem-plan.md). Each has its own address space under /<id>. */
export type ConstituentId = 'family' | 'crew' | 'leasing' | 'connect'
export const CONSTITUENT_IDS: readonly ConstituentId[] = ['family', 'crew', 'leasing', 'connect']

/** The five proposed apps (docs/CampusOne_Extended_Enterprise_Applications_Functional_Requirements.md). Front end only: a persona is chosen on the sign-in page, with no account yet. */
export type ExtensionId = 'capital' | 'projects' | 'talent' | 'marketplace' | 'safety'
export const EXTENSION_IDS: readonly ExtensionId[] = ['capital', 'projects', 'talent', 'marketplace', 'safety']

/** Every app drawn by the constituent frame: the four with accounts and the five proposed. */
export type AppId = ConstituentId | ExtensionId
export const APP_IDS: readonly AppId[] = [...CONSTITUENT_IDS, ...EXTENSION_IDS]
export const isExtension = (id: string): id is ExtensionId => (EXTENSION_IDS as readonly string[]).includes(id)

/** The team's apps, whose helper is Winston (a test keeps this equal to the "Our Team" section). Every other app has Hudson. */
const OWL_APPS: readonly ProductId[] = ['insights', 'projects', 'talent', 'safety']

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
  /** Who keeps the person company as helper and in pictures: Winston the owl for the team's apps, Hudson the dog for residents and partners. */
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

/** The browser chrome colour of each constituent and proposed product: its primary colour in themes.css (a test keeps them equal). */
export const CONSTITUENT_THEME_COLORS: Readonly<Record<AppId, string>> = {
  capital: '#4c3589', projects: '#7a3d11', talent: '#712653', marketplace: '#084e6b', safety: '#495009',
  family: '#8e2e2a',
  crew: '#2d5918',
  leasing: '#0f5854',
  connect: '#415168',
}

/** A constituent product's entry. Every one lives under /<id>, installs on its own, has its own colour and marks and is a preview until CE4. */
function constituent(id: AppId, name: string, shortName: string, tagline: string, slogan: string, audience: string, closing: string): Product {
  return {
    id, name, shortName, tagline, slogan, audience, closing, aboutPath: `/${id}/about`, signInPath: `/${id}/sign-in`, homePath: `/${id}`,
    themeColor: CONSTITUENT_THEME_COLORS[id], manifest: `/${id}.webmanifest`, preview: true, placeholderArt: false, companion: OWL_APPS.includes(id) ? 'owl' : 'hudson',
  }
}

export const PRODUCTS: Readonly<Record<ProductId, Product>> = {
  insights: {
    id: 'insights', name: 'Campus Insights', shortName: 'Insights', tagline: 'The Insights Engine', slogan: 'See More. Understand More. Do More.',
    aboutPath: '/about', signInPath: '/sign-in', homePath: '/', themeColor: '#003595', manifest: '/manifest.webmanifest', companion: 'owl',
    audience: 'For the team', closing: 'Detect what matters. Decide what’s next. Deliver results.', preview: false, placeholderArt: false,
  },
  living: {
    id: 'living', name: 'Campus Living', shortName: 'Living', tagline: 'Your Place, Simplified', slogan: 'Tap. Solve. Relax.',
    aboutPath: '/living/about', signInPath: '/living/sign-in', homePath: '/living', themeColor: '#14284b', manifest: '/living.webmanifest', companion: 'hudson',
    audience: 'For residents', closing: 'Settle in with ease. Sort what’s due. Stay connected.', preview: false, placeholderArt: false,
  },
  family: constituent('family', 'Campus Family', 'Family', 'PEACE OF MIND, SIMPLIFIED', 'Connected. Informed. Assured.', 'For families and guarantors',
    'Stay informed. Step in when needed. Support their success.'),
  crew: constituent('crew', 'Campus Crew', 'Crew', 'PROPERTY OPS, SIMPLIFIED', 'Tap. Complete. Done.', 'For vendors and turn crews',
    'Claim the job. Complete it right. Close it out.'),
  leasing: constituent('leasing', 'Campus Leasing', 'Leasing', 'FINDING YOUR PLACE, SIMPLIFIED', 'Browse. Tour. Apply.', 'For prospects and touring families',
    'Find what fits. Feel the place. Finish your application.'),
  connect: constituent('connect', 'Campus Connect', 'Connect', 'PARTNER INSIGHT, SIMPLIFIED', 'Align. Govern. Report.', 'For university and P3 partners',
    'Agree what counts. Account for commitments. Advance together.'),
  capital: constituent('capital', 'Campus Capital', 'Capital', 'CAPITAL CONFIDENCE, SIMPLIFIED', 'Report. Review. Decide.', 'For investors, partners and lenders',
    'Publish what is approved. See risk early. Keep the record.'),
  projects: constituent('projects', 'Campus Projects', 'Projects', 'PROJECT CERTAINTY, SIMPLIFIED', 'Plan. Build. Hand over.', 'For development and construction teams',
    'Deliver the right asset, on time, ready to operate.'),
  talent: constituent('talent', 'Campus Talent', 'Talent', 'WORKFORCE CAPABILITY, SIMPLIFIED', 'Join. Learn. Grow.', 'For candidates, employees and managers',
    'Ready on day one. Supported every day after.'),
  marketplace: constituent('marketplace', 'Campus Marketplace', 'Marketplace', 'TRUSTED SERVICES, SIMPLIFIED', 'Discover. Book. Enjoy.', 'For residents and service providers',
    'Clear terms. Reliable fulfilment. Always optional.'),
  safety: constituent('safety', 'Campus Safety', 'Safety', 'SAFETY READINESS, SIMPLIFIED', 'Prepare. Report. Respond.', 'For residents, staff and responders',
    'Know what to do. Speak up. Learn and prevent.'),
}

/** The name of a product's helper. */
export const helperName = (id: ProductId): 'Winston' | 'Hudson' => (PRODUCTS[id].companion === 'owl' ? 'Winston' : 'Hudson')

/** The address prefix of every product but Campus Insights, which owns every other address. */
const PREFIXES: readonly { prefix: string; id: ProductId }[] = PRODUCT_IDS.filter((id) => id !== 'insights').map((id) => ({ prefix: `/${id}`, id }))

/** The product an address belongs to: /living, /family, /crew, /leasing and /connect (matched on a whole path segment) and everything under them, every other address is Campus Insights. */
export function productForPath(pathname: string): ProductId {
  for (const { prefix, id } of PREFIXES) if (pathname === prefix || pathname.startsWith(`${prefix}/`)) return id
  return 'insights'
}

/** The sections of the choose-your-app page, by who uses each app, in the order shown. Residents' apps follow the resident's journey; partners' run from day-to-day to long-term. */
export const APP_SECTIONS: readonly { id: string; title: string; apps: readonly ProductId[] }[] = [
  { id: 'team', title: 'Our Team', apps: ['insights', 'projects', 'talent', 'safety'] },
  { id: 'residents', title: 'Residents & Families', apps: ['leasing', 'living', 'family', 'marketplace'] },
  { id: 'partners', title: 'Partners', apps: ['crew', 'connect', 'capital'] },
]

/** The order of the apps section by section; every list of the apps (the About sites, the launcher) follows it. */
export const CHOOSE_ORDER: readonly ProductId[] = APP_SECTIONS.flatMap((s) => s.apps)

/** One colour per app, spread around the colour wheel (the launcher cards and the suite pages use them). */
export const LAUNCHER_ACCENTS: Readonly<Record<ProductId, string>> = {
  insights: '#2a5bd7', leasing: '#0f8f8a', living: '#c9972f', family: '#d9473f', crew: '#4c9a2a', connect: '#5f7a99',
  capital: '#6d4bc4', projects: '#d2691e', talent: '#c2418f', marketplace: '#0e86b8', safety: '#7d8a10',
}

/** The Campus One suite pages (the About site for all six apps) live at /one and wear the Campus Living colours. */
export const SUITE_PATH = '/one'
export const isSuitePath = (pathname: string): boolean => pathname === SUITE_PATH || pathname.startsWith(`${SUITE_PATH}/`)

/** The product whose colours an address wears: its own, except the suite pages, which use Campus Living's. */
export const themeProductForPath = (pathname: string): ProductId => (isSuitePath(pathname) ? 'living' : productForPath(pathname))

/** True for a product whose pages are placeholders until it has real accounts (CE4). */
export const isPreviewProduct = (id: ProductId): boolean => PRODUCTS[id].preview

/**
 * The product an account belongs to, from the access domain the server reports at sign-in: RESIDENT, HOUSEHOLD (a roommate) and LIVING_STAFF are Campus Living, FAMILY, VENDOR (Crew), PROSPECT and LEASING_STAFF (Leasing) and CONNECT
 * their own apps, and every other domain, including UNIVERSITY_PARTNER (which keeps using the Insights Partnerships screens, decision D6), is Campus Insights.
 */
const DOMAIN_PRODUCT: Readonly<Record<string, ProductId>> = { RESIDENT: 'living', FAMILY: 'family', VENDOR: 'crew', PROSPECT: 'leasing', LEASING_STAFF: 'leasing', CONNECT: 'connect', HOUSEHOLD: 'living', LIVING_STAFF: 'living' }

export const productForDomain = (accessDomain: string): ProductId => DOMAIN_PRODUCT[accessDomain] ?? 'insights'
