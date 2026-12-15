import type { BillPersonData, BillTransferData, BoardPostData, EventData, PackingItemData } from '../../../shared/api/types'
import { money } from './daily'
import { longDate } from './livingNav'
import { clock } from './moveIn'

/**
 * Framework-free helpers for community life (Campus Living CL10b): events, announcements, the board, clubs, the packing list and bill split. The server decides what is shown, who may do what
 * and every figure; these only turn its answers into words and mirror its text limits so a form can say what is wrong before it is sent. The server repeats every check.
 */

export const POST_TITLE_MAX = 60
export const POST_BODY_MAX = 200
export const DIET_MAX = 4

type Tone = 'good' | 'watch' | 'neutral' | 'info' | 'bad'

export const EVENT_STATUS_LABELS: Readonly<Record<string, string>> = { OPEN: 'Open', FULL: 'Full', GOING: "You're going", PAST: 'Over' }
export const EVENT_STATUS_TONES: Readonly<Record<string, Tone>> = { OPEN: 'info', FULL: 'neutral', GOING: 'good', PAST: 'neutral' }
export const POST_STATE_TONES: Readonly<Record<string, Tone>> = { PENDING: 'watch', PUBLISHED: 'good', HELD: 'watch', RESOLVED: 'neutral' }

/** Places left in words. Absent means there is no limit. */
export function spotsText(spotsLeft: number | null | undefined): string {
  if (spotsLeft == null) return 'No limit on places'
  if (spotsLeft === 0) return 'No places left'
  return spotsLeft === 1 ? '1 place left' : `${spotsLeft} places left`
}

export function eventWhen(e: Pick<EventData, 'date' | 'startMinute' | 'endMinute'>): string {
  return `${longDate(e.date)}, ${clock(e.startMinute)} to ${clock(e.endMinute)}`
}

/** Events grouped by day, in the order the server sent them. */
export function groupByDate<T extends { date: string }>(items: readonly T[]): { date: string; items: T[] }[] {
  const groups: { date: string; items: T[] }[] = []
  for (const item of items) {
    const last = groups[groups.length - 1]
    if (last && last.date === item.date) last.items.push(item)
    else groups.push({ date: item.date, items: [item] })
  }
  return groups
}

/** Adds or removes a dietary need, never holding more than the limit. */
export function toggleDiet(current: readonly string[], code: string, max = DIET_MAX): string[] {
  if (current.includes(code)) return current.filter((c) => c !== code)
  return current.length >= max ? [...current] : [...current, code]
}

/** The labels of the codes a list names, in the list's order. Unknown codes are dropped. */
export function labelsOf(codes: readonly string[], options: readonly { code: string; label: string }[]): string[] {
  return codes.map((c) => options.find((o) => o.code === c)?.label).filter((l): l is string => !!l)
}

/** Mirrors the server: plain words, no web or email address and no phone number. */
export function postProblem(title: string, body: string): { field: 'title' | 'body'; message: string } | null {
  const t = title.trim(), b = body.trim()
  if (t.length < 3) return { field: 'title', message: 'Give your post a title of at least 3 characters.' }
  if (t.length > POST_TITLE_MAX) return { field: 'title', message: `Keep the title to ${POST_TITLE_MAX} characters.` }
  if (b.length < 5) return { field: 'body', message: 'Say a little more, at least 5 characters.' }
  if (b.length > POST_BODY_MAX) return { field: 'body', message: `Keep it to ${POST_BODY_MAX} characters.` }
  if (/[@]/.test(t + b) || /http|www\./i.test(t + b) || longestDigitRun(b) >= 7) return { field: 'body', message: 'Use plain words: no web or email addresses and no phone numbers.' }
  return null
}

/** The most digits in one run, where spaces, dashes and brackets do not break the run (so a phone number counts whole). */
export function longestDigitRun(text: string): number {
  let best = 0, run = 0
  for (const ch of text) {
    if (/\d/.test(ch)) run += 1
    else if (run > 0 && /[ ()-]/.test(ch)) continue
    else run = 0
    best = Math.max(best, run)
  }
  return best
}

/** Which board filter shows a post. Lost and found go together. */
export type BoardFilter = 'ALL' | 'LOSTFOUND' | 'SWAP' | 'ASK' | 'FREE'
export const BOARD_FILTERS: readonly { code: BoardFilter; label: string }[] = [
  { code: 'ALL', label: 'Everything' }, { code: 'LOSTFOUND', label: 'Lost and found' }, { code: 'SWAP', label: 'Swap' }, { code: 'ASK', label: 'Ask a neighbour' }, { code: 'FREE', label: 'Free' },
]
export function filterPosts(items: readonly BoardPostData[], filter: BoardFilter): BoardPostData[] {
  if (filter === 'ALL') return [...items]
  if (filter === 'LOSTFOUND') return items.filter((p) => p.category === 'LOST' || p.category === 'FOUND')
  return items.filter((p) => p.category === filter)
}

export function membersText(n: number): string {
  return n === 1 ? '1 member' : `${n} members`
}

/** The packing list by group, groups in first-seen order. */
export function groupPacking(items: readonly PackingItemData[]): { group: string; items: PackingItemData[] }[] {
  const groups: { group: string; items: PackingItemData[] }[] = []
  for (const item of items) {
    const g = groups.find((x) => x.group === item.group)
    if (g) g.items.push(item)
    else groups.push({ group: item.group, items: [item] })
  }
  return groups
}

/** Parses a typed amount in dollars and cents. Null when it is not a plain positive figure with at most two decimals. */
export function parseAmount(text: string): number | null {
  const t = text.trim().replace(/^\$/, '')
  if (!/^\d{1,5}(\.\d{1,2})?$/.test(t)) return null
  const n = Number(t)
  return n > 0 ? n : null
}

export function amountProblem(text: string, max: number): string | null {
  if (!text.trim()) return 'Enter the amount you paid.'
  const n = parseAmount(text)
  if (n === null) return 'Enter an amount above zero in dollars and cents, for example 42.50.'
  if (n > max) return `Keep a single bill to ${money(max)} or less.`
  return null
}

/** One sentence about a person's balance. Only the server's figures. */
export function netLine(p: Pick<BillPersonData, 'name' | 'isMe' | 'net'>): string {
  const n = Math.round(p.net * 100) / 100
  if (n === 0) return p.isMe ? 'You are all square.' : `${p.name} is all square.`
  if (n > 0) return p.isMe ? `You are owed ${money(n)}.` : `${p.name} is owed ${money(n)}.`
  return p.isMe ? `You owe ${money(-n)}.` : `${p.name} owes ${money(-n)}.`
}

/** "You pay Ines $20.00" or "Ines pays you $20.00". */
export function transferLine(t: BillTransferData): string {
  return `${t.fromMe ? 'You pay' : `${t.from} pays`} ${t.toMe ? 'you' : t.to} ${money(t.amount)}`
}
