/**
 * How Campus Living words and groups touchpoints. Framework-free, so it runs in node tests. The rules (what a resident may do now, what needs them, the dates) all come from the
 * server; this module only gives them resident-friendly words and works out the phrase for a due date from a day count the server sent.
 */
import { longDate } from './livingNav'

export const KIND_LABELS: Readonly<Record<string, string>> = {
  NOTICE: 'Notice',
  STATUS_UPDATE: 'Update',
  REQUEST: 'Request',
  ACKNOWLEDGEMENT: 'To confirm',
  PULSE: 'Quick question',
}

export const STATUS_LABELS: Readonly<Record<string, string>> = {
  CREATED: 'New',
  DELIVERED: 'New',
  SEEN: 'Opened',
  ACTIONED: 'Done',
  ACKNOWLEDGED: 'Confirmed',
  DISPUTED: 'Disputed, with the building',
  DECLINED: 'Declined',
  ANSWERED: 'Answered',
  SKIPPED: 'Skipped',
  CLOSED: 'Dismissed',
  EXPIRED: 'Closed without an answer',
  WITHDRAWN: 'Withdrawn by the building',
}

export const CATEGORY_LABELS: Readonly<Record<string, string>> = {
  URGENT: 'Urgent',
  SERVICE: 'Service',
  ACTION: 'Things to do',
  COMMUNITY: 'Community',
  PROMOTION: 'Offers',
}

export const CHANNEL_LABELS: Readonly<Record<string, string>> = { IN_APP: 'In the app', PUSH: 'Push', SMS: 'Text message', EMAIL: 'Email' }

export const OUTCOME_LABELS: Readonly<Record<string, string>> = {
  SENT: 'Would be sent',
  HELD_QUIET_HOURS: 'Held until quiet hours end',
  MUTED: 'Off',
  CAPPED: 'Over the weekly limit',
}

export const ACTION_LABELS: Readonly<Record<string, string>> = {
  SEE: 'Open',
  ACKNOWLEDGE: 'Confirm',
  DISPUTE: 'Dispute',
  COMPLETE: 'Mark as done',
  DECLINE: 'I cannot do this',
  EXTEND: 'Ask for more time',
  ANSWER: 'Answer',
  SKIP: 'Skip',
  DISMISS: 'Dismiss',
}

/** What each event in a timeline says happened. */
export const EVENT_LABELS: Readonly<Record<string, string>> = {
  CREATED: 'Created',
  DELIVERED: 'Delivered to you',
  SEEN: 'You opened it',
  ACTIONED: 'You marked it done',
  ACKNOWLEDGED: 'You confirmed it',
  DISPUTED: 'You disputed it',
  DECLINED: 'You said you cannot',
  EXTENSION_REQUESTED: 'You asked for more time',
  ANSWERED: 'You answered',
  SKIPPED: 'You skipped it',
  DISMISSED: 'You dismissed it',
  EXPIRED: 'Closed with no answer',
  WITHDRAWN: 'Withdrawn by the building',
}

export type Tone = 'good' | 'watch' | 'bad' | 'info' | 'neutral'

/** The badge colour for a status: waiting on you is info, finished well is good, needs attention is watch, a problem is bad. */
export function statusTone(status: string): Tone {
  switch (status) {
    case 'CREATED':
    case 'DELIVERED':
    case 'SEEN':
      return 'info'
    case 'ACTIONED':
    case 'ACKNOWLEDGED':
    case 'ANSWERED':
      return 'good'
    case 'DISPUTED':
    case 'DECLINED':
      return 'watch'
    case 'EXPIRED':
    case 'WITHDRAWN':
      return 'bad'
    default:
      return 'neutral'
  }
}

/** "Due today", "Due tomorrow", "Due in 5 days", "1 day overdue" or "3 days overdue". Null when there is no due date. */
export function duePhrase(daysToDue: number | null | undefined): string | null {
  if (daysToDue === null || daysToDue === undefined) return null
  if (daysToDue === 0) return 'Due today'
  if (daysToDue === 1) return 'Due tomorrow'
  if (daysToDue > 1) return `Due in ${daysToDue} days`
  return daysToDue === -1 ? '1 day overdue' : `${-daysToDue} days overdue`
}

/** True when something is still waiting on the resident and its date has gone by. */
export const isOverdue = (item: { needsYou: boolean; daysToDue?: number | null }): boolean => item.needsYou && item.daysToDue !== null && item.daysToDue !== undefined && item.daysToDue < 0

export type UpdatesView = 'needs-you' | 'all' | 'done'

export const VIEWS: readonly { value: UpdatesView; label: string }[] = [
  { value: 'needs-you', label: 'Needs you' },
  { value: 'all', label: 'All' },
  { value: 'done', label: 'Done' },
]

export const KINDS: readonly { value: string; label: string }[] = [
  { value: '', label: 'Everything' },
  { value: 'REQUEST', label: 'Requests' },
  { value: 'ACKNOWLEDGEMENT', label: 'To confirm' },
  { value: 'PULSE', label: 'Questions' },
  { value: 'STATUS_UPDATE', label: 'Updates' },
  { value: 'NOTICE', label: 'Notices' },
]

/** A view or kind from the address, or the default when it is not one we offer. */
export const viewOf = (raw: string | null): UpdatesView => (VIEWS.some((v) => v.value === raw) ? (raw as UpdatesView) : 'needs-you')
export const kindOf = (raw: string | null): string => (KINDS.some((k) => k.value === raw) ? (raw as string) : '')

/** The count on the bell: nothing at zero, the number to 9, then "9+". */
export const countBadge = (n: number): string => (n <= 0 ? '' : n > 9 ? '9+' : String(n))

/** What a screen reader hears for the bell. */
export function bellLabel(unseen: number, needsYou: number): string {
  if (unseen <= 0 && needsYou <= 0) return 'Updates'
  const parts: string[] = []
  if (unseen > 0) parts.push(`${unseen} unopened`)
  if (needsYou > 0) parts.push(`${needsYou} ${needsYou === 1 ? 'needs' : 'need'} you`)
  return `Updates: ${parts.join(', ')}`
}

export const REASON_MIN = 3
export const REASON_MAX = 500

/** Why a reason cannot be sent yet, or null. The server checks the same limits. */
export function reasonProblem(text: string): string | null {
  const t = text.trim()
  if (t.length < REASON_MIN) return `Say a little more (at least ${REASON_MIN} characters).`
  if (t.length > REASON_MAX) return `Please keep it to ${REASON_MAX} characters or fewer.`
  return null
}

export const RATINGS: readonly { value: number; label: string }[] = [
  { value: 1, label: 'Poor' },
  { value: 2, label: 'Fair' },
  { value: 3, label: 'Okay' },
  { value: 4, label: 'Good' },
  { value: 5, label: 'Great' },
]

/** Minutes after midnight as "07:00". */
export const minutesToTime = (m: number): string => `${String(Math.floor(m / 60)).padStart(2, '0')}:${String(m % 60).padStart(2, '0')}`

/** "07:00" as minutes after midnight, or null when it is not a time. */
export function timeToMinutes(t: string): number | null {
  const m = /^(\d{1,2}):(\d{2})$/.exec(t)
  if (!m) return null
  const h = Number(m[1])
  const min = Number(m[2])
  return h < 24 && min < 60 ? h * 60 + min : null
}

export const hourLabel = (hour: number): string => minutesToTime(hour * 60)

/** The one sentence under a list: how many wait on the resident. */
export function waitingLine(needsYou: number): string {
  if (needsYou === 0) return 'Nothing needs you right now.'
  return needsYou === 1 ? '1 thing needs you.' : `${needsYou} things need you.`
}

/** What the page says after an answer is recorded (read aloud by a screen reader). */
export const RESULT_LINES: Readonly<Record<string, string>> = {
  ACKNOWLEDGE: 'Thank you. You confirmed this, and the exact wording you saw is kept with your answer.',
  DISPUTE: 'Thank you. Your dispute is recorded and this stays open until the building replies.',
  COMPLETE: 'Marked as done.',
  DECLINE: 'Recorded. The building will see that you cannot do this.',
  EXTEND: 'You have 7 more days. You can ask for more time once.',
  ANSWER: 'Thank you for your answer.',
  SKIP: 'Skipped.',
  DISMISS: 'Dismissed.',
}

/** A whole-day phrase for how much longer an extension gives, kept with the server's rule (7 days, once). */
export const EXTENSION_NOTE = 'Gives you 7 more days. You can ask once.'

/** Who sent a notice and how long it matters, from what the server sent. */
export function noticeContext(i: { issuer?: string | null; relevantUntil?: string | null; pastRelevance: boolean }): string {
  const until = i.relevantUntil ? `${i.pastRelevance ? 'Was relevant until' : 'Relevant until'} ${longDate(i.relevantUntil)}` : null
  return [i.issuer ? `From ${i.issuer}` : null, until].filter(Boolean).join(' · ')
}
