import { useMutation, useQuery } from '@tanstack/react-query'
import { askAssistant, getAiCatalogue, getWinstonPages } from '../../../shared/api/endpoints'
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

/** The pages Winston can help on for this person (the server's catalogue, filtered by their permissions). Product text only, so it can be kept for a while. */
export function useWinstonPages(enabled: boolean) {
  const { owner, activePersona } = useWorkspace()
  return useQuery({ queryKey: queryKeys.analytics(owner, `winston-pages:${activePersona ?? ''}`), queryFn: ({ signal }) => getWinstonPages(activePersona, signal), staleTime: 10 * 60_000, enabled })
}
