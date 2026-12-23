import { LISTS } from '../../../shared/tools/listColumns'
import { useReportRows } from '../../../shared/tools/useReportRows'
import { useQuery } from '@tanstack/react-query'
import { useState } from 'react'
import { useSearchParams } from 'react-router'
import { getDecisionCalibration, listDecisionRequests } from '../../../shared/api/decisionEndpoints'
import { coordinationProblem } from '../../../shared/coordination/logic/coordination'
import { Banner } from '../../../shared/ui/Banner'
import { Button, LinkButton } from '../../../shared/ui/Button'
import { Card } from '../../../shared/ui/Card'
import { ExternalLink, Gavel } from '../../../shared/ui/icons'
import { PageHeader } from '../../../shared/ui/PageHeader'
import { PageLoading } from '../../../shared/ui/Skeleton'
import { formatDate } from '../../../shared/widgets/logic/format'
import { PART_LABEL, STATUS_LABEL, needsMeFirst, statusBadge } from '../logic/decisions'
import { kindLabel } from '../logic/decisionFigures'
import { NewDecisionDialog } from './NewDecisionDialog'
import { Picture } from '../../../shared/visual/ui/Picture'
import { useAskAboutMark } from '../../../shared/winston/useAskAboutMark'
import { decisionRail } from '../logic/pictures'

/** Decisions asked of you or by you (collaboration C8). Only the people named on a request can read it. */
export default function DecisionRequestsScreen() {
  const query = useQuery({ queryKey: ['decision-requests'], queryFn: ({ signal }) => listDecisionRequests(signal) })
  const [params, setParams] = useSearchParams()
  const caseId = params.get('caseId')
  const [asking, setAsking] = useState(false)
  const onAsk = useAskAboutMark('Decisions')
  const data = query.data?.data
  useReportRows(...LISTS.decisionRequests, data ? needsMeFirst(data.items) : [])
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
            <Picture id="decisions-due" data={decisionRail(data.items)} onAsk={onAsk} />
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
        <Calibration />
        {data && (asking || caseId) && <NewDecisionDialog people={data.people} caseId={caseId} onClose={() => { setAsking(false); if (caseId) setParams({}, { replace: true }) }} />}
      </div>
    </>
  )
}

/** Projected against actual by kind of decision (industry expansion V7b). Never by person. */
function Calibration() {
  const data = useQuery({ queryKey: ['decision-requests', 'calibration'], queryFn: ({ signal }) => getDecisionCalibration(signal) }).data?.data
  if (!data || data.lines.length === 0) return null
  return (
    <Card labelledBy="calibration-h">
      <h2 id="calibration-h">How projections turned out</h2>
      <ul className="plain">
        {data.lines.map((l) => (
          <li key={l.kind}>
            <strong>{kindLabel(l.kind)}</strong>: {l.medianDifferencePercent == null
              ? `${l.figures} reviewed, too few to say (needs ${data.minFigures})`
              : `actual typically ${l.medianDifferencePercent > 0 ? '+' : ''}${l.medianDifferencePercent}% of projected; ${l.withinTolerance} of ${l.figures} within ${data.tolerancePercent}%`}
          </li>
        ))}
      </ul>
    </Card>
  )
}
