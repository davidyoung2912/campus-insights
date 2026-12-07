import { useQuery } from '@tanstack/react-query'
import { searchAcrossDomains } from '../../../shared/api/endpoints'
import { queryKeys } from '../../../shared/api/queryKeys'
import { useWorkspace } from '../../../shared/workspace/useWorkspace'

/** One search, keyed by who is asking and the text, so one person's results are never shown to another. */
export function useSearch(query: string | null) {
  const { owner } = useWorkspace()
  return useQuery({ queryKey: queryKeys.analytics(owner, 'search', { q: query ?? '' }), queryFn: ({ signal }) => searchAcrossDomains(query as string, signal), enabled: query !== null })
}
