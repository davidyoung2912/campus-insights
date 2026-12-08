import type { ActionCreateRequest, Level } from '../../../shared/api/types'

export const MAX_PLAYBOOK_PROPERTIES = 20

/** The shared code that makes the actions one initiative. */
export const playbookCode = (day: string, random: string): string => `PB-${day.replaceAll('-', '')}-${random.replace(/[^A-Za-z0-9]/g, '').slice(0, 6).toUpperCase()}`

export interface PlaybookDraft { title: string; description: string; priority: Level; dueDate: string; propertyIds: readonly string[] }

/** One action request a property, all carrying the same initiative code. No owner is assigned: each property's team takes its own. */
export function playbookRequests(draft: PlaybookDraft, code: string): ActionCreateRequest[] {
  return draft.propertyIds.map((propertyId) => ({
    title: draft.title.trim(), description: draft.description.trim() || undefined, priorityCode: draft.priority, dueDate: draft.dueDate || undefined, propertyId, initiativeCode: code,
  }))
}

export function playbookProblem(draft: PlaybookDraft): string | null {
  if (!draft.title.trim()) return 'Enter a title.'
  if (draft.propertyIds.length < 2) return 'Choose at least two properties. For one, use New action.'
  if (draft.propertyIds.length > MAX_PLAYBOOK_PROPERTIES) return `Choose at most ${MAX_PLAYBOOK_PROPERTIES} properties.`
  return null
}
