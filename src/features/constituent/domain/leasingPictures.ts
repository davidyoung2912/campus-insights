import type {
  LeasingPropertyDetail, ProspectData, ProspectShareList, PublicPropertySummary, SelfGuidedData, TourBookingData, TourOffer,
} from '../../../shared/api/types'
import type { Mark, MarkState, PictureData } from '../../../shared/visual/logic/model'
import { bedroomLabel, openBedsText, rateText } from './leasingBrowse'
import { usd } from './leasingSupport'

/**
 * Campus Leasing's visitor and prospect pages as pictures (docs/visual-pages-plan.md, VP7). Every rent, count, date and word is the server's or the page's fixed guidance;
 * a rent that is not published is hatched, never zero.
 */

export const placeRowId = (id: string) => `ls-place-${id}`
export const planRowId = (code: string) => `ls-plan-${code}`
export const compareRowId = (propertyId: string, code: string) => `ls-cmp-${propertyId}-${code}`
export const bookedRowId = (reference: string) => `ls-booked-${reference}`
export const savedRowId = (propertyId: string) => `ls-saved-${propertyId}`
export const leadRowId = (n: number) => `ls-lead-${n}`

const dayOf = (utc: string) => utc.slice(0, 10)
const unpublished = (value: number | null | undefined) => value === null || value === undefined

// ---- Looking around -----------------------------------------------------------------------------------------

export function searchBarsPicture(properties: readonly PublicPropertySummary[]): PictureData {
  return {
    kind: 'bars', title: 'Rent from, per bed a month',
    marks: properties.map((p): Mark => ({
      id: p.id, label: p.name, value: p.fromMonthlyRate, valueText: unpublished(p.fromMonthlyRate) ? 'Price on request' : usd(p.fromMonthlyRate!), hidden: unpublished(p.fromMonthlyRate), state: 'neutral',
      row: placeRowId(p.id), detail: [p.campusName],
    })),
  }
}

/** One bar for each plan's published rent. The open-bed words are left out where the page leaves them out. */
export function planBarsPicture(d: LeasingPropertyDetail, codes: readonly string[], beds: boolean): PictureData {
  return {
    kind: 'bars', title: 'Rent per bed a month, by floor plan',
    marks: codes.flatMap((code): Mark[] => {
      const plan = d.floorPlans.find((f) => f.code === code)
      if (!plan) return []
      const x = d.availability.plans.find((p) => p.floorPlanCode === code)
      const none = unpublished(x?.monthlyRatePerBed)
      return [{
        id: code, label: plan.name, value: x?.monthlyRatePerBed, valueText: none ? 'Price on request' : usd(x!.monthlyRatePerBed!), hidden: none, state: 'neutral', row: planRowId(code),
        detail: x ? [...(beds ? [openBedsText(x)] : []), rateText(x)] : [],
      }]
    }),
  }
}

/** One tile for each bed in a plan's unit, a row for each plan. */
export function bedTilesPicture(d: LeasingPropertyDetail, codes: readonly string[]): PictureData {
  return {
    kind: 'tiles', title: 'Beds in each unit',
    marks: d.floorPlans.filter((f) => codes.includes(f.code)).flatMap((f) => Array.from({ length: f.bedsPerUnit }, (_, i): Mark => ({
      id: `${f.code}-${i}`, label: `Bed ${i + 1}`, group: `${f.name}, ${bedroomLabel(f.bedrooms)}`, state: 'neutral', row: planRowId(f.code),
      stateText: f.roomType === 'PRIVATE' ? 'Private room' : f.roomType === 'SHARED' ? 'Shared room' : '',
    }))),
  }
}

export interface ComparedPlan { propertyId: string; code: string; propertyName: string; planName: string; rate: number | null | undefined }

export function compareBarsPicture(plans: readonly ComparedPlan[]): PictureData {
  return {
    kind: 'bars', title: 'Chosen plans, rent per bed a month',
    marks: plans.map((p): Mark => ({
      id: `${p.propertyId}-${p.code}`, label: `${p.planName}, ${p.propertyName}`, value: p.rate, valueText: unpublished(p.rate) ? 'Price on request' : usd(p.rate!), hidden: unpublished(p.rate), state: 'neutral',
      row: compareRowId(p.propertyId, p.code),
    })),
  }
}

// ---- Tours --------------------------------------------------------------------------------------------------

export function slotCalendarPicture(offer: Pick<TourOffer, 'slots'>): PictureData {
  return {
    kind: 'calendar', title: 'Open times',
    marks: offer.slots.map((s): Mark => ({
      id: `${s.date}-${s.startTime}`, label: s.timeLabel, date: s.date, state: 'later', stateText: s.placesLeft === 1 ? '1 place left' : `${s.placesLeft} places left`,
    })),
  }
}

const TOUR_STATES: Readonly<Record<string, MarkState>> = { BOOKED: 'next', ATTENDED: 'done', CANCELLED: 'neutral', NO_SHOW: 'bad', PAST: 'done' }

export function tourTimelinePicture(tours: readonly TourBookingData[]): PictureData {
  return {
    kind: 'timeline', title: 'Your tours',
    marks: tours.map((t): Mark => ({
      id: t.reference, label: t.propertyName, date: t.slotDate, time: t.timeLabel, state: TOUR_STATES[t.status] ?? 'neutral', stateText: t.statusLabel, row: bookedRowId(t.reference),
    })),
  }
}

type SelfGuidedTourData = SelfGuidedData['tours'][number]

export function checksRingPicture(t: SelfGuidedTourData): PictureData {
  return {
    kind: 'ring', title: `Checks for ${t.propertyName}, ${t.dayLabel}`,
    marks: t.checks.map((c): Mark => ({ id: c.code, label: c.label, state: c.passed ? 'done' : 'later', stateText: c.passed ? 'Passed' : 'Not passed' })),
  }
}

export const howFlowPicture = (steps: readonly string[]): PictureData => ({ kind: 'flow', title: 'How it works', marks: steps.map((s, i) => ({ id: String(i), label: s })) })

// ---- Saved, apply and share ---------------------------------------------------------------------------------

export function savedRingPicture(d: ProspectData): PictureData {
  return {
    kind: 'ring', title: 'Saved places', limit: d.maxSaved, limitText: `of ${d.maxSaved}`,
    marks: d.saved.map((s): Mark => ({ id: s.propertyId, label: s.propertyName, state: 'done', stateText: 'Saved', row: savedRowId(s.propertyId) })),
  }
}

export function savedTimelinePicture(d: ProspectData): PictureData {
  return {
    kind: 'timeline', title: 'Your history with us',
    marks: [
      ...d.leads.map((l, i): Mark => ({ id: `lead-${i}`, label: `Interest left: ${l.propertyName}`, date: dayOf(l.createdAtUtc), state: 'done', stateText: l.sourceLabel, row: leadRowId(i) })),
      ...d.saved.map((s): Mark => ({ id: s.propertyId, label: `Saved: ${s.propertyName}`, date: dayOf(s.savedAtUtc), state: 'done', stateText: 'Saved', row: savedRowId(s.propertyId) })),
    ],
  }
}

export function applyStepsPicture(d: ProspectData): PictureData {
  const h = d.handoff
  const withdrawn = h?.status === 'WITHDRAWN'
  const signed = h?.status === 'LEASE_SIGNED'
  const step = (id: string, label: string, state: MarkState, stateText: string): Mark => ({ id, label, state, stateText })
  return {
    kind: 'steps', title: 'From saved place to Campus Living',
    marks: [
      step('saved', 'Place saved', d.saved.length > 0 || h ? 'done' : 'current', d.saved.length > 0 || h ? 'Done' : 'Now'),
      step('handoff', 'Handed off', h ? 'done' : d.saved.length > 0 ? 'current' : 'later', h ? 'Done' : ''),
      step('lease', 'Lease', signed ? 'done' : withdrawn ? 'bad' : h ? 'current' : 'later', h?.statusLabel ?? ''),
      step('invite', 'Campus Living invitation', d.invitation ? 'done' : 'later', d.invitation ? 'Issued' : ''),
    ],
  }
}

export function shareSpanPicture(d: ProspectShareList): PictureData {
  return {
    kind: 'span', title: 'How long each share lasts',
    marks: d.shares.map((s): Mark => ({
      id: s.id, label: s.supporterEmail, date: dayOf(s.createdAtUtc), end: dayOf(s.expiresAtUtc), state: s.status === 'ACTIVE' ? 'current' : 'neutral', stateText: s.statusLabel, row: `sh-${s.id}`,
    })),
  }
}

/** One point for each day the server says a share was opened. */
export function shareOpenedPicture(d: ProspectShareList): PictureData {
  return {
    kind: 'dots', title: 'Days a share was opened',
    marks: d.shares.flatMap((s) => s.openedOn.map((day): Mark => ({ id: `${s.id}-${day}`, label: s.supporterEmail, date: day, state: 'done', stateText: 'Opened', row: `sh-${s.id}` }))),
  }
}

export function verifyStepsPicture(d: ProspectData): PictureData {
  const phone = !!d.contact?.phoneVerified
  return {
    kind: 'steps', title: 'Verification',
    marks: [
      { id: 'email', label: 'Email address', state: d.emailVerified ? 'done' : 'current', stateText: d.emailVerified ? 'Verified' : 'Not verified' },
      { id: 'phone', label: 'Phone number', state: phone ? 'done' : 'later', stateText: phone ? 'Verified' : 'Optional' },
    ],
  }
}
