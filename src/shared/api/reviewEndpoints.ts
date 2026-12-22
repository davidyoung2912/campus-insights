/** Typed calls for the review pages. A write returns the whole refreshed page. */
import { http } from '../auth/instance'
import type {
  Envelope, ReviewActionRequest, ReviewBulkData, ReviewBulkRequest, ReviewData, ReviewEvidenceRequest, ReviewLineRequest, ReviewRowDetail, ReviewSummary,
} from './types'

export const listReviews = (signal?: AbortSignal) => http.get<Envelope<ReviewSummary[]>>('/reviews', { signal })
export const getReview = (code: string, propertyId: string | undefined, signal?: AbortSignal, measure?: string) => http.get<Envelope<ReviewData>>(`/reviews/${encodeURIComponent(code)}`, { query: { propertyId, measure }, signal })
export const actOnReview = (code: string, actionCode: string, body: ReviewActionRequest) => http.post<Envelope<ReviewData>>(`/reviews/${encodeURIComponent(code)}/actions/${encodeURIComponent(actionCode)}`, body)
export const actOnReviewRows = (code: string, actionCode: string, body: ReviewBulkRequest) =>
  http.post<Envelope<ReviewBulkData>>(`/reviews/${encodeURIComponent(code)}/actions/${encodeURIComponent(actionCode)}/bulk`, body)
export const getReviewRowDetail = (code: string, rowRef: string, propertyId: string | undefined, signal?: AbortSignal) =>
  http.get<Envelope<ReviewRowDetail>>(`/reviews/${encodeURIComponent(code)}/rows/${encodeURIComponent(rowRef)}/detail`, { query: { propertyId }, signal })
const record = (code: string, recordId: string) => `/reviews/${encodeURIComponent(code)}/records/${encodeURIComponent(recordId)}`
export const addReviewLine = (code: string, recordId: string, body: ReviewLineRequest) => http.post<Envelope<ReviewRowDetail>>(`${record(code, recordId)}/lines`, body)
export const removeReviewLine = (code: string, recordId: string, lineId: string) => http.delete<Envelope<ReviewRowDetail>>(`${record(code, recordId)}/lines/${encodeURIComponent(lineId)}`)
export const addReviewEvidence = (code: string, recordId: string, body: ReviewEvidenceRequest) => http.post<Envelope<ReviewRowDetail>>(`${record(code, recordId)}/evidence`, body)
export const getReviewWorkbook = (code: string, propertyId: string | undefined, measure?: string) => http.getBlob(`/reviews/${encodeURIComponent(code)}/workbook`, { query: { propertyId, measure } })
export const getActionCalendar = () => http.getBlob('/actions/calendar')
