import { useState } from 'react'
import { Picture } from '../../../shared/visual/ui/Picture'
import { useHelpAboutPictures } from '../../../shared/visual/ui/useHelpAboutPictures'
import { calendarRailPicture, calendarRowId, obligationRingPicture, obligationRowId, submissionStepsPicture } from '../domain/connectPictures'
import { formatDay } from '../domain/familyTasks'
import { countsText, referenceProblem, timingTone, titleProblem, TITLE_MAX, REFERENCE_MAX } from '../../../shared/connect/connectObligations'
import { useConnectObligations, useSubmitConnectEvidence } from '../hooks/useConnectReporting'
import { Banner } from '../../../shared/ui/Banner'
import { Button } from '../../../shared/ui/Button'
import { Field } from '../../../shared/ui/Field'
import { Send } from '../../../shared/ui/icons'
import { Skeleton } from '../../../shared/ui/Skeleton'
import type { ConnectObligationData } from '../../../shared/api/types'
import { useReportRows } from '../../../shared/tools/useReportRows'
import { OBLIGATION_COLUMNS, obligationRows } from '../domain/toolRows'

function EvidenceForm({ agreementId, relationshipId, o }: { agreementId: string; relationshipId: string | undefined; o: ConnectObligationData }) {
  const submit = useSubmitConnectEvidence(agreementId, relationshipId)
  const [title, setTitle] = useState('')
  const [ref, setRef] = useState('')
  const [shown, setShown] = useState(false)
  const titleError = shown ? titleProblem(title) : null
  const refError = shown ? referenceProblem(ref) : null
  return (
    <form
      className="form-flow"
      aria-label={`Submit evidence for ${o.name}`}
      noValidate
      onSubmit={(e) => {
        e.preventDefault()
        setShown(true)
        if (titleProblem(title) || referenceProblem(ref)) return
        submit.mutate({ obligationCode: o.code, title: title.trim(), referenceCode: ref.trim() }, { onSuccess: () => { setTitle(''); setRef(''); setShown(false) } })
      }}
    >
      <Field label="What is it?" maxLength={TITLE_MAX} value={title} onChange={(e) => setTitle(e.target.value)} {...(titleError ? { error: titleError } : {})} />
      <Field label="Reference code of the document" hint="A code for a document you hold, not a link." maxLength={REFERENCE_MAX} value={ref} onChange={(e) => setRef(e.target.value)} {...(refError ? { error: refError } : {})} />
      <Button icon={Send} type="submit" disabled={submit.isPending}>Submit evidence for {o.name}</Button>
      {submit.isError && <Banner kind="danger" title="That was not sent">{submit.error instanceof Error ? submit.error.message : 'Nothing was changed.'}</Banner>}
    </form>
  )
}

/** The obligations register of one agreement: what is due, the evidence submitted and what Campus staff decided, the shared minutes, decisions and remediation steps, and a calendar. */
export function Obligations({ agreementId, relationshipId }: { agreementId: string; relationshipId: string | undefined }) {
  const q = useConnectObligations(agreementId, relationshipId, true)
  const ask = useHelpAboutPictures()
  useReportRows(q.data ? `Obligations for ${q.data.data.agreementCode}` : null, OBLIGATION_COLUMNS, obligationRows(q.data?.data.obligations ?? []))
  if (q.isPending) return <Skeleton height="6rem" />
  if (!q.data) return <p className="muted" role="status">The obligations could not load. Nothing was changed.</p>
  const d = q.data.data
  return (
    <section aria-label={`Obligations for ${d.agreementCode}`}>
      <h4>Obligations</h4>
      <p role="status">{countsText(d.counts)}</p>
      <Picture id={`connect-obligations-${agreementId}`} data={obligationRingPicture(d)} points={[]} onAsk={ask} />
      <Picture id={`connect-submissions-${agreementId}`} data={submissionStepsPicture(d)} points={[]} onAsk={ask} />
      <Picture id={`connect-calendar-${agreementId}`} data={calendarRailPicture(d)} points={[]} onAsk={ask} />

      {d.calendar.length > 0 && (
        <>
          <h5>Calendar</h5>
          <ol className="plain">
            {d.calendar.map((c, i) => (
              <li key={`${c.kind}-${c.date}-${i}`} id={calendarRowId(d.agreementId, i)}>
                {formatDay(c.date)}: {c.title}
                <span className={`badge badge--${timingTone(c.timing as ConnectObligationData['timing'])}`}>{c.timingLabel}</span>
                {c.ownerSide && <span className="muted"> Owner: {c.ownerSide === 'CAMPUS' ? 'Campus' : 'Partner'}.</span>}
              </li>
            ))}
          </ol>
        </>
      )}

      <ul className="plain">
        {d.obligations.map((o) => (
          <li key={o.code} id={obligationRowId(d.agreementId, o.code)}>
            <strong>{o.name}</strong> <span className={`badge badge--${timingTone(o.timing)}`}>{o.timingLabel}</span>
            <br />
            <span className="muted">Due {formatDay(o.dueDate)}. {o.isComplete ? 'Complete, with its evidence.' : 'Not complete yet: it needs its evidence too.'}</span>
            {o.submissions.length > 0 && (
              <ul className="plain">
                {o.submissions.map((s) => (
                  <li key={s.id}>
                    {s.title} ({s.referenceCode}): {s.statusLabel}, submitted {formatDay(s.submittedOn)}
                    {s.reviewedOn ? `, reviewed ${formatDay(s.reviewedOn)}` : ''}.{s.returnReason ? ` Reason: ${s.returnReason}.` : ''}
                  </li>
                ))}
              </ul>
            )}
            {o.canSubmitEvidence && <EvidenceForm agreementId={agreementId} relationshipId={relationshipId} o={o} />}
            {!o.canSubmitEvidence && o.submitBlockedReason && !o.isComplete && <p className="muted">{o.submitBlockedReason}</p>}
          </li>
        ))}
      </ul>

      {d.records.length > 0 && (
        <>
          <h5>Minutes, decisions and remediation</h5>
          <ul className="plain">
            {d.records.map((k) => (
              <li key={k.id}>
                <strong>{k.title}</strong> ({k.kindTitle}, owner {k.ownerTitle}) <span className={`badge badge--${timingTone(k.timing)}`}>{k.timingLabel}</span>
                <br />
                <span className="muted">
                  {k.dueDate ? `Due ${formatDay(k.dueDate)}. ` : ''}
                  {k.obligationCode ? `About ${k.obligationCode}. ` : ''}
                  {k.note ?? ''}
                </span>
              </li>
            ))}
          </ul>
        </>
      )}
      <p className="muted">{d.note}</p>
    </section>
  )
}
