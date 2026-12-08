import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { listNotifications, markNotificationRead } from '../api/endpoints'
import { queryKeys } from '../api/queryKeys'
import { useWorkspace } from '../workspace/useWorkspace'
import { ALERT_REFRESH } from './refresh'

/** The person's own notifications, newest first. Keyed under work, so a change there refreshes them. */
export function useNotifications() {
  const { owner } = useWorkspace()
  return useQuery({ queryKey: queryKeys.work(owner, 'notifications'), queryFn: ({ signal }) => listNotifications({ pageSize: 50 }, signal), ...ALERT_REFRESH })
}

/** How many are unread, for the alerts button: one row is asked for and the total is read. */
export function useUnreadCount() {
  const { owner, user } = useWorkspace()
  const query = useQuery({ queryKey: queryKeys.work(owner, 'notifications-unread'), queryFn: ({ signal }) => listNotifications({ unreadOnly: true, pageSize: 1 }, signal), enabled: !!user, ...ALERT_REFRESH })
  return query.data?.data.page.totalCount ?? 0
}

export function useMarkRead() {
  const client = useQueryClient()
  const { owner } = useWorkspace()
  return useMutation({ mutationFn: markNotificationRead, onSuccess: () => client.invalidateQueries({ queryKey: queryKeys.work(owner) }) })
}
