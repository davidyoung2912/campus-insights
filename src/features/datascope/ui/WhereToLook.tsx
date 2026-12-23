import { useQuery } from '@tanstack/react-query'
import { lookDataScope } from '../../../shared/api/dataScopeEndpoints'
import { queryKeys } from '../../../shared/api/queryKeys'
import type { DataScopeAnalysisSpec } from '../../../shared/api/types'
import { Button } from '../../../shared/ui/Button'
import { Card } from '../../../shared/ui/Card'
import { Search } from '../../../shared/ui/icons'
import { useWorkspace } from '../../../shared/workspace/useWorkspace'
import { LOOK_TITLES, lookText } from '../logic/ask'

/** Up to three things worth a look in the first figure, by the server's fixed rules. It stays out of the way when there is nothing, or when it cannot be read. */
export function WhereToLook({ spec, open }: { spec: DataScopeAnalysisSpec; open: (next: DataScopeAnalysisSpec) => void }) {
  const { owner } = useWorkspace()
  // Only what the rules read, so rearranging rows does not ask again.
  const read: DataScopeAnalysisSpec = { dataset: spec.dataset, measures: spec.measures.slice(0, 1), filters: spec.filters, period: spec.period, asOfDate: spec.asOfDate }
  const query = useQuery({ queryKey: queryKeys.team(owner, 'datascope-look', JSON.stringify(read)), queryFn: ({ signal }) => lookDataScope(read, signal), retry: false })
  const cards = query.data?.data.cards ?? []
  if (cards.length === 0) return null
  return (
    <Card labelledBy="ds-look">
      <h2 id="ds-look">Where to look</h2>
      <ul className="ds-looks">
        {cards.map((c) => (
          <li key={c.kind}>
            <h3>{LOOK_TITLES[c.kind] ?? c.kind}</h3>
            <p>{lookText(c)}</p>
            <Button icon={Search} variant="secondary" onClick={() => open(c.spec)}>Look closer</Button>
          </li>
        ))}
      </ul>
    </Card>
  )
}
