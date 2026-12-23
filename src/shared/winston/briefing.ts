import type { BriefingItemData } from '../api/types'

/**
 * Winston's briefing on the client (Winston everywhere, X4; snooze and mute, Phase 26 H5). The items come from the server's rules; this module only decides what to show. What a person
 * put aside is saved with their layouts under one code, per person and persona, so it follows them to another device.
 */
export const ALERTS_LAYOUT_CODE = 'ALERTS'
export const MAX_REMEMBERED = 50
export const SNOOZE_DAYS = [1, 7] as const

export interface AlertPrefs {
  /** Item codes dismissed until the situation changes: a code changes with its count or record. */
  dismissed: string[]
  /** Snooze key to the first day (yyyy-mm-dd) the item shows again. */
  snoozed: Record<string, string>
  /** Kinds not wanted at all. A critical item shows anyway. */
  muted: string[]
}

export const NO_PREFS: AlertPrefs = { dismissed: [], snoozed: {}, muted: [] }

const ISO_DAY = /^\d{4}-\d{2}-\d{2}$/
const isCode = (x: unknown): x is string => typeof x === 'string' && x.length > 0 && x.length < 120
const codes = (v: unknown): string[] => (Array.isArray(v) ? v.filter(isCode).slice(0, MAX_REMEMBERED) : [])

/** Reads a saved layout defensively: anything unexpected is as if it were not there. */
export function parseAlertPrefs(layout: unknown): AlertPrefs {
  if (!layout || typeof layout !== 'object') return NO_PREFS
  const { dismissed, snoozed, muted } = layout as Record<string, unknown>
  const days = snoozed && typeof snoozed === 'object' ? Object.entries(snoozed).filter((e): e is [string, string] => isCode(e[0]) && typeof e[1] === 'string' && ISO_DAY.test(e[1])) : []
  return { dismissed: codes(dismissed), snoozed: Object.fromEntries(days.slice(0, MAX_REMEMBERED)), muted: codes(muted) }
}

export const kindOf = (code: string): string => code.split(':')[0]!

/** A snooze lasts its days even if a count moves, so it is kept by kind; an exception is its own thing, so it is kept by record. */
const snoozeKey = (code: string): string => (kindOf(code) === 'EXCEPTION' ? code : kindOf(code))

const KIND_LABEL: Readonly<Record<string, string>> = {
  EXCEPTION: 'High exceptions', ACTIONS_OVERDUE: 'Overdue actions', ACTIONS_DUE_SOON: 'Actions due soon', MEASURES_BEHIND: 'Measures behind', PACE_BEHIND: 'Leasing pace',
  NOI_UNDER_BUDGET: 'NOI under budget', DATA_ATTENTION: 'Data health', APPROVALS_REPORTS: 'Reports to approve', APPROVALS_ACCESS: 'Access requests', GRANTS_EXPIRING: 'Access ending',
  GRANTS_REVIEW: 'Access reviews', PARTNER_OVERDUE: 'Overdue partnership obligations', PARTNER_DUE: 'Partnership obligations due', LEGAL_OVERDUE: 'Overdue legal obligations',
  LEGAL_DUE: 'Legal obligations due', MILESTONES_OVERDUE: 'Overdue milestones', GATES_WAITING: 'Stage gates to approve', WORK_ORDERS_OVERDUE: 'Overdue work orders',
  BOARD_AT_RISK: 'Amounts at risk by a date', FIELD_CHECKS_FLAGGED: 'Field checks to look at', VEHICLES_NO_SNAPSHOT: 'Vehicles with no position', FINDING: 'Mycroft findings',
}
export const kindLabel = (kind: string): string => KIND_LABEL[kind] ?? kind.charAt(0) + kind.slice(1).toLowerCase().replaceAll('_', ' ')

export const canMute = (item: Pick<BriefingItemData, 'severity'>): boolean => item.severity !== 'CRITICAL'

export function addDays(day: string, days: number): string {
  const d = new Date(`${day}T00:00:00Z`)
  d.setUTCDate(d.getUTCDate() + days)
  return d.toISOString().slice(0, 10)
}

/** `today` is the briefing's own as-of date, so a device with a wrong clock changes nothing. */
export function split(items: readonly BriefingItemData[], prefs: AlertPrefs, today: string) {
  const isHidden = (i: BriefingItemData) =>
    prefs.dismissed.includes(i.code) || (prefs.snoozed[snoozeKey(i.code)] ?? '') > today || (canMute(i) && prefs.muted.includes(kindOf(i.code)))
  return { shown: items.filter((i) => !isHidden(i)), hidden: items.filter(isHidden) }
}

export const dismiss = (p: AlertPrefs, code: string): AlertPrefs => ({ ...p, dismissed: [code, ...p.dismissed.filter((c) => c !== code)].slice(0, MAX_REMEMBERED) })

/** Snoozes that have run out are dropped as a new one is written, so the list cannot grow without limit. */
export function snooze(p: AlertPrefs, code: string, days: number, today: string): AlertPrefs {
  const live = Object.entries(p.snoozed).filter(([, until]) => until > today)
  return { ...p, snoozed: Object.fromEntries([[snoozeKey(code), addDays(today, days)], ...live.filter(([k]) => k !== snoozeKey(code))].slice(0, MAX_REMEMBERED)) }
}

export const mute = (p: AlertPrefs, kind: string): AlertPrefs => ({ ...p, muted: [kind, ...p.muted.filter((k) => k !== kind)].slice(0, MAX_REMEMBERED) })
export const unmute = (p: AlertPrefs, kind: string): AlertPrefs => ({ ...p, muted: p.muted.filter((k) => k !== kind) })

/** Brings one item back from a dismissal or a snooze. A muted kind is turned back on separately. */
export const restore = (p: AlertPrefs, code: string): AlertPrefs => ({
  ...p,
  dismissed: p.dismissed.filter((c) => c !== code),
  snoozed: Object.fromEntries(Object.entries(p.snoozed).filter(([k]) => k !== snoozeKey(code))),
})

const SEVERITY_LABEL: Record<BriefingItemData['severity'], string> = { CRITICAL: 'Critical', HIGH: 'High', MEDIUM: 'Soon' }
export const severityLabel = (s: BriefingItemData['severity']): string => SEVERITY_LABEL[s]
export const severityTone = (s: BriefingItemData['severity']): 'bad' | 'watch' | 'info' => (s === 'CRITICAL' ? 'bad' : s === 'HIGH' ? 'watch' : 'info')

/** The server's sentence starts with the severity ("High: …"), which the badge beside it already says. */
export function itemText(item: Pick<BriefingItemData, 'severity' | 'text'>): string {
  const prefix = `${severityLabel(item.severity)}: `
  return item.text.startsWith(prefix) ? item.text.slice(prefix.length) : item.text
}

/** Starting value, untuned: how many items Home shows before "Show all", so the figures stay near the top. */
export const HOME_BRIEFING_ITEMS = 3

/** The sentence a screen reader hears when the briefing loads: how many items need the person, or that none do. */
export const summaryLine = (shownCount: number): string => (shownCount === 0 ? 'Nothing needs you right now.' : shownCount === 1 ? 'One thing needs you.' : `${shownCount} things need you.`)

/** An in-app route only: one slash, then path characters and an optional query. Anything else is shown as text and never linked. */
export const safeBriefingRoute = (route: string | undefined): string | null => (route && /^\/(?!\/)[\w\-/]*(\?[\w=&-]*)?(#sect-[a-z0-9-]+)?$/.test(route) ? route : null)

/** The daily digest (X4): the first time the briefing loads on a device each day it is summarised once, in the page. The date shown last is kept on the device only. */
export const DIGEST_KEY = 'winston.briefing.digest'

export const parseDigestDay = (raw: string | null): string | null => (raw && ISO_DAY.test(raw) ? raw : null)

/** Show the digest when it has not been shown today and there is something to say. A quiet day needs no digest. */
export const shouldShowDigest = (lastShown: string | null, today: string, shownCount: number): boolean => shownCount > 0 && lastShown !== today

/** One sentence: how many things need the person and the most severe one, by its own text. */
export function digestLine(shown: readonly BriefingItemData[]): string {
  if (shown.length === 0) return summaryLine(0)
  const rank = (s: BriefingItemData['severity']): number => (s === 'CRITICAL' ? 0 : s === 'HIGH' ? 1 : 2)
  const first = [...shown].sort((a, b) => rank(a.severity) - rank(b.severity))[0]!
  return `Today’s digest: ${summaryLine(shown.length)} Most urgent: ${itemText(first)}`
}
