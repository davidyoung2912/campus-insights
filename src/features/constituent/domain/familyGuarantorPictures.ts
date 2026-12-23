import type {
  FamilyAutopayViewData, FamilyCasesData, FamilyChecklistItemData, FamilyDocumentData, FamilyGuarantyData, FamilyGuarantyHistoryData, FamilyNoticeData,
  FamilyPayerAuthorityData, FamilyPaymentData, FamilyRemindersData, FamilyTaskData,
} from '../../../shared/api/types'
import type { Mark, MarkState, PictureData } from '../../../shared/visual/logic/model'
import type { Fact, FactKind } from '../../../shared/visual/logic/showMe'
import { formatMoney } from './familyMoney'
import { TASK_STATE_LABEL, type TaskState } from './familyTasks'

/**
 * Campus Family's guarantor and payer pages as pictures (docs/visual-pages-plan.md, VP4). Every date, amount and state is the server's; nothing is added up or
 * worked out here. The charge rail and split are in familyPictures.ts (VP1).
 */

export const paymentRowId = (reference: string) => `fam-pay-${reference}`
export const reminderRowId = (code: string) => `fam-remind-${code}`
export const payerCaseRowId = (reference: string) => `fam-paycase-${reference}`
export const guarantyCaseRowId = (reference: string) => `fam-gcase-${reference}`
export const taskRowId = (id: string) => `fam-task-${id}`
export const changeRowId = (version: number) => `fam-change-${version}`
export const historyRowId = (n: number) => `fam-history-${n}`
export const noticeRowId = (id: string) => `fam-notice-${id}`
export const checklistRowId = (code: string) => `fam-check-${code}`

const dayOf = (utc: string) => utc.slice(0, 10)

// ---- Money --------------------------------------------------------------------------------------------------

const AUTHORITY_STATES: Readonly<Record<string, MarkState>> = { ACTIVE: 'good', UPCOMING: 'later', ENDED: 'done' }

/** Today is the server's as-of date. */
export function authoritySpanPicture(d: FamilyPayerAuthorityData): PictureData {
  const r = d.record
  return {
    kind: 'span', title: 'When your authority runs', ...(d.asOf ? { today: d.asOf } : {}),
    marks: r ? [{ id: 'authority', label: 'Payment authority', date: r.effectiveDate, end: r.expiryDate, state: AUTHORITY_STATES[r.state] ?? 'neutral', stateText: r.stateLabel }] : [],
  }
}

const paymentState = (status: string): MarkState => (status === 'APPLIED' || status === 'SUCCEEDED' ? 'done' : status === 'DECLINED' || status === 'REVERSED' ? 'bad' : 'watch')

const paymentMarks = (items: readonly FamilyPaymentData[], currency: string): Mark[] => [...items].sort((a, b) => a.createdAtUtc.localeCompare(b.createdAtUtc)).map((p) => ({
  id: p.transactionReference, label: p.chargeTitle, date: dayOf(p.createdAtUtc), value: p.amount, valueText: formatMoney(p.amount, currency),
  state: paymentState(p.status), stateText: p.statusLabel, row: paymentRowId(p.transactionReference),
}))

export const paymentDotsPicture = (items: readonly FamilyPaymentData[], currency: string): PictureData => ({ kind: 'dots', title: 'Payments by date', marks: paymentMarks(items, currency) })

/** The payments that did not go through; the caller passes only those. */
export const failedTimelinePicture = (items: readonly FamilyPaymentData[], currency: string): PictureData =>
  ({ kind: 'timeline', title: 'Payments that did not go through', marks: paymentMarks(items, currency) })

/** The mandate and the day your authority ends. The response gives no start for the authority, so it is one day, not a period. */
export function autopaySpanPicture(d: FamilyAutopayViewData): PictureData {
  const m = d.mandate
  const marks: Mark[] = !m ? [] : [
    { id: 'mandate', label: 'Autopay', date: dayOf(m.startedAtUtc), end: m.endDate, state: m.lapsed ? 'done' : 'current', stateText: m.lapsed ? 'Ended' : 'On', valueText: `up to ${formatMoney(m.limitAmount)} a payment` },
    ...(d.authorityEnds ? [{ id: 'authority', label: 'Your authority ends', date: d.authorityEnds, state: 'neutral' as const, stateText: '' }] : []),
  ]
  return { kind: 'span', title: 'Autopay inside your authority', marks }
}

export function reminderTilesPicture(d: FamilyRemindersData): PictureData {
  const channels = new Map(d.channels.map((c) => [c.code, c.label]))
  return {
    kind: 'tiles', title: 'Reminders by channel',
    marks: d.categories.map((c): Mark => ({
      id: c.code, label: c.title, group: c.enabled ? channels.get(c.channel) ?? c.channel : 'Off', state: c.enabled ? 'current' : 'later', stateText: c.enabled ? 'On' : 'Off', row: reminderRowId(c.code),
    })),
  }
}

/** Each question on the day it was asked, and each answer on the day it came. */
export function casesTimelinePicture(cases: FamilyCasesData['cases'], rowId: (reference: string) => string): PictureData {
  const marks = cases.flatMap((c): Mark[] => [
    { id: c.reference, label: c.topicLabel, date: dayOf(c.createdAtUtc), state: c.answeredAtUtc ? 'done' : 'current', stateText: c.answeredAtUtc ? 'Asked' : 'Waiting', row: rowId(c.reference) },
    ...(c.answeredAtUtc ? [{ id: `${c.reference}:answer`, label: c.topicLabel, date: dayOf(c.answeredAtUtc), state: 'good' as const, stateText: 'Answered', row: rowId(c.reference) }] : []),
  ])
  return { kind: 'timeline', title: 'Asked and answered', marks: marks.sort((a, b) => a.date!.localeCompare(b.date!)) }
}

// ---- Documents ----------------------------------------------------------------------------------------------

const TASK_STATES: Readonly<Record<TaskState, MarkState>> = { DONE: 'done', OVERDUE: 'bad', DUE_SOON: 'watch', OPEN: 'later' }
const TASK_FACTS: Readonly<Record<TaskState, FactKind>> = { DONE: 'done', OVERDUE: 'overdue', DUE_SOON: 'due-soon', OPEN: 'next' }

const taskMarks = (tasks: readonly FamilyTaskData[]): Mark[] => tasks.map((t) => ({
  id: t.id, label: t.title, date: t.dueDate, state: TASK_STATES[t.state], stateText: TASK_STATE_LABEL[t.state], row: taskRowId(t.id),
}))

export const taskRailPicture = (tasks: readonly FamilyTaskData[], today: string): PictureData => ({ kind: 'rail', title: 'Deadlines', today, marks: taskMarks(tasks) })
export const taskRingPicture = (tasks: readonly FamilyTaskData[]): PictureData => ({ kind: 'ring', title: 'Tasks done', marks: taskMarks(tasks) })
export const taskFacts = (tasks: readonly FamilyTaskData[]): Fact[] => tasks.map((t) => ({ markId: t.id, kind: TASK_FACTS[t.state], name: t.title, date: t.dueDate }))

const step = (id: string, label: string, state: MarkState, stateText: string): Mark => ({ id, label, state, stateText })

/** Sent and signed. A submitted or accepted step is drawn only when the server says the guaranty reached it. */
export function guarantySteps(doc: Pick<FamilyDocumentData, 'status'>): PictureData {
  const s = doc.status
  const sent = s !== 'NOT_STARTED'
  const signed = s === 'SIGNED' || s === 'SUBMITTED' || s === 'ACCEPTED'
  return {
    kind: 'steps', title: 'Where the guaranty is',
    marks: [
      step('sent', 'Sent for signature', sent ? 'done' : 'later', sent ? 'Done' : 'Not yet'),
      step('signed', 'Signed', signed ? 'done' : sent ? 'current' : 'later', signed ? 'Done' : sent ? 'Waiting' : 'Not yet'),
      ...(s === 'SUBMITTED' || s === 'ACCEPTED' ? [step('submitted', 'Submitted', 'done', 'Done')] : []),
      ...(s === 'ACCEPTED' ? [step('accepted', 'Accepted', 'done', 'Done')] : []),
    ],
  }
}

export function proofSteps(doc: Pick<FamilyDocumentData, 'status'>): PictureData {
  const s = doc.status
  const given = s === 'SUBMITTED' || s === 'ACCEPTED' || s === 'REJECTED'
  return {
    kind: 'steps', title: 'Where your proof is',
    marks: [
      step('given', 'Given', given ? 'done' : 'current', given ? 'Done' : 'To do'),
      step('review', 'Reviewed', s === 'ACCEPTED' ? 'done' : s === 'REJECTED' ? 'bad' : s === 'SUBMITTED' ? 'current' : 'later', s === 'ACCEPTED' ? 'Done' : s === 'REJECTED' ? 'Sent back' : s === 'SUBMITTED' ? 'Waiting' : 'Not yet'),
      step('accepted', 'Accepted', s === 'ACCEPTED' ? 'done' : 'later', s === 'ACCEPTED' ? 'Done' : 'Not yet'),
    ],
  }
}

/** From the as-of date to the day cover ends; the response gives no start of cover. A cover that has ended is its end day alone. */
export function proofSpanPicture(doc: Pick<FamilyDocumentData, 'expiryDate'>, today: string): PictureData {
  const end = doc.expiryDate
  const running = !!end && end >= today
  return {
    kind: 'span', title: 'Cover to its end', today,
    marks: end ? [{ id: 'cover', label: running ? 'Cover still to run' : 'Cover ended', date: running ? today : end, end, state: running ? 'good' : 'bad', stateText: '' }] : [],
  }
}

/** Today is the server's as-of date. */
export function obligationSpanPicture(d: FamilyGuarantyData): PictureData {
  const r = d.record
  return {
    kind: 'span', title: 'Cover period', ...(d.asOf ? { today: d.asOf } : {}),
    marks: r ? [{ id: 'obligation', label: r.coveredLabel, date: r.effectiveDate, end: r.endDate, state: AUTHORITY_STATES[r.state] ?? 'neutral', stateText: r.stateLabel }] : [],
  }
}

export function changeSpanPicture(d: FamilyGuarantyData): PictureData {
  return {
    kind: 'span', title: 'Each version’s period',
    marks: d.changes.map((c): Mark => ({
      id: `v${c.version}`, label: `${c.kindLabel} (version ${c.version})`, date: c.effectiveDate, end: c.endDate, state: c.current ? 'current' : 'later', stateText: c.current ? 'Current' : 'Earlier', row: changeRowId(c.version),
    })),
  }
}

/** Row ids follow the list's order, so sorting here keeps each mark on its own row. */
export function historyTimelinePicture(d: FamilyGuarantyHistoryData): PictureData {
  return {
    kind: 'timeline', title: 'What has happened',
    marks: d.items.map((i, n): Mark => ({ id: String(n), label: i.label, date: dayOf(i.occurredAtUtc), state: 'neutral', stateText: '', row: historyRowId(n), detail: i.receiptCode ? [`Receipt ${i.receiptCode}`] : [] }))
      .sort((a, b) => a.date!.localeCompare(b.date!)),
  }
}

// ---- Move-in ------------------------------------------------------------------------------------------------

/** Fixed words: the order of a visit, with no data. */
export const ARRIVAL_FLOW: PictureData = {
  kind: 'flow', title: 'Your arrival, step by step',
  marks: [{ id: 'arrive', label: 'Arrive' }, { id: 'park', label: 'Park' }, { id: 'unload', label: 'Unload' }],
}

export const ARRIVAL_FLOW_LINE = 'Arrive, park where the property team says, then unload. The notices below give the details.'

export function noticeTimelinePicture(notices: readonly FamilyNoticeData[]): PictureData {
  return {
    kind: 'timeline', title: 'Notices by date',
    marks: notices.map((n): Mark => ({ id: n.id, label: n.title, date: dayOf(n.postedUtc), state: n.kind === 'EMERGENCY' ? 'bad' : 'neutral', stateText: n.kind === 'EMERGENCY' ? n.kindTitle : '', row: noticeRowId(n.id), detail: [n.kindTitle] }))
      .sort((a, b) => a.date!.localeCompare(b.date!)),
  }
}

export function checklistRingPicture(items: readonly FamilyChecklistItemData[]): PictureData {
  return {
    kind: 'ring', title: 'Move-in items done',
    marks: items.map((i): Mark => ({ id: i.code, label: i.title, state: i.status === 'DONE' ? 'done' : 'later', stateText: i.status === 'DONE' ? 'Done' : 'To do', row: checklistRowId(i.code) })),
  }
}
