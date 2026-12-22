import { useCallback } from 'react'
import { useQuery, useQueryClient } from '@tanstack/react-query'
import { getTeamInbox, type TeamApp } from '../../../shared/api/inboxEndpoints'
import { queryKeys } from '../../../shared/api/queryKeys'
import { useSession } from '../../../shared/auth/useSession'
import { useLiveChanges } from '../../../shared/live/useLiveChanges'

/** The team member's inbox (MYW-09), kept up to date by the live hub. The key is owned by the signed-in person. */
export function useTeamInbox(app: TeamApp) {
  const userId = useSession()?.user.userId ?? ''
  const client = useQueryClient()
  const key = [...queryKeys.constituent({ userId, persona: null }, app), 'inbox'] as const
  const query = useQuery({ queryKey: key, queryFn: ({ signal }) => getTeamInbox(app, signal), retry: false, staleTime: 0 })
  const refresh = useCallback(() => void client.invalidateQueries({ queryKey: queryKeys.constituent({ userId, persona: null }, app) }), [client, userId, app])
  useLiveChanges(userId !== '', userId, refresh)
  return { key, query, refresh }
}
