import { useState, type FormEvent } from 'react'
import { useNavigate, useParams } from 'react-router'
import { isApiError } from '../../../shared/api/errors'
import { Banner } from '../../../shared/ui/Banner'
import { Button } from '../../../shared/ui/Button'
import { Card } from '../../../shared/ui/Card'
import { Field, SelectField } from '../../../shared/ui/Field'
import { CircleCheck, Compass, ListPlus, MessageSquare, TriangleAlert, UserPlus } from '../../../shared/ui/icons'
import { MycroftArt } from '../../../shared/ui/MycroftArt'
import { PageHeader } from '../../../shared/ui/PageHeader'
import { AskWinstonButton } from '../../../shared/winston/AskWinstonButton'
import { useFinding, useFindingActions } from '../hooks/useFinding'
import { FINDING_QUESTION, actionDraftTitle, canAcknowledge, evidenceNote, reasonText, readingText, recoveredAt, standing, textProblem } from '../logic/findingModel'
import { findingStateView, severityView } from '../logic/mycroftModel'

const Badge = ({ view }: { view: { label: string; tone: string } }) => <span className={`badge badge--${view.tone}`}>{view.label}</span>
const when = (iso: string): string => new Date(iso).toLocaleString('en-US', { dateStyle: 'medium', timeStyle: 'short' })

/** One finding Mycroft raised for the signed-in person: the evidence, what happened to it, and what they can do (acknowledge, comment, hand it on, follow it up, ask Winston). */
export default function FindingScreen() {
  const { findingId = '' } = useParams()
  const navigate = useNavigate()
  const query = useFinding(findingId)
  const actions = useFindingActions(findingId)
  const [comment, setComment] = useState('')
  const [commentError, setCommentError] = useState<string | null>(null)
  const [assignee, setAssignee] = useState('')
  const [note, setNote] = useState('')
  const [assignError, setAssignError] = useState<string | null>(null)

  if (query.isError && isApiError(query.error) && (query.error.code === 'notFound' || query.error.code === 'forbidden')) {
    return (
      <>
        <PageHeader title="Finding" subtext="Not available" icon={TriangleAlert} back />
        <div className="page"><Card><MycroftArt pose="mycroft" size={96} /><p>This finding is not available to you. It may have been sent to someone else, or it is outside what you are allowed to see.</p></Card></div>
      </>
    )
  }
  const d = query.data?.data
  if (!d) {
    return (
      <>
        <PageHeader title="Finding" subtext="What Mycroft found" icon={TriangleAlert} back />
        <div className="page" aria-busy={query.isPending}>{query.isError ? <Banner kind="danger" title="The finding could not be loaded.">Try again in a moment.</Banner> : <p className="muted">Loading the finding.</p>}</div>
      </>
    )
  }
  const f = d.finding
  const recovered = recoveredAt(d)
  const submitComment = (e: FormEvent) => {
    e.preventDefault()
    const problem = textProblem(comment, true)
    setCommentError(problem)
    if (!problem) actions.comment.mutate(comment, { onSuccess: () => setComment('') })
  }
  const submitAssign = (e: FormEvent) => {
    e.preventDefault()
    const problem = textProblem(note, false) ?? (assignee ? null : 'Choose who to hand it to.')
    setAssignError(problem)
    if (!problem) actions.assign.mutate({ assigneeId: assignee, ...(note.trim() ? { note: note.trim() } : {}) }, { onSuccess: () => { setAssignee(''); setNote('') } })
  }
  const failed = actions.acknowledge.isError || actions.comment.isError || actions.assign.isError

  return (
    <>
      <PageHeader title={f.title} subtext={f.propertyName ? `${f.ruleName} at ${f.propertyName}` : f.ruleName} icon={TriangleAlert} back />
      <div className="page finding">
        <Card>
          <div className="finding__facts">
            <Badge view={severityView(f.severity)} />
            <Badge view={findingStateView(f.state)} />
            <span>Opened {when(f.openedAtUtc)}</span>
            <span>Last checked {when(f.lastEvaluatedAtUtc)}</span>
          </div>
          <p>{f.summary}</p>
          <p className="muted">{standing(d)}</p>
          {f.state === 'QUALIFIED' && <Banner kind="warning" title="Built on data that is not current">{f.qualifiedReason ?? 'It becomes active again when the data recovers.'}</Banner>}
          {recovered && <Banner kind="success" title="Recovered">It stayed clear and recovered on {when(recovered)}. The history below shows how.</Banner>}
          <div className="finding__actions">
            {canAcknowledge(d) && <Button icon={CircleCheck} onClick={() => actions.acknowledge.mutate()} disabled={actions.acknowledge.isPending}>Acknowledge</Button>}
            <Button icon={ListPlus} variant="secondary" onClick={() => void navigate('/work', { state: { draftAction: actionDraftTitle(f.title) } })}>Open as action</Button>
            <AskWinstonButton question={FINDING_QUESTION} about={f.title} propertyId={f.propertyId ?? undefined} />
          </div>
          {failed && <Banner kind="danger" title="That did not save.">Nothing was changed. Try again.</Banner>}
        </Card>

        <section aria-labelledby="finding-evidence" className="page__section">
          <h3 id="finding-evidence">Evidence</h3>
          {d.evidence.length === 0 ? <p className="muted">No readings are kept for this finding.</p> : (
            <ul className="finding__list">
              {d.evidence.map((e) => (
                <li key={e.sequence}>
                  <strong>{e.label}</strong>: {readingText(e.actual, e.unit)}
                  {e.threshold !== null && e.threshold !== undefined && <> (limit {readingText(e.threshold, e.unit)})</>}
                  <div className="finding__meta">As of {when(e.asOfUtc)}{e.period ? `, ${e.period}` : ''}{evidenceNote(e) ? `. ${evidenceNote(e)}` : ''}</div>
                </li>
              ))}
            </ul>
          )}
        </section>

        <section aria-labelledby="finding-history" className="page__section">
          <h3 id="finding-history">What happened</h3>
          <ul className="finding__list">
            {d.history.map((h) => (
              <li key={`${h.occurredAtUtc}-${h.toState}`}>
                {reasonText(h.reason)} <Badge view={findingStateView(h.toState)} />
                <div className="finding__meta">{when(h.occurredAtUtc)}</div>
              </li>
            ))}
          </ul>
        </section>

        <section aria-labelledby="finding-notes" className="page__section">
          <h3 id="finding-notes">Comments</h3>
          <form className="finding__form" onSubmit={submitComment} noValidate>
            <Field label="Add a comment" hint="Everyone this finding was sent to can read it." value={comment} maxLength={500} error={commentError ?? undefined} onChange={(e) => setComment(e.target.value)} />
            <div><Button type="submit" icon={MessageSquare} variant="secondary" disabled={actions.comment.isPending}>Comment</Button></div>
          </form>
          {d.notes.length > 0 && (
            <ul className="finding__list">
              {d.notes.map((n) => (
                <li key={`${n.createdAtUtc}-${n.authorName}-${n.kind}`}>
                  {n.kind === 'ASSIGNMENT' ? <strong>{n.authorName} handed this to {n.assigneeName ?? 'a colleague'}.</strong> : <strong>{n.authorName}</strong>}
                  {n.text && <p>{n.text}</p>}
                  <div className="finding__meta">{when(n.createdAtUtc)}</div>
                </li>
              ))}
            </ul>
          )}
        </section>

        {d.you.canAssign && d.people.length > 0 && (
          <section aria-labelledby="finding-assign" className="page__section">
            <h3 id="finding-assign">Hand it on</h3>
            <form className="finding__form" onSubmit={submitAssign} noValidate>
              <SelectField label="Hand to" value={assignee} emptyLabel="Choose a colleague" options={d.people.map((p) => ({ value: p.userId, label: `${p.displayName} (${p.roleCode.toLowerCase().replaceAll('_', ' ')})` }))} onChange={setAssignee} />
              <Field label="Note (optional)" value={note} maxLength={500} error={assignError ?? undefined} onChange={(e) => setNote(e.target.value)} />
              <div><Button type="submit" icon={UserPlus} variant="secondary" disabled={actions.assign.isPending}>Hand over</Button></div>
            </form>
          </section>
        )}
        <p className="muted"><Compass aria-hidden="true" className="btn__icon" /> Winston can explain this finding from the same evidence you see here.</p>
      </div>
    </>
  )
}
