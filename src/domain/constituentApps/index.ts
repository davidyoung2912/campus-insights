import type { ExtensionId } from '../../shared/product/product'
import type { AppDef } from './types'
import { CAPITAL } from './capital'
import { MARKETPLACE } from './marketplace'
import { PROJECTS } from './projects'
import { SAFETY } from './safety'
import { TALENT } from './talent'

/** The five proposed apps (docs/CampusOne_Extended_Enterprise_Applications_Functional_Requirements.md), drawn by the same frame as the other constituent apps. Front end only for now. */
export const EXTENDED_APPS: Readonly<Record<ExtensionId, AppDef>> = { capital: CAPITAL, projects: PROJECTS, talent: TALENT, marketplace: MARKETPLACE, safety: SAFETY }
