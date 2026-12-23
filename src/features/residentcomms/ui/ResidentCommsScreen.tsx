import { useState } from 'react'
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { decideResidentComms, getResidentComms, previewResidentComms, sendResidentComms, withdrawResidentComms } from '../../../shared/api/commsEndpoints'
import { queryKeys } from '../../../shared/api/queryKeys'
import type { CommsLineData, CommsSendRequest, CommsSendResult, ResidentCommsData } from '../../../shared/api/types'
import { saveProblem } from '../../../shared/property/saveProblem'
import { Banner } from '../../../shared/ui/Banner'
import { Button } from '../../../shared/ui/Button'
import { Card } from '../../../shared/ui/Card'
import { Dialog } from '../../../shared/ui/Dialog'
import { Field, SelectField } from '../../../shared/ui/Field'
import { Ban, Check, Eye, Megaphone, RefreshCw, Send } from '../../../shared/ui/icons'
import { PageHeader } from '../../../shared/ui/PageHeader'
import { PageLoading } from '../../../shared/ui/Skeleton'
import { ManagedTable } from '../../../shared/widgets/ui/ManagedTable'
import { formatDate } from '../../../shared/widgets/logic/format'
import { useWorkspace } from '../../../shared/workspace/useWorkspace'
import { Picture } from '../../../shared/visual/ui/Picture'
import { openAgeBars, phaseTerrain } from '../logic/pictures'
import { answerText, AUDIENCES, broadcastLine, kindLabel, needsCode, phaseLabel, PHASES, rateText, resultText, sendIssue, statusLabel, templateOptions, type SendForm } from '../logic/commsModel'

/**
 * How residents are being told things and asked to do things, for the properties you can see, and the way to send a templated notice or request (Campus Living, the staff side).
 * Residents appear only as an account code and a unit code. Staff pick a template and never write what a resident reads.
 */
export default function ResidentCommsScreen() {
  const { owner } = useWorkspace()
  const client = useQueryClient()
  const key = queryKeys.work(owner, 'resident-comms')
  const page = useQuery({ queryKey: key, queryFn: ({ signal }) => getResidentComms(signal) })
  const [sending, setSending] = useState(false)
  const [notice, setNotice] = useState<string | null>(null)
  const refresh = () => client.invalidateQueries({ queryKey: queryKeys.work(owner) })
  const withdraw = useMutation({ mutationFn: (id: string) => withdrawResidentComms(id), onSuccess: () => { setNotice('Withdrawn. The resident sees it as withdrawn, never as agreed.'); return refresh() } })
  const decide = useMutation({
    mutationFn: ({ id, decision }: { id: string; decision: 'APPROVE' | 'REJECT' }) => decideResidentComms(id, decision),
    onSuccess: (r) => { setNotice(resultText(r.data)); return refresh() },
  })

  const d = page.data?.data
  return (
    <>
      <PageHeader title="Resident communications" subtext="What residents have been told or asked, and what is waiting" icon={Megaphone} back />
      <div className="page">
        {page.isPending && <PageLoading label="Loading" />}
        {page.isError && (
          <Banner kind="warning" title="This could not be loaded" action={<Button icon={RefreshCw} variant="secondary" onClick={() => void page.refetch()}>Try again</Button>}>
            <p>{saveProblem(page.error)}</p>
          </Banner>
        )}
        {notice && <Banner kind="success" title="Done"><p>{notice}</p></Banner>}
        {(withdraw.isError || decide.isError) && <Banner kind="danger" title="That was not saved"><p>{saveProblem(withdraw.error ?? decide.error)}</p></Banner>}
        {d && (
          <>
            {d.canSend && <div className="work-actions"><Button icon={Send} onClick={() => { setNotice(null); setSending(true) }}>Send to residents</Button></div>}
            <Headlines d={d} />
            <Picture id="comms-phase" data={phaseTerrain(d.byPhase)} />
            <ByPhase lines={d.byPhase} />
            <Picture id="comms-open" data={openAgeBars(d.oldestOpen)} />
            <OldestOpen d={d} busy={withdraw.isPending} onWithdraw={(id) => withdraw.mutate(id)} />
            <Sends d={d} busy={decide.isPending} onDecide={(id, decision) => decide.mutate({ id, decision })} />
          </>
        )}
      </div>
      {sending && d && <SendDialog d={d} onClose={() => setSending(false)} onSent={(r) => { setSending(false); setNotice(resultText(r)); void refresh() }} />}
    </>
  )
}

function Headlines({ d }: { d: ResidentCommsData }) {
  const t = d.total
  return (
    <Card>
      <h2>Where things stand</h2>
      <dl className="facts">
        <dt>Open items</dt><dd>{t.open} of {t.issued}</dd>
        <dt>Past their due date</dt><dd>{t.overdue}</dd>
        <dt>Disputed, waiting on staff</dt><dd>{t.disputed}</dd>
        <dt>Acknowledged</dt><dd>{rateText(t.acknowledgementRatePercent)}{t.acknowledgementsIssued > 0 && ` (${t.acknowledged} of ${t.acknowledgementsIssued})`}</dd>
        <dt>Time to answer</dt><dd>{answerText(t.answerDays)}</dd>
      </dl>
      {d.statuses.length > 0 && <p className="muted">{d.statuses.map((s) => `${statusLabel(s.status)} ${s.count}`).join(' · ')}</p>}
      <p className="muted">{d.basis}</p>
    </Card>
  )
}

function ByPhase({ lines }: { lines: readonly CommsLineData[] }) {
  return (
    <Card>
      {lines.length === 0 ? <><h2>By property and lease phase</h2><p className="muted">Nothing has been sent to residents in the properties you can see.</p></> : (
        <ManagedTable
          tableId="resident-comms-phase"
          title="By property and lease phase"
          headingLevel={2}
          sensitive
          columns={[
            { key: 'property', label: 'Property', dataType: 'TEXT' },
            { key: 'phase', label: 'Phase', dataType: 'TEXT' },
            { key: 'open', label: 'Open', dataType: 'NUMBER' },
            { key: 'overdue', label: 'Overdue', dataType: 'NUMBER' },
            { key: 'disputed', label: 'Disputed', dataType: 'NUMBER' },
            { key: 'ack', label: 'Acknowledged', dataType: 'NUMBER' },
            { key: 'answer', label: 'Answer time', dataType: 'NUMBER' },
          ]}
          rows={lines.map((l) => ({ id: `${l.propertyName}-${l.stageCode}`, property: l.propertyName ?? '', phase: phaseLabel(l.stageCode), open: l.open, overdue: l.overdue, disputed: l.disputed, ack: l.acknowledgementRatePercent ?? null, answer: l.answerDays ?? null }))}
          rowKey={(r) => String(r.id)}
          renderCell={(col, r) => (col.key === 'ack' ? rateText(r.ack as number | null) : col.key === 'answer' ? answerText(r.answer as number | null) : undefined)}
        />
      )}
    </Card>
  )
}

function OldestOpen({ d, busy, onWithdraw }: { d: ResidentCommsData; busy: boolean; onWithdraw: (id: string) => void }) {
  return (
    <Card>
      {d.oldestOpen.length === 0 ? <><h2>Oldest open requests</h2><p className="muted">Nothing is waiting.</p></> : (
        <ManagedTable
          tableId="resident-comms-open"
          title="Oldest open requests"
          headingLevel={2}
          sensitive
          columns={[
            { key: 'resident', label: 'Resident', dataType: 'TEXT' },
            { key: 'unit', label: 'Unit', dataType: 'TEXT' },
            { key: 'property', label: 'Property', dataType: 'TEXT' },
            { key: 'item', label: 'Item', dataType: 'TEXT' },
            { key: 'status', label: 'Status', dataType: 'STATUS' },
            { key: 'issued', label: 'Issued', dataType: 'DATE' },
            { key: 'due', label: 'Due', dataType: 'DATE' },
            { key: 'days', label: 'Days open', dataType: 'NUMBER' },
          ]}
          rows={d.oldestOpen.map((o) => ({ id: o.touchpointId, resident: o.accountCode, unit: o.unitCode, property: o.propertyName, item: `${o.title} (${kindLabel(o.kind)})`, status: statusLabel(o.status), issued: o.issuedOn, due: o.dueOn ?? null, days: o.daysOpen, late: o.daysOverdue ?? null }))}
          rowKey={(r) => String(r.id)}
          renderCell={(col, r) => (col.key === 'due' ? (r.due ? <>{formatDate(String(r.due))}{r.late != null && <span className="badge badge--bad"> {String(r.late)} days late</span>}</> : <span className="muted">No date</span>) : undefined)}
          rowActions={{ label: 'Action', render: (r) => (d.oldestOpen.find((o) => o.touchpointId === r.id)?.canWithdraw ? <Button icon={Ban} variant="secondary" disabled={busy} onClick={() => onWithdraw(String(r.id))}>Withdraw</Button> : null) }}
        />
      )}
    </Card>
  )
}

function Sends({ d, busy, onDecide }: { d: ResidentCommsData; busy: boolean; onDecide: (id: string, decision: 'APPROVE' | 'REJECT') => void }) {
  return (
    <Card>
      <h2>Recent sends</h2>
      {d.broadcasts.length === 0 ? <p className="muted">No one has sent anything from here yet.</p> : (
        <ul className="notes">
          {d.broadcasts.map((b) => (
            <li key={b.broadcastId} className="item">
              <p><strong>{broadcastLine(b)}</strong></p>
              <p className="item__meta">{statusLabel(b.status)}{b.sentCount != null && ` · sent to ${b.sentCount}`} · asked by {b.requestedByName}</p>
              {b.canDecide && (
                <div className="work-actions">
                  <Button icon={Check} disabled={busy} onClick={() => onDecide(b.broadcastId, 'APPROVE')}>Approve</Button>
                  <Button icon={Ban} variant="secondary" disabled={busy} onClick={() => onDecide(b.broadcastId, 'REJECT')}>Reject</Button>
                </div>
              )}
              {b.status === 'PENDING' && !b.canDecide && <p className="muted">Waiting for a second person. The person who asked cannot approve it.</p>}
            </li>
          ))}
        </ul>
      )}
      <p className="muted">More than {d.approvalThreshold} residents needs a second person.</p>
    </Card>
  )
}

function SendDialog({ d, onClose, onSent }: { d: ResidentCommsData; onClose: () => void; onSent: (r: CommsSendResult) => void }) {
  const { filters } = useWorkspace()
  const properties = (filters?.properties ?? []).map((p) => ({ value: p.propertyId, label: p.propertyName }))
  const [form, setForm] = useState<SendForm>({ templateCode: '', propertyId: properties.length === 1 ? properties[0]!.value : '', audienceKind: 'PROPERTY', audienceCode: '', onDate: '' })
  const [preview, setPreview] = useState<CommsSendResult | null>(null)
  const set = (patch: Partial<SendForm>) => { setForm({ ...form, ...patch }); setPreview(null) }
  const template = d.templates.find((t) => t.code === form.templateCode)
  const issue = sendIssue(form, d.templates)
  const body = (): CommsSendRequest => ({
    templateCode: form.templateCode, propertyId: form.propertyId, audienceKind: form.audienceKind as CommsSendRequest['audienceKind'],
    audienceCode: needsCode(form.audienceKind) ? form.audienceCode.trim() : undefined, onDate: template?.takesDate && form.onDate ? form.onDate : undefined,
  })
  const look = useMutation({ mutationFn: () => previewResidentComms(body()), onSuccess: (r) => setPreview(r.data) })
  const send = useMutation({ mutationFn: () => sendResidentComms(body()), onSuccess: (r) => onSent(r.data) })
  const error = look.error ?? send.error
  return (
    <Dialog title="Send to residents" subtext="Pick a template and who it goes to. The words are fixed" icon={Megaphone} onClose={onClose}>
      <form className="form-flow" onSubmit={(e) => { e.preventDefault(); if (!issue) send.mutate() }}>
        <SelectField label="What to send" value={form.templateCode} emptyLabel="Choose…" options={templateOptions(d.templates)} onChange={(v) => set({ templateCode: v, onDate: '' })} />
        {template && <p className="muted">{template.body} Applies to residents {template.phases.map(phaseLabel).join(', ').toLowerCase()}.{template.dueDays != null && ` Due ${template.dueDays} days after it is sent.`}</p>}
        <SelectField label="Property" value={form.propertyId} emptyLabel="Choose…" options={properties} onChange={(v) => set({ propertyId: v })} />
        <SelectField label="Who it goes to" value={form.audienceKind} options={AUDIENCES.map((a) => ({ value: a.value, label: a.label }))} onChange={(v) => set({ audienceKind: v, audienceCode: '' })} />
        {form.audienceKind === 'PHASE' && <SelectField label="Lease phase" value={form.audienceCode} emptyLabel="Choose…" options={PHASES.map((p) => ({ value: p.value, label: p.label }))} onChange={(v) => set({ audienceCode: v })} />}
        {needsCode(form.audienceKind) && form.audienceKind !== 'PHASE' && (
          <Field label={form.audienceKind === 'ACCOUNT' ? 'Account code' : form.audienceKind === 'UNIT' ? 'Unit code' : 'Building code'} value={form.audienceCode} onChange={(e) => set({ audienceCode: e.target.value })} />
        )}
        {template?.takesDate && <Field label="On which day (optional)" type="date" value={form.onDate} onChange={(e) => set({ onDate: e.target.value })} />}
        {issue && <p className="muted">{issue}</p>}
        {error && <Banner kind="danger" title="That did not work"><p>{saveProblem(error)}</p></Banner>}
        {preview && <Banner kind="info" title="What would happen"><p>{resultText(preview)}</p></Banner>}
        <div className="work-actions">
          <Button icon={Eye} variant="secondary" disabled={!!issue || look.isPending} onClick={() => look.mutate()}>Check who gets it</Button>
          <Button icon={Send} type="submit" disabled={!!issue || send.isPending}>{preview?.needsApproval ? 'Ask for approval' : 'Send'}</Button>
        </div>
      </form>
    </Dialog>
  )
}
