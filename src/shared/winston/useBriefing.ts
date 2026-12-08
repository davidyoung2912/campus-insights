import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { getDashboardLayout, getWinstonBriefing, saveDashboardLayout } from '../api/endpoints'
import { queryKeys } from '../api/queryKeys'
import { ALERT_REFRESH } from '../notifications/refresh'
import { useWorkspace } from '../workspace/useWorkspace'
import { ALERTS_LAYOUT_CODE, parseAlertPrefs, type AlertPrefs } from './briefing'

/** The briefing for the active role, keyed under work so any change to an action or exception refreshes it. */
export function useBriefing(enabled: boolean) {
  const { owner, user } = useWorkspace()
  const persona = user?.activeRoleCode
  return useQuery({ queryKey: queryKeys.work(owner, 'winston-briefing', persona ?? ''), queryFn: ({ signal }) => getWinstonBriefing(persona, signal), enabled, staleTime: 60_000, ...ALERT_REFRESH })
}

/** What the person dismissed, snoozed or muted in this role, saved with their layouts. */
export function useAlertPrefs() {
  const { owner, user } = useWorkspace()
  const client = useQueryClient()
  const persona = user?.activeRoleCode
  const key = queryKeys.analytics(owner, 'alert-prefs', { persona: persona ?? '' })
  const query = useQuery({ queryKey: key, queryFn: ({ signal }) => getDashboardLayout(persona as string, ALERTS_LAYOUT_CODE, signal), enabled: !!persona, retry: false })

  // The change shows at once; saves go one at a time, in the order they were made.
  const save = useMutation({
    scope: { id: 'alert-prefs' },
    mutationFn: (prefs: AlertPrefs) => saveDashboardLayout({ personaCode: persona as string, layoutCode: ALERTS_LAYOUT_CODE, layout: { ...prefs } }),
    onMutate: async (prefs) => {
      await client.cancelQueries({ queryKey: key })
      client.setQueryData(key, (old: typeof query.data) => (old ? { ...old, data: { ...old.data, layout: { ...prefs } } } : old))
    },
    onError: () => client.invalidateQueries({ queryKey: key }),
  })

  return {
    prefs: parseAlertPrefs(query.data?.data.layout),
    loading: query.isLoading,
    // Not offered when the saved choices could not be read: saving then would write over them.
    canEdit: query.isSuccess,
    save: (prefs: AlertPrefs) => save.mutate(prefs),
    failed: save.isError,
  }
}
