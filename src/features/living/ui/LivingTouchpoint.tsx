import { useEffect, useId, useRef, useState } from 'react'
import { Link, useParams } from 'react-router'
import { isApiError } from '../../../shared/api/errors'
import type { TouchpointDetailData, TouchpointRespondRequest } from '../../../shared/api/types'
import { Banner } from '../../../shared/ui/Banner'
import { Button, LinkButton } from '../../../shared/ui/Button'
import { Card } from '../../../shared/ui/Card'
import { AlarmClock, ArrowRight, Ban, Bell, Check, Circle, CircleCheck, MessageSquare, Send, X, type LucideIcon } from '../../../shared/ui/icons'
import { PageHeader } from '../../../shared/ui/PageHeader'
import { PageLoading } from '../../../shared/ui/Skeleton'
import {
  CATEGORY_LABELS, duePhrase, EVENT_LABELS, EXTENSION_NOTE, isOverdue, KIND_LABELS, RATINGS, REASON_MAX, reasonProblem, RESULT_LINES, STATUS_LABELS, statusTone, noticeContext } from '../domain/touchpointView'
import { useRespond, useTouchpoint } from '../hooks/useTouchpoints'
import { Picture } from '../../../shared/visual/ui/Picture'
import { useHelpAboutPictures } from '../../../shared/visual/ui/useHelpAboutPictures'
import { eventsPicture } from '../domain/residentPictures'

type Run = (body: TouchpointRespondRequest) => void

function when(iso: string): string {
  const d = new Date(iso)
  return Number.isNaN(d.getTime()) ? iso : d.toLocaleString('en-GB', { dateStyle: 'medium', timeStyle: 'short' })
}

/** A reason a resident gives when they dispute or decline. It is checked here for the limits and again on the server; the reason stays in their own record. */
function ReasonForm({ label, hint, submit, icon, busy, onSubmit, onCancel }: { label: string; hint: string; submit: string; icon: LucideIcon; busy: boolean; onSubmit: (reason: string) => void; onCancel: () => void }) {
  const id = useId()
  const [text, setText] = useState('')
  const [touched, setTouched] = useState(false)
  const problem = reasonProblem(text)
  return (
    <form className="stack living-reason" onSubmit={(e) => { e.preventDefault(); setTouched(true); if (!problem) onSubmit(text.trim()) }} noValidate>
      <div className="field">
        <div className="field__top"><label htmlFor={id}>{label}</label></div>
        <p className="field__hint" id={`${id}-hint`}>{hint}</p>
        <textarea id={id} className="field__input" rows={4} maxLength={REASON_MAX} value={text} aria-invalid={touched && problem ? true : undefined} aria-describedby={`${id}-hint ${id}-err`}
          onChange={(e) => setText(e.target.value)} onBlur={() => setTouched(true)} />
        <p id={`${id}-err`} className="field__error" role={touched && problem ? 'alert' : undefined}>{touched && problem ? problem : ''}</p>
      </div>
      <div className="row">
        <Button icon={icon} type="submit" disabled={busy}>{submit}</Button>
        <Button icon={X} variant="tertiary" onClick={onCancel}>Cancel</Button>
      </div>
    </form>
  )
}

function AcknowledgementActions({ d, run, busy }: { d: TouchpointDetailData; run: Run; busy: boolean }) {
  const tickId = useId()
  const [ticked, setTicked] = useState(false) // never pre-ticked: confirming is the resident's own act
  const [disputing, setDisputing] = useState(false)
  const allowed = d.item.allowed
  if (!d.ack) return null
  return (
    <Card labelledBy="lv-ack-h">
      <h2 id="lv-ack-h">{d.ack.title}</h2>
      <blockquote className="living-ack">{d.ack.text}</blockquote>
      <p className="muted">Wording version {d.ack.version}. It is kept with your answer, so what you confirmed can always be shown.</p>
      {allowed.includes('ACKNOWLEDGE') && (
        <>
          <p><input id={tickId} type="checkbox" checked={ticked} onChange={(e) => setTicked(e.target.checked)} /> <label htmlFor={tickId}>I have read this and I agree.</label></p>
          <div className="row">
            <Button icon={Check} disabled={!ticked || busy} onClick={() => run({ action: 'ACKNOWLEDGE', ackVersion: d.ack?.version, confirmed: true })}>Confirm</Button>
            {allowed.includes('DISPUTE') && <Button icon={MessageSquare} variant="secondary" aria-expanded={disputing} onClick={() => setDisputing((v) => !v)}>I do not agree</Button>}
          </div>
          {!ticked && <p className="muted">Tick the box to turn on Confirm. Opening this never confirms it for you.</p>}
        </>
      )}
      {disputing && allowed.includes('DISPUTE') && (
        <ReasonForm label="Why do you not agree?" hint="Tell the building what is wrong. They will reply, and this stays open until they do." submit="Send my dispute" icon={Send} busy={busy}
          onSubmit={(reason) => run({ action: 'DISPUTE', reason })} onCancel={() => setDisputing(false)} />
      )}
    </Card>
  )
}

function RequestActions({ d, run, busy }: { d: TouchpointDetailData; run: Run; busy: boolean }) {
  const [declining, setDeclining] = useState(false)
  const allowed = d.item.allowed
  if (!allowed.some((a) => ['COMPLETE', 'DECLINE', 'EXTEND'].includes(a))) return null
  return (
    <Card labelledBy="lv-req-h">
      <h2 id="lv-req-h">What would you like to do?</h2>
      <div className="row">
        {allowed.includes('COMPLETE') && <Button icon={Check} disabled={busy} onClick={() => run({ action: 'COMPLETE' })}>Mark as done</Button>}
        {allowed.includes('EXTEND') && <Button icon={AlarmClock} variant="secondary" disabled={busy} onClick={() => run({ action: 'EXTEND' })}>Ask for more time</Button>}
        {allowed.includes('DECLINE') && <Button icon={Ban} variant="secondary" aria-expanded={declining} onClick={() => setDeclining((v) => !v)}>I cannot do this</Button>}
      </div>
      {allowed.includes('EXTEND') && <p className="muted">{EXTENSION_NOTE}</p>}
      {declining && allowed.includes('DECLINE') && (
        <ReasonForm label="Why can you not do this?" hint="A short reason helps the building find another way." submit="Send" icon={Send} busy={busy}
          onSubmit={(reason) => run({ action: 'DECLINE', reason })} onCancel={() => setDeclining(false)} />
      )}
    </Card>
  )
}

function PulseActions({ d, run, busy }: { d: TouchpointDetailData; run: Run; busy: boolean }) {
  const [rating, setRating] = useState<number | null>(null)
  if (!d.item.allowed.includes('ANSWER')) return null
  return (
    <Card labelledBy="lv-pulse-h">
      <h2 id="lv-pulse-h">Your answer</h2>
      <div role="radiogroup" aria-labelledby="lv-pulse-h" className="subnav">
        {RATINGS.map((r) => {
          const on = rating === r.value
          const Icon = on ? CircleCheck : Circle
          return <button key={r.value} type="button" role="radio" aria-checked={on} className="chip" onClick={() => setRating(r.value)}><Icon aria-hidden="true" focusable="false" className="btn__icon" />{r.value} {r.label}</button>
        })}
      </div>
      <div className="row">
        <Button icon={Send} disabled={rating === null || busy} onClick={() => rating !== null && run({ action: 'ANSWER', rating })}>Send my answer</Button>
        {d.item.allowed.includes('SKIP') && <Button icon={ArrowRight} variant="tertiary" disabled={busy} onClick={() => run({ action: 'SKIP' })}>Skip</Button>}
      </div>
    </Card>
  )
}

/** One touchpoint: what it says, what it asks, and the buttons the server says are allowed now. Opening it marks it seen and never answers it. */
export default function LivingTouchpoint() {
  const { touchpointId } = useParams()
  const q = useTouchpoint(touchpointId)
  const respond = useRespond(touchpointId ?? '')
  const [said, setSaid] = useState('')
  const seen = useRef<string | null>(null)
  const ask = useHelpAboutPictures()
  const { mutate } = respond

  // Opening an item marks it seen, once. Seen is not agreed: only an explicit action changes anything else.
  useEffect(() => {
    const d = q.data
    if (d && d.item.allowed.includes('SEE') && seen.current !== d.item.id) {
      seen.current = d.item.id
      mutate({ action: 'SEE' })
    }
  }, [q.data, mutate])

  const run: Run = (body) => {
    setSaid('')
    respond.mutate(body, { onSuccess: () => setSaid(RESULT_LINES[body.action] ?? 'Done.') })
  }

  if (q.status === 'pending') return <><PageHeader title="Update" icon={Bell} back /><PageLoading label="Loading this update" /></>
  if (q.status === 'error' || !q.data) {
    const missing = isApiError(q.error) && q.error.code === 'notFound'
    return (
      <>
        <PageHeader title="Update" subtext="Not available" icon={Bell} back />
        <div className="page">
          <Banner kind="warning" title={missing ? 'This update is not in your list' : 'This update could not load'}>
            <p>{missing ? 'It may have been withdrawn, or the link may be wrong.' : 'Nothing was changed.'}</p>
          </Banner>
          <p className="row"><LinkButton icon={Bell} to="/living/updates">Back to updates</LinkButton></p>
        </div>
      </>
    )
  }

  const d = q.data
  const item = d.item
  const due = duePhrase(item.daysToDue)
  const problem = respond.error ? (isApiError(respond.error) ? respond.error.message : 'That did not go through. Nothing was changed.') : ''
  const busy = respond.isPending
  return (
    <>
      <PageHeader title="Update" subtext={KIND_LABELS[item.kind] ?? item.kind} icon={Bell} back />
      <div className="page">
        <div role="status" aria-live="polite">{said && <Banner kind="success" title={said} />}</div>
        {problem && <Banner kind="warning" title="Not saved"><p>{problem}</p></Banner>}
        <Card labelledBy="lv-update-h">
          <h2 id="lv-update-h">{item.title}</h2>
          <p className="row">
            <span className={`badge badge--${statusTone(item.status)}`}>{STATUS_LABELS[item.status] ?? item.status}</span>
            {item.category === 'URGENT' && <span className="badge badge--bad">{CATEGORY_LABELS.URGENT}</span>}
            {due && item.needsYou && <span className={`badge badge--${isOverdue(item) ? 'bad' : 'watch'}`}>{due}</span>}
          </p>
          {item.replacedById && <Banner kind="warning" title="This notice was replaced"><p><Link to={`/living/updates/${item.replacedById}`}>{item.replacedByTitle}</Link></p></Banner>}
          <p>{item.body}</p>
          {(item.issuer || item.relevantUntil) && <p className="muted">{noticeContext(item)}</p>}
          {d.responseText && <p><strong>Your reason:</strong> {d.responseText}</p>}
          {d.rating !== null && d.rating !== undefined && <p><strong>Your answer:</strong> {d.rating} out of 5</p>}
        </Card>
        {item.templateCode?.startsWith('COMPOSED_') && <p className="row"><LinkButton icon={MessageSquare} to="/living/daily/fix/report" variant="secondary">Report a problem about this</LinkButton></p>}
        {item.kind === 'ACKNOWLEDGEMENT' && <AcknowledgementActions d={d} run={run} busy={busy} />}
        {item.kind === 'REQUEST' && <RequestActions d={d} run={run} busy={busy} />}
        {item.kind === 'PULSE' && <PulseActions d={d} run={run} busy={busy} />}
        {item.allowed.includes('DISMISS') && <p className="row"><Button icon={X} variant="secondary" disabled={busy} onClick={() => run({ action: 'DISMISS' })}>Dismiss</Button></p>}
        {item.status === 'DISPUTED' && <Banner kind="info" title="With the building"><p>You disputed this. It stays open until the building replies.</p></Banner>}
        <Picture id="living-update-events" data={eventsPicture(d.events)} points={[]} onAsk={ask} />
        <Card labelledBy="lv-events-h">
          <h2 id="lv-events-h">What has happened</h2>
          <ol className="living-events">
            {d.events.map((e, i) => <li key={`${e.code}-${i}`}><span>{EVENT_LABELS[e.code] ?? e.code}</span> <time dateTime={e.occurredAtUtc} className="muted">{when(e.occurredAtUtc)}</time></li>)}
          </ol>
        </Card>
        <p className="row"><LinkButton icon={Bell} to="/living/updates" variant="secondary">All updates</LinkButton></p>
      </div>
    </>
  )
}
