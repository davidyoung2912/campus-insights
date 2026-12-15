import { useState } from 'react'
import type { ConnectStaffObligationAgreementData } from '../../../shared/api/types'
import { Banner } from '../../../shared/ui/Banner'
import { Button } from '../../../shared/ui/Button'
import { Card } from '../../../shared/ui/Card'
import { Field, SelectField } from '../../../shared/ui/Field'
import { Check, FilePlus, X } from '../../../shared/ui/icons'
import { formatDate } from '../../../shared/widgets/logic/format'
import { RECORD_KINDS, RECORD_OWNERS, RETURN_REASONS, TITLE_MAX, NOTE_MAX, countsText, noteProblem, timingTone, titleProblem } from '../../../shared/connect/connectObligations'
import { useAcceptConnectEvidence, useCompleteConnectRecord, useCreateConnectRecord, useReturnConnectEvidence, useStaffConnectObligations } from '../hooks/useConnectObligations'
import { changeProblem } from '../logic/problem'

function WaitingEvidence({ id, title, referenceCode }: { id: string; title: string; referenceCode: string }) {
  const accept = useAcceptConnectEvidence()
  const back = useReturnConnectEvidence()
  const [reason, setReason] = useState('')
  return (
    <li>
      {title} ({referenceCode}), waiting for review.
      <Button icon={Check} variant="secondary" disabled={accept.isPending || back.isPending} onClick={() => accept.mutate(id)}>Accept {referenceCode}</Button>
      <SelectField label={`Why send ${referenceCode} back`} value={reason} emptyLabel="Choose a reason" options={RETURN_REASONS.map((r) => ({ value: r.value, label: r.label }))} onChange={setReason} />
      <Button icon={X} variant="tertiary" disabled={!reason || accept.isPending || back.isPending} onClick={() => back.mutate({ id, reason })}>Send {referenceCode} back</Button>
      {(accept.isError || back.isError) && <Banner kind="danger" title="That was not saved">{changeProblem(accept.error ?? back.error)}</Banner>}
    </li>
  )
}

function RecordForm({ agreementId }: { agreementId: string }) {
  const create = useCreateConnectRecord()
  const [kind, setKind] = useState('MINUTES')
  const [owner, setOwner] = useState('CAMPUS')
  const [title, setTitle] = useState('')
  const [due, setDue] = useState('')
  const [note, setNote] = useState('')
  const [shown, setShown] = useState(false)
  const titleError = shown ? titleProblem(title) : null
  const noteError = shown ? noteProblem(note) : null
  return (
    <form
      className="form-flow"
      aria-label="Add a record"
      noValidate
      onSubmit={(e) => {
        e.preventDefault()
        setShown(true)
        if (titleProblem(title) || noteProblem(note)) return
        create.mutate(
          { agreementId, kind: kind as 'MINUTES', ownerSide: owner as 'CAMPUS', title: title.trim(), dueDate: due || null, note: note.trim() || null },
          { onSuccess: () => { setTitle(''); setDue(''); setNote(''); setShown(false) } },
        )
      }}
    >
      <SelectField label="Kind" value={kind} options={RECORD_KINDS.map((k) => ({ value: k.value, label: k.label }))} onChange={setKind} />
      <SelectField label="Owner" value={owner} options={RECORD_OWNERS.map((k) => ({ value: k.value, label: k.label }))} onChange={setOwner} />
      <Field label="Title" maxLength={TITLE_MAX} value={title} onChange={(e) => setTitle(e.target.value)} {...(titleError ? { error: titleError } : {})} />
      <Field label="Due date (optional)" type="date" value={due} onChange={(e) => setDue(e.target.value)} />
      <Field label="Note for the partner (optional)" hint="No email addresses or links." maxLength={NOTE_MAX} value={note} onChange={(e) => setNote(e.target.value)} {...(noteError ? { error: noteError } : {})} />
      <Button icon={FilePlus} type="submit" disabled={create.isPending}>Add the record</Button>
      {create.isError && <Banner kind="danger" title="The record was not added">{changeProblem(create.error)}</Banner>}
    </form>
  )
}

function DoneButton({ id, title }: { id: string; title: string }) {
  const done = useCompleteConnectRecord()
  return <Button icon={Check} variant="secondary" disabled={done.isPending} onClick={() => done.mutate(id)}>Mark {title} done</Button>
}

function AgreementRegister({ a }: { a: ConnectStaffObligationAgreementData }) {
  const r = a.register
  return (
    <Card labelledBy={`co-${a.agreementId}`}>
      <h3 id={`co-${a.agreementId}`}>{a.agreementCode}: {a.propertyName}</h3>
      <p className="muted">{a.organizationName}. Access: {a.stateLabel}.</p>
      <p role="status">{countsText(r.counts)}</p>
      <ul className="plain">
        {r.obligations.map((o) => (
          <li key={o.code}>
            <strong>{o.name}</strong> <span className={`badge badge--${timingTone(o.timing)}`}>{o.timingLabel}</span>
            <span className="muted"> Due {formatDate(o.dueDate)}.</span>
            <ul className="plain">
              {o.submissions.map((s) =>
                s.status === 'SUBMITTED' ? (
                  <WaitingEvidence key={s.id} id={s.id} title={s.title} referenceCode={s.referenceCode} />
                ) : (
                  <li key={s.id}>{s.title} ({s.referenceCode}): {s.statusLabel}{s.returnReason ? `. ${s.returnReason}` : ''}.</li>
                ),
              )}
            </ul>
          </li>
        ))}
      </ul>
      {r.records.length > 0 && (
        <ul className="plain">
          {r.records.map((k) => (
            <li key={k.id}>
              {k.title} ({k.kindTitle}, owner {k.ownerTitle}): {k.status === 'DONE' ? 'Done' : k.timingLabel}.
              {k.status === 'OPEN' && <DoneButton id={k.id} title={k.title} />}
            </li>
          ))}
        </ul>
      )}
      {a.canRecord ? <RecordForm agreementId={a.agreementId} /> : <p role="status">{a.reason ?? 'A record cannot be added for this agreement now.'}</p>}
    </Card>
  )
}

/** Campus Connect obligations for partner agreements: evidence partners submitted (accept it or send it back with a fixed reason) and the shared minutes, decisions and remediation steps. */
export function ConnectObligationsStaff() {
  const q = useStaffConnectObligations()
  const agreements = q.data?.data.agreements ?? []
  if (!q.isSuccess || agreements.length === 0) return null
  return (
    <section aria-labelledby="co-h" className="page__section">
      <h2 id="co-h">Obligations for Campus Connect</h2>
      <p className="muted">{q.data.data.note}</p>
      {agreements.map((a) => <AgreementRegister key={a.agreementId} a={a} />)}
    </section>
  )
}
