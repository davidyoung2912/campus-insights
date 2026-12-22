import { answerFor, questionProblem, type HelpTopic } from './helpModel'

/**
 * Search in Campus Living, Family, Crew, Leasing and Connect (framework-free). It looks only at the app's own fixed help topics that point to a page, so it finds pages and what they
 * are for. It calls no server and reads no account data, and an empty search lists every page the person can reach.
 */
export const MAX_RESULTS = 8

/** Ctrl+K, or Command+K, opens Search (the same chord as the Campus Insights command bar). */
export const isSearchShortcut = (e: { key: string; ctrlKey: boolean; metaKey: boolean; altKey: boolean; shiftKey: boolean }): boolean =>
  (e.ctrlKey || e.metaKey) && !e.altKey && !e.shiftKey && e.key.toLowerCase() === 'k'

export function searchPages(query: string, topics: readonly HelpTopic[], max = MAX_RESULTS): readonly HelpTopic[] {
  const pages = topics.filter((t): t is HelpTopic & { route: string } => !!t.route)
  if (query.trim() === '') return pages
  if (questionProblem(query)) return []
  return answerFor(query, pages, max).matches
}
