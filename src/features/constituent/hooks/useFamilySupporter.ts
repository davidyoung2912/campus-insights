import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { actOnSupporterTask, createSupporterCase, setSupporterContact } from '../../../shared/api/familySupporterEndpoints'
import { isApiError } from '../../../shared/api/errors'
import { queryKeys } from '../../../shared/api/queryKeys'
import type { CreateFamilyCaseRequest, Envelope } from '../../../shared/api/types'
import { useSession } from '../../../shared/auth/useSession'

/** A supporter's reads and writes (FAM7). Nothing is kept past the visit, so what the resident stops sharing is not shown from the cache. */

function useKey(relationshipId: string | undefined) {
  const userId = useSession()?.user.userId ?? ''
  return [...queryKeys.constituent({ userId, persona: null }, 'family'), 'supporter', relationshipId ?? ''] as const
}

export function useSupporterRead<T>(name: string, read: (relationshipId?: string, signal?: AbortSignal) => Promise<Envelope<T>>, relationshipId: string | undefined) {
  return useQuery({ queryKey: [...useKey(relationshipId), name], queryFn: ({ signal }) => read(relationshipId, signal), select: (a) => a.data, retry: false, gcTime: 0 })
}

export function useFamilyWrite<V, T>(relationshipId: string | undefined, name: string, write: (v: V) => Promise<Envelope<T>>) {
  const qc = useQueryClient()
  const key = useKey(relationshipId)
  return useMutation({ mutationFn: write, onSuccess: (answer) => qc.setQueryData([...key, name], answer) })
}

export const useSupporterTask = (relationshipId: string | undefined) =>
  useFamilyWrite(relationshipId, 'tasks', (v: { taskId: string; action: 'acknowledge' | 'done' }) => actOnSupporterTask(v.taskId, v.action, relationshipId))

export const useSupporterContactChoice = (relationshipId: string | undefined) =>
  useFamilyWrite(relationshipId, 'contact', (v: { category: string; enabled: boolean; channel: string }) =>
    setSupporterContact(v.category, { enabled: v.enabled, channel: v.channel }, relationshipId))

export const useAskSupporterCase = (relationshipId: string | undefined) =>
  useFamilyWrite(relationshipId, 'cases', (body: CreateFamilyCaseRequest) => createSupporterCase(body, relationshipId))

export const problemOf = (e: unknown) => (isApiError(e) ? e.message : 'The server could not be reached. Nothing was changed.')
