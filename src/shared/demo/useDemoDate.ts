import { useQuery } from '@tanstack/react-query'
import { getDemoDate } from '../api/expansionEndpoints'
import { useWorkspace } from '../workspace/useWorkspace'

export function useDemoDate() {
  const { owner, user } = useWorkspace()
  return useQuery({ queryKey: ['demo-date', owner.userId], queryFn: ({ signal }) => getDemoDate(signal), enabled: !!user })
}
