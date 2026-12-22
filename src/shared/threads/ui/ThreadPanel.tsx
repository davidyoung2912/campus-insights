import { useEffect, useState, type FormEvent } from 'react'
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { addThreadMessage, editThreadMessage, getThread, hereOnThread, markThreadRead, setThreadReaction, setThreadStands, withdrawThreadMessage, type ThreadBase } from '../../api/threadEndpoints'
import type { Envelope, ThreadMessage, ThreadSubjectType, ThreadView } from '../../api/types'
import { Banner } from '../../ui/Banner'
import { Button } from '../../ui/Button'
import { Field, SelectField } from '../../ui/Field'
import { Check, CircleCheck, Eye, ListPlus, MessageSquare, Pencil, Pin, Play, Send, ThumbsUp, Trash2, X } from '../../ui/icons'
import { changeProblem } from '../../notes/logic/problem'
import { formatDate } from '../../widgets/logic/format'
import { composeProblem, groupThread, MESSAGE_MAX, MESSAGE_TYPES, REACTIONS, STANDS_MAX, typeLabel } from '../logic/threadModel'

/** How often an open conversation is read again where there is no live hint. Untuned. */
const POLL_MS = 30_000

const REACTION_ICONS = { SEEN: Eye, ON_IT: Play, DONE: CircleCheck, AGREE: ThumbsUp, DISAGREE: X }

interface Props {
  subjectType: ThreadSubjectType
  subjectId: string
  title?: string
  /** Offered on each message where the screen can make an action from it. */
  onMakeAction?: (message: ThreadMessage) => void
  /** The team apps have their own routes. */
  base?: ThreadBase
  /** The chart point, for a chart thread. */
  mark?: string
}

/** For a list: the conversation is loaded when the person opens it. */
export function ThreadToggle({ label = 'Team conversation', ...props }: Props & { label?: string }) {
  const [open, setOpen] = useState(false)
  return (
    <>
      <Button icon={MessageSquare} variant="tertiary" aria-expanded={open} onClick={() => setOpen(!open)}>{open ? 'Hide the conversation' : label}</Button>
      {open && <ThreadPanel {...props} />}
    </>
  )
}

/** The conversation on one record: the same panel everywhere. What is typed stays in memory and nowhere else. */
export function ThreadPanel({ subjectType, subjectId, title = 'Conversation', onMakeAction, base = '', mark = '' }: Props) {
  const client = useQueryClient()
  // Signing out clears the query client, so the person does not need to be part of the key.
  const key = ['thread-view', base, subjectType, subjectId, mark] as const
  const thread = useQuery({ queryKey: key, queryFn: ({ signal }) => getThread(base, subjectType, subjectId, mark, signal), refetchInterval: POLL_MS })
  // Saying it is open and hearing who else has it open are one call. Nothing is stored.
  const here = useQuery({ queryKey: ['thread-here', base, subjectType, subjectId, mark], queryFn: ({ signal }) => hereOnThread(base, subjectType, subjectId, mark, signal), refetchInterval: POLL_MS, gcTime: 0, enabled: !!thread.data })
  const others = here.data?.data.others ?? []
  const [replyTo, setReplyTo] = useState<string | null>(null)
  const view = thread.data?.data
  const latest = view?.messages.at(-1)?.messageId
  const unread = view?.firstUnreadId
  // The marker stays where it was until the thread is loaded again.
  useEffect(() => {
    if (latest && unread) void markThreadRead(base, subjectType, subjectId, mark, latest)
  }, [base, subjectType, subjectId, mark, latest, unread])

  const put = (next: Envelope<ThreadView>) => client.setQueryData(key, next)
  const refresh = () => client.invalidateQueries({ queryKey: key })

  if (!view) {
    return thread.isError
      ? <Banner kind="warning" title="The conversation could not be loaded"><p>{changeProblem(thread.error)}</p></Banner>
      : <p role="status">Loading…</p>
  }
  return (
    <section className="page__section thread" aria-label={title}>
      <h3 className="chart__title">{title}</h3>
      {others.length > 0 && <p className="item__meta" role="status">Also here now: {others.join(', ')}</p>}
      {view.sharedWith && (
        <div className="thread__shared">
          <h4>With {view.sharedWith}: they can see this</h4>
          {view.shared.length === 0 ? <p className="item__meta">Nothing has been said there.</p> : (
            <ul className="notes">
              {view.shared.map((s, i) => (
                <li key={i} className="item">
                  <p className="item__meta"><strong>{s.fromName}</strong> · {formatDate(s.atUtc)}</p>
                  <p>{s.text}</p>
                </li>
              ))}
            </ul>
          )}
          <h4>Staff only: {view.sharedWith} cannot see this</h4>
        </div>
      )}
      <Stands base={base} view={view} onSaved={put} onStale={refresh} />
      {view.messages.length === 0 && <p className="item__meta">Nothing said yet.</p>}
      <ul className="notes" aria-live="polite">
        {groupThread(view.messages).map(({ message, replies }) => (
          <li key={message.messageId} className="item">
            <Message base={base} message={message} unread={unread === message.messageId} canPost={view.canPost} onChanged={refresh} onMakeAction={onMakeAction}
              onReply={() => setReplyTo(replyTo === message.messageId ? null : message.messageId)} />
            {replies.length > 0 && (
              <ul className="notes thread__replies">
                {replies.map((r) => <li key={r.messageId}><Message base={base} message={r} unread={unread === r.messageId} canPost={view.canPost} onChanged={refresh} onMakeAction={onMakeAction} /></li>)}
              </ul>
            )}
            {replyTo === message.messageId && <Composer base={base} view={view} replyToId={message.messageId} onSent={(next) => { put(next); setReplyTo(null) }} />}
          </li>
        ))}
      </ul>
      {view.canPost && <Composer base={base} view={view} onSent={put} />}
    </section>
  )
}

function Stands({ base, view, onSaved, onStale }: { base: ThreadBase; view: ThreadView; onSaved: (next: Envelope<ThreadView>) => void; onStale: () => void }) {
  const [editing, setEditing] = useState(false)
  const [text, setText] = useState('')
  const [seen, setSeen] = useState<string | undefined>()
  const [stale, setStale] = useState(false)
  const save = useMutation({
    mutationFn: () => setThreadStands(base, view.subjectType as ThreadSubjectType, view.subjectId, view.mark, text.trim(), stale ? view.standsAtUtc : seen),
    onSuccess: (next) => { onSaved(next); setEditing(false) },
    // Refused because someone else changed it: read theirs, which shows above, and keep what was typed.
    onError: () => { setStale(true); onStale() },
  })
  if (view.messages.length === 0) return null
  return (
    <div className="thread__stands">
      {view.stands && <p><strong>Where this stands:</strong> {view.stands} <span className="muted">{view.standsByName}{view.standsAtUtc ? `, ${formatDate(view.standsAtUtc)}` : ''}</span></p>}
      {view.canPost && !editing && <Button icon={Pin} variant="tertiary" onClick={() => { setText(view.stands ?? ''); setSeen(view.standsAtUtc); setStale(false); setEditing(true) }}>{view.stands ? 'Change where this stands' : 'Pin where this stands'}</Button>}
      {editing && (
        <form className="form-flow" onSubmit={(e) => { e.preventDefault(); save.mutate() }} noValidate>
          <Field label="Where this stands" hint="Leave empty to remove it." maxLength={STANDS_MAX} value={text} onChange={(e) => setText(e.target.value)} />
          <div className="work-actions">
            <Button icon={Check} type="submit" disabled={save.isPending}>Save</Button>
            <Button icon={X} variant="secondary" onClick={() => setEditing(false)}>Cancel</Button>
          </div>
          {save.isError && <Banner kind="danger" title="Not saved"><p>{changeProblem(save.error)}</p></Banner>}
        </form>
      )}
    </div>
  )
}

interface MessageProps {
  base: ThreadBase
  message: ThreadMessage
  unread: boolean
  canPost: boolean
  onChanged: () => void
  onReply?: () => void
  onMakeAction?: (message: ThreadMessage) => void
}

function Message({ base, message: m, unread, canPost, onChanged, onReply, onMakeAction }: MessageProps) {
  const [editing, setEditing] = useState(false)
  const [text, setText] = useState('')
  const change = useMutation({ mutationFn: (write: () => Promise<void>) => write(), onSuccess: () => { setEditing(false); onChanged() } })
  return (
    <div className="thread__message">
      {unread && <p className="badge badge--info">New since you last read</p>}
      <p className="item__meta">
        <strong>{m.authorName}</strong> · {formatDate(m.createdAtUtc)}
        {m.type !== 'COMMENT' && <> · <span className="badge">{typeLabel(m.type)}</span></>}
        {m.edited && !m.withdrawn && ' · edited'}
      </p>
      {m.withdrawn ? <p className="muted">Withdrawn.</p> : editing ? (
        <form className="form-flow" onSubmit={(e) => { e.preventDefault(); if (text.trim()) change.mutate(() => editThreadMessage(base, m.messageId, text.trim())) }} noValidate>
          <Field label="Your message" maxLength={MESSAGE_MAX} value={text} onChange={(e) => setText(e.target.value)} />
          <div className="work-actions">
            <Button icon={Check} type="submit" disabled={change.isPending || !text.trim()}>Save</Button>
            <Button icon={X} variant="secondary" onClick={() => setEditing(false)}>Cancel</Button>
          </div>
        </form>
      ) : <p>{m.text}</p>}
      {m.askedOfName && <p className="item__meta">For {m.askedOfName}, by {m.dueDate}. {m.openQuestion ? 'Waiting for an answer.' : 'Answered.'}</p>}
      {!m.withdrawn && (
        <div className="work-actions thread__actions">
          {REACTIONS.map((r) => {
            const have = m.reactions.find((x) => x.code === r.code)
            return (
              <Button key={r.code} icon={REACTION_ICONS[r.code]} variant={have?.mine ? 'secondary' : 'tertiary'} aria-pressed={have?.mine ?? false} disabled={change.isPending}
                onClick={() => change.mutate(() => setThreadReaction(base, m.messageId, r.code, !have?.mine))}>{have ? `${r.label} ${have.count}` : r.label}</Button>
            )
          })}
          {onReply && canPost && <Button icon={MessageSquare} variant="tertiary" onClick={onReply}>Reply</Button>}
          {onMakeAction && <Button icon={ListPlus} variant="tertiary" onClick={() => onMakeAction(m)}>Make an action</Button>}
          {m.mine && <Button icon={Pencil} variant="tertiary" onClick={() => { setText(m.text ?? ''); setEditing(true) }}>Edit</Button>}
          {m.mine && <Button icon={Trash2} variant="tertiary" disabled={change.isPending} onClick={() => change.mutate(() => withdrawThreadMessage(base, m.messageId))}>Withdraw</Button>}
        </div>
      )}
      {change.isError && <Banner kind="danger" title="Not saved"><p>{changeProblem(change.error)}</p></Banner>}
    </div>
  )
}

function Composer({ base, view, replyToId, onSent }: { base: ThreadBase; view: ThreadView; replyToId?: string; onSent: (next: Envelope<ThreadView>) => void }) {
  const [type, setType] = useState('COMMENT')
  const [text, setText] = useState('')
  const [askedOf, setAskedOf] = useState('')
  const [due, setDue] = useState('')
  const [mention, setMention] = useState('')
  const [problem, setProblem] = useState<string | null>(null)
  const question = type === 'QUESTION'
  const people = view.people.map((p) => ({ value: p.userId, label: p.displayName }))
  const send = useMutation({
    mutationFn: () => addThreadMessage(base, {
      subjectType: view.subjectType, subjectId: view.subjectId, mark: view.mark, type, text: text.trim(), replyToId,
      ...(question ? { askedOfUserId: askedOf, dueDate: due } : {}), mentionUserIds: mention ? [mention] : [],
    }),
    onSuccess: (next) => { setText(''); setType('COMMENT'); setAskedOf(''); setDue(''); setMention(''); onSent(next) },
  })
  const submit = (e: FormEvent) => {
    e.preventDefault()
    const found = composeProblem(type, text, askedOf, due, new Date().toISOString().slice(0, 10))
    setProblem(found)
    if (!found) send.mutate()
  }
  return (
    <form className="form-flow thread__composer" onSubmit={submit} noValidate>
      <Field label={replyToId ? 'Reply' : 'Say something'} maxLength={MESSAGE_MAX} value={text} onChange={(e) => setText(e.target.value)} {...(problem ? { error: problem } : {})} />
      {!replyToId && <SelectField label="Kind" value={type} options={MESSAGE_TYPES.map((t) => ({ value: t.value, label: t.label }))} onChange={setType} />}
      {question && <SelectField label="Question for" value={askedOf} emptyLabel="Choose a person" options={people} onChange={setAskedOf} />}
      {question && <Field label="Answer needed by" type="date" value={due} onChange={(e) => setDue(e.target.value)} />}
      <SelectField label="Mention (optional)" value={mention} emptyLabel="Nobody" options={people} onChange={setMention} />
      <div className="work-actions">
        <Button icon={Send} type="submit" disabled={send.isPending || !text.trim()}>{send.isPending ? 'Sending' : 'Send'}</Button>
      </div>
      {send.isError && <Banner kind="danger" title="Not sent"><p>{changeProblem(send.error)}</p></Banner>}
    </form>
  )
}
