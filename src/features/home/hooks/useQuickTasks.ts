import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { getDashboardLayout, listSavedViews, listTools, saveDashboardLayout } from '../../../shared/api/endpoints'
import { queryKeys } from '../../../shared/api/queryKeys'
import { PAGE_TOOLS, calcTools, offeredTools } from '../../../shared/tools/toolModel'
import { useWorkspace } from '../../../shared/workspace/useWorkspace'
import { TASKS_LAYOUT_CODE, availableTasks, parsePins, pinsFor, shownTasks } from '../logic/quickTasks'

/** The person's quick tasks for their active role, everything they could pin, and a way to save the pins (null puts the role's list back). */
export function useQuickTasks() {
  const { owner, user, filters } = useWorkspace()
  const client = useQueryClient()
  const persona = user?.activeRoleCode
  const permissions = user?.permissions ?? []
  const key = queryKeys.analytics(owner, 'home-tasks', { persona: persona ?? '' })
  const layout = useQuery({ queryKey: key, queryFn: ({ signal }) => getDashboardLayout(persona as string, TASKS_LAYOUT_CODE, signal), enabled: !!persona, retry: false })
  const tools = useQuery({ queryKey: queryKeys.tools(owner), queryFn: ({ signal }) => listTools(signal), enabled: !!user })
  const views = useQuery({ queryKey: queryKeys.reports(owner, 'views'), queryFn: ({ signal }) => listSavedViews(undefined, signal), enabled: permissions.includes('PORTFOLIO.READ') })

  // The change shows at once; saves go one at a time, in the order they were made.
  const save = useMutation({
    scope: { id: 'home-tasks' },
    mutationFn: (pins: string[] | null) => saveDashboardLayout({ personaCode: persona as string, layoutCode: TASKS_LAYOUT_CODE, layout: pins ? { pins } : {} }),
    onMutate: async (pins) => {
      await client.cancelQueries({ queryKey: key })
      client.setQueryData(key, (old: typeof layout.data) => (old ? { ...old, data: { ...old.data, layout: pins ? { pins } : {} } } : old))
    },
    onError: () => client.invalidateQueries({ queryKey: key }),
  })

  const available = availableTasks({
    permissions,
    tools: offeredTools([...calcTools(tools.data?.data.items ?? []), ...PAGE_TOOLS], permissions),
    views: views.data?.data.items ?? [],
    properties: filters?.properties.map((p) => p.propertyId) ?? [],
  })
  const pins = pinsFor(parsePins(layout.data?.data.layout), persona)
  return {
    pins,
    available,
    tasks: shownTasks(pins, available),
    // Drawn once the saved pins and the tool list have answered, so the row does not change under a finger.
    loading: !user || layout.isLoading || tools.isLoading,
    // Not offered when the saved pins could not be read: saving then would write over them.
    canEdit: layout.isSuccess,
    save,
  }
}
