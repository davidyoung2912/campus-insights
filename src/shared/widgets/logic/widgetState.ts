/** The one state contract every widget follows (API guide 5.7). Pure: it decides which state to show; components only draw it. */

export type WidgetState = 'loading' | 'ready' | 'empty' | 'error' | 'unauthorized' | 'stale' | 'partial' | 'illustrative'

export interface StateInput {
  /** The query's own status. */
  fetch: 'pending' | 'error' | 'success'
  /** The failure, when `fetch` is `error`: only its code is read. */
  errorCode?: string
  /** The envelope's `meta.dataStatus`, when there is data. */
  dataStatus?: string
  /** True when the response was valid and had nothing to show. */
  isEmpty?: boolean
}

/** Codes that mean "you may not see this": the screen keeps no sensitive data and says so. */
const UNAUTHORIZED = new Set(['forbidden', 'notFound', 'unauthenticated'])

/**
 * Failure beats data, then access, then emptiness, then the data's own status. `UNAVAILABLE` at the envelope level is an error from the
 * reader's view (no values), but a widget that is merely `UNCERTIFIED` still shows its numbers, with a label.
 */
export function stateFor(i: StateInput): WidgetState {
  if (i.fetch === 'pending') return 'loading'
  if (i.fetch === 'error') return UNAUTHORIZED.has(i.errorCode ?? '') ? 'unauthorized' : 'error'
  if (i.dataStatus === 'UNAVAILABLE') return 'error'
  if (i.isEmpty) return 'empty'
  if (i.dataStatus === 'STALE') return 'stale'
  if (i.dataStatus === 'PARTIAL') return 'partial'
  if (i.dataStatus === 'ILLUSTRATIVE') return 'illustrative'
  return 'ready'
}

/** States where values are on screen and a notice sits above them. */
export const showsData = (s: WidgetState): boolean => s === 'ready' || s === 'stale' || s === 'partial' || s === 'illustrative'

export interface StateCopy {
  title: string
  body: string
  retry: boolean
}

/** The words for the states that replace content. Wording is plain and says what to do next. */
export function copyFor(state: WidgetState, errorCode?: string): StateCopy | null {
  switch (state) {
    case 'empty': return { title: 'Nothing to show yet', body: 'Nothing matches this view. Try another term, region or property.', retry: false }
    case 'unauthorized': return { title: 'You do not have access to this', body: 'Your role does not include this view. Ask the person who runs this demo if you need it.', retry: false }
    case 'error':
      if (errorCode === 'offline') return { title: 'You are offline', body: 'Reconnect to load this. What you saw before is not kept on this device.', retry: true }
      if (errorCode === 'rateLimited') return { title: 'Too many requests', body: 'Wait a moment, then try again.', retry: true }
      if (errorCode === 'invalid') return { title: 'This view is not valid', body: 'Change the filters above and try again.', retry: false }
      return { title: 'This could not load', body: 'Something went wrong on our side. Try again in a moment.', retry: true }
    default: return null
  }
}
