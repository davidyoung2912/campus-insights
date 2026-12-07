import { useState } from 'react'
import { useParams } from 'react-router'
import { addActionComment, updateAction } from '../../../shared/api/endpoints'
import type { ActionStatus } from '../../../shared/api/types'
import { Banner } from '../../../shared/ui/Banner'
import { Button } from '../../../shared/ui/Button'
import { Card } from '../../../shared/ui/Card'
import { ListChecks } from '../../../shared/ui/icons'
import { NotFound } from '../../../shared/ui/NotFound'
import { PageHeader } from '../../../shared/ui/PageHeader'
import { useAction, useActionNotes, useWorkMutation } from '../hooks/useWork'
import { COMMENT_MAX, isGuid, moveLabel, nextActionStatuses } from '../logic/workRules'
import { LevelBadge, QueryGate, StatusBadge } from './WorkParts'
import { problemText } from '../logic/problemText'

/** One action: its facts, the moves the lifecycle allows, and a note box. Notes are listed oldest first. */
export default function ActionScreen() {
  const { actionId = '' } = useParams()
  if (!isGuid(actionId)) return <NotFound />
  return <ActionBody id={actionId} />
}

function ActionBody({ id }: { id: string }) {
  const query = useAction(id)
  const move = useWorkMutation((statusCode: ActionStatus) => updateAction(id, { statusCode }))
  const comment = useWorkMutation((text: string) => addActionComment(id, text))
  const [text, setText] = useState('')
  const notes = useActionNotes(id)
  const header = <PageHeader title="Action" subtext="Status, notes and follow-up" back icon={ListChecks} />
  if (query.isPending || query.isError) {
    const gone = query.isError && (query.error as { code?: string }).code === 'notFound'
    return <>{header}<div className="page">{gone ? <Banner kind="warning" title="Not available"><p>This action is not available to you, or no longer exists.</p></Banner> : <QueryGate query={query} label="the action" />}</div></>
  }
  const a = query.data.data
  const tooLong = text.length > COMMENT_MAX
  const send = (e: React.FormEvent) => {
    e.preventDefault()
    const t = text.trim()
    if (!t || tooLong) return
    comment.mutate(t, { onSuccess: () => setText('') })
  }
  return (
    <>
      {header}
      <div className="page">
        <Card>
          <h2>{a.title}</h2>
          <p className="item__meta"><LevelBadge code={a.priorityCode} /><StatusBadge code={a.statusCode} />{a.isOverdue && <span className="badge badge--bad">Overdue</span>}</p>
          {a.description && <p>{a.description}</p>}
          <dl className="facts">
            <dt>Owner</dt><dd>{a.assignedToName ?? 'Not assigned'}</dd>
            <dt>Due</dt><dd>{a.dueDate ?? 'No due date'}</dd>
            {a.completedAtUtc && <><dt>Closed</dt><dd>{a.completedAtUtc.slice(0, 10)}</dd></>}
          </dl>
          <div className="work-actions">
            {nextActionStatuses(a.statusCode).map((to) => (
              <Button key={to} variant={to === 'COMPLETED' ? 'primary' : 'secondary'} disabled={move.isPending} onClick={() => move.mutate(to)}>{moveLabel(a.statusCode, to)}</Button>
            ))}
          </div>
          {move.isError && <Banner kind="danger" title="The status was not changed"><p>{problemText(move.error, 'the change')}</p></Banner>}
        </Card>
        <Card>
          <form onSubmit={send}>
            <div className="field">
              <div className="field__top"><label htmlFor="action-note">Add a note</label></div>
              <p className="field__hint">Progress, blockers or the outcome. {COMMENT_MAX - text.length} characters left.</p>
              <textarea id="action-note" className="field__input" rows={3} value={text} onChange={(e) => setText(e.target.value)} aria-invalid={tooLong || undefined} />
            </div>
            <Button type="submit" disabled={comment.isPending || !text.trim() || tooLong}>{comment.isPending ? 'Saving' : 'Add note'}</Button>
          </form>
          {comment.isError && <Banner kind="danger" title="The note was not saved"><p>{problemText(comment.error, 'saving the note')}</p></Banner>}
          <h3>Notes</h3>
          {notes.isError && <Banner kind="warning" title="Notes could not be loaded"><p>{problemText(notes.error, 'loading the notes')}</p></Banner>}
          {notes.isSuccess && notes.data.data.length === 0 && <p className="item__meta">No notes yet.</p>}
          {notes.isSuccess && notes.data.data.length > 0 && (
            <ul className="notes" aria-live="polite">
              {notes.data.data.map((n) => (
                <li key={n.commentId} className="item">
                  <p>{n.commentText}</p>
                  <p className="item__meta">{n.authorName ?? 'Someone'} · {n.createdAtUtc.slice(0, 10)}</p>
                </li>
              ))}
            </ul>
          )}
        </Card>
      </div>
    </>
  )
}
