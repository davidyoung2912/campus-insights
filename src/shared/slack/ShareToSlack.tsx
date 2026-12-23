import { useState } from 'react'
import { useQuery, useQueryClient, useMutation } from '@tanstack/react-query'
import { queryKeys } from '../api/queryKeys'
import { newId } from '../data/newId'
import { getSlackReferences, getSlackTargets, previewSlackShare, shareToSlack } from '../api/slackEndpoints'
import { Button } from '../ui/Button'
import { Card } from '../ui/Card'
import { Dialog } from '../ui/Dialog'
import { SelectField } from '../ui/Field'
import { Eye, Send, Share2 } from '../ui/icons'
import { formatDate } from '../widgets/logic/format'
import { useWorkspace } from '../workspace/useWorkspace'
import { cardView } from './card'

/** The server's limit on the note (untuned). */
const MAX_NOTE = 200

const STATUS: Readonly<Record<string, string>> = { SENT: 'Posted', PENDING: 'Waiting to post', FAILED: 'Not posted', UNCONFIRMED: 'No answer from Slack' }

type SubjectType = 'EXCEPTION' | 'FINDING' | 'ACTION' | 'CASE' | 'ANALYSIS'

/** Where a record has appeared in Slack, and Share to Slack for it (SLK-050, 051). Draws nothing where Slack is off or the account is not staff. */
export function ShareToSlack({ subjectType, subjectId }: { subjectType: SubjectType; subjectId: string }) {
  const { owner } = useWorkspace()
  const [open, setOpen] = useState(false)
  const refs = useQuery({
    queryKey: queryKeys.work(owner, 'slack', 'references', subjectType, subjectId),
    queryFn: ({ signal }) => getSlackReferences(subjectType, subjectId, signal),
    retry: false,
  })
  const messages = refs.data?.data.messages
  if (!messages) return null
  return (
    <Card>
      <h2 className="chart__title">In Slack</h2>
      {messages.length === 0 ? <p className="muted">Not posted to any channel you can see.</p> : (
        <ul>
          {messages.map((m, i) => (
            <li key={i}>
              #{m.channel}: {m.shared ? `shared by ${m.sharedBy ?? 'a colleague'}` : 'posted by Campus One'}, {formatDate(m.at)}. {STATUS[m.status] ?? m.status}.
            </li>
          ))}
        </ul>
      )}
      <p className="muted">{refs.data?.data.notice}</p>
      <div className="work-actions">
        <Button icon={Share2} variant="secondary" onClick={() => setOpen(true)}>Share to Slack</Button>
      </div>
      {open && <ShareDialog subjectType={subjectType} subjectId={subjectId} onClose={() => setOpen(false)} />}
    </Card>
  )
}

function ShareDialog({ subjectType, subjectId, onClose }: { subjectType: SubjectType; subjectId: string; onClose: () => void }) {
  const { owner } = useWorkspace()
  const qc = useQueryClient()
  const targets = useQuery({ queryKey: queryKeys.work(owner, 'slack', 'targets', subjectType, subjectId), queryFn: ({ signal }) => getSlackTargets(subjectType, subjectId, signal) })
  const channels = targets.data?.data.channels ?? []
  const [chosen, setChosen] = useState('')
  const [note, setNote] = useState('')
  // One id for this dialog, so a second press sends nothing twice.
  const [requestId] = useState(newId)
  const request = () => ({ subjectType, subjectId, channelId: chosen, note: note.trim() || null, requestId })
  const preview = useMutation({ mutationFn: () => previewSlackShare(request()) })
  const send = useMutation({
    mutationFn: () => shareToSlack(request()),
    onSuccess: () => { void qc.invalidateQueries({ queryKey: queryKeys.work(owner, 'slack') }); onClose() },
  })
  const card = preview.data ? cardView(preview.data.data.blocksJson) : null
  return (
    <Dialog title="Share to Slack" subtext="Simulated: nothing is sent to Slack." icon={Share2} onClose={onClose}>
      {targets.isSuccess && channels.length === 0 && <p>No channel you can see takes this record.</p>}
      <SelectField label="Channel" value={chosen} emptyLabel="Choose a channel" options={channels.map((c) => ({ value: c.channelId, label: `#${c.name}` }))}
        onChange={(v) => { setChosen(v); preview.reset() }} />
      <div className="field">
        <div className="field__top"><label htmlFor="slack-note">Your note (optional)</label></div>
        <textarea id="slack-note" className="field__input" rows={3} maxLength={MAX_NOTE} value={note} onChange={(e) => { setNote(e.target.value); preview.reset() }} />
        <p className="muted">No resident names, contacts or amounts.</p>
      </div>
      {card && (
        <Card>
          <p className="item__title">{card.header}</p>
          {card.lines.map((l) => <p key={l.label + l.value}>{l.label && <strong>{l.label}: </strong>}{l.value}</p>)}
          {card.notes.map((n) => <p className="muted" key={n}>{n}</p>)}
        </Card>
      )}
      <div className="work-actions">
        {card
          ? <Button icon={Send} variant="primary" disabled={send.isPending} onClick={() => send.mutate()}>Send</Button>
          : <Button icon={Eye} variant="primary" disabled={!chosen || preview.isPending} onClick={() => preview.mutate()}>Preview</Button>}
      </div>
      {(preview.isError || send.isError || targets.isError) && <p role="alert">That did not work. Nothing was shared.</p>}
    </Dialog>
  )
}
