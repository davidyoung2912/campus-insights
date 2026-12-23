/** Typed calls for DataScope (docs/datascope-plan.md). The query is a POST because the spec is a document; it changes nothing. */
import { http } from '../auth/instance'
import type { DataScopeAnalysisSpec, DataScopeCatalog, DataScopeResult, Envelope } from './types'

export const getDataScopeDatasets = (signal?: AbortSignal) => http.get<Envelope<DataScopeCatalog>>('/datascope/datasets', { signal })
export const queryDataScope = (spec: DataScopeAnalysisSpec, signal?: AbortSignal) => http.post<Envelope<DataScopeResult>>('/datascope/query', spec, { signal })
