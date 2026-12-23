/** The in-app areas a page can be sent from or to. The server holds the same list (`CollaborationRules.IsShareRoute`); a test keeps them equal. */
export const SHARE_AREAS: readonly string[] = ['/', '/performance', '/finance', '/facilities', '/procurement', '/marketing', '/asset', '/development', '/partnerships', '/investor', '/legal', '/analysis', '/work', '/pricing', '/collections', '/turns', '/maintenance', '/kpi', '/reviews', '/datascope']

/** A plain path inside one of the areas: no host, query or traversal. */
export const isShareRoute = (route: string): boolean =>
  route.length <= 200 && /^\/[A-Za-z0-9/-]*$/.test(route) && !route.startsWith('//') && SHARE_AREAS.some((a) => route === a || (a !== '/' && route.startsWith(`${a}/`)))

/** The context a sent link may carry (ASK-04). The server holds the same list (`CollaborationRules.IsShareLink`). */
export const SHARE_PARAMS = ['propertyId', 'regionId', 'academicYearId', 'termType'] as const

const GUID = /^[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}$/i
const TERMS = new Set(['FALL', 'SPRING', 'SUMMER'])
const goodValue = (key: string, value: string): boolean => (key === 'termType' ? TERMS.has(value) : GUID.test(value))

/** A page link with nothing but the allowed context. */
export function isShareLink(link: string): boolean {
  const mark = link.indexOf('?')
  if (mark < 0) return isShareRoute(link)
  if (link.length > 300 || !isShareRoute(link.slice(0, mark))) return false
  const seen = new Set<string>()
  return link.slice(mark + 1).split('&').every((pair) => {
    const [key, value, ...rest] = pair.split('=')
    if (!key || value === undefined || rest.length > 0 || seen.has(key) || !(SHARE_PARAMS as readonly string[]).includes(key)) return false
    seen.add(key)
    return goodValue(key, value)
  })
}

type Context = Partial<Record<(typeof SHARE_PARAMS)[number], string>>

/** The page plus what the sender was looking at. A property in the path already says which property, so the context does not repeat or contradict it. */
export function shareLink(route: string, context: Context | null | undefined): string {
  const onProperty = route.startsWith('/performance/properties/')
  const query = SHARE_PARAMS.filter((k) => !(onProperty && (k === 'propertyId' || k === 'regionId')))
    .flatMap((k) => (context?.[k] && goodValue(k, context[k]) ? [`${k}=${context[k]}`] : []))
    .join('&')
  return query ? `${route}?${query}` : route
}

/** The context a followed link asks for, and the address with it taken out; null when the address carries none. */
export function incomingContext(pathname: string, search: string): { context: Context; rest: string } | null {
  const params = new URLSearchParams(search)
  const context: Context = {}
  for (const key of SHARE_PARAMS) {
    const value = params.get(key)
    if (value !== null && goodValue(key, value)) context[key] = value
    if (value !== null) params.delete(key)
  }
  if (Object.keys(context).length === 0 || !isShareRoute(pathname)) return null
  const rest = params.toString()
  return { context, rest: rest ? `${pathname}?${rest}` : pathname }
}
