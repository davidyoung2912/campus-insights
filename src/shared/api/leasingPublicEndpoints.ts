import { http } from '../auth/instance'
import type { CreateLeasingLeadRequest, CreateLeasingQuestionRequest, CreateTourRequest, Envelope, RescheduleTourRequest, TourBookingData, TourOffer, LeadChallengeData, LeasingAnswerList, LeasingLeadReceipt, LeasingQuestionReceipt, LeasingPropertyDetail, LeasingPublicList, PublicLandingPage, ListingFee } from './types'

/** Campus Leasing's public pages need no sign-in: a prospect is not a person with an account. Nothing here is stored in the browser. */
export const listLeasingProperties = (signal?: AbortSignal) => http.get<Envelope<LeasingPublicList>>('/leasing/public/properties', { anonymous: true, signal })
export const getLeasingProperty = (propertyId: string, signal?: AbortSignal) =>
  http.get<Envelope<LeasingPropertyDetail>>(`/leasing/public/properties/${encodeURIComponent(propertyId)}`, { anonymous: true, signal })
export const getLeasingLeadChallenge = (signal?: AbortSignal) => http.get<Envelope<LeadChallengeData>>('/leasing/public/lead-challenge', { anonymous: true, signal })
export const createLeasingLead = (body: CreateLeasingLeadRequest) => http.post<Envelope<LeasingLeadReceipt>>('/leasing/public/leads', body, { anonymous: true })
export const getLeasingLandingPage = (code: string, signal?: AbortSignal) =>
  http.get<Envelope<PublicLandingPage>>(`/leasing/public/landing/${encodeURIComponent(code)}`, { anonymous: true, signal })
export const listLeasingAnswers = (signal?: AbortSignal) => http.get<Envelope<LeasingAnswerList>>('/leasing/public/answers', { anonymous: true, signal })
export const createLeasingQuestion = (body: CreateLeasingQuestionRequest) => http.post<Envelope<LeasingQuestionReceipt>>('/leasing/public/questions', body, { anonymous: true })
export const listLeasingTourSlots = (propertyId: string, signal?: AbortSignal) =>
  http.get<Envelope<TourOffer>>(`/leasing/public/properties/${encodeURIComponent(propertyId)}/tour-slots`, { anonymous: true, signal })
export const createLeasingTour = (body: CreateTourRequest) => http.post<Envelope<TourBookingData>>('/leasing/public/tours', body, { anonymous: true })
export const findLeasingTour = (reference: string, email: string) =>
  http.post<Envelope<TourBookingData>>(`/leasing/public/tours/${encodeURIComponent(reference)}/find`, { email }, { anonymous: true })
export const rescheduleLeasingTour = (reference: string, body: RescheduleTourRequest) =>
  http.post<Envelope<TourBookingData>>(`/leasing/public/tours/${encodeURIComponent(reference)}/reschedule`, body, { anonymous: true })
export const cancelLeasingTour = (reference: string, email: string) =>
  http.post<Envelope<TourBookingData>>(`/leasing/public/tours/${encodeURIComponent(reference)}/cancel`, { email }, { anonymous: true })
export const getLeasingListingFees = (propertyId: string, signal?: AbortSignal) =>
  http.get<Envelope<ListingFee[]>>(`/leasing/public/properties/${encodeURIComponent(propertyId)}/fees`, { signal })
