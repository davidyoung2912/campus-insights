import { useState } from 'react'
import { useQuery } from '@tanstack/react-query'
import { answerRequest, askForInformation, claimAction, decideHandoff, getFollowThrough, offerHandoff, setActionMeasure, setActionTeam } from '../../../shared/api/expansionEndpoints'
import { queryKeys } from '../../../shared/api/queryKeys'
import type { InfoRequestData } from '../../../shared/api/types'
import { saveProblem } from '../../../shared/property/saveProblem'
import { Banner } from '../../../shared/ui/Banner'
import { Button } from '../../../shared/ui/Button'
import { Card } from '../../../shared/ui/Card'
import { Field, SelectField } from '../../../shared/ui/Field'
import { Check, MessageCircleQuestion, RotateCcw, Send, Target, Users } from '../../../shared/ui/icons'
import { useWorkspace } from '../../../shared/workspace/useWorkspace'
import { useAssignees, useWorkMutation } from '../hooks/useWork'
import { MEASURES, measureText, TEAMS, teamLabel } from '../logic/collaborationModel'

/** Following an action through: what changed after it, handing it on, questions about it and team queues. */
export function FollowThrough({ actionId, propertyId, closed }: { actionId: string; propertyId: string | undefined; closed: boolean }) {
  const { owner } = useWorkspace()
  const query = useQuery({ queryKey: queryKeys.work(owner, 'follow-through', { id: actionId }), queryFn: ({ signal }) => getFollowThrough(actionId, signal), enabled: !!propertyId })
  const save = useWorkMutation((write: () => Promise<unknown>) => write())
  const people = useAssignees(propertyId ?? '')
  const [measure, setMeasure] = useState('')
  const [to, setTo] = useState('')
  const [note, setNote] = useState('')
  const [of, setOf] = useState('')
  const [question, setQuestion] = useState('')
  const [team, setTeam] = useState('')
  if (!propertyId || query.isPending) return null
  if (query.isError) return <Banner kind="warning" title="Follow-through could not be loaded"><p>{saveProblem(query.error)}</p></Banner>
  const d = query.data.data
  const options = (people.data?.data ?? []).map((p) => ({ value: p.userId, label: p.displayName }))
  const run = (write: () => Promise<unknown>, done?: () => void) => save.mutate(write, { onSuccess: done })
  return (
    <>
      {save.isError && <Banner kind="danger" title="That was not saved"><p>{saveProblem(save.error)}</p></Banner>}
      <Card>
        <h2>Result</h2>
        {d.measure ? (
          <>
            <dl className="facts">
              <dt>Measure</dt><dd>{d.measure.label}</dd>
              <dt>At the start</dt><dd>{measureText(d.measure.baseline, d.measure.unit)}</dd>
              <dt>After 30 days</dt><dd>{measureText(d.measure.after30, d.measure.unit)}</dd>
              <dt>After 90 days</dt><dd>{measureText(d.measure.after90, d.measure.unit)}</dd>
            </dl>
            <p className="muted">This is the change seen after the action, not proof that the action caused it.</p>
          </>
        ) : !closed ? (
          <div className="form-flow">
            <SelectField label="Measure to follow" value={measure} emptyLabel="Choose…" options={MEASURES} onChange={setMeasure} />
            <p className="muted">Today’s value is kept as the start. The choice cannot be changed afterwards.</p>
            <Button icon={Target} variant="secondary" disabled={!measure || save.isPending} onClick={() => run(() => setActionMeasure(actionId, measure))}>Follow it</Button>
          </div>
        ) : <p className="muted">No measure was chosen.</p>}
      </Card>
      <Card>
        <h2>Hand it on</h2>
        {d.teamRoleCode && <p>Team: <strong>{teamLabel(d.teamRoleCode)}</strong></p>}
        {d.canClaim && <div className="work-actions"><Button icon={Check} disabled={save.isPending} onClick={() => run(() => claimAction(actionId))}>Take this action</Button></div>}
        <ul className="notes">
          {d.handoffs.map((h) => (
            <li key={h.handoffId} className="item">
              <p>{h.fromName} to {h.toName} <span className="badge badge--neutral">{h.statusCode.toLowerCase()}</span></p>
              {h.note && <p className="item__meta">{h.note}</p>}
              {h.canDecide && (
                <div className="work-actions">
                  <Button icon={Check} disabled={save.isPending} onClick={() => run(() => decideHandoff(h.handoffId, true))}>Accept</Button>
                  <Button icon={RotateCcw} variant="secondary" disabled={save.isPending} onClick={() => run(() => decideHandoff(h.handoffId, false))}>Return</Button>
                </div>
              )}
            </li>
          ))}
        </ul>
        {d.canHandOff && (
          <div className="form-flow">
            <SelectField label="Hand to" value={to} emptyLabel="Choose…" options={options} onChange={setTo} />
            <Field label="Note (optional)" maxLength={300} value={note} onChange={(e) => setNote(e.target.value)} />
            <Button icon={Send} variant="secondary" disabled={!to || save.isPending} onClick={() => run(() => offerHandoff(actionId, to, note.trim() || undefined), () => { setTo(''); setNote('') })}>Offer hand-off</Button>
          </div>
        )}
        {!closed && (
          <div className="form-flow">
            <SelectField label="Or put it in a team queue" value={team} emptyLabel="Choose a team…" options={TEAMS} onChange={setTeam} />
            <p className="muted">It has no owner until someone in that team takes it.</p>
            <Button icon={Users} variant="secondary" disabled={!team || save.isPending} onClick={() => run(() => setActionTeam(actionId, team), () => setTeam(''))}>Send to team</Button>
          </div>
        )}
      </Card>
      <Card>
        <h2>Questions</h2>
        <ul className="notes">{d.requests.map((r) => <QuestionRow key={r.requestId} r={r} busy={save.isPending} onAnswer={(a) => run(() => answerRequest(r.requestId, a))} />)}</ul>
        <form className="form-flow" onSubmit={(e) => { e.preventDefault(); const q = question.trim(); if (of && q) run(() => askForInformation(actionId, of, q), () => setQuestion('')) }}>
          <SelectField label="Ask" value={of} emptyLabel="Choose…" options={options} onChange={setOf} />
          <Field label="Question" maxLength={500} value={question} onChange={(e) => setQuestion(e.target.value)} />
          <Button icon={MessageCircleQuestion} variant="secondary" type="submit" disabled={!of || !question.trim() || save.isPending}>Ask</Button>
        </form>
      </Card>
    </>
  )
}

function QuestionRow({ r, busy, onAnswer }: { r: InfoRequestData; busy: boolean; onAnswer: (answer: string) => void }) {
  const [answer, setAnswer] = useState('')
  return (
    <li className="item">
      <p><strong>{r.question}</strong></p>
      <p className="item__meta">{r.askedByName} asked {r.askedOfName} · {r.createdAtUtc.slice(0, 10)}</p>
      {r.answer ? <p>{r.answer}</p> : !r.canAnswer && <p className="muted">Waiting for an answer.</p>}
      {r.canAnswer && (
        <form className="form-flow" onSubmit={(e) => { e.preventDefault(); const a = answer.trim(); if (a) onAnswer(a) }}>
          <Field label="Your answer" maxLength={1000} value={answer} onChange={(e) => setAnswer(e.target.value)} />
          <Button icon={Send} type="submit" disabled={busy || !answer.trim()}>Answer</Button>
        </form>
      )}
    </li>
  )
}
