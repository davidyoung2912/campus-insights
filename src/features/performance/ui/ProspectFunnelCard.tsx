import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { getFunnelWork, getProspectFunnel, markLeadContacted, markQuestionAnswered, recordTourOutcome } from '../../../shared/api/leasingFunnelEndpoints'
import { isApiError } from '../../../shared/api/errors'
import { queryKeys } from '../../../shared/api/queryKeys'
import type { FunnelScorecardData, LeasingFunnelWorkData } from '../../../shared/api/types'
import { useSession } from '../../../shared/auth/useSession'
import { Banner } from '../../../shared/ui/Banner'
import { Button } from '../../../shared/ui/Button'
import { Card } from '../../../shared/ui/Card'
import { Ban, CircleCheck } from '../../../shared/ui/icons'
import { Skeleton } from '../../../shared/ui/Skeleton'
import { Picture } from '../../../shared/visual/ui/Picture'
import { useAskAboutMark } from '../../../shared/winston/useAskAboutMark'
import { waitingPicture, waitingRowId } from '../logic/pictures'
import {
  followUpLabel, funnelSummary, measureCounts, measureValue, moreWaitingNote, scorecardHeading, shortDate, smallSampleNote, workSummary,
} from '../../../domain/leasingFunnel'

const messageOf = (e: unknown) => (isApiError(e) ? e.message : 'That did not work and nothing was changed. Try again.')

function Scorecard({ card }: { card: FunnelScorecardData }) {
  return (
    <li className="card-item">
      <h3>{scorecardHeading(card)}</h3>
      {card.smallSample && <p className="muted">{smallSampleNote}</p>}
      <dl className="crew-measures">
        {card.measures.map((m) => (
          <div key={m.code}>
            <dt>{m.title} <span className="muted">({m.code})</span></dt>
            <dd>
              <strong>{measureValue(m)}</strong> <span className="muted">{measureCounts(m)}</span>
              <span className="muted"> {m.basis}</span>
            </dd>
          </div>
        ))}
      </dl>
    </li>
  )
}

/** Leads and tours waiting for a person. Shown only to someone who may work them (the server says 403 to anyone else). */
function FunnelWork() {
  const userId = useSession()?.user.userId ?? ''
  const onAsk = useAskAboutMark('Waiting for a person')
  const key = queryKeys.work({ userId, persona: null }, 'prospect-funnel-work')
  const qc = useQueryClient()
  const query = useQuery({ queryKey: key, queryFn: ({ signal }) => getFunnelWork(signal), retry: false })
  const onSuccess = async (data: { data: LeasingFunnelWorkData }) => {
    qc.setQueryData(key, data)
    await qc.invalidateQueries({ queryKey: queryKeys.work({ userId, persona: null }, 'prospect-funnel') })
  }
  const contacted = useMutation({ mutationFn: (leadId: string) => markLeadContacted(leadId), onSuccess })
  const answered = useMutation({ mutationFn: (questionId: string) => markQuestionAnswered(questionId), onSuccess })
  const outcome = useMutation({ mutationFn: (v: { bookingId: string; outcome: 'ATTENDED' | 'NO_SHOW' }) => recordTourOutcome(v.bookingId, v.outcome), onSuccess })

  if (query.isError && isApiError(query.error) && query.error.status === 403) return null
  if (query.isPending) return <Skeleton height="4rem" />
  if (query.isError) return <Banner kind="danger" title="The waiting list could not load"><p>{messageOf(query.error)}</p></Banner>
  const w = query.data.data
  const failure = contacted.error ?? answered.error ?? outcome.error
  const busy = contacted.isPending || answered.isPending || outcome.isPending
  return (
    <section aria-labelledby="funnel-work-h">
      <h3 id="funnel-work-h">Waiting for a person</h3>
      <p role="status"><strong>{workSummary(w)}</strong></p>
      <p className="muted">{w.note}</p>
      {failure && <Banner kind="danger" title="That was not saved"><p>{messageOf(failure)}</p></Banner>}
      <Picture id="performance-waiting" data={waitingPicture(w)} onAsk={onAsk} />
      {w.leads.length > 0 && (
        <>
          <h4>New leads</h4>
          <ul className="card-list">
            {w.leads.map((l) => (
              <li key={l.leadId} id={waitingRowId(l.leadId)} className="card-item">
                <p><strong>{l.givenName}</strong> · {l.propertyName} · {shortDate(l.createdAtUtc)} · {followUpLabel(l.followUp)}{l.overdue && <span className="family-badge family-badge--bad"> Past the response time</span>}</p>
                <Button icon={CircleCheck} variant="secondary" disabled={busy} onClick={() => contacted.mutate(l.leadId)}>Mark contacted</Button>
              </li>
            ))}
          </ul>
          {moreWaitingNote(w.leads.length, w.leadsWaiting) && <p className="muted">{moreWaitingNote(w.leads.length, w.leadsWaiting)}</p>}
        </>
      )}
      {w.questions.length > 0 && (
        <>
          <h4>Questions from prospects</h4>
          <ul className="card-list">
            {w.questions.map((q) => (
              <li key={q.questionId} id={waitingRowId(q.questionId)} className="card-item">
                <p><strong>{q.givenName}</strong> · {q.propertyName} · {q.topicLabel} · {shortDate(q.createdAtUtc)} · {followUpLabel(q.followUp)}{q.overdue && <span className="family-badge family-badge--bad"> Past the response time</span>}</p>
                {q.note && <p className="muted">{q.note}</p>}
                <Button icon={CircleCheck} variant="secondary" disabled={busy} onClick={() => answered.mutate(q.questionId)}>Mark answered</Button>
              </li>
            ))}
          </ul>
          {moreWaitingNote(w.questions.length, w.questionsWaiting) && <p className="muted">{moreWaitingNote(w.questions.length, w.questionsWaiting)}</p>}
        </>
      )}
      {w.tours.length > 0 && (
        <>
          <h4>Tours with no outcome</h4>
          <ul className="card-list">
            {w.tours.map((t) => (
              <li key={t.bookingId} id={waitingRowId(t.bookingId)} className="card-item">
                <p><strong>{t.givenName}</strong> · {t.propertyName} · {shortDate(t.slotDate)} at {t.timeLabel}</p>
                <div className="work-actions">
                  <Button icon={CircleCheck} variant="secondary" disabled={busy} onClick={() => outcome.mutate({ bookingId: t.bookingId, outcome: 'ATTENDED' })}>Attended</Button>
                  <Button icon={Ban} variant="secondary" disabled={busy} onClick={() => outcome.mutate({ bookingId: t.bookingId, outcome: 'NO_SHOW' })}>No-show</Button>
                </div>
              </li>
            ))}
          </ul>
          {moreWaitingNote(w.tours.length, w.toursWaiting) && <p className="muted">{moreWaitingNote(w.tours.length, w.toursWaiting)}</p>}
        </>
      )}
    </section>
  )
}

/**
 * Campus Leasing funnel (LSG6) for the property team: from a prospect's first interest to an application hand-off, at the properties the person can see, with the leads and tours that wait for a person.
 * Read only apart from the two records a person with the right permission makes. No email address or number is shown, and every figure is the server's.
 */
export function ProspectFunnelCard() {
  const userId = useSession()?.user.userId ?? ''
  const query = useQuery({ queryKey: queryKeys.work({ userId, persona: null }, 'prospect-funnel'), queryFn: ({ signal }) => getProspectFunnel(signal) })
  if (query.isPending) return <Skeleton height="6rem" />
  if (query.isError) return <Banner kind="danger" title="The prospect funnel could not load"><p>{messageOf(query.error)}</p></Banner>
  const d = query.data.data
  return (
    <Card labelledBy="prospect-funnel-h">
      <h2 id="prospect-funnel-h">Prospect funnel (Campus Leasing)</h2>
      <p role="status"><strong>{funnelSummary(d)}</strong></p>
      <p className="muted">From {d.from} to {d.to}. {d.note}</p>
      <ul className="card-list">
        <Scorecard card={d.overall} />
        {d.properties.map((p) => <Scorecard key={p.propertyId ?? p.name} card={p} />)}
      </ul>
      <FunnelWork />
    </Card>
  )
}
