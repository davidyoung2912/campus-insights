import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { useState, type FormEvent } from 'react'
import { Link } from 'react-router'
import { answerAnnouncementQuestion, askAnnouncement, confirmAnnouncement, decideAnnouncement, getAnnouncement, remindAnnouncement, withdrawAnnouncement, type TeamBase } from '../../api/coordinationEndpoints'
import type { AnnouncementDetail, AnnouncementSummary } from '../../api/types'
import { Banner } from '../../ui/Banner'
import { Button } from '../../ui/Button'
import { Field } from '../../ui/Field'
import { ArrowRight, Bell, Check, CheckCheck, MessageCircleQuestion, Send, Trash2, X } from '../../ui/icons'
import { PageLoading } from '../../ui/Skeleton'
import { formatDate } from '../../widgets/logic/format'
import { announcementState, audienceLabel, coordinationProblem } from '../logic/coordination'
import { Picture } from '../../visual/ui/Picture'
import { useAskAboutMark } from '../../winston/useAskAboutMark'
import { announcementDatesPicture, coveragePicture } from '../logic/pictures'

/** The rows of announcements. The title opens one: by address in Campus Insights, in place in the team apps. */
export function AnnouncementRows({ items, onOpen }: { items: readonly AnnouncementSummary[]; onOpen?: (id: string) => void }) {
  if (items.length === 0) return <p className="muted">No announcements.</p>
  return (
    <section className="item-list" aria-label="Announcements">
      <ul>
        {items.map((a) => (
          <li className="item" key={a.id}>
            <p className="item__title">{onOpen ? a.title : <Link to={`/work/announcements/${a.id}`}>{a.title}</Link>}</p>
            <p className="item__meta">
              {a.mustConfirm && <span className="badge badge--watch">Please confirm</span>}
              {a.canDecide && <span className="badge badge--watch">Needs your approval</span>}
              {a.state !== 'PUBLISHED' && <span className="badge badge--info">{announcementState(a.state)}</span>}
              <span>{audienceLabel(a.audience)}, {a.scopeName}</span>
              <span>{a.mine ? 'You' : a.byName}</span>
              <span>{formatDate(a.effectiveDate)}</span>
            </p>
            {onOpen && <div className="work-actions"><Button icon={ArrowRight} variant="secondary" aria-label={`Open: ${a.title}`} onClick={() => onOpen(a.id)}>Open</Button></div>}
          </li>
        ))}
      </ul>
    </section>
  )
}

/** One announcement: read, confirm and ask; for who wrote it, coverage by property, reminders and answers. */
export function AnnouncementView({ base, announcementId }: { base: TeamBase; announcementId: string }) {
  const client = useQueryClient()
  const key = ['announcement', base, announcementId] as const
  const query = useQuery({ queryKey: key, queryFn: ({ signal }) => getAnnouncement(base, announcementId, signal) })
  const act = useMutation({
    mutationFn: (run: () => Promise<{ data: AnnouncementDetail }>) => run(),
    onSuccess: (r) => { client.setQueryData(key, r); void client.invalidateQueries({ queryKey: ['announcements', base] }) },
  })
  const [question, setQuestion] = useState('')
  const onAsk = useAskAboutMark('Announcement')
  if (query.isPending) return <PageLoading label="Loading the announcement" />
  if (query.isError) return <Banner kind="warning" title="The announcement could not be loaded"><p>{coordinationProblem(query.error)}</p></Banner>
  const d = query.data.data
  const a = d.announcement
  const ask = (e: FormEvent) => {
    e.preventDefault()
    act.mutate(() => askAnnouncement(base, announcementId, question.trim()), { onSuccess: () => setQuestion('') })
  }
  return (
    <>
      <h2>{a.title}</h2>
      <p className="item__meta">
        <span className="badge badge--info">{announcementState(a.state)}</span>
        <span>{audienceLabel(a.audience)}, {a.scopeName}{d.dutyLabel ? `, ${d.dutyLabel}` : ''}</span>
        <span>From {a.byName}</span>
        <span>{formatDate(a.effectiveDate)} to {formatDate(a.expiryDate)}</span>
        {d.sourceText && <span>Source: {d.sourceText}</span>}
        {d.postToSlack && <span>Posted to the simulated Slack; nothing was sent outside the app</span>}
      </p>
      <p>{d.body}</p>
      {act.isError && <p role="alert" className="field__error">{coordinationProblem(act.error)}</p>}
      <div className="button-row">
        {a.mustConfirm && <Button icon={Check} disabled={act.isPending} onClick={() => act.mutate(() => confirmAnnouncement(base, announcementId))}>I have read this</Button>}
        {a.needsConfirm && a.confirmed && <p className="muted">You confirmed this.</p>}
        {a.canDecide && <Button icon={CheckCheck} disabled={act.isPending} onClick={() => act.mutate(() => decideAnnouncement(announcementId, true))}>Approve and publish</Button>}
        {a.canDecide && <Button icon={X} variant="secondary" disabled={act.isPending} onClick={() => act.mutate(() => decideAnnouncement(announcementId, false))}>Return</Button>}
        {d.canRemind && <Button icon={Bell} variant="secondary" disabled={act.isPending} onClick={() => act.mutate(() => remindAnnouncement(announcementId))}>Remind the outstanding</Button>}
        {d.canWithdraw && <Button icon={Trash2} variant="tertiary" disabled={act.isPending} onClick={() => act.mutate(() => withdrawAnnouncement(announcementId))}>Withdraw</Button>}
      </div>
      <Picture id="announcement-dates" data={announcementDatesPicture(a)} onAsk={base === '' ? onAsk : undefined} />
      <Picture id="announcement-coverage" data={coveragePicture(d.coverage, a.needsConfirm)} onAsk={base === '' ? onAsk : undefined} />
      {d.coverage.length > 0 && (
        <section aria-label="Confirmed by property">
          <h3>{a.needsConfirm ? 'Confirmed by property' : 'Sent by property'}</h3>
          <ul>
            {d.coverage.map((c) => <li key={c.placeName}>{c.placeName}: {a.needsConfirm ? `${c.confirmed} of ${c.asked} (${c.percent}%)` : c.asked}</li>)}
          </ul>
        </section>
      )}
      {(d.questions.length > 0 || d.canAsk) && (
        <section aria-label="Questions">
          <h3><MessageCircleQuestion aria-hidden="true" focusable="false" /> Questions</h3>
          <ul>
            {d.questions.map((q) => (
              <li key={q.id}>
                <p><strong>{q.mine ? 'You asked: ' : ''}{q.text}</strong></p>
                {q.answer ? <p>{q.answer} <span className="muted">{q.answeredByName}</span></p> : <p className="muted">Not answered yet.</p>}
                {q.canAnswer && <Answer disabled={act.isPending} onAnswer={(text) => act.mutate(() => answerAnnouncementQuestion(announcementId, q.id, text))} />}
              </li>
            ))}
          </ul>
          {d.canAsk && (
            <form className="form-flow" onSubmit={ask} noValidate>
              <Field label="Ask a question" value={question} maxLength={300} onChange={(e) => setQuestion(e.target.value)} />
              <Button icon={Send} type="submit" disabled={act.isPending || !question.trim()}>Ask</Button>
            </form>
          )}
        </section>
      )}
    </>
  )
}

function Answer({ disabled, onAnswer }: { disabled: boolean; onAnswer: (text: string) => void }) {
  const [text, setText] = useState('')
  return (
    <form className="form-flow" onSubmit={(e) => { e.preventDefault(); onAnswer(text.trim()) }} noValidate>
      <Field label="Answer for everyone" value={text} maxLength={600} onChange={(e) => setText(e.target.value)} />
      <Button icon={Send} type="submit" disabled={disabled || !text.trim()}>Answer</Button>
    </form>
  )
}
