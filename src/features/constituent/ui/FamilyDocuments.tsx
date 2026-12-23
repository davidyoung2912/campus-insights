import { useState } from 'react'
import { useForm } from 'react-hook-form'
import { zodResolver } from '@hookform/resolvers/zod'
import { isApiError } from '../../../shared/api/errors'
import type { FamilyDocumentData, FamilyTaskData } from '../../../shared/api/types'
import { Banner } from '../../../shared/ui/Banner'
import { Button } from '../../../shared/ui/Button'
import { Card } from '../../../shared/ui/Card'
import { Dialog } from '../../../shared/ui/Dialog'
import { ErrorSummary, Field } from '../../../shared/ui/Field'
import { CircleCheck, ClipboardCheck, ListChecks, Send, ShieldCheck, X } from '../../../shared/ui/icons'
import { Skeleton } from '../../../shared/ui/Skeleton'
import { Picture } from '../../../shared/visual/ui/Picture'
import { useHelpAboutPictures } from '../../../shared/visual/ui/useHelpAboutPictures'
import { VisualLinkProvider } from '../../../shared/visual/ui/VisualLinkProvider'
import { guarantySteps, proofSpanPicture, proofSteps, taskFacts, taskRailPicture, taskRingPicture, taskRowId } from '../domain/familyGuarantorPictures'
import { deadlineText, documentTone, formatDay, MIN_COVER_DAYS, proofSchema, proofServerErrors, taskSummary, taskTone, TASK_STATE_LABEL, whyNotActionable, type ProofValues } from '../domain/familyTasks'
import { useConstituent } from '../hooks/constituentContext'
import { useFamilyActions, useFamilyTasks } from '../hooks/useFamilyTasks'
import { useReportRows } from '../../../shared/tools/useReportRows'
import { TASK_COLUMNS, taskRows } from '../domain/toolRows'

/** Reads the person's tasks for the relationship in force, with the loading and failure states every page of this tab shares. */
function useTasksView() {
  const { me } = useConstituent()
  const relationshipId = me?.relationship.id
  return { relationshipId, query: useFamilyTasks(relationshipId), actions: useFamilyActions(relationshipId) }
}

function Loading({ query }: { query: ReturnType<typeof useFamilyTasks> }) {
  if (query.isPending) return <Skeleton height="8rem" />
  return (
    <Banner kind="warning" title="Your tasks could not load" action={<Button icon={ListChecks} variant="secondary" onClick={() => void query.refetch()}>Try again</Button>}>
      <p>{isApiError(query.error) && query.error.code === 'forbidden' ? query.error.message : 'The server could not be reached. Nothing was changed.'}</p>
    </Banner>
  )
}

function TaskRow({ task }: { task: FamilyTaskData }) {
  return (
    <li id={taskRowId(task.id)} className="family-task">
      <div>
        <strong>{task.title}</strong>
        <p className="muted">{task.explanation}</p>
      </div>
      <div className="family-task__when">
        <span className={`family-badge family-badge--${taskTone(task.state)}`}>{TASK_STATE_LABEL[task.state]}</span>
        <span>{deadlineText(task)}</span>
      </div>
    </li>
  )
}

/** Obligations and deadlines for this relationship: what is asked, by when, and what is done. */
export function FamilyTasksPage() {
  const { query } = useTasksView()
  const ask = useHelpAboutPictures()
  useReportRows('Tasks', TASK_COLUMNS, taskRows(query.data?.data.tasks ?? []))
  if (!query.data) return <Loading query={query} />
  const d = query.data.data
  return (
    <VisualLinkProvider>
    <Picture id="family-tasks-rail" data={taskRailPicture(d.tasks, d.asOfDate)} facts={taskFacts(d.tasks)} onAsk={ask} />
    <Picture id="family-tasks-ring" data={taskRingPicture(d.tasks)} points={[]} onAsk={ask} />
    <Card labelledBy="family-tasks-h">
      <h2 id="family-tasks-h">Your tasks</h2>
      <p role="status">{taskSummary(d.tasks)}</p>
      <p className="muted">As of {formatDay(d.asOfDate)}. These are the tasks that come with being {d.relationshipName.toLowerCase()}{d.propertyName ? ` for a resident at ${d.propertyName}` : ''}.</p>
      {d.tasks.length > 0 && <ul className="family-tasks">{d.tasks.map((t) => <TaskRow key={t.id} task={t} />)}</ul>}
      <p className="muted">{d.note}</p>
    </Card>
    </VisualLinkProvider>
  )
}

function DocumentSummary({ doc }: { doc: FamilyDocumentData }) {
  return (
    <>
      <div className="family-doc__head">
        <h2 id={`family-doc-${doc.code}`}>{doc.title}</h2>
        <span className={`family-badge family-badge--${documentTone(doc)}`}>{doc.statusLabel}</span>
      </div>
      <p>{doc.explanation}</p>
      {doc.requirement && <p>{doc.requirement}</p>}
      {doc.expiryReminder && <Banner kind="warning" title="Insurance reminder"><p>{doc.expiryReminder}</p></Banner>}
      <dl className="constituent-facts">
        {doc.referenceCode && <div><dt>Reference</dt><dd>{doc.referenceCode}</dd></div>}
        {doc.expiryDate && <div><dt>Cover ends</dt><dd>{formatDay(doc.expiryDate)}</dd></div>}
        {doc.receiptCode && <div><dt>Receipt</dt><dd>{doc.receiptCode}</dd></div>}
        {doc.receiptCode && doc.submittedAtUtc && <div><dt>Given</dt><dd>{formatDay(doc.submittedAtUtc.slice(0, 10))}</dd></div>}
      </dl>
    </>
  )
}

/** The simulated signing page. It is a stand-in for a provider's hosted page: confirming here is what a provider's "finish" would report. */
function SigningDialog({ doc, onClose, onConfirm, busy, error }: { doc: FamilyDocumentData; onClose: () => void; onConfirm: () => void; busy: boolean; error: string }) {
  return (
    <Dialog title={`Sign the ${doc.title.toLowerCase()}`} subtext="Simulated signing page" icon={ClipboardCheck} onClose={onClose} compact>
      <Banner kind="info" title="Demonstration only"><p>This stands in for a signing provider's own page. Nothing is sent to anyone, and no real document is signed.</p></Banner>
      <p>By confirming, you sign as the named guarantor for this lease.</p>
      {error && <Banner kind="warning" title="That did not work"><p>{error}</p></Banner>}
      <p className="row">
        <Button icon={ClipboardCheck} onClick={onConfirm} disabled={busy}>{busy ? 'Signing…' : 'Confirm and sign'}</Button>
        <Button icon={X} variant="secondary" onClick={onClose}>Cancel</Button>
      </p>
    </Dialog>
  )
}

/** The guaranty: its status and, for the designated signer only, the hand-off to the simulated signing page. */
export function FamilyGuarantyPage() {
  const { query, actions } = useTasksView()
  const [open, setOpen] = useState(false)
  const ask = useHelpAboutPictures()
  if (!query.data) return <Loading query={query} />
  const doc = query.data.data.documents.find((d) => d.code === 'GUARANTY')
  if (!doc) return <Banner kind="info" title="No guaranty for you"><p>There is no guaranty document in your relationship.</p></Banner>
  const message = actions.sign.isError ? (isApiError(actions.sign.error) ? actions.sign.error.message : 'That did not work and nothing was changed. Try again.') : ''
  const note = whyNotActionable(doc)
  return (
    <>
    <Picture id="family-guaranty" data={guarantySteps(doc)} points={[]} onAsk={ask} />
    <Card labelledBy={`family-doc-${doc.code}`}>
      <DocumentSummary doc={doc} />
      {actions.sign.isSuccess && !open && <Banner kind="success" title="Signed"><p>Your signature was recorded (demonstration reference {actions.sign.data.data.confirmationReference}).</p></Banner>}
      {doc.canSign ? <Button icon={ClipboardCheck} onClick={() => { actions.sign.reset(); setOpen(true) }}>Open the signing page</Button> : note && <p className="muted">{note}</p>}
      {open && (
        <SigningDialog doc={doc} busy={actions.sign.isPending} error={message} onClose={() => setOpen(false)}
          onConfirm={() => actions.sign.mutate(doc.id, { onSuccess: () => setOpen(false) })} />
      )}
    </Card>
    </>
  )
}

/** Proof of insurance: a reference for the certificate and the end date. The certificate itself is never uploaded here. */
export function FamilyInsurancePage() {
  const { query, actions } = useTasksView()
  const ask = useHelpAboutPictures()
  const { register, handleSubmit, setError, formState: { errors } } = useForm<ProofValues>({ resolver: zodResolver(proofSchema), defaultValues: { referenceCode: '', expiryDate: '' } })
  if (!query.data) return <Loading query={query} />
  const doc = query.data.data.documents.find((d) => d.code === 'INSURANCE_PROOF')
  if (!doc) return <Banner kind="info" title="No insurance request for you"><p>There is no proof of insurance in your relationship.</p></Banner>
  const submit = (v: ProofValues) =>
    actions.proof.mutate({ documentId: doc.id, body: { referenceCode: v.referenceCode, expiryDate: v.expiryDate } }, {
      onError: (e) => { for (const [f, m] of Object.entries(proofServerErrors(isApiError(e) ? e.fieldErrors : undefined))) setError(f as keyof ProofValues, { message: m }) },
    })
  const problems = [errors.referenceCode?.message, errors.expiryDate?.message].filter((x): x is string => !!x)
  const serverProblem = actions.proof.isError && !(isApiError(actions.proof.error) && actions.proof.error.code === 'invalid')
    ? (isApiError(actions.proof.error) ? actions.proof.error.message : 'That did not work and nothing was changed. Try again.') : ''
  const note = whyNotActionable(doc)
  return (
    <>
    <Picture id="family-proof-steps" data={proofSteps(doc)} points={[]} onAsk={ask} />
    <Picture id="family-proof-cover" data={proofSpanPicture(doc, query.data.data.asOfDate)} points={[]} onAsk={ask} />
    <Card labelledBy={`family-doc-${doc.code}`}>
      <DocumentSummary doc={doc} />
      {doc.status === 'REJECTED' && <Banner kind="warning" title="Sent back"><p>The property team asked for it again. Give a new reference and end date.</p></Banner>}
      {doc.canProvideProof ? (
        <form onSubmit={(e) => void handleSubmit(submit)(e)} noValidate>
          <ErrorSummary title="Please fix the following" errors={[...problems, ...(serverProblem ? [serverProblem] : [])]} />
          <Field label="Certificate reference" hint="6 to 30 letters, numbers or dashes, as printed on the certificate." autoComplete="off" error={errors.referenceCode?.message} {...register('referenceCode')} />
          <Field label="Cover ends" type="date" hint={`It must run at least ${MIN_COVER_DAYS} days from today.`} error={errors.expiryDate?.message} {...register('expiryDate')} />
          <Button icon={Send} type="submit" disabled={actions.proof.isPending}>{actions.proof.isPending ? 'Sending…' : 'Give proof of insurance'}</Button>
        </form>
      ) : (
        <>
          {note && <p className="muted"><CircleCheck className="btn__icon" aria-hidden="true" /> {note}</p>}
          {doc.status === 'SUBMITTED' && <p className="muted"><ShieldCheck className="btn__icon" aria-hidden="true" /> Your reference and end date are recorded.</p>}
        </>
      )}
    </Card>
    </>
  )
}
