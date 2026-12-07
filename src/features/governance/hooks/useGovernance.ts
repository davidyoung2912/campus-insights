import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import {
  createMapping, createServiceNotice, endMapping, getCertificationCalendar, getDataGovernance, getDataQualityScorecard, getLineage, listAssumptions, listMappings, listServiceNotices, listSourceContracts,
  recordMetricReview, resolveServiceNotice, searchGlossary, updateAssumption, updateDatasetGovernance, updateFreshnessClass,
} from '../../../shared/api/endpoints'
import { queryKeys } from '../../../shared/api/queryKeys'
import type { DatasetGovernanceUpdateRequest, MappingCreateRequest, ServiceNoticeCreateRequest } from '../../../shared/api/types'
import { useWorkspace } from '../../../shared/workspace/useWorkspace'

/** One query per governance read. Every key starts with who is asking, so one person's cache never answers another's request. */
function useGov<T>(name: string, fn: (signal: AbortSignal) => Promise<T>, extra: Record<string, string> = {}, enabled = true) {
  const { owner } = useWorkspace()
  return useQuery({ queryKey: queryKeys.analytics(owner, `gov-${name}`, extra), queryFn: ({ signal }) => fn(signal), enabled })
}

export const useNotices = () => useGov('notices', listServiceNotices)
export const useDataGovernance = () => useGov('datasets', getDataGovernance)
export const useCalendar = () => useGov('calendar', getCertificationCalendar)
export const useAssumptions = () => useGov('assumptions', listAssumptions)
export const useLineage = () => useGov('lineage', getLineage)
export const useContracts = () => useGov('contracts', listSourceContracts)
export const useMappings = (type: string) => useGov('mappings', (s) => listMappings(type || undefined, s), { type })
export const useScorecard = () => useGov('scorecard', getDataQualityScorecard)
export const useGlossary = (search: string) => useGov('glossary', (s) => searchGlossary(search, s), { search })

/** A governance change can alter what every screen shows (a notice, an ownership role), so the whole cache is refreshed after one. */
function useChange<A, R>(fn: (a: A) => Promise<R>) {
  const qc = useQueryClient()
  return useMutation({ mutationFn: fn, onSuccess: () => qc.invalidateQueries() })
}

export const useCreateNotice = () => useChange((b: ServiceNoticeCreateRequest) => createServiceNotice(b))
export const useResolveNotice = () => useChange((id: string) => resolveServiceNotice(id))
export const useUpdateClass = () => useChange((a: { classCode: string; maxAgeHours: number }) => updateFreshnessClass(a.classCode, { maxAgeHours: a.maxAgeHours }))
export const useUpdateDataset = () => useChange((a: { datasetCode: string; body: DatasetGovernanceUpdateRequest }) => updateDatasetGovernance(a.datasetCode, a.body))
export const useReview = () => useChange((metricCode: string) => recordMetricReview(metricCode))
export const useSetAssumption = () => useChange((a: { code: string; status: string }) => updateAssumption(a.code, a.status))
export const useCreateMapping = () => useChange((b: MappingCreateRequest) => createMapping(b))
export const useEndMapping = () => useChange((a: { id: string; end: string }) => endMapping(a.id, a.end))
