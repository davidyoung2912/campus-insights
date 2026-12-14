import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { getMycroftActivitySummary, getMycroftOverview, getMycroftSimulator, getWinstonAdminOverview, listMycroftActivity, listMycroftAdminFindings, listMycroftEvents, listMycroftQuarantine, listMycroftRules, listMycroftSources, recoverMycroftScenario, runMycroftScenario, setMycroftCapturePaused } from '../../../shared/api/endpoints'
import type { SimulatorRunRequest } from '../../../shared/api/types'
import { queryKeys } from '../../../shared/api/queryKeys'
import { useWorkspace } from '../../../shared/workspace/useWorkspace'

/** Until the real-time hub arrives (M5) the screens poll: capture is a live thing, so a few seconds is the right grain. */
const POLL_MS = 5000

export function useMycroftOverview() {
  const { owner } = useWorkspace()
  return useQuery({ queryKey: queryKeys.analytics(owner, 'mycroft-overview'), queryFn: ({ signal }) => getMycroftOverview(signal), refetchInterval: POLL_MS })
}

export function useMycroftSources() {
  const { owner } = useWorkspace()
  return useQuery({ queryKey: queryKeys.analytics(owner, 'mycroft-sources'), queryFn: ({ signal }) => listMycroftSources(signal), refetchInterval: POLL_MS })
}

export function useMycroftEvents(sourceCode: string, categoryCode: string) {
  const { owner } = useWorkspace()
  return useQuery({
    queryKey: queryKeys.analytics(owner, 'mycroft-events', { sourceCode, categoryCode }),
    queryFn: ({ signal }) => listMycroftEvents({ sourceCode: sourceCode || undefined, categoryCode: categoryCode || undefined, limit: 100 }, signal),
    refetchInterval: POLL_MS,
  })
}

export function useMycroftFindings(scope: string, severity: string) {
  const { owner } = useWorkspace()
  return useQuery({
    queryKey: queryKeys.analytics(owner, 'mycroft-findings', { scope, severity }),
    queryFn: ({ signal }) => listMycroftAdminFindings({ scope, severity: severity || undefined, limit: 200 }, signal),
    refetchInterval: POLL_MS,
  })
}

export function useMycroftRules() {
  const { owner } = useWorkspace()
  return useQuery({ queryKey: queryKeys.analytics(owner, 'mycroft-rules'), queryFn: ({ signal }) => listMycroftRules(signal), refetchInterval: POLL_MS * 2 })
}

export function useMycroftQuarantine() {
  const { owner } = useWorkspace()
  return useQuery({ queryKey: queryKeys.analytics(owner, 'mycroft-quarantine'), queryFn: ({ signal }) => listMycroftQuarantine(signal), refetchInterval: POLL_MS * 2 })
}

export function useCapturePause() {
  const qc = useQueryClient()
  const { owner } = useWorkspace()
  return useMutation({
    mutationFn: (paused: boolean) => setMycroftCapturePaused(paused),
    onSuccess: () => qc.invalidateQueries({ queryKey: queryKeys.analytics(owner, 'mycroft-overview') }),
  })
}

export function useMycroftActivity(kind: string, windowHours: number) {
  const { owner } = useWorkspace()
  return useQuery({
    queryKey: queryKeys.analytics(owner, 'mycroft-activity', { kind, windowHours: String(windowHours) }),
    queryFn: ({ signal }) => listMycroftActivity({ kind: kind || undefined, windowHours, limit: 100 }, signal),
    refetchInterval: POLL_MS,
  })
}

export function useMycroftActivitySummary() {
  const { owner } = useWorkspace()
  return useQuery({ queryKey: queryKeys.analytics(owner, 'mycroft-activity-summary'), queryFn: ({ signal }) => getMycroftActivitySummary(signal), refetchInterval: POLL_MS * 2 })
}

export function useSimulator() {
  const { owner } = useWorkspace()
  return useQuery({ queryKey: queryKeys.analytics(owner, 'mycroft-simulator'), queryFn: ({ signal }) => getMycroftSimulator(signal), refetchInterval: POLL_MS * 2 })
}

/** A run or a recovery changes the simulator's own lists and, a moment later, everything Mycroft shows, so every Mycroft query is refreshed. */
function useSimulatorChange<T, R>(fn: (input: T) => Promise<R>) {
  const qc = useQueryClient()
  const { owner } = useWorkspace()
  return useMutation<R, Error, T>({
    mutationFn: fn,
    onSuccess: () => qc.invalidateQueries({ queryKey: queryKeys.analytics(owner, 'mycroft-simulator') }).then(() => qc.invalidateQueries({ predicate: (q) => String(q.queryKey[5] ?? '').startsWith('mycroft') })),
  })
}

export const useRunScenario = () => useSimulatorChange((body: SimulatorRunRequest) => runMycroftScenario(body))
export const useRecoverScenario = () => useSimulatorChange((runId: string) => recoverMycroftScenario(runId))

export function useWinstonAdmin() {
  const { owner } = useWorkspace()
  return useQuery({ queryKey: queryKeys.analytics(owner, 'winston-admin'), queryFn: ({ signal }) => getWinstonAdminOverview(signal) })
}
