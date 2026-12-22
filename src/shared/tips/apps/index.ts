import { SUITE_TIP_CATALOGUE } from '../suiteTips'
import { CAPITAL_TIPS } from './capital'
import { CONNECT_TIPS } from './connect'
import { CREW_TIPS } from './crew'
import { FAMILY_TIPS } from './family'
import { SECTIONS_TIPS, SETTINGS_TIPS } from './frame'
import { LEASING_TIPS } from './leasing'
import { LIVING_PERSONAS_TIPS } from './livingPersonas'
import { MARKETPLACE_TIPS } from './marketplace'
import { PREVIEW_TIPS } from './preview'

const pages: Readonly<Record<string, readonly string[]>> = {
  ...FAMILY_TIPS, ...CREW_TIPS, ...LEASING_TIPS, ...CONNECT_TIPS, ...CAPITAL_TIPS, ...MARKETPLACE_TIPS, ...LIVING_PERSONAS_TIPS, ...PREVIEW_TIPS,
}

/**
 * The tips of every page the constituent frame draws, by tip id (`domain/constituentApps/tipKey.ts`). Loaded on demand by `TipCard`, so the words stay out of the first
 * download. Hudson's apps have a file each here; Winston's three are in `suiteTips.ts`.
 */
export function appTips(id: string): readonly string[] | undefined {
  const own = pages[id] ?? SUITE_TIP_CATALOGUE[id]
  if (own) return own
  if (id.endsWith('/me/settings')) return SETTINGS_TIPS
  if (id.endsWith('/me/sections')) return SECTIONS_TIPS
  return undefined
}
