/**
 * The launcher's six cards (Insights, Living, Family, Crew, Leasing, Connect), as data: the words are specified and a test keeps them exact. Names are written as they are shown. The product marks beside each
 * line (Mycroft, Insight Charts, Winston, Hudson) are chosen by `key` in the screen.
 */
import { PRODUCTS, PRODUCT_IDS, type ProductId } from '../../../shared/product/product'

export interface LauncherCard {
  id: ProductId
  /** Where the whole card leads. */
  to: string
  name: string
  tagline: string
  slogan: string
  /** Lines with a mark beside them. */
  lines: readonly { key: 'mycroft' | 'insight-charts' | 'winston' | 'hudson'; name: string; text: string }[]
  closing: string
  /** Who the card is for, in a few words. */
  audience: string
  /** True while the product is a placeholder app (CE2) with no accounts behind it yet; the card says Preview. */
  preview: boolean
}

export const LAUNCHER_CARDS: readonly LauncherCard[] = [
  {
    id: 'insights', to: '/sign-in', name: 'CAMPUS INSIGHTS', tagline: 'THE INSIGHTS ENGINE', slogan: 'See More. Understand More. Do More.',
    lines: [
      { key: 'mycroft', name: 'MYCROFT', text: 'Intelligence & Detection' },
      { key: 'insight-charts', name: 'INSIGHT CHARTS', text: 'Analytics & Decisions' },
      { key: 'winston', name: 'WINSTON', text: 'Guidance & Assistance' },
    ],
    closing: 'From data to discovery. From discovery to decisions. From decisions to results.', audience: 'For the team', preview: false,
  },
  {
    id: 'living', to: '/living/sign-in', name: 'CAMPUS LIVING', tagline: 'YOUR PLACE, SIMPLIFIED', slogan: 'Tap. Solve. Relax.',
    lines: [
      { key: 'hudson', name: 'HUDSON', text: 'Service & Support' },
    ],
    closing: 'From keys to comfort. From comfort to community. From community to home.', audience: 'For residents', preview: false,
  },
  ...PRODUCT_IDS.filter((id) => PRODUCTS[id].preview).map((id): LauncherCard => {
    const p = PRODUCTS[id]
    return { id, to: p.signInPath, name: p.name.toUpperCase(), tagline: p.tagline, slogan: p.slogan, lines: [], closing: p.closing, audience: p.audience, preview: true }
  }),
]

export const LAUNCHER_PROMPT = 'Choose where you are headed.'
export const LAUNCHER_HIDDEN_HEADING = 'Choose your Campus app'