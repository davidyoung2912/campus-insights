/**
 * The launcher's two cards, as data: the words are specified and a test keeps them exact. Names are written as they are shown. The product marks beside each
 * line (Mycroft, Insight Charts, Winston) are chosen by `key` in the screen.
 */
export interface LauncherCard {
  id: 'insights' | 'living'
  /** Where the whole card leads. */
  to: string
  name: string
  tagline: string
  slogan: string
  /** Lines with a mark beside them; empty for Campus Living. */
  lines: readonly { key: 'mycroft' | 'insight-charts' | 'winston'; name: string; text: string }[]
  closing: string
}

export const LAUNCHER_CARDS: readonly LauncherCard[] = [
  {
    id: 'insights', to: '/sign-in', name: 'CAMPUS INSIGHTS', tagline: 'THE INSIGHTS ENGINE', slogan: 'See More. Understand More. Do More.',
    lines: [
      { key: 'mycroft', name: 'MYCROFT', text: 'Intelligence & Detection' },
      { key: 'insight-charts', name: 'INSIGHT CHARTS', text: 'Analytics & Decisions' },
      { key: 'winston', name: 'WINSTON', text: 'Guidance & Assistance' },
    ],
    closing: 'From data to discovery. From discovery to decisions. From decisions to results.',
  },
  {
    id: 'living', to: '/living/sign-in', name: 'CAMPUS LIVING', tagline: 'YOUR PLACE, SIMPLIFIED', slogan: 'Tap. Solve. Relax.',
    lines: [],
    closing: 'From keys to comfort. From comfort to community. From community to home.',
  },
]

export const LAUNCHER_PROMPT = 'Choose where you are headed.'
export const LAUNCHER_HIDDEN_HEADING = 'Choose Campus Insights or Campus Living'
export const LAUNCHER_FOOTER = 'Every person, property and figure here is fictional.'
