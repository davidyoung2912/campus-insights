import { answerFor, questionProblem, type HelpTopic } from '../../../shared/helper/helpModel'
import type { RequestData, TouchpointItemData } from '../../../shared/api/types'
import { KIND_LABELS, STATUS_LABELS } from './touchpointView'

/** The resident's own updates and repair requests that match what was typed (framework-free). Only what the server already sent them; an empty search finds nothing. */
export const MAX_RECORD_RESULTS = 5

export function searchRecords(query: string, updates: readonly TouchpointItemData[], requests: readonly RequestData[], trackRoute: string | undefined): readonly HelpTopic[] {
  if (query.trim() === '' || questionProblem(query)) return []
  const topics: HelpTopic[] = [
    ...updates.map((u) => ({ id: u.id, title: u.title, text: `${KIND_LABELS[u.kind] ?? u.kind}. ${STATUS_LABELS[u.status] ?? u.status}. ${u.body}`, route: `/living/updates/${u.id}` })),
    ...(trackRoute ? requests.map((r) => ({ id: r.id, title: `Repair: ${r.categoryLabel}`, text: r.description, route: trackRoute })) : []),
  ]
  return answerFor(query, topics, MAX_RECORD_RESULTS).matches
}
