import { http } from '../auth/instance'
import type {
  Envelope, SelfGuidedData, TourCheckInRequest, TourCloseoutRequest, TourCredentialRequest, TourDay, TourExceptionCloseRequest, TourExceptionRequest, TourHostRequest, TourMessageRequest, TourMoveRequest,
  TourOutcomeRequest, TourReadinessRequest, TourWalkInRequest,
} from './types'

/** The tour coordinator's day. The person is the token; the server limits every record to their assigned properties, and every write answers with the refreshed day. */
const DAY = '/leasing/team/tour-day'
const id = encodeURIComponent
const tour = (bookingId: string) => `${DAY}/tours/${id(bookingId)}`
type Day = Envelope<TourDay>

export const getTourDay = (date: string, signal?: AbortSignal) => http.get<Day>(date ? `${DAY}?date=${id(date)}` : DAY, { signal })
export const checkInTour = (bookingId: string, body: TourCheckInRequest) => http.post<Day>(`${tour(bookingId)}/check-in`, body)
export const addWalkIn = (body: TourWalkInRequest) => http.post<Day>(`${DAY}/walk-ins`, body)
export const assignTourHost = (bookingId: string, body: TourHostRequest) => http.post<Day>(`${tour(bookingId)}/host`, body)
export const recordTourDayOutcome = (bookingId: string, body: TourOutcomeRequest) => http.post<Day>(`${tour(bookingId)}/outcome`, body)
export const changeTourCredential = (bookingId: string, body: TourCredentialRequest) => http.post<Day>(`${tour(bookingId)}/credential`, body)
export const saveTourReadiness = (body: TourReadinessRequest) => http.put<Day>(`${DAY}/readiness`, body)
export const recordTourMessage = (bookingId: string, body: TourMessageRequest) => http.post<Day>(`${tour(bookingId)}/messages`, body)
export const moveTourBooking = (bookingId: string, body: TourMoveRequest) => http.post<Day>(`${tour(bookingId)}/move`, body)
export const raiseTourException = (bookingId: string, body: TourExceptionRequest) => http.post<Day>(`${tour(bookingId)}/exceptions`, body)
export const closeTourException = (exceptionId: string, body: TourExceptionCloseRequest) => http.post<Day>(`${DAY}/exceptions/${id(exceptionId)}/close`, body)
export const closeTourDay = (body: TourCloseoutRequest) => http.post<Day>(`${DAY}/closeout`, body)
export const getSelfGuided = (signal?: AbortSignal) => http.get<Envelope<SelfGuidedData>>('/leasing/me/self-guided', { signal })
