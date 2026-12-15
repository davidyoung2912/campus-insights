import type { FamilyInvitationRow } from '../../../shared/api/types'

/** The relationships that can be offered, as the server's catalogue words them (Domain/ConstituentCatalog.cs, family rows). */
export const FAMILY_OFFERS = [
  { value: 'GUARANTOR', label: 'Guarantor' },
  { value: 'PAYER', label: 'Authorized payer' },
  { value: 'EMERGENCY', label: 'Emergency contact' },
] as const

export interface OfferForm { residentAccountCode: string; relationshipCode: string; inviteeEmail: string }

/** Problems with the offer form, by field. The server checks the same things and also that the resident exists. */
export function offerProblems(f: OfferForm): Record<string, string> {
  const out: Record<string, string> = {}
  if (!f.residentAccountCode.trim()) out.residentAccountCode = "Enter the resident's account code."
  if (!FAMILY_OFFERS.some((o) => o.value === f.relationshipCode)) out.relationshipCode = 'Choose a relationship.'
  const e = f.inviteeEmail.trim()
  if (!/^[^\s@]+@[^\s@]+\.[^\s@]+$/.test(e) || e.length > 200) out.inviteeEmail = 'Enter a valid email address.'
  return out
}

/** The address to give the invitee, on this site. Nothing is emailed. */
export const inviteLink = (origin: string, relativeLink: string): string => origin.replace(/\/+$/, '') + relativeLink

export const statusLabel = (s: FamilyInvitationRow['status']): string =>
  ({ PENDING: 'Open', ACCEPTED: 'Accepted', EXPIRED: 'Expired', REVOKED: 'Revoked' })[s]

/** What revoking does to a row: a pending invitation is withdrawn, an accepted one ends the relationship, anything else cannot be revoked. */
export function revokeAction(s: FamilyInvitationRow['status']): { label: string; effect: string } | null {
  if (s === 'PENDING') return { label: 'Withdraw', effect: 'The link stops working.' }
  if (s === 'ACCEPTED') return { label: 'End relationship', effect: 'The person loses access to this resident and is signed out.' }
  return null
}
