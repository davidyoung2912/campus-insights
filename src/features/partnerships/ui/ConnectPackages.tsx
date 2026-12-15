import { useState } from 'react'
import type { ConnectStaffAgreementData, ConnectStaffPackageData } from '../../../shared/api/types'
import { Banner } from '../../../shared/ui/Banner'
import { Button } from '../../../shared/ui/Button'
import { Card } from '../../../shared/ui/Card'
import { Field } from '../../../shared/ui/Field'
import { Check, FilePlus, Send, X } from '../../../shared/ui/icons'
import { formatDate } from '../../../shared/widgets/logic/format'
import { useWorkspace } from '../../../shared/workspace/useWorkspace'
import { measureText, nextStep, packageTone } from '../../../shared/connect/connectReporting'
import { useCreateConnectPackage, useDecideConnectPackage, useStaffConnectPackages, useSubmitConnectPackage } from '../hooks/useConnectPackages'
import { changeProblem } from '../logic/problem'

function PackageRow({ pkg, mayApprove }: { pkg: ConnectStaffPackageData; mayApprove: boolean }) {
  const submit = useSubmitConnectPackage()
  const decide = useDecideConnectPackage()
  const [note, setNote] = useState('')
  const step = nextStep(pkg, mayApprove)
  return (
    <li>
      <strong>{pkg.title}</strong> <span className={`badge badge--${packageTone(pkg.status)}`}>{pkg.statusLabel}</span>
      <br />
      <span className="muted">
        As of {formatDate(pkg.asOfDate)}, made by {pkg.createdByName} on {formatDate(pkg.createdOn)}.
        {pkg.decidedByName && pkg.decidedOn ? ` Decided by ${pkg.decidedByName} on ${formatDate(pkg.decidedOn)}.` : ''}
        {pkg.decisionNote ? ` Note: ${pkg.decisionNote}` : ''}
      </span>
      <ul className="plain">
        {pkg.measures.map((m) => <li key={m.code}>{m.name}: {measureText(m, 5)}</li>)}
      </ul>
      {step === 'SUBMIT' && (
        <Button icon={Send} variant="secondary" disabled={submit.isPending} onClick={() => submit.mutate(pkg.id)}>Submit {pkg.title} for approval</Button>
      )}
      {step === 'WAIT_FOR_OTHER' && <p className="muted">Someone other than the author approves this.</p>}
      {step === 'DECIDE' && (
        <form className="form-flow" onSubmit={(e) => { e.preventDefault(); decide.mutate({ id: pkg.id, approve: true, note: note.trim() }) }} noValidate>
          <Field label="Note for staff (optional)" maxLength={200} value={note} onChange={(e) => setNote(e.target.value)} />
          <Button icon={Check} type="submit" disabled={decide.isPending}>Approve {pkg.title}</Button>
          <Button icon={X} variant="tertiary" disabled={decide.isPending} onClick={() => decide.mutate({ id: pkg.id, approve: false, note: note.trim() })}>Send {pkg.title} back</Button>
        </form>
      )}
      {(submit.isError || decide.isError) && <Banner kind="danger" title="That was not saved">{changeProblem(submit.error ?? decide.error)}</Banner>}
    </li>
  )
}

function AgreementPackages({ a, mayApprove }: { a: ConnectStaffAgreementData; mayApprove: boolean }) {
  const create = useCreateConnectPackage()
  const [title, setTitle] = useState('')
  return (
    <Card labelledBy={`cp-${a.agreementId}`}>
      <h3 id={`cp-${a.agreementId}`}>{a.agreementCode}: {a.propertyName}</h3>
      <p className="muted">{a.organizationName}. Access: {a.stateLabel}.</p>
      {a.canCreate ? (
        <form className="form-flow" onSubmit={(e) => { e.preventDefault(); if (title.trim()) create.mutate({ agreementId: a.agreementId, title: title.trim() }, { onSuccess: () => setTitle('') }) }} noValidate>
          <Field label="Package title" maxLength={120} value={title} onChange={(e) => setTitle(e.target.value)} />
          <Button icon={FilePlus} type="submit" disabled={create.isPending || !title.trim()}>Make a package from the scorecard</Button>
        </form>
      ) : (
        <p role="status">{a.reason ?? 'A package cannot be made for this agreement now.'}</p>
      )}
      {create.isError && <Banner kind="danger" title="The package was not made">{changeProblem(create.error)}</Banner>}
      {a.packages.length === 0 ? <p>No packages yet.</p> : <ul className="plain">{a.packages.map((p) => <PackageRow key={p.id} pkg={p} mayApprove={mayApprove} />)}</ul>}
    </Card>
  )
}

/** Campus Connect reporting packages for partner agreements: made from the scorecard, frozen, and shared only after someone other than the author approves them. */
export function ConnectPackages() {
  const { user } = useWorkspace()
  const q = useStaffConnectPackages()
  const mayApprove = user?.permissions.includes('REPORTS.APPROVE') ?? false
  const agreements = q.data?.data.agreements ?? []
  if (!q.isSuccess || agreements.length === 0) return null
  return (
    <section aria-labelledby="cp-h" className="page__section">
      <h2 id="cp-h">Reporting packages for Campus Connect</h2>
      <p className="muted">{q.data.data.note}</p>
      {agreements.map((a) => <AgreementPackages key={a.agreementId} a={a} mayApprove={mayApprove} />)}
    </section>
  )
}
