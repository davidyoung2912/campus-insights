import { Link } from 'react-router'
import { Card } from '../../../shared/ui/Card'
import { Button } from '../../../shared/ui/Button'
import { FileText, Printer } from '../../../shared/ui/icons'
import { PageHeader } from '../../../shared/ui/PageHeader'
import { PageLoading } from '../../../shared/ui/Skeleton'
import { longDate } from '../domain/livingNav'
import { STATUS_LABELS } from '../domain/touchpointView'
import { useLiving } from '../hooks/livingContext'
import { useRequests } from '../hooks/useDaily'
import { useInspection } from '../hooks/useMoveIn'
import { useTouchpointList } from '../hooks/useTouchpoints'
import { Picture } from '../../../shared/visual/ui/Picture'
import { useHelpAboutPictures } from '../../../shared/visual/ui/useHelpAboutPictures'
import { recordsPicture } from '../domain/residentPictures'

const LOAD_FAILED = 'This part could not load. Try again later.'

/** My records: the lease, what was confirmed or disputed, the move-in record and repairs, together and printable. Read from the same answers the other pages use. */
export default function LivingRecords() {
  const { me } = useLiving()
  const updates = useTouchpointList('ACKNOWLEDGEMENT', 'all')
  const inspection = useInspection()
  const requests = useRequests()
  const ask = useHelpAboutPictures()
  if (!me) return null
  const { profile } = me
  const recorded = inspection.data?.areas.filter((a) => a.condition !== null && a.condition !== undefined) ?? []
  return (
    <>
      <PageHeader title="My records" subtext="Your lease, confirmations, move-in record and repairs" icon={FileText} back />
      <div className="page">
        <p className="row"><Button icon={Printer} variant="secondary" onClick={() => window.print()}>Print</Button></p>
        <Picture id="living-records" data={recordsPicture(updates.data?.items ?? [], requests.data?.items ?? [])} points={[]} onAsk={ask} />
        <Card labelledBy="lv-rec-lease">
          <h2 id="lv-rec-lease">Lease</h2>
          <dl className="living-facts">
            <div><dt>Home</dt><dd>{profile.propertyName}, unit {profile.unitCode}</dd></div>
            <div><dt>Lease starts</dt><dd>{longDate(profile.leaseStart)}</dd></div>
            <div><dt>Lease ends</dt><dd>{longDate(profile.leaseEnd)}</dd></div>
          </dl>
        </Card>
        <Card labelledBy="lv-rec-ack">
          <h2 id="lv-rec-ack">Things you were asked to confirm</h2>
          {updates.isLoading ? <PageLoading /> : updates.isError ? <p>{LOAD_FAILED}</p> : (updates.data?.items.length ?? 0) === 0 ? <p className="muted">Nothing yet.</p> : (
            <ul className="living-sections">
              {updates.data!.items.map((i) => <li key={i.id}><Link to={`/living/updates/${i.id}`}>{i.title}</Link><span className="muted">{longDate(i.issuedOn)} · {STATUS_LABELS[i.status] ?? i.status}</span></li>)}
            </ul>
          )}
        </Card>
        <Card labelledBy="lv-rec-in">
          <h2 id="lv-rec-in">Move-in record</h2>
          {inspection.isLoading ? <PageLoading /> : inspection.isError ? <p>{LOAD_FAILED}</p> : recorded.length === 0 ? <p className="muted">No inspection answers yet.</p> : (
            <dl className="living-facts">
              {recorded.map((a) => <div key={a.code}><dt>{a.label}</dt><dd>{a.condition}{a.note ? `: ${a.note}` : ''}</dd></div>)}
            </dl>
          )}
        </Card>
        <Card labelledBy="lv-rec-fix">
          <h2 id="lv-rec-fix">Repairs</h2>
          {requests.isLoading ? <PageLoading /> : requests.isError ? <p>{LOAD_FAILED}</p> : (requests.data?.items.length ?? 0) === 0 ? <p className="muted">Nothing reported.</p> : (
            <ul className="living-sections">
              {requests.data!.items.map((r) => <li key={r.id}><span>{r.categoryLabel}: {r.description}</span><span className="muted">{longDate(r.created)} · {r.steps.filter((s) => s.reached).at(-1)?.label ?? r.status}</span></li>)}
            </ul>
          )}
        </Card>
        <p className="muted">To take a copy of everything held about you, use <Link to="/living/me/privacy">Privacy and my data</Link>.</p>
      </div>
    </>
  )
}
