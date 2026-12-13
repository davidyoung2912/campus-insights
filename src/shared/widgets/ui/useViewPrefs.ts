import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { getPreferences, savePreferences } from '../../api/endpoints'
import { queryKeys } from '../../api/queryKeys'
import { useWorkspace } from '../../workspace/useWorkspace'
import { withViewEntry, withoutViewPrefs } from '../logic/viewPrefs'
import { isDefaultFilters, type ViewFilters } from '../logic/viewFilters'

/** A person's remembered chart filters (`ui.views`). Same read-afresh, replace-one-entry, one-at-a-time save as the page sections. */
export function useViewPrefs() {
  const { owner, user } = useWorkspace()
  const client = useQueryClient()
  const key = queryKeys.preferences(owner)
  const query = useQuery({ queryKey: key, queryFn: ({ signal }) => getPreferences(signal), enabled: !!user })
  const change = useMutation({
    scope: { id: 'preferences' },
    mutationFn: async (v: { key: string; entry: object | null }) => {
      const current = await getPreferences()
      return savePreferences({ preferences: withViewEntry(current.data.preferences, v.key, v.entry) })
    },
    onMutate: async (v) => {
      await client.cancelQueries({ queryKey: key })
      client.setQueryData(key, (old: typeof query.data) => (old ? { ...old, data: { ...old.data, preferences: withViewEntry(old.data.preferences, v.key, v.entry) } } : old))
    },
    onError: () => void client.invalidateQueries({ queryKey: key }),
    onSuccess: (saved) => client.setQueryData(key, saved),
  })
  return { preferences: query.data?.data.preferences, canRemember: !!user, save: (k: string, filters: ViewFilters | null) => change.mutate({ key: k, entry: filters && !isDefaultFilters(filters) ? filters : null }), saveEntry: (k: string, entry: object | null) => change.mutate({ key: k, entry }) }
}

/** Forgets every remembered chart filter (Settings). */
export function useResetViews() {
  const { owner } = useWorkspace()
  const client = useQueryClient()
  return useMutation({
    scope: { id: 'preferences' },
    mutationFn: async () => savePreferences({ preferences: withoutViewPrefs((await getPreferences()).data.preferences) }),
    onSuccess: (saved) => client.setQueryData(queryKeys.preferences(owner), saved),
  })
}
