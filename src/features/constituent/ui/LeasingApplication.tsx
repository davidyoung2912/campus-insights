import { useState, type ReactNode } from 'react'
import { Picture } from '../../../shared/visual/ui/Picture'
import { useHelpAboutPictures } from '../../../shared/visual/ui/useHelpAboutPictures'
import { acceptedRingPicture, correctionPoints, documentStepsPicture, eventRowId, identityStepsPicture, messageRowId, messageTimelinePicture, stageJourneyPicture, statusTimelinePicture, taskPoints, taskRailPicture, taskRingPicture, taskRowId, versionRowId } from '../domain/leasingApplicantPictures'
import { useForm, useWatch } from 'react-hook-form'
import { zodResolver } from '@hookform/resolvers/zod'
import { isApiError } from '../../../shared/api/errors'
import type { ApplicantWorkspace, ApplicationDocumentData, ApplicationDocumentVersionData, ApplicationOptionsData } from '../../../shared/api/types'
import { Banner } from '../../../shared/ui/Banner'
import { Button, LinkButton } from '../../../shared/ui/Button'
import { Card } from '../../../shared/ui/Card'
import { ErrorSummary, Field, SelectField } from '../../../shared/ui/Field'
import { Check, CircleSlash, ListChecks, MessageSquare, Play, RefreshCw, Save, Send, ShieldCheck, Upload } from '../../../shared/ui/icons'
import { Skeleton } from '../../../shared/ui/Skeleton'
import {
  APPLICATION_SLUGS, checklistSummary, detailsSchema, documentStatusTone, dueText, identityTone, needsCorrection, NOTE_LIMIT, OWNER_WORDS, stageTone, TASK_LABEL, taskStatusTone, type DetailsValues,
} from '../domain/leasingApplication'
import { formatDay } from '../domain/familyTasks'
import { appBase, APPS } from '../domain/apps'
import {
  useApplicantWorkspace, useAskAboutApplication, useReportIdentity, useReportStatus, useReviewDocument, useSaveDetails, useSendDocument, useStartIdentity, useSubmitApplication, useReviewPartyDocument, useSendPartyDocument,
} from '../hooks/useLeasingApplication'

const path = (slug: string) => `${appBase(APPS.leasing)}/application/${slug}`
const day = (iso: string) => formatDay(iso.slice(0, 10))
const failure = (e: unknown): string => (isApiError(e) ? e.message : 'That did not work and nothing was saved. Try again.')
const options = (list: readonly { code: string; label: string }[]) => list.map((c) => ({ value: c.code, label: c.label }))

export function Failed({ error }: { error: unknown }) {
  return error ? <p role="alert" className="field__error">{failure(error)}</p> : null
}

/** Loads the workspace once for a page. A page that shows private parts is locked until the identity check says verified. */
export function Workspace({ children, open = false }: { children: (d: ApplicantWorkspace) => ReactNode; open?: boolean }) {
  const q = useApplicantWorkspace()
  if (q.isPending) return <Skeleton height="8rem" />
  if (q.isError || !q.data)
    return (
      <Banner kind="warning" title="Your application could not load" action={<Button icon={RefreshCw} variant="secondary" onClick={() => void q.refetch()}>Try again</Button>}>
        <p>{isApiError(q.error) && q.error.code === 'forbidden' ? 'Only an applicant has an application.' : 'The server could not be reached. Nothing was changed.'}</p>
      </Banner>
    )
  const d = q.data.data
  if (!open && !d.hasApplication)
    return <Banner kind="info" title="No application yet" action={<LinkButton icon={ListChecks} to={`${appBase(APPS.leasing)}/apply/apply`} variant="secondary">Go to Apply</LinkButton>}><p>{d.note}</p></Banner>
  if (!open && d.locked)
    return <Banner kind="info" title="Check who you are first" action={<LinkButton icon={ShieldCheck} to={path(APPLICATION_SLUGS.identity)}>Identity check</LinkButton>}><p>{d.lockedNote}</p></Banner>
  return <>{children(d)}<p className="muted">{d.simulationNote}</p></>
}

function DetailsForm({ d }: { d: ApplicantWorkspace }) {
  const save = useSaveDetails()
  const details = d.details!
  const { register, handleSubmit, setValue, control, formState: { errors } } = useForm<DetailsValues>({
    resolver: zodResolver(detailsSchema),
    defaultValues: {
      applicantType: details.applicantType ?? '', term: details.term ?? '', roomPreference: details.roomPreference ?? '',
      leaseMonths: details.leaseMonths ? String(details.leaseMonths) : '', firstTimeRenter: details.firstTimeRenter,
    },
  })
  const values = useWatch({ control })
  const pick = (name: 'applicantType' | 'term' | 'roomPreference' | 'leaseMonths', label: string, list: { value: string; label: string }[]) =>
    <SelectField label={label} value={values[name] ?? ''} emptyLabel="Choose…" options={list} onChange={(v) => setValue(name, v)} disabled={!details.canEdit} />
  const problems = [errors.applicantType?.message, errors.term?.message, errors.roomPreference?.message, errors.leaseMonths?.message].filter((x): x is string => !!x)
  const send = (v: DetailsValues) => save.mutate({ ...v, leaseMonths: Number(v.leaseMonths) })
  return (
    <Card labelledBy="la-details-h">
      <h2 id="la-details-h">Your details</h2>
      <form onSubmit={(e) => void handleSubmit(send)(e)} noValidate className="form-flow">
        <ErrorSummary title="Please fix the following" errors={problems} />
        {pick('applicantType', 'What best describes you?', options(d.options.applicantTypes))}
        {pick('term', 'Move-in term', options(d.options.terms))}
        {pick('roomPreference', 'Room', options(d.options.roomPreferences))}
        {pick('leaseMonths', 'Lease length', d.options.leaseMonths.map((m) => ({ value: String(m), label: `${m} months` })))}
        <label className="choice"><input type="checkbox" disabled={!details.canEdit} {...register('firstTimeRenter')} /><span>This is my first time renting</span></label>
        {details.canEdit
          ? <Button icon={Save} type="submit" disabled={save.isPending}>{save.isPending ? 'Saving…' : 'Save details'}</Button>
          : <p className="muted">Your application has been sent, so these can no longer be changed here.</p>}
        {save.isSuccess && <p role="status">Saved.</p>}
      </form>
      <Failed error={save.error} />
    </Card>
  )
}

export function ApplicationContinuityPage() {
  const ask = useHelpAboutPictures()
  return (
    <Workspace open>
      {(d) => !d.hasApplication ? (
        <Banner kind="info" title="No application yet" action={<LinkButton icon={ListChecks} to={`${appBase(APPS.leasing)}/apply/apply`} variant="secondary">Go to Apply</LinkButton>}><p>{d.note}</p></Banner>
      ) : (
        <>
          {d.timeline.length > 0 && <Picture id="leasing-stages" data={stageJourneyPicture(d.timeline, d.stagesAhead)} onAsk={ask} />}
          <Card labelledBy="la-app-h">
            <div className="family-doc__head">
              <h2 id="la-app-h">{d.propertyName}</h2>
              {d.stage && <span className={`family-badge family-badge--${stageTone(d.stage)}`}>{d.stageLabel}</span>}
            </div>
            <p>{d.note}</p>
            <dl className="constituent-facts">
              <div><dt>Reference</dt><dd>{d.reference}</dd></div>
              {d.startedAtUtc && <div><dt>Started</dt><dd>{day(d.startedAtUtc)}</dd></div>}
              {!d.locked && <div><dt>Sent</dt><dd>{d.submittedAtUtc ? day(d.submittedAtUtc) : 'Not sent yet'}</dd></div>}
            </dl>
            <p className="row">
              <LinkButton icon={d.locked ? ShieldCheck : ListChecks} to={path(d.locked ? APPLICATION_SLUGS.identity : APPLICATION_SLUGS.checklist)}>{d.locked ? 'Identity check' : 'Open the checklist'}</LinkButton>
            </p>
          </Card>
          {d.details && <DetailsForm d={d} />}
        </>
      )}
    </Workspace>
  )
}

export function ApplicationIdentityPage() {
  const ask = useHelpAboutPictures()
  const start = useStartIdentity()
  const report = useReportIdentity()
  return (
    <Workspace open>
      {(d) => !d.identity ? <Banner kind="info" title="No application yet"><p>{d.note}</p></Banner> : (
        <>
        <Picture id="leasing-identity" data={identityStepsPicture(d.identity)} points={[]} onAsk={ask} />
        <Card labelledBy="la-id-h">
          <div className="family-doc__head">
            <h2 id="la-id-h">Identity check</h2>
            <span className={`family-badge family-badge--${identityTone(d.identity.state)}`}>{d.identity.label}</span>
          </div>
          <p role="status">{d.identity.note}</p>
          {!d.emailVerified && <Banner kind="info" title="Verify your email address first" action={<LinkButton icon={ShieldCheck} to={`${appBase(APPS.leasing)}/me`} variant="secondary">Go to Me</LinkButton>}><p>The check starts from a verified address.</p></Banner>}
          {d.identity.canStart && <Button icon={Play} onClick={() => start.mutate(undefined)} disabled={start.isPending}>Start the check</Button>}
          {d.identity.canReport.length > 0 && (
            <>
              <h3>Simulated identity service</h3>
              <p className="button-row">
                {d.identity.canReport.map((s) => <Button key={s.code} icon={ShieldCheck} variant="secondary" disabled={report.isPending} onClick={() => report.mutate(s.code)}>Report: {s.label}</Button>)}
              </p>
            </>
          )}
          <Failed error={start.error ?? report.error} />
        </Card>
        </>
      )}
    </Workspace>
  )
}

function SubmitBlock({ d }: { d: ApplicantWorkspace }) {
  const submit = useSubmitApplication()
  if (d.submittedAtUtc) return <p role="status">Sent on {day(d.submittedAtUtc)}.</p>
  return (
    <>
      <p className="muted">Starting an application and sending it are separate. {d.submitBlocked}</p>
      <Button icon={Send} disabled={!d.canSubmit || submit.isPending} onClick={() => submit.mutate(undefined)}>{submit.isPending ? 'Sending…' : 'Send my application'}</Button>
      <Failed error={submit.error} />
    </>
  )
}

export function ApplicationChecklistPage() {
  const ask = useHelpAboutPictures()
  return (
    <Workspace>
      {(d) => (
        <>
        <Picture id="leasing-tasks" data={taskRingPicture(d.tasks)} points={taskPoints(d.tasks)} onAsk={ask} />
        <Picture id="leasing-due" data={taskRailPicture(d.tasks)} points={[]} onAsk={ask} />
        <Card labelledBy="la-check-h">
          <h2 id="la-check-h">Your checklist</h2>
          <p role="status">{checklistSummary(d.tasks)}</p>
          {!d.details?.applicantType && <Banner kind="info" title="More may appear" action={<LinkButton icon={ListChecks} to={path(APPLICATION_SLUGS.continuity)} variant="secondary">Add your details</LinkButton>}><p>Which documents you need depends on what you tell us about yourself.</p></Banner>}
          <ul className="family-tasks">
            {d.tasks.map((t) => (
              <li key={t.code} id={taskRowId(t.code)} className="family-task">
                <div>
                  <strong>{t.title}</strong>
                  <p className="muted">{t.explain}</p>
                  <p className="muted">{t.note} Owner: {OWNER_WORDS[t.owner] ?? t.owner}. Source: {t.source}.</p>
                </div>
                <div className="family-task__when">
                  <span className={`family-badge family-badge--${taskStatusTone(t.status)}`}>{TASK_LABEL[t.status] ?? t.status}</span>
                  <span>{dueText(t)}</span>
                </div>
              </li>
            ))}
          </ul>
          <SubmitBlock d={d} />
        </Card>
        </>
      )}
    </Workspace>
  )
}

export function SendControl({ doc, choices, party = false }: { doc: ApplicationDocumentData; choices: ApplicationOptionsData; party?: boolean }) {
  const own = useSendDocument()
  const theirs = useSendPartyDocument()
  const send = party ? theirs : own
  const [sample, setSample] = useState(choices.samples[0]?.code ?? '')
  return (
    <div className="form-flow">
      <SelectField label={`Sample for ${doc.title.toLowerCase()}`} value={sample} options={options(choices.samples)} onChange={setSample} />
      <Button icon={Upload} disabled={send.isPending} onClick={() => send.mutate({ requirementCode: doc.requirementCode, sampleCode: sample })}>{send.isPending ? 'Sending…' : 'Send sample'}</Button>
      <Failed error={send.error} />
    </div>
  )
}

export function ReviewControl({ version, choices, party = false }: { version: ApplicationDocumentVersionData; choices: ApplicationOptionsData; party?: boolean }) {
  const own = useReviewDocument()
  const theirs = useReviewPartyDocument()
  const review = party ? theirs : own
  const [reason, setReason] = useState(choices.replaceReasons[0]?.code ?? '')
  return (
    <div className="form-flow">
      <h3>Simulated property review</h3>
      <SelectField label="Reason, if asking again" value={reason} options={options(choices.replaceReasons)} onChange={setReason} />
      <Button icon={Check} variant="secondary" disabled={review.isPending} onClick={() => review.mutate({ documentId: version.id, outcome: 'ACCEPTED', reasonCode: null })}>Report: accepted</Button>
      <Button icon={CircleSlash} variant="secondary" disabled={review.isPending} onClick={() => review.mutate({ documentId: version.id, outcome: 'REPLACE_REQUESTED', reasonCode: reason })}>Report: replace</Button>
      <Failed error={review.error} />
    </div>
  )
}

export function Versions({ doc }: { doc: ApplicationDocumentData }) {
  if (doc.versions.length === 0) return <p className="muted">Nothing sent yet.</p>
  return (
    <ul className="family-tasks">
      {doc.versions.map((v) => (
        <li key={v.id} id={versionRowId(v.id)} className="family-task">
          <div>
            <strong>Version {v.version}</strong>
            <p className="muted">{v.sampleLabel}, reference {v.reference}, sent {day(v.submittedAtUtc)}{v.reviewedAtUtc ? `, reviewed ${day(v.reviewedAtUtc)}` : ''}.</p>
            {v.reason && <p>{v.reason} {v.instructions}</p>}
          </div>
          <span className={`family-badge family-badge--${documentStatusTone(v.status)}`}>{v.statusLabel}</span>
        </li>
      ))}
    </ul>
  )
}

export function ApplicationDocumentsPage() {
  const ask = useHelpAboutPictures()
  return (
    <Workspace>
      {(d) => d.documents.length === 0 ? <Banner kind="info" title="No documents asked for yet"><p>Add your details and the checklist shows what you need.</p></Banner> : (
        <>
          <p className="muted">A document here is a sample picked from a list and a reference. Do not use real documents: no file is uploaded or kept.</p>
          {d.documents.some((x) => x.versions.length > 0) && <Picture id="leasing-documents" data={documentStepsPicture(d.documents)} points={[]} onAsk={ask} />}
          {d.documents.map((doc) => (
            <Card key={doc.requirementCode} labelledBy={`la-doc-${doc.requirementCode}`}>
              <h2 id={`la-doc-${doc.requirementCode}`}>{doc.title}</h2>
              <Versions doc={doc} />
              {doc.canSubmit && <SendControl doc={doc} choices={d.options} />}
              {doc.versions[0]?.canReview && <ReviewControl version={doc.versions[0]} choices={d.options} />}
            </Card>
          ))}
        </>
      )}
    </Workspace>
  )
}

export function ApplicationTimelinePage() {
  const ask = useHelpAboutPictures()
  const report = useReportStatus()
  return (
    <Workspace>
      {(d) => (
        <>
        <Picture id="leasing-timeline" data={statusTimelinePicture(d.timeline)} points={[]} onAsk={ask} />
        <Card labelledBy="la-time-h">
          <div className="family-doc__head">
            <h2 id="la-time-h">Where it stands</h2>
            {d.stage && <span className={`family-badge family-badge--${stageTone(d.stage)}`}>{d.stageLabel}</span>}
          </div>
          <ol className="family-tasks">
            {d.timeline.map((e) => (
              <li key={`${e.status}-${e.observedAtUtc}`} id={eventRowId(e.status, e.observedAtUtc)} className="family-task">
                <div>
                  <strong>{e.label}</strong>
                  <p className="muted">{e.source} said “{e.sourceStatus}”.</p>
                </div>
                <span>Last observed {day(e.observedAtUtc)}</span>
              </li>
            ))}
          </ol>
          {!d.submittedAtUtc && d.open && <SubmitBlock d={d} />}
          {d.canReport.length > 0 && (
            <>
              <h3>Simulated application system</h3>
              <p className="button-row">
                {d.canReport.map((s) => <Button key={s.code} icon={RefreshCw} variant="secondary" disabled={report.isPending} onClick={() => report.mutate(s.code)}>Report: {s.label}</Button>)}
              </p>
              <Failed error={report.error} />
            </>
          )}
        </Card>
        </>
      )}
    </Workspace>
  )
}

function QuestionForm({ d, start }: { d: ApplicantWorkspace; start: string }) {
  const ask = useAskAboutApplication()
  const [topic, setTopic] = useState(start)
  const [note, setNote] = useState('')
  return (
    <Card labelledBy="la-ask-h">
      <h2 id="la-ask-h">Ask the leasing team</h2>
      <div className="form-flow">
        <SelectField label="About" value={topic} options={options(d.options.questionTopics)} onChange={setTopic} />
        <Field label="Note (optional)" hint="No email addresses or links." maxLength={NOTE_LIMIT} value={note} onChange={(e) => setNote(e.target.value)} />
        <Button icon={MessageSquare} disabled={ask.isPending} onClick={() => ask.mutate({ topic, note: note.trim() === '' ? null : note }, { onSuccess: () => setNote('') })}>Send question</Button>
        {ask.isSuccess && <p role="status">Your question was recorded. No reply time is promised.</p>}
        <Failed error={ask.error} />
      </div>
    </Card>
  )
}

export function ApplicationCorrectionsPage() {
  const ask = useHelpAboutPictures()
  return (
    <Workspace>
      {(d) => {
        const open = needsCorrection(d.documents)
        return (
          <>
            {d.documents.length > 0 && <Picture id="leasing-accepted" data={acceptedRingPicture(d.documents)} points={correctionPoints(d.documents)} onAsk={ask} />}
            {open.length === 0 && <Banner kind="success" title="Nothing to correct"><p>No document is waiting for a replacement.</p></Banner>}
            {open.map((doc) => (
              <Card key={doc.requirementCode} labelledBy={`la-fix-${doc.requirementCode}`}>
                <h2 id={`la-fix-${doc.requirementCode}`}>{doc.title}</h2>
                <Versions doc={doc} />
                {doc.canSubmit && <SendControl doc={doc} choices={d.options} />}
              </Card>
            ))}
            <QuestionForm d={d} start="DOCUMENT" />
          </>
        )
      }}
    </Workspace>
  )
}

export function ApplicationMessagesPage() {
  const ask = useHelpAboutPictures()
  return (
    <Workspace>
      {(d) => (
        <>
          <Picture id="leasing-messages" data={messageTimelinePicture(d.messages)} points={[]} onAsk={ask} />
          <Card labelledBy="la-msg-h">
            <h2 id="la-msg-h">Messages</h2>
            {d.messages.length === 0 ? <p className="muted">Nothing yet.</p> : (
              <ul className="family-tasks">
                {d.messages.map((m, i) => (
                  <li key={`${m.createdAtUtc}-${i}`} id={messageRowId(i)} className="family-task">
                    <div>
                      <strong>{m.title}</strong>
                      <p>{m.body}</p>
                      <p className="muted">From {m.from}, {day(m.createdAtUtc)}.</p>
                    </div>
                    <span className={`family-badge family-badge--${m.kind === 'DECISION' ? 'warn' : 'neutral'}`}>{m.kindLabel}</span>
                  </li>
                ))}
              </ul>
            )}
            <p className="muted">A decision comes from the application system. A reminder is automatic and decides nothing.</p>
          </Card>
          <QuestionForm d={d} start="STATUS" />
        </>
      )}
    </Workspace>
  )
}

export function ApplicationTermsPage() {
  return (
    <Workspace open>
      {(d) => (
        <>
          <p className="muted">{d.explanationNote} Wording {d.explanationsVersion}.</p>
          {d.explanations.map((x) => (
            <Card key={x.code} labelledBy={`la-term-${x.code}`}>
              <h2 id={`la-term-${x.code}`}>{x.title}</h2>
              <p>{x.text}</p>
            </Card>
          ))}
          {d.hasApplication && !d.locked && <QuestionForm d={d} start="TERMS" />}
        </>
      )}
    </Workspace>
  )
}
