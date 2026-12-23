import { useState } from 'react'
import { useForm, useWatch } from 'react-hook-form'
import { Picture } from '../../../shared/visual/ui/Picture'
import { useHelpAboutPictures } from '../../../shared/visual/ui/useHelpAboutPictures'
import { jobCalendarPicture, jobPoints, jobRowId, jobSplitPicture } from '../domain/crewMorePictures'
import { zodResolver } from '@hookform/resolvers/zod'
import { isApiError } from '../../../shared/api/errors'
import type { CrewAssignableWorkerData, CrewChoiceData, CrewJobData, CrewJobsData } from '../../../shared/api/types'
import { Banner } from '../../../shared/ui/Banner'
import { Button } from '../../../shared/ui/Button'
import { Card } from '../../../shared/ui/Card'
import { Dialog } from '../../../shared/ui/Dialog'
import { ErrorSummary, Field, SelectField } from '../../../shared/ui/Field'
import { Ban, CircleCheck, ClipboardCheck, ListChecks, MessageCircleQuestion, Send, UserPlus, Wrench, X } from '../../../shared/ui/icons'
import { Skeleton } from '../../../shared/ui/Skeleton'
import { workButtonLabel } from '../domain/crewField'
import { assigneeText, jobTone, MAX_NOTE, offerText, orderJobs, placeText, queueSummary, questionSchema, questionServerErrors, type QuestionValues } from '../domain/crewJobs'
import { formatDay } from '../domain/familyTasks'
import { useConstituent } from '../hooks/constituentContext'
import { useCrewJobActions, useCrewJobs } from '../hooks/useCrewJobs'
import { useReportRows } from '../../../shared/tools/useReportRows'
import { JOB_COLUMNS, jobRows } from '../domain/toolRows'
import { CrewFieldDialog } from './CrewField'

type Mode = { kind: 'decline' | 'assign' | 'ask' | 'record'; job: CrewJobData }

const messageOf = (e: unknown) => (isApiError(e) ? e.message : 'That did not work and nothing was changed. Try again.')

function DeclineDialog({ job, reasons, busy, error, onClose, onConfirm }: { job: CrewJobData; reasons: readonly CrewChoiceData[]; busy: boolean; error: string; onClose: () => void; onConfirm: (code: string) => void }) {
  const [code, setCode] = useState('')
  return (
    <Dialog title="Decline this job" subtext={placeText(job)} icon={Ban} onClose={onClose} compact>
      <p>The property team is told your reason. Declining does not change the work order.</p>
      <SelectField label="Reason" value={code} emptyLabel="Choose a reason" options={reasons.map((r) => ({ value: r.code, label: r.title }))} onChange={setCode} />
      {error && <Banner kind="warning" title="That did not work"><p>{error}</p></Banner>}
      <p className="row">
        <Button icon={Ban} disabled={busy || !code} onClick={() => onConfirm(code)}>{busy ? 'Declining…' : 'Decline job'}</Button>
        <Button icon={X} variant="secondary" onClick={onClose}>Cancel</Button>
      </p>
    </Dialog>
  )
}

function AssignDialog({ job, workers, busy, error, onClose, onConfirm }: { job: CrewJobData; workers: readonly CrewAssignableWorkerData[]; busy: boolean; error: string; onClose: () => void; onConfirm: (id: string) => void }) {
  const [id, setId] = useState(job.assignedToId ?? '')
  return (
    <Dialog title="Assign this job" subtext={placeText(job)} icon={UserPlus} onClose={onClose} compact>
      {workers.length === 0 ? <p>No one in your company can be offered work right now.</p> : (
        <SelectField label="Worker" value={id} emptyLabel="Choose a worker" options={workers.map((w) => ({ value: w.id, label: `${w.givenName}, ${w.roleName.toLowerCase()}` }))} onChange={setId} />
      )}
      {error && <Banner kind="warning" title="That did not work"><p>{error}</p></Banner>}
      <p className="row">
        <Button icon={UserPlus} disabled={busy || !id} onClick={() => onConfirm(id)}>{busy ? 'Assigning…' : 'Assign'}</Button>
        <Button icon={X} variant="secondary" onClick={onClose}>Cancel</Button>
      </p>
    </Dialog>
  )
}

function AskDialog({ job, topics, busy, serverError, onClose, onSend }: {
  job: CrewJobData; topics: readonly CrewChoiceData[]; busy: boolean; serverError: unknown; onClose: () => void; onSend: (v: QuestionValues, fail: (f: 'topic' | 'note', m: string) => void) => void
}) {
  const { register, handleSubmit, setError, control, setValue, formState: { errors } } = useForm<QuestionValues>({ resolver: zodResolver(questionSchema), defaultValues: { topic: '', note: '' } })
  const topic = useWatch({ control, name: 'topic' })
  const problems = [errors.topic?.message, errors.note?.message].filter((x): x is string => !!x)
  const general = serverError && !(isApiError(serverError) && serverError.code === 'invalid') ? messageOf(serverError) : ''
  return (
    <Dialog title="Ask the property team" subtext={placeText(job)} icon={MessageCircleQuestion} onClose={onClose} compact>
      <form onSubmit={(e) => void handleSubmit((v) => onSend(v, (f, m) => setError(f, { message: m })))(e)} noValidate>
        <ErrorSummary title="Please fix the following" errors={[...problems, ...(general ? [general] : [])]} />
        <SelectField label="What is it about?" value={topic} emptyLabel="Choose a topic" options={topics.map((t) => ({ value: t.code, label: t.title }))} onChange={(v) => setValue('topic', v, { shouldValidate: true })} />
        <Field label="Note (optional)" hint={`Up to ${MAX_NOTE} characters. Leave out emails and phone numbers.`} autoComplete="off" maxLength={MAX_NOTE} error={errors.note?.message} {...register('note')} />
        <p className="row">
          <Button icon={Send} type="submit" disabled={busy}>{busy ? 'Sending…' : 'Send question'}</Button>
          <Button icon={X} variant="secondary" onClick={onClose}>Cancel</Button>
        </p>
      </form>
    </Dialog>
  )
}

const RECORD_KINDS = [{ value: 'TREATMENT', label: 'The unit was treated' }, { value: 'FURNITURE_ORDER', label: 'Something needs replacing' }, { value: 'PART_USED', label: 'A part was used' }, { value: 'DOOR_REPAIR', label: 'A door or lock was repaired' }]

function RecordDialog({ job, busy, error, onClose, onSend }: { job: CrewJobData; busy: boolean; error: string; onClose: () => void; onSend: (kind: string, note: string) => void }) {
  const [kind, setKind] = useState('')
  const [note, setNote] = useState('')
  return (
    <Dialog title="Record on the unit" subtext={placeText(job)} icon={ClipboardCheck} onClose={onClose} compact>
      <p>The property office sees this and closes it. It does not change the work order.</p>
      <SelectField label="What happened?" value={kind} emptyLabel="Choose one" options={RECORD_KINDS} onChange={setKind} />
      <Field label="Details" hint="Up to 200 characters. Leave out names, emails and phone numbers." autoComplete="off" maxLength={200} value={note} onChange={(e) => setNote(e.target.value)} />
      {error && <Banner kind="warning" title="That did not work"><p>{error}</p></Banner>}
      <p className="row">
        <Button icon={Send} disabled={busy || !kind || !note.trim()} onClick={() => onSend(kind, note.trim())}>{busy ? 'Saving…' : 'Record'}</Button>
        <Button icon={X} variant="secondary" onClick={onClose}>Cancel</Button>
      </p>
    </Dialog>
  )
}

function JobCard({ job, onMode, onAccept, onWork, busy }: { job: CrewJobData; onMode: (m: Mode) => void; onAccept: (id: string) => void; onWork: (j: CrewJobData) => void; busy: boolean }) {
  const work = workButtonLabel(job)
  return (
    <li id={jobRowId(job.id)} className="family-task crew-job">
      <div>
        <strong>{placeText(job)}</strong>
        <p>{job.categoryTitle}: {job.summary}</p>
        <p className="muted">{job.workOrderCode}, {job.priorityCode.toLowerCase()} priority. {formatDay(job.windowDate)}, {job.windowLabel.toLowerCase()}. {assigneeText(job)}.</p>
        {job.acceptBlock && <p className="muted" role="note">{job.acceptBlock}</p>}
        {job.messages.length > 0 && (
          <ul className="crew-job__messages" aria-label="Questions and replies">
            {job.messages.map((m) => (
              <li key={`${m.sentAtUtc}-${m.side}`}>
                <strong>{m.senderGivenName}</strong> <span className="muted">({m.side === 'PROPERTY' ? 'property team' : 'your company'}, {m.topicTitle.toLowerCase()}, {formatDay(m.sentAtUtc.slice(0, 10))})</span>
                {m.note && <p>{m.note}</p>}
              </li>
            ))}
          </ul>
        )}
        {job.replyNote && <p className="muted" role="status">{job.replyNote}</p>}
      </div>
      <div className="family-task__when">
        <span className={`family-badge family-badge--${jobTone(job.state)}`}>{job.stateLabel}</span>
        <span>{offerText(job, formatDay)}</span>
        {job.state === 'ACCEPTED' && job.fieldState !== 'NOT_STARTED' && <span>{job.fieldLabel}</span>}
        <span className="row">
          {job.state === 'OFFERED' && <Button icon={CircleCheck} disabled={busy || !job.canAccept} onClick={() => onAccept(job.id)}>Accept</Button>}
          {job.canDecline && <Button icon={Ban} variant="secondary" disabled={busy} onClick={() => onMode({ kind: 'decline', job })}>Decline</Button>}
          {work && <Button icon={Wrench} disabled={busy} onClick={() => onWork(job)}>{work}</Button>}
          {job.canAssign && <Button icon={UserPlus} variant="secondary" disabled={busy} onClick={() => onMode({ kind: 'assign', job })}>Assign</Button>}
          {job.state === 'ACCEPTED' && job.unitCode && <Button icon={ClipboardCheck} variant="secondary" disabled={busy} onClick={() => onMode({ kind: 'record', job })}>Record on unit</Button>}
          {job.canAsk && <Button icon={MessageCircleQuestion} variant="secondary" disabled={busy} onClick={() => onMode({ kind: 'ask', job })}>Ask a question</Button>}
        </span>
      </div>
    </li>
  )
}

function Queue({ d, relationshipId }: { d: CrewJobsData; relationshipId: string | undefined }) {
  const actions = useCrewJobActions(relationshipId)
  const [mode, setMode] = useState<Mode | null>(null)
  const [working, setWorking] = useState<CrewJobData | null>(null)
  const busy = actions.accept.isPending || actions.decline.isPending || actions.assign.isPending || actions.ask.isPending || actions.record.isPending
  const close = () => { setMode(null); actions.decline.reset(); actions.assign.reset(); actions.ask.reset(); actions.record.reset() }
  const acceptError = actions.accept.isError ? messageOf(actions.accept.error) : ''
  const ask = useHelpAboutPictures()
  useReportRows('Assigned jobs', JOB_COLUMNS, jobRows(d.jobs))
  const accept = (id: string) => { actions.accept.reset(); actions.accept.mutate(id) }
  // The same buttons the job's row carries, on the calendar's detail card.
  const act = (markId: string) => {
    const job = d.jobs.find((j) => j.id === markId)
    const work = job && workButtonLabel(job)
    if (!job || (job.state !== 'OFFERED' && !work)) return null
    return (
      <>
        {job.state === 'OFFERED' && <Button icon={CircleCheck} className="btn--small" disabled={busy || !job.canAccept} onClick={() => accept(job.id)}>Accept</Button>}
        {work && <Button icon={Wrench} className="btn--small" disabled={busy} onClick={() => setWorking(job)}>{work}</Button>}
      </>
    )
  }
  return (
    <>
    {d.jobs.length > 0 && <Picture id="crew-queue-calendar" data={jobCalendarPicture(d)} points={jobPoints(d)} action={(m) => act(m.id)} onAsk={ask} />}
    {d.jobs.length > 0 && <Picture id="crew-queue-states" data={jobSplitPicture(d)} points={[]} onAsk={ask} />}
    <Card labelledBy="crew-jobs-h">
      <h2 id="crew-jobs-h">Assigned jobs</h2>
      <p role="status">{queueSummary(d)}</p>
      <p className="muted">As of {formatDay(d.asOfDate)}. You are signed in as {d.roleName.toLowerCase()}.</p>
      {!d.canBeOffered && d.blockReason && <Banner kind="warning" title="No new work can be accepted"><p>{d.blockReason}</p></Banner>}
      {acceptError && <Banner kind="warning" title="That did not work"><p>{acceptError}</p></Banner>}
      {d.jobs.length > 0 && (
        <ul className="family-tasks">
          {orderJobs(d.jobs).map((j) => <JobCard key={j.id} job={j} busy={busy} onMode={(m) => { actions.accept.reset(); setMode(m) }} onAccept={accept} onWork={setWorking} />)}
        </ul>
      )}
      <p className="muted">{d.note}</p>
      {working && <CrewFieldDialog job={working} relationshipId={relationshipId} onClose={() => setWorking(null)} />}
      {mode?.kind === 'decline' && (
        <DeclineDialog job={mode.job} reasons={d.declineReasons} busy={actions.decline.isPending} error={actions.decline.isError ? messageOf(actions.decline.error) : ''} onClose={close}
          onConfirm={(code) => actions.decline.mutate({ jobId: mode.job.id, reasonCode: code }, { onSuccess: close })} />
      )}
      {mode?.kind === 'assign' && (
        <AssignDialog job={mode.job} workers={d.assignableWorkers} busy={actions.assign.isPending} error={actions.assign.isError ? messageOf(actions.assign.error) : ''} onClose={close}
          onConfirm={(id) => actions.assign.mutate({ jobId: mode.job.id, workerId: id }, { onSuccess: close })} />
      )}
      {actions.record.isSuccess && <p role="status" className="muted">Recorded for the property office.</p>}
      {mode?.kind === 'record' && (
        <RecordDialog job={mode.job} busy={actions.record.isPending} error={actions.record.isError ? messageOf(actions.record.error) : ''} onClose={close}
          onSend={(kind, note) => actions.record.mutate({ jobId: mode.job.id, kind, note }, { onSuccess: () => setMode(null) })} />
      )}
      {mode?.kind === 'ask' && (
        <AskDialog job={mode.job} topics={d.questions} busy={actions.ask.isPending} serverError={actions.ask.error} onClose={close}
          onSend={(v, fail) => actions.ask.mutate({ jobId: mode.job.id, topic: v.topic, note: v.note.length > 0 ? v.note : null }, {
            onSuccess: close,
            onError: (e) => { for (const [f, m] of Object.entries(questionServerErrors(isApiError(e) ? e.fieldErrors : undefined))) fail(f as 'topic' | 'note', m) },
          })} />
      )}
    </Card>
    </>
  )
}

/** Campus Crew, Jobs: the jobs offered to the person's company (a technician sees only their own), with accept, decline, assign and a question for the property team. */
export function CrewQueuePage() {
  const { me } = useConstituent()
  const relationshipId = me?.relationship.id
  const query = useCrewJobs(relationshipId)
  if (!query.data) {
    if (query.isPending) return <Skeleton height="8rem" />
    return (
      <Banner kind="warning" title="Your jobs could not load" action={<Button icon={ListChecks} variant="secondary" onClick={() => void query.refetch()}>Try again</Button>}>
        <p>{isApiError(query.error) && query.error.code === 'forbidden' ? 'Your relationship does not include these pages.' : 'The server could not be reached. Nothing was changed.'}</p>
      </Banner>
    )
  }
  return <Queue d={query.data.data} relationshipId={relationshipId} />
}
