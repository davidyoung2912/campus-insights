import { useState } from 'react'
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { decideCrewReview, getCrewReviews } from '../../../shared/api/crewEndpoints'
import { isApiError } from '../../../shared/api/errors'
import { ThreadToggle } from '../../../shared/threads/ui/ThreadPanel'
import { queryKeys } from '../../../shared/api/queryKeys'
import type { CrewReviewItemData, CrewReviewQueueData } from '../../../shared/api/types'
import { useSession } from '../../../shared/auth/useSession'
import { Banner } from '../../../shared/ui/Banner'
import { Button } from '../../../shared/ui/Button'
import { Card } from '../../../shared/ui/Card'
import { Dialog } from '../../../shared/ui/Dialog'
import { SelectField } from '../../../shared/ui/Field'
import { CircleCheck, ClipboardCheck, HardHat, RotateCcw, X } from '../../../shared/ui/icons'
import { PageHeader } from '../../../shared/ui/PageHeader'
import { PageLoading } from '../../../shared/ui/Skeleton'
import { CrewPerformanceCard } from './CrewPerformanceCard'
import { TurnCrewsCard } from './TurnCrewsCard'
import {
  DECISIONS, checklistSummary, decisionSchema, decisionServerErrors, decisionTone, hoursText, picturesText, placeText, queueSummary, reasonsFor, waitingText,
} from '../logic/crewReview'
import { Picture } from '../../../shared/visual/ui/Picture'
import { useAskAboutMark } from '../../../shared/winston/useAskAboutMark'
import { checklistPicture } from '../logic/pictures'

const messageOf = (e: unknown) => (isApiError(e) ? e.message : 'That did not work and nothing was changed. Try again.')

function useReviewKey() {
  const userId = useSession()?.user.userId ?? ''
  return queryKeys.work({ userId, persona: null }, 'crew-review')
}

function useCrewReviews() {
  const key = useReviewKey()
  const qc = useQueryClient()
  const query = useQuery({ queryKey: key, queryFn: ({ signal }) => getCrewReviews(signal) })
  const decide = useMutation({
    mutationFn: (v: { jobId: string; decision: string; reasonCode: string | null }) => decideCrewReview(v.jobId, v.decision, v.reasonCode),
    onSuccess: (data) => qc.setQueryData(key, data),
  })
  return { query, decide }
}

function Facts({ j }: { j: CrewReviewItemData }) {
  return (
    <ul className="notes">
      <li>{checklistSummary(j.checklistDone, j.checklistTotal)}</li>
      <li>{hoursText(j.labourHours)}{j.materialLines > 0 ? ` · ${j.materialLines} material ${j.materialLines === 1 ? 'line' : 'lines'}` : ''}</li>
      <li>Pictures: {picturesText(j.pictures)}</li>
      {j.reworkRounds > 0 && <li>Sent back {j.reworkRounds} {j.reworkRounds === 1 ? 'time' : 'times'} already.</li>}
    </ul>
  )
}

function Item({ j, onDecide }: { j: CrewReviewItemData; onDecide?: (j: CrewReviewItemData) => void }) {
  return (
    <li className="card-item" id={`crew-job-${j.jobId}`}>
      <p>
        <strong>{j.workOrderCode}</strong> · {placeText(j)} · {j.categoryTitle}
      </p>
      <p>{j.summary}</p>
      <p className="muted">{j.companyName}</p>
      <p>
        <span className={`family-badge family-badge--${j.state === 'AWAITING' ? (j.late ? 'bad' : 'warn') : decisionTone(j.lastDecision)}`}>
          {j.state === 'AWAITING' ? (j.late ? 'Late' : 'Waiting') : j.stateLabel}
        </span>
        {j.state === 'AWAITING' && <span className="muted"> {waitingText(j.daysWaiting)}.</span>}
        {j.lastReasonTitle && j.state !== 'AWAITING' && <span className="muted"> {j.lastReasonTitle}.</span>}
      </p>
      <Facts j={j} />
      <ThreadToggle subjectType="CREW_JOB" subjectId={j.jobId} />
      {onDecide && j.state === 'AWAITING' && (
        j.canDecide
          ? <Button icon={ClipboardCheck} variant="secondary" onClick={() => onDecide(j)}>Review this job</Button>
          : <p className="muted">{j.decideBlock}</p>
      )}
    </li>
  )
}

function Group({ title, empty, items, onDecide }: { title: string; empty: string; items: readonly CrewReviewItemData[]; onDecide?: (j: CrewReviewItemData) => void }) {
  return (
    <Card>
      <h3>{title}</h3>
      {items.length === 0 ? <p className="muted">{empty}</p> : <ul className="card-list">{items.map((j) => <Item key={j.jobId} j={j} {...(onDecide ? { onDecide } : {})} />)}</ul>}
    </Card>
  )
}

function DecideDialog({ j, d, busy, error, onSubmit, onClose }: {
  j: CrewReviewItemData; d: CrewReviewQueueData; busy: boolean; error: unknown; onSubmit: (decision: string, reasonCode: string | null) => void; onClose: () => void
}) {
  const [decision, setDecision] = useState('ACCEPTED')
  const [reason, setReason] = useState('')
  const [errors, setErrors] = useState<Record<string, string>>({})
  const fromServer = error && isApiError(error) ? decisionServerErrors(error.fieldErrors) : {}
  const shown = { ...fromServer, ...errors }
  const reasons = reasonsFor(decision, d.reworkReasons, d.rejectReasons)
  const reworkClosed = j.reworkRounds >= d.maxReworkRounds
  const options = DECISIONS.filter((o) => !(o.value === 'REWORK' && reworkClosed))
  const submit = () => {
    const r = decisionSchema.safeParse({ decision, reasonCode: reason })
    if (!r.success) {
      const next: Record<string, string> = {}
      for (const i of r.error.issues) next[String(i.path[0])] ??= i.message
      setErrors(next)
      return
    }
    setErrors({})
    onSubmit(decision, decision === 'ACCEPTED' ? null : reason)
  }
  return (
    <Dialog title={`Review ${j.workOrderCode}`} subtext={`${placeText(j)} · ${j.companyName}`} icon={ClipboardCheck} onClose={onClose}>
      <form className="form-flow" onSubmit={(e) => { e.preventDefault(); submit() }}>
        <p>{j.summary}</p>
        <Facts j={j} />
        <SelectField label="Decision" value={decision} options={options.map((o) => ({ value: o.value, label: o.label }))} onChange={(v) => { setDecision(v); setReason(''); setErrors({}) }} />
        {decision !== 'ACCEPTED' && (
          <SelectField label="Reason" value={reason} emptyLabel="Choose the reason" options={reasons.map((r) => ({ value: r.code, label: r.title }))} onChange={setReason} />
        )}
        {shown.reasonCode && <p role="alert" className="field__error">{shown.reasonCode}</p>}
        {shown.decision && <p role="alert" className="field__error">{shown.decision}</p>}
        {reworkClosed && <p className="muted">This job has already been sent back {d.maxReworkRounds} times, so it can only be accepted or rejected.</p>}
        {error && !isApiError(error) ? <p role="alert" className="field__error">{messageOf(error)}</p> : null}
        {error && isApiError(error) && Object.keys(fromServer).length === 0 ? <Banner kind="warning" title="That did not work"><p>{error.message}</p></Banner> : null}
        <div className="work-actions">
          <Button icon={decision === 'ACCEPTED' ? CircleCheck : decision === 'REWORK' ? RotateCcw : X} type="submit" disabled={busy}>
            {decision === 'ACCEPTED' ? 'Accept the job' : decision === 'REWORK' ? 'Send back' : 'Reject the job'}
          </Button>
        </div>
      </form>
    </Dialog>
  )
}

/**
 * Campus Crew completion review (CRW4): the property team's queue of work vendors have handed over. Accept it, send it back for rework or reject it, each with a fixed reason. Who may decide,
 * the reasons and the rework limit are the server's; this screen only draws them. No worker, resident or contact is shown, and a decision never changes the work order itself.
 */
export default function CrewReviewScreen() {
  const { query, decide } = useCrewReviews()
  const [open, setOpen] = useState<CrewReviewItemData | null>(null)
  const d = query.data?.data
  const onAsk = useAskAboutMark('Crew review')
  return (
    <>
      <PageHeader title="Crew review" subtext="Finished vendor work waiting for the property" icon={HardHat} back />
      <div className="page">
        {query.isPending && <PageLoading label="Loading the review queue" />}
        {query.isError && <Banner kind="danger" title="The review queue could not load"><p>{messageOf(query.error)}</p></Banner>}
        {d && (
          <>
            <Card>
              <p><strong>{queueSummary(d.awaiting.length, d.awaiting.filter((j) => j.late).length, d.withVendor.length)}</strong></p>
              <p className="muted">{d.note}</p>
              {!d.canWork && <p className="muted">You can read this queue. Deciding needs the right to run turns and maintenance.</p>}
            </Card>
            <Picture id="crew-checklists" data={checklistPicture(d)} onAsk={onAsk} />
            <Group title="Waiting for review" empty="Nothing is waiting for your review." items={d.awaiting} onDecide={(j) => { decide.reset(); setOpen(j) }} />
            <Group title="Sent back to the vendor" empty="No job is with a vendor for rework." items={d.withVendor} />
            <Group title="Recent decisions" empty="No decisions yet." items={d.decided} />
            <TurnCrewsCard />
            <CrewPerformanceCard />
            {open && (
              <DecideDialog
                j={open}
                d={d}
                busy={decide.isPending}
                error={decide.error}
                onClose={() => setOpen(null)}
                onSubmit={(decision, reasonCode) => decide.mutate({ jobId: open.jobId, decision, reasonCode }, { onSuccess: () => setOpen(null) })}
              />
            )}
          </>
        )}
      </div>
    </>
  )
}

