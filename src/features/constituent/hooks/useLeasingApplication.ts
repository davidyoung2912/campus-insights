import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import {
  askAboutApplication, getApplicantWorkspace, getPartyWorkspace, inviteApplicationParty, payApplicationFee, removeApplicationParty, reportApplicantSignature, reportPartyIdentity,
  reportPartySignature, reviewPartyDocument, savePartyDetails, sendPartyDocument, startPartyIdentity, reportApplicationStatus, reportIdentity, reviewApplicationDocument, saveApplicationDetails, sendApplicationDocument, startIdentityCheck, submitApplication,
} from '../../../shared/api/leasingApplicationEndpoints'
import { queryKeys } from '../../../shared/api/queryKeys'
import type { ApplicantWorkspace, ApplicationDetailsRequest, Envelope, PartyWorkspace } from '../../../shared/api/types'
import { useSession } from '../../../shared/auth/useSession'

/** The key is owned by the signed-in person, so another person never reads it from the cache. */
function useOwnKey() {
  const userId = useSession()?.user.userId ?? ''
  return [...queryKeys.constituent({ userId, persona: null }, 'leasing'), 'application'] as const
}

export function useApplicantWorkspace() {
  const key = useOwnKey()
  return useQuery({ queryKey: key, queryFn: ({ signal }) => getApplicantWorkspace(signal), retry: false, staleTime: 0 })
}

/** Every write answers with the refreshed workspace, which replaces the cached one. */
function useWrite<V>(fn: (v: V) => Promise<Envelope<ApplicantWorkspace>>) {
  const qc = useQueryClient()
  const key = useOwnKey()
  return useMutation({ mutationFn: fn, onSuccess: (r) => qc.setQueryData(key, r) })
}

export const useSaveDetails = () => useWrite((b: ApplicationDetailsRequest) => saveApplicationDetails(b))
export const useStartIdentity = () => useWrite(() => startIdentityCheck())
export const useReportIdentity = () => useWrite((state: string) => reportIdentity(state))
export const useSendDocument = () => useWrite((v: { requirementCode: string; sampleCode: string }) => sendApplicationDocument(v.requirementCode, v.sampleCode))
export const useReviewDocument = () => useWrite((v: { documentId: string; outcome: string; reasonCode: string | null }) => reviewApplicationDocument(v.documentId, v.outcome, v.reasonCode))
export const useSubmitApplication = () => useWrite(() => submitApplication())
export const useReportStatus = () => useWrite((status: string) => reportApplicationStatus(status))
export const useAskAboutApplication = () => useWrite((v: { topic: string; note: string | null }) => askAboutApplication(v.topic, v.note))

/** The link is returned once, so it lives only in this mutation's result; the workspace is read again to show the invitation. */
export function useInviteParty() {
  const qc = useQueryClient()
  const key = useOwnKey()
  return useMutation({ mutationFn: (v: { kind: string; email: string }) => inviteApplicationParty(v.kind, v.email), onSuccess: () => qc.invalidateQueries({ queryKey: key }) })
}
export const useRemoveParty = () => useWrite((partyId: string) => removeApplicationParty(partyId))
export const usePayFee = () => useWrite((feeCode: string) => payApplicationFee(feeCode))
export const useSign = () => useWrite((outcome: string) => reportApplicantSignature(outcome))

function usePartyKey() {
  const userId = useSession()?.user.userId ?? ''
  return [...queryKeys.constituent({ userId, persona: null }, 'leasing'), 'party'] as const
}

export function usePartyWorkspace() {
  const key = usePartyKey()
  return useQuery({ queryKey: key, queryFn: ({ signal }) => getPartyWorkspace(signal), retry: false, staleTime: 0 })
}

function usePartyWrite<V>(fn: (v: V) => Promise<Envelope<PartyWorkspace>>) {
  const qc = useQueryClient()
  const key = usePartyKey()
  return useMutation({ mutationFn: fn, onSuccess: (r) => qc.setQueryData(key, r) })
}

export const useStartPartyIdentity = () => usePartyWrite(() => startPartyIdentity())
export const useReportPartyIdentity = () => usePartyWrite((state: string) => reportPartyIdentity(state))
export const useSavePartyDetails = () => usePartyWrite((applicantType: string) => savePartyDetails(applicantType))
export const useSendPartyDocument = () => usePartyWrite((v: { requirementCode: string; sampleCode: string }) => sendPartyDocument(v.requirementCode, v.sampleCode))
export const useReviewPartyDocument = () => usePartyWrite((v: { documentId: string; outcome: string; reasonCode: string | null }) => reviewPartyDocument(v.documentId, v.outcome, v.reasonCode))
export const useSignAsParty = () => usePartyWrite((outcome: string) => reportPartySignature(outcome))
