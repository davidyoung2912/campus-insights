import type { ProductId } from '../../../../shared/product/product'
import type { ToolPlan } from './types'
import { CAPITAL_TOOLS } from './capital'
import { CONNECT_TOOLS } from './connect'
import { CREW_TOOLS } from './crew'
import { FAMILY_TOOLS } from './family'
import { INSIGHTS_TOOLS } from './insights'
import { LEASING_TOOLS } from './leasing'
import { LIVING_TOOLS } from './living'
import { MARKETPLACE_TOOLS } from './marketplace'
import { PROJECTS_TOOLS } from './projects'
import { SAFETY_TOOLS } from './safety'
import { TALENT_TOOLS } from './talent'

/** Every app's Tools page, by product. */
export const TOOL_PLANS: Readonly<Record<ProductId, ToolPlan>> = {
  insights: INSIGHTS_TOOLS, leasing: LEASING_TOOLS, living: LIVING_TOOLS, family: FAMILY_TOOLS, crew: CREW_TOOLS, connect: CONNECT_TOOLS,
  capital: CAPITAL_TOOLS, projects: PROJECTS_TOOLS, talent: TALENT_TOOLS, marketplace: MARKETPLACE_TOOLS, safety: SAFETY_TOOLS,
}

export const TOOLS_PATH = 'tools'
export const toolsAppPage = (name: string, plan: ToolPlan) => ({ path: TOOLS_PATH, label: 'Tools', title: plan.headline, summary: 'What the tool drawer puts beside every page of ' + name + '.' })
