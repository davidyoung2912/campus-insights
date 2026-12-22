import type { FamilyShareData, FamilyShareTopicData } from '../../../shared/api/types'
import { longDate } from './livingNav'

/** The wording and checks of the resident's "Family access" page (FAM6). The server decides; these only stop an obviously incomplete form. Framework-free. */

export type ShareRole = 'SUPPORTER' | 'DELEGATE'

export const ROLE_CHOICES: readonly { code: ShareRole; label: string; text: string }[] = [
  { code: 'SUPPORTER', label: 'Family supporter', text: 'Sees only what you tick below.' },
  { code: 'DELEGATE', label: 'Move-in delegate', text: 'Helps with arrival, for a short time.' },
]

export const PURPOSE_MIN = 5
export const PURPOSE_MAX = 200

export const topicsFor = (topics: readonly FamilyShareTopicData[], role: string) => topics.filter((t) => t.roles.includes(role))

export function sharedLine(share: Pick<FamilyShareData, 'topics'>, topics: readonly FamilyShareTopicData[]): string {
  const names = topics.filter((t) => share.topics.includes(t.code)).map((t) => t.label.toLowerCase())
  return names.length === 0 ? 'Nothing private is shared.' : `Shares ${names.join(', ')}.`
}

export function endsLine(share: Pick<FamilyShareData, 'lastDay' | 'endsAtMoveIn'>, moveInDate: string): string {
  if (share.endsAtMoveIn) return `Ends after move-in day, ${longDate(moveInDate)}.`
  return share.lastDay ? `Last day ${longDate(share.lastDay)}.` : 'No end date: it lasts until you stop it.'
}

export const STATUS_LABELS: Readonly<Record<string, string>> = { ACTIVE: 'Active', PENDING: 'Invited', EXPIRED: 'Expired', ENDED: 'Stopped' }

export const taskStatusText = (t: { status: string; acknowledged: boolean }) => (t.status === 'DONE' ? 'done' : t.acknowledged ? 'seen, not done yet' : 'not seen yet')

export const isOpen = (share: Pick<FamilyShareData, 'status'>) => share.status === 'ACTIVE' || share.status === 'PENDING'

export interface ShareDraft {
  email: string
  purpose: string
  lastDay: string
  endsAtMoveIn: boolean
}

/** The problems to show by field; `needsEmail` is false when changing an access that already exists. */
export function draftProblems(d: ShareDraft, needsEmail: boolean): Partial<Record<'email' | 'purpose' | 'lastDay', string>> {
  const out: Partial<Record<'email' | 'purpose' | 'lastDay', string>> = {}
  if (needsEmail && !/^[^\s@]+@[^\s@]+\.[^\s@]+$/.test(d.email.trim())) out.email = 'Enter their email address.'
  const n = d.purpose.trim().length
  if (n < PURPOSE_MIN || n > PURPOSE_MAX) out.purpose = `Say why, in ${PURPOSE_MIN} to ${PURPOSE_MAX} characters.`
  if (!d.endsAtMoveIn && !d.lastDay) out.lastDay = 'Choose the last day of their access.'
  return out
}

/** The latest day that may be chosen, as YYYY-MM-DD. Worked in UTC so the device's time zone cannot move it. */
export function latestDay(today: string, maxDays: number): string {
  const d = new Date(`${today}T00:00:00Z`)
  d.setUTCDate(d.getUTCDate() + maxDays)
  return d.toISOString().slice(0, 10)
}
