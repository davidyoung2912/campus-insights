import { useQuery } from '@tanstack/react-query'
import { getCommMeasures } from '../../../shared/api/inboxEndpoints'
import { queryKeys } from '../../../shared/api/queryKeys'
import { Card } from '../../../shared/ui/Card'
import { useWorkspace } from '../../../shared/workspace/useWorkspace'
import { saveProblem } from '../../../shared/property/saveProblem'
import { measureText } from '../logic/measures'

/** How work moves (plan 8.4): process measures for the map's managers. They never rank people. */
export function WorkMeasuresCard() {
  const { owner } = useWorkspace()
  const query = useQuery({ queryKey: queryKeys.work(owner, 'comm-measures'), queryFn: ({ signal }) => getCommMeasures(signal) })
  if (query.isPending) return null
  if (query.isError) return <Card><h2 className="chart__title">How work moves</h2><p>{saveProblem(query.error)}</p></Card>
  const data = query.data.data
  return (
    <Card>
      <h2 className="chart__title">How work moves</h2>
      <p className="muted">The last {data.days} days. These describe the process and never rank people. Response times are starting values.</p>
      <dl>
        {data.measures.map((m) => (
          <div key={m.code}>
            <dt><strong>{m.label}: {measureText(m)}</strong></dt>
            <dd className="muted">{m.definition}</dd>
          </div>
        ))}
      </dl>
    </Card>
  )
}
