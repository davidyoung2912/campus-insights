import { isApiError } from '../../../shared/api/errors'
import { Banner } from '../../../shared/ui/Banner'
import { Button } from '../../../shared/ui/Button'
import { Card } from '../../../shared/ui/Card'
import { ListChecks } from '../../../shared/ui/icons'
import { Skeleton } from '../../../shared/ui/Skeleton'
import { Picture } from '../../../shared/visual/ui/Picture'
import { useHelpAboutPictures } from '../../../shared/visual/ui/useHelpAboutPictures'
import { documentRowId, expiryRailPicture, rosterSplitPicture, workerRowId } from '../domain/crewMorePictures'
import { coverageSummary, documentTone, offerSummary, rosterSummary, stateTone } from '../domain/crewCompany'
import { formatDay } from '../domain/familyTasks'
import { useConstituent } from '../hooks/constituentContext'
import { useCrewCompany } from '../hooks/useCrewCompany'
import { CrewOwnPerformance } from './CrewOwnPerformance'

/** Me, for a vendor person: the company, whether new work can be offered, approved properties and, by role, the roster and compliance documents. */
export function CrewCompany() {
  const { me } = useConstituent()
  const query = useCrewCompany(me?.relationship.id)
  const ask = useHelpAboutPictures()
  if (!query.data) {
    if (query.isPending) return <Skeleton height="8rem" />
    return (
      <Banner kind="warning" title="Your company could not load" action={<Button icon={ListChecks} variant="secondary" onClick={() => void query.refetch()}>Try again</Button>}>
        <p>{isApiError(query.error) && query.error.code === 'forbidden' ? 'Your relationship does not include these pages.' : 'The server could not be reached. Nothing was changed.'}</p>
      </Banner>
    )
  }
  const c = query.data.data
  return (
    <>
      <Card labelledBy="crew-co-h">
        <h2 id="crew-co-h">{c.companyName}</h2>
        <p><span className={`family-badge family-badge--${stateTone(c.companyState)}`}>{c.companyStateLabel}</span></p>
        <p role="status">{offerSummary(c)}</p>
        <p className="muted">As of {formatDay(c.asOfDate)}. You are signed in as {c.roleName.toLowerCase()}.</p>
        {c.categories.length > 0 && <p>Trades: {c.categories.join(', ')}.</p>}
        <h3>Approved properties</h3>
        <p className="muted">{coverageSummary(c.coverage)}</p>
        {c.coverage.length > 0 && (
          <ul>
            {c.coverage.map((p) => (
              <li key={p.propertyName}>{p.propertyName}: {p.approved ? (p.approvedUntil ? `approved until ${formatDay(p.approvedUntil)}` : 'approved') : `approval ended ${p.approvedUntil ? formatDay(p.approvedUntil) : ''}`}</li>
            ))}
          </ul>
        )}
        <p className="muted">{c.note}</p>
      </Card>
      {['ADMIN', 'DISPATCHER', 'SUPERVISOR'].includes(c.roleCode) && <CrewOwnPerformance relationshipId={me?.relationship.id} />}
      {c.workers.length > 0 && <Picture id="crew-roster" data={rosterSplitPicture(c)} points={[]} onAsk={ask} />}
      {c.workers.length > 0 && (
        <Card labelledBy="crew-roster-h">
          <h2 id="crew-roster-h">Roster</h2>
          <p className="muted">{rosterSummary(c.workers)}.</p>
          <ul>
            {c.workers.map((w) => (
              <li key={w.id} id={workerRowId(w.id)}>
                <strong>{w.givenName}{w.isYou ? ' (you)' : ''}</strong>, {w.roleName.toLowerCase()} <span className={`family-badge family-badge--${stateTone(w.state)}`}>{w.stateLabel}</span>
                {w.blockReason && <span className="muted"> {w.blockReason}</span>}
              </li>
            ))}
          </ul>
        </Card>
      )}
      {c.documents.length > 0 && <Picture id="crew-expiry" data={expiryRailPicture(c)} points={[]} onAsk={ask} />}
      {c.documents.length > 0 && (
        <Card labelledBy="crew-docs-h">
          <h2 id="crew-docs-h">Compliance documents</h2>
          <ul>
            {c.documents.map((d) => (
              <li key={d.code} id={documentRowId(d.code)}>
                <strong>{d.title}</strong>{d.required ? ' (required)' : ''} <span className={`family-badge family-badge--${documentTone(d.state)}`}>{d.stateLabel}</span>
                {d.expiryDate && <span className="muted"> ends {formatDay(d.expiryDate)}{d.referenceCode ? `, ref ${d.referenceCode}` : ''}</span>}
              </li>
            ))}
          </ul>
        </Card>
      )}
    </>
  )
}
