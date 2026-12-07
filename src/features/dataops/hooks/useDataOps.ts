import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { getDataHealth, getMetricCertification, listExceptionRules, runExceptionRules, updateExceptionRule, listDataQualityResults, listPipelineRuns, recoverDataset, simulateDatasetFailure } from '../../../shared/api/endpoints'
import { queryKeys } from '../../../shared/api/queryKeys'
import type { DataOpsScenario, ExceptionRuleUpdateRequest } from '../../../shared/api/types'
import { useWorkspace } from '../../../shared/workspace/useWorkspace'

export function useDataHealth() {
  const { owner } = useWorkspace()
  return useQuery({ queryKey: queryKeys.analytics(owner, 'ops-data-health'), queryFn: ({ signal }) => getDataHealth(signal) })
}

export function usePipelineRuns() {
  const { owner } = useWorkspace()
  return useQuery({ queryKey: queryKeys.analytics(owner, 'ops-pipeline-runs'), queryFn: ({ signal }) => listPipelineRuns(signal) })
}

export function useQualityResults() {
  const { owner } = useWorkspace()
  return useQuery({ queryKey: queryKeys.analytics(owner, 'ops-quality'), queryFn: ({ signal }) => listDataQualityResults(signal) })
}

export function useCertification(metricCode: string | null) {
  const { owner } = useWorkspace()
  return useQuery({ queryKey: queryKeys.analytics(owner, 'ops-certification', { metricCode: metricCode ?? '' }), queryFn: ({ signal }) => getMetricCertification(metricCode ?? '', signal), enabled: metricCode !== null, retry: false })
}

/**
 * A change to a dataset's status. Every dashboard reads that status, so after it lands the whole cache is dropped and each screen asks again:
 * the person sees the same stale or partial label an ordinary user would.
 */
export function useDatasetChange() {
  const qc = useQueryClient()
  return useMutation({
    mutationFn: (a: { datasetCode: string; scenario: DataOpsScenario | 'RECOVER' }) => (a.scenario === 'RECOVER' ? recoverDataset(a.datasetCode) : simulateDatasetFailure(a.datasetCode, a.scenario)),
    onSuccess: () => qc.invalidateQueries(),
  })
}

export function useExceptionRules() {
  const { owner } = useWorkspace()
  return useQuery({ queryKey: queryKeys.analytics(owner, 'ops-exception-rules'), queryFn: ({ signal }) => listExceptionRules(signal) })
}

/** Changing a rule or running the rules changes the exception list, so the whole cache is refreshed. */
export function useRuleChange() {
  const qc = useQueryClient()
  return useMutation({
    mutationFn: (a: { ruleCode: string; body: ExceptionRuleUpdateRequest }) => updateExceptionRule(a.ruleCode, a.body),
    onSuccess: () => qc.invalidateQueries(),
  })
}

export function useRuleRun() {
  const qc = useQueryClient()
  return useMutation({ mutationFn: () => runExceptionRules(), onSuccess: () => qc.invalidateQueries() })
}
