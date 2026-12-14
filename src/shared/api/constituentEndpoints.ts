import { http } from '../auth/instance'
import type { ConstituentMeData, Envelope } from './types'

/** The signed-in person's own relationship in Campus Family, Crew, Leasing or Connect. There is no person identifier: "me" is whoever the token says. relationshipId is a public id. */
export const getConstituentMe = (product: 'family' | 'crew' | 'leasing' | 'connect', relationshipId?: string, signal?: AbortSignal) =>
  http.get<Envelope<ConstituentMeData>>(`/${product}/me`, { query: { relationshipId }, signal })
