import type {
  FamilyContactData, FamilyDelayViewData, FamilyNotificationsData, FamilyPickupsData, FamilyProgressData, FamilyReceiptData, FamilyScopeData, FamilyStatusData,
  FamilySupportTaskData, FamilyVerificationData,
} from '../../../shared/api/types'
import type { FamilyInvitationPreview } from '../../../shared/api/types'
import type { Mark, MarkState, PictureData } from '../../../shared/visual/logic/model'
import type { Fact, FactKind } from '../../../shared/visual/logic/showMe'
import { clockTime, PICKUP_STATE } from './familyDelegate'
import { taskStateText } from './familySupporter'

/**
 * Campus Family's supporter and delegate pages as pictures (docs/visual-pages-plan.md, VP5). Every date, state and word is the server's or the page's fixed guidance;
 * nothing is added up or worked out here, and nothing the resident has not shared is drawn.
 */

export const supportTaskRowId = (id: string) => `fam-stask-${id}`
export const contactRowId = (code: string) => `fam-contact-${code}`
export const supportCaseRowId = (reference: string) => `fam-scase-${reference}`
export const pickupRowId = (id: string) => `fam-pickup-${id}`
export const statusRowId = (code: string) => `fam-status-${code}`
export const receiptRowId = (n: number) => `fam-receipt-${n}`

const dayOf = (utc: string) => utc.slice(0, 10)
const step = (id: string, label: string, state: MarkState, stateText: string, group?: string, row?: string): Mark => ({ id, label, state, stateText, group, row })

// ---- The resident's move ------------------------------------------------------------------------------------

const DONE_WORDS: readonly string[] = ['Booked', 'Complete', 'Nothing to do']

/** The shared milestones in the server's order. The first one not finished is where the move is now. */
export function progressJourneyPicture(d: FamilyProgressData): PictureData {
  const open = d.milestones.findIndex((m) => !DONE_WORDS.includes(m.state))
  return {
    kind: 'journey', title: 'The shared move so far',
    marks: !d.shared ? [] : d.milestones.map((m, i): Mark => ({
      id: m.code, label: m.title, state: DONE_WORDS.includes(m.state) ? 'done' : i === open ? 'current' : 'later', stateText: m.state,
    })),
  }
}

export function appointmentPicture(a: { date: string; startMinute: number } | null | undefined): PictureData {
  return {
    kind: 'calendar', title: 'Arrival appointment',
    marks: a ? [{ id: 'appointment', label: 'Arrival appointment', date: a.date, time: clockTime(a.startMinute), state: 'next', stateText: 'Booked' }] : [],
  }
}

// ---- Tasks --------------------------------------------------------------------------------------------------

const TASK_STATES: Readonly<Record<string, MarkState>> = { DONE: 'done', OVERDUE: 'bad', DUE_SOON: 'watch' }
const TASK_FACTS: Readonly<Record<string, FactKind>> = { DONE: 'done', OVERDUE: 'overdue', DUE_SOON: 'due-soon' }

const taskMarks = (tasks: readonly FamilySupportTaskData[]): Mark[] => tasks.map((t) => ({
  id: t.id, label: t.title, date: t.dueDate, state: TASK_STATES[t.state] ?? 'later', stateText: taskStateText(t), row: supportTaskRowId(t.id),
}))

/** The task responses carry no as-of date, so the rail has no today marker (VP13). */
export const supportRailPicture = (tasks: readonly FamilySupportTaskData[]): PictureData => ({ kind: 'rail', title: 'Due dates', marks: taskMarks(tasks) })
export const supportRingPicture = (tasks: readonly FamilySupportTaskData[]): PictureData => ({ kind: 'ring', title: 'Tasks done', marks: taskMarks(tasks) })
export const supportTaskFacts = (tasks: readonly FamilySupportTaskData[]): Fact[] => tasks.map((t) => ({ markId: t.id, kind: TASK_FACTS[t.state] ?? 'next', name: t.title, date: t.dueDate }))

// ---- Notice choices -----------------------------------------------------------------------------------------

export function contactTilesPicture(d: Pick<FamilyContactData, 'categories' | 'channels'>): PictureData {
  const channels = new Map(d.channels.map((c) => [c.code, c.label]))
  return {
    kind: 'tiles', title: 'What you hear about, and how',
    marks: d.categories.map((c): Mark => ({
      id: c.code, label: c.title, group: c.enabled ? channels.get(c.channel) ?? c.channel : 'Off', state: c.enabled ? 'current' : 'later', stateText: c.enabled ? 'On' : 'Off', row: contactRowId(c.code),
    })),
  }
}

/** One part for each message in the log, so the parts are equal; the words say whether it would be sent. */
export function deliverySplitPicture(log: FamilyNotificationsData['log']): PictureData {
  return {
    kind: 'split', title: 'Sent and held',
    marks: log.map((l, i): Mark => ({ id: `${l.category}-${i}`, label: l.categoryTitle, value: 1, valueText: l.sent ? 'Would be sent' : 'Not sent', state: l.sent ? 'good' : 'later', detail: [l.reason] })),
  }
}

// ---- Access -------------------------------------------------------------------------------------------------

/** Drawn only when the access has a last day: one that lasts until it is stopped, or until move-in, has no end to draw. */
export function accessSpanPicture(d: Pick<FamilyScopeData, 'sinceUtc' | 'lastDay'>): PictureData {
  return {
    kind: 'span', title: 'How long your access lasts',
    marks: d.lastDay ? [{ id: 'access', label: 'Your access', date: dayOf(d.sinceUtc), end: d.lastDay, state: 'current', stateText: 'Open' }] : [],
  }
}

const tile = (id: string, label: string, group: string, state: MarkState): Mark => ({ id, label, group, state, stateText: '' })

export function scopeTilesPicture(d: Pick<FamilyScopeData, 'shared' | 'notShared' | 'never'>): PictureData {
  return {
    kind: 'tiles', title: 'What is shared with you',
    marks: [
      ...d.shared.map((t) => tile(t.code, t.label, 'Shared', 'good')),
      ...d.notShared.map((t) => tile(t.code, t.label, 'Not shared', 'later')),
      ...d.never.map((x, i) => tile(`never-${i}`, x, 'Never shared', 'neutral')),
    ],
  }
}

export function invitationTilesPicture(d: Pick<FamilyInvitationPreview, 'willSee' | 'willNotSee'>): PictureData {
  return {
    kind: 'tiles', title: 'What this invitation shares',
    marks: [
      ...d.willSee.map((x, i) => tile(`see-${i}`, x, 'You will see', 'good')),
      ...d.willNotSee.map((x, i) => tile(`not-${i}`, x, 'Stays private', 'neutral')),
    ],
  }
}

// ---- Delegate -----------------------------------------------------------------------------------------------

/** One short path for each thing to collect: named by the resident, then handed over, still waiting or out of date. */
export function pickupSteps(d: FamilyPickupsData): PictureData {
  return {
    kind: 'steps', title: 'Pickups',
    marks: d.pickups.flatMap((p): Mark[] => [
      step(`${p.id}:named`, 'Named', 'done', 'Done', p.itemLabel, pickupRowId(p.id)),
      step(`${p.id}:handed`, 'Handed over', p.state === 'RELEASED' ? 'done' : p.state === 'EXPIRED' ? 'bad' : 'current', PICKUP_STATE[p.state]?.label ?? p.state, p.itemLabel, pickupRowId(p.id)),
    ]),
  }
}

/** A new number that is waiting for its code takes the place of the confirmed one. */
export function verificationSteps(d: Pick<FamilyVerificationData, 'verifiedAtUtc' | 'pendingPhone'>): PictureData {
  const waiting = !!d.pendingPhone
  const confirmed = !waiting && !!d.verifiedAtUtc
  const given = waiting || confirmed
  return {
    kind: 'steps', title: 'Confirming your number',
    marks: [
      step('entered', 'Number entered', given ? 'done' : 'current', given ? 'Done' : 'To do'),
      step('sent', 'Code sent', given ? 'done' : 'later', given ? 'Done' : 'Not yet'),
      step('verified', 'Verified', confirmed ? 'done' : waiting ? 'current' : 'later', confirmed ? 'Done' : waiting ? 'Waiting' : 'Not yet'),
    ],
  }
}

/** Fixed words: the order of a visit, with no data. */
export const GUIDE_FLOW: PictureData = {
  kind: 'flow', title: 'The visit, step by step',
  marks: [{ id: 'before', label: 'Before you set out' }, { id: 'arrive', label: 'On arrival' }, { id: 'unload', label: 'Unloading' }],
}

export const GUIDE_FLOW_LINE = 'Check the appointment and the notices before you set out, follow them on arrival, then unload.'

/** Fixed words. Danger comes first, so the picture never reads as though the desk is to be tried before emergency services. */
export const HELP_FLOW: PictureData = {
  kind: 'flow', title: 'Who to go to',
  marks: [{ id: 'danger', label: 'In danger: call 911' }, { id: 'desk', label: 'Otherwise: front desk' }, { id: 'manager', label: 'Then: manager on duty' }],
}

export const HELP_FLOW_LINE = 'If someone is in immediate danger, call emergency services first. For everything else, start at the front desk.'

export function statusTilesPicture(d: FamilyStatusData): PictureData {
  return {
    kind: 'tiles', title: 'Shared facts',
    marks: d.fields.map((f): Mark => ({ id: f.code, label: f.label, valueText: f.value, state: f.shared ? 'good' : 'later', stateText: '', hidden: !f.shared, row: statusRowId(f.code) })),
  }
}

/** From the server's today to the day now expected. The booked time is not sent to this page (VP13). */
export function delaySpanPicture(d: FamilyDelayViewData): PictureData {
  const c = d.current
  return {
    kind: 'span', title: 'When you now expect to arrive', today: d.today,
    marks: !c ? [] : [{
      id: 'delay', label: 'Until you arrive', date: c.expectedDate > d.today ? d.today : c.expectedDate, end: c.expectedDate, state: 'watch', stateText: c.reasonLabel,
      valueText: `expected at ${clockTime(c.expectedMinute)}`,
    }],
  }
}

/** Row ids follow the list's order, so sorting here keeps each mark on its own row. */
export function receiptTimelinePicture(d: FamilyReceiptData): PictureData {
  return {
    kind: 'timeline', title: 'What you have done',
    marks: d.entries.map((e, n): Mark => ({ id: String(n), label: e.text, date: dayOf(e.atUtc), state: 'done', row: receiptRowId(n) })).sort((a, b) => a.date!.localeCompare(b.date!)),
  }
}
