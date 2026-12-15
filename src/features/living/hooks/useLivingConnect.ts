import { useQuery } from '@tanstack/react-query'
import { getLivingConnect } from '../../../shared/api/livingEndpoints'
import { queryKeys } from '../../../shared/api/queryKeys'
import { useLiving } from './livingContext'

/** The links and relayed emergency notices Campus Connect shares for the resident's own property. The key starts with the resident. */
export function useLivingConnect() {
  const { owner } = useLiving()
  return useQuery({ queryKey: queryKeys.livingUpdates(owner, 'connect'), queryFn: ({ signal }) => getLivingConnect(signal), select: (a) => a.data, retry: false })
}
