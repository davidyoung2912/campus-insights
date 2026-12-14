/** Mycroft M0 spike (b), temporary: framework-free parts of the real-time probe. Removed in M5 when the real hub lands. */

export type ProbeTransport = 'WebSockets' | 'ServerSentEvents' | 'LongPolling'
export const PROBE_TRANSPORTS: readonly ProbeTransport[] = ['WebSockets', 'ServerSentEvents', 'LongPolling']

export interface ProbeResult {
  transport: ProbeTransport
  ok: boolean
  /** Milliseconds to start the connection (negotiate plus transport). */
  connectMs?: number
  /** Milliseconds for one call and its answer. */
  roundTripMs?: number
  /** Milliseconds from asking for a push to receiving it (the server waits 500 ms first). */
  pushMs?: number
  /** A short, fixed-vocabulary reason; never a raw server message. */
  problem?: string
}

/** The API address with `/api/v1` removed: the hub lives beside the REST routes, not under them. */
export function probeHubUrl(apiBase: string): string {
  const root = apiBase.trim().replace(/\/+$/, '').replace(/\/api\/v1$/i, '')
  return `${root}/hubs/probe`
}

export type ProbeVerdict = 'WEBSOCKETS' | 'SERVER_SENT_EVENTS' | 'LONG_POLLING' | 'NONE' | 'UNTESTED'

/** The best transport that worked, which is what SignalR will negotiate to on this host. */
export function probeVerdict(results: readonly ProbeResult[]): ProbeVerdict {
  if (results.length === 0) return 'UNTESTED'
  const worked = (t: ProbeTransport) => results.some((r) => r.transport === t && r.ok)
  if (worked('WebSockets')) return 'WEBSOCKETS'
  if (worked('ServerSentEvents')) return 'SERVER_SENT_EVENTS'
  if (worked('LongPolling')) return 'LONG_POLLING'
  return 'NONE'
}

const VERDICT_TEXT: Record<ProbeVerdict, string> = {
  WEBSOCKETS: 'WebSockets work on this host. Findings can arrive the moment they are raised.',
  SERVER_SENT_EVENTS: 'WebSockets are blocked but server-sent events work. Findings arrive at once; the server keeps a stream open for each person.',
  LONG_POLLING: 'Only long polling works on this host. Findings arrive within a second or two; the plan\'s cursor polling stays as the safety net.',
  NONE: 'No real-time transport worked. Findings will appear when the page checks for changes (the cursor poll).',
  UNTESTED: 'Not tested yet.',
}
export const verdictText = (v: ProbeVerdict): string => VERDICT_TEXT[v]

/** Reduces whatever a failed connection threw to a few fixed words, so no server text is shown. */
export function probeProblem(error: unknown): string {
  const text = error instanceof Error ? error.message.toLowerCase() : ''
  if (text.includes('timeout') || text.includes('timed out')) return 'Timed out'
  if (text.includes('401') || text.includes('403')) return 'Refused (not allowed)'
  if (text.includes('404')) return 'Not found'
  if (text.includes('websocket') || text.includes('transport')) return 'Transport not available'
  if (text.includes('cors') || text.includes('failed to fetch') || text.includes('network')) return 'Blocked or unreachable'
  return 'Failed'
}

export const formatMs = (ms: number | undefined): string => (ms === undefined ? '-' : `${Math.round(ms)} ms`)
