import { useQuery } from '@tanstack/react-query'
import { useState } from 'react'
import { useSearchParams } from 'react-router'
import { listDecisionRequests } from '../../../shared/api/decisionEndpoints'
import { coordinationProblem } from '../../../shared/coordination/logic/coordination'
import { Banner } from '../../../shared/ui/Banner'
import { Button, LinkButton } from '../../../shared/ui/Button'
import { Card } from '../../../shared/ui/Card'
import { ExternalLink, Gavel } from '../../../shared/ui/icons'
import { PageHeader } from '../../../shared/ui/PageHeader'
import { PageLoading } from '../../../shared/ui/Skeleton'
import { formatDate } from '../../../shared/widgets/logic/format'
import { PART_LABEL, STATUS_LABEL, needsMeFirst, statusBadge } from '../logic/decisions'
import { NewDecisionDialog } from './NewDecisionDialog'

/** Decisions asked of you or by you (collaboration C8). Only the people named on a request can read it. */
export default function DecisionRequestsScreen() {
  const query = useQuery({ queryKey: ['decision-requests'], queryFn: ({ signal }) => listDecisionRequests(signal) })
  const [params, setParams] = useSearchParams()
  const caseId = params.get('caseId')
  const [asking, setAsking] = useState(false)
  const data = query.data?.data
  return (
    <>
      <PageHeader title="Decisions" subtext="Asked of you or by you" icon={Gavel} back />
      <div className="page">
        {query.isPending && <PageLoading label="Loading decisions" />}
        {query.isError && <Banner kind="warning" title="Decisions could not be loaded"><p>{coordinationProblem(query.error)}</p></Banner>}
        {data && (
          <Card labelledBy="decisions-h">
            <h2 id="decisions-h">Requests</h2>
            <div className="work-actions">
              <Button icon={Gavel} onClick={() => setAsking(true)}>Ask for a decision</Button>
              <LinkButton icon={ExternalLink} variant="secondary" to="/me/decisions">Decision register</LinkButton>
            </div>
            {data.items.length === 0 && <p className="muted">Nothing has been asked.</p>}
            <section className="item-list" aria-label="Decision requests">
              <ul>
                {needsMeFirst(data.items).map((d) => (
                  <li key={d.id} className="item">
                    <p className="item__title">{d.title}</p>
                    <p className="item__meta">
                      <span className={`badge ${statusBadge(d.status, d.late)}`}>{d.late ? 'Late' : STATUS_LABEL[d.status] ?? d.status}</span>
                      <span>{PART_LABEL[d.myPart] ?? d.myPart}</span>
                      <span>{d.deciderName} decides by {formatDate(d.neededBy)}</span>
                      {d.propertyName && <span>{d.propertyName}</span>}
                    </p>
                    <div className="work-actions"><LinkButton icon={ExternalLink} variant={d.needsMe ? 'primary' : 'tertiary'} to={`/work/decision-requests/${d.id}`}>Open</LinkButton></div>
                  </li>
                ))}
              </ul>
            </section>
          </Card>
        )}
        {data && (asking || caseId) && <NewDecisionDialog people={data.people} caseId={caseId} onClose={() => { setAsking(false); if (caseId) setParams({}, { replace: true }) }} />}
      </div>
    </>
  )
}
