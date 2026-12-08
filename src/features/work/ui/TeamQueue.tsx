import { Link } from 'react-router'
import { useQuery } from '@tanstack/react-query'
import { claimAction, getTeamQueue } from '../../../shared/api/expansionEndpoints'
import { queryKeys } from '../../../shared/api/queryKeys'
import { saveProblem } from '../../../shared/property/saveProblem'
import { Banner } from '../../../shared/ui/Banner'
import { Button } from '../../../shared/ui/Button'
import { Card } from '../../../shared/ui/Card'
import { Check } from '../../../shared/ui/icons'
import { useWorkspace } from '../../../shared/workspace/useWorkspace'
import { useWorkMutation } from '../hooks/useWork'
import { teamLabel } from '../logic/collaborationModel'

/** Actions waiting for someone in one of your teams. Shown only when there is something to take. */
export function TeamQueue() {
  const { owner } = useWorkspace()
  const query = useQuery({ queryKey: queryKeys.work(owner, 'team-queue'), queryFn: ({ signal }) => getTeamQueue(signal) })
  const take = useWorkMutation((id: string) => claimAction(id))
  const items = query.data?.data.items ?? []
  if (items.length === 0) return null
  return (
    <Card>
      <h2>Waiting for your team</h2>
      {take.isError && <Banner kind="danger" title="Not taken"><p>{saveProblem(take.error)}</p></Banner>}
      <ul className="notes">
        {items.map((i) => (
          <li key={i.actionId} className="item">
            <p><Link to={`/work/actions/${i.actionId}`}>{i.title}</Link></p>
            <p className="item__meta">{i.propertyName} · {teamLabel(i.roleCode)}{i.dueDate ? ` · due ${i.dueDate}` : ''}</p>
            <div className="work-actions"><Button icon={Check} variant="secondary" disabled={take.isPending} onClick={() => take.mutate(i.actionId)}>Take it</Button></div>
          </li>
        ))}
      </ul>
    </Card>
  )
}
