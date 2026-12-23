import type { ProductId } from '../../../../shared/product/product'
import { INSIGHTS_SCOPE } from './insights'
import { CAPITAL_SCOPE, MARKETPLACE_SCOPE, PROJECTS_SCOPE, SAFETY_SCOPE, TALENT_SCOPE } from './proposed'
import { CONNECT_SCOPE, CREW_SCOPE, LEASING_SCOPE, LIVING_SCOPE } from './teams'
import type { ScopePlan } from './types'

/** Every app with a DataScope page. Campus Family has none: families do not have DataScope. */
export type ScopeAppId = Exclude<ProductId, 'family'>

export const SCOPE_PLANS: Readonly<Record<ScopeAppId, ScopePlan>> = {
  insights: INSIGHTS_SCOPE, leasing: LEASING_SCOPE, living: LIVING_SCOPE, crew: CREW_SCOPE, connect: CONNECT_SCOPE,
  capital: CAPITAL_SCOPE, projects: PROJECTS_SCOPE, talent: TALENT_SCOPE, marketplace: MARKETPLACE_SCOPE, safety: SAFETY_SCOPE,
}

export const DATASCOPE_PATH = 'datascope'
export const dataScopeAppPage = (name: string, plan: ScopePlan) => ({ path: DATASCOPE_PATH, label: 'DataScope', title: plan.headline, summary: 'Exploring the figures behind ' + name + ', inside what each person may see.' })
