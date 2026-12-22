import { useState } from 'react'
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { queryKeys } from '../../api/queryKeys'
import { getNoteThread, resolveNote } from '../../api/teamworkEndpoints'
import { ThreadPanel } from '../../threads/ui/ThreadPanel'
import { Banner } from '../../ui/Banner'
import { Button } from '../../ui/Button'
import { CircleCheck, MessageSquare, RotateCcw } from '../../ui/icons'
import { useWorkspace } from '../../workspace/useWorkspace'
import { changeProblem } from '../logic/problem'

/** The conversation on one note, and whether it is resolved. Opened on demand. */
export function NoteThread({ noteId, author }: { noteId: string; author: string }) {
  const [open, setOpen] = useState(false)
  return (
    <>
      <Button icon={MessageSquare} variant="tertiary" aria-expanded={open} onClick={() => setOpen(!open)}>{open ? 'Hide replies' : `Replies to ${author}`}</Button>
      {open && <Thread noteId={noteId} />}
    </>
  )
}

function Thread({ noteId }: { noteId: string }) {
  const { owner } = useWorkspace()
  const client = useQueryClient()
  const key = queryKeys.team(owner, 'thread', { noteId })
  const thread = useQuery({ queryKey: key, queryFn: ({ signal }) => getNoteThread(noteId, signal) })
  const resolve = useMutation({ mutationFn: (resolved: boolean) => resolveNote(noteId, resolved), onSuccess: () => client.invalidateQueries({ queryKey: key }) })
  const data = thread.data?.data
  return (
    <div className="note-thread">
      {data?.isResolved && <p><span className="badge badge--good">Resolved</span> by {data.resolvedByName}</p>}
      {data && (
        <div className="work-actions">
          <Button icon={data.isResolved ? RotateCcw : CircleCheck} variant="secondary" disabled={resolve.isPending} onClick={() => resolve.mutate(!data.isResolved)}>{data.isResolved ? 'Reopen' : 'Mark resolved'}</Button>
        </div>
      )}
      {resolve.isError && <Banner kind="danger" title="Not saved"><p>{changeProblem(resolve.error)}</p></Banner>}
      <ThreadPanel subjectType="NOTE" subjectId={noteId} title="Replies" />
    </div>
  )
}
