import { http } from '../auth/instance'
import type {
  AddLivingManagerClosureRequest, AddLivingManagerDutyRequest, AddLivingManagerEntryRequest, AddLivingManagerEventRequest, AddLivingManagerUpdateRequest, Envelope, LivingManagerWorkspace,
} from './types'

/** The community manager's routes (LVP6). Every call names the chosen property, or none for the manager's first one, and every write answers with the refreshed workspace. */
const BASE = '/living/team/manager'
const id = encodeURIComponent
type Workspace = Envelope<LivingManagerWorkspace>
const at = (propertyId: string | undefined) => ({ query: { propertyId } })
const post = (propertyId: string | undefined, path: string, body?: unknown) => http.post<Workspace>(`${BASE}${path}`, body, at(propertyId))

export const getLivingManagerWorkspace = (propertyId?: string, signal?: AbortSignal) => http.get<Workspace>(`${BASE}/workspace`, { ...at(propertyId), signal })
export const downloadLivingManagerMeasures = (propertyId?: string) => http.getBlob(`${BASE}/export`, at(propertyId))
export const addLivingManagerEntry = (p: string | undefined, body: AddLivingManagerEntryRequest) => post(p, '/directory', body)
export const approveLivingManagerEntry = (p: string | undefined, entryId: string) => post(p, `/directory/${id(entryId)}/approve`)
export const addLivingManagerEvent = (p: string | undefined, body: AddLivingManagerEventRequest) => post(p, '/events', body)
export const cancelLivingManagerEvent = (p: string | undefined, eventId: string) => post(p, `/events/${id(eventId)}/cancel`)
export const addLivingManagerClosure = (p: string | undefined, body: AddLivingManagerClosureRequest) => post(p, '/closures', body)
export const endLivingManagerClosure = (p: string | undefined, closureId: string) => post(p, `/closures/${id(closureId)}/end`)
export const replyLivingManagerRecovery = (p: string | undefined, caseId: string, reply: string, close: boolean) => post(p, `/recovery/${id(caseId)}/reply`, { reply, close })
export const completeLivingManagerCallback = (p: string | undefined, callbackId: string) => post(p, `/callbacks/${id(callbackId)}/complete`)
export const addLivingManagerPulse = (p: string | undefined, question: string) => post(p, '/pulses', { question })
export const addLivingManagerDuty = (p: string | undefined, body: AddLivingManagerDutyRequest) => post(p, '/duties', body)
export const decideLivingManagerShiftRequest = (p: string | undefined, shiftId: string, decision: string) => post(p, `/shift-requests/${id(shiftId)}/decision`, { decision })
export const acknowledgeLivingManagerHandoff = (p: string | undefined, handoffId: string) => post(p, `/handoffs/${id(handoffId)}/acknowledge`)
export const decideLivingManagerAnnouncement = (p: string | undefined, announcementId: string, approve: boolean) => post(p, `/announcements/${id(announcementId)}/decision`, { approve })
export const setLivingManagerLifecycleRule = (p: string | undefined, ruleCode: string, paused: boolean) => http.put<Workspace>(`${BASE}/lifecycle/${id(ruleCode)}`, { paused }, at(p))
export const handLivingManagerFinding = (p: string | undefined, findingCode: string, owner: string) => post(p, `/findings/${id(findingCode)}/handoff`, { owner })
export const addLivingManagerUpdate = (p: string | undefined, body: AddLivingManagerUpdateRequest) => post(p, '/updates', body)
export const publishLivingManagerUpdate = (p: string | undefined, updateId: string) => post(p, `/updates/${id(updateId)}/publish`)
