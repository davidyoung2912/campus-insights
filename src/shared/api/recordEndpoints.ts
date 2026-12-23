import { http } from '../auth/instance'
import type { Envelope, RecordData } from './types'

export const getRecord = (kind: string, id: string, signal?: AbortSignal) => http.get<Envelope<RecordData>>(`/records/${encodeURIComponent(kind)}/${encodeURIComponent(id)}`, { signal })
