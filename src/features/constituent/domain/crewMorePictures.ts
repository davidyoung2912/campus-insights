import type {
  CrewBatchesData, CrewCompanyData, CrewConditionData, CrewFieldData, CrewJobData, CrewJobsData, CrewScorecardData,
} from '../../../shared/api/types'
import type { Mark, MarkState, PictureData } from '../../../shared/visual/logic/model'
import { dayText } from '../../../shared/visual/logic/model'
import { SHOW_ME_MAX, type Point } from '../../../shared/visual/logic/showMe'
import { measureCounts, measureValue } from '../../../domain/crewPerformance'
import { leadText, placeText as batchPlace } from './crewBatches'
import { offerText, orderJobs, placeText } from './crewJobs'

/**
 * Campus Crew's pictures beyond the turn board (docs/visual-pages-plan.md, VP6). Every date, state, word and figure is the server's or the page's fixed guidance; the parts of a
 * split bar are one for each item, so nothing is counted here.
 */

export const jobRowId = (id: string) => `crew-job-${id}`
export const batchRowId = (id: string) => `crew-batch-${id}`
export const workerRowId = (id: string) => `crew-worker-${id}`
export const documentRowId = (code: string) => `crew-doc-${code}`

// ---- Jobs ---------------------------------------------------------------------------------------------------

const jobState = (j: CrewJobData): MarkState =>
  j.fieldState === 'BLOCKED' ? 'bad' : j.fieldState === 'COMPLETED' ? 'done' : j.state === 'OFFERED' ? 'watch' : j.state === 'ACCEPTED' ? 'good' : 'later'
const jobStateText = (j: CrewJobData) => (j.state === 'ACCEPTED' && j.fieldState !== 'NOT_STARTED' ? j.fieldLabel : j.stateLabel)

export function jobCalendarPicture(d: CrewJobsData): PictureData {
  return {
    kind: 'calendar', title: 'Job windows', today: d.asOfDate,
    marks: d.jobs.map((j): Mark => ({
      id: j.id, label: placeText(j), date: j.windowDate, time: j.windowLabel, state: jobState(j), stateText: jobStateText(j), row: jobRowId(j.id), detail: [j.categoryTitle, offerText(j, dayText)],
    })),
  }
}

/** One equal part for each job, in the list's order. */
export function jobSplitPicture(d: CrewJobsData): PictureData {
  return {
    kind: 'split', title: 'Job states',
    marks: orderJobs(d.jobs).map((j): Mark => ({ id: j.id, label: placeText(j), value: 1, valueText: jobStateText(j), state: jobState(j), stateText: jobStateText(j), row: jobRowId(j.id) })),
  }
}

/** Offers waiting for an answer, then jobs blocked, then accepted work planned for today. */
export function jobPoints(d: CrewJobsData): Point[] {
  const of = (test: (j: CrewJobData) => boolean, words: (j: CrewJobData) => string) => orderJobs(d.jobs).filter(test).map((j) => ({ markId: j.id, text: words(j) }))
  return [
    ...of((j) => j.state === 'OFFERED', (j) => `${placeText(j)} is waiting for an answer. Answer by ${dayText(j.offeredUntil)}.`),
    ...of((j) => j.fieldState === 'BLOCKED', (j) => `${placeText(j)} is blocked.`),
    ...of((j) => j.state === 'ACCEPTED' && j.windowDate === d.asOfDate && j.fieldState === 'NOT_STARTED', (j) => `${placeText(j)} is planned for today.`),
  ].slice(0, SHOW_ME_MAX)
}

// ---- Work on site -------------------------------------------------------------------------------------------

export function fieldStepsPicture(d: CrewFieldData): PictureData {
  const s = d.state
  const step = (id: string, label: string, state: MarkState, stateText: string): Mark => ({ id, label, state, stateText })
  return {
    kind: 'steps', title: 'Where the visit is',
    marks: [
      s === 'BLOCKED' ? step('arrive', 'Arrive', 'bad', d.stateLabel) : step('arrive', 'Arrive', s === 'NOT_STARTED' ? 'current' : 'done', s === 'NOT_STARTED' ? d.stateLabel : 'Arrived'),
      step('work', 'Work through the job', s === 'ARRIVED' ? 'current' : s === 'COMPLETED' ? 'done' : 'later', s === 'ARRIVED' ? d.stateLabel : ''),
      step('review', 'Sent for review', s === 'COMPLETED' ? 'done' : 'later', s === 'COMPLETED' ? d.stateLabel : ''),
    ],
  }
}

export function fieldRingPicture(d: CrewFieldData): PictureData {
  return { kind: 'ring', title: 'Checklist', marks: d.checklist.map((c): Mark => ({ id: c.code, label: c.title, state: c.done ? 'done' : 'later', stateText: c.done ? 'Done' : 'Not done' })) }
}

export function evidenceTilesPicture(d: CrewFieldData): PictureData {
  return { kind: 'tiles', title: 'Pictures taken', marks: d.evidence.map((e): Mark => ({ id: e.code, label: e.title, state: e.added ? 'done' : 'later', stateText: e.added ? 'Added' : 'Not added' })) }
}

/** The checks already saved on this job, one row for each kind. */
export function unitChecksPicture(d: CrewConditionData): PictureData {
  return {
    kind: 'tiles', title: 'Checks saved',
    marks: d.checks.map((c): Mark => ({
      id: c.checkId, label: dayText(c.checkedOn), group: c.kindLabel, state: c.findings.length ? 'watch' : 'good', stateText: c.findings.length ? 'Needs attention' : 'Nothing needs attention', detail: c.findings,
    })),
  }
}

// ---- Turns --------------------------------------------------------------------------------------------------

export function batchCalendarPicture(d: CrewBatchesData): PictureData {
  return {
    kind: 'calendar', title: 'Batches by day', today: d.asOfDate,
    marks: d.batches.map((b): Mark => ({
      id: b.id, label: `${b.phaseTitle}: ${batchPlace(b)}`, date: b.workDate, row: batchRowId(b.id), stateText: b.stateLabel,
      state: b.state === 'COMPLETE' ? 'done' : b.state === 'REWORK' || b.state === 'LATE' ? 'bad' : b.state === 'TODAY' ? 'current' : 'later',
    })),
  }
}

/** One bar for each lead and day: the units the server says that lead has that day, against the day's capacity. */
export function leadBarsPicture(d: CrewBatchesData): PictureData {
  const seen = new Set<string>()
  const marks = [...d.batches].sort((a, b) => a.workDate.localeCompare(b.workDate)).flatMap((b): Mark[] => {
    const key = `${b.leadId}:${b.workDate}`
    if (!b.leadId || !b.leadGivenName || seen.has(key)) return []
    seen.add(key)
    return [{
      id: key, label: `${b.leadIsYou ? 'You' : b.leadGivenName}, ${dayText(b.workDate)}`, value: b.leadUnitsThatDay, valueText: `${b.leadUnitsThatDay} of ${d.leadDayCapacity} units`,
      state: b.leadUnitsThatDay >= d.leadDayCapacity ? 'watch' : 'neutral', stateText: '', row: batchRowId(b.id), detail: [leadText(b, d.leadDayCapacity)],
    }]
  })
  return { kind: 'bars', title: 'Units against lead capacity', marks, limit: d.leadDayCapacity }
}

// ---- Me -----------------------------------------------------------------------------------------------------

/** When the company's documents end. A missing document has no date, so it stays in the list only. */
export function expiryRailPicture(c: CrewCompanyData): PictureData {
  return {
    kind: 'rail', title: 'Document end dates', today: c.asOfDate,
    marks: c.documents.flatMap((x): Mark[] => (!x.expiryDate ? [] : [{
      id: x.code, label: x.title, date: x.expiryDate, stateText: x.stateLabel, row: documentRowId(x.code), state: x.state === 'VALID' ? 'good' : x.state === 'ENDING_SOON' ? 'watch' : 'bad',
    }])).sort((a, b) => a.date!.localeCompare(b.date!)),
  }
}

const WORKER_ORDER = ['ACTIVE', 'SUSPENDED', 'EXPIRED']

/** One equal part for each person, grouped by state. */
export function rosterSplitPicture(c: CrewCompanyData): PictureData {
  return {
    kind: 'split', title: 'Roster by state',
    marks: [...c.workers].sort((a, b) => WORKER_ORDER.indexOf(a.state) - WORKER_ORDER.indexOf(b.state)).map((w): Mark => ({
      id: w.id, label: w.givenName, value: 1, valueText: w.stateLabel, stateText: w.stateLabel, row: workerRowId(w.id), state: w.state === 'ACTIVE' ? 'good' : w.state === 'SUSPENDED' ? 'bad' : 'watch',
    })),
  }
}

/** The company's own percentage rates on a 0 to 100 scale. A measure in hours has no such scale and stays in the list; one with no value is hatched, never 0. */
export function rateBarsPicture(card: CrewScorecardData): PictureData {
  return {
    kind: 'bars', title: 'Your rates', limit: 100,
    marks: card.measures.filter((m) => m.unit !== 'hours').map((m): Mark => ({
      id: m.code, label: m.title, value: m.value, valueText: measureValue(m), hidden: m.status !== 'AVAILABLE' || m.value === null, state: 'neutral', detail: [measureCounts(m)],
    })),
  }
}

// ---- Pages still being built --------------------------------------------------------------------------------

const flow = (title: string, labels: readonly string[]): PictureData => ({ kind: 'flow', title, marks: labels.map((label, n) => ({ id: String(n), label })) })

/** Fixed words from each page's own plan. No figures and no dates. */
export const CREW_FLOWS: Readonly<Record<string, { data: PictureData; line: string }>> = {
  detail: { data: flow('A job from offer to completion', ['Offered', 'Accepted', 'Arrive', 'Checklist', 'Sent for review']), line: 'A job starts as an offer and ends when the property team reviews the work.' },
  evidence: { data: flow('What a visit needs', ['Before pictures', 'The work', 'After pictures', 'Property review']), line: 'Take the before pictures first; if the work cannot go ahead, record why.' },
  invoices: { data: flow('Work done to invoice paid', ['Work approved', 'Invoice submitted', 'Invoice reviewed', 'Payment']), line: 'Submitting an invoice does not approve or pay it.' },
}
