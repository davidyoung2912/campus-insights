import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { getDashboardLayout, saveDashboardLayout } from '../../../shared/api/endpoints'
import { queryKeys } from '../../../shared/api/queryKeys'
import { useWorkspace } from '../../../shared/workspace/useWorkspace'
import { EMPTY_LAYOUT, HOME_LAYOUT_CODE, parseLayout, type HomeLayout } from '../logic/home'

/** The person's saved arrangement of Home for their active role, and a way to save or reset it. The key carries who is asking and which role. */
export function useHomeLayout() {
  const { owner, user } = useWorkspace()
  const persona = user?.activeRoleCode
  const qc = useQueryClient()
  const key = queryKeys.analytics(owner, 'home-layout', { persona: persona ?? '' })
  const query = useQuery({ queryKey: key, queryFn: ({ signal }) => getDashboardLayout(persona as string, HOME_LAYOUT_CODE, signal), enabled: !!persona, retry: false })
  const save = useMutation({
    mutationFn: (layout: HomeLayout) => saveDashboardLayout({ personaCode: persona as string, layoutCode: HOME_LAYOUT_CODE, layout }),
    onSuccess: () => qc.invalidateQueries({ queryKey: key }),
  })
  return { layout: parseLayout(query.data?.data.layout) ?? EMPTY_LAYOUT, loading: query.isLoading, save, canSave: !!persona }
}
