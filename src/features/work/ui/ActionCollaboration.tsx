import { useState } from 'react'
import { useQuery } from '@tanstack/react-query'
import { addChecklistItem, addParticipant, escalateAction, getCollaboration, mentionOnAction, removeParticipant, setActionKind, setChecklistItem } from '../../../shared/api/expansionEndpoints'
import { queryKeys } from '../../../shared/api/queryKeys'
import { saveProblem } from '../../../shared/property/saveProblem'
import { Banner } from '../../../shared/ui/Banner'
import { Button } from '../../../shared/ui/Button'
import { Card } from '../../../shared/ui/Card'
import { Field, SelectField } from '../../../shared/ui/Field'
import { ArrowUp, ListPlus, MessageSquare, Trash2, UserPlus } from '../../../shared/ui/icons'
import { useWorkspace } from '../../../shared/workspace/useWorkspace'
import { useAssignees, useWorkMutation } from '../hooks/useWork'
import { ACTION_KINDS, activityLine, ESCALATION_REASONS } from '../logic/collaborationModel'

/** Working an action together: its kind, steps, helpers and watchers, a nudge to someone, escalation and what has happened. */
export function ActionCollaboration({ actionId, propertyId, closed }: { actionId: string; propertyId: string | undefined; closed: boolean }) {
  const { owner } = useWorkspace()
  const query = useQuery({ queryKey: queryKeys.work(owner, 'action-collaboration', { id: actionId }), queryFn: ({ signal }) => getCollaboration(actionId, signal) })
  const save = useWorkMutation((write: () => Promise<unknown>) => write())
  const people = useAssignees(propertyId ?? '')
  const [step, setStep] = useState('')
  const [person, setPerson] = useState('')
  const [role, setRole] = useState('HELPER')
  const [reason, setReason] = useState('')
  const [sent, setSent] = useState('')
  if (query.isPending) return null
  if (query.isError) return <Banner kind="warning" title="Steps and people could not be loaded"><p>{saveProblem(query.error)}</p></Banner>
  const d = query.data.data
  const options = (people.data?.data ?? []).map((p) => ({ value: p.userId, label: p.displayName }))
  const done = d.checklist.filter((c) => c.isDone).length
  const run = (write: () => Promise<unknown>, said = '') => { setSent(''); save.mutate(write, { onSuccess: () => setSent(said) }) }
  return (
    <>
      {save.isError && <Banner kind="danger" title="That was not saved"><p>{saveProblem(save.error)}</p></Banner>}
      <p role="status" className="muted">{sent}</p>
      <Card>
        <h2>Steps {d.checklist.length > 0 && <span className="muted">{done} of {d.checklist.length}</span>}</h2>
        <ul className="notes">
          {d.checklist.map((c) => (
            <li key={c.itemId}>
              <label className="check"><input type="checkbox" checked={c.isDone} disabled={closed || save.isPending} onChange={(e) => run(() => setChecklistItem(actionId, c.itemId, e.target.checked))} /> {c.text}{c.doneByName ? <span className="muted"> · {c.doneByName}</span> : null}</label>
            </li>
          ))}
        </ul>
        {!closed && (
          <form className="form-flow" onSubmit={(e) => { e.preventDefault(); const t = step.trim(); if (t) { run(() => addChecklistItem(actionId, t)); setStep('') } }}>
            <Field label="New step" maxLength={200} value={step} onChange={(e) => setStep(e.target.value)} />
            <Button icon={ListPlus} variant="secondary" type="submit" disabled={save.isPending || !step.trim()}>Add step</Button>
          </form>
        )}
        <SelectField label="Kind of work" value={d.kindCode} options={ACTION_KINDS} disabled={closed || save.isPending} onChange={(v) => run(() => setActionKind(actionId, v))} />
      </Card>
      <Card>
        <h2>People</h2>
        {d.participants.length === 0 && <p className="muted">No helpers or watchers yet.</p>}
        <ul className="notes">
          {d.participants.map((p) => (
            <li key={p.userId} className="item">
              <p>{p.displayName} <span className="badge badge--neutral">{p.roleCode === 'HELPER' ? 'Helper' : 'Watcher'}</span></p>
              <div className="work-actions"><Button icon={Trash2} variant="tertiary" disabled={save.isPending} onClick={() => run(() => removeParticipant(actionId, p.userId))}>Remove</Button></div>
            </li>
          ))}
        </ul>
        {propertyId && (
          <div className="form-flow">
            <SelectField label="Colleague" value={person} emptyLabel="Choose…" options={options} onChange={setPerson} />
            <SelectField label="As" value={role} options={[{ value: 'HELPER', label: 'Helper' }, { value: 'WATCHER', label: 'Watcher' }]} onChange={setRole} />
            <div className="work-actions">
              <Button icon={UserPlus} variant="secondary" disabled={!person || save.isPending} onClick={() => run(() => addParticipant(actionId, person, role), 'Added.')}>Add them</Button>
              <Button icon={MessageSquare} variant="secondary" disabled={!person || save.isPending} onClick={() => run(() => mentionOnAction(actionId, [person]), 'They have been asked to look.')}>Ask them to look</Button>
            </div>
          </div>
        )}
        {!closed && (
          <div className="form-flow">
            <SelectField label="Escalate because" value={reason} emptyLabel="Choose a reason…" options={ESCALATION_REASONS} onChange={setReason} />
            <Button icon={ArrowUp} variant="secondary" disabled={!reason || save.isPending} onClick={() => run(() => escalateAction(actionId, reason), 'Escalated.')}>Escalate</Button>
          </div>
        )}
      </Card>
      {d.activity.length > 0 && (
        <Card>
          <h2>History</h2>
          <ul className="notes">{d.activity.map((a, i) => <li key={i} className="item"><p>{activityLine(a)}</p><p className="item__meta">{a.atUtc.slice(0, 10)}</p></li>)}</ul>
        </Card>
      )}
    </>
  )
}
