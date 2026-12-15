/**
 * The launcher's six cards (Insights, Living, Family, Crew, Leasing, Connect), as data: the words are specified and a test keeps them exact. Names are written as they are shown. Every card has the same parts, so the cards are the same height.
 */
import { PRODUCTS, PRODUCT_IDS, type ProductId } from '../../../shared/product/product'

export interface LauncherCard {
  id: ProductId
  /** Where the whole card leads. */
  to: string
  name: string
  tagline: string
  slogan: string
  closing: string
  /** The card's own colour (a hex): the top edge, the tint and the name. A different one for each app, so the cards tell apart at a glance. */
  accent: string
  /** Who the card is for, in a few words. */
  audience: string
  /** True while the product is a placeholder app (CE2) with no accounts behind it yet; kept as data; the card no longer shows a pill. */
  preview: boolean
}

/** The order the cards are shown in: Campus Leasing is second, because a visitor with no account is the likeliest to arrive. */
export const LAUNCHER_ORDER: readonly ProductId[] = ['insights', 'leasing', 'living', 'family', 'crew', 'connect']

/** One colour per app, spread around the colour wheel. The name is mixed toward the theme's text colour in the stylesheet, so it stays readable in light, dark and high contrast. */
export const LAUNCHER_ACCENTS: Readonly<Record<ProductId, string>> = {
  insights: '#2a5bd7', leasing: '#0f8f8a', living: '#c9972f', family: '#d9473f', crew: '#4c9a2a', connect: '#5f7a99',
}

const CARDS: readonly LauncherCard[] = [
  {
    id: 'insights', to: '/sign-in', name: 'CAMPUS INSIGHTS', tagline: 'THE INSIGHTS ENGINE', slogan: 'See More. Understand More. Do More.',
    closing: 'From data to discovery. From discovery to decisions. From decisions to results.', accent: LAUNCHER_ACCENTS.insights, audience: 'For the team', preview: false,
  },
  {
    id: 'living', to: '/living/sign-in', name: 'CAMPUS LIVING', tagline: 'YOUR PLACE, SIMPLIFIED', slogan: 'Tap. Solve. Relax.',
    closing: 'From keys to comfort. From comfort to community. From community to home.', accent: LAUNCHER_ACCENTS.living, audience: 'For residents', preview: false,
  },
  ...PRODUCT_IDS.filter((id) => PRODUCTS[id].preview).map((id): LauncherCard => {
    const p = PRODUCTS[id]
    return { id, to: p.signInPath, name: p.name.toUpperCase(), tagline: p.tagline, slogan: p.slogan, closing: p.closing, accent: LAUNCHER_ACCENTS[id], audience: p.audience, preview: true }
  }),
]

export const LAUNCHER_CARDS: readonly LauncherCard[] = LAUNCHER_ORDER.map((id) => CARDS.find((c) => c.id === id)!)

export const LAUNCHER_PROMPT = 'Choose where you are headed.'
export const LAUNCHER_HIDDEN_HEADING = 'Choose your Campus app'