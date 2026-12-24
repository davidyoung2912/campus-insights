/** Typed calls for DataScope (docs/datascope-plan.md). The query is a POST because the spec is a document; it changes nothing. */
import { http } from '../auth/instance'
import type { DataScopeAnalysisSpec, DataScopeCatalog, DataScopeDrillRequest, DataScopeExplain, DataScopeExplainRequest, DataScopeMethod, DataScopeMethodRequest, DataScopeRecords, DataScopeResult, DataScopeTie, Envelope, DataScopeSetRequest, DataScopeSets, DataScopeAskRequest, DataScopeDraft, DataScopeLook, DataScopeSummary, DataScopeSaved, DataScopeSavedList, DataScopeSaveRequest, DataScopeExportRequest, DataScopeVersionList } from './types'

export const getDataScopeDatasets = (signal?: AbortSignal) => http.get<Envelope<DataScopeCatalog>>('/datascope/datasets', { signal })
export const queryDataScope = (spec: DataScopeAnalysisSpec, signal?: AbortSignal) => http.post<Envelope<DataScopeResult>>('/datascope/query', spec, { signal })
/** A team app's own datasets (DS10). */
export type TeamDataScopeApp = 'leasing' | 'living' | 'crew' | 'connect'
/** A staff team's routes sit under its team; an outside company's or partner's sit under the app (DS11). */
const teamRoot = (app: TeamDataScopeApp) => (app === 'crew' || app === 'connect' ? `/${app}/datascope` : `/${app}/team/datascope`)
export const getTeamDataScopeDatasets = (app: TeamDataScopeApp, signal?: AbortSignal) => http.get<Envelope<DataScopeCatalog>>(`${teamRoot(app)}/datasets`, { signal })
export const queryTeamDataScope = (app: TeamDataScopeApp, spec: DataScopeAnalysisSpec, signal?: AbortSignal) => http.post<Envelope<DataScopeResult>>(`${teamRoot(app)}/query`, spec, { signal })
export const draftDataScope = (request: DataScopeAskRequest) => http.post<Envelope<DataScopeDraft>>('/datascope/draft', request)
export const summariseDataScope = (spec: DataScopeAnalysisSpec) => http.post<Envelope<DataScopeSummary>>('/datascope/summary', spec)
export const lookDataScope = (spec: DataScopeAnalysisSpec, signal?: AbortSignal) => http.post<Envelope<DataScopeLook>>('/datascope/look', spec, { signal })
export const explainDataScope = (request: DataScopeExplainRequest, signal?: AbortSignal) => http.post<Envelope<DataScopeExplain>>('/datascope/explain', request, { signal })
export const runDataScopeMethod = (request: DataScopeMethodRequest, signal?: AbortSignal) => http.post<Envelope<DataScopeMethod>>('/datascope/method', request, { signal })
export const drillThroughDataScope = (request: DataScopeDrillRequest, signal?: AbortSignal) => http.post<Envelope<DataScopeRecords>>('/datascope/drillthrough', request, { signal })
export const tieOutDataScope = (spec: DataScopeAnalysisSpec, signal?: AbortSignal) => http.post<Envelope<DataScopeTie>>('/datascope/tieout', spec, { signal })
export const getDataScopeSets = (signal?: AbortSignal) => http.get<Envelope<DataScopeSets>>('/datascope/sets', { signal })
export const saveDataScopeSet = (request: DataScopeSetRequest) => http.post<Envelope<DataScopeSets>>('/datascope/sets', request)
export const deleteDataScopeSet = (setId: string) => http.delete<Envelope<DataScopeSets>>(`/datascope/sets/${encodeURIComponent(setId)}`)

const analysis = (id: string) => `/datascope/analyses/${encodeURIComponent(id)}`
export const listDataScopeAnalyses = (signal?: AbortSignal) => http.get<Envelope<DataScopeSavedList>>('/datascope/analyses', { signal })
export const getDataScopeAnalysis = (id: string, signal?: AbortSignal) => http.get<Envelope<DataScopeSaved>>(analysis(id), { signal })
export const getDataScopeVersions = (id: string, signal?: AbortSignal) => http.get<Envelope<DataScopeVersionList>>(`${analysis(id)}/versions`, { signal })
export const saveDataScopeAnalysis = (request: DataScopeSaveRequest) => http.post<Envelope<DataScopeSaved>>('/datascope/analyses', request)
export const updateDataScopeAnalysis = (id: string, request: DataScopeSaveRequest) => http.put<Envelope<DataScopeSaved>>(analysis(id), request)
export const deleteDataScopeAnalysis = (id: string) => http.delete<void>(analysis(id))
export const exportDataScope = (request: DataScopeExportRequest) => http.postBlob('/datascope/export', request)
