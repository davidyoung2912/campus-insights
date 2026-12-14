import { useState } from 'react'
import { useQuery } from '@tanstack/react-query'
import { getRecommendations } from '../../api/endpoints'
import { queryKeys } from '../../api/queryKeys'
import { Button } from '../../ui/Button'
import { Lightbulb } from '../../ui/icons'
import { useWorkspace } from '../../workspace/useWorkspace'
import { hasRecommendations, recommendationPermission } from '../logic/recommendation'
import { InsightCard } from './InsightCard'
import { useChartMarks } from './useChartMarks'

/**
 * Suggested next steps under a chart (Phase 27 C5). Asked for on a click, so no other chart and no other visit pays for it. The steps come from playbooks chosen by the server, the evidence
 * carries a label on every line, and a step opens the New action dialog pre-filled for the person to review and save. It says what to check and when to re-measure; it never says why.
 */
export function ChartRecommendations({ metricCode }: { metricCode?: string | null }) {
  const { owner, user, selection } = useWorkspace()
  const [open, setOpen] = useState(false)
  const propertyId = selection?.propertyId ?? undefined
  const code = hasRecommendations(metricCode) ? metricCode! : ''
  const allowed = code !== '' && !!user?.permissions?.includes(recommendationPermission(code))
  const { marks, monitored } = useChartMarks(metricCode)
  const q = useQuery({
    queryKey: queryKeys.recommendation(owner, code, propertyId ?? ''),
    queryFn: ({ signal }) => getRecommendations({ metricCode: code, propertyId }, signal),
    enabled: allowed && open,
    staleTime: 60_000,
  })
  if (!allowed) return null
  const r = q.data?.data
  return (
    <section className="chart__recommend" aria-label="Suggested next steps">
      {!open && <Button icon={Lightbulb} variant="tertiary" className="btn--small" onClick={() => setOpen(true)}>Suggest next steps</Button>}
      {open && q.isPending && <p className="muted" role="status">Working out the next steps.</p>}
      {open && q.isError && <p className="field__error" role="alert">The next steps could not be worked out. Try again later.</p>}
      {r && <h4 className="chart__findings-title">Suggested next steps</h4>}
      {r && <InsightCard rec={r} marks={marks} monitored={monitored} />}
    </section>
  )
}
