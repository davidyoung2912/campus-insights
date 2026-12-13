import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { getPreferences, savePreferences } from '../api/endpoints'
import { queryKeys } from '../api/queryKeys'
import { useWorkspace } from '../workspace/useWorkspace'
import { pageKey, readSectionPrefs, withoutSectionPrefs, withSectionPrefs, type SectionPrefs } from './sectionModel'

/**
 * One page's section choices (order and which are collapsed), kept per person in `/me/preferences`. The screen reacts at once; the save reads the preferences afresh first and replaces only
 * this page's entry, so it never writes back a stale copy of anything else, and saves run one at a time.
 */
export function useSectionPrefs(pageName: string, scope?: string) {
  const page = pageKey(pageName, scope)
  const { owner, user } = useWorkspace()
  const client = useQueryClient()
  const key = queryKeys.preferences(owner)
  const query = useQuery({ queryKey: key, queryFn: ({ signal }) => getPreferences(signal), enabled: !!user })
  const change = useMutation({
    scope: { id: 'preferences' },
    mutationFn: async (next: SectionPrefs) => {
      const current = await getPreferences()
      return savePreferences({ preferences: withSectionPrefs(current.data.preferences, page, next) })
    },
    onMutate: async (next) => {
      await client.cancelQueries({ queryKey: key })
      client.setQueryData(key, (old: typeof query.data) => (old ? { ...old, data: { ...old.data, preferences: withSectionPrefs(old.data.preferences, page, next) } } : old))
    },
    onError: () => void client.invalidateQueries({ queryKey: key }),
    onSuccess: (saved) => client.setQueryData(key, saved),
  })
  return { prefs: readSectionPrefs(query.data?.data.preferences, page), save: change.mutate, failed: change.isError }
}

/** Forgets every page's section choices (Settings). Reads the preferences afresh first, like a single save. */
export function useResetSections() {
  const { owner } = useWorkspace()
  const client = useQueryClient()
  return useMutation({
    scope: { id: 'preferences' },
    mutationFn: async () => savePreferences({ preferences: withoutSectionPrefs((await getPreferences()).data.preferences) }),
    onSuccess: (saved) => client.setQueryData(queryKeys.preferences(owner), saved),
  })
}
