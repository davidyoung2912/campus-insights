import { useState } from 'react'
import { useQuery } from '@tanstack/react-query'
import { acknowledgeException, assignException, getExceptionOwnership, returnException } from '../../../shared/api/endpoints'
import { queryKeys } from '../../../shared/api/queryKeys'
import type { ExceptionOwnership } from '../../../shared/api/types'
import { WhoHandlesButton } from '../../../shared/responsibility/WhoHandles'
import { Banner } from '../../../shared/ui/Banner'
import { Button } from '../../../shared/ui/Button'
import { Card } from '../../../shared/ui/Card'
import { Dialog } from '../../../shared/ui/Dialog'
import { Field, SelectField } from '../../../shared/ui/Field'
import { CheckCheck, RotateCcw, Users } from '../../../shared/ui/icons'
import { useWorkspace } from '../../../shared/workspace/useWorkspace'
import { useAssignees, useWorkMutation } from '../hooks/useWork'
import { ownerHistoryText, reasonOk } from '../logic/ownership'
import { problemText } from '../logic/problemText'

/** Who owns an exception, whether they have seen it, and the moves open to the reader. The server decides which moves are allowed. */
export function ExceptionOwnerCard({ exceptionId, propertyId, closed }: { exceptionId: string; propertyId?: string; closed: boolean }) {
  const { owner } = useWorkspace()
  const query = useQuery({ queryKey: queryKeys.work(owner, 'ownership', { id: exceptionId }), queryFn: ({ signal }) => getExceptionOwnership(exceptionId, signal) })
  const acknowledge = useWorkMutation(() => acknowledgeException(exceptionId))
  const [dialog, setDialog] = useState<'assign' | 'return' | null>(null)
  if (query.isError) return <Card><Banner kind="danger" title="Could not load the owner"><p>{problemText(query.error, 'the owner')}</p></Banner></Card>
  const o = query.data?.data
  if (!o) return null
  return (
    <Card>
      <h3 className="chart__title">Owner</h3>
      <p className="item__meta">
        {o.ownerName ? <strong>{o.ownerName}{o.isMine && ' (you)'}</strong> : <span className="badge badge--watch">No owner</span>}
        <span className="muted">{o.dutyLabel}</span>
        {o.ownerName && (o.acknowledgedAtUtc ? <span>Acknowledged {o.acknowledgedAtUtc.slice(0, 10)}</span> : <span className="badge badge--info">Not yet acknowledged</span>)}
        {o.notMineCount > 0 && <span className="muted">Returned {o.notMineCount} {o.notMineCount === 1 ? 'time' : 'times'}</span>}
      </p>
      <div className="work-actions">
        {!closed && o.isMine && !o.acknowledgedAtUtc && <Button icon={CheckCheck} disabled={acknowledge.isPending} onClick={() => acknowledge.mutate(undefined)}>Acknowledge</Button>}
        {!closed && o.isMine && <Button icon={RotateCcw} variant="secondary" onClick={() => setDialog('return')}>Not mine</Button>}
        {!closed && o.canAssign && <Button icon={Users} variant="secondary" onClick={() => setDialog('assign')}>{o.ownerName ? 'Reassign' : 'Assign'}</Button>}
        {propertyId && <WhoHandlesButton propertyId={propertyId} dutyCode={o.dutyCode} askRoute={`/work/exceptions/${exceptionId}`} />}
      </div>
      {acknowledge.isError && <Banner kind="danger" title="Not acknowledged"><p>{problemText(acknowledge.error, 'the acknowledgement')}</p></Banner>}
      {o.history.length > 1 && (
        <details>
          <summary>How it got here</summary>
          <ul>{o.history.map((h, i) => <li key={i}>{ownerHistoryText(h)}</li>)}</ul>
        </details>
      )}
      {dialog === 'assign' && propertyId && <AssignDialog ownership={o} propertyId={propertyId} onClose={() => setDialog(null)} />}
      {dialog === 'return' && <ReturnDialog exceptionId={exceptionId} onClose={() => setDialog(null)} />}
    </Card>
  )
}

function AssignDialog({ ownership, propertyId, onClose }: { ownership: ExceptionOwnership; propertyId: string; onClose: () => void }) {
  const people = useAssignees(propertyId)
  const [userId, setUserId] = useState('')
  const [reason, setReason] = useState('')
  const assign = useWorkMutation(() => assignException(ownership.exceptionId, userId, reason.trim() || undefined))
  const needsReason = Boolean(ownership.ownerUserId) && ownership.ownerUserId !== userId
  const ready = userId !== '' && (!needsReason || reasonOk(reason))
  return (
    <Dialog title="Assign the exception" subtext="The new owner is told that action is needed" icon={Users} onClose={onClose}>
      <form className="form-flow" onSubmit={(e) => { e.preventDefault(); if (ready) assign.mutate(undefined, { onSuccess: onClose }) }}>
        <SelectField label="To" value={userId} emptyLabel="Choose…" options={(people.data?.data ?? []).map((p) => ({ value: p.userId, label: p.displayName }))} onChange={setUserId} />
        {needsReason && <Field label="Reason" hint="At least 5 characters. No resident names." maxLength={300} value={reason} onChange={(e) => setReason(e.target.value)} />}
        <Button icon={Users} type="submit" disabled={!ready || assign.isPending}>Assign</Button>
      </form>
      {assign.isError && <Banner kind="danger" title="Not assigned"><p>{problemText(assign.error, 'the assignment')}</p></Banner>}
    </Dialog>
  )
}

function ReturnDialog({ exceptionId, onClose }: { exceptionId: string; onClose: () => void }) {
  const [reason, setReason] = useState('')
  const send = useWorkMutation(() => returnException(exceptionId, reason.trim()))
  return (
    <Dialog title="Not mine" subtext="It goes to the next person in line" icon={RotateCcw} onClose={onClose}>
      <form className="form-flow" onSubmit={(e) => { e.preventDefault(); if (reasonOk(reason)) send.mutate(undefined, { onSuccess: onClose }) }}>
        <Field label="Why" hint="At least 5 characters. No resident names." maxLength={300} value={reason} onChange={(e) => setReason(e.target.value)} />
        <Button icon={RotateCcw} type="submit" disabled={!reasonOk(reason) || send.isPending}>Return it</Button>
      </form>
      {send.isError && <Banner kind="danger" title="Not returned"><p>{problemText(send.error, 'the return')}</p></Banner>}
    </Dialog>
  )
}
