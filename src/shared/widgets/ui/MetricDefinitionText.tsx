import { useQuery } from '@tanstack/react-query'
import { getMetricDefinition } from '../../api/endpoints'
import { queryKeys } from '../../api/queryKeys'
import { useWorkspace } from '../../workspace/useWorkspace'

/** The definition's words, for roles the server lets read them. */
export function MetricDefinitionText({ code, heading = true }: { code: string; heading?: boolean }) {
  const { owner, user } = useWorkspace()
  const allowed = user?.permissions.includes('PORTFOLIO.READ') ?? false
  const q = useQuery({ queryKey: queryKeys.analytics(owner, 'metric-definition', { code }), queryFn: ({ signal }) => getMetricDefinition(code, signal), enabled: allowed })
  if (!allowed) return <p className="muted">The written definition is not part of your access.</p>
  if (q.isPending) return <p className="muted">Loading the definition…</p>
  if (q.isError) return <p className="muted">The written definition could not be loaded.</p>
  const d = q.data.data
  return (
    <section className="tool-card metric-def">
      {heading && <h4>Definition</h4>}
      <p>{d.definitionText}</p>
      {d.formulaText && <p className="metric-def__formula"><strong>Formula:</strong> {d.formulaText}</p>}
      {(d.caveats ?? []).map((c) => <p key={c} className="muted">{c}</p>)}
    </section>
  )
}
