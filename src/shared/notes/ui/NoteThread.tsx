import { useState } from 'react'
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { listActionAssignees } from '../../api/endpoints'
import { queryKeys } from '../../api/queryKeys'
import { getNoteThread, replyToNote, resolveNote } from '../../api/teamworkEndpoints'
import { Banner } from '../../ui/Banner'
import { Button } from '../../ui/Button'
import { Field, SelectField } from '../../ui/Field'
import { CircleCheck, MessageSquare, RotateCcw, Send } from '../../ui/icons'
import { formatDate } from '../../widgets/logic/format'
import { useWorkspace } from '../../workspace/useWorkspace'
import { changeProblem } from '../logic/problem'

/** Replies to one note, and whether it is resolved. Opened on demand; people mentioned are told only if they can see the property. */
export function NoteThread({ noteId, propertyId, author }: { noteId: string; propertyId?: string; author: string }) {
  const [open, setOpen] = useState(false)
  return (
    <>
      <Button icon={MessageSquare} variant="tertiary" aria-expanded={open} onClick={() => setOpen(!open)}>{open ? 'Hide replies' : `Replies to ${author}`}</Button>
      {open && <Thread noteId={noteId} propertyId={propertyId} />}
    </>
  )
}

function Thread({ noteId, propertyId }: { noteId: string; propertyId?: string }) {
  const { owner } = useWorkspace()
  const client = useQueryClient()
  const key = queryKeys.team(owner, 'thread', { noteId })
  const thread = useQuery({ queryKey: key, queryFn: ({ signal }) => getNoteThread(noteId, signal) })
  const people = useQuery({ queryKey: queryKeys.team(owner, 'note-people', { propertyId: propertyId ?? '' }), queryFn: ({ signal }) => listActionAssignees(propertyId!, signal), enabled: !!propertyId })
  const [body, setBody] = useState('')
  const [mention, setMention] = useState('')
  const done = () => client.invalidateQueries({ queryKey: key })
  const reply = useMutation({ mutationFn: () => replyToNote(noteId, body.trim(), mention ? [mention] : []), onSuccess: () => { setBody(''); setMention(''); void done() } })
  const resolve = useMutation({ mutationFn: (resolved: boolean) => resolveNote(noteId, resolved), onSuccess: done })
  const data = thread.data?.data
  if (!data) return thread.isError ? <p role="alert">Replies could not be loaded.</p> : <p role="status">Loading…</p>
  return (
    <div className="note-thread">
      {data.isResolved && <p><span className="badge badge--good">Resolved</span> by {data.resolvedByName}</p>}
      <ul className="plain">
        {data.replies.map((r) => <li key={r.createdAtUtc + r.authorName}>{r.body} <span className="muted">{r.authorName}, {formatDate(r.createdAtUtc)}</span></li>)}
      </ul>
      <form className="form-flow" onSubmit={(e) => { e.preventDefault(); if (body.trim()) reply.mutate() }} noValidate>
        <Field label="Reply" maxLength={1000} value={body} onChange={(e) => setBody(e.target.value)} />
        {propertyId && <SelectField label="Mention (optional)" value={mention} emptyLabel="Nobody" options={(people.data?.data ?? []).map((p) => ({ value: p.userId, label: p.displayName }))} onChange={setMention} />}
        <div className="work-actions">
          <Button icon={Send} type="submit" disabled={reply.isPending || !body.trim()}>Send reply</Button>
          <Button icon={data.isResolved ? RotateCcw : CircleCheck} variant="secondary" disabled={resolve.isPending} onClick={() => resolve.mutate(!data.isResolved)}>{data.isResolved ? 'Reopen' : 'Mark resolved'}</Button>
        </div>
      </form>
      {(reply.isError || resolve.isError) && <Banner kind="danger" title="Not saved">{changeProblem(reply.error ?? resolve.error)}</Banner>}
    </div>
  )
}
