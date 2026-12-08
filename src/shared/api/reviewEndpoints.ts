/** Typed calls for the review pages. A write returns the whole refreshed page. */
import { http } from '../auth/instance'
import type { Envelope, ReviewActionRequest, ReviewData, ReviewSummary } from './types'

export const listReviews = (signal?: AbortSignal) => http.get<Envelope<ReviewSummary[]>>('/reviews', { signal })
export const getReview = (code: string, propertyId: string | undefined, signal?: AbortSignal) => http.get<Envelope<ReviewData>>(`/reviews/${encodeURIComponent(code)}`, { query: { propertyId }, signal })
export const actOnReview = (code: string, actionCode: string, body: ReviewActionRequest) => http.post<Envelope<ReviewData>>(`/reviews/${encodeURIComponent(code)}/actions/${encodeURIComponent(actionCode)}`, body)
export const getReviewWorkbook = (code: string, propertyId: string | undefined) => http.getBlob(`/reviews/${encodeURIComponent(code)}/workbook`, { query: { propertyId } })
export const getActionCalendar = () => http.getBlob('/actions/calendar')
