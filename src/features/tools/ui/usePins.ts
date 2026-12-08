import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { getPreferences, savePreferences } from '../../../shared/api/endpoints'
import { queryKeys } from '../../../shared/api/queryKeys'
import { readPins, withPin } from '../../../shared/tools/pins'
import { useWorkspace } from '../../../shared/workspace/useWorkspace'

/** The person's pinned tools. A change reads the preferences afresh first, so it never writes back a stale copy of the others. */
export function usePins() {
  const { owner, user } = useWorkspace()
  const client = useQueryClient()
  const key = queryKeys.preferences(owner)
  const query = useQuery({ queryKey: key, queryFn: ({ signal }) => getPreferences(signal), enabled: !!user })
  const change = useMutation({
    mutationFn: async ({ code, pinned }: { code: string; pinned: boolean }) => {
      const current = await getPreferences()
      return savePreferences({ preferences: withPin(current.data.preferences, code, pinned) })
    },
    onSuccess: (saved) => client.setQueryData(key, saved),
  })
  return { pinned: readPins(query.data?.data.preferences), ready: query.isSuccess, change }
}
