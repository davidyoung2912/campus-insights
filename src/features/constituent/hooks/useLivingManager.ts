import { useSyncExternalStore } from 'react'
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { getLivingManagerWorkspace } from '../../../shared/api/livingManagerEndpoints'
import { queryKeys } from '../../../shared/api/queryKeys'
import type { Envelope, LivingManagerWorkspace } from '../../../shared/api/types'
import { useSession } from '../../../shared/auth/useSession'

// The property the manager is looking at, kept while the app is open so it holds across pages. It belongs to one person: another account starts at its own first property.
let chosen: { userId: string; propertyId: string } | null = null
const listeners = new Set<() => void>()
const subscribe = (l: () => void) => { listeners.add(l); return () => { listeners.delete(l) } }

export function useLivingManagerProperty() {
  const userId = useSession()?.user.userId ?? ''
  const propertyId = useSyncExternalStore(subscribe, () => (chosen?.userId === userId ? chosen.propertyId : undefined))
  return { propertyId, setPropertyId: (next: string) => { chosen = { userId, propertyId: next }; listeners.forEach((l) => l()) } }
}

/** The key is owned by the signed-in person, so another person never reads it from the cache. */
function useOwnKey(propertyId: string | undefined) {
  const userId = useSession()?.user.userId ?? ''
  return [...queryKeys.constituent({ userId, persona: null }, 'living'), 'manager', propertyId ?? 'first'] as const
}

export function useLivingManagerWorkspace() {
  const { propertyId } = useLivingManagerProperty()
  return useQuery({ queryKey: useOwnKey(propertyId), queryFn: ({ signal }) => getLivingManagerWorkspace(propertyId, signal), retry: false, staleTime: 0 })
}

/** Every write goes to the chosen property and answers with its refreshed workspace, which replaces the cached one. */
export function useLivingManagerWrite<V>(fn: (propertyId: string | undefined, v: V) => Promise<Envelope<LivingManagerWorkspace>>) {
  const qc = useQueryClient()
  const { propertyId } = useLivingManagerProperty()
  const key = useOwnKey(propertyId)
  return useMutation({ mutationFn: (v: V) => fn(propertyId, v), onSuccess: (r) => qc.setQueryData(key, r) })
}
