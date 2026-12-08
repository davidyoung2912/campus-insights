import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import type { Envelope } from '../api/types'
import { queryKeys } from '../api/queryKeys'
import { useWorkspace } from '../workspace/useWorkspace'

/**
 * One page about the property chosen in the context bar. A write returns the whole refreshed page, which replaces what is shown, so no figure is worked out in the browser.
 */
export function usePropertySheet<T>(name: string, load: (propertyId: string, signal: AbortSignal) => Promise<Envelope<T>>) {
  const { owner, selection } = useWorkspace()
  const propertyId = selection?.propertyId
  const client = useQueryClient()
  const key = queryKeys.analytics(owner, name, { propertyId })
  const query = useQuery({ queryKey: key, queryFn: ({ signal }) => load(propertyId!, signal), enabled: !!propertyId })
  const save = useMutation({
    mutationFn: (write: () => Promise<Envelope<T>>) => write(),
    onSuccess: (result) => {
      client.setQueryData(key, result)
      void client.invalidateQueries({ queryKey: queryKeys.work(owner) })
    },
  })
  return { propertyId, query, save }
}
