import { http } from '../auth/instance'
import type { Envelope, SeasonData, SeasonDecisionRequest, SeasonNoticeData, SeasonStartRequest } from './types'

export const getSeasonNotice = (signal?: AbortSignal) => http.get<Envelope<SeasonNoticeData>>('/season/notice', { signal })
export const getSeason = (signal?: AbortSignal) => http.get<Envelope<SeasonData>>('/season', { signal })
export const startSeason = (body: SeasonStartRequest) => http.post<Envelope<SeasonData>>('/season', body)
export const decideInSeason = (body: SeasonDecisionRequest) => http.put<Envelope<SeasonData>>('/season/decisions', body)
export const advanceSeason = () => http.post<Envelope<SeasonData>>('/season/advance', {})
export const endSeason = () => http.post<Envelope<SeasonData>>('/season/end', {})
export const resetSeason = () => http.post<Envelope<SeasonData>>('/season/reset', {})
