import { ThreadToggle } from '../../../shared/threads/ui/ThreadPanel'
import { useState } from 'react'
import type { ConnectAuditAgreementData } from '../../../shared/api/types'
import { COMMENT_MAX, noteProblem, trailText, waitingText } from '../../../shared/connect/connectRoom'
import { Banner } from '../../../shared/ui/Banner'
import { Button } from '../../../shared/ui/Button'
import { Card } from '../../../shared/ui/Card'
import { Field } from '../../../shared/ui/Field'
import { Send, ShieldCheck } from '../../../shared/ui/icons'
import { formatDate } from '../../../shared/widgets/logic/format'
import { useWorkspace } from '../../../shared/workspace/useWorkspace'
import { useConnectAudit, useRecordConnectReview, useReplyConnectComment } from '../hooks/useConnectAudit'
import { changeProblem } from '../logic/problem'

function WaitingComment({ id, packageTitle, note, on }: { id: string; packageTitle: string; note: string; on: string }) {
  const reply = useReplyConnectComment()
  const [text, setText] = useState('')
  const [shown, setShown] = useState(false)
  const problem = shown ? noteProblem(text) : null
  return (
    <li>
      On {packageTitle}, {formatDate(on)}: {note}
      <form
        className="form-flow"
        noValidate
        onSubmit={(e) => {
          e.preventDefault()
          setShown(true)
          if (noteProblem(text)) return
          reply.mutate({ id, note: text.trim() })
        }}
      >
        <Field label={`Reply on ${packageTitle}: ${note.slice(0, 30)}`} maxLength={COMMENT_MAX} value={text} error={problem ?? undefined} onChange={(e) => setText(e.target.value)} />
        <Button icon={Send} type="submit" disabled={reply.isPending}>Send reply</Button>
      </form>
      {reply.isError && <Banner kind="danger" title="That was not saved">{changeProblem(reply.error)}</Banner>}
    </li>
  )
}

function AgreementAudit({ a, days, mayReview }: { a: ConnectAuditAgreementData; days: number; mayReview: boolean }) {
  const review = useRecordConnectReview()
  return (
    <Card labelledBy={`ca-${a.agreementId}`}>
      <h3 id={`ca-${a.agreementId}`}>{a.agreementCode}: {a.propertyName}</h3>
      <p className="muted">{a.organizationName}. Access: {a.stateLabel}.</p>
      <h4>Access review</h4>
      <p>{a.reviewStanding} Next review {formatDate(a.nextReviewDate)}{a.lastReviewedOn ? `; last recorded ${formatDate(a.lastReviewedOn)}` : '; none recorded yet'}.</p>
      {mayReview && (
        <Button icon={ShieldCheck} variant="secondary" disabled={review.isPending} onClick={() => review.mutate(a.agreementId)}>Record the review of {a.agreementCode}</Button>
      )}
      {review.isError && <Banner kind="danger" title="The review was not recorded">{changeProblem(review.error)}</Banner>}
      <h4>Publication</h4>
      {a.publications.length === 0 ? <p>No package has been published.</p> : (
        <ul className="plain">
          {a.publications.map((p) => (
            <li key={p.packageId}>{p.title}: approved {p.approvedOn ? formatDate(p.approvedOn) : 'on an unknown date'}{p.approvedByName ? ` by ${p.approvedByName}` : ''}; {p.comments} partner comment{p.comments === 1 ? '' : 's'}. <ThreadToggle subjectType="CONNECT_PACKAGE" subjectId={p.packageId} label={`Conversation on ${p.title}`} /></li>
          ))}
        </ul>
      )}
      <h4>Comments</h4>
      <p>{waitingText(a.waiting.length)}</p>
      {a.waiting.length > 0 && <ul className="plain">{a.waiting.map((w) => <WaitingComment key={w.id} id={w.id} packageTitle={w.packageTitle} note={w.note} on={w.on} />)}</ul>}
      <h4>Access trail</h4>
      <p>{trailText(a.roomOpens, a.commentsAdded, days)}</p>
      {a.events.length > 0 && (
        <ul className="plain">
          {a.events.map((e, i) => <li key={`${e.atUtc}-${i}`}>{formatDate(e.atUtc)}: {e.roleLabel} {e.kindLabel.toLowerCase()}.</li>)}
        </ul>
      )}
    </Card>
  )
}

/** Campus Connect evidence room audit (CON6): review standing, what was published, comments waiting for a reply and which partner role opened the room. */
export function ConnectAuditStaff() {
  const { user } = useWorkspace()
  const q = useConnectAudit()
  const mayReview = user?.permissions.includes('ADMIN.ACCESS') ?? false
  const agreements = q.data?.data.agreements ?? []
  if (!q.isSuccess || agreements.length === 0) return null
  return (
    <section aria-labelledby="cau-h" className="page__section">
      <h2 id="cau-h">Evidence room and access audit for Campus Connect</h2>
      <p className="muted">{q.data.data.note}</p>
      {agreements.map((a) => <AgreementAudit key={a.agreementId} a={a} days={q.data.data.windowDays} mayReview={mayReview} />)}
    </section>
  )
}
