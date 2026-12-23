import { useQuery } from '@tanstack/react-query'
import { getCrewBatchesForProperty } from '../../../shared/api/crewEndpoints'
import { isApiError } from '../../../shared/api/errors'
import { queryKeys } from '../../../shared/api/queryKeys'
import { useSession } from '../../../shared/auth/useSession'
import { Banner } from '../../../shared/ui/Banner'
import { Card } from '../../../shared/ui/Card'
import { Skeleton } from '../../../shared/ui/Skeleton'
import { batchTitle, crewsSummary, notReadyCount, progressText, readinessTone, stateTone } from '../logic/turnCrews'
import { Picture } from '../../../shared/visual/ui/Picture'
import { useAskAboutMark } from '../../../shared/winston/useAskAboutMark'
import { crewDayPicture } from '../logic/pictures'

const day = (iso: string) => new Date(iso + 'T00:00:00Z').toLocaleDateString('en-GB', { day: 'numeric', month: 'short', year: 'numeric', timeZone: 'UTC' })

/**
 * Campus Crew turn crews (CRW5), the property's side: the batches vendor crews have planned at the properties the person can see, with each unit's readiness read from the turn board. Read only:
 * a batch never moves a turn, and no worker is named.
 */
export function TurnCrewsCard() {
  const userId = useSession()?.user.userId ?? ''
  const query = useQuery({ queryKey: queryKeys.work({ userId, persona: null }, 'crew-batches'), queryFn: ({ signal }) => getCrewBatchesForProperty(signal) })
  const onAsk = useAskAboutMark('Turn crews')
  if (query.isPending) return <Skeleton height="6rem" />
  if (query.isError) return <Banner kind="danger" title="The crew batches could not load"><p>{isApiError(query.error) ? query.error.message : 'The server could not be reached.'}</p></Banner>
  const d = query.data.data
  return (
    <Card labelledBy="turn-crews-h">
      <h2 id="turn-crews-h">Turn crews</h2>
      <p role="status"><strong>{crewsSummary(d)}</strong></p>
      <p className="muted">As of {day(d.asOfDate)}. {d.note}</p>
      <Picture id="turn-crews" data={crewDayPicture(d)} onAsk={onAsk} />
      {d.batches.length > 0 && (
        <ul className="card-list">
          {d.batches.map((b) => (
            <li key={b.id} id={`crew-batch-${b.id}`} className="card-item">
              <h3>{batchTitle(b)}</h3>
              <p>
                <span className={`family-badge family-badge--${stateTone(b.state)}`}>{b.stateLabel}</span> {day(b.workDate)} · {b.companyName} · {progressText(b)}
              </p>
              {notReadyCount(b) > 0 && <p className="muted">{notReadyCount(b)} {notReadyCount(b) === 1 ? 'unit is' : 'units are'} not ready for this phase on the turn board yet.</p>}
              <ul className="notes">
                {b.units.map((u) => (
                  <li key={u.turnId}>
                    Unit {u.unitCode}: {u.stateLabel.toLowerCase()}{u.reasonTitle ? ` (${u.reasonTitle.toLowerCase()})` : ''}.{' '}
                    <span className={`family-badge family-badge--${readinessTone(u.readiness)}`}>{u.readinessLabel}</span>
                  </li>
                ))}
              </ul>
            </li>
          ))}
        </ul>
      )}
    </Card>
  )
}
