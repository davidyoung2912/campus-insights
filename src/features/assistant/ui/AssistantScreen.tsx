import { useEffect, useId, useRef, useState } from 'react'
import { Link, useLocation, useNavigate } from 'react-router'
import { isApiError } from '../../../shared/api/errors'
import { Banner } from '../../../shared/ui/Banner'
import { Button } from '../../../shared/ui/Button'
import { Card } from '../../../shared/ui/Card'
import { Compass } from '../../../shared/ui/icons'
import { Mascot } from '../../../shared/ui/Mascot'
import { PageHeader } from '../../../shared/ui/PageHeader'
import { dashboardQuery } from '../../../shared/widgets/logic/dashboardQuery'
import { alternatives, chartContext, questionFor, readHandoff } from '../../../shared/widgets/logic/winstonHandoff'
import { canUseAssistant } from '../../../shared/workspace/access'
import { useWorkspace } from '../../../shared/workspace/useWorkspace'
import { useAiCatalogue, useAsk } from '../hooks/useAssistant'
import { MAX_QUESTION_CHARS, askErrorMessage, groundingLine, pushTurn, questionProblem, replaceTurn, safeRoute, segmentLabel, sourceKey, statusWarning, type Turn } from '../logic/assistantModel'

/** Ask a bounded question about approved metrics and see exactly what supports the answer: labelled statements, scope, date, status and the views behind them. */
export default function AssistantScreen() {
  const { user, selection } = useWorkspace()
  const allowed = canUseAssistant(user?.permissions ?? [])
  const catalogue = useAiCatalogue()
  const ask = useAsk()
  const inputId = useId()
  const errorId = useId()
  const [text, setText] = useState('')
  const [problem, setProblem] = useState<string | null>(null)
  const [turns, setTurns] = useState<Turn[]>([])
  const counter = useRef(0)
  const scope = selection ? dashboardQuery(selection) : {}
  const location = useLocation()
  const navigate = useNavigate()
  // A chart hands over its context in router state: read once, then cleared so a reload starts empty. Nothing is stored.
  const [handoff] = useState(() => readHandoff(location.state))
  const sentHandoff = useRef(false)
  const answersRef = useRef<HTMLHeadingElement>(null)

  const submit = (question: string, fromChart = false) => {
    const p = questionProblem(question)
    setProblem(p)
    if (p) return
    const id = `t${++counter.current}`
    setTurns((t) => pushTurn(t, { id, question: question.trim() }))
    setText('')
    const context = { ...(scope.propertyId ? { propertyId: scope.propertyId } : {}), ...(scope.regionId ? { regionId: scope.regionId } : {}), ...(fromChart && handoff ? { chart: chartContext(handoff) } : {}) }
    ask.mutate({ question: question.trim(), context }, {
      onSuccess: (r) => setTurns((t) => replaceTurn(t, id, { answer: r.data })),
      onError: (e) => setTurns((t) => replaceTurn(t, id, { error: isApiError(e) ? askErrorMessage(e.code, e.message) : askErrorMessage(undefined) })),
    })
  }

  useEffect(() => {
    if (!handoff || sentHandoff.current || !allowed) return
    sentHandoff.current = true
    navigate(location.pathname, { replace: true, state: null })
    submit(questionFor(handoff), true)
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [handoff, allowed])

  // Focus moves to the answers once, when the first answer from a chart handoff arrives, so a screen reader hears it.
  const firstAnswered = turns.some((t) => t.answer)
  const focused = useRef(false)
  useEffect(() => {
    if (handoff && firstAnswered && !focused.current) { focused.current = true; answersRef.current?.focus() }
  }, [handoff, firstAnswered])

  if (!allowed) {
    return (
      <>
        <PageHeader title="Ask Winston" subtext="Winston is off duty for your role, but the dashboards are all yours." icon={Compass} back />
        <div className="page"><Card><Mascot pose="permissions" size={96} /><p>Your role does not include Winston. The dashboards and reports still work.</p></Card></div>
      </>
    )
  }

  const info = catalogue.data?.data
  const examples = info?.exampleQuestions ?? []
  return (
    <>
      <PageHeader title="Ask Winston" subtext="Winston can read the certified numbers, show his workings, and point you to what to do next." icon={Compass} back />
      <div className="page">
        {info?.mode === 'OFFLINE' && <Banner kind="info" title="Winston is in plain mode">Answers list the figures from the approved tools, without commentary.</Banner>}
        <Banner kind="warning" title="Check before you act">Winston reads approved metrics only and cannot change anything. His interpretations and suggestions are a reading, not calculated facts.</Banner>

        {handoff && (
          <Card>
            <p><strong>Asked from: {handoff.chartTitle}</strong></p>
            <p className="muted">{handoff.observation}{handoff.from && handoff.to ? ` Period shown: ${handoff.from} to ${handoff.to}.` : ''} Winston answers from the certified figures and may not have a lookup for every chart yet; the dashboards stay the source.</p>
            {handoff.returnTo && handoff.labels.length > 0 && <p><Link to={handoff.returnTo} state={{ highlight: handoff.labels[0] }}>Show {handoff.labels[0]} on the chart</Link></p>}
            <p className="muted">Other questions about this chart:</p>
            <ul className="plain-list">
              {alternatives(handoff).slice(1).map((q) => <li key={q}><Button variant="tertiary" disabled={ask.isPending} onClick={() => submit(q, true)}>{q}</Button></li>)}
            </ul>
          </Card>
        )}

        <Card>
          <form onSubmit={(e) => { e.preventDefault(); submit(text) }} noValidate>
            <div className="field">
              <div className="field__top"><label htmlFor={inputId}>Your question</label></div>
              <textarea id={inputId} className="field__input" rows={3} maxLength={MAX_QUESTION_CHARS} value={text} onChange={(e) => setText(e.target.value)}
                aria-invalid={problem ? true : undefined} aria-describedby={problem ? errorId : undefined} />
              <p className="field__hint">{text.length} of {MAX_QUESTION_CHARS} characters. Scope: {scope.propertyId ? 'the property you selected' : scope.regionId ? 'the region you selected' : 'everything you can see'}.</p>
              {problem && <p id={errorId} className="field__error"><span>{problem}</span></p>}
            </div>
            <Button type="submit" disabled={ask.isPending}>{ask.isPending ? 'Asking…' : 'Ask'}</Button>
          </form>
          {examples.length > 0 && (
            <>
              <p className="muted">Try one of these:</p>
              <ul className="plain-list">
                {examples.map((q) => <li key={q}><Button variant="tertiary" disabled={ask.isPending} onClick={() => submit(q)}>{q}</Button></li>)}
              </ul>
            </>
          )}
        </Card>

        <section aria-labelledby="assistant-answers" aria-live="polite" className="page__section">
          <h2 id="assistant-answers" ref={answersRef} tabIndex={-1} className={turns.length === 0 ? 'visually-hidden' : undefined}>Answers</h2>
          {turns.length === 0 && <div className="empty"><Mascot pose="idea" size={96} /><p>Nothing asked yet. Answers stay on this screen only until you leave it.</p></div>}
          {[...turns].reverse().map((t) => <TurnCard key={t.id} turn={t} onAsk={(q) => submit(q, !!handoff)} onDraft={(title) => void navigate('/work', { state: { draftAction: title } })} busy={ask.isPending} />)}
        </section>

        {info && (
          <section aria-labelledby="assistant-rules" className="page__section">
            <h2 id="assistant-rules">What it can and cannot do</h2>
            <Card>
              <h3>It will not</h3>
              <ul>{info.prohibitions.map((p) => <li key={p}>{p}</li>)}</ul>
              <h3>Approved uses</h3>
              <ul>{info.useCases.map((u) => <li key={u.code}><strong>{u.title}</strong> <span className={`badge ${u.risk === 'LOW' ? 'badge--good' : 'badge--watch'}`}>{u.risk === 'LOW' ? 'Low risk' : 'Medium risk'}</span><br /><span className="muted">{u.control}</span></li>)}</ul>
              <p className="muted">Up to {info.limits.maxToolCalls} lookups per question, {info.limits.userRequestsPerHour} questions an hour and a daily allowance per person. Past a limit Winston stops and the dashboards keep working.</p>
            </Card>
          </section>
        )}
      </div>
    </>
  )
}

function TurnCard({ turn, onAsk, onDraft, busy }: { turn: Turn; onAsk: (q: string) => void; onDraft: (title: string) => void; busy: boolean }) {
  const headingId = useId()
  const a = turn.answer
  const warning = a ? statusWarning(a.dataStatus) : null
  return (
    <Card labelledBy={headingId}>
      <h3 id={headingId} className="assistant__question">{turn.question}</h3>
      {!a && !turn.error && <p role="status">Working on it…</p>}
      {turn.error && <p role="alert">{turn.error}</p>}
      {a && (
        <>
          {a.notice && <Banner kind="info" title={a.notice} />}
          <ul className="plain-list">
            {a.segments.map((s, i) => {
              const l = segmentLabel(s.kind)
              return <li key={i}><span className={`badge badge--${l.tone}`} title={l.hint}>{l.label}</span> {s.text}</li>
            })}
          </ul>
          {a.requiresHumanReview && <p className="muted">Draft for your review: this includes an interpretation or a suggestion.</p>}
          <p className="muted">{groundingLine(a)}</p>
          {warning && <Banner kind="warning" title={warning} />}
          {a.sources.length > 0 && (
            <>
              <h4>Where this comes from</h4>
              <ul className="plain-list">
                {a.sources.map((s) => {
                  const route = safeRoute(s.route ?? '')
                  return <li key={sourceKey(s)}>{route ? <Link to={route}>{s.label}</Link> : s.label}{s.metricCode ? ` (${s.metricCode})` : ''}{s.periodLabel ? `, ${s.periodLabel}` : ''}</li>
                })}
              </ul>
            </>
          )}
          {(a.nextSteps ?? []).length > 0 && (
            <>
              <h4>Next steps</h4>
              <ul className="plain-list">
                {(a.nextSteps ?? []).map((n) => {
                  const route = n.route ? safeRoute(n.route) : null
                  return (
                    <li key={`${n.kind}|${n.title}`}>
                      {n.kind === 'CREATE_ACTION' ? <Button variant="secondary" onClick={() => onDraft(n.title)}>Draft an action: {n.title}</Button>
                        : route ? <Link to={route}>{n.title}</Link> : n.title}
                      <span className="muted"> {n.reason}</span>
                    </li>
                  )
                })}
              </ul>
            </>
          )}
          {(a.suggestedQuestions ?? []).length > 0 && (
            <ul className="plain-list">
              {(a.suggestedQuestions ?? []).map((q) => <li key={q}><Button variant="tertiary" disabled={busy} onClick={() => onAsk(q)}>{q}</Button></li>)}
            </ul>
          )}
          <p className="muted">{a.mode === 'MODEL' ? "Written by Winston from the approved tools." : "Listed by Winston's plain mode from the approved tools."}</p>
        </>
      )}
    </Card>
  )
}
