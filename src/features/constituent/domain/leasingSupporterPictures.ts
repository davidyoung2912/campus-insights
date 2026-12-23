import type { SupporterHome, SupportProperty } from '../../../shared/api/types'
import type { PartyInvitationPreview, CostEstimate } from '../../../shared/api/types'
import type { Mark, MarkState, PictureData } from '../../../shared/visual/logic/model'
import { dayText } from '../../../shared/visual/logic/model'
import { GUARANTOR_STEPS, usd } from './leasingSupport'

/**
 * The family supporter's pages, the invitation and the campaign landing page as pictures (docs/visual-pages-plan.md, VP7). Only what the student chose to share is drawn,
 * and nothing is added up.
 */

export const sharedPlaceRowId = (shareId: string, propertyId: string) => `ls-shared-${shareId}-${propertyId}`
export const costRowId = (n: number) => `ls-cost-${n}`
export const callbackRowId = (id: string) => `ls-callback-${id}`
export const noticeRowId = (n: number) => `ls-notice-${n}`

const dayOf = (utc: string) => utc.slice(0, 10)
type Share = SupporterHome['shares'][number]

export function sharedTourPicture(shares: readonly Share[]): PictureData {
  return {
    kind: 'calendar', title: 'Shared tour dates',
    marks: shares.flatMap((s): Mark[] => (s.tour ? [{ id: s.id, label: s.tour.propertyName, date: s.tour.date, time: s.tour.timeLabel, state: 'next', stateText: `Shared by ${s.sharedBy}`, row: `st-${s.id}` }] : [])),
  }
}

export function sharedBarsPicture(shares: readonly Share[]): PictureData {
  return {
    kind: 'bars', title: 'Rent from, per bed a month',
    marks: shares.flatMap((s) => s.places.map((p): Mark => ({
      id: `${s.id}-${p.propertyId}`, label: p.propertyName, value: p.fromMonthlyRate, valueText: p.fromMonthlyRate === null ? 'Price on request' : usd(p.fromMonthlyRate), hidden: p.fromMonthlyRate === null,
      state: 'neutral', row: sharedPlaceRowId(s.id, p.propertyId), detail: [`Shared by ${s.sharedBy}`],
    }))),
  }
}

/** One tile for each person coming with the supporter, as the supporter saved it. */
export function partyTilesPicture(shares: readonly Share[]): PictureData {
  return {
    kind: 'tiles', title: 'Who is coming with you',
    marks: shares.flatMap((s) => Array.from({ length: s.tour && s.party ? s.party.attendees : 0 }, (_, i): Mark => ({
      id: `${s.id}-${i}`, label: i === 0 ? 'You' : `Person ${i + 1}`, group: `${s.tour!.propertyName}, ${s.tour!.dayLabel}`, state: 'done', stateText: 'Coming', row: `sp-${s.id}`,
    }))),
  }
}

/** The day each share ends. A share's response carries no start, so this is a calendar and not a span. */
export function shareEndsPicture(shares: readonly Share[], row: (id: string) => string): PictureData {
  return {
    kind: 'calendar', title: 'When shares end',
    marks: shares.map((s): Mark => ({ id: s.id, label: `${s.sharedBy}'s share ends`, date: dayOf(s.expiresAtUtc), state: 'next', stateText: s.scope.join(', '), row: row(s.id) })),
  }
}

export function scopeTilesPicture(shares: readonly Share[]): PictureData {
  return {
    kind: 'tiles', title: 'What is shared, and until when',
    marks: shares.flatMap((s) => s.scope.map((what, i): Mark => ({
      id: `${s.id}-${i}`, label: what, group: `From ${s.sharedBy}`, state: 'current', stateText: `Ends ${dayText(dayOf(s.expiresAtUtc))}`, row: `sv-${s.id}`,
    }))),
  }
}

/** The estimate's lines, each sized by the server's amount. The total stays the server's, in the heading below. */
export function costSplitPicture(e: CostEstimate): PictureData {
  return {
    kind: 'split', title: 'The estimate, line by line',
    marks: e.lines.map((l, i): Mark => ({ id: String(i), label: l.label, value: l.amount, valueText: usd(l.amount), state: 'neutral', row: costRowId(i), detail: [l.basis] })),
  }
}

const flow = (title: string, labels: readonly string[]): PictureData => ({ kind: 'flow', title, marks: labels.map((label, i) => ({ id: String(i), label })) })

export const GUARANTOR_FLOW: PictureData = flow('The guarantor steps', GUARANTOR_STEPS.map((s) => s.title))

export const moveInFlowPicture = (g: SupportProperty['moveIn']): PictureData => flow('Move-in day in order', g ? ['Arrive', 'Park', 'Unload', 'Find what is nearby'] : [])

export function callbackTimelinePicture(callbacks: SupporterHome['callbacks']): PictureData {
  return {
    kind: 'timeline', title: 'Your callback requests',
    marks: callbacks.map((c): Mark => ({ id: c.id, label: `${c.topicLabel}, ${c.propertyName}`, date: dayOf(c.createdAtUtc), state: 'done', stateText: 'Asked', row: callbackRowId(c.id) })),
  }
}

export function supportNoticePicture(d: SupporterHome): PictureData {
  return {
    kind: 'timeline', title: 'Notices and choices',
    marks: [
      ...d.notices.map((n, i): Mark => ({ id: `notice-${i}`, label: n.text, date: n.date, state: 'done', stateText: 'Notice', row: noticeRowId(i) })),
      ...d.preferences.history.map((h): Mark => ({ id: h.changedAtUtc, label: 'You changed your choices', date: dayOf(h.changedAtUtc), state: 'neutral', stateText: 'Choice saved' })),
    ],
  }
}

export function handoverStepsPicture(shares: readonly Share[]): PictureData {
  return {
    kind: 'steps', title: 'Hand-off to Campus Family',
    marks: shares.flatMap((s): Mark[] => {
      const at = s.family.status === 'READY' ? 2 : s.family.status === 'CONFIRMED_WAITING' ? 1 : 0
      return ['Shared with you', 'Confirmed as family', 'Ready for Campus Family'].map((label, i): Mark => {
        const state: MarkState = i <= at ? 'done' : i === at + 1 ? 'current' : 'later'
        return { id: `${s.id}-${i}`, label, group: s.sharedBy, row: `sh-${s.id}`, state, stateText: state === 'done' ? 'Done' : state === 'current' ? s.family.statusLabel : '' }
      })
    }),
  }
}

// ---- Open pages ---------------------------------------------------------------------------------------------

export function inviteSpanPicture(inv: Pick<PartyInvitationPreview, 'status' | 'expiresAtUtc' | 'kindLabel'>): PictureData {
  return {
    kind: 'calendar', title: 'The invitation ends',
    marks: inv.status === 'PENDING' ? [{ id: 'ends', label: `${inv.kindLabel} invitation ends`, date: dayOf(inv.expiresAtUtc), state: 'next', stateText: 'Open until then' }] : [],
  }
}

export function inviteTilesPicture(inv: Pick<PartyInvitationPreview, 'willSee' | 'willNotSee'>): PictureData {
  const tile = (group: string, state: MarkState, stateText: string) => (label: string, i: number): Mark => ({ id: `${group}-${i}`, label, group, state, stateText })
  return { kind: 'tiles', title: 'What you will and will not see', marks: [...inv.willSee.map(tile('You will see', 'good', 'Shown')), ...inv.willNotSee.map(tile('Stays private', 'neutral', 'Private'))] }
}

export const amenityTilesPicture = (amenities: readonly { code: string; label: string }[]): PictureData => ({
  kind: 'tiles', title: 'What is here', marks: amenities.map((a) => ({ id: a.code, label: a.label, state: 'neutral' as const })),
})
