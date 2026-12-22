import { page, type AppDef, type TabArea, type TabDef } from '../types'
import { PREVIEW_FEATURES } from './features'
import type { PreviewPersona } from './personas'

const AREAS: readonly TabArea[] = ['teal', 'gold', 'pink', 'blue']
const TODAY = 'This persona is a preview. Every page is a placeholder that shows where it will sit. Nothing is saved, sent or connected to a real system, and every person and figure is fictional.'

/** One persona as its own small app at /<app>/preview, so its menu holds only its own items. */
export function previewApp(persona: PreviewPersona): AppDef {
  const code = persona.code.toUpperCase()
  const features = PREVIEW_FEATURES[code]!
  const areas: TabDef[] = persona.areas.map((a, i) => ({
    key: a.key, label: a.label, area: AREAS[i % AREAS.length]!, blurb: a.blurb,
    pages: a.features.map((n) => {
      const [title, intro, willDo] = features[n - 1]!
      return page(`f${n}`, title, intro, willDo, 'PREVIEW', `${code}-${String(n).padStart(2, '0')}`, 'idea')
    }),
  }))
  return {
    id: persona.app, base: `/${persona.app}/preview`, homeIntro: persona.intro, relationshipHeading: 'Your role', publicEntry: false, summary: [persona.intro, ...persona.goals], today: TODAY,
    tabs: [
      { key: 'home', label: 'Home', area: 'blue', blurb: 'Your role and where to look.', pages: [page('home', 'Home', persona.intro, persona.firstSteps, 'PREVIEW', code, 'wave')] },
      ...areas,
      { key: 'me', label: 'Me', area: 'plum', blurb: 'Your role and settings.', pages: [page('me', 'Me', 'Your role and your display settings.', ['Show what your role includes', 'Change how the app looks'], 'PREVIEW', code, 'wave')] },
    ],
    profiles: [{ code: persona.code, name: persona.name, story: persona.story, tabs: persona.areas.map((a) => a.key), welcome: { intro: persona.intro, firstSteps: persona.firstSteps }, goals: persona.goals, includes: persona.includes, excludes: persona.excludes, lockedNote: '' }],
  }
}
