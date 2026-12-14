import { useQuery } from '@tanstack/react-query'
import { getDemoStatus } from '../api/endpoints'
import { statusPollMs } from './resetStatus'

/**
 * The demonstration reset's status. Anonymous and answered from memory, so it works on the sign-in page and while the database is being rebuilt. It polls quickly while a reset runs;
 * `watching` keeps a slow poll going on a page that wants to notice one starting (the sign-in page, the Simulator).
 */
export function useDemoStatus(watching: boolean) {
  return useQuery({
    queryKey: ['demo', 'status'],
    queryFn: ({ signal }) => getDemoStatus(signal),
    refetchInterval: (q) => statusPollMs(q.state.data?.data.state, watching),
    retry: false,
  })
}
