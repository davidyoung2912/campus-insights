import type { ExtensionId } from '../../../../../shared/product/product'
import { EXTENDED_APPS } from '../../../../../domain/constituentApps'
import { EXTENSION_IDS } from '../../../../../shared/product/product'
import { CAPITAL_ABOUT } from './capital'
import { coordinationBand } from './coordination'
import { MARKETPLACE_ABOUT } from './marketplace'
import { PROJECTS_ABOUT } from './projects'
import { SAFETY_ABOUT } from './safety'
import { TALENT_ABOUT } from './talent'
import type { ExtendedAbout } from './define'

/** The About words of the five proposed apps. The demonstration people are read from the app definitions, so the two cannot disagree. */
export const EXTENDED_ABOUT: Readonly<Record<ExtensionId, ExtendedAbout>> = { capital: CAPITAL_ABOUT, projects: PROJECTS_ABOUT, talent: TALENT_ABOUT, marketplace: MARKETPLACE_ABOUT, safety: SAFETY_ABOUT }

const byExtension = <T>(pick: (about: ExtendedAbout, id: ExtensionId) => T): Readonly<Record<ExtensionId, T>> =>
  Object.fromEntries(EXTENSION_IDS.map((id) => [id, pick(EXTENDED_ABOUT[id], id)])) as Record<ExtensionId, T>

export const EXTENDED_TECHNICAL = byExtension((a) => a.technical)
export const EXTENDED_OVERVIEWS = byExtension((a, id) => ({ ...a.overview, people: EXTENDED_APPS[id].profiles.map(({ name, story }) => ({ name, story })) }))
// The coordination band closes each app's first page.
export const EXTENDED_PRODUCT_PAGES = byExtension((a, id) => a.pages.map((page, i) => (i === 0 ? { ...page, bands: [...page.bands, coordinationBand(id)] } : page)))
export const EXTENDED_TRY_PEOPLE = byExtension((_, id) => EXTENDED_APPS[id].profiles.map((p) => ({ name: p.name, story: p.story, intro: p.welcome.intro, sees: p.includes, never: p.excludes })))
export const EXTENDED_NEXT = byExtension((a) => a.next)
