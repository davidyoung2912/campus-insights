import type { ConnectNoticeShownData, ConnectRelayShownData } from '../api/types'

/**
 * Campus Connect links and relayed emergency notices (CON5): framework-free words and checks. Whether a link or a notice is shown, how fresh a relay is and who may approve are the
 * server's decisions (ConnectRelayRules.cs); this only says the result plainly and keeps the staff forms' own checks in step with the server's so a mistake is caught before it is sent.
 */

export const LINK_TITLE_MAX = 80
export const URL_MAX = 300
export const NOTE_MAX = 200

export const LINK_KINDS = [{ value: 'RESOURCE', label: 'Resource' }, { value: 'CALENDAR', label: 'Calendar' }] as const
export const NOTICE_CATEGORIES = [
  { value: 'CLOSURE', label: 'Closure' }, { value: 'WEATHER', label: 'Severe weather' }, { value: 'SAFETY', label: 'Safety alert' }, { value: 'OUTAGE', label: 'Utility outage' },
] as const
export const NOTICE_SOURCES = [
  { value: 'UNIVERSITY_ALERT', label: "The university's alert system" }, { value: 'CITY_ALERT', label: "The city's emergency service" }, { value: 'PROPERTY_OPS', label: 'Property operations' },
] as const

export function linkTitleProblem(title: string): string | null {
  const t = title.trim()
  if (!t) return 'Give it a title.'
  return t.length > LINK_TITLE_MAX ? `The title can be at most ${LINK_TITLE_MAX} characters.` : null
}

/** A plain https address of a named site: no spaces, no sign-in details, no other port, no raw IP address. This is a check of shape; a second person's approval checks the page. */
export function urlProblem(raw: string): string | null {
  const t = raw.trim()
  if (!t) return 'Give the address of the page.'
  if (t.length > URL_MAX) return `The address can be at most ${URL_MAX} characters.`
  if (/\s/.test(t)) return 'An address has no spaces.'
  let u: URL
  try { u = new URL(t) } catch { return 'That is not a full web address.' }
  if (u.protocol !== 'https:') return 'Only secure (https) addresses are allowed.'
  if (u.username || u.password) return 'An address cannot carry a sign-in name or password.'
  if (u.port) return 'An address cannot name another port.'
  if (!u.hostname.includes('.') || /^[\d.]+$/.test(u.hostname) || u.hostname.includes(':')) return 'Use the name of a site, not an IP address.'
  return null
}

/** The source's own short wording: required, at most 200 characters, with no email address or link. */
export function relayNoteProblem(note: string): string | null {
  const t = note.trim()
  if (!t) return "Give the source's own short wording."
  if (t.length > NOTE_MAX) return `The note can be at most ${NOTE_MAX} characters.`
  return /@|:\/\/|www\./i.test(t) ? 'Leave out email addresses and links.' : null
}

/** A local date-time field's value ("2026-12-14T09:30") as the ISO instant the server takes, or null when empty or not a date. */
export function toIsoInstant(local: string): string | null {
  if (!local) return null
  const d = new Date(local)
  return Number.isNaN(d.getTime()) ? null : d.toISOString()
}

export function formatWhen(iso: string): string {
  const d = new Date(iso)
  return Number.isNaN(d.getTime()) ? '' : d.toLocaleString('en-US', { dateStyle: 'medium', timeStyle: 'short' })
}

export const freshnessTone = (f: ConnectNoticeShownData['freshness']): 'watch' | 'neutral' => (f === 'CURRENT' ? 'watch' : 'neutral')

/** One plain sentence of where a notice came from and when. */
export const noticeProvenance = (n: Pick<ConnectNoticeShownData, 'source' | 'issuedAtUtc' | 'relayedAtUtc'>): string =>
  `From ${n.source.charAt(0).toLowerCase()}${n.source.slice(1)}. Issued ${formatWhen(n.issuedAtUtc)}. Passed on ${formatWhen(n.relayedAtUtc)}.`

/** The line at the head of the shared section. Empty lists mean nothing is shared, which is said plainly rather than shown as an error. */
export function relaySummary(d: Pick<ConnectRelayShownData, 'notices' | 'links'>): string {
  const n = d.notices.length
  const l = d.links.length
  if (n === 0 && l === 0) return 'Nothing is shared from your university for this property right now.'
  const parts: string[] = []
  if (n > 0) parts.push(`${n} emergency ${n === 1 ? 'notice' : 'notices'}`)
  if (l > 0) parts.push(`${l} ${l === 1 ? 'link' : 'links'}`)
  return parts.join(' and ') + '.'
}
