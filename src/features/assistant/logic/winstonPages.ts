import type { WinstonPageData } from '../../../shared/api/types'

/**
 * Finds the catalogue page for a route (Winston everywhere, X0). The catalogue is the server's list of pages the person may be helped on; its `route` is the client route
 * pattern. Framework-free so it is tested in node. The most specific match wins: a pattern with more fixed segments beats one with parameters.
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

/** The question a starter chip sends: exactly its own text. Kept as a function so a change to how starters are sent is one place. */
export const starterQuestion = (starter: string): string => starter.trim()
