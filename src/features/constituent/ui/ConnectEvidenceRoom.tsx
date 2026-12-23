import { useState } from 'react'
import { Picture } from '../../../shared/visual/ui/Picture'
import { useHelpAboutPictures } from '../../../shared/visual/ui/useHelpAboutPictures'
import { commentRowId, roomEvidenceRowId, roomPackageRowId, roomTimelinePicture } from '../domain/connectPictures'
import type { ConnectRoomPackageData } from '../../../shared/api/types'
import { COMMENT_MAX, noteProblem } from '../../../shared/connect/connectRoom'
import { Banner } from '../../../shared/ui/Banner'
import { Button } from '../../../shared/ui/Button'
import { Field } from '../../../shared/ui/Field'
import { MessageSquare } from '../../../shared/ui/icons'
import { Skeleton } from '../../../shared/ui/Skeleton'
import { formatDay } from '../domain/familyTasks'
import { useAddConnectComment, useConnectRoom } from '../hooks/useConnectRoom'

function CommentForm({ agreementId, relationshipId, pkg }: { agreementId: string; relationshipId: string | undefined; pkg: ConnectRoomPackageData }) {
  const add = useAddConnectComment(agreementId, relationshipId)
  const [note, setNote] = useState('')
  const [shown, setShown] = useState(false)
  const problem = shown ? noteProblem(note) : null
  if (!pkg.canComment) return pkg.commentBlockedReason ? <p className="muted" role="status">{pkg.commentBlockedReason}</p> : null
  return (
    <form
      className="form-flow"
      noValidate
      onSubmit={(e) => {
        e.preventDefault()
        setShown(true)
        if (noteProblem(note)) return
        add.mutate({ packageId: pkg.id, note: note.trim() }, { onSuccess: () => { setNote(''); setShown(false) } })
      }}
    >
      <Field label={`Comment on ${pkg.title}`} hint="A short note. Leave out names, addresses and links." maxLength={COMMENT_MAX} value={note} error={problem ?? undefined} onChange={(e) => setNote(e.target.value)} />
      <Button icon={MessageSquare} type="submit" disabled={add.isPending}>Add comment on {pkg.title}</Button>
      {add.isError && <Banner kind="danger" title="The comment was not added">{add.error instanceof Error ? add.error.message : 'Try again.'}</Banner>}
    </form>
  )
}

/** The evidence room (CON6): approved packages with comments and Campus replies, and the evidence Campus accepted. Opening it is recorded by role and time. */
export function EvidenceRoom({ agreementId, relationshipId }: { agreementId: string; relationshipId: string | undefined }) {
  const q = useConnectRoom(agreementId, relationshipId, true)
  const ask = useHelpAboutPictures()
  if (q.isPending) return <Skeleton height="5rem" />
  if (!q.data) return <p className="muted" role="status">The evidence room could not load. Nothing was changed.</p>
  const d = q.data.data
  return (
    <section aria-label={`Evidence room for ${d.agreementCode}`}>
      <h4>Evidence room</h4>
      <Picture id={`connect-room-${agreementId}`} data={roomTimelinePicture(d)} points={[]} onAsk={ask} />
      {d.packagesShown && (
        <>
          <h5>Approved packages</h5>
          {d.packages.length === 0 && <p>No approved package yet.</p>}
          {d.packages.map((p) => (
            <article key={p.id} aria-label={p.title} id={roomPackageRowId(p.id)}>
              <h5>{p.title}</h5>
              <p className="muted">As of {formatDay(p.asOfDate)}{p.approvedOn ? `, approved ${formatDay(p.approvedOn)}` : ''}.</p>
              {p.comments.length > 0 && (
                <ul className="plain">
                  {p.comments.map((c) => (
                    <li key={c.id} id={commentRowId(c.id)}><strong>{c.sideLabel}</strong> on {formatDay(c.on)}: {c.note}</li>
                  ))}
                </ul>
              )}
              {p.replyNote && <p className="muted" role="status">{p.replyNote}</p>}
              <CommentForm agreementId={agreementId} relationshipId={relationshipId} pkg={p} />
            </article>
          ))}
        </>
      )}
      <h5>Accepted evidence</h5>
      {d.evidence.length === 0 ? <p>No evidence has been accepted yet.</p> : (
        <ul className="plain">
          {d.evidence.map((e) => (
            <li key={`${e.obligationCode}-${e.referenceCode}`} id={roomEvidenceRowId(e.obligationCode, e.referenceCode)}>{e.title} ({e.referenceCode}) for {e.obligationName}, accepted {formatDay(e.reviewedOn)}.</li>
          ))}
        </ul>
      )}
      <p className="muted">{d.note}</p>
    </section>
  )
}
