import { useId, useState } from 'react'
import { isApiError } from '../../../shared/api/errors'
import type { MoveOutData } from '../../../shared/api/types'
import { Banner } from '../../../shared/ui/Banner'
import { Button, LinkButton } from '../../../shared/ui/Button'
import { Card } from '../../../shared/ui/Card'
import { CalendarClock, CircleCheck, Receipt, Send } from '../../../shared/ui/icons'
import { PageLoading } from '../../../shared/ui/Skeleton'
import { Picture } from '../../../shared/visual/ui/Picture'
import { useHelpAboutPictures } from '../../../shared/visual/ui/useHelpAboutPictures'
import { depositPoints, depositSplitPicture, depositStepsPicture, journeyPicture, journeyPoints, leaseSpanPicture } from '../domain/pictures'
import { auditRingPicture, bookingCalendarPicture, bookingRowId, checkRowId, finalBillsRingPicture, moveOutTimesPicture, pointAt } from '../domain/residentLaterPictures'
import { useLiving } from '../hooks/livingContext'
import { money } from '../domain/daily'
import { longDate } from '../domain/livingNav'
import { clock } from '../domain/moveIn'
import { auditLine, demoStepLabel, DEPOSIT_STATUS_LABELS, depositLine, depositTone, DROP_OFFS, needsAnswer } from '../domain/moveOut'
import { useMoveOut, useMoveOutWrite, type MoveOutWrite } from '../hooks/useMoveOut'
import { LivePage, type LiveProps } from './LivePage'

const SUBTEXT: Readonly<Record<string, string>> = {
  'self-audit': 'Check your home and book your inspection and key return',
  tracker: 'Your deposit from move-out to refund',
  forwarding: 'Where to send your deposit and last post',
  donations: 'Where to take what you are not keeping',
  'final-bills': 'Accounts to close before you go',
  farewell: 'A last word from your building',
}

interface Props { d: MoveOutData; busy: boolean; write: (w: MoveOutWrite) => void }

function Checks({ items, busy, write }: { items: MoveOutData['bills']; busy: boolean; write: Props['write'] }) {
  return (
    <ul className="living-checks">
      {items.map((i) => (
        <li key={i.code} id={checkRowId(i.code)} className="living-check">
          <label className="check">
            <input type="checkbox" checked={i.done} disabled={busy} onChange={(e) => write({ type: 'check', code: i.code, done: e.target.checked })} />
            {' '}<strong>{i.label}</strong>{i.estimate != null && <span className="muted"> about {money(i.estimate)}</span>}
          </label>
          <p className="muted">{i.detail}</p>
        </li>
      ))}
    </ul>
  )
}

function Booking({ d, kind, title, busy, write }: Props & { kind: string; title: string }) {
  const id = useId()
  const booked = d.bookings.find((b) => b.kind === kind)
  const [date, setDate] = useState(booked?.date ?? '')
  const [minute, setMinute] = useState(booked ? String(booked.startMinute) : '')
  const day = d.days.find((x) => x.date === date)
  const ask = useHelpAboutPictures()
  return (
    <form id={bookingRowId(kind)} className="stack" noValidate onSubmit={(e) => { e.preventDefault(); if (date && minute) write({ type: 'book', kind, body: { date, startMinute: Number(minute) } }) }}>
      <h3>{title}</h3>
      <p>{booked ? `Booked for ${longDate(booked.date)} at ${clock(booked.startMinute)}.` : 'Not booked yet.'}</p>
      {!d.keysReturned && (
        <>
          <div className="field">
            <div className="field__top"><label htmlFor={`${id}-d`}>Day</label></div>
            <select id={`${id}-d`} className="field__input" value={day ? date : ''} onChange={(e) => { setDate(e.target.value); setMinute('') }}>
              <option value="">Pick a day</option>
              {d.days.map((x) => <option key={x.date} value={x.date}>{longDate(x.date)}</option>)}
            </select>
          </div>
          {day && <Picture id={`living-times-${kind}`} data={moveOutTimesPicture(day)} points={[]} onAsk={ask} />}
          <div className="field">
            <div className="field__top"><label htmlFor={`${id}-t`}>Time</label></div>
            <select id={`${id}-t`} className="field__input" value={day ? minute : ''} disabled={!day} onChange={(e) => setMinute(e.target.value)}>
              <option value="">Pick a time</option>
              {day?.times.map((t) => <option key={t.startMinute} value={t.startMinute} disabled={t.remaining === 0}>{clock(t.startMinute)}{t.remaining === 0 ? ', full' : ''}</option>)}
            </select>
          </div>
          <div className="row"><Button icon={CalendarClock} type="submit" disabled={busy || !day || !minute}>{booked ? 'Move it' : 'Book it'}</Button></div>
        </>
      )}
    </form>
  )
}

function SelfAudit(p: Props) {
  const { d } = p
  const { me } = useLiving()
  const ask = useHelpAboutPictures()
  const ring = auditRingPicture(d.audit)
  return (
    <>
      <Picture id="living-audit-ring" data={ring} points={pointAt(ring, 'later', (m) => `Next: ${m.label}.`)} onAsk={ask} />
      <Picture id="living-audit-days" data={bookingCalendarPicture(d, me?.today ?? '')} points={[]} onAsk={ask} />
      <Card labelledBy="lv-au-h">
        <h2 id="lv-au-h">Leave it right</h2>
        <p>{d.daysLeft} days left. Your lease ends on {longDate(d.leaseEnd)}.</p>
        <p>{auditLine(d.audit)}</p>
        <Checks items={d.audit.items} busy={p.busy} write={p.write} />
      </Card>
      <Card labelledBy="lv-bk-h">
        <h2 id="lv-bk-h">Inspection and keys</h2>
        <Booking {...p} kind="INSPECTION" title="Move-out inspection" />
        <Booking {...p} kind="KEYS" title="Key return" />
        {d.keysReturned && <p><strong>Your keys are returned.</strong></p>}
      </Card>
    </>
  )
}

function Tracker({ d, busy, write }: Props) {
  const demo = d.demoControls ? demoStepLabel(d) : null
  const ask = useHelpAboutPictures()
  const steps = depositStepsPicture(d.steps)
  return (
    <>
      {d.deposit && <Picture id="living-deposit-split" data={depositSplitPicture(d.deposit, d.refunded)} points={[]} onAsk={ask} headline />}
      <Picture id="living-deposit-steps" data={steps} points={depositPoints(steps)} onAsk={ask} />
      <Card labelledBy="lv-dp-h">
        <h2 id="lv-dp-h">Where it has got to</h2>
        <ol className="living-checks">
          {d.steps.map((s) => (
            <li key={s.code} className="living-check"><div className="living-check__head"><strong>{s.label}</strong><span className={`badge badge--${s.done ? 'good' : 'neutral'}`}>{s.done ? 'Done' : 'Not yet'}</span></div></li>
          ))}
        </ol>
        {demo && <div className="row"><Button icon={CircleCheck} variant="secondary" disabled={busy} onClick={() => write({ type: 'demo' })}>{demo}</Button></div>}
      </Card>
      {d.deposit ? (
        <Card labelledBy="lv-dd-h">
          <h2 id="lv-dd-h">Deductions</h2>
          <p><strong>{depositLine(d.deposit, d.refunded)}</strong></p>
          {d.deposit.lines.length === 0 && <p className="muted">Nothing has been deducted.</p>}
          <ul className="living-checks">
            {d.deposit.lines.map((l) => (
              <li key={l.touchpointId} className="living-check">
                <div className="living-check__head"><strong>{l.label}</strong><span>{money(l.amount)}</span><span className={`badge badge--${depositTone(l.status)}`}>{DEPOSIT_STATUS_LABELS[l.status] ?? l.status}</span></div>
                <p>{l.explanation}</p>
                <p className="muted">Evidence reference {l.evidenceCode}. {l.moveInCondition === 'DEFECT' ? `At move-in you recorded: ${l.moveInNote}` : l.moveInCondition === 'OK' ? 'At move-in you recorded this area as fine.' : 'No move-in record for this area.'}</p>
                <div className="row"><LinkButton icon={Receipt} variant="secondary" to={`/living/updates/${l.touchpointId}`}>{needsAnswer(l) ? 'Confirm or dispute' : 'See your answer'}</LinkButton></div>
              </li>
            ))}
          </ul>
        </Card>
      ) : <Banner kind="info" title="No deposit on record"><p>Your deposit will appear here when it is recorded.</p></Banner>}
    </>
  )
}

function Forwarding({ d, busy, write }: Props) {
  const id = useId()
  const [f, setF] = useState({ line: d.forwarding?.line ?? '', city: d.forwarding?.city ?? '', state: d.forwarding?.state ?? '', zip: d.forwarding?.zip ?? '' })
  const field = (key: keyof typeof f, label: string, max: number) => (
    <div className="field">
      <div className="field__top"><label htmlFor={`${id}-${key}`}>{label}</label></div>
      <input id={`${id}-${key}`} className="field__input" value={f[key]} maxLength={max} autoComplete="off" onChange={(e) => setF({ ...f, [key]: e.target.value })} />
    </div>
  )
  return (
    <Card labelledBy="lv-fw-h">
      <h2 id="lv-fw-h">Forwarding address</h2>
      <Banner kind="info" title="This is a demonstration"><p>Use a made-up address. Staff screens never show it.</p></Banner>
      {d.forwarding && <p><strong>Saved:</strong> {d.forwarding.line}, {d.forwarding.city}, {d.forwarding.state} {d.forwarding.zip}</p>}
      <form className="stack" noValidate onSubmit={(e) => { e.preventDefault(); write({ type: 'forwarding', body: f }) }}>
        {field('line', 'Street address', 120)}
        {field('city', 'Town or city', 60)}
        {field('state', 'State (two letters)', 2)}
        {field('zip', 'ZIP code', 5)}
        <div className="row"><Button icon={Send} type="submit" disabled={busy || !f.line || !f.city || !f.state || !f.zip}>Save address</Button></div>
      </form>
    </Card>
  )
}

function Donations() {
  return (
    <Card labelledBy="lv-do-h">
      <h2 id="lv-do-h">Drop-off points</h2>
      <ul className="living-checks">
        {DROP_OFFS.map((x) => (
          <li key={x.place} className="living-check"><strong>{x.place}</strong><p>{x.takes}</p><p className="muted">{x.when}</p></li>
        ))}
      </ul>
    </Card>
  )
}

function FinalBills({ d, busy, write }: Props) {
  const { me } = useLiving()
  const ask = useHelpAboutPictures()
  const ring = finalBillsRingPicture(d.bills)
  return (
    <>
      <Picture id="living-bills-ring" data={ring} points={pointAt(ring, 'later', (m) => `Still to close: ${m.label}.`)} onAsk={ask} />
      {me && <Picture id="living-bills-lease" data={{ ...leaseSpanPicture(me.profile, me.today), title: `Your lease: ${d.daysLeft} days left` }} points={[]} onAsk={ask} />}
      <Card labelledBy="lv-fb-h"><h2 id="lv-fb-h">Before your lease ends on {longDate(d.leaseEnd)}</h2><Checks items={d.bills} busy={busy} write={write} /></Card>
    </>
  )
}

function Farewell({ d, busy, write }: Props) {
  const { me } = useLiving()
  const ask = useHelpAboutPictures()
  const journey = me ? journeyPicture(me.stage, me.profile, me.today) : null
  const id = useId()
  const [score, setScore] = useState(d.pulse ? String(d.pulse) : '')
  const [alumni, setAlumni] = useState(d.alumniUpdates ?? false)
  return (
    <>
      {journey && <Picture id="living-farewell" data={journey} points={journeyPoints(journey)} onAsk={ask} />}
      <Card labelledBy="lv-fa-h">
        <h2 id="lv-fa-h">Thank you for living here</h2>
        <p>We hope the next place feels like yours quickly. Good luck with what comes next.</p>
      </Card>
      <Card labelledBy="lv-pu-h">
        <h2 id="lv-pu-h">How did moving out go?</h2>
        {!d.keysReturned ? <p className="muted">This opens after you hand your keys back.</p> : (
          <form className="stack" noValidate onSubmit={(e) => { e.preventDefault(); if (score) write({ type: 'pulse', body: { score: Number(score), alumniUpdates: alumni } }) }}>
            {d.pulse != null && <p><strong>You answered {d.pulse} out of 5.</strong></p>}
            <fieldset className="field">
              <legend>From 1 (badly) to 5 (very well)</legend>
              {['1', '2', '3', '4', '5'].map((n) => (
                <label key={n} className="check"><input type="radio" name={`${id}-s`} value={n} checked={score === n} onChange={() => setScore(n)} /> {n}</label>
              ))}
            </fieldset>
            <label className="check"><input type="checkbox" checked={alumni} onChange={(e) => setAlumni(e.target.checked)} /> Keep me posted about news for former residents. Nothing is sent in this demonstration.</label>
            <div className="row"><Button icon={Send} type="submit" disabled={busy || !score}>Send</Button></div>
          </form>
        )}
      </Card>
    </>
  )
}

/** Self-audit, deposit, forwarding address, drop-off points, final bills and farewell (CL12). */
export default function LivingMoveOut({ tab, page }: LiveProps) {
  const subtext = SUBTEXT[page.key] ?? ''
  const q = useMoveOut(), m = useMoveOutWrite()
  if (page.key === 'donations') return <LivePage tab={tab} page={page} subtext={subtext}><Donations /></LivePage>
  if (q.status === 'pending') return <LivePage tab={tab} page={page} subtext={subtext}><PageLoading label="Loading" /></LivePage>
  if (q.status === 'error' || !q.data) return <LivePage tab={tab} page={page} subtext={subtext}><Banner kind="warning" title="This page could not load"><p>Nothing was changed. Try again in a moment.</p></Banner></LivePage>
  const problem = m.error ? (isApiError(m.error) ? m.error.message : 'That did not go through. Nothing was changed.') : ''
  const props: Props = { d: q.data, busy: m.isPending, write: (w) => m.mutate(w) }
  return (
    <LivePage tab={tab} page={page} subtext={subtext}>
      {problem && <div role="alert"><Banner kind="warning" title="Not saved"><p>{problem}</p></Banner></div>}
      {page.key === 'self-audit' && <><SelfAudit {...props} /><p className="muted">{q.data.note}</p></>}
      {page.key === 'tracker' && <><Tracker {...props} /><p className="muted">{q.data.note}</p></>}
      {page.key === 'forwarding' && <Forwarding {...props} />}
      {page.key === 'final-bills' && <FinalBills {...props} />}
      {page.key === 'farewell' && <Farewell {...props} />}
    </LivePage>
  )
}
