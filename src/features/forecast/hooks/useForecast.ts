import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { getForecastAccuracy, getLeasingPaceForecast, getOccupancyForecast, listForecastVersions, listScenarios } from '../../../shared/api/endpoints'
import { queryKeys } from '../../../shared/api/queryKeys'
import { dashboardQuery } from '../../../shared/widgets/logic/dashboardQuery'
import { useWorkspace } from '../../../shared/workspace/useWorkspace'

const useFilters = () => {
  const { owner, selection } = useWorkspace()
  return { owner, filters: selection ? dashboardQuery(selection) : null }
}

export function usePaceForecast(enabled = true) {
  const { owner, filters } = useFilters()
  return useQuery({ queryKey: queryKeys.analytics(owner, 'forecast-pace', filters ?? {}), queryFn: ({ signal }) => getLeasingPaceForecast(filters ?? {}, signal), enabled: enabled && filters !== null })
}

export function useOccupancyForecast() {
  const { owner, filters } = useFilters()
  return useQuery({ queryKey: queryKeys.analytics(owner, 'forecast-occupancy', filters ?? {}), queryFn: ({ signal }) => getOccupancyForecast(filters ?? {}, signal), enabled: filters !== null })
}

export function useForecastVersions() {
  const { owner } = useWorkspace()
  return useQuery({ queryKey: queryKeys.analytics(owner, 'forecast-versions'), queryFn: ({ signal }) => listForecastVersions(signal) })
}

/** A write on versions or scenarios: refreshes the forecast lists afterwards. */
export function useForecastMutation<TArgs, TResult>(fn: (args: TArgs) => Promise<TResult>) {
  const qc = useQueryClient()
  const { owner } = useWorkspace()
  return useMutation({
    mutationFn: fn,
    onSuccess: () => Promise.all([
      qc.invalidateQueries({ queryKey: queryKeys.analytics(owner, 'forecast-versions') }),
      qc.invalidateQueries({ queryKey: queryKeys.analytics(owner, 'forecast-scenarios') }),
      qc.invalidateQueries({ queryKey: queryKeys.analytics(owner, 'forecast-accuracy') }),
    ]),
  })
}

export function useScenarios() {
  const { owner } = useWorkspace()
  return useQuery({ queryKey: queryKeys.analytics(owner, 'forecast-scenarios'), queryFn: ({ signal }) => listScenarios(signal) })
}

export function useForecastAccuracy() {
  const { owner } = useWorkspace()
  return useQuery({ queryKey: queryKeys.analytics(owner, 'forecast-accuracy'), queryFn: ({ signal }) => getForecastAccuracy(signal) })
}
