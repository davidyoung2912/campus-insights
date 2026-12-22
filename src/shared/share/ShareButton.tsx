import { useState } from 'react'
import { useLocation } from 'react-router'
import { useMutation, useQuery } from '@tanstack/react-query'
import { listShareRecipients, sharePage } from '../api/expansionEndpoints'
import { queryKeys } from '../api/queryKeys'
import { saveProblem } from '../property/saveProblem'
import { Banner } from '../ui/Banner'
import { Button } from '../ui/Button'
import { Dialog } from '../ui/Dialog'
import { Field, SelectField } from '../ui/Field'
import { Send, Share2 } from '../ui/icons'
import { useWorkspace } from '../workspace/useWorkspace'
import { isShareRoute, shareLink } from './shareRoutes'

/** Send this page to a colleague. It sends the page's address and a note, never data: they see it with their own access. */
export function ShareButton() {
  const { pathname } = useLocation()
  const [open, setOpen] = useState(false)
  if (!isShareRoute(pathname)) return null
  return (
    <>
      <Button icon={Send} variant="secondary" onClick={() => setOpen(true)}>Send to a colleague</Button>
      {open && <ShareDialog route={pathname} onClose={() => setOpen(false)} />}
    </>
  )
}

export function ShareDialog({ route, to = '', onClose }: { route: string; to?: string; onClose: () => void }) {
  const { owner, selection } = useWorkspace()
  const link = shareLink(route, selection)
  const people = useQuery({ queryKey: queryKeys.work(owner, 'share-recipients', { route: link }), queryFn: ({ signal }) => listShareRecipients(link, signal) })
  const [userId, setUserId] = useState(to)
  const [note, setNote] = useState('')
  const send = useMutation({ mutationFn: () => sharePage({ userId, route: link, note: note.trim() || undefined }) })
  const chosen = people.data?.data.find((p) => p.userId === userId)
  return (
    <Dialog title="Send to a colleague" subtext="They get an alert with a link, and see the page with their own access" icon={Send} onClose={onClose}>
      {send.isSuccess ? <Banner kind="success" title="Sent" /> : (
        <form className="form-flow" onSubmit={(e) => { e.preventDefault(); if (userId) send.mutate() }}>
          <SelectField label="To" value={userId} emptyLabel="Choose…" options={(people.data?.data ?? []).map((p) => ({ value: p.userId, label: p.canSee ? p.displayName : `${p.displayName} (cannot see this)` }))} onChange={setUserId} />
          {chosen && !chosen.canSee && <Banner kind="warning" title={`${chosen.displayName} cannot see this`}><p>You can still send it. They will see only what their own access allows.</p></Banner>}
          <Field label="Note (optional)" maxLength={200} value={note} onChange={(e) => setNote(e.target.value)} />
          <Button icon={Send} type="submit" disabled={!userId || send.isPending}>Send</Button>
        </form>
      )}
      {typeof navigator.share === 'function' && (
        // The device's own share sheet gets the page address only. Whoever opens it has to sign in and sees their own access.
        <div className="work-actions"><Button icon={Share2} variant="secondary" onClick={() => void navigator.share({ url: new URL(link, window.location.origin).href }).catch(() => undefined)}>Share the link from this device</Button></div>
      )}
      {(people.isError || send.isError) && <Banner kind="danger" title="Not sent"><p>{saveProblem(people.error ?? send.error)}</p></Banner>}
    </Dialog>
  )
}
