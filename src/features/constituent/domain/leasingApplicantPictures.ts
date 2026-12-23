import type { ApplicantWorkspace, PartyWorkspace } from '../../../shared/api/types'
import type { Mark, MarkState, PictureData } from '../../../shared/visual/logic/model'
import { showMePoints, type Point } from '../../../shared/visual/logic/showMe'
import { money, FEE_STATE_LABEL, needsCorrection, TASK_LABEL } from './leasingApplication'

/**
 * The applicant's, co-applicant's and guarantor's pages as pictures (docs/visual-pages-plan.md, VP7). A co-applicant's and guarantor's pictures are drawn from their own
 * workspace, so they hold only their own part. No response carries an as-of date, so nothing has a today marker.
 */

export const taskRowId = (code: string) => `la-task-${code}`
export const versionRowId = (id: string) => `la-ver-${id}`
export const partyRowId = (id: string) => `la-party-${id}`
export const eventRowId = (status: string, at: string) => `la-event-${status}-${at.replace(/\W/g, '')}`
export const messageRowId = (n: number) => `la-message-${n}`
export const feeRowId = (code: string) => `la-fee-${code}`
export const signerRowId = (n: number) => `la-signer-${n}`
export const fixRowId = (code: string) => `la-fix-${code}`

type Own = ApplicantWorkspace | PartyWorkspace
const dayOf = (utc: string) => utc.slice(0, 10)

/** The stages the application system has reported, oldest first; the last is where it is now. After it come the stages the server says can still follow, which it does not promise. */
export function stageJourneyPicture(events: Own['timeline'], ahead: ApplicantWorkspace['stagesAhead'] = []): PictureData {
  const sorted = [...events].sort((a, b) => a.observedAtUtc.localeCompare(b.observedAtUtc))
  return {
    kind: 'journey', title: ahead.length ? 'Stages so far, and what can follow' : 'Stages reported so far',
    marks: [
      ...sorted.map((e, i): Mark => ({
        id: `${e.status}-${e.observedAtUtc}`, label: e.label, date: dayOf(e.observedAtUtc), state: i === sorted.length - 1 ? 'current' : 'done', stateText: i === sorted.length - 1 ? 'Now' : 'Done',
      })),
      ...ahead.map((s): Mark => ({ id: `ahead-${s.code}`, label: s.label, state: 'later', stateText: 'Still to come' })),
    ],
  }
}

export function identityStepsPicture(identity: NonNullable<Own['identity']>): PictureData {
  const s = identity.state
  const ended = s === 'VERIFIED' || s === 'FAILED'
  const step = (id: string, label: string, state: MarkState, stateText: string): Mark => ({ id, label, state, stateText })
  return {
    kind: 'steps', title: 'Identity check',
    marks: [
      step('start', 'Start', s === 'NOT_STARTED' ? 'current' : 'done', s === 'NOT_STARTED' ? identity.label : 'Done'),
      step('check', 'Being checked', ended ? 'done' : s === 'NOT_STARTED' ? 'later' : 'current', ended ? 'Done' : s === 'NOT_STARTED' ? '' : identity.label),
      step('result', 'Result', s === 'VERIFIED' ? 'done' : s === 'FAILED' ? 'bad' : 'later', ended ? identity.label : ''),
    ],
  }
}

const taskState = (status: string): MarkState => (status === 'COMPLETED' ? 'done' : status === 'PENDING' ? 'watch' : status === 'WAIVED' ? 'neutral' : 'later')
const taskMark = (t: Own['tasks'][number]): Mark => ({ id: t.code, label: t.title, state: taskState(t.status), stateText: TASK_LABEL[t.status] ?? t.status, row: taskRowId(t.code) })

/** Every step, done or not; a step that is not needed is left out so it cannot read as undone. */
export const taskRingPicture = (tasks: Own['tasks']): PictureData => ({ kind: 'ring', title: 'Checklist', marks: tasks.filter((t) => t.status !== 'WAIVED').map(taskMark) })

export const taskRailPicture = (tasks: Own['tasks']): PictureData => ({
  kind: 'rail', title: 'Due dates', marks: tasks.flatMap((t): Mark[] => (t.dueDate ? [{ ...taskMark(t), date: t.dueDate }] : [])),
})

export const taskPoints = (tasks: Own['tasks']): Point[] =>
  showMePoints(tasks.filter((t) => t.status === 'PENDING').map((t) => ({ markId: t.code, kind: 'next' as const, name: t.title, date: t.dueDate ?? undefined })))

/** A stepper for each version sent: sent, reviewed, and what came of it. */
export function documentStepsPicture(documents: Own['documents']): PictureData {
  return {
    kind: 'steps', title: 'What happened to each version',
    marks: documents.flatMap((d) => d.versions.flatMap((v): Mark[] => {
      const group = `${d.title}, version ${v.version}`
      const row = versionRowId(v.id)
      const outcome: MarkState = v.status === 'ACCEPTED' ? 'done' : v.status === 'REPLACE_REQUESTED' ? 'bad' : 'later'
      return [
        { id: `${v.id}-sent`, group, row, label: 'Sent', date: dayOf(v.submittedAtUtc), state: 'done', stateText: 'Done' },
        { id: `${v.id}-reviewed`, group, row, label: 'Reviewed', date: v.reviewedAtUtc ? dayOf(v.reviewedAtUtc) : undefined, state: v.reviewedAtUtc ? 'done' : 'current', stateText: v.reviewedAtUtc ? 'Done' : 'Waiting' },
        { id: `${v.id}-outcome`, group, row, label: 'Outcome', state: outcome, stateText: outcome === 'later' ? '' : v.statusLabel },
      ]
    })),
  }
}

export function partyTilesPicture(parties: ApplicantWorkspace['parties']): PictureData {
  return {
    kind: 'tiles', title: 'Each person you invited',
    marks: parties.map((p): Mark => ({
      id: p.id, label: p.kindLabel, state: p.status === 'ACCEPTED' ? 'good' : p.status === 'PENDING' ? 'watch' : 'neutral', stateText: p.progress, row: partyRowId(p.id),
    })),
  }
}

export function statusTimelinePicture(events: Own['timeline']): PictureData {
  return {
    kind: 'timeline', title: 'What has been reported',
    marks: events.map((e): Mark => ({ id: `${e.status}-${e.observedAtUtc}`, label: e.label, date: dayOf(e.observedAtUtc), state: 'done', stateText: e.source, row: eventRowId(e.status, e.observedAtUtc) })),
  }
}

const latest = (d: Own['documents'][number]) => d.versions[0]?.status

/** Documents accepted, of those asked for. */
export function acceptedRingPicture(documents: Own['documents']): PictureData {
  const open = new Set(needsCorrection(documents).map((d) => d.requirementCode))
  return {
    kind: 'ring', title: 'Documents accepted',
    marks: documents.map((d): Mark => ({
      id: d.requirementCode, label: d.title, state: latest(d) === 'ACCEPTED' ? 'done' : open.has(d.requirementCode) ? 'bad' : 'later',
      stateText: d.versions[0]?.statusLabel ?? 'Nothing sent yet', row: open.has(d.requirementCode) ? fixRowId(d.requirementCode) : undefined,
    })),
  }
}

export const correctionPoints = (documents: Own['documents']): Point[] => needsCorrection(documents).map((d) => ({ markId: d.requirementCode, text: `${d.title} was asked for again.` }))

export function messageTimelinePicture(messages: ApplicantWorkspace['messages']): PictureData {
  return {
    kind: 'timeline', title: 'Messages by date',
    marks: messages.map((m, i): Mark => ({ id: String(i), label: m.title, date: dayOf(m.createdAtUtc), state: m.kind === 'DECISION' ? 'watch' : 'done', stateText: m.kindLabel, row: messageRowId(i) })),
  }
}

export function signerTilesPicture(signatures: Own['signatures']): PictureData {
  return {
    kind: 'tiles', title: 'Who has signed',
    marks: signatures.map((s, i): Mark => ({
      id: String(i), label: s.signer, state: s.status === 'SIGNED' ? 'done' : s.status === 'DECLINED' ? 'bad' : 'later', stateText: s.statusLabel, row: signerRowId(i),
    })),
  }
}

/** Each part is one fee, sized by the server's amount. No total is worked out. */
export function feeSplitPicture(fees: ApplicantWorkspace['fees']): PictureData {
  return {
    kind: 'split', title: 'Fees and deposit',
    marks: fees.map((f): Mark => ({
      id: f.code, label: f.title, value: f.amount, valueText: money(f.amount, f.currency), state: f.state === 'PAID' ? 'done' : f.state === 'DUE' ? 'watch' : 'later',
      stateText: FEE_STATE_LABEL[f.state] ?? f.state, row: feeRowId(f.code),
    })),
  }
}

export const TRANSITION_FLOW: PictureData = {
  kind: 'flow', title: 'From lease to Campus Living',
  marks: ['Lease signed', 'Invitation issued', 'Your Campus Living account', 'Move in'].map((label, i) => ({ id: String(i), label })),
}
