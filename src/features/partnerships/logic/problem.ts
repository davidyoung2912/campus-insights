import { isApiError } from '../../../shared/api/errors'

/** Wording for a failed partnership change. A conflict or a validation problem carries the server's own sentence, because it says exactly what to fix. */
export function changeProblem(error: unknown): string {
  if (isApiError(error)) {
    if ((error.code === 'conflict' || error.code === 'invalid') && error.message) return error.message
    if (error.code === 'offline') return 'You are offline. Nothing was changed. Try again when you are connected.'
    if (error.code === 'forbidden') return 'Your role cannot make this change.'
    if (error.code === 'notFound') return 'That was not found. It may have been removed.'
  }
  return 'That did not work and nothing was changed. Try again.'
}
