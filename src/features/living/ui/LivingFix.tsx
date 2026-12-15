import { useId, useState } from 'react'
import { isApiError } from '../../../shared/api/errors'
import type { RequestData, RequestsData } from '../../../shared/api/types'
import { Banner } from '../../../shared/ui/Banner'
import { Button } from '../../../shared/ui/Button'
import { Card } from '../../../shared/ui/Card'
import { ArrowRight, Check, Send, Wrench } from '../../../shared/ui/icons'
import { PageLoading } from '../../../shared/ui/Skeleton'
import { descriptionProblem, DESCRIPTION_MAX, ratingLine, REQUEST_TONES, STAR_LABELS, windowText } from '../domain/daily'
import { longDate } from '../domain/livingNav'
import { useAddRequest, useAdvanceRequest, useRateRequest, useRequests } from '../hooks/useDaily'
import { LivePage, type LiveProps } from './LivePage'

const SUBTEXT: Readonly<Record<string, string>> = {
  report: 'Tell the building what needs fixing',
  track: 'Where each request is now',
  rate: 'Say how the repair went',
}

interface Draft { category: string; description: string; permissionToEnter: boolean; hasPets: boolean; photoCode: string }
const EMPTY: Draft = { category: '', description: '', permissionToEnter: true, hasPets: false, photoCode: '' }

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
      <div className="field">
        <div className="field__top"><label htmlFor={`${id}-photo`}>A sample photo (optional)</label></div>
        <select id={`${id}-photo`} className="field__input" value={draft.photoCode} onChange={(e) => setDraft({ ...draft, photoCode: e.target.value })}>
          <option value="">No photo</option>
          {d.photos.map((p) => <option key={p.code} value={p.code}>{p.label}</option>)}
        </select>
      </div>
      <label className="check"><input type="checkbox" checked={draft.permissionToEnter} onChange={(e) => setDraft({ ...draft, permissionToEnter: e.target.checked })} /> The team may enter when I am out</label>
      <label className="check"><input type="checkbox" checked={draft.hasPets} onChange={(e) => setDraft({ ...draft, hasPets: e.target.checked })} /> I have a pet at home</label>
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
    <li className="living-check">
      <div className="living-check__head">
        <strong>{r.categoryLabel}</strong>
        <span className={`badge badge--${REQUEST_TONES[r.status] ?? 'neutral'}`}>{stage}</span>
      </div>
      <p>{r.description}</p>
      <p className="muted">Sent {longDate(r.created)}{r.status === 'DONE' ? '' : `. Estimated window ${windowText(r.windowFrom, r.windowTo)}. This is a guess, not a promise.`}</p>
      <Steps r={r} />
      {run && r.canAdvance && <div className="row"><Button icon={ArrowRight} variant="tertiary" disabled={busy} onClick={run}>Move along (demonstration)</Button></div>}
      {children}
    </li>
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

/** Report a problem, track it and rate the repair. One read serves the three pages; the server decides what may be rated and moved on. */
export default function LivingFix({ tab, page }: LiveProps) {
  const q = useRequests()
  const add = useAddRequest()
  const advance = useAdvanceRequest()
  const rate = useRateRequest()
  const [seed, setSeed] = useState<Draft>(EMPTY)
  const [formKey, setFormKey] = useState(0)
  const subtext = SUBTEXT[page.key] ?? ''
  if (q.status === 'pending') return <LivePage tab={tab} page={page} subtext={subtext}><PageLoading label="Loading your requests" /></LivePage>
  if (q.status === 'error' || !q.data) return <LivePage tab={tab} page={page} subtext={subtext}><Banner kind="warning" title="Your requests could not load"><p>Nothing was changed. Try again in a moment.</p></Banner></LivePage>
  const d = q.data
  const failure = add.error ?? advance.error ?? rate.error
  const problem = failure ? (isApiError(failure) ? failure.message : 'That did not go through. Nothing was changed.') : ''
  const busy = add.isPending || advance.isPending || rate.isPending
  const open = d.items.filter((r) => r.status !== 'DONE')
  const toRate = d.items.filter((r) => r.canRate)
  const rated = d.items.filter((r) => r.rating != null)
  return (
    <LivePage tab={tab} page={page} subtext={subtext}>
      {problem && <div role="alert"><Banner kind="warning" title="Not saved"><p>{problem}</p></Banner></div>}
      {page.key === 'report' && (
        <>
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
            <ReportForm key={formKey} d={d} busy={busy} initial={seed} onSend={(x) => add.mutate({ category: x.category, description: x.description.trim(), permissionToEnter: x.permissionToEnter, hasPets: x.hasPets, photoCode: x.photoCode || undefined }, { onSuccess: () => { setSeed(EMPTY); setFormKey((k) => k + 1) } })} />
          </Card>
        </>
      )}
      {page.key === 'track' && (
        <Card labelledBy="lv-track-h">
          <h2 id="lv-track-h">Open requests</h2>
          {open.length === 0 ? <p>You have no open requests.</p> : <ul className="living-checks">{open.map((r) => <RequestRow key={r.id} r={r} busy={busy} run={() => advance.mutate(r.id)} />)}</ul>}
        </Card>
      )}
      {page.key === 'rate' && (
        <>
          <Card labelledBy="lv-torate-h">
            <h2 id="lv-torate-h">Waiting for your rating</h2>
            {toRate.length === 0 ? <p>Nothing is waiting for a rating.</p> : (
              <ul className="living-checks">{toRate.map((r) => <RequestRow key={r.id} r={r} busy={busy}><RateForm r={r} busy={busy} onRate={(rating, note) => rate.mutate({ id: r.id, rating, note })} /></RequestRow>)}</ul>
            )}
          </Card>
          {rated.length > 0 && (
            <Card labelledBy="lv-rated-h">
              <h2 id="lv-rated-h">Rated</h2>
              <ul className="living-checks">{rated.map((r) => <RequestRow key={r.id} r={r} busy={busy}><p>{ratingLine(r.rating ?? 0, r.followUp)}</p></RequestRow>)}</ul>
            </Card>
          )}
        </>
      )}
    </LivePage>
  )
}
