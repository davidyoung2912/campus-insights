import type { ProductId } from '../../../../shared/product/product'
import type { CollabPlan } from './types'
import { CAPITAL_COLLAB } from './capital'
import { CONNECT_COLLAB } from './connect'
import { CREW_COLLAB } from './crew'
import { FAMILY_COLLAB } from './family'
import { INSIGHTS_COLLAB } from './insights'
import { LEASING_COLLAB } from './leasing'
import { LIVING_COLLAB } from './living'
import { MARKETPLACE_COLLAB } from './marketplace'
import { PROJECTS_COLLAB } from './projects'
import { SAFETY_COLLAB } from './safety'
import { TALENT_COLLAB } from './talent'

/** Every app's Collaboration page, by product. */
export const COLLAB_PLANS: Readonly<Record<ProductId, CollabPlan>> = {
  insights: INSIGHTS_COLLAB, leasing: LEASING_COLLAB, living: LIVING_COLLAB, family: FAMILY_COLLAB, crew: CREW_COLLAB, connect: CONNECT_COLLAB,
  capital: CAPITAL_COLLAB, projects: PROJECTS_COLLAB, talent: TALENT_COLLAB, marketplace: MARKETPLACE_COLLAB, safety: SAFETY_COLLAB,
}

export const COLLABORATION_PATH = 'collaboration'
export const collaborationAppPage = (name: string, plan: CollabPlan) => ({ path: COLLABORATION_PATH, label: 'Collaboration', title: plan.headline, summary: 'How people work together in ' + name + ', and with everyone beside it.' })
