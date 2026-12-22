import type { DutyHandoffRequest } from '../api/types'

/** Only an address inside the app is followed. */
export const inAppRoute = (route: string | null | undefined): string | null => (route && route.startsWith('/') && !route.startsWith('//') ? route : null)

/** The dialog's rules, framework-free. The server checks them again. */
export const handoffReady = (b: DutyHandoffRequest): boolean => b.propertyId !== '' && b.dutyCode !== '' && (b.text?.trim().length ?? 0) >= 10

export function handoffProblem(code: string): string {
  if (code === 'conflict') return 'Nobody is named for that team at this property. Choose another team, or ask a regional manager to name someone.'
  if (code === 'offline') return 'You are offline, so nothing was sent. Try again when you are back online.'
  return 'It was not sent and nothing was changed. Check the details and try again.'
}
