import type { MycroftDeliveryCount, MycroftSettingItem, WinstonOutcomeRow } from '../../../shared/api/types'

/** Framework-free rules for the administrator's console (Mycroft M8): settings, delivery, replay and Winston's outcomes. */

export type Tone = 'good' | 'watch' | 'bad' | 'info' | 'neutral'

const SOURCE_LABELS: Record<string, string> = {
  DATABASE: 'Changed here',
  CONFIGURATION: 'Server configuration',
  DEFAULT: 'Built-in default',
}

/** Where a setting's value comes from, in words. */
export const sourceLabel = (source: string): string => SOURCE_LABELS[source] ?? source

/** True when the value is the boolean "true". */
export const isOn = (value: string): boolean => value.trim().toLowerCase() === 'true'

/** A pause setting says "paused" when on; any other switch says "on" or "off". */
export function switchState(item: Pick<MycroftSettingItem, 'code' | 'value'>): { label: string; tone: Tone } {
  const on = isOn(item.value)
  if (item.code.startsWith('mycroft.pause.')) return on ? { label: 'Paused', tone: 'bad' } : { label: 'Running', tone: 'good' }
  return on ? { label: 'On', tone: 'good' } : { label: 'Off', tone: 'bad' }
}

/** The text that flips a boolean switch, and the sentence on the button that does it. */
export function flipTo(item: Pick<MycroftSettingItem, 'code' | 'value'>): { value: string; button: string } {
  const on = isOn(item.value)
  if (item.code.startsWith('mycroft.pause.')) return on ? { value: 'false', button: 'Resume' } : { value: 'true', button: 'Pause' }
  return on ? { value: 'false', button: 'Switch off' } : { value: 'true', button: 'Switch on' }
}

/** A comma-separated list of codes as an array, empty entries dropped. */
export const codesOf = (value: string): string[] => value.split(',').map((s) => s.trim()).filter(Boolean)

/** The list with one code added or removed, sorted so the stored text is stable. */
export function toggleCode(value: string, code: string): string {
  const set = new Set(codesOf(value))
  if (set.has(code)) set.delete(code)
  else set.add(code)
  return [...set].sort().join(',')
}

/** Group settings for the pages: the editable ones by group, the read-only ones apart. */
export function byGroup(items: readonly MycroftSettingItem[], group: string): MycroftSettingItem[] {
  return items.filter((i) => i.group === group)
}

const CHANNELS: Record<string, string> = { BELL: 'Bell and Alerts', BRIEFING: 'Winston briefing' }
const STATUSES: Record<string, { label: string; tone: Tone }> = {
  DELIVERED: { label: 'Delivered', tone: 'good' },
  PENDING: { label: 'Waiting', tone: 'watch' },
  FAILED: { label: 'Failed', tone: 'bad' },
  SUPPRESSED: { label: 'Held back', tone: 'neutral' },
}
export const channelLabel = (code: string): string => CHANNELS[code] ?? code
export const deliveryStatus = (code: string): { label: string; tone: Tone } => STATUSES[code] ?? { label: code, tone: 'neutral' }

/** Totals of one delivery state across channels. */
export const totalFor = (counts: readonly MycroftDeliveryCount[], status: string): number => counts.filter((c) => c.statusCode === status).reduce((n, c) => n + c.total, 0)

/** One sentence that answers "is delivery healthy?" first. */
export function deliverySentence(counts: readonly MycroftDeliveryCount[], oldestPendingAtUtc: string | null, nowMs: number): { text: string; tone: Tone } {
  const all = counts.reduce((n, c) => n + c.total, 0)
  const failed = totalFor(counts, 'FAILED')
  const pending = totalFor(counts, 'PENDING')
  if (all === 0) return { text: 'Nothing has been sent in this window.', tone: 'neutral' }
  if (failed > 0) return { text: failed === 1 ? '1 delivery failed.' : failed + ' deliveries failed.', tone: 'bad' }
  if (pending > 0) {
    const minutes = oldestPendingAtUtc ? Math.max(0, Math.round((nowMs - new Date(oldestPendingAtUtc).getTime()) / 60000)) : 0
    return { text: pending + (pending === 1 ? ' delivery is' : ' deliveries are') + ' waiting, the oldest for ' + minutes + (minutes === 1 ? ' minute.' : ' minutes.'), tone: 'watch' }
  }
  return { text: 'Every delivery in this window arrived.', tone: 'good' }
}

/** Mirrors the server's replay rule: only an event that has been through the planner can be put back. */
const REPLAYABLE = new Set(['PLANNED', 'SKIPPED', 'FAILED', 'POISON'])
export const canReplay = (processingStatus: string): boolean => REPLAYABLE.has(processingStatus)

/** Pretty-printed thresholds for a monitor version; text that is not JSON is shown as it is. */
export function prettyJson(text: string): string {
  try {
    return JSON.stringify(JSON.parse(text), null, 2)
  } catch {
    return text
  }
}

export interface OutcomeKind { kind: string; title: string; confirmed: number; dismissed: number; other: number }

/** Resolved outcomes grouped by kind: confirmed, dismissed and anything else, most used first. */
export function outcomesByKind(rows: readonly WinstonOutcomeRow[]): OutcomeKind[] {
  const map = new Map<string, OutcomeKind>()
  for (const r of rows) {
    const row = map.get(r.kindCode) ?? { kind: r.kindCode, title: r.title, confirmed: 0, dismissed: 0, other: 0 }
    if (r.outcomeCode === 'CONFIRMED') row.confirmed += r.total
    else if (r.outcomeCode === 'DISMISSED') row.dismissed += r.total
    else row.other += r.total
    map.set(r.kindCode, row)
  }
  return [...map.values()].sort((a, b) => b.confirmed + b.dismissed + b.other - (a.confirmed + a.dismissed + a.other) || a.title.localeCompare(b.title))
}
