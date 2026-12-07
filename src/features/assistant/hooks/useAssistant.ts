import { useMutation, useQuery } from '@tanstack/react-query'
import { askAssistant, getAiCatalogue } from '../../../shared/api/endpoints'
import { queryKeys } from '../../../shared/api/queryKeys'
import { useWorkspace } from '../../../shared/workspace/useWorkspace'

export function useAiCatalogue() {
  const { owner } = useWorkspace()
  return useQuery({ queryKey: queryKeys.analytics(owner, 'ai-catalogue'), queryFn: ({ signal }) => getAiCatalogue(signal), staleTime: 5 * 60_000 })
}

/** One question. Nothing is cached: an answer is about the moment it was asked. */
export function useAsk() {
  return useMutation({ mutationFn: askAssistant })
}
