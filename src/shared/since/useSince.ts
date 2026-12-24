import { useEffect, useState } from 'react'
import { useQuery } from '@tanstack/react-query'
import { queryKeys } from '../api/queryKeys'
import { getSince } from '../api/teamworkEndpoints'
import { deviceStore } from '../data/deviceStorage'
import { useWorkspace } from '../workspace/useWorkspace'
import { lastVisitKey, nextVisit } from './sinceModel'

/** What changed since this person's last visit, shared by Home's card and the rail card. `since` is absent on a first visit. */
export function useSince() {
  const { owner, user } = useWorkspace()
  const allowed = user?.permissions.includes('PORTFOLIO.READ') ?? false
  const key = lastVisitKey(owner.userId)
  const [visit] = useState(() => nextVisit(deviceStore()?.getItem(key) ?? null, new Date().toISOString()))
  useEffect(() => { deviceStore()?.setItem(key, JSON.stringify(visit)) }, [key, visit])
  const query = useQuery({ queryKey: queryKeys.team(owner, 'since', { since: visit.since ?? '' }), queryFn: ({ signal }) => getSince(visit.since, signal), enabled: allowed })
  return { data: query.data?.data, since: visit.since }
}
