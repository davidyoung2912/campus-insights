import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { useState } from 'react'
import { useParams } from 'react-router'
import { decideRequest, getDecisionRequest, giveDecisionView, reviewDecision, sendDecisionText, withdrawDecisionRequest } from '../../../shared/api/decisionEndpoints'
import type { DecisionActualRequest, DecisionFigureData, DecisionAskDetail } from '../../../shared/api/types'
import { coordinationProblem } from '../../../shared/coordination/logic/coordination'
import { Banner } from '../../../shared/ui/Banner'
import { Button, LinkButton } from '../../../shared/ui/Button'
import { Card } from '../../../shared/ui/Card'
import { Field, SelectField } from '../../../shared/ui/Field'
import { FlaskConical, Check, ExternalLink, Gavel, MessageCircleQuestion, Send, Trash2 } from '../../../shared/ui/icons'
import { RelatedPages } from '../../../shared/property/RelatedPages'
import { PageHeader } from '../../../shared/ui/PageHeader'
import { PageLoading } from '../../../shared/ui/Skeleton'
import { formatDate } from '../../../shared/widgets/logic/format'
import { HISTORY_LABEL, OUTCOMES, RESPONSE_LABEL, STATUS_LABEL, statusBadge } from '../logic/decisions'
import { figureText, kindLabel } from '../logic/decisionFigures'
import { Picture } from '../../../shared/visual/ui/Picture'
import { useAskAboutMark } from '../../../shared/winston/useAskAboutMark'
import { figureBars, voteGauge } from '../logic/pictures'

/** One decision request: what is asked, what people think, and the choice with its reason. */
export default function DecisionRequestScreen() {
  const { requestId = '' } = useParams()
  const query = useQuery({ queryKey: ['decision-requests', requestId], queryFn: ({ signal }) => getDecisionRequest(requestId, signal) })
  const d = query.data?.data
  return (
    <>
      <PageHeader title={d?.summary.title ?? 'Decision'} subtext={d ? `${d.summary.requesterName} asks ${d.summary.deciderName}` : 'Decision request'} icon={Gavel} back />
      <div className="page">
        {query.isPending && <PageLoading label="Loading the request" />}
        {query.isError && <Banner kind="warning" title="The request could not be loaded"><p>{coordinationProblem(query.error)}</p></Banner>}
        {d && <Request d={d} />}
      </div>
    </>
  )
}

function Request({ d }: { d: DecisionAskDetail }) {
  const client = useQueryClient()
  const id = d.summary.id
  const onAsk = useAskAboutMark('Decision')
  const act = useMutation({
    mutationFn: (run: () => ReturnType<typeof getDecisionRequest>) => run(),
    onSuccess: (r) => {
      client.setQueryData(['decision-requests', id], r)
      void client.invalidateQueries({ queryKey: ['decision-requests'], exact: true })
    },
  })
  const options = d.options.map((o, i) => ({ value: String(i + 1), label: o }))
  const label = (n: number | null | undefined) => (n ? d.options[n - 1] : undefined)
  return (
    <>
      <Card labelledBy="ask-h">
        <h2 id="ask-h">The question</h2>
        <p className="item__meta">
          <span className={`badge ${statusBadge(d.summary.status, d.summary.late)}`}>{STATUS_LABEL[d.summary.status] ?? d.summary.status}</span>
          <span>Needed by {formatDate(d.summary.neededBy)}</span>
          {d.summary.propertyName && <span>{d.summary.propertyName}</span>}
        </p>
        <p>{d.question}</p>
        <ol>{d.options.map((o, i) => <li key={o}>{o}{d.recommendedOption === i + 1 && <span className="badge badge--info"> Recommended</span>}{d.chosenOption === i + 1 && <span className="badge badge--good"> Chosen</span>}<Figures figures={d.figures.filter((f) => f.option === i + 1)} /></li>)}</ol>
        {d.kind && <p className="muted">Kind of decision: {kindLabel(d.kind)}</p>}
        {d.recommendation && <p className="muted">{d.recommendation}</p>}
        {d.reason && <p><strong>{d.decidedByName} decided{d.coveringForName ? `, covering for ${d.coveringForName}` : ''}:</strong> {d.reason}</p>}
        {d.reviewOutcome && <p>Looked back: {OUTCOMES.find((o) => o.value === d.reviewOutcome)?.label}. {d.reviewNote}</p>}
        {!d.reviewOutcome && d.reviewDate && <p className="muted">To be looked at again on {formatDate(d.reviewDate)}.</p>}
        {d.summary.status === 'OPEN' && <RelatedPages pages={[{ to: '/season', label: 'Rehearse in a season', icon: FlaskConical, permission: 'SEASON.PLAY' }]} />}
        {d.caseId && <LinkButton icon={ExternalLink} variant="tertiary" to={`/work/cases/${d.caseId}`}>Open the case</LinkButton>}
      </Card>

      <Picture id="decision-votes" data={voteGauge(d)} onAsk={onAsk} />
      <Picture id="decision-figures" data={figureBars(d)} onAsk={onAsk} />
      {d.views.length > 0 && (
        <Card labelledBy="views-h">
          <h2 id="views-h">{d.summary.isCommittee ? `Votes: ${d.votesIn} of ${d.views.length}, ${d.votesNeeded} needed` : 'Consulted'}</h2>
          <ul className="plain">
            {d.views.map((v) => (
              <li key={v.name}>
                <strong>{v.name}</strong>: {v.response ? `${RESPONSE_LABEL[v.response] ?? v.response}${v.option ? ` (${label(v.option)})` : ''}` : `no view yet, asked by ${formatDate(v.respondBy)}`}{v.note ? `. ${v.note}` : ''}
              </li>
            ))}
          </ul>
        </Card>
      )}

      {d.canRespond && <Respond committee={d.summary.isCommittee} options={options} busy={act.isPending} send={(response, option, note) => act.mutate(() => giveDecisionView(id, response, option, note))} />}
      {d.canDecide && <Decide options={options} recommended={d.recommendedOption} busy={act.isPending} send={(option, reason) => act.mutate(() => decideRequest(id, option, reason))} />}
      {d.cannotDecideReason && <p className="muted">{d.cannotDecideReason}</p>}
      {d.canReturn && <Words title="Return with a question" field="Your question" button="Return it" busy={act.isPending} send={(t) => act.mutate(() => sendDecisionText(id, 'return', t))} />}
      {d.canAnswer && <Words title="Answer the question" field="Your answer" button="Send the answer" busy={act.isPending} send={(t) => act.mutate(() => sendDecisionText(id, 'answer', t))} />}
      {d.canReview && <Review figures={d.figures.filter((f) => f.option === d.chosenOption)} busy={act.isPending} send={(outcome, note, actuals) => act.mutate(() => reviewDecision(id, outcome, note, actuals))} />}
      {act.isError && <Banner kind="danger" title="That was not saved"><p>{coordinationProblem(act.error)}</p></Banner>}

      <Card labelledBy="history-h">
        <h2 id="history-h">History</h2>
        <ul className="plain">{d.history.map((h, i) => <li key={i}>{formatDate(h.atUtc.slice(0, 10))}, {h.byName} {HISTORY_LABEL[h.kind] ?? h.kind}{h.note ? `: ${h.note}` : ''}</li>)}</ul>
        {d.canWithdraw && <Button icon={Trash2} variant="tertiary" disabled={act.isPending} onClick={() => act.mutate(() => withdrawDecisionRequest(id))}>Withdraw the request</Button>}
      </Card>
    </>
  )
}

type Option = { value: string; label: string }

function Respond({ committee, options, busy, send }: { committee: boolean; options: Option[]; busy: boolean; send: (response: string, option: number | undefined, note: string | undefined) => void }) {
  const [choice, setChoice] = useState('')
  const [note, setNote] = useState('')
  const choices = committee
    ? [...options, { value: 'ABSTAIN', label: 'Abstain' }]
    : [{ value: 'AGREE', label: 'I agree with the recommendation' }, { value: 'DISAGREE', label: 'I disagree' }, { value: 'NO_VIEW', label: 'I have no view' }]
  const submit = () => {
    if (!committee) send(choice, undefined, note || undefined)
    else if (choice === 'ABSTAIN') send('ABSTAIN', undefined, note || undefined)
    else send('VOTE', Number(choice), note || undefined)
  }
  return (
    <Card labelledBy="respond-h">
      <h2 id="respond-h">{committee ? 'Your vote' : 'Your view'}</h2>
      <form className="form-flow" onSubmit={(e) => { e.preventDefault(); submit() }} noValidate>
        <SelectField label={committee ? 'Vote for' : 'Your view'} value={choice} emptyLabel="Choose…" options={choices} onChange={setChoice} />
        <Field label="Note (optional)" maxLength={400} value={note} onChange={(e) => setNote(e.target.value)} />
        <Button icon={Send} type="submit" disabled={!choice || busy}>Send</Button>
      </form>
    </Card>
  )
}

function Decide({ options, recommended, busy, send }: { options: Option[]; recommended: number; busy: boolean; send: (option: number, reason: string) => void }) {
  const [option, setOption] = useState(String(recommended))
  const [reason, setReason] = useState('')
  return (
    <Card labelledBy="decide-h">
      <h2 id="decide-h">Decide</h2>
      <form className="form-flow" onSubmit={(e) => { e.preventDefault(); send(Number(option), reason) }} noValidate>
        <SelectField label="Choice" value={option} options={options} onChange={setOption} />
        <Field label="Why" maxLength={600} value={reason} onChange={(e) => setReason(e.target.value)} />
        <Button icon={Check} type="submit" disabled={!reason.trim() || busy}>Record the decision</Button>
      </form>
    </Card>
  )
}

function Words({ title, field, button, busy, send }: { title: string; field: string; button: string; busy: boolean; send: (text: string) => void }) {
  const [text, setText] = useState('')
  return (
    <Card>
      <h2>{title}</h2>
      <form className="form-flow" onSubmit={(e) => { e.preventDefault(); send(text); setText('') }} noValidate>
        <Field label={field} maxLength={400} value={text} onChange={(e) => setText(e.target.value)} />
        <Button icon={MessageCircleQuestion} variant="secondary" type="submit" disabled={!text.trim() || busy}>{button}</Button>
      </form>
    </Card>
  )
}

function Figures({ figures }: { figures: DecisionFigureData[] }) {
  if (figures.length === 0) return null
  return (
    <ul className="plain">
      {figures.map((f) => (
        <li key={f.figureNo} className="muted">
          {f.label}: {figureText(f.projected, f.unit)} projected{f.actual != null && `, ${figureText(f.actual, f.unit)} actual`}. {f.basis}
        </li>
      ))}
    </ul>
  )
}

function Review({ figures, busy, send }: { figures: DecisionFigureData[]; busy: boolean; send: (outcome: string, note: string, actuals: DecisionActualRequest[]) => void }) {
  const [outcome, setOutcome] = useState('')
  const [note, setNote] = useState('')
  const [actual, setActual] = useState<Record<number, string>>({})
  const actuals = () => figures.filter((f) => (actual[f.figureNo] ?? '') !== '').map((f) => ({ figureNo: f.figureNo, actual: Number(actual[f.figureNo]) }))
  return (
    <Card labelledBy="review-h">
      <h2 id="review-h">Did it do what was expected?</h2>
      <form className="form-flow" onSubmit={(e) => { e.preventDefault(); send(outcome, note, actuals()) }} noValidate>
        {figures.map((f) => (
          <Field key={f.figureNo} label={`${f.label}: actual (projected ${figureText(f.projected, f.unit)})`} type="number" value={actual[f.figureNo] ?? ''}
            onChange={(e) => setActual({ ...actual, [f.figureNo]: e.target.value })} />
        ))}
        <SelectField label="Outcome" value={outcome} emptyLabel="Choose…" options={OUTCOMES.map((o) => ({ value: o.value, label: o.label }))} onChange={setOutcome} />
        <Field label="What happened" hint="Describe what you saw; it does not claim the decision caused it." maxLength={400} value={note} onChange={(e) => setNote(e.target.value)} />
        <Button icon={Check} type="submit" disabled={!outcome || !note.trim() || busy}>Save</Button>
      </form>
    </Card>
  )
}
