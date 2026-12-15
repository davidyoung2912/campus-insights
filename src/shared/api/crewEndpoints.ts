import { http } from '../auth/instance'
import type { CrewCompanyData, Envelope } from './types'

/** The signed-in vendor person's own company. There is no company identifier: it is whatever the person's own crew relationship says. relationshipId is a public id. */
export const getCrewCompany = (relationshipId?: string, signal?: AbortSignal) =>
  http.get<Envelope<CrewCompanyData>>('/crew/company', { query: { relationshipId }, signal })
