import { isApiError } from '../api/errors'

/** Why a change did not happen: the server's own field messages when it sent them, else plain words for the failure. */
export function saveProblem(error: unknown): string {
  if (!isApiError(error)) return 'Something went wrong. Nothing was changed.'
  const fields = Object.values(error.fieldErrors ?? {}).flat()
  if (fields.length) return fields.join(' ')
  switch (error.code) {
    case 'offline': return 'You are offline. Nothing was saved. Try again when you are back online.'
    case 'forbidden': return 'You may not do this. Nothing was changed.'
    case 'notFound': return 'This is not available to you, or no longer exists.'
    case 'conflict': return 'This has already changed, or something is already waiting. Reload and look again.'
    default: return 'Something went wrong. Nothing was changed.'
  }
}
