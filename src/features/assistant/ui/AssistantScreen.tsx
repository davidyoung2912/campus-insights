import { useEffect, useId, useRef, useState } from 'react'
import { Link, useLocation, useNavigate } from 'react-router'
import { isApiError } from '../../../shared/api/errors'
import { Banner } from '../../../shared/ui/Banner'
import { Button } from '../../../shared/ui/Button'
import { Card } from '../../../shared/ui/Card'
import { Compass, MessageCircleQuestion, Send } from '../../../shared/ui/icons'
import { Mascot } from '../../../shared/ui/Mascot'
import { PageHeader } from '../../../shared/ui/PageHeader'
import { dashboardQuery } from '../../../shared/widgets/logic/dashboardQuery'
import { alternatives, chartContext, questionFor, readHandoff } from '../../../shared/widgets/logic/winstonHandoff'
import { canUseAssistant } from '../../../shared/workspace/access'
import { useWorkspace } from '../../../shared/workspace/useWorkspace'
import { useAiCatalogue, useAsk } from '../hooks/useAssistant'
import { MAX_QUESTION_CHARS, askErrorMessage, pushTurn, questionProblem, replaceTurn, type Turn } from '../logic/assistantModel'
import { TurnCard } from './TurnCard'
import { previousFor, propertyNamed, subjectAfter, type Subject } from '../logic/followUp'

/** Ask a bounded question about approved metrics and see exactly what supports the answer: labelled statements, scope, date, status and the views behind them. */
export default function AssistantScreen() {
  const { user, selection, filters } = useWorkspace()
  const allowed = canUseAssistant(user?.permissions ?? [])
  const catalogue = useAiCatalogue()
  const ask = useAsk()
  const inputId = useId()
  const errorId = useId()
  const [text, setText] = useState('')
  const [problem, setProblem] = useState<string | null>(null)
  const [turns, setTurns] = useState<Turn[]>([])
  const counter = useRef(0)
  const subject = useRef<Subject | null>(null)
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
    const named = propertyNamed(question, filters?.properties ?? [])
    const propertyId = named ?? scope.propertyId
    const previous = previousFor(subject.current, named)
    const context = { ...(propertyId ? { propertyId } : {}), ...(scope.regionId && !named ? { regionId: scope.regionId } : {}), ...(fromChart && handoff ? { chart: chartContext(handoff) } : {}), ...(previous ? { previous } : {}) }
    ask.mutate({ question: question.trim(), context }, {
      onSuccess: (r) => {
        subject.current = subjectAfter(subject.current, question.trim(), r.data)
        setTurns((t) => replaceTurn(t, id, { answer: r.data }))
      },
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
            <p className="muted">{handoff.observation}{handoff.from && handoff.to ? ` Period shown: ${handoff.from} to ${handoff.to}.` : ''} Winston answers from the certified figures and may not have a lookup for every {handoff.source === 'TABLE' ? 'table' : 'chart'} yet; the dashboards stay the source.</p>
            {handoff.returnTo && handoff.source === 'TABLE' && <p><Link to={handoff.returnTo}>Back to {handoff.chartTitle}</Link></p>}
            {handoff.returnTo && handoff.source !== 'TABLE' && handoff.labels.length > 0 && <p><Link to={handoff.returnTo} state={{ highlight: handoff.labels[0] }}>Show {handoff.labels[0]} on the chart</Link></p>}
            <p className="muted">Other questions about this {handoff.source === 'TABLE' ? 'table' : 'chart'}:</p>
            <ul className="plain-list">
              {alternatives(handoff).slice(1).map((q) => <li key={q}><Button icon={MessageCircleQuestion} variant="tertiary" disabled={ask.isPending} onClick={() => submit(q, true)}>{q}</Button></li>)}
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
            <Button icon={Send} type="submit" disabled={ask.isPending}>{ask.isPending ? 'Asking…' : 'Ask'}</Button>
          </form>
          {examples.length > 0 && (
            <>
              <p className="muted">Try one of these:</p>
              <ul className="plain-list">
                {examples.map((q) => <li key={q}><Button icon={MessageCircleQuestion} variant="tertiary" disabled={ask.isPending} onClick={() => submit(q)}>{q}</Button></li>)}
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
