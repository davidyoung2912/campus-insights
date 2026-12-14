import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { getMycroftOverview, listMycroftAdminFindings, listMycroftEvents, listMycroftQuarantine, listMycroftRules, listMycroftSources, setMycroftCapturePaused } from '../../../shared/api/endpoints'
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
