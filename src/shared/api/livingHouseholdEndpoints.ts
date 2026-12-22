import { http } from '../auth/instance'
import type { AddHouseholdTaskRequest, Envelope, HouseholdWorkspace, SaveHouseholdArrivalRequest, SaveHouseholdCardRequest, SaveHouseholdObservationRequest } from './types'

/** A roommate's pages (LVP3). There is no person identifier: the household is the token's own. Every write answers with the refreshed workspace. */
const BASE = '/living/household-member'
type Workspace = Envelope<HouseholdWorkspace>
const id = encodeURIComponent

export const getHouseholdWorkspace = (signal?: AbortSignal) => http.get<Workspace>(`${BASE}/workspace`, { signal })
export const addHouseholdTask = (body: AddHouseholdTaskRequest) => http.post<Workspace>(`${BASE}/tasks`, body)
export const completeHouseholdTask = (taskId: string) => http.post<Workspace>(`${BASE}/tasks/${id(taskId)}/done`, undefined)
export const addHouseholdTaskNote = (taskId: string, text: string) => http.post<Workspace>(`${BASE}/tasks/${id(taskId)}/notes`, { text })
export const saveHouseholdArrival = (body: SaveHouseholdArrivalRequest) => http.put<Workspace>(`${BASE}/arrival`, body)
export const saveHouseholdObservation = (areaCode: string, body: SaveHouseholdObservationRequest) => http.put<Workspace>(`${BASE}/observations/${id(areaCode)}`, body)
export const replyHouseholdBooking = (bookingId: string, coming: boolean) => http.post<Workspace>(`${BASE}/bookings/${id(bookingId)}/reply`, { coming })
export const saveHouseholdCard = (body: SaveHouseholdCardRequest) => http.put<Workspace>(`${BASE}/card`, body)
export const leaveHousehold = () => http.post<Workspace>(`${BASE}/leave`, undefined)
export const returnToHousehold = () => http.post<Workspace>(`${BASE}/return`, undefined)
