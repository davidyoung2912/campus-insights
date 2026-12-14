import { useQuery } from '@tanstack/react-query'
import { listChartMarkers } from '../../api/endpoints'
import { queryKeys } from '../../api/queryKeys'
import type { MycroftChartMarker } from '../../api/types'
import { canReadFindings } from '../../mycroft/liveModel'
import { useWorkspace } from '../../workspace/useWorkspace'
import { hasFindingMarks } from '../logic/chartFindings'

/**
 * What Mycroft has recorded about a chart's measure, for the findings list and the insight card. One query key, so both read it once. Empty for a measure no monitor watches and for a person
 * who hears about none of its findings.
 */
export function useChartMarks(metricCode?: string | null): { marks: MycroftChartMarker[]; monitored: boolean } {
  const { owner, user, selection } = useWorkspace()
  const propertyId = selection?.propertyId ?? undefined
  const code = hasFindingMarks(metricCode) ? metricCode! : ''
  const q = useQuery({
    queryKey: queryKeys.mycroft(owner, 'chart-markers', { metricCode: code, propertyId: propertyId ?? '' }),
    queryFn: ({ signal }) => listChartMarkers({ metricCode: code, propertyId }, signal),
    enabled: code !== '' && canReadFindings(user?.permissions),
    staleTime: 30_000,
  })
  return { marks: q.data?.data.items ?? [], monitored: code !== '' }
}
