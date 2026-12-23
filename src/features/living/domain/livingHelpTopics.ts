import type { HelpTopic } from '../../../shared/helper/helpModel'
import type { AppHelp } from '../../../shared/helper/HelperSheet'
import type { LivingMeData } from '../../../shared/api/types'
import { PICTURE_TOPIC } from '../../../shared/visual/logic/ask'
import { helpFor } from './livingCopy'
import { LIVING_WORDS } from './livingGlossary'
import { allSections } from './livingNav'

/**
 * What Hudson knows in Campus Living, from the same fixed help text the pages use: one topic for each page the resident may open in the current phase (its own line from
 * `helpFor`), how the tabs follow the lease, the demonstration note and who to ask. Fixed text only; nothing is read from the resident's record.
 */
export function livingHelp(me: Pick<LivingMeData, 'tabs'>, pathname: string, pageKey: string | undefined): AppHelp {
  const pages: HelpTopic[] = allSections(me).flatMap((g) => g.items.map((it) => ({
    id: it.route, title: it.label, text: `${helpFor(it.route, it.key)}${it.status === 'LIVE' ? '' : ` It is a ${it.status.toLowerCase()} and does not work yet.`}`, route: it.route, keywords: it.route === '/living/me/words' ? [g.label, ...LIVING_WORDS.map((w) => w.term)] : [g.label],
  })))
  const topics: HelpTopic[] = [
    { id: 'navigation', title: 'Finding your way', text: 'The tabs follow your lease. Me, then All sections, lists every page you can open.', route: '/living/me/sections', keywords: ['menu', 'tab', 'pages', 'where', 'phase'] },
    { id: 'demo', title: 'About this demonstration', text: 'Campus Living is a standalone demonstration. Every person, building, date and figure is fictional. Nothing here describes a real company.', keywords: ['real', 'fake', 'fictional', 'demo'] },
    { id: 'ask', title: 'Who to ask', text: 'Ask the person who runs this demo. When you report a problem, include the reference code shown with the error.', keywords: ['help', 'contact', 'support', 'person'] },
    PICTURE_TOPIC,
    ...pages,
  ]
  const here = pages.find((t) => t.id === pathname)
  return {
    pageTitle: here?.title ?? 'this page',
    pageText: helpFor(pathname, pageKey),
    topics,
    starters: [
      { label: 'What is this page for?', topicId: here?.id ?? 'navigation' },
      { label: 'How do I find a page?', topicId: 'navigation' },
      { label: 'Is any of this real?', topicId: 'demo' },
      { label: 'Who do I ask?', topicId: 'ask' },
    ],
  }
}
