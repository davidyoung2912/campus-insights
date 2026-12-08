import type { ReviewAction, ReviewActionRequest } from '../../../shared/api/types'

/** Rows shown in a list before the person asks for the rest. */
export const FIRST_ROWS = 6

/** What a form starts with: nothing, except a choice that has only one answer (the one property in scope, say). */
export function startValues(action: ReviewAction): Record<string, string> {
  return Object.fromEntries(action.fields.map((f) => [f.key, f.type === 'CHOICE' && f.options?.length === 1 ? f.options[0]!.value : '']))
}

/** True while a required field is still empty. The server checks the values themselves. */
export function incomplete(action: ReviewAction, values: Readonly<Record<string, string>>): boolean {
  return action.fields.some((f) => f.required && !values[f.key]?.trim())
}

/** The request for one action: the page's property filter, the row if there is one, and only the inputs that were filled in. */
export function actionRequest(propertyId: string | undefined, rowRef: string | undefined, values: Readonly<Record<string, string>>): ReviewActionRequest {
  const filled = Object.fromEntries(Object.entries(values).filter(([, v]) => v.trim() !== '').map(([k, v]) => [k, v.trim()]))
  return { propertyId, rowRef, values: filled }
}
