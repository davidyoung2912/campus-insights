import type {
  ConnectAgreementData, ConnectObligationData, ConnectObligationsData, ConnectPackagesData, ConnectRoomData, ConnectScorecardData, ConnectScorecardMeasureData, ConnectPropertySummaryData,
} from '../../../shared/api/types'
import { measureText } from '../../../shared/connect/connectReporting'
import type { Mark, MarkState, PictureData } from '../../../shared/visual/logic/model'
import { countText, occupancyText } from './connectAgreements'

/**
 * Campus Connect's pictures (docs/visual-pages-plan.md, VP10). Every date, state, word and figure is the server's: a value it hid is hatched and never drawn as zero, and nothing
 * is counted or added here. The tab pages are still previews, so they get a path of fixed words from their own plan.
 */

export const agreementRowId = (id: string) => `cn-agreement-${id}`
export const obligationRowId = (agreement: string, code: string) => `cn-obligation-${agreement}-${code}`
export const calendarRowId = (agreement: string, n: number) => `cn-calendar-${agreement}-${n}`
export const commentRowId = (id: string) => `cn-comment-${id}`
export const roomPackageRowId = (id: string) => `cn-room-package-${id}`
export const roomEvidenceRowId = (obligation: string, reference: string) => `cn-room-evidence-${obligation}-${reference}`

// ---- Agreement and property summary ------------------------------------------------------------------------

export function reviewRailPicture(a: ConnectAgreementData, today: string): PictureData {
  const next: MarkState = a.state === 'REVIEW_OVERDUE' ? 'bad' : a.state === 'REVIEW_DUE' ? 'watch' : 'next'
  const row = agreementRowId(a.id)
  return {
    kind: 'rail', title: 'Access review dates', today,
    marks: [
      ...(a.lastReviewedOn ? [{ id: 'last', label: 'Last review', date: a.lastReviewedOn, state: 'done' as const, row }] : []),
      { id: 'next', label: 'Next review', date: a.nextReviewDate, state: next, stateText: next === 'next' ? 'Next' : a.stateLabel, row },
      ...(a.endDate ? [{ id: 'end', label: 'Access ends', date: a.endDate, state: 'later' as const, row }] : []),
    ],
  }
}

/** Leased and vacant beds for each building, or for the property when the response lists no buildings. */
export function summaryBedsPicture(s: ConnectPropertySummaryData): PictureData {
  const places = s.buildings.length > 0
    ? s.buildings.map((b) => ({ id: b.code, name: b.name, leased: b.leasedBeds, vacant: b.vacantBeds }))
    : [{ id: 'property', name: s.propertyName, leased: s.leasedBeds, vacant: s.vacantBeds }]
  const bar = (id: string, label: string, c: ConnectPropertySummaryData['leasedBeds'], state: MarkState): Mark => ({
    id, label, value: c.value, valueText: countText(c, s.smallNumberFloor), hidden: c.suppressed || c.value === null, state, stateText: '',
  })
  return {
    kind: 'bars', title: 'Leased and vacant beds',
    marks: places.flatMap((p) => [bar(`${p.id}-leased`, `${p.name}, leased`, p.leased, 'done'), bar(`${p.id}-vacant`, `${p.name}, vacant`, p.vacant, 'later')]),
  }
}

export function summaryOccupancyPicture(s: ConnectPropertySummaryData): PictureData {
  const v = s.leasedOccupancy
  return {
    kind: 'bars', title: 'Leased occupancy', limit: 100,
    marks: [{ id: 'occupancy', label: s.propertyName, value: v === null ? null : v * 100, valueText: occupancyText(v, s.smallNumberFloor), hidden: v === null }],
  }
}

// ---- Scorecard and reporting packages -----------------------------------------------------------------------

const measureValue = (m: ConnectScorecardMeasureData) => (m.value === null ? null : m.unit === 'RATIO' ? m.value * 100 : m.value)

/** Bed counts and ratios have no common scale, so each unit is its own picture; a unit with no measure is left out. */
export function scorecardPictures(s: ConnectScorecardData): { key: string; data: PictureData }[] {
  return (['BEDS', 'RATIO'] as const).flatMap((unit) => {
    const measures = s.measures.filter((m) => m.unit === unit)
    if (measures.length === 0) return []
    const data: PictureData = {
      kind: 'bars', title: unit === 'BEDS' ? 'Scorecard beds' : 'Scorecard rates', ...(unit === 'RATIO' ? { limit: 100 } : {}),
      marks: measures.map((m): Mark => ({ id: m.code, label: m.name, value: measureValue(m), valueText: measureText(m, s.smallNumberFloor), hidden: m.value === null })),
    }
    return [{ key: unit.toLowerCase(), data }]
  })
}

/** Each measure across the approved packages that show it. A package with the value hidden is left out (a dot at zero would say something), and one dot alone says nothing. */
export function packageDotPictures(d: ConnectPackagesData): { key: string; data: PictureData }[] {
  const packages = [...d.packages].sort((a, b) => a.asOfDate.localeCompare(b.asOfDate))
  const codes = [...new Set(packages.flatMap((p) => p.measures.map((m) => m.code)))]
  return codes.flatMap((code) => {
    const shown = packages.flatMap((p) => p.measures.filter((m) => m.code === code && m.value !== null).map((m) => ({ p, m })))
    const first = shown[0]
    if (!first || shown.length < 2) return []
    const data: PictureData = {
      kind: 'dots', title: `${first.m.name} across approved packs`, ...(first.m.unit === 'RATIO' ? { limit: 100 } : {}),
      marks: shown.map(({ p, m }): Mark => ({ id: p.id, label: p.title, date: p.asOfDate, value: measureValue(m), valueText: measureText(m, d.smallNumberFloor) })),
    }
    return [{ key: code.toLowerCase(), data }]
  })
}

// ---- Obligations and records --------------------------------------------------------------------------------

const timingState = (t: ConnectObligationData['timing']): MarkState => (t === 'DONE' ? 'done' : t === 'OVERDUE' ? 'bad' : t === 'DUE_SOON' ? 'watch' : 'later')

export function obligationRingPicture(d: ConnectObligationsData): PictureData {
  return {
    kind: 'ring', title: 'Obligations complete',
    marks: d.obligations.map((o): Mark => {
      // Only the server's own completeness fills the ring: a done status without accepted evidence does not.
      const state: MarkState = o.isComplete ? 'done' : o.timing === 'DONE' ? 'watch' : timingState(o.timing)
      return { id: o.code, label: o.name, state, stateText: o.isComplete ? 'Complete' : o.timing === 'DONE' ? 'Not complete yet' : o.timingLabel, row: obligationRowId(d.agreementId, o.code) }
    }),
  }
}

/** Each submission: sent, then what Campus decided. */
export function submissionStepsPicture(d: ConnectObligationsData): PictureData {
  return {
    kind: 'steps', title: 'Evidence submitted',
    marks: d.obligations.flatMap((o) => o.submissions.flatMap((s): Mark[] => {
      const group = `${o.name}: ${s.title} (${s.referenceCode})`
      const row = obligationRowId(d.agreementId, o.code)
      const reviewed: MarkState = s.status === 'ACCEPTED' ? 'done' : s.status === 'RETURNED' ? 'bad' : 'current'
      return [
        { id: `${s.id}-sent`, group, label: 'Submitted', date: s.submittedOn, state: 'done', stateText: 'Sent', row },
        { id: `${s.id}-review`, group, label: 'Review', ...(s.reviewedOn ? { date: s.reviewedOn } : {}), state: reviewed, stateText: s.statusLabel, row, ...(s.returnReason ? { detail: [s.returnReason] } : {}) },
      ]
    })),
  }
}

export function calendarRailPicture(d: ConnectObligationsData): PictureData {
  return {
    kind: 'rail', title: 'Calendar and records', today: d.asOfDate,
    marks: d.calendar.map((c, n): Mark => ({
      id: `${n}`, label: c.ownerSide ? `${c.ownerSide === 'CAMPUS' ? 'Campus' : 'Partner'}: ${c.title}` : c.title, date: c.date,
      state: timingState(c.timing), stateText: c.timingLabel, row: calendarRowId(d.agreementId, n),
    })),
  }
}

// ---- Evidence room ------------------------------------------------------------------------------------------

export function roomTimelinePicture(d: ConnectRoomData): PictureData {
  const packages = d.packagesShown ? d.packages : []
  return {
    kind: 'timeline', title: 'Evidence room by date',
    marks: [
      ...packages.flatMap((p): Mark[] => [
        { id: p.id, label: p.title, date: p.approvedOn ?? p.asOfDate, state: 'neutral', stateText: p.approvedOn ? 'Pack approved' : 'Pack as of', row: roomPackageRowId(p.id) },
        ...p.comments.map((c): Mark => ({ id: c.id, label: c.note, date: c.on, state: 'neutral', stateText: `${c.sideLabel} comment`, row: commentRowId(c.id), detail: [p.title] })),
      ]),
      ...d.evidence.map((e): Mark => ({
        id: `${e.obligationCode}-${e.referenceCode}`, label: e.title, date: e.reviewedOn, state: 'done', stateText: 'Accepted',
        row: roomEvidenceRowId(e.obligationCode, e.referenceCode), detail: [e.obligationName],
      })),
    ],
  }
}

// ---- The preview pages --------------------------------------------------------------------------------------

const flow = (title: string, labels: readonly string[]): PictureData => ({ kind: 'flow', title, marks: labels.map((label, n) => ({ id: String(n), label })) })

/** Fixed words from each page's own plan. No figures and no dates. */
export const CONNECT_FLOWS: Readonly<Record<string, { data: PictureData; line: string }>> = {
  summary: { data: flow('Where the partnership summary comes from', ['Agreement', 'Properties covered', 'Agreed measures', 'Small groups hidden', 'Summary']), line: 'The summary shows only what the agreement permits, at its level of detail.' },
  scorecard: { data: flow('From a measure to a published figure', ['Agreed measure', 'Definition and source', 'Operating snapshot', 'Small groups hidden', 'Published figure']), line: 'Every figure keeps its definition, its source and the date it was taken.' },
  register: { data: flow('From an obligation to accepted evidence', ['Commitment', 'Owner and due date', 'Evidence submitted', 'Campus review', 'Accepted']), line: 'An obligation is complete only when its evidence is accepted too.' },
  calendar: { data: flow('The reporting cycle', ['Date due', 'Owner reminded', 'Deliverable handed over', 'Delivery recorded']), line: 'Each report and deliverable has a date and an owner.' },
  evidence: { data: flow('Submitting evidence', ['Reference code submitted', 'Campus review', 'Accepted or returned']), line: 'Evidence is a reference code for a document you hold, never a file or a link.' },
  milestones: { data: flow('Project stages', ['Approved project', 'Milestones scheduled', 'Work under way', 'Handover', 'Stabilization']), line: 'Milestones show where an approved project stands.' },
  decisions: { data: flow('From a proposal to a recorded decision', ['Proposed', 'Discussed', 'Agreed', 'Recorded']), line: 'The log says what was decided, when and who agreed.' },
  packs: { data: flow('From a draft to an approved pack', ['Draft', 'Submitted', 'Approved by a second person', 'Published']), line: 'A pack reaches you only after someone other than its author approved it.' },
  room: { data: flow('How the evidence room works', ['Publish', 'Read', 'Comment', 'Reply']), line: 'Approved evidence is published, read and commented on, and Campus replies.' },
}
