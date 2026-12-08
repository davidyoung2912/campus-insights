/** The in-app areas a page can be sent from or to. The server holds the same list (`CollaborationRules.IsShareRoute`); a test keeps them equal. */
export const SHARE_AREAS: readonly string[] = ['/', '/performance', '/finance', '/facilities', '/procurement', '/marketing', '/asset', '/development', '/partnerships', '/investor', '/legal', '/analysis', '/work', '/pricing', '/collections', '/turns', '/maintenance', '/kpi', '/reviews']

/** A plain path inside one of the areas: no host, query or traversal. */
export const isShareRoute = (route: string): boolean =>
  route.length <= 200 && /^\/[A-Za-z0-9/-]*$/.test(route) && !route.startsWith('//') && SHARE_AREAS.some((a) => route === a || (a !== '/' && route.startsWith(`${a}/`)))
