/** Typed calls for DataScope (docs/datascope-plan.md). The query is a POST because the spec is a document; it changes nothing. */
import { http } from '../auth/instance'
import type { DataScopeAnalysisSpec, DataScopeCatalog, DataScopeExplain, DataScopeExplainRequest, DataScopeResult, DataScopeTie, Envelope } from './types'

export const getDataScopeDatasets = (signal?: AbortSignal) => http.get<Envelope<DataScopeCatalog>>('/datascope/datasets', { signal })
export const queryDataScope = (spec: DataScopeAnalysisSpec, signal?: AbortSignal) => http.post<Envelope<DataScopeResult>>('/datascope/query', spec, { signal })
export const explainDataScope = (request: DataScopeExplainRequest, signal?: AbortSignal) => http.post<Envelope<DataScopeExplain>>('/datascope/explain', request, { signal })
export const tieOutDataScope = (spec: DataScopeAnalysisSpec, signal?: AbortSignal) => http.post<Envelope<DataScopeTie>>('/datascope/tieout', spec, { signal })
