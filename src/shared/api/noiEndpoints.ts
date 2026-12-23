import { http } from '../auth/instance'
import type { Envelope, NoiTreeData } from './types'

export const getNoiTree = (query: Record<string, string>, signal?: AbortSignal) => http.get<Envelope<NoiTreeData>>('/analytics/finance/noi-tree', { query, signal })
