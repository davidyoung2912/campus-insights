import type { VendorAdminData } from '../../../shared/api/types'

export type VendorState = 'ACTIVE' | 'SUSPENDED' | 'EXPIRED'

/**
 * What the one action on a company or worker row does. A suspension is the only thing set by hand; an expired state follows from document or clearance dates and cannot be set, so an
 * expired row offers Suspend (to stop new work now) and a suspended one offers Reinstate (which returns it to whatever its dates say).
 */
export function vendorAction(state: VendorState): { label: string; next: 'ACTIVE' | 'SUSPENDED'; effect: string } {
  return state === 'SUSPENDED'
    ? { label: 'Reinstate', next: 'ACTIVE', effect: 'Removes the hand-set suspension. The state then follows the document and clearance dates.' }
    : { label: 'Suspend', next: 'SUSPENDED', effect: 'Blocks new Campus Crew work until reinstated. Work already accepted is not changed.' }
}

/** A short count line for a company row: documents that are ended, and workers who cannot take work. Counts only. */
export function vendorSummary(v: VendorAdminData): string {
  const ended = v.documents.filter((d) => d.state === 'EXPIRED').length
  const blocked = v.workers.filter((w) => !w.canBeAssigned).length
  return [`${v.workers.length} ${v.workers.length === 1 ? 'worker' : 'workers'}`, `${v.coverage.filter((c) => c.approved).length} approved ${v.coverage.filter((c) => c.approved).length === 1 ? 'property' : 'properties'}`,
    ended > 0 ? `${ended} ${ended === 1 ? 'document' : 'documents'} ended` : null, blocked > 0 ? `${blocked} not assignable` : null].filter(Boolean).join(', ')
}
