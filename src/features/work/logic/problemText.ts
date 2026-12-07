import { ApiError, isApiError } from '../../../shared/api/errors'

/** Plain wording for a failed read or write: what happened, what is safe, what next. */
export function problemText(error: unknown, doing: string): string {
  const code = isApiError(error) ? error.code : 'server'
  switch (code) {
    case 'offline': return `You are offline, so ${doing} did not happen. Nothing was saved. Try again when you are back online.`
    case 'forbidden': return `You do not have permission to do this. Nothing was changed.`
    case 'notFound': return `This is not available to you, or it no longer exists. Nothing was changed.`
    case 'invalid': return `Some details need fixing before ${doing} can happen.`
    case 'conflict': return `Someone else changed this first. Reload to see the latest, then try again.`
    default: return `Something went wrong, so ${doing} did not happen. Nothing was changed. Try again, or ask your administrator if it keeps happening.`
  }
}

export const referenceOfError = (e: unknown): string | undefined => (e instanceof ApiError ? e.reference : undefined)
