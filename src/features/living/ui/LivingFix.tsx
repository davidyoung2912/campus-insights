import { useId, useState } from 'react'
import { useSearchParams } from 'react-router'
import { isApiError } from '../../../shared/api/errors'
import type { RequestData, RequestsData } from '../../../shared/api/types'
import { Banner } from '../../../shared/ui/Banner'
import { Button } from '../../../shared/ui/Button'
import { Card } from '../../../shared/ui/Card'
import { ArrowRight, Check, Send, Wrench } from '../../../shared/ui/icons'
import { PageLoading } from '../../../shared/ui/Skeleton'
import { descriptionProblem, DESCRIPTION_MAX, ratingLine, REQUEST_TONES, requestDetail, STAR_LABELS, windowText } from '../domain/daily'
import { longDate } from '../domain/livingNav'
import { useAddRequest, useAddRequestNote, useAdvanceRequest, useRateRequest, useRequests, useStillNotFixed } from '../hooks/useDaily'
import { LivePage, type LiveProps } from './LivePage'
import { Picture } from '../../../shared/visual/ui/Picture'
import { useHelpAboutPictures } from '../../../shared/visual/ui/useHelpAboutPictures'
import { ratingsPicture, reportFlowPicture, requestRowId, trackPoints, trackStepsPicture, windowSpanPicture } from '../domain/residentPictures'
import { useLiving } from '../hooks/livingContext'
import { useReportRows } from '../../../shared/tools/useReportRows'

const SUBTEXT: Readonly<Record<string, string>> = {
  report: 'Tell the building what needs fixing',
  track: 'Where each request is now',
  rate: 'Say how the repair went',
}

interface Draft { category: string; description: string; permissionToEnter: boolean; hasPets: boolean; photoCode: string; urgency: string; location: string; contact: string }
const EMPTY: Draft = { category: '', description: '', permissionToEnter: true, hasPets: false, photoCode: '', urgency: 'ROUTINE', location: '', contact: 'APP' }

function Choice({ label, value, options, blank, onChange }: { label: string; value: string; options: RequestsData['urgencies']; blank?: string; onChange: (v: string) => void }) {
  const id = useId()
  return (
    <div className="field">
      <div className="field__top"><label htmlFor={id}>{label}</label></div>
      <select id={id} className="field__input" value={value} onChange={(e) => onChange(e.target.value)}>
        {blank && <option value="">{blank}</option>}
        {options.map((o) => <option key={o.code} value={o.code}>{o.label}</option>)}
      </select>
    </div>
  )
}

function ReportForm({ d, busy, onSend, initial }: { d: RequestsData; busy: boolean; onSend: (x: Draft) => void; initial: Draft }) {
  const id = useId()
  const [draft, setDraft] = useState<Draft>(initial)
  const [touched, setTouched] = useState(false)
  const problem = descriptionProblem(draft.description)
  const noCategory = draft.category === ''
  return (
    <form className="stack" noValidate onSubmit={(e) => { e.preventDefault(); setTouched(true); if (!problem && !noCategory) onSend(draft) }}>
      <div className="field">
        <div className="field__top"><label htmlFor={`${id}-cat`}>What kind of problem is it?</label></div>
        <select id={`${id}-cat`} className="field__input" value={draft.category} aria-invalid={touched && noCategory ? true : undefined} onChange={(e) => setDraft({ ...draft, category: e.target.value })}>
          <option value="">Pick one</option>
          {d.categories.map((c) => <option key={c.code} value={c.code}>{c.label}</option>)}
        </select>
        <p className="field__error" role={touched && noCategory ? 'alert' : undefined}>{touched && noCategory ? 'Pick what kind of problem it is.' : ''}</p>
      </div>
      <div className="field">
        <div className="field__top"><label htmlFor={`${id}-desc`}>What is wrong?</label></div>
        <p className="field__hint" id={`${id}-hint`}>Plain words, up to {DESCRIPTION_MAX} characters. {draft.description.trim().length} used.</p>
        <textarea id={`${id}-desc`} className="field__input" rows={4} maxLength={DESCRIPTION_MAX + 50} value={draft.description} aria-invalid={touched && problem ? true : undefined}
          aria-describedby={`${id}-hint ${id}-err`} onChange={(e) => setDraft({ ...draft, description: e.target.value })} />
        <p id={`${id}-err`} className="field__error" role={touched && problem ? 'alert' : undefined}>{touched && problem ? problem : ''}</p>
      </div>
      <Choice label="Where in your home? (optional)" value={draft.location} options={d.locations} blank="Not sure" onChange={(location) => setDraft({ ...draft, location })} />
      <Choice label="How urgent is it?" value={draft.urgency} options={d.urgencies} onChange={(urgency) => setDraft({ ...draft, urgency })} />
      <Choice label="How should the team reply?" value={draft.contact} options={d.contacts} onChange={(contact) => setDraft({ ...draft, contact })} />
      <div className="field">
        <div className="field__top"><label htmlFor={`${id}-photo`}>A sample photo (optional)</label></div>
        <select id={`${id}-photo`} className="field__input" value={draft.photoCode} onChange={(e) => setDraft({ ...draft, photoCode: e.target.value })}>
          <option value="">No photo</option>
          {d.photos.map((p) => <option key={p.code} value={p.code}>{p.label}</option>)}
        </select>
      </div>
      <label className="check"><input type="checkbox" checked={draft.permissionToEnter} onChange={(e) => setDraft({ ...draft, permissionToEnter: e.target.checked })} /> The team may enter when I am out</label>
      <label className="check"><input type="checkbox" checked={draft.hasPets} onChange={(e) => setDraft({ ...draft, hasPets: e.target.checked })} /> I have a pet at home</label>
      <Banner kind="warning" title="Emergencies"><p>{d.emergencyNote}</p></Banner>
      <div className="row"><Button icon={Send} type="submit" disabled={busy}>Send request</Button></div>
    </form>
  )
}

function Steps({ r }: { r: RequestData }) {
  return (
    <ol className="living-steps" aria-label="Stages">
      {r.steps.map((s) => <li key={s.code} data-reached={s.reached ? 'true' : undefined} aria-current={s.code === r.status ? 'step' : undefined}>{s.label}</li>)}
    </ol>
  )
}

function RequestRow({ r, run, busy, children }: { r: RequestData; run?: () => void; busy: boolean; children?: React.ReactNode }) {
  const stage = r.steps.find((s) => s.code === r.status)?.label ?? r.status
  return (
    <li className="living-check" id={requestRowId(r.id)}>
      <div className="living-check__head">
        <strong>{r.categoryLabel}</strong>
        <span className={`badge badge--${REQUEST_TONES[r.status] ?? 'neutral'}`}>{stage}</span>
      </div>
      <p>{r.description}</p>
      <p className="muted">{requestDetail(r)}</p>
      <p className="muted">Sent {longDate(r.created)}{r.status === 'DONE' ? '' : `. Estimated window ${windowText(r.windowFrom, r.windowTo)}. This is a guess, not a promise.`}</p>
      <Steps r={r} />
      {run && r.canAdvance && <div className="row"><Button icon={ArrowRight} variant="tertiary" disabled={busy} onClick={run}>Move along (demonstration)</Button></div>}
      {children}
    </li>
  )
}

function ShortForm({ label, max, send, busy, onSend }: { label: string; max: number; send: string; busy: boolean; onSend: (text: string) => void }) {
  const id = useId()
  const [text, setText] = useState('')
  return (
    <form className="form-flow" noValidate onSubmit={(e) => { e.preventDefault(); if (text.trim()) { onSend(text.trim()); setText('') } }}>
      <div className="field">
        <div className="field__top"><label htmlFor={id}>{label}</label></div>
        <input id={id} className="field__input" type="text" maxLength={max} autoComplete="off" value={text} onChange={(e) => setText(e.target.value)} />
      </div>
      <Button icon={Send} type="submit" variant="secondary" disabled={busy || text.trim() === ''}>{send}</Button>
    </form>
  )
}

/** The conversation on one request, and the way back when a finished repair did not hold. */
function Updates({ r, max, busy, onNote, onNotFixed }: { r: RequestData; max: number; busy: boolean; onNote: (kind: string, text: string) => void; onNotFixed: (reason: string) => void }) {
  const kind = r.canClarify ? 'CLARIFY' : 'FOLLOW_UP'
  return (
    <>
      {r.notes.length > 0 && (
        <ul className="stack" aria-label="Messages">
          {r.notes.map((n, i) => <li key={i}><strong>{n.fromTeam ? 'Property team' : 'You'}</strong> <span className="muted">{longDate(n.date)}</span><br />{n.text}</li>)}
        </ul>
      )}
      {r.recovery && <Banner kind="info" title={r.recovery.status === 'OPEN' ? 'The team knows this is not fixed' : 'Follow-up closed'}><p>You said: {r.recovery.reason}{r.recovery.reply ? ` The team replied: ${r.recovery.reply}` : ''}</p></Banner>}
      <details>
        <summary>{r.canClarify ? 'Add a detail' : 'Ask for a follow-up'}</summary>
        <ShortForm label={r.canClarify ? 'What should the team know?' : 'What would you like to ask?'} max={max} send="Send" busy={busy} onSend={(text) => onNote(kind, text)} />
      </details>
      {r.canReopen && (
        <details>
          <summary>Still not fixed?</summary>
          <ShortForm label="What is still wrong?" max={200} send="Tell the team" busy={busy} onSend={onNotFixed} />
        </details>
      )}
    </>
  )
}

function RateForm({ r, busy, onRate }: { r: RequestData; busy: boolean; onRate: (rating: number, note?: string) => void }) {
  const id = useId()
  const [rating, setRating] = useState(0)
  const [note, setNote] = useState('')
  return (
    <form className="stack" noValidate onSubmit={(e) => { e.preventDefault(); if (rating > 0) onRate(rating, note.trim() || undefined) }}>
      <fieldset className="field">
        <legend>How did the repair go?</legend>
        <div className="row">
          {[1, 2, 3, 4, 5].map((n) => (
            <label key={n} className="check"><input type="radio" name={`${id}-rate`} checked={rating === n} onChange={() => setRating(n)} /> {n} {STAR_LABELS[n]}</label>
          ))}
        </div>
      </fieldset>
      {rating > 0 && rating <= 2 && <p className="muted">A low rating asks the property team to follow up with you privately. It is never shown to anyone else.</p>}
      <div className="field">
        <div className="field__top"><label htmlFor={`${id}-note`}>A note (optional)</label></div>
        <input id={`${id}-note`} className="field__input" type="text" maxLength={200} autoComplete="off" value={note} onChange={(e) => setNote(e.target.value)} />
      </div>
      <div className="row"><Button icon={Check} type="submit" disabled={busy || rating === 0}>Send rating</Button></div>
      <span className="visually-hidden">{r.categoryLabel}</span>
    </form>
  )
}

// What the tools drawer may work on: no description or note.
const REQUEST_COLUMNS = [{ key: 'request', label: 'Request', dataType: 'TEXT' }, { key: 'urgency', label: 'Urgency', dataType: 'TEXT' }, { key: 'reported', label: 'Reported', dataType: 'DATE' }, { key: 'visitDate', label: 'Visit from', dataType: 'DATE' }, { key: 'status', label: 'Where it is', dataType: 'TEXT' }] as const

/** Report a problem, track it and rate the repair. One read serves the three pages; the server decides what may be rated and moved on. */
export default function LivingFix({ tab, page }: LiveProps) {
  const q = useRequests()
  const add = useAddRequest()
  const advance = useAdvanceRequest()
  const rate = useRateRequest()
  const addNote = useAddRequestNote()
  const notFixed = useStillNotFixed()
  const ask = useHelpAboutPictures()
  const { me } = useLiving()
  useReportRows('Open requests', REQUEST_COLUMNS, (q.data?.items ?? []).filter((r) => r.status !== 'DONE').map((r) => ({ request: r.categoryLabel, urgency: r.urgencyLabel, reported: r.created, visitDate: r.windowFrom, status: r.steps.find((s) => s.code === r.status)?.label ?? r.status })))
  const [params] = useSearchParams()
  const [seed, setSeed] = useState<Draft>(() => ({ ...EMPTY, category: params.get('category') ?? '' }))
  const [formKey, setFormKey] = useState(0)
  const subtext = SUBTEXT[page.key] ?? ''
  if (q.status === 'pending') return <LivePage tab={tab} page={page} subtext={subtext}><PageLoading label="Loading your requests" /></LivePage>
  if (q.status === 'error' || !q.data) return <LivePage tab={tab} page={page} subtext={subtext}><Banner kind="warning" title="Your requests could not load"><p>Nothing was changed. Try again in a moment.</p></Banner></LivePage>
  const d = q.data
  const failure = add.error ?? advance.error ?? rate.error ?? addNote.error ?? notFixed.error
  const problem = failure ? (isApiError(failure) ? failure.message : 'That did not go through. Nothing was changed.') : ''
  const busy = add.isPending || advance.isPending || rate.isPending || addNote.isPending || notFixed.isPending
  const updates = (r: RequestData) => <Updates r={r} max={d.maxRequestNote} busy={busy} onNote={(kind, text) => addNote.mutate({ id: r.id, kind, text })} onNotFixed={(reason) => notFixed.mutate({ id: r.id, reason })} />
  const open = d.items.filter((r) => r.status !== 'DONE')
  const toRate = d.items.filter((r) => r.canRate)
  const rated = d.items.filter((r) => r.rating != null)
  const stages = trackStepsPicture(open)
  return (
    <LivePage tab={tab} page={page} subtext={subtext}>
      {problem && <div role="alert"><Banner kind="warning" title="Not saved"><p>{problem}</p></Banner></div>}
      {page.key === 'report' && (
        <>
          <Picture id="living-report" data={reportFlowPicture()} points={[]} onAsk={ask} />
          {add.isSuccess && <div role="status"><Banner kind="success" title="Request sent"><p>The building has it. You can follow it on the Track a Request page.</p></Banner></div>}
          {d.suggestions.length > 0 && (
            <Card labelledBy="lv-sugg-h">
              <h2 id="lv-sugg-h">From your move-in inspection</h2>
              <p className="muted">You noted these when you moved in. Pick one to start a request with it.</p>
              <ul className="living-checks">
                {d.suggestions.map((s) => (
                  <li key={s.areaCode} className="living-check">
                    <strong>{s.areaLabel}</strong>
                    <p>{s.note}</p>
                    <div className="row"><Button icon={Wrench} variant="secondary" onClick={() => { setSeed({ ...EMPTY, category: s.category, description: s.note, photoCode: s.photoCode ?? '' }); setFormKey((k) => k + 1) }}>Report this</Button></div>
                  </li>
                ))}
              </ul>
            </Card>
          )}
          <Card labelledBy="lv-report-h">
            <h2 id="lv-report-h">Report a problem</h2>
            <p className="muted">{d.note}</p>
            <ReportForm key={formKey} d={d} busy={busy} initial={seed} onSend={(x) => add.mutate({ category: x.category, description: x.description.trim(), permissionToEnter: x.permissionToEnter, hasPets: x.hasPets, photoCode: x.photoCode || undefined, urgency: x.urgency, location: x.location || undefined, contact: x.contact }, { onSuccess: () => { setSeed(EMPTY); setFormKey((k) => k + 1) } })} />
          </Card>
        </>
      )}
      {page.key === 'track' && <Picture id="living-track-steps" data={stages} points={trackPoints(stages)} onAsk={ask} />}
      {page.key === 'track' && me && <Picture id="living-track-window" data={windowSpanPicture(open, me.today)} points={[]} onAsk={ask} />}
      {page.key === 'track' && (
        <Card labelledBy="lv-track-h">
          <h2 id="lv-track-h">Open requests</h2>
          {open.length === 0 ? <p>You have no open requests.</p> : <ul className="living-checks">{open.map((r) => <RequestRow key={r.id} r={r} busy={busy} run={() => advance.mutate(r.id)}>{updates(r)}</RequestRow>)}</ul>}
        </Card>
      )}
      {page.key === 'rate' && (
        <>
          <Picture id="living-ratings" data={ratingsPicture(rated)} points={[]} onAsk={ask} />
          <Card labelledBy="lv-torate-h">
            <h2 id="lv-torate-h">Waiting for your rating</h2>
            {toRate.length === 0 ? <p>Nothing is waiting for a rating.</p> : (
              <ul className="living-checks">{toRate.map((r) => <RequestRow key={r.id} r={r} busy={busy}><RateForm r={r} busy={busy} onRate={(rating, note) => rate.mutate({ id: r.id, rating, note })} />{updates(r)}</RequestRow>)}</ul>
            )}
          </Card>
          {rated.length > 0 && (
            <Card labelledBy="lv-rated-h">
              <h2 id="lv-rated-h">Rated</h2>
              <ul className="living-checks">{rated.map((r) => <RequestRow key={r.id} r={r} busy={busy}><p>{ratingLine(r.rating ?? 0, r.followUp)}</p>{updates(r)}</RequestRow>)}</ul>
            </Card>
          )}
        </>
      )}
    </LivePage>
  )
}
