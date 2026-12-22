import { http } from '../auth/instance'
import type { AnnouncementDetail, AnnouncementList, AnnouncementRequest, DayBoard, DayCheckRequest, DayEntryRequest, DayPassRequest, Envelope, PlaceList, PlacePage, PlaceThreadHeader, PlaceThreadRequest } from './types'

/** Places, announcements and the site team's day (collaboration C4). The team apps have their own routes: one audience to an endpoint. */
export type TeamBase = '' | '/living/team' | '/leasing/team'

const id = encodeURIComponent
const query = (params: Record<string, string | undefined>) => {
  const q = Object.entries(params).filter((e): e is [string, string] => !!e[1]).map(([k, v]) => `${k}=${id(v)}`).join('&')
  return q ? `?${q}` : ''
}

export const listPlaces = (signal?: AbortSignal) => http.get<Envelope<PlaceList>>('/places', { signal })
export const getPlacePage = (kind: string, placeKey: string, signal?: AbortSignal) =>
  http.get<Envelope<PlacePage>>(`/places/page${query({ kind, placeId: kind === 'DUTY' ? undefined : placeKey, dutyCode: kind === 'DUTY' ? placeKey : undefined })}`, { signal })
export const getPlaceThread = (threadId: string, signal?: AbortSignal) => http.get<Envelope<PlaceThreadHeader>>(`/places/threads/${id(threadId)}`, { signal })
export const startPlaceThread = (body: PlaceThreadRequest) => http.post<Envelope<PlaceThreadHeader>>('/places/threads', body)
export const archivePlace = (placeId: string) => http.post<Envelope<PlacePage>>('/places/archive', { placeId })

export const listAnnouncements = (base: TeamBase, signal?: AbortSignal) => http.get<Envelope<AnnouncementList>>(`${base}/announcements`, { signal })
export const getAnnouncement = (base: TeamBase, announcementId: string, signal?: AbortSignal) => http.get<Envelope<AnnouncementDetail>>(`${base}/announcements/${id(announcementId)}`, { signal })
export const createAnnouncement = (body: AnnouncementRequest) => http.post<Envelope<AnnouncementDetail>>('/announcements', body)
export const decideAnnouncement = (announcementId: string, approve: boolean) => http.post<Envelope<AnnouncementDetail>>(`/announcements/${id(announcementId)}/decision`, { approve })
export const remindAnnouncement = (announcementId: string) => http.post<Envelope<AnnouncementDetail>>(`/announcements/${id(announcementId)}/remind`, {})
export const withdrawAnnouncement = (announcementId: string) => http.post<Envelope<AnnouncementDetail>>(`/announcements/${id(announcementId)}/withdraw`, {})
export const answerAnnouncementQuestion = (announcementId: string, questionId: string, text: string) =>
  http.put<Envelope<AnnouncementDetail>>(`/announcements/${id(announcementId)}/questions/${id(questionId)}/answer`, { text })
export const confirmAnnouncement = (base: TeamBase, announcementId: string) => http.post<Envelope<AnnouncementDetail>>(`${base}/announcements/${id(announcementId)}/confirm`, {})
export const askAnnouncement = (base: TeamBase, announcementId: string, text: string) => http.post<Envelope<AnnouncementDetail>>(`${base}/announcements/${id(announcementId)}/questions`, { text })

export type DayBase = '' | '/living/team'
export const getDayBoard = (base: DayBase, propertyId?: string, signal?: AbortSignal) => http.get<Envelope<DayBoard>>(`${base}/day${query({ propertyId })}`, { signal })
export const addDayEntry = (base: DayBase, body: DayEntryRequest) => http.post<Envelope<DayBoard>>(`${base}/day/entries`, body)
export const passDayEntry = (base: DayBase, entryId: string, body: DayPassRequest) => http.post<Envelope<DayBoard>>(`${base}/day/entries/${id(entryId)}/pass`, body)
export const acknowledgeDayEntry = (base: DayBase, entryId: string) => http.post<Envelope<DayBoard>>(`${base}/day/entries/${id(entryId)}/acknowledge`, {})
export const finishDayEntry = (base: DayBase, entryId: string) => http.post<Envelope<DayBoard>>(`${base}/day/entries/${id(entryId)}/done`, {})
export const addDayCheck = (base: DayBase, body: DayCheckRequest) => http.post<Envelope<DayBoard>>(`${base}/day/checks`, body)
export const tickDayCheck = (base: DayBase, checkId: string, done: boolean) => http.put<Envelope<DayBoard>>(`${base}/day/checks/${id(checkId)}/tick`, { done })
export const removeDayCheck = (base: DayBase, checkId: string) => http.delete<Envelope<DayBoard>>(`${base}/day/checks/${id(checkId)}`)
