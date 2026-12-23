/** Typed calls for DataScope (docs/datascope-plan.md). The query is a POST because the spec is a document; it changes nothing. */
import { http } from '../auth/instance'
import type { DataScopeAnalysisSpec, DataScopeCatalog, DataScopeDrillRequest, DataScopeExplain, DataScopeExplainRequest, DataScopeMethod, DataScopeMethodRequest, DataScopeRecords, DataScopeResult, DataScopeTie, Envelope } from './types'

export const getDataScopeDatasets = (signal?: AbortSignal) => http.get<Envelope<DataScopeCatalog>>('/datascope/datasets', { signal })
export const queryDataScope = (spec: DataScopeAnalysisSpec, signal?: AbortSignal) => http.post<Envelope<DataScopeResult>>('/datascope/query', spec, { signal })
export const explainDataScope = (request: DataScopeExplainRequest, signal?: AbortSignal) => http.post<Envelope<DataScopeExplain>>('/datascope/explain', request, { signal })
export const runDataScopeMethod = (request: DataScopeMethodRequest, signal?: AbortSignal) => http.post<Envelope<DataScopeMethod>>('/datascope/method', request, { signal })
export const drillThroughDataScope = (request: DataScopeDrillRequest, signal?: AbortSignal) => http.post<Envelope<DataScopeRecords>>('/datascope/drillthrough', request, { signal })
export const tieOutDataScope = (spec: DataScopeAnalysisSpec, signal?: AbortSignal) => http.post<Envelope<DataScopeTie>>('/datascope/tieout', spec, { signal })
