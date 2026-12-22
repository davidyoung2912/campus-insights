import { http } from '../auth/instance'
import type { Envelope, ExchangeData, OwnerPublicationsData, PublicationPreview, PublicationTargetsData, PublishRequest } from './types'

/** Publishing outward to vendors, university partners and owners (collaboration C9). */
const id = encodeURIComponent

export const getPublicationTargets = (signal?: AbortSignal) => http.get<Envelope<PublicationTargetsData>>('/publications/targets', { signal })
export const getExchange = (kind: string, targetId: string, signal?: AbortSignal) => http.get<Envelope<ExchangeData>>(`/publications?kind=${id(kind)}&targetId=${id(targetId)}`, { signal })
export const previewPublication = (body: PublishRequest) => http.post<Envelope<PublicationPreview>>('/publications/preview', body)
export const publish = (body: PublishRequest) => http.post<Envelope<ExchangeData>>('/publications', body)
export const withdrawPublication = (publicationId: string) => http.post<Envelope<ExchangeData>>(`/publications/${id(publicationId)}/withdraw`, {})
export const answerPublication = (publicationId: string, text: string) => http.post<Envelope<ExchangeData>>(`/publications/${id(publicationId)}/answers`, { text })
export const getOwnerPublications = (signal?: AbortSignal) => http.get<Envelope<OwnerPublicationsData>>('/owner/publications', { signal })
export const acknowledgePublication = (publicationId: string) => http.post<Envelope<OwnerPublicationsData>>(`/owner/publications/${id(publicationId)}/acknowledge`, {})
export const askAboutPublication = (publicationId: string, text: string) => http.post<Envelope<OwnerPublicationsData>>(`/owner/publications/${id(publicationId)}/questions`, { text })
