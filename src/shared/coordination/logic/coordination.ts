import { isApiError } from '../../api/errors'

/** The server's own field message when it gave one, else plain wording: what happened and what is safe. */
export function coordinationProblem(error: unknown): string {
  if (!isApiError(error)) return 'Something went wrong. Nothing was changed.'
  const field = Object.values(error.fieldErrors ?? {})[0]?.[0]
  if (field) return field
  if (error.code === 'offline') return 'You are offline, so nothing was saved.'
  if (error.code === 'forbidden') return 'You do not have permission to do this.'
  if (error.code === 'notFound') return 'This is not available to you, or it no longer exists.'
  if (error.code === 'conflict') return 'This changed while you were looking. Reload and try again.'
  return 'Something went wrong. Nothing was changed.'
}

export const audienceLabel = (code: string): string => ({ STAFF: 'Staff', RESIDENTS: 'Residents', FAMILIES: 'Families' }[code] ?? code)

export const announcementState = (state: string): string =>
  ({ PENDING: 'Waiting for approval', PUBLISHED: 'Published', RETURNED: 'Returned', WITHDRAWN: 'Withdrawn' }[state] ?? state)

export const placeKindLabel = (kind: string): string => ({ PROPERTY: 'Properties', REGION: 'Regions', DUTY: 'Duties', PROJECT: 'Projects' }[kind] ?? kind)

/** Where a place's page lives. A duty is named by its code; the others by public id. */
export const placeRoute = (place: { kind: string; id?: string | null; dutyCode?: string | null }): string =>
  `/work/places/${place.kind.toLowerCase()}/${place.kind === 'DUTY' ? place.dutyCode : place.id}`
