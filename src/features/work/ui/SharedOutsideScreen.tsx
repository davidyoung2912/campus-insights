import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { useState, type FormEvent } from 'react'
import { useSearchParams } from 'react-router'
import { answerPublication, getExchange, getPublicationTargets, previewPublication, publish, withdrawPublication } from '../../../shared/api/publicationEndpoints'
import type { PublicationData, PublicationTarget, PublicationTargetsData, PublishRequest } from '../../../shared/api/types'
import { coordinationProblem } from '../../../shared/coordination/logic/coordination'
import { kindLabel, targetState } from '../../../shared/publications/logic/publications'
import { PublicationBody } from '../../../shared/publications/ui/PublicationBody'
import { Banner } from '../../../shared/ui/Banner'
import { Button } from '../../../shared/ui/Button'
import { Card } from '../../../shared/ui/Card'
import { Dialog } from '../../../shared/ui/Dialog'
import { Field, SelectField } from '../../../shared/ui/Field'
import { Ban, ExternalLink, Eye, Handshake, Send, X } from '../../../shared/ui/icons'
import { PageHeader } from '../../../shared/ui/PageHeader'
import { PageLoading } from '../../../shared/ui/Skeleton'
import { formatDate } from '../../../shared/widgets/logic/format'
import { Picture } from '../../../shared/visual/ui/Picture'
import { useAskAboutMark } from '../../../shared/winston/useAskAboutMark'
import { exchangeTimeline, replyRail } from '../logic/pictures'

const exchangeKey = (t: PublicationTarget) => ['publications', t.kind, t.id]

/** What staff say to vendors, university partners and owners (collaboration C9). Nothing is shared until it is published. */
export default function SharedOutsideScreen() {
  const query = useQuery({ queryKey: ['publications', 'targets'], queryFn: ({ signal }) => getPublicationTargets(signal) })
  const [params, setParams] = useSearchParams()
  const data = query.data?.data
  const onAsk = useAskAboutMark('Shared outside')
  const chosen = data?.targets.find((t) => t.kind === params.get('kind') && t.id === params.get('id'))
  return (
    <>
      <PageHeader title="Shared outside" subtext="Vendors, universities and owners" icon={Handshake} back />
      <div className="page">
        {query.isPending && <PageLoading label="Loading shared records" />}
        {query.isError && <Banner kind="warning" title="This could not be loaded"><p>{coordinationProblem(query.error)}</p></Banner>}
        {data && <p className="muted">{data.note}</p>}
        {chosen && data && <Exchange key={`${chosen.kind}-${chosen.id}`} target={chosen} data={data} />}
        {data && (
          <Card labelledBy="outside-h">
            <h2 id="outside-h">Records</h2>
            {data.targets.length === 0 && <p className="muted">Nothing in your access can be shared.</p>}
            <Picture id="replies-due" data={replyRail(data.targets)} onAsk={onAsk} />
            <section className="item-list" aria-label="Records you may publish to">
              <ul>
                {data.targets.map((t) => {
                  const state = targetState(t)
                  return (
                    <li key={`${t.kind}-${t.id}`} className="item">
                      <p className="item__title">{t.title}</p>
                      <p className="item__meta">
                        <span className={`badge ${state.badge}`}>{state.label}</span>
                        <span>{kindLabel(t.kind)}: {t.audienceName}</span>
                        {t.replyDueUtc && <span>Reply due {formatDate(t.replyDueUtc.slice(0, 10))}</span>}
                      </p>
                      <div className="work-actions">
                        <Button icon={ExternalLink} variant="tertiary" aria-pressed={chosen === t} onClick={() => setParams({ kind: t.kind, id: t.id }, { replace: true })}>Open</Button>
                      </div>
                    </li>
                  )
                })}
              </ul>
            </section>
          </Card>
        )}
      </div>
    </>
  )
}

function Exchange({ target, data }: { target: PublicationTarget; data: PublicationTargetsData }) {
  const client = useQueryClient()
  const query = useQuery({ queryKey: exchangeKey(target), queryFn: ({ signal }) => getExchange(target.kind, target.id, signal) })
  const refresh = () => client.invalidateQueries({ queryKey: ['publications'] })
  const onAsk = useAskAboutMark('Shared outside')
  const withdraw = useMutation({ mutationFn: withdrawPublication, onSuccess: refresh })
  return (
    <Card labelledBy="exchange-h">
      <h2 id="exchange-h">{target.title}</h2>
      <p className="muted">{kindLabel(target.kind)}: {target.audienceName}</p>
      {query.isError && <Banner kind="warning" title="The history could not be loaded"><p>{coordinationProblem(query.error)}</p></Banner>}
      {withdraw.isError && <p role="alert" className="field__error">{coordinationProblem(withdraw.error)}</p>}
      {query.data && query.data.data.items.length === 0 && <p className="muted">Nothing has been said yet.</p>}
      {query.data && <Picture id="exchange" data={exchangeTimeline(query.data.data.items)} onAsk={onAsk} />}
      <section className="item-list" aria-label={`Said on ${target.title}`}>
        <ul>
          {query.data?.data.items.map((item, i) => (
            <li key={item.id ?? i} className="item">
              <PublicationBody item={item} />
              {item.canWithdraw && item.id && (
                <div className="work-actions">
                  <Button icon={Ban} variant="tertiary" disabled={withdraw.isPending} onClick={() => withdraw.mutate(item.id!)}>Withdraw</Button>
                </div>
              )}
              {target.kind === 'OWNER' && item.id && !item.withdrawn && item.notes.some((n) => !n.fromStaff) && <AnswerForm item={item} onDone={refresh} />}
            </li>
          ))}
        </ul>
      </section>
      {target.closedReason ? <p role="status" className="muted">{target.closedReason}</p> : <Compose target={target} data={data} onDone={refresh} />}
    </Card>
  )
}

function AnswerForm({ item, onDone }: { item: PublicationData; onDone: () => void }) {
  const [text, setText] = useState('')
  const answer = useMutation({ mutationFn: () => answerPublication(item.id!, text), onSuccess: () => { setText(''); onDone() } })
  return (
    <form className="form-flow" noValidate onSubmit={(e) => { e.preventDefault(); answer.mutate() }}>
      <Field label={`Answer on ${item.title ?? 'this publication'}`} maxLength={500} value={text} onChange={(e) => setText(e.target.value)} />
      {answer.isError && <p role="alert" className="field__error">{coordinationProblem(answer.error)}</p>}
      <Button icon={Send} type="submit" disabled={!text.trim() || answer.isPending}>Send answer</Button>
    </form>
  )
}

function Compose({ target, data, onDone }: { target: PublicationTarget; data: PublicationTargetsData; onDone: () => void }) {
  const owner = target.kind === 'OWNER'
  const [title, setTitle] = useState('')
  const [text, setText] = useState('')
  const [replyBy, setReplyBy] = useState('')
  const [snapshotId, setSnapshotId] = useState('')
  const body = (): PublishRequest => ({ kind: target.kind, targetId: target.id, title: owner ? title : undefined, text, replyBy: replyBy || undefined, snapshotId: owner ? snapshotId || undefined : undefined })
  const preview = useMutation({ mutationFn: () => previewPublication(body()) })
  const send = useMutation({
    mutationFn: () => publish(body()),
    onSuccess: () => {
      preview.reset()
      setTitle('')
      setText('')
      setReplyBy('')
      setSnapshotId('')
      onDone()
    },
  })
  const shown = preview.data?.data
  const submit = (e: FormEvent) => {
    e.preventDefault()
    preview.mutate()
  }
  return (
    <form className="form-flow" noValidate onSubmit={submit}>
      <h3>Write to {target.audienceName}</h3>
      {owner && <Field label="Title" maxLength={160} value={title} onChange={(e) => setTitle(e.target.value)} />}
      <label className="field__label" htmlFor="publication-text">What they will read</label>
      <textarea id="publication-text" className="field__input" rows={3} maxLength={data.maxText} value={text} onChange={(e) => setText(e.target.value)} />
      <Field label="Ask for a reply by (optional)" type="date" value={replyBy} onChange={(e) => setReplyBy(e.target.value)} />
      {owner && data.snapshots.length > 0 && (
        <SelectField label="Approved snapshot (optional)" value={snapshotId} emptyLabel="None" options={data.snapshots.map((s) => ({ value: s.id, label: `${s.title}, ${formatDate(s.asOfDate)}` }))} onChange={setSnapshotId} />
      )}
      {preview.isError && <p role="alert" className="field__error">{coordinationProblem(preview.error)}</p>}
      <Button icon={Eye} type="submit" disabled={!text.trim() || (owner && !title.trim()) || preview.isPending}>Preview</Button>
      {shown && (
        <Dialog title="As they will see it" subtext={shown.audienceName} icon={Eye} onClose={() => { preview.reset(); send.reset() }}>
          <PublicationBody item={shown.item} />
          {shown.sharedChannel && <p className="muted">{shown.sharedChannel}</p>}
          {send.isError && <p role="alert" className="field__error">{coordinationProblem(send.error)}</p>}
          <div className="button-row">
            <Button icon={Send} disabled={send.isPending} onClick={() => send.mutate()}>Publish</Button>
            <Button icon={X} variant="secondary" onClick={() => preview.reset()}>Keep editing</Button>
          </div>
        </Dialog>
      )}
    </form>
  )
}
