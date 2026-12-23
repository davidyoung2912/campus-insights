import type { ProductId } from '../product/product'

/** Each app audience has its own tool routes (docs/tool-expansion-plan.md, section 4). The server decides access; this only picks the right door. */
export const APP_TOOL_ROUTES: Readonly<Record<string, string>> = {
  RESIDENT: '/living/tools',
  HOUSEHOLD: '/living/household-member/tools',
  LIVING_STAFF: '/living/team/tools',
  FAMILY: '/family/tools',
  PROSPECT: '/leasing/me/tools',
  LEASING_STAFF: '/leasing/team/tools',
  VENDOR: '/crew/tools',
  CONNECT: '/connect/tools',
}

export const VISITOR_TOOL_ROUTE = '/leasing/public/tools-calc'

/** Null where there is nothing to ask: a signed-out visitor anywhere but Campus Leasing, a proposed app with no accounts, or a staff account. */
export function appToolRoute(accessDomain: string | undefined, app: ProductId): string | null {
  if (!accessDomain) return app === 'leasing' ? VISITOR_TOOL_ROUTE : null
  return APP_TOOL_ROUTES[accessDomain] ?? null
}
