import { Picture } from '../../../shared/visual/ui/Picture'
import { useHelpAboutPictures } from '../../../shared/visual/ui/useHelpAboutPictures'
import { packageDotPictures, scorecardPictures } from '../domain/connectPictures'
import { formatDay } from '../domain/familyTasks'
import { measureText, refreshText } from '../../../shared/connect/connectReporting'
import { useConnectPackages, useConnectScorecard } from '../hooks/useConnectReporting'
import { Skeleton } from '../../../shared/ui/Skeleton'
import type { ConnectScorecardMeasureData } from '../../../shared/api/types'

function MeasureList({ measures, floor }: { measures: readonly ConnectScorecardMeasureData[]; floor: number }) {
  return (
    <dl>
      {measures.map((m) => (
        <div key={m.code}>
          <dt>{m.name}</dt>
          <dd>
            {measureText(m, floor)}
            <br />
            <span className="muted">{m.definition} {m.source} {refreshText(m.refreshedOn, formatDay)}</span>
          </dd>
        </div>
      ))}
    </dl>
  )
}

/** The live scorecard under one agreement: each agreed measure with its definition, source note and refresh date. The server hides a small value and says why. */
export function Scorecard({ agreementId, relationshipId }: { agreementId: string; relationshipId: string | undefined }) {
  const q = useConnectScorecard(agreementId, relationshipId, true)
  const ask = useHelpAboutPictures()
  if (q.isPending) return <Skeleton height="5rem" />
  if (!q.data) return <p className="muted" role="status">The scorecard could not load. Nothing was changed.</p>
  const s = q.data.data
  return (
    <section aria-label={`Scorecard for ${s.propertyName}`}>
      <h4>Scorecard</h4>
      {scorecardPictures(s).map((p) => <Picture key={p.key} id={`connect-scorecard-${p.key}-${agreementId}`} data={p.data} points={[]} onAsk={ask} />)}
      <MeasureList measures={s.measures} floor={s.smallNumberFloor} />
      <p className="muted">{s.suppressionNote}</p>
    </section>
  )
}

/** The approved reporting packages: frozen copies of the scorecard. A package appears only after someone other than its author approved it. */
export function ReportingPackages({ agreementId, relationshipId }: { agreementId: string; relationshipId: string | undefined }) {
  const q = useConnectPackages(agreementId, relationshipId, true)
  const ask = useHelpAboutPictures()
  if (q.isPending) return <Skeleton height="4rem" />
  if (!q.data) return <p className="muted" role="status">The reporting packages could not load. Nothing was changed.</p>
  const d = q.data.data
  return (
    <section aria-label={`Reporting packages for ${d.agreementCode}`}>
      <h4>Reporting packages</h4>
      {packageDotPictures(d).map((p) => <Picture key={p.key} id={`connect-packs-${p.key}-${agreementId}`} data={p.data} points={[]} onAsk={ask} />)}
      {d.packages.length === 0 && <p>No approved package yet.</p>}
      {d.packages.map((p) => (
        <article key={p.id} aria-label={p.title}>
          <h5>{p.title}</h5>
          <p className="muted">As of {formatDay(p.asOfDate)}{p.approvedOn ? `, approved ${formatDay(p.approvedOn)}` : ''}.</p>
          <MeasureList measures={p.measures} floor={d.smallNumberFloor} />
        </article>
      ))}
      <p className="muted">{d.note}</p>
    </section>
  )
}
