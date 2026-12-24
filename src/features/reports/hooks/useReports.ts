import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { getSchedule, listApprovals, listJobs, listReports, listSavedViews } from '../../../shared/api/endpoints'
import { isApiError } from '../../../shared/api/errors'
import { queryKeys } from '../../../shared/api/queryKeys'
import { useWorkspace } from '../../../shared/workspace/useWorkspace'
import { hasActiveJob } from '../logic/reportsModel'

export const useSavedViews = () => {
  const { owner } = useWorkspace()
  return useQuery({ queryKey: queryKeys.reports(owner, 'views'), queryFn: ({ signal }) => listSavedViews(undefined, signal) })
}

export const useReports = () => {
  const { owner } = useWorkspace()
  return useQuery({ queryKey: queryKeys.reports(owner, 'list'), queryFn: ({ signal }) => listReports(signal) })
}

/** The approver's queue. Only asked for when the user holds the approval permission; the server answers 403 otherwise. */
export const useApprovals = (enabled: boolean) => {
  const { owner } = useWorkspace()
  return useQuery({ queryKey: queryKeys.reports(owner, 'approvals'), queryFn: ({ signal }) => listApprovals(signal), enabled })
}

/** Recent exports. While one is still being made the list refreshes every few seconds, then stops. */
export const useJobs = () => {
  const { owner } = useWorkspace()
  return useQuery({
    queryKey: queryKeys.reports(owner, 'jobs'),
    queryFn: ({ signal }) => listJobs(signal),
    refetchInterval: (q) => (hasActiveJob(q.state.data?.data.items ?? []) ? 4000 : false),
  })
}

/** A report's schedule; a 404 means none yet, which is not an error to show. */
export const useSchedule = (reportId: string, enabled = true) => {
  const { owner } = useWorkspace()
  return useQuery({
    enabled,
    queryKey: queryKeys.reports(owner, 'schedule', { reportId }),
    queryFn: ({ signal }) => getSchedule(reportId, signal).catch((e: unknown) => { if (isApiError(e) && e.code === 'notFound') return null; throw e }),
  })
}

/** A write. Any success refreshes every report list (one key prefix). */
export function useReportMutation<TArgs, TResult>(fn: (args: TArgs) => Promise<TResult>) {
  const qc = useQueryClient()
  const { owner } = useWorkspace()
  return useMutation({ mutationFn: fn, onSuccess: () => qc.invalidateQueries({ queryKey: queryKeys.reports(owner) }) })
}
