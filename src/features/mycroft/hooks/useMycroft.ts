import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { clearMycroftSetting, getMycroftAdminFinding, getMycroftConfiguration, getMycroftDelivery, getMycroftRule, getWinstonAdminBriefing, getWinstonAdminEvaluation, replayMycroftEvent, setMycroftSetting, getMycroftActivitySummary, resetMycroftState, startDemoReset, getMycroftOverview, getMycroftSimulator, getWinstonAdminOverview, listMycroftActivity, listMycroftAdminFindings, listMycroftEvents, listMycroftQuarantine, listMycroftRules, listMycroftSources, rebaselineMycroft, recoverMycroftScenario, runMycroftScenario, setMycroftCapturePaused } from '../../../shared/api/endpoints'
import type { SimulatorRunRequest } from '../../../shared/api/types'
import { queryKeys } from '../../../shared/api/queryKeys'
import { pollInterval, useLiveStatus } from '../../../shared/mycroft/liveState'
import { useWorkspace } from '../../../shared/workspace/useWorkspace'

/** Capture does not write to the change feed, so these screens still poll: slowly while the live connection is up (hints cover findings and activity), quickly while it is not. */
const usePoll = (): number => pollInterval(useLiveStatus())

export function useMycroftOverview() {
  const { owner } = useWorkspace()
  return useQuery({ queryKey: queryKeys.analytics(owner, 'mycroft-overview'), queryFn: ({ signal }) => getMycroftOverview(signal), refetchInterval: usePoll() })
}

export function useMycroftSources() {
  const { owner } = useWorkspace()
  return useQuery({ queryKey: queryKeys.analytics(owner, 'mycroft-sources'), queryFn: ({ signal }) => listMycroftSources(signal), refetchInterval: usePoll() })
}

export function useMycroftEvents(sourceCode: string, categoryCode: string) {
  const { owner } = useWorkspace()
  return useQuery({
    queryKey: queryKeys.analytics(owner, 'mycroft-events', { sourceCode, categoryCode }),
    queryFn: ({ signal }) => listMycroftEvents({ sourceCode: sourceCode || undefined, categoryCode: categoryCode || undefined, limit: 100 }, signal),
    refetchInterval: usePoll(),
  })
}

export function useMycroftFindings(scope: string, severity: string) {
  const { owner } = useWorkspace()
  return useQuery({
    queryKey: queryKeys.analytics(owner, 'mycroft-findings', { scope, severity }),
    queryFn: ({ signal }) => listMycroftAdminFindings({ scope, severity: severity || undefined, limit: 200 }, signal),
    refetchInterval: usePoll(),
  })
}

export function useMycroftRules() {
  const { owner } = useWorkspace()
  return useQuery({ queryKey: queryKeys.analytics(owner, 'mycroft-rules'), queryFn: ({ signal }) => listMycroftRules(signal), refetchInterval: usePoll() * 2 })
}

export function useMycroftQuarantine() {
  const { owner } = useWorkspace()
  return useQuery({ queryKey: queryKeys.analytics(owner, 'mycroft-quarantine'), queryFn: ({ signal }) => listMycroftQuarantine(signal), refetchInterval: usePoll() * 2 })
}

export function useCapturePause() {
  const qc = useQueryClient()
  const { owner } = useWorkspace()
  return useMutation({
    mutationFn: (paused: boolean) => setMycroftCapturePaused(paused),
    onSuccess: () => qc.invalidateQueries({ queryKey: queryKeys.analytics(owner, 'mycroft-overview') }),
  })
}

export function useRebaseline() {
  const qc = useQueryClient()
  return useMutation({
    mutationFn: (confirm: string) => rebaselineMycroft(confirm),
    onSuccess: () => qc.invalidateQueries({ predicate: (q) => String(q.queryKey[5] ?? '').startsWith('mycroft') }),
  })
}

/** Reset Mycroft state: runs undone, findings and events cleared, a fresh baseline. Everything Mycroft shows is stale afterwards, so every Mycroft query is asked again. */
export function useResetMycroft() {
  const qc = useQueryClient()
  return useMutation({
    mutationFn: (confirm: string) => resetMycroftState(confirm),
    onSuccess: () => qc.invalidateQueries({ predicate: (q) => String(q.queryKey[5] ?? '').startsWith('mycroft') }),
  })
}

/** Start the full rebuild. The answer is only "accepted"; the status poll says how far it is. */
export function useStartDemoReset() {
  const qc = useQueryClient()
  return useMutation({
    mutationFn: (confirm: string) => startDemoReset(confirm),
    onSuccess: () => qc.invalidateQueries({ queryKey: ['demo', 'status'] }),
  })
}

export function useMycroftActivity(kind: string, windowHours: number) {
  const { owner } = useWorkspace()
  return useQuery({
    queryKey: queryKeys.analytics(owner, 'mycroft-activity', { kind, windowHours: String(windowHours) }),
    queryFn: ({ signal }) => listMycroftActivity({ kind: kind || undefined, windowHours, limit: 100 }, signal),
    refetchInterval: usePoll(),
  })
}

export function useMycroftActivitySummary() {
  const { owner } = useWorkspace()
  return useQuery({ queryKey: queryKeys.analytics(owner, 'mycroft-activity-summary'), queryFn: ({ signal }) => getMycroftActivitySummary(signal), refetchInterval: usePoll() * 2 })
}

export function useSimulator() {
  const { owner } = useWorkspace()
  return useQuery({ queryKey: queryKeys.analytics(owner, 'mycroft-simulator'), queryFn: ({ signal }) => getMycroftSimulator(signal), refetchInterval: usePoll() * 2 })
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

/** The administrator's console (M8). Settings change rarely, so they poll slowly; delivery polls like the other live screens. */
export function useMycroftConfiguration() {
  const { owner } = useWorkspace()
  return useQuery({ queryKey: queryKeys.analytics(owner, 'mycroft-configuration'), queryFn: ({ signal }) => getMycroftConfiguration(signal), refetchInterval: usePoll() * 3 })
}

/** Change one setting, or (value null) return it to the configuration. The answer is the whole list, so the screen updates without a second read; Winston's setup is read again too. */
export function useSettingChange() {
  const qc = useQueryClient()
  const { owner } = useWorkspace()
  return useMutation({
    mutationFn: ({ code, value }: { code: string; value: string | null }) => (value === null ? clearMycroftSetting(code) : setMycroftSetting(code, value)),
    onSuccess: (res) => {
      qc.setQueryData(queryKeys.analytics(owner, 'mycroft-configuration'), res)
      void qc.invalidateQueries({ queryKey: queryKeys.analytics(owner, 'winston-admin') })
      void qc.invalidateQueries({ queryKey: queryKeys.analytics(owner, 'winston-use') })
      void qc.invalidateQueries({ queryKey: queryKeys.analytics(owner, 'mycroft-overview') })
    },
  })
}

export function useMycroftDelivery(windowHours: number) {
  const { owner } = useWorkspace()
  return useQuery({ queryKey: queryKeys.analytics(owner, 'mycroft-delivery', { windowHours: String(windowHours) }), queryFn: ({ signal }) => getMycroftDelivery(windowHours, signal), refetchInterval: usePoll() })
}

export function useReplayEvent() {
  const qc = useQueryClient()
  return useMutation({
    mutationFn: (eventId: string) => replayMycroftEvent(eventId),
    onSuccess: () => qc.invalidateQueries({ predicate: (q) => String(q.queryKey[5] ?? '').startsWith('mycroft') }),
  })
}

export function useMycroftAdminFinding(findingId: string) {
  const { owner } = useWorkspace()
  return useQuery({ queryKey: queryKeys.analytics(owner, 'mycroft-admin-finding', { findingId }), queryFn: ({ signal }) => getMycroftAdminFinding(findingId, signal), refetchInterval: usePoll() * 2 })
}

export function useMycroftRule(ruleCode: string) {
  const { owner } = useWorkspace()
  return useQuery({ queryKey: queryKeys.analytics(owner, 'mycroft-rule', { ruleCode }), queryFn: ({ signal }) => getMycroftRule(ruleCode, signal), refetchInterval: usePoll() * 2 })
}

export function useWinstonAdminBriefing() {
  const { owner } = useWorkspace()
  return useQuery({ queryKey: queryKeys.analytics(owner, 'winston-admin-briefing'), queryFn: ({ signal }) => getWinstonAdminBriefing(signal), staleTime: 60_000 })
}

export function useWinstonAdminEvaluation() {
  const { owner } = useWorkspace()
  return useQuery({ queryKey: queryKeys.analytics(owner, 'winston-admin-evaluation'), queryFn: ({ signal }) => getWinstonAdminEvaluation(signal), staleTime: 300_000 })
}
