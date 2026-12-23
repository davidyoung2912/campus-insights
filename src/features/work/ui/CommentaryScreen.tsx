import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { useId, useState, type FormEvent } from 'react'
import { useSearchParams } from 'react-router'
import { getCommentary, moveCommentary, returnCommentary, saveCommentary } from '../../../shared/api/cycleEndpoints'
import type { CommentaryBoard, CommentaryPlace, CommentarySlot } from '../../../shared/api/types'
import { coordinationProblem } from '../../../shared/coordination/logic/coordination'
import { Banner } from '../../../shared/ui/Banner'
import { Button } from '../../../shared/ui/Button'
import { Card } from '../../../shared/ui/Card'
import { Dialog } from '../../../shared/ui/Dialog'
import { Field, SelectField } from '../../../shared/ui/Field'
import { Check, CircleHelp, Lock, Pencil, Save, Send, StickyNote, X } from '../../../shared/ui/icons'
import { PageHeader } from '../../../shared/ui/PageHeader'
import { PageLoading } from '../../../shared/ui/Skeleton'
import { formatValue } from '../../../shared/widgets/logic/format'
import { BLOCK_STATES, missing, monthName } from '../logic/cycles'
import { Picture } from '../../../shared/visual/ui/Picture'
import { useAskAboutMark } from '../../../shared/winston/useAskAboutMark'
import { commentaryBars } from '../logic/pictures'

type Editing = { place: CommentaryPlace; slot: CommentarySlot }

/** Each property's month, written once and read by the region and the portfolio (collaboration C7). */
export default function CommentaryScreen() {
  const [params, setParams] = useSearchParams()
  const period = params.get('period') ?? undefined
  const query = useQuery({ queryKey: ['commentary', period ?? ''], queryFn: ({ signal }) => getCommentary(period, signal) })
  const [placeId, setPlace] = useState('')
  const onAsk = useAskAboutMark('Commentary')
  const data = query.data?.data
  // A region or the portfolio shows its own summary with the property blocks beneath it.
  const chosen = data?.places.find((p) => p.placeId === placeId)
  const shown = !data ? [] : !chosen ? data.places : chosen.level === 'PORTFOLIO' ? data.places : chosen.level === 'REGION' ? data.places.filter((p) => p.regionId === chosen.placeId) : [chosen]
  const order = ['PORTFOLIO', 'REGION', 'PROPERTY']
  const places = [...shown].sort((a, b) => order.indexOf(a.level) - order.indexOf(b.level) || a.name.localeCompare(b.name))
  return (
    <>
      <PageHeader title="Commentary" subtext="What happened, why, what is being done and what help is needed" icon={StickyNote} back />
      <div className="page">
        {query.isPending && <PageLoading label="Loading commentary" />}
        {query.isError && <Banner kind="warning" title="Commentary could not be loaded"><p>{coordinationProblem(query.error)}</p></Banner>}
        {data && (
          <>
            <Card labelledBy="choose-h">
              <h2 id="choose-h">{monthName(data.periodStart)}</h2>
              <SelectField label="Month" value={data.periodStart} options={data.periods.map((p) => ({ value: p, label: monthName(p) }))} onChange={(v) => setParams({ period: v }, { replace: true })} />
              <SelectField label="Show" value={placeId} emptyLabel="Everything you can see" options={data.places.map((p) => ({ value: p.placeId, label: p.name }))} onChange={setPlace} />
            </Card>
            <Picture id="commentary" data={commentaryBars(places)} onAsk={onAsk} />
            {places.map((p) => <Place key={p.placeId} place={p} board={data} />)}
          </>
        )}
      </div>
    </>
  )
}

function Place({ place, board }: { place: CommentaryPlace; board: CommentaryBoard }) {
  const client = useQueryClient()
  const [editing, setEditing] = useState<Editing | null>(null)
  const [returning, setReturning] = useState<string | null>(null)
  const done = (r: { data: CommentaryBoard }) => {
    client.setQueryData(['commentary', r.data.periodStart], r)
    void client.invalidateQueries({ queryKey: ['commentary'] })
    void client.invalidateQueries({ queryKey: ['cycle'] })
  }
  const move = useMutation({ mutationFn: (v: { id: string; step: 'submit' | 'review' | 'lock' }) => moveCommentary(v.id, v.step), onSuccess: done })
  const owed = missing(place.slots)
  const id = `place-${place.placeId}`
  return (
    <Card labelledBy={id}>
      <h2 id={id}>{place.name}</h2>
      {owed > 0 && <p><span className="badge badge--warn">{owed} still to write</span></p>}
      {move.isError && <p role="alert" className="field__error">{coordinationProblem(move.error)}</p>}
      <section className="item-list" aria-label={`Commentary for ${place.name}`}>
        <ul>
          {place.slots.map((s) => {
            const state = s.status ? BLOCK_STATES[s.status] : undefined
            return (
              <li key={s.subjectCode} id={`commentary-${place.placeId}-${s.subjectCode}`} className="item">
                <p className="item__title">{s.subjectLabel}</p>
                <p className="item__meta">
                  <span className={`badge ${state?.badge ?? ''}`}>{state?.label ?? (s.required ? 'Needed' : 'Not written')}</span>
                  {s.changed && <span className="badge badge--warn">Figure changed since review</span>}
                  {s.actual !== undefined && s.actual !== null && <span>Actual {formatValue(s.actual, 'CURRENCY')}, budget {formatValue(s.budget ?? 0, 'CURRENCY')}</span>}
                  {s.changed && <span>At review: {formatValue(s.reviewedActual ?? 0, 'CURRENCY')}, budget {formatValue(s.reviewedBudget ?? 0, 'CURRENCY')}</span>}
                </p>
                {s.what && <p>{s.what}</p>}
                {s.why && <p><strong>Why:</strong> {s.why}</p>}
                {s.doing && <p><strong>Doing:</strong> {s.doing}</p>}
                {s.help && <p><strong>Help needed:</strong> {s.help}</p>}
                {s.returnQuestion && <p><strong>Returned with a question:</strong> {s.returnQuestion}</p>}
                {s.authorName && <p className="muted">Written by {s.authorName}{s.reviewerName ? `, reviewed by ${s.reviewerName}` : ''}.</p>}
                {s.previous && <p className="muted">Last month: {s.previous.what}{s.previous.doing ? ` Doing then: ${s.previous.doing}` : ''}</p>}
                <div className="work-actions">
                  {s.canWrite && <Button icon={Pencil} variant="secondary" onClick={() => setEditing({ place, slot: s })}>{s.id ? 'Edit' : 'Write'}</Button>}
                  {s.status === 'DRAFT' && s.canWrite && s.id && <Button icon={Send} disabled={move.isPending} onClick={() => move.mutate({ id: s.id!, step: 'submit' })}>Submit for review</Button>}
                  {s.canReview && s.id && <Button icon={Check} disabled={move.isPending} onClick={() => move.mutate({ id: s.id!, step: 'review' })}>Mark reviewed</Button>}
                  {s.id && (s.canReview || s.canLock) && <Button icon={CircleHelp} variant="secondary" onClick={() => setReturning(s.id!)}>Return with a question</Button>}
                  {s.canLock && s.id && <Button icon={Lock} variant="secondary" disabled={move.isPending} onClick={() => move.mutate({ id: s.id!, step: 'lock' })}>Lock</Button>}
                </div>
              </li>
            )
          })}
        </ul>
      </section>
      {editing && <Editor editing={editing} period={board.periodStart} onClose={() => setEditing(null)} onSaved={(r) => { done(r); setEditing(null) }} />}
      {returning && <ReturnDialog id={returning} onClose={() => setReturning(null)} onDone={(r) => { done(r); setReturning(null) }} />}
    </Card>
  )
}

function TextArea({ label, value, onChange }: { label: string; value: string; onChange: (v: string) => void }) {
  const id = useId()
  return (
    <div className="field">
      <label htmlFor={id}>{label}</label>
      <textarea id={id} rows={3} maxLength={600} value={value} onChange={(e) => onChange(e.target.value)} />
    </div>
  )
}

function Editor({ editing: { place, slot }, period, onClose, onSaved }: { editing: Editing; period: string; onClose: () => void; onSaved: (r: { data: CommentaryBoard }) => void }) {
  const [f, setF] = useState({ what: slot.what ?? '', why: slot.why ?? '', doing: slot.doing ?? '', help: slot.help ?? '' })
  const save = useMutation({
    mutationFn: () => saveCommentary({ level: place.level, placeId: place.placeId, periodStart: period, subjectCode: slot.subjectCode, ...f }),
    onSuccess: onSaved,
  })
  const submit = (e: FormEvent) => {
    e.preventDefault()
    save.mutate()
  }
  return (
    <Dialog title={`${slot.subjectLabel}, ${place.name}`} subtext={monthName(period)} icon={Pencil} onClose={onClose}>
      <form className="form-flow" onSubmit={submit} noValidate>
        {place.readers.length > 0 && <p className="muted">Read by those with access to {place.name}{slot.actual === undefined || slot.actual === null ? '' : ' and its finances'}: {place.readers.join(', ')}.</p>}
        {slot.suggestedWhat && !f.what && <Button icon={StickyNote} variant="secondary" onClick={() => setF({ ...f, what: slot.suggestedWhat ?? '' })}>Draft from the figures</Button>}
        <TextArea label="What happened" value={f.what} onChange={(what) => setF({ ...f, what })} />
        <TextArea label="Why" value={f.why} onChange={(why) => setF({ ...f, why })} />
        <TextArea label="What is being done" value={f.doing} onChange={(doing) => setF({ ...f, doing })} />
        <TextArea label="Help needed (optional)" value={f.help} onChange={(help) => setF({ ...f, help })} />
        {save.isError && <p role="alert" className="field__error">{coordinationProblem(save.error)}</p>}
        <div className="button-row">
          <Button icon={Save} type="submit" disabled={save.isPending}>Save draft</Button>
          <Button icon={X} variant="secondary" onClick={onClose}>Cancel</Button>
        </div>
      </form>
    </Dialog>
  )
}

function ReturnDialog({ id, onClose, onDone }: { id: string; onClose: () => void; onDone: (r: { data: CommentaryBoard }) => void }) {
  const [question, setQuestion] = useState('')
  const send = useMutation({ mutationFn: () => returnCommentary(id, question.trim()), onSuccess: onDone })
  const submit = (e: FormEvent) => {
    e.preventDefault()
    send.mutate()
  }
  return (
    <Dialog title="Return with a question" subtext="The writer gets it back as a draft" icon={CircleHelp} onClose={onClose}>
      <form className="form-flow" onSubmit={submit} noValidate>
        <Field label="Question" maxLength={300} value={question} onChange={(e) => setQuestion(e.target.value)} />
        {send.isError && <p role="alert" className="field__error">{coordinationProblem(send.error)}</p>}
        <div className="button-row">
          <Button icon={Send} type="submit" disabled={send.isPending || question.trim().length < 5}>Return</Button>
          <Button icon={X} variant="secondary" onClick={onClose}>Cancel</Button>
        </div>
      </form>
    </Dialog>
  )
}
