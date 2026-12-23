export const MAX_ROLL_OUT_PROPERTIES = 20

export interface RollOutDraft { title: string; description: string; priority: string; dueDate: string; propertyIds: readonly string[] }

export function rollOutProblem(draft: RollOutDraft): string | null {
  if (!draft.title.trim()) return 'Enter a title.'
  if (draft.propertyIds.length < 2) return 'Choose at least two properties. For one, use New action.'
  if (draft.propertyIds.length > MAX_ROLL_OUT_PROPERTIES) return `Choose at most ${MAX_ROLL_OUT_PROPERTIES} properties.`
  return null
}

/** The grid's one line: what is done, then what needs attention. */
export function rollOutProgress(r: { total: number; done: number; blocked: number; late: number; hidden: number }): string {
  return [
    `${r.done} of ${r.total} done`,
    r.blocked > 0 ? `${r.blocked} blocked` : '',
    r.late > 0 ? `${r.late} late` : '',
    r.hidden > 0 ? `${r.hidden} outside your access` : '',
  ].filter(Boolean).join(', ')
}
