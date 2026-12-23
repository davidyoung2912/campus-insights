import type { WinstonPageData } from '../api/types'

/**
 * Finds the catalogue page for a route (Winston everywhere, X0; the tool drawer, T0). The catalogue is the server's list of pages the person may be helped on; its `route` is the
 * client route pattern. Framework-free so it is tested in node. The most specific match wins: a pattern with more fixed segments beats one with parameters.
 */
const segments = (path: string): string[] => path.split('/').filter((s) => s.length > 0)

function matches(pattern: string, pathname: string): boolean {
  const p = segments(pattern)
  const q = segments(pathname)
  if (p.length !== q.length) return false
  return p.every((seg, i) => (seg.startsWith(':') ? q[i]!.length > 0 : seg === q[i]))
}

const specificity = (pattern: string): number => segments(pattern).filter((s) => !s.startsWith(':')).length * 2 + segments(pattern).length

export function pageFor(pathname: string, pages: readonly WinstonPageData[]): WinstonPageData | undefined {
  return pages.filter((p) => matches(p.route, pathname)).sort((a, b) => specificity(b.route) - specificity(a.route))[0]
}

/** Every `:name` segment of a pattern, with its value in the path; empty when the path does not fit. */
export function routeParams(pattern: string, pathname: string): Readonly<Record<string, string>> {
  if (!matches(pattern, pathname)) return {}
  const q = segments(pathname)
  return Object.fromEntries(segments(pattern).flatMap((seg, i) => (seg.startsWith(':') ? [[seg.slice(1), q[i]!]] : [])))
}

/** The value of one `:name` segment of a pattern in a path, when the path fits the pattern. */
export const routeParam = (pattern: string, pathname: string, name: string): string | undefined => routeParams(pattern, pathname)[name]
