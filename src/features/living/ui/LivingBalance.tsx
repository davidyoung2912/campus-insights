import { Banner } from '../../../shared/ui/Banner'
import { Card } from '../../../shared/ui/Card'
import { PageLoading } from '../../../shared/ui/Skeleton'
import { longDate } from '../domain/livingNav'
import { balanceLine, CHARGE_LABELS, CHARGE_TONES, money, orderLines } from '../domain/daily'
import { useBalance } from '../hooks/useDaily'
import { LivePage, type LiveProps } from './LivePage'
import { Picture } from '../../../shared/visual/ui/Picture'
import { useHelpAboutPictures } from '../../../shared/visual/ui/useHelpAboutPictures'
import { balanceBarsPicture, chargeLineRowId, ledgerPicture, ledgerPoints } from '../domain/residentPictures'
import { useReportRows } from '../../../shared/tools/useReportRows'
import { CHARGE_COLUMNS, chargeRows } from '../domain/toolRows'

const SUBTEXT = 'What you owe and what you paid'

/** Balance and ledger. Read only: the server works out every amount and sentence, and paying is a labelled hand-off that moves no money. */
export default function LivingBalance({ tab, page }: LiveProps) {
  const q = useBalance()
  const ask = useHelpAboutPictures()
  useReportRows('Open charges', CHARGE_COLUMNS, chargeRows(q.data?.lines ?? []))
  if (q.status === 'pending') return <LivePage tab={tab} page={page} subtext={SUBTEXT}><PageLoading label="Loading your balance" /></LivePage>
  if (q.status === 'error' || !q.data) return <LivePage tab={tab} page={page} subtext={SUBTEXT}><Banner kind="warning" title="Your balance could not load"><p>Nothing was changed. Try again in a moment.</p></Banner></LivePage>
  const d = q.data
  const lines = orderLines(d.lines)
  const ledger = ledgerPicture(d.lines)
  return (
    <LivePage tab={tab} page={page} subtext={SUBTEXT}>
      <Card labelledBy="lv-bal-h">
        <h2 id="lv-bal-h">Your balance</h2>
        <p role="status"><strong>{balanceLine(d.due, d.overdue, d.upcoming)}</strong></p>
        <dl className="living-facts">
          <div><dt>Due now</dt><dd>{money(d.due)}</dd></div>
          <div><dt>Overdue</dt><dd>{money(d.overdue)}</dd></div>
          <div><dt>Next 30 days</dt><dd>{money(d.upcoming)}</dd></div>
          <div><dt>As of</dt><dd>{longDate(d.asOf)}</dd></div>
        </dl>
      </Card>
      <Picture id="living-balance" data={balanceBarsPicture(d)} points={[]} onAsk={ask} />
      <Picture id="living-ledger" data={ledger} points={ledgerPoints(ledger)} onAsk={ask} />
      <Banner kind="info" title="How to pay"><p>{d.handOffNote}</p></Banner>
      <Card labelledBy="lv-ledger-h">
        <h2 id="lv-ledger-h">Your ledger</h2>
        {lines.length === 0 ? <p>There are no charges in the last six months.</p> : (
          <ul className="living-checks">
            {lines.map((l) => (
              <li key={`${l.typeCode}-${l.dueDate}-${l.amount}`} className="living-check" id={chargeLineRowId(l)}>
                <div className="living-check__head">
                  <strong>{l.label}</strong>
                  <span className={`badge badge--${CHARGE_TONES[l.status] ?? 'neutral'}`}>{CHARGE_LABELS[l.status] ?? l.status}</span>
                </div>
                <p>{money(l.amount)} due {longDate(l.dueDate)}{l.status === 'PAID' ? '' : `, ${money(l.open)} open`}</p>
                <p className="muted">{l.explanation}</p>
              </li>
            ))}
          </ul>
        )}
      </Card>
    </LivePage>
  )
}
