import { useState } from 'react'
import { isApiError } from '../../../shared/api/errors'
import type { CrewFieldData } from '../../../shared/api/types'
import { Banner } from '../../../shared/ui/Banner'
import { Button } from '../../../shared/ui/Button'
import { Dialog } from '../../../shared/ui/Dialog'
import { Field, SelectField } from '../../../shared/ui/Field'
import { Check, CircleCheck, ClipboardCheck, MapPin, Paperclip, Plus, Send, Trash2, TriangleAlert, Wrench, X } from '../../../shared/ui/icons'
import { Skeleton } from '../../../shared/ui/Skeleton'
import { Picture } from '../../../shared/visual/ui/Picture'
import { evidenceTilesPicture, fieldRingPicture, fieldStepsPicture } from '../domain/crewMorePictures'
import { checklistText, evidenceText, fieldTone, lineSchema, lineServerErrors } from '../domain/crewField'
import { placeText } from '../domain/crewJobs'
import { formatDay } from '../domain/familyTasks'
import { useCrewField, useCrewFieldActions } from '../hooks/useCrewJobs'
import { CrewCondition } from './CrewCondition'

const messageOf = (e: unknown) => (isApiError(e) ? e.message : 'That did not work and nothing was changed. Try again.')

function AddLine({ d, busy, onAdd, serverError }: { d: CrewFieldData; busy: boolean; onAdd: (line: { kind: string; itemCode: string | null; quantity: number }, done: () => void) => void; serverError: unknown }) {
  const [kind, setKind] = useState<'MATERIAL' | 'LABOUR'>('LABOUR')
  const [item, setItem] = useState('')
  const [qty, setQty] = useState('')
  const [errors, setErrors] = useState<Record<string, string>>({})
  const fromServer = serverError && isApiError(serverError) ? lineServerErrors(serverError.fieldErrors) : {}
  const shown = { ...fromServer, ...errors }
  const submit = () => {
    const r = lineSchema.safeParse({ kind, itemCode: item, quantity: qty })
    if (!r.success) {
      const next: Record<string, string> = {}
      for (const i of r.error.issues) next[String(i.path[0])] ??= i.message
      setErrors(next)
      return
    }
    setErrors({})
    onAdd({ kind, itemCode: kind === 'MATERIAL' ? item : null, quantity: Number(qty) }, () => { setQty(''); setItem('') })
  }
  return (
    <div className="crew-field__add">
      <SelectField label="Add" value={kind} options={[{ value: 'LABOUR', label: 'Labour time' }, { value: 'MATERIAL', label: 'Material' }]} onChange={(v) => { setKind(v === 'MATERIAL' ? 'MATERIAL' : 'LABOUR'); setErrors({}) }} />
      {kind === 'MATERIAL' && (
        <SelectField label="Material" value={item} emptyLabel="Choose a material" options={d.materials.map((m) => ({ value: m.code, label: m.title }))} onChange={setItem} />
      )}
      {shown.itemCode && <p role="alert" className="field__error">{shown.itemCode}</p>}
      <Field label={kind === 'LABOUR' ? 'Hours (quarter hours)' : 'Quantity'} inputMode="decimal" autoComplete="off" value={qty} onChange={(e) => setQty(e.target.value)} error={shown.quantity} />
      {serverError && !isApiError(serverError) ? <p role="alert" className="field__error">{messageOf(serverError)}</p> : null}
      <Button icon={Plus} variant="secondary" disabled={busy || d.lines.length >= d.maxLines} onClick={submit}>Add line</Button>
    </div>
  )
}

function FieldBody({ d, relationshipId, onClose }: { d: CrewFieldData; relationshipId: string | undefined; onClose: () => void }) {
  const a = useCrewFieldActions(d.jobId, relationshipId)
  const [reason, setReason] = useState('')
  const busy = Object.values(a).some((m) => m.isPending)
  const failed = [a.arrive, a.check, a.removeLine, a.evidence, a.block, a.complete].find((m) => m.isError)
  return (
    <>
      <p>
        <span className={`family-badge family-badge--${fieldTone(d.state)}`}>{d.stateLabel}</span>
        {d.arrivedAtUtc && <span className="muted"> Arrived {formatDay(d.arrivedAtUtc.slice(0, 10))}.</span>}
      </p>
      {d.reviewNote && <p>{d.reviewNote}</p>}
      <p>{d.categoryTitle}: {d.summary}</p>
      <Picture id="crew-field-steps" data={fieldStepsPicture(d)} points={[]} />
      {failed && <Banner kind="warning" title="That did not work"><p>{messageOf(failed.error)}</p></Banner>}
      {d.state === 'BLOCKED' && d.exceptionTitle && <Banner kind="warning" title="This job is blocked"><p>{d.exceptionTitle}. Record your arrival again when it is clear.</p></Banner>}
      {d.state === 'COMPLETED' && <Banner kind="info" title="Sent for review"><p>The property team reviews the work. Nothing below can be changed now.</p></Banner>}

      {(d.state === 'NOT_STARTED' || d.state === 'BLOCKED') && (
        <p className="row">
          <Button icon={MapPin} disabled={busy || !d.canArrive} onClick={() => a.arrive.mutate()}>{d.state === 'BLOCKED' ? 'Arrive again' : 'I have arrived'}</Button>
          {d.arriveBlock && <span className="muted" role="note">{d.arriveBlock}</span>}
        </p>
      )}

      <h3>Checklist <span className="muted">{checklistText(d.checklist)}</span></h3>
      <Picture id="crew-field-ring" data={fieldRingPicture(d)} points={[]} />
      <ul className="family-tasks">
        {d.checklist.map((c) => (
          <li key={c.code} className="family-task">
            <div><strong>{c.title}</strong></div>
            <div className="family-task__when">
              <span className={`family-badge family-badge--${c.done ? 'good' : 'neutral'}`}>{c.done ? 'Done' : 'Not done'}</span>
              {d.canEdit && <Button icon={c.done ? X : Check} variant="secondary" disabled={busy} onClick={() => a.check.mutate({ itemCode: c.code, done: !c.done })}>{c.done ? 'Undo' : 'Mark done'}</Button>}
            </div>
          </li>
        ))}
      </ul>

      <h3>Materials and labour</h3>
      {d.lines.length === 0 ? <p className="muted">Nothing added yet. Labour time is needed before you hand the job over.</p> : (
        <ul className="family-tasks">
          {d.lines.map((l) => (
            <li key={l.id} className="family-task">
              <div><strong>{l.title}</strong> <span className="muted">{l.quantityLabel}</span></div>
              {d.canEdit && <div className="family-task__when"><Button icon={Trash2} variant="secondary" disabled={busy} onClick={() => a.removeLine.mutate(l.id)}>Remove</Button></div>}
            </li>
          ))}
        </ul>
      )}
      {d.canEdit && <AddLine d={d} busy={busy} serverError={a.addLine.error} onAdd={(line, done) => a.addLine.mutate(line, { onSuccess: done })} />}

      <h3>Pictures <span className="muted">{evidenceText(d.evidence)}</span></h3>
      <p className="muted">A sample picker in this demonstration: choosing one records that you took it, and nothing is uploaded.</p>
      <Picture id="crew-field-evidence" data={evidenceTilesPicture(d)} points={[]} />
      <ul className="family-tasks">
        {d.evidence.map((e) => (
          <li key={e.code} className="family-task">
            <div><strong>{e.title}</strong></div>
            <div className="family-task__when">
              <span className={`family-badge family-badge--${e.added ? 'good' : 'neutral'}`}>{e.added ? 'Added' : 'Not added'}</span>
              {d.canEdit && !e.added && <Button icon={Paperclip} variant="secondary" disabled={busy} onClick={() => a.evidence.mutate(e.code)}>Add</Button>}
            </div>
          </li>
        ))}
      </ul>

      {d.canEdit && (
        <>
          <h3>Cannot go ahead?</h3>
          <SelectField label="Why" value={reason} emptyLabel="Choose a reason" options={d.exceptionReasons.map((r) => ({ value: r.code, label: r.title }))} onChange={setReason} />
          <p className="row"><Button icon={TriangleAlert} variant="secondary" disabled={busy || !reason} onClick={() => a.block.mutate(reason, { onSuccess: () => setReason('') })}>Block the job</Button></p>
        </>
      )}

      {d.state === 'ARRIVED' && (
        <>
          <h3>Hand the job over</h3>
          {d.completeMissing.length > 0 && <ul aria-label="Still to do" className="crew-field__missing">{d.completeMissing.map((m) => <li key={m}>{m}</li>)}</ul>}
          <p className="row">
            <Button icon={Send} disabled={busy || !d.canComplete} onClick={() => a.complete.mutate()}>{a.complete.isPending ? 'Sending…' : 'Send for review'}</Button>
          </p>
        </>
      )}
      <CrewCondition jobId={d.jobId} relationshipId={relationshipId} />
      {d.editBlock && d.state !== 'COMPLETED' && d.state !== 'BLOCKED' && d.state !== 'NOT_STARTED' && <p className="muted" role="note">{d.editBlock}</p>}
      <p className="muted">{d.note}</p>
      <p className="row"><Button icon={X} variant="secondary" onClick={onClose}>Close</Button></p>
    </>
  )
}

/** Campus Crew, field execution (CRW3): one accepted job's visit, checklist, lines, sample pictures, exceptions and hand-over. Every rule is the server's; this draws what it says. */
export function CrewFieldDialog({ job, relationshipId, onClose }: { job: { id: string; propertyName: string; unitCode?: string | null }; relationshipId: string | undefined; onClose: () => void }) {
  const query = useCrewField(job.id, relationshipId)
  return (
    <Dialog title="Work on site" subtext={placeText(job)} icon={Wrench} onClose={onClose}>
      {query.data ? <FieldBody d={query.data.data} relationshipId={relationshipId} onClose={onClose} /> : query.isPending ? <Skeleton height="10rem" /> : (
        <>
          <Banner kind="warning" title="The job could not load"><p>{isApiError(query.error) ? query.error.message : 'The server could not be reached. Nothing was changed.'}</p></Banner>
          <p className="row"><Button icon={ClipboardCheck} variant="secondary" onClick={() => void query.refetch()}>Try again</Button><Button icon={CircleCheck} variant="secondary" onClick={onClose}>Close</Button></p>
        </>
      )}
    </Dialog>
  )
}
