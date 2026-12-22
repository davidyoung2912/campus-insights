import { http } from '../auth/instance'
import type {
  AddDeskCallbackRequest, AddDeskHandoffRequest, AddDeskNoticeFlagRequest, AddDeskPackageRequest, AddDeskQuestionRequest, AddDeskRequestCommentRequest, DeskLookup, DeskWorkspace, Envelope,
} from './types'

/** The front desk's pages (LVP4). The property is the token's own assignment. Every write answers with the refreshed workspace; a lookup is logged. */
const BASE = '/living/team/desk'
type Workspace = Envelope<DeskWorkspace>
const id = encodeURIComponent

export const getDeskWorkspace = (signal?: AbortSignal) => http.get<Workspace>(`${BASE}/workspace`, { signal })
export const lookupDeskResident = (term: string) => http.post<Envelope<DeskLookup>>(`${BASE}/lookup`, { term })
export const addDeskPackage = (body: AddDeskPackageRequest) => http.post<Workspace>(`${BASE}/packages`, body)
export const releaseDeskPackage = (packageId: string, pickupCode: string) => http.post<Workspace>(`${BASE}/packages/${id(packageId)}/release`, { pickupCode })
export const resolveDeskPackageIssue = (issueId: string, reply: string) => http.post<Workspace>(`${BASE}/package-issues/${id(issueId)}/resolve`, { reply })
export const checkDeskGuest = (passCode: string) => http.post<Workspace>(`${BASE}/guests/check`, { passCode })
export const addDeskQuestion = (body: AddDeskQuestionRequest) => http.post<Workspace>(`${BASE}/questions`, body)
export const closeDeskQuestion = (questionId: string) => http.post<Workspace>(`${BASE}/questions/${id(questionId)}/close`, undefined)
export const addDeskRequestComment = (requestId: string, body: AddDeskRequestCommentRequest) => http.post<Workspace>(`${BASE}/requests/${id(requestId)}/comments`, body)
export const addDeskNoticeFlag = (body: AddDeskNoticeFlagRequest) => http.post<Workspace>(`${BASE}/notice-flags`, body)
export const arriveDeskBooking = (bookingId: string) => http.post<Workspace>(`${BASE}/bookings/${id(bookingId)}/arrive`, undefined)
export const releaseDeskBooking = (bookingId: string) => http.post<Workspace>(`${BASE}/bookings/${id(bookingId)}/release`, undefined)
export const addDeskCallback = (body: AddDeskCallbackRequest) => http.post<Workspace>(`${BASE}/callbacks`, body)
export const setDeskCallbackOutcome = (callbackId: string, outcome: string) => http.post<Workspace>(`${BASE}/callbacks/${id(callbackId)}/outcome`, { outcome })
export const addDeskHandoff = (body: AddDeskHandoffRequest) => http.post<Workspace>(`${BASE}/handoffs`, body)
export const acknowledgeDeskHandoff = (handoffId: string) => http.post<Workspace>(`${BASE}/handoffs/${id(handoffId)}/acknowledge`, undefined)
