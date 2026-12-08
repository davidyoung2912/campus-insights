import { useState } from 'react'
import { createAction, addReportRecipient, listReportDeliveries, listReportRecipientCandidates, listReportRecipients, removeReportRecipient } from '../../../shared/api/endpoints'
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { queryKeys } from '../../../shared/api/queryKeys'
import type { ReportDefinition } from '../../../shared/api/types'
import { NotesPanel } from '../../../shared/notes/ui/NotesPanel'
import { Banner } from '../../../shared/ui/Banner'
import { Button } from '../../../shared/ui/Button'
import { Field, SelectField } from '../../../shared/ui/Field'
import { formatDate } from '../../../shared/widgets/logic/format'
import { useWorkspace } from '../../../shared/workspace/useWorkspace'
import { deliveryText, followUpProblems, recipientStatusText, PRIORITIES } from '../logic/sharingModel'
import { isApiError } from '../../../shared/api/errors'
import { newId } from '../../../shared/data/newId'
import { Trash2, UserPlus, ListPlus } from '../../../shared/ui/icons'

const failure = (e: unknown): string =>
  isApiError(e) ? (e.code === 'conflict' || e.code === 'invalid') && e.message ? e.message : e.code === 'forbidden' ? 'Your role cannot do that.' : 'That did not work. Try again.' : 'That did not work. Try again.'

/** Recipients and delivery record, notes, and follow-up actions for one report. The report's owner asks for recipients; an access administrator approves them. */
export function ReportSharing({ report }: { report: ReportDefinition }) {
  return (
    <details className="report-sharing">
      <summary>Share, notes and follow-up<span className="visually-hidden"> for {report.reportName}</span></summary>
      <Recipients reportId={report.reportId} />
      <Deliveries reportId={report.reportId} />
      <NotesPanel anchor={{ reportId: report.reportId }} heading={`Notes on ${report.reportName}`} />
      <FollowUp reportId={report.reportId} />
    </details>
  )
}

function Recipients({ reportId }: { reportId: string }) {
  const { owner } = useWorkspace()
  const qc = useQueryClient()
  const list = useQuery({ queryKey: queryKeys.analytics(owner, 'report-recipients', { reportId }), queryFn: ({ signal }) => listReportRecipients(reportId, signal) })
  const candidates = useQuery({ queryKey: queryKeys.analytics(owner, 'report-recipient-candidates', {}), queryFn: ({ signal }) => listReportRecipientCandidates(signal) })
  const add = useMutation({ mutationFn: (userId: string) => addReportRecipient(reportId, userId), onSuccess: () => qc.invalidateQueries() })
  const remove = useMutation({ mutationFn: (id: string) => removeReportRecipient(id), onSuccess: () => qc.invalidateQueries() })
  const [pick, setPick] = useState('')
  const items = list.data?.data.items ?? []
  return (
    <section aria-label="Recipients">
      <h3>Recipients</h3>
      <p className="muted">Each scheduled run is delivered in the app to approved recipients, under their own access. An access administrator approves each one.</p>
      {list.isError && <p role="alert">Recipients could not be loaded.</p>}
      {list.isSuccess && items.length === 0 && <p>No recipients.</p>}
      <ul className="plain">
        {items.map((r) => <li key={r.recipientId}>{r.recipientName}: {recipientStatusText(r.statusCode)} <Button icon={Trash2} variant="tertiary" className="btn--small" disabled={remove.isPending} onClick={() => remove.mutate(r.recipientId)} aria-label={`Remove ${r.recipientName}`}>Remove</Button></li>)}
      </ul>
      <div className="button-row">
        <SelectField label="Add a recipient" value={pick} emptyLabel="Choose a colleague" options={(candidates.data?.data.items ?? []).map((p) => ({ value: p.userId, label: p.displayName }))} onChange={setPick} />
        <Button icon={UserPlus} variant="secondary" disabled={!pick || add.isPending} onClick={() => add.mutate(pick, { onSuccess: () => setPick('') })}>Ask for this recipient</Button>
      </div>
      {(add.isError || remove.isError) && <Banner kind="danger" title="That was not saved">{failure(add.error ?? remove.error)}</Banner>}
    </section>
  )
}

function Deliveries({ reportId }: { reportId: string }) {
  const { owner } = useWorkspace()
  const q = useQuery({ queryKey: queryKeys.analytics(owner, 'report-deliveries', { reportId }), queryFn: ({ signal }) => listReportDeliveries(reportId, signal) })
  const items = q.data?.data.items ?? []
  return (
    <section aria-label="Delivery record">
      <h3>Delivery record</h3>
      {q.isSuccess && items.length === 0 && <p>Nothing has been delivered yet.</p>}
      {items.length > 0 && (
        <ul className="plain">{items.map((d, i) => <li key={`${d.recipientName}-${d.queuedAtUtc}-${i}`}>{formatDate(d.queuedAtUtc)}: {d.recipientName}, {deliveryText(d.statusCode, d.failureCode)}</li>)}</ul>
      )}
    </section>
  )
}

function FollowUp({ reportId }: { reportId: string }) {
  const { filters } = useWorkspace()
  const qc = useQueryClient()
  const make = useMutation({ mutationFn: (b: Parameters<typeof createAction>[0]) => createAction(b, newId()), onSuccess: () => qc.invalidateQueries() })
  const [f, setF] = useState({ title: '', property: '', priority: 'MEDIUM' })
  const [errors, setErrors] = useState<Record<string, string>>({})
  const properties = filters?.properties ?? []
  if (properties.length === 0) return null
  const submit = (e: React.FormEvent) => {
    e.preventDefault()
    const found = followUpProblems(f)
    setErrors(found)
    if (Object.keys(found).length) return
    make.mutate({ title: f.title.trim(), priorityCode: f.priority as 'LOW' | 'MEDIUM' | 'HIGH' | 'CRITICAL', propertyId: f.property, reportId }, { onSuccess: () => setF({ title: '', property: '', priority: 'MEDIUM' }) })
  }
  return (
    <section aria-label="Follow-up action">
      <h3>Follow up with an action</h3>
      <form className="form-flow" onSubmit={submit} noValidate>
        <Field label="Action title" maxLength={180} value={f.title} onChange={(e) => setF({ ...f, title: e.target.value })} {...(errors.title ? { error: errors.title } : {})} />
        <SelectField label="Property" value={f.property} emptyLabel="Choose a property" options={properties.map((p) => ({ value: p.propertyId, label: p.propertyName }))} onChange={(v) => setF({ ...f, property: v })} {...(errors.property ? { error: errors.property } : {})} />
        <SelectField label="Priority" value={f.priority} options={PRIORITIES} onChange={(v) => setF({ ...f, priority: v })} />
        <Button icon={ListPlus} type="submit" disabled={make.isPending}>{make.isPending ? 'Creating' : 'Create action'}</Button>
      </form>
      {make.isError && <Banner kind="danger" title="The action was not created">{failure(make.error)}</Banner>}
      {make.isSuccess && <p role="status">Action created. Find it under Exceptions and actions.</p>}
    </section>
  )
}
