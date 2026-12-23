import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { Link } from 'react-router'
import { answerIncidentCheck, answerLivingIncidentCheck, listIncidents } from '../../api/incidentEndpoints'
import type { IncidentSummary } from '../../api/types'
import { Banner } from '../../ui/Banner'
import { Button } from '../../ui/Button'
import { ShieldCheck } from '../../ui/icons'
import { PageLoading } from '../../ui/Skeleton'
import { formatDate } from '../../widgets/logic/format'
import { Picture } from '../../visual/ui/Picture'
import { coordinationProblem } from '../logic/coordination'
import { teamIncidentRiver } from '../logic/pictures'
import { incidentState, severityTone } from '../logic/incidents'

export const EMERGENCY_NOTE = 'This is not an alarm system. If anyone is in danger, call the emergency services first.'

/** Incidents as rows. Campus Insights opens one by address; the Living team reads the list and answers the check. */
export function IncidentRows({ items, base }: { items: readonly IncidentSummary[]; base: '' | '/living/team' }) {
  const client = useQueryClient()
  const safe = useMutation({
    mutationFn: (incidentId: string) => (base ? answerLivingIncidentCheck : answerIncidentCheck)(incidentId),
    onSuccess: () => { void client.invalidateQueries({ queryKey: ['incidents', base] }) },
  })
  if (items.length === 0) return <p className="muted">No incidents at your properties.</p>
  return (
    <section className="item-list" aria-label="Incidents">
      {safe.isError && <Banner kind="danger" title="Your answer was not saved"><p>{coordinationProblem(safe.error)}</p></Banner>}
      <ul>
        {items.map((i) => (
          <li className="item" key={i.id} id={`incident-${i.id}`}>
            <p className="item__title">{base ? i.title : <Link to={`/work/incidents/${i.id}`}>{i.title}</Link>}</p>
            <p className="item__meta">
              <span className={`badge badge--${severityTone(i.severity)}`}>{i.severity.toLowerCase()}</span>
              <span className="badge badge--info">{incidentState(i.state)}</span>
              {i.reportLate && <span className="badge badge--bad">Report late</span>}
              <span>{i.reference}</span>
              <span>{i.properties.join(', ')}</span>
              <span>{formatDate(i.declaredAtUtc.slice(0, 10))}</span>
            </p>
            {i.checkWaiting && <div className="work-actions"><Button icon={ShieldCheck} disabled={safe.isPending} onClick={() => safe.mutate(i.id)}>I am reachable and safe</Button></div>}
          </li>
        ))}
      </ul>
    </section>
  )
}

/** The Living team's view: what is open and whether they have answered. */
export function TeamIncidentList() {
  const query = useQuery({ queryKey: ['incidents', '/living/team'], queryFn: ({ signal }) => listIncidents('/living/team', signal) })
  return (
    <>
      <p className="muted">{EMERGENCY_NOTE}</p>
      {query.isPending && <PageLoading label="Loading incidents" />}
      {query.isError && <Banner kind="warning" title="Incidents could not be loaded"><p>{coordinationProblem(query.error)}</p></Banner>}
      {query.data && <Picture id="team-incidents" data={teamIncidentRiver(query.data.data.items)} />}
      {query.data && <IncidentRows items={query.data.data.items} base="/living/team" />}
    </>
  )
}
