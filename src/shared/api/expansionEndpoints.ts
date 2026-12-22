/** Typed calls for shared actions, pricing, collections, turns and maintenance. Every write returns the whole refreshed record or page. */
import { http } from '../auth/instance'
import type {
  ActionCollaborationData, ApprovalInboxData, CollectionCaseRequest, ConcessionRequest, Envelope, MaintenanceData, PricingData, RateChangeRequest, ResidentCollectionsData, ShareRecipientData,
  ShareRequest, ShareResultData, TriageRequest, TurnBoardData, WriteOffRequestBody, FollowThroughData, TeamQueueData, SnapshotListData, SnapshotDetailData, SnapshotCreateRequest, DemoDateData, TurnMoveOutsData } from './types'

export const getCollaboration = (actionId: string, signal?: AbortSignal) => http.get<Envelope<ActionCollaborationData>>(`/actions/${actionId}/collaboration`, { signal })
export const setActionKind = (actionId: string, kindCode: string) => http.put<Envelope<ActionCollaborationData>>(`/actions/${actionId}/kind`, { kindCode })
export const addParticipant = (actionId: string, userId: string, roleCode: string) => http.post<Envelope<ActionCollaborationData>>(`/actions/${actionId}/participants`, { userId, roleCode })
export const removeParticipant = (actionId: string, userId: string) => http.delete<Envelope<ActionCollaborationData>>(`/actions/${actionId}/participants/${userId}`)
export const addChecklistItem = (actionId: string, text: string) => http.post<Envelope<ActionCollaborationData>>(`/actions/${actionId}/checklist`, { text })
export const setChecklistItem = (actionId: string, itemId: string, isDone: boolean) => http.patch<Envelope<ActionCollaborationData>>(`/actions/${actionId}/checklist/${itemId}`, { isDone })
export const escalateAction = (actionId: string, reasonCode: string) => http.post<Envelope<ActionCollaborationData>>(`/actions/${actionId}/escalate`, { reasonCode })
export const mentionOnAction = (actionId: string, userIds: string[]) => http.post<Envelope<ActionCollaborationData>>(`/actions/${actionId}/mentions`, { userIds })
/** With the link about to be sent, each person says whether they can see it. */
export const listShareRecipients = (route?: string, signal?: AbortSignal) => http.get<Envelope<ShareRecipientData[]>>('/shares/recipients', { query: { route }, signal })
export const sharePage = (body: ShareRequest) => http.post<Envelope<ShareResultData>>('/shares', body)
export const getApprovals = (signal?: AbortSignal) => http.get<Envelope<ApprovalInboxData>>('/approvals', { signal })

export const getPricing = (propertyId: string, signal?: AbortSignal) => http.get<Envelope<PricingData>>('/pricing/floor-plans', { query: { propertyId }, signal })
export const proposeRate = (body: RateChangeRequest) => http.post<Envelope<PricingData>>('/pricing/rate-changes', body)
export const decideRate = (id: string, approve: boolean) => http.post<Envelope<PricingData>>(`/pricing/rate-changes/${id}/decide`, { approve })
export const withdrawRate = (id: string) => http.post<Envelope<PricingData>>(`/pricing/rate-changes/${id}/withdraw`, {})
export const startConcession = (body: ConcessionRequest) => http.post<Envelope<PricingData>>('/pricing/concessions', body)
export const endConcession = (id: string) => http.post<Envelope<PricingData>>(`/pricing/concessions/${id}/end`, {})

export const getCollections = (propertyId: string, signal?: AbortSignal) => http.get<Envelope<ResidentCollectionsData>>('/collections', { query: { propertyId }, signal })
export const setCollectionCase = (accountId: string, body: CollectionCaseRequest) => http.put<Envelope<ResidentCollectionsData>>(`/collections/accounts/${accountId}/case`, body)
export const requestWriteOff = (accountId: string, body: WriteOffRequestBody) => http.post<Envelope<ResidentCollectionsData>>(`/collections/accounts/${accountId}/write-offs`, body)
export const decideWriteOff = (id: string, approve: boolean) => http.post<Envelope<ResidentCollectionsData>>(`/collections/write-offs/${id}/decide`, { approve })

export const getTurnBoard = (propertyId: string, signal?: AbortSignal) => http.get<Envelope<TurnBoardData>>('/turns/board', { query: { propertyId }, signal })
export const getTurnMoveOuts = (propertyId: string, signal?: AbortSignal) => http.get<Envelope<TurnMoveOutsData>>('/turns/move-outs', { query: { propertyId }, signal })
export const advanceTurn = (id: string) => http.post<Envelope<TurnBoardData>>(`/turns/${id}/advance`, {})
export const failTurnInspection = (id: string) => http.post<Envelope<TurnBoardData>>(`/turns/${id}/fail-inspection`, {})
export const setTurnVendor = (id: string, vendorCode: string) => http.put<Envelope<TurnBoardData>>(`/turns/${id}/vendor`, { vendorCode })
export const raiseDamageCharge = (id: string, amount: number) => http.post<Envelope<TurnBoardData>>(`/turns/${id}/damage-charge`, { amount })

/** `repairMonths` (12, 24 or 36) is the window of repairs summed; the page says which it used. Writes take it too, so the refreshed page keeps the person's window. */
export const getMaintenance = (propertyId: string, signal?: AbortSignal, repairMonths?: number) => http.get<Envelope<MaintenanceData>>('/maintenance', { query: { propertyId, repairMonths }, signal })
export const triageWorkOrder = (id: string, body: TriageRequest, repairMonths?: number) => http.put<Envelope<MaintenanceData>>(`/maintenance/work-orders/${id}/triage`, body, { query: { repairMonths } })
export const completePreventive = (id: string, repairMonths?: number) => http.post<Envelope<MaintenanceData>>(`/maintenance/preventive/${id}/complete`, {}, { query: { repairMonths } })

export const getFollowThrough = (actionId: string, signal?: AbortSignal) => http.get<Envelope<FollowThroughData>>(`/actions/${actionId}/follow-through`, { signal })
export const setActionMeasure = (actionId: string, measureCode: string) => http.put<Envelope<FollowThroughData>>(`/actions/${actionId}/measure`, { measureCode })
export const offerHandoff = (actionId: string, userId: string, note?: string) => http.post<Envelope<FollowThroughData>>(`/actions/${actionId}/handoffs`, { userId, note })
export const decideHandoff = (id: string, accept: boolean) => http.post<Envelope<FollowThroughData>>(`/actions/handoffs/${id}/decide`, { accept })
export const askForInformation = (actionId: string, userId: string, question: string) => http.post<Envelope<FollowThroughData>>(`/actions/${actionId}/requests`, { userId, question })
export const answerRequest = (id: string, answer: string) => http.post<Envelope<FollowThroughData>>(`/actions/requests/${id}/answer`, { answer })
export const setActionTeam = (actionId: string, roleCode: string) => http.put<Envelope<FollowThroughData>>(`/actions/${actionId}/team`, { roleCode })
export const claimAction = (actionId: string) => http.post<Envelope<FollowThroughData>>(`/actions/${actionId}/claim`, {})
export const getTeamQueue = (signal?: AbortSignal) => http.get<Envelope<TeamQueueData>>('/actions/team-queue', { signal })

export const listSnapshots = (signal?: AbortSignal) => http.get<Envelope<SnapshotListData>>('/snapshots', { signal })
export const getSnapshot = (id: string, signal?: AbortSignal) => http.get<Envelope<SnapshotDetailData>>(`/snapshots/${id}`, { signal })
export const createSnapshot = (body: SnapshotCreateRequest) => http.post<Envelope<SnapshotDetailData>>('/snapshots', body)
export const decideSnapshot = (id: string, decision: 'approve' | 'discard') => http.post<Envelope<SnapshotListData>>(`/snapshots/${id}/${decision}`, {})

export const getDemoDate = (signal?: AbortSignal) => http.get<Envelope<DemoDateData>>('/demo/date', { signal })
export const setDemoDate = (date: string | null) => http.put<Envelope<DemoDateData>>('/demo/date', { date: date ?? undefined })
