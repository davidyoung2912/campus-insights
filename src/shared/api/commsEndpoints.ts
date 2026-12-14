/** Typed calls for the staff side of Campus Living (CL7): resident communications. A send is never free text; the server picks the words from the template. */
import { http } from '../auth/instance'
import type { CommsSendRequest, CommsSendResult, Envelope, ResidentCommsData } from './types'

export const getResidentComms = (signal?: AbortSignal) => http.get<Envelope<ResidentCommsData>>('/resident-comms', { signal })
export const previewResidentComms = (body: CommsSendRequest) => http.post<Envelope<CommsSendResult>>('/resident-comms/preview', body)
export const sendResidentComms = (body: CommsSendRequest) => http.post<Envelope<CommsSendResult>>('/resident-comms/send', body)
export const decideResidentComms = (broadcastId: string, decision: 'APPROVE' | 'REJECT') =>
  http.post<Envelope<CommsSendResult>>(`/resident-comms/broadcasts/${broadcastId}/decision`, { decision })
export const withdrawResidentComms = (touchpointId: string) => http.post<void>(`/resident-comms/touchpoints/${touchpointId}/withdraw`)
