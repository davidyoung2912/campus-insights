import type { FunnelMeasureData, FunnelScorecardData, LeasingFunnelWorkData } from '../shared/api/types'

/**
 * The words for the Campus Leasing funnel (LSG6). The numbers, the ratios of sums and UNAVAILABLE come from the server (Metrics/LeasingFunnel.cs); this only says them plainly. A measure with
 * nothing to divide shows "No data", never 0, and nothing here calls a figure good or bad.
 */

export const measureValue = (m: Pick<FunnelMeasureData, 'value' | 'status'>): string => (m.status !== 'AVAILABLE' || m.value === null ? 'No data' : `${m.value}%`)

/** The counts behind a figure, for a reader who wants to check it. */
export const measureCounts = (m: Pick<FunnelMeasureData, 'numerator' | 'denominator'>): string =>
  m.denominator === 0 ? 'Nothing to measure yet.' : `${m.numerator} of ${m.denominator}.`

export const scorecardHeading = (c: Pick<FunnelScorecardData, 'name' | 'leads'>): string => `${c.name} (${c.leads} ${c.leads === 1 ? 'lead' : 'leads'})`

export const smallSampleNote = 'Few leads so far, so these figures are shown but not compared.'

export function funnelSummary(d: { overall: Pick<FunnelScorecardData, 'leads'>; windowDays: number; responseHours: number }): string {
  if (d.overall.leads === 0) return `No leads were made in the last ${d.windowDays} days.`
  return `${d.overall.leads} ${d.overall.leads === 1 ? 'lead' : 'leads'} in the last ${d.windowDays} days. A lead counts as answered in time when a person marks it contacted within ${d.responseHours} hours.`
}

export const followUpLabel = (code: string): string => (code === 'EMAIL' ? 'Email' : code === 'PHONE' ? 'Phone' : 'No follow-up')

/** One sentence for the top of the waiting list. */
export function workSummary(w: Pick<LeasingFunnelWorkData, 'leadsWaiting' | 'toursWaiting'> & { questionsWaiting?: number }): string {
  const l = w.leadsWaiting
  const t = w.toursWaiting
  const q = w.questionsWaiting ?? 0
  if (l === 0 && t === 0 && q === 0) return 'Nothing is waiting: every lead is marked contacted, every question is answered and every past tour has an outcome.'
  const parts = [] as string[]
  if (l > 0) parts.push(`${l} new ${l === 1 ? 'lead' : 'leads'} to answer`)
  if (q > 0) parts.push(`${q} ${q === 1 ? 'question' : 'questions'} to answer`)
  if (t > 0) parts.push(`${t} ${t === 1 ? 'tour' : 'tours'} with no outcome`)
  return `${parts.length > 1 ? `${parts.slice(0, -1).join(', ')} and ${parts[parts.length - 1]}` : parts[0]}.`
}

export const moreWaitingNote = (shown: number, total: number): string | null => (total > shown ? `Showing the oldest ${shown} of ${total}.` : null)

/** "14 Dec" style short date from an ISO date or date-time. Only the date part is read, so the person's time zone never moves it. */
export function shortDate(iso: string): string {
  const [y, m, day] = iso.slice(0, 10).split('-').map(Number)
  return new Date(y ?? 2000, (m ?? 1) - 1, day ?? 1).toLocaleDateString('en-US', { month: 'short', day: 'numeric' })
}
