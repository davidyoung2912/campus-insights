import type { ProductId } from '../../../../shared/product/product'
import type { AppPlan } from './types'
import { CAPITAL_PLAN } from './capital'
import { CONNECT_PLAN } from './connect'
import { CREW_PLAN } from './crew'
import { FAMILY_PLAN } from './family'
import { INSIGHTS_PLAN } from './insights'
import { LEASING_PLAN } from './leasing'
import { LIVING_PLAN } from './living'
import { MARKETPLACE_PLAN } from './marketplace'
import { PROJECTS_PLAN } from './projects'
import { SAFETY_PLAN } from './safety'
import { TALENT_PLAN } from './talent'

/** Every app's Intelligence proposal, by product. */
export const APP_PLANS: Readonly<Record<ProductId, AppPlan>> = {
  insights: INSIGHTS_PLAN, leasing: LEASING_PLAN, living: LIVING_PLAN, family: FAMILY_PLAN, crew: CREW_PLAN, connect: CONNECT_PLAN,
  capital: CAPITAL_PLAN, projects: PROJECTS_PLAN, talent: TALENT_PLAN, marketplace: MARKETPLACE_PLAN, safety: SAFETY_PLAN,
}

export const INTELLIGENCE_PATH = 'intelligence'
export const intelligenceAppPage = (name: string, plan: AppPlan) => ({ path: INTELLIGENCE_PATH, label: 'Intelligence', title: plan.headline, summary: 'How intelligence is proposed to work in ' + name + ': the agents, what each would do, and where each stops.' })
