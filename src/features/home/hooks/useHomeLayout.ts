import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { getDashboardLayout, getWidgetLibrary, saveDashboardLayout } from '../../../shared/api/endpoints'
import { queryKeys } from '../../../shared/api/queryKeys'
import { useWorkspace } from '../../../shared/workspace/useWorkspace'
import { DEFAULT_LIMITS, HOME_LAYOUT_CODE, parseLayout, type BoardLayout } from '../logic/board'

/** The person's saved arrangement of Home for their active role, what they could add to it, and a way to save it. The keys carry who is asking and which role. */
export function useHomeLayout(homePage: string) {
  const { owner, user } = useWorkspace()
  const persona = user?.activeRoleCode
  const qc = useQueryClient()
  const key = queryKeys.analytics(owner, 'home-layout', { persona: persona ?? '' })
  const query = useQuery({ queryKey: key, queryFn: ({ signal }) => getDashboardLayout(persona as string, HOME_LAYOUT_CODE, signal), enabled: !!persona, retry: false })
  const library = useQuery({ queryKey: queryKeys.analytics(owner, 'widget-library'), queryFn: ({ signal }) => getWidgetLibrary(signal), enabled: !!user, staleTime: 5 * 60_000 })
  const save = useMutation({
    mutationFn: (layout: BoardLayout) => saveDashboardLayout({ personaCode: persona as string, layoutCode: HOME_LAYOUT_CODE, layout }),
    onSuccess: () => qc.invalidateQueries({ queryKey: key }),
  })
  const data = library.data?.data
  return {
    layout: parseLayout(query.data?.data.layout, homePage),
    library: data?.items ?? [],
    limits: data ? { maxWidgets: data.maxWidgets, maxSourcePages: data.maxSourcePages } : DEFAULT_LIMITS,
    save,
    // Not offered until the saved layout has been read: saving before that would write over it.
    canSave: !!persona && query.isSuccess,
  }
}
