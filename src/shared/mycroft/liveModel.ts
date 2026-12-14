/**
 * Mycroft's live updates on the client (M5), framework-free. The server pushes hints that carry a public id and a fixed code; the browser reads the authorised view over REST. A missed hint costs
 * nothing: the change cursor (`GET /mycroft/changes`) is the guarantee, and these rules decide when to ask it.
 */

export type HintName = 'findingChanged' | 'notificationCreated' | 'briefingChanged' | 'adminActivity'
export const HINT_NAMES: readonly HintName[] = ['findingChanged', 'notificationCreated', 'briefingChanged', 'adminActivity']

export const CHANGE_KINDS = ['FINDING_OPENED', 'FINDING_UPDATED', 'FINDING_WORSENED', 'FINDING_RECOVERED', 'FINDING_ASSIGNED', 'FINDING_COMMENTED'] as const
export type ChangeKind = (typeof CHANGE_KINDS)[number]

const GUID = /^[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}$/i

export interface FindingHint { findingId: string; kind: ChangeKind }

/** A hint is trusted for nothing but its two fields, each checked; anything else is ignored. */
export function parseFindingHint(raw: unknown): FindingHint | null {
  const h = raw as { findingId?: unknown; kind?: unknown } | null
  if (!h || typeof h.findingId !== 'string' || !GUID.test(h.findingId) || typeof h.kind !== 'string') return null
  return (CHANGE_KINDS as readonly string[]).includes(h.kind) ? { findingId: h.findingId, kind: h.kind as ChangeKind } : null
}

/** What a hint makes the page read again. */
export type Refresh = 'finding' | 'findings' | 'notifications' | 'briefing' | 'admin'

export function refreshFor(hint: HintName): readonly Refresh[] {
  switch (hint) {
    case 'findingChanged': return ['finding', 'findings', 'admin']
    case 'notificationCreated': return ['notifications']
    case 'briefingChanged': return ['briefing']
    case 'adminActivity': return ['admin']
  }
}

/** The line shown when a change deserves one. Quiet kinds (an update, a comment) show nothing: the screen just changes. */
export function toastFor(kind: ChangeKind): string | null {
  switch (kind) {
    case 'FINDING_OPENED': return 'Mycroft raised a finding for you.'
    case 'FINDING_ASSIGNED': return 'A finding was handed to you.'
    case 'FINDING_WORSENED': return 'A finding you follow got worse.'
    case 'FINDING_RECOVERED': return 'A finding recovered.'
    default: return null
  }
}

/** The line for changes found after a gap (a reconnect, a returning tab): one sentence, never one per change. */
export const gapLine = (count: number): string | null => (count <= 0 ? null : count === 1 ? 'One finding changed while you were away.' : `${count} findings changed while you were away.`)

/** The API address with `/api/v1` removed: the hub lives beside the REST routes, not under them. */
export function hubUrl(apiBase: string): string {
  const root = apiBase.trim().replace(/\/+$/, '').replace(/\/api\/v1$/i, '')
  return `${root}/hubs/mycroft`
}

/** Starting values, untuned: how long to wait before each reconnect attempt, then the last one for ever. */
export const RECONNECT_MS: readonly number[] = [0, 2000, 5000, 10_000, 30_000]
export const reconnectDelay = (attempt: number): number => RECONNECT_MS[Math.min(Math.max(attempt, 0), RECONNECT_MS.length - 1)]!

/** While the hub is down the cursor is read every minute, and every 15 seconds once it has been down a while (plan 5.4). Starting values, untuned. */
export const CURSOR_POLL_MS = 60_000
export const CURSOR_POLL_LONG_DOWN_MS = 15_000
export const LONG_DOWN_AFTER_MS = 5 * 60_000
export const cursorPollDelay = (downForMs: number): number => (downForMs >= LONG_DOWN_AFTER_MS ? CURSOR_POLL_LONG_DOWN_MS : CURSOR_POLL_MS)

/** How long a toast stays. */
export const TOAST_MS = 9000

/** The moment the access token ends, read from its own `exp` claim; null for anything that is not a token. Only the person's own token is ever read, and only for its expiry. */
export function tokenExpiresAtMs(token: string | null | undefined): number | null {
  const part = token?.split('.')[1]
  if (!part) return null
  try {
    const json = atob(part.replace(/-/g, '+').replace(/_/g, '/').padEnd(Math.ceil(part.length / 4) * 4, '='))
    const exp = (JSON.parse(json) as { exp?: unknown }).exp
    return typeof exp === 'number' && Number.isFinite(exp) ? exp * 1000 : null
  } catch { return null }
}

/** A token with a minute or less left (or none) is renewed before the hub is asked to connect with it. */
export const TOKEN_MARGIN_MS = 60_000
export const needsFreshToken = (token: string | null | undefined, nowMs: number): boolean => {
  const end = tokenExpiresAtMs(token)
  return end === null || end - nowMs <= TOKEN_MARGIN_MS
}

/** Who opens a connection: staff who may read findings or administer data. A resident never does (the server refuses too). */
export const mayConnect = (user: { accessDomain?: string; permissions: readonly string[] } | undefined): boolean =>
  !!user && user.accessDomain !== 'RESIDENT' && (user.permissions.includes('MYCROFT.READ') || user.permissions.includes('ADMIN.DATA'))

export const canReadFindings = (permissions: readonly string[] | undefined): boolean => !!permissions?.includes('MYCROFT.READ')
