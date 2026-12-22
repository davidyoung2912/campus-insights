import { useQuery } from '@tanstack/react-query'
import { getTurnMoveOuts } from '../../../shared/api/expansionEndpoints'
import { queryKeys } from '../../../shared/api/queryKeys'
import { Card } from '../../../shared/ui/Card'
import { useWorkspace } from '../../../shared/workspace/useWorkspace'

/** Units whose residents have booked a move-out time in Campus Living (CL12). Unit codes only; it moves no turn stage. */
export function MoveOutsCard({ propertyId }: { propertyId: string }) {
  const { owner } = useWorkspace()
  const q = useQuery({ queryKey: queryKeys.analytics(owner, 'turn-move-outs', { propertyId }), queryFn: ({ signal }) => getTurnMoveOuts(propertyId, signal), select: (a) => a.data })
  if (!q.data || q.data.items.length === 0) return null
  return (
    <Card labelledBy="tm-h">
      <h2 id="tm-h">Resident move-outs</h2>
      <p className="muted">{q.data.note}</p>
      <ul>
        {q.data.items.map((i) => (
          <li key={i.unitCode + i.leaseEnd}>
            <strong>{i.unitCode}</strong>: lease ends {i.leaseEnd}.{' '}
            {i.keysReturned ? 'Keys returned.' : i.keysBookedOn ? `Key return booked ${i.keysBookedOn}.` : 'Key return not booked.'}
            {i.inspectionOn && ` Inspection ${i.inspectionOn}.`}
          </li>
        ))}
      </ul>
    </Card>
  )
}
