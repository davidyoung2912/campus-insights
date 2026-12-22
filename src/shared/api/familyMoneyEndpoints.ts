import { http } from '../auth/instance'
import type { Envelope, FamilyChargesData, FamilyPayResult } from './types'

/** The signed-in family member's own charges. There is no person identifier: "me" is whoever the token says. relationshipId is a public id. */
export const getFamilyCharges = (relationshipId?: string, signal?: AbortSignal) =>
  http.get<Envelope<FamilyChargesData>>('/family/charges', { query: { relationshipId }, signal })

/** The simulated payment page, confirmed or declined. The amount is the server's; nothing is sent to a payment provider. */
export const payFamilyCharge = (chargeId: string, outcome: 'APPROVE' | 'DECLINE', relationshipId?: string) =>
  http.post<Envelope<FamilyPayResult>>(`/family/charges/${chargeId}/pay`, { outcome }, { query: { relationshipId } })
