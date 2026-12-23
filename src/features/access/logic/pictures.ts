/** The pictures of Access (docs/visual-pages-plan.md, VI5). Each says only what its response said. */
import { RAIL_ITEMS } from '../../../domain/pictures'
import type { AccessReviewItem, DelegationData, FamilyInvitationRow, VendorDirectoryData } from '../../../shared/api/types'
import type { Mark, MarkState, PictureData } from '../../../shared/visual/logic/model'
import { statusView } from './accessModel'
import { statusLabel } from './familyInvitations'

const day = (iso: string) => iso.slice(0, 10)
const byStart = (a: Mark, b: Mark) => (a.date ?? '').localeCompare(b.date ?? '')
const river = (title: string, marks: Mark[]): PictureData => ({ kind: 'river', title, marks: marks.slice(0, RAIL_ITEMS).sort(byStart) })

const DELEGATION_STATES: Readonly<Record<string, MarkState>> = { REQUESTED: 'current', APPROVED: 'good', REJECTED: 'bad', REVOKED: 'bad', CANCELLED: 'neutral', EXPIRED: 'done' }

/** Temporary access from the day it was asked for to its last day. */
export function delegationRiver(items: readonly DelegationData[]): PictureData {
  return river(`Temporary access from request to last day, up to ${RAIL_ITEMS}`, items.map((d) => ({
    id: d.delegationId, label: `${d.delegateName}: ${d.scopeName}`, date: day(d.requestedAtUtc), end: day(d.expiresAtUtc),
    state: DELEGATION_STATES[d.statusCode] ?? 'neutral', stateText: statusView(d.statusCode).label,
  })))
}

/** Flagged grants first: granted, and where it has one, its end. */
export function grantRiver(items: readonly AccessReviewItem[]): PictureData {
  return river(`Grants, flagged first, up to ${RAIL_ITEMS}`, [...items].sort((a, b) => b.flags.length - a.flags.length).map((g) => ({
    id: g.grantId, label: `${g.userName}: ${g.scopeName}`, date: day(g.effectiveStartUtc), ...(g.effectiveEndUtc ? { end: day(g.effectiveEndUtc) } : {}),
    state: g.flags.length > 0 ? 'watch' : 'good', stateText: g.flags.length > 0 ? 'Flagged' : 'Not flagged',
    detail: [g.lastReviewedAtUtc ? `Last reviewed ${day(g.lastReviewedAtUtc)}` : 'Not reviewed'],
  })))
}

export function invitationRiver(rows: readonly FamilyInvitationRow[]): PictureData {
  return river(`Family invitations from sent to expiry, up to ${RAIL_ITEMS}`, rows.map((r) => ({
    id: r.id, label: `${r.relationshipName} for ${r.residentAccountCode}`, date: day(r.createdAtUtc), end: day(r.expiresAtUtc),
    state: r.status === 'ACCEPTED' ? 'done' : r.status === 'PENDING' ? 'current' : 'neutral', stateText: statusLabel(r.status),
  })))
}

/** Company documents with an expiry date, those ended or ending first. */
export function documentRail(data: Pick<VendorDirectoryData, 'vendors'>): PictureData {
  const docs = data.vendors.flatMap((v) => v.documents.flatMap((d) => (d.expiryDate ? [{ v, d, on: d.expiryDate }] : [])))
  return {
    kind: 'rail', title: `Company documents by expiry date, the earliest ${RAIL_ITEMS}`,
    marks: docs.sort((a, b) => a.on.localeCompare(b.on)).slice(0, RAIL_ITEMS).map(({ v, d, on }) => ({
      id: `${v.id}-${d.code}`, label: `${v.name}: ${d.title}`, date: on, stateText: d.stateLabel,
      state: d.state === 'EXPIRED' ? 'bad' : d.state === 'ENDING_SOON' ? 'watch' : 'good',
    })),
  }
}
