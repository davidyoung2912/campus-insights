import { Picture } from '../../../shared/visual/ui/Picture'
import { useHelpAboutPictures } from '../../../shared/visual/ui/useHelpAboutPictures'
import { agreementRowId, reviewRailPicture, summaryBedsPicture, summaryOccupancyPicture } from '../domain/connectPictures'
import { isApiError } from '../../../shared/api/errors'
import { Banner } from '../../../shared/ui/Banner'
import { Button } from '../../../shared/ui/Button'
import { Card } from '../../../shared/ui/Card'
import { ListChecks } from '../../../shared/ui/icons'
import { Skeleton } from '../../../shared/ui/Skeleton'
import { accessSummary, actionsText, agreementTone, canSeeSummary, countText, occupancyText, reviewSummary } from '../domain/connectAgreements'
import { formatDay } from '../domain/familyTasks'
import { useConnectAgreements } from '../hooks/useConnectAgreements'
import { useConnectSummary } from '../hooks/useConnectSummary'
import { useConstituent } from '../hooks/constituentContext'
import { canSeePackages, canSeeScorecard } from '../../../shared/connect/connectReporting'
import { canSeeObligations } from '../../../shared/connect/connectObligations'
import { Obligations } from './ConnectObligations'
import { canSeeRoom } from '../../../shared/connect/connectRoom'
import { EvidenceRoom } from './ConnectEvidenceRoom'
import { ReportingPackages, Scorecard } from './ConnectReporting'

/** The read-only property summary under one agreement: bed counts only, small counts hidden by the server and said so. */
function PropertySummary({ agreementId, relationshipId }: { agreementId: string; relationshipId: string | undefined }) {
  const q = useConnectSummary(agreementId, relationshipId, true)
  const ask = useHelpAboutPictures()
  if (q.isPending) return <Skeleton height="5rem" />
  if (!q.data) return <p className="muted" role="status">The property summary could not load. Nothing was changed.</p>
  const s = q.data.data
  const f = s.smallNumberFloor
  return (
    <section aria-label={`Property summary for ${s.propertyName}`}>
      <h4>Property summary</h4>
      <Picture id={`connect-beds-${agreementId}`} data={summaryBedsPicture(s)} points={[]} onAsk={ask} />
      <Picture id={`connect-occupancy-${agreementId}`} data={summaryOccupancyPicture(s)} points={[]} onAsk={ask} />
      <dl>
        <dt>Rentable beds</dt><dd>{countText(s.rentableBeds, f)}</dd>
        <dt>Leased beds</dt><dd>{countText(s.leasedBeds, f)}</dd>
        <dt>Vacant beds</dt><dd>{countText(s.vacantBeds, f)}</dd>
        <dt>Leased occupancy</dt><dd>{occupancyText(s.leasedOccupancy, f)}</dd>
      </dl>
      {s.buildings.length > 0 && (
        <table>
          <caption>Beds by building</caption>
          <thead><tr><th scope="col">Building</th><th scope="col">Rentable</th><th scope="col">Leased</th><th scope="col">Vacant</th></tr></thead>
          <tbody>
            {s.buildings.map((b) => (
              <tr key={b.code}><th scope="row">{b.name}</th><td>{countText(b.rentableBeds, f)}</td><td>{countText(b.leasedBeds, f)}</td><td>{countText(b.vacantBeds, f)}</td></tr>
            ))}
          </tbody>
        </table>
      )}
      <p className="muted">{s.suppressionNote} {s.basis}</p>
    </section>
  )
}

/** Me, for a partner person: the organization, each agreement's access state, the aggregation level, what it permits for the person's role and the projects attached. */
export function ConnectAgreements() {
  const { me } = useConstituent()
  const query = useConnectAgreements(me?.relationship.id)
  const ask = useHelpAboutPictures()
  if (!query.data) {
    if (query.isPending) return <Skeleton height="8rem" />
    return (
      <Banner kind="warning" title="Your agreements could not load" action={<Button icon={ListChecks} variant="secondary" onClick={() => void query.refetch()}>Try again</Button>}>
        <p>{isApiError(query.error) && query.error.code === 'forbidden' ? 'Your relationship does not include these pages.' : 'The server could not be reached. Nothing was changed.'}</p>
      </Banner>
    )
  }
  const d = query.data.data
  return (
    <>
      <Card labelledBy="con-org-h">
        <h2 id="con-org-h">{d.organizationName}</h2>
        <p className="muted">As of {formatDay(d.asOfDate)}. You are signed in as {d.roleName.toLowerCase()}.</p>
        <p className="muted">{d.note}</p>
      </Card>
      {d.agreements.length === 0 && <Banner kind="info" title="No agreements yet"><p>Your organization has no agreement set up for Campus Connect.</p></Banner>}
      {d.agreements.map((a) => (
        <Card key={a.id} labelledBy={`con-ag-${a.id}`}>
          <h3 id={`con-ag-${a.id}`}>{a.agreementCode}: {a.propertyName}</h3>
          <Picture id={`connect-review-${a.id}`} data={reviewRailPicture(a, d.asOfDate)} points={[]} onAsk={ask} />
          <p><span className={`family-badge family-badge--${agreementTone(a.state)}`}>{a.stateLabel}</span></p>
          <p role="status" id={agreementRowId(a.id)}>{accessSummary(a)}</p>
          <p className="muted">{a.universityName}. Shown at this level: {a.aggregationLevelTitle.toLowerCase()}. {reviewSummary(a, formatDay)}{a.endDate ? ` Access ends ${formatDay(a.endDate)}.` : ''}</p>
          {a.entitlements.length > 0 && (
            <ul>
              {a.entitlements.map((e) => <li key={e.productCode}><strong>{e.productTitle}</strong>: {actionsText(e.actionTitles)}</li>)}
            </ul>
          )}
          {canSeeSummary(a) && <PropertySummary agreementId={a.id} relationshipId={me?.relationship.id} />}
          {canSeeScorecard(a) && <Scorecard agreementId={a.id} relationshipId={me?.relationship.id} />}
          {canSeePackages(a) && <ReportingPackages agreementId={a.id} relationshipId={me?.relationship.id} />}
          {canSeeObligations(a) && <Obligations agreementId={a.id} relationshipId={me?.relationship.id} />}
          {canSeeRoom(a) && <EvidenceRoom agreementId={a.id} relationshipId={me?.relationship.id} />}
          {a.projects.length > 0 && (
            <>
              <h4>Projects</h4>
              <ul>{a.projects.map((p) => <li key={p.code}>{p.code}: {p.name}</li>)}</ul>
            </>
          )}
        </Card>
      ))}
      <Card labelledBy="con-excl-h">
        <h2 id="con-excl-h">Never shared</h2>
        <ul>{d.excludedData.map((x) => <li key={x}>{x}</li>)}</ul>
      </Card>
    </>
  )
}
