import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { getDeliveryLog, getNotificationPrefs, getTouchpoint, getTouchpointSummary, listTouchpoints, respondToTouchpoint, saveNotificationPrefs } from '../../../shared/api/livingEndpoints'
import { queryKeys } from '../../../shared/api/queryKeys'
import type { NotificationPrefsRequest, TouchpointRespondRequest } from '../../../shared/api/types'
import { useLiving } from './livingContext'

/**
 * Touchpoint reads and writes for the signed-in resident. The server decides what is allowed and what waits on the resident; these hooks only fetch and keep the cache in step.
 * Every key starts with the resident (`queryKeys.livingUpdates`), so one person's list can never answer another's.
 */

export function useTouchpointList(kind: string, view: string) {
  const { owner } = useLiving()
  return useQuery({ queryKey: queryKeys.livingUpdates(owner, 'list', kind || 'any', view), queryFn: ({ signal }) => listTouchpoints(kind || undefined, view, signal), select: (a) => a.data })
}

/** The count behind the bell and the Needs you card on Home. Refreshes when the window regains focus, like any query. */
export function useTouchpointSummary() {
  const { owner } = useLiving()
  return useQuery({ queryKey: queryKeys.livingUpdates(owner, 'summary'), queryFn: ({ signal }) => getTouchpointSummary(signal), select: (a) => a.data, staleTime: 30_000 })
}

export function useTouchpoint(id: string | undefined) {
  const { owner } = useLiving()
  return useQuery({ queryKey: queryKeys.livingUpdates(owner, 'one', id ?? ''), queryFn: ({ signal }) => getTouchpoint(id ?? '', signal), enabled: Boolean(id), select: (a) => a.data })
}

/** One answer to a touchpoint. On success the detail is replaced with what the server sent back and every list and count is read again. */
export function useRespond(id: string) {
  const { owner } = useLiving()
  const queryClient = useQueryClient()
  return useMutation({
    mutationFn: (body: TouchpointRespondRequest) => respondToTouchpoint(id, body),
    onSuccess: (answer) => {
      queryClient.setQueryData(queryKeys.livingUpdates(owner, 'one', id), answer)
      void queryClient.invalidateQueries({ queryKey: queryKeys.livingUpdates(owner, 'list') })
      void queryClient.invalidateQueries({ queryKey: queryKeys.livingUpdates(owner, 'summary') })
      void queryClient.invalidateQueries({ queryKey: queryKeys.livingUpdates(owner, 'log') })
    },
  })
}

export function useNotificationPrefs() {
  const { owner } = useLiving()
  return useQuery({ queryKey: queryKeys.livingUpdates(owner, 'prefs'), queryFn: ({ signal }) => getNotificationPrefs(signal), select: (a) => a.data })
}

export function useSaveNotificationPrefs() {
  const { owner } = useLiving()
  const queryClient = useQueryClient()
  return useMutation({
    mutationFn: (body: NotificationPrefsRequest) => saveNotificationPrefs(body),
    onSuccess: (answer) => {
      queryClient.setQueryData(queryKeys.livingUpdates(owner, 'prefs'), answer)
      void queryClient.invalidateQueries({ queryKey: queryKeys.livingUpdates(owner, 'log') })
    },
  })
}

export function useDeliveryLog() {
  const { owner } = useLiving()
  return useQuery({ queryKey: queryKeys.livingUpdates(owner, 'log'), queryFn: ({ signal }) => getDeliveryLog(signal), select: (a) => a.data })
}
