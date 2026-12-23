import { http } from '../auth/instance'
import type { Envelope, PlanAcceptData, PlanAcceptRequest, PlanData, PlannerList, PlanRequest, PredictionList, ProcessTimeData, ValueRecordData } from './types'

export const getPlanners = (signal?: AbortSignal) => http.get<Envelope<PlannerList>>('/planners', { signal })
export const proposePlan = (code: string, body: PlanRequest) => http.post<Envelope<PlanData>>(`/planners/${encodeURIComponent(code)}/propose`, body)
export const acceptPlan = (code: string, body: PlanAcceptRequest) => http.post<Envelope<PlanAcceptData>>(`/planners/${encodeURIComponent(code)}/accept`, body)
export const getProcessTime = (propertyId: string | undefined, signal?: AbortSignal) => http.get<Envelope<ProcessTimeData>>('/process-time', { query: { propertyId }, signal })
export const getPredictions = (signal?: AbortSignal) => http.get<Envelope<PredictionList>>('/predictions', { signal })
export const getValueRecord = (signal?: AbortSignal) => http.get<Envelope<ValueRecordData>>('/value-record', { signal })
export const refreshValueRecord = () => http.post<Envelope<ValueRecordData>>('/value-record/refresh', {})
